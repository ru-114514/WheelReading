using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using WheelReading.Core;

namespace WheelReading.Platform
{
    /// <summary>
    /// 登録したゲームが前面にあるときだけフックを入れ、状態機械の判断どおりに入力を処理する。
    /// 前面ウィンドウの exe 名は「登録ゲームと一致するか」の比較にだけ使い、保持も記録もしない。
    /// UI スレッドで作ること（フックはそのスレッドのメッセージループで動く）。
    /// </summary>
    sealed class Engine : IDisposable
    {
        readonly SynchronizationContext _ui;
        readonly Sender _sender = new Sender();
        readonly Native.HookProc _mouseProc, _keyProc;       // GC に回収されないよう保持
        readonly Native.WinEventProc _fgProc;
        readonly IntPtr _fgHook;
        IntPtr _mouseHook, _keyHook;

        List<Profile> _profiles = new List<Profile>();
        readonly Dictionary<Profile, StateMachine> _machines = new Dictionary<Profile, StateMachine>();
        readonly Dictionary<string, WheelAccumulator> _acc = new Dictionary<string, WheelAccumulator>();
        readonly HashSet<string> _swallowedDown = new HashSet<string>();
        readonly HashSet<int> _keysDown = new HashSet<int>();

        IntPtr _targetHwnd;
        Profile _active;
        bool _paused;

        /// <summary>動いているゲームが変わった（null なら待機中）。</summary>
        public event Action<Profile> ActiveChanged;
        /// <summary>いまの画面が変わった。</summary>
        public event Action<Profile, string> ScreenChanged;
        /// <summary>何をしたかの説明（ためす画面用。保存しない）。</summary>
        public event Action<string> Activity;
        /// <summary>ゲームが管理者として動いていて効かない。</summary>
        public event Action<Profile, bool> ElevationProblem;

        public Profile Active => _active;
        public bool Paused => _paused;
        public string CurrentScreen => _active != null ? Machine(_active).Current : null;

        public Engine()
        {
            _ui = SynchronizationContext.Current ?? new SynchronizationContext();
            _mouseProc = MouseHook;
            _keyProc = KeyHook;
            _fgProc = (h, ev, hwnd, o, c, t, time) => CheckForeground();
            _fgHook = Native.SetWinEventHook(Native.EVENT_SYSTEM_FOREGROUND, Native.EVENT_SYSTEM_FOREGROUND,
                IntPtr.Zero, _fgProc, 0, 0, Native.WINEVENT_OUTOFCONTEXT);
        }

        public void SetProfiles(List<Profile> profiles)
        {
            _profiles = profiles;
            foreach (var k in _machines.Keys.Where(k => !profiles.Contains(k)).ToList()) _machines.Remove(k);
            Deactivate();
            CheckForeground();
        }

        public void SetPaused(bool paused)
        {
            _paused = paused;
            if (paused) Deactivate(); else CheckForeground();
        }

        /// <summary>判定がずれたとき用：最初の画面に戻す。</summary>
        public void ResetScreen()
        {
            if (_active == null) { foreach (var m in _machines.Values) m.Reset(); return; }
            Machine(_active).Reset();
            Post(() => ScreenChanged?.Invoke(_active, Machine(_active).Current));
            Report("「" + _active.FirstScreen + "」の画面に戻しました");
        }

        StateMachine Machine(Profile p)
        {
            if (!_machines.TryGetValue(p, out var m)) _machines[p] = m = new StateMachine(p);
            return m;
        }

        public void CheckForeground()
        {
            if (_paused) return;
            IntPtr hwnd = Native.GetForegroundWindow();
            if (hwnd == _targetHwnd && _active != null) return;

            Profile match = null;
            if (hwnd != IntPtr.Zero && Native.ProcessIdOf(hwnd) != (uint)System.Diagnostics.Process.GetCurrentProcess().Id)
            {
                string exe = Native.ExePathOf(hwnd);
                if (exe != null)
                    match = ProfileQuery.FindMatch(_profiles, exe, System.IO.File.Exists);
                // exe の場所はここで捨てる（一致しないアプリの名前や場所は残さない）
            }
            Trace("foreground: " + (match != null ? "match " + match.ExeName : "no match") + " hwnd=" + hwnd + " enabled=" + _profiles.Count(p => p.Enabled));
            if (match == null) { Deactivate(); return; }

            _targetHwnd = hwnd;
            if (_active != match)
            {
                _active = match;
                _acc.Clear();
                _swallowedDown.Clear();
                _keysDown.Clear();
            }
            Install(match.UsesKeyboard);
            bool elevated = !Native.SelfIsAdmin && Native.IsElevated(hwnd);
            var p2 = match;
            Post(() =>
            {
                ActiveChanged?.Invoke(p2);
                ScreenChanged?.Invoke(p2, Machine(p2).Current);
                ElevationProblem?.Invoke(p2, elevated);
            });
        }

        void Deactivate()
        {
            Uninstall();
            _targetHwnd = IntPtr.Zero;
            if (_active != null)
            {
                _active = null;
                Post(() => ActiveChanged?.Invoke(null));
            }
        }

        void Install(bool keyboard)
        {
            IntPtr mod = Native.GetModuleHandle(null);
            if (_mouseHook == IntPtr.Zero) _mouseHook = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, _mouseProc, mod, 0);
            if (keyboard && _keyHook == IntPtr.Zero) _keyHook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, _keyProc, mod, 0);
            if (!keyboard && _keyHook != IntPtr.Zero) { Native.UnhookWindowsHookEx(_keyHook); _keyHook = IntPtr.Zero; }
        }

        void Uninstall()
        {
            if (_mouseHook != IntPtr.Zero) { Native.UnhookWindowsHookEx(_mouseHook); _mouseHook = IntPtr.Zero; }
            if (_keyHook != IntPtr.Zero) { Native.UnhookWindowsHookEx(_keyHook); _keyHook = IntPtr.Zero; }
        }

        /// <summary>前面切り替えの通知を取りこぼしても、ほかのアプリに送らないための念押し。</summary>
        bool StillForeground()
        {
            if (Native.GetForegroundWindow() == _targetHwnd) return true;
            Post(CheckForeground);
            return false;
        }

        bool CursorOverTarget(Native.POINT pt) => Native.RootWindowAt(pt.X, pt.Y) == _targetHwnd;

        IntPtr MouseHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode < 0 || _active == null || !StillForeground()) return Native.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
            try
            {
                var info = Marshal.PtrToStructure<Native.MSLLHOOKSTRUCT>(lParam);
                if (info.dwExtraInfo == Native.OurTag) return Native.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
                int msg = wParam.ToInt32();

                if (msg == Native.WM_MOUSEWHEEL)
                {
                    if (TracePath != null) Trace("wheel delta=" + (short)(info.mouseData >> 16) + " over=" + CursorOverTarget(info.pt) + " screen=" + Machine(_active).Current);
                    if (CursorOverTarget(info.pt) && !HandleWheel((short)(info.mouseData >> 16)))
                        return (IntPtr)1;
                }
                else
                {
                    string input = null; bool down = false;
                    switch (msg)
                    {
                        case Native.WM_LBUTTONDOWN: input = Inputs.LeftClick; down = true; break;
                        case Native.WM_LBUTTONUP: input = Inputs.LeftClick; break;
                        case Native.WM_RBUTTONDOWN: input = Inputs.RightClick; down = true; break;
                        case Native.WM_RBUTTONUP: input = Inputs.RightClick; break;
                        case Native.WM_MBUTTONDOWN: input = Inputs.MiddleClick; down = true; break;
                        case Native.WM_MBUTTONUP: input = Inputs.MiddleClick; break;
                        case Native.WM_XBUTTONDOWN: input = (info.mouseData >> 16) == 1 ? Inputs.Side1 : Inputs.Side2; down = true; break;
                        case Native.WM_XBUTTONUP: input = (info.mouseData >> 16) == 1 ? Inputs.Side1 : Inputs.Side2; break;
                    }
                    if (input != null && !HandleButton(input, down, CursorOverTarget(info.pt))) return (IntPtr)1;
                }
            }
            catch { }
            return Native.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        IntPtr KeyHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode < 0 || _active == null || !StillForeground()) return Native.CallNextHookEx(_keyHook, nCode, wParam, lParam);
            try
            {
                var info = Marshal.PtrToStructure<Native.KBDLLHOOKSTRUCT>(lParam);
                if (info.dwExtraInfo != Native.OurTag)
                {
                    int msg = wParam.ToInt32();
                    int vk = (int)info.vkCode;
                    bool down = msg == Native.WM_KEYDOWN || msg == Native.WM_SYSKEYDOWN;
                    bool up = msg == Native.WM_KEYUP || msg == Native.WM_SYSKEYUP;
                    string input = Inputs.Key(vk);
                    if (down)
                    {
                        bool repeat = !_keysDown.Add(vk);
                        if (repeat)
                        {
                            if (_swallowedDown.Contains(input)) return (IntPtr)1;
                        }
                        else if (!HandleButton(input, true, true)) return (IntPtr)1;
                    }
                    else if (up)
                    {
                        _keysDown.Remove(vk);
                        if (!HandleButton(input, false, true)) return (IntPtr)1;
                    }
                }
            }
            catch { }
            return Native.CallNextHookEx(_keyHook, nCode, wParam, lParam);
        }

        /// <summary>true ならゲームに渡す。</summary>
        bool HandleWheel(int delta)
        {
            var p = _active; var sm = Machine(p);
            string input = delta > 0 ? Inputs.WheelUp : Inputs.WheelDown;
            if (!_acc.TryGetValue("w", out var acc)) _acc["w"] = acc = new WheelAccumulator();
            int notches = Math.Abs(acc.Add(delta));
            if (!sm.HasRule(input)) return true;
            bool pass = sm.WouldPass(input);
            for (int i = 0; i < notches; i++) Apply(p, input, sm.Handle(input));
            return pass;
        }

        /// <summary>true ならゲームに渡す。押したときに握りつぶしたら、離したときも握りつぶす。</summary>
        bool HandleButton(string input, bool down, bool overTarget)
        {
            if (!down) return !_swallowedDown.Remove(input);
            if (!overTarget) return true;
            var p = _active; var sm = Machine(p);
            if (!sm.HasRule(input)) return true;
            var d = sm.Handle(input);
            Apply(p, input, d);
            if (!d.Pass) _swallowedDown.Add(input);
            return d.Pass;
        }

        void Apply(Profile p, string input, Decision d)
        {
            if (d.Send != null) _sender.Enqueue(d.Send, p.HoldMs, p.UseScanCode);
            string text = Inputs.Describe(input) + " → ";
            if (!d.Pass && d.Send != null) text += "ゲームに渡さず「" + Inputs.Describe(d.Send) + "」を押しました";
            else if (!d.Pass) text += "ゲームに渡しませんでした";
            else if (d.Send != null) text += "そのまま渡し、「" + Inputs.Describe(d.Send) + "」も押しました";
            else text += "そのままゲームに送信";
            if (d.Changed)
            {
                text += "（「" + d.Screen + "」の画面になりました）";
                string s = d.Screen;
                Post(() => ScreenChanged?.Invoke(p, s));
            }
            Report(text);
        }

        void Report(string text)
        {
            if (Activity == null) return;
            Post(() => Activity?.Invoke(text));
        }

        void Post(Action a) => _ui.Post(_ => a(), null);

        // 開発用：環境変数 WHEELREADING_TRACE にファイルパスがあるときだけ、判断の流れを書き出す（ふだんは何も書かない）。
        static readonly string TracePath = Environment.GetEnvironmentVariable("WHEELREADING_TRACE");
        static void Trace(string s)
        {
            if (string.IsNullOrEmpty(TracePath)) return;
            try { System.IO.File.AppendAllText(TracePath, DateTime.Now.ToString("HH:mm:ss.fff ") + s + "\n"); } catch { }
        }

        public void Dispose()
        {
            Uninstall();
            if (_fgHook != IntPtr.Zero) Native.UnhookWinEvent(_fgHook);
            _sender.Dispose();
        }
    }
}
