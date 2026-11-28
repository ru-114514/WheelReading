using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;

namespace WheelReading.Platform
{
    static class Native
    {
        /// <summary>このアプリが送った入力につける印（"WBBG"）。</summary>
        public static readonly IntPtr OurTag = new IntPtr(0x57424247);

        /// <summary>このアプリ自身が管理者として動いているか。</summary>
        public static readonly bool SelfIsAdmin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);

        public const int WH_KEYBOARD_LL = 13, WH_MOUSE_LL = 14;
        public const int WM_KEYDOWN = 0x100, WM_KEYUP = 0x101, WM_SYSKEYDOWN = 0x104, WM_SYSKEYUP = 0x105;
        public const int WM_LBUTTONDOWN = 0x201, WM_LBUTTONUP = 0x202, WM_RBUTTONDOWN = 0x204, WM_RBUTTONUP = 0x205;
        public const int WM_MBUTTONDOWN = 0x207, WM_MBUTTONUP = 0x208, WM_MOUSEWHEEL = 0x20A;
        public const int WM_XBUTTONDOWN = 0x20B, WM_XBUTTONUP = 0x20C, WM_HOTKEY = 0x312;

        public delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);
        public delegate void WinEventProc(IntPtr hook, uint ev, IntPtr hwnd, int idObject, int idChild, uint thread, uint time);

        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT { public POINT pt; public uint mouseData; public uint flags; public uint time; public IntPtr dwExtraInfo; }

        [StructLayout(LayoutKind.Sequential)]
        public struct KBDLLHOOKSTRUCT { public uint vkCode; public uint scanCode; public uint flags; public uint time; public IntPtr dwExtraInfo; }

        [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr SetWindowsHookEx(int idHook, HookProc fn, IntPtr hMod, uint threadId);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string name);

        public const uint EVENT_SYSTEM_FOREGROUND = 3, WINEVENT_OUTOFCONTEXT = 0;
        [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr hmod, WinEventProc fn, uint pid, uint tid, uint flags);
        [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr h);

        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);
        public const uint GA_ROOT = 2;
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr hwnd, StringBuilder sb, int max);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr hwnd, int id, uint mods, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hwnd, int id);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, string lParam);
        [DllImport("user32.dll")] public static extern uint MapVirtualKey(uint code, uint mapType);

        const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000, TOKEN_QUERY = 0x8;
        [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder sb, ref int size);
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool OpenProcessToken(IntPtr h, uint access, out IntPtr token);
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool GetTokenInformation(IntPtr token, int cls, out int info, int len, out int retLen);

        public static uint ProcessIdOf(IntPtr hwnd)
        {
            GetWindowThreadProcessId(hwnd, out uint pid);
            return pid;
        }

        /// <summary>ウィンドウを持つプロセスの exe ファイル名。取れなければ null。</summary>
        public static string ExeNameOf(IntPtr hwnd)
        {
            string p = ExePathOf(hwnd);
            return p == null ? null : Path.GetFileName(p);
        }

        /// <summary>ウィンドウを持つプロセスの exe の場所（フルパス）。取れなければ null。</summary>
        public static string ExePathOf(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return null;
            uint pid = ProcessIdOf(hwnd);
            IntPtr h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (h == IntPtr.Zero) return null;
            try
            {
                var sb = new StringBuilder(1024);
                int size = sb.Capacity;
                return QueryFullProcessImageName(h, 0, sb, ref size) ? sb.ToString() : null;
            }
            finally { CloseHandle(h); }
        }

        /// <summary>そのウィンドウのプロセスが管理者権限で動いているか。調べられないときは true とみなす。</summary>
        public static bool IsElevated(IntPtr hwnd)
        {
            uint pid = ProcessIdOf(hwnd);
            IntPtr h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (h == IntPtr.Zero) return true;
            try
            {
                if (!OpenProcessToken(h, TOKEN_QUERY, out IntPtr tok)) return true;
                try { return GetTokenInformation(tok, 20 /*TokenElevation*/, out int elev, 4, out _) && elev != 0; }
                finally { CloseHandle(tok); }
            }
            finally { CloseHandle(h); }
        }

        public static string TitleOf(IntPtr hwnd)
        {
            var sb = new StringBuilder(512);
            GetWindowText(hwnd, sb, sb.Capacity);
            return sb.ToString();
        }

        public static IntPtr RootWindowAt(int x, int y) => GetAncestor(WindowFromPoint(new POINT { X = x, Y = y }), GA_ROOT);

        // ---- SendInput ----
        const uint INPUT_MOUSE = 0, INPUT_KEYBOARD = 1;
        const uint KEYEVENTF_EXTENDEDKEY = 1, KEYEVENTF_KEYUP = 2, KEYEVENTF_SCANCODE = 8;
        const uint MOUSEEVENTF_LEFTDOWN = 2, MOUSEEVENTF_LEFTUP = 4;

        [StructLayout(LayoutKind.Sequential)]
        struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Sequential)]
        struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Explicit)]
        struct InputUnion { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
        [StructLayout(LayoutKind.Sequential)]
        struct INPUT { public uint type; public InputUnion u; }

        [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint n, INPUT[] inputs, int size);

        static bool IsExtended(int vk) =>
            vk == 0x21 || vk == 0x22 || vk == 0x23 || vk == 0x24 || (vk >= 0x25 && vk <= 0x28) || vk == 0x2D || vk == 0x2E;

        public static void Key(int vk, bool up, bool scanCode)
        {
            var ki = new KEYBDINPUT { dwExtraInfo = OurTag };
            if (scanCode)
            {
                ki.wScan = (ushort)MapVirtualKey((uint)vk, 0);
                ki.dwFlags = KEYEVENTF_SCANCODE;
            }
            else ki.wVk = (ushort)vk;
            if (IsExtended(vk)) ki.dwFlags |= KEYEVENTF_EXTENDEDKEY;
            if (up) ki.dwFlags |= KEYEVENTF_KEYUP;
            var input = new INPUT { type = INPUT_KEYBOARD, u = new InputUnion { ki = ki } };
            SendInput(1, new[] { input }, Marshal.SizeOf(typeof(INPUT)));
        }

        public static void LeftButton(bool up)
        {
            var mi = new MOUSEINPUT { dwFlags = up ? MOUSEEVENTF_LEFTUP : MOUSEEVENTF_LEFTDOWN, dwExtraInfo = OurTag };
            var input = new INPUT { type = INPUT_MOUSE, u = new InputUnion { mi = mi } };
            SendInput(1, new[] { input }, Marshal.SizeOf(typeof(INPUT)));
        }

        // ---- ゲームのアイコン（一覧に出すため、登録したゲームの exe からだけ読む） ----
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHDefExtractIcon(string iconFile, int index, uint flags, out IntPtr large, out IntPtr small, uint iconSize);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

        /// <summary>
        /// ファイルの中の最初のアイコンを、size ピクセル四方で取り出す。ファイルがない・アイコンがない・読めないときは null。
        /// 中身が実行ファイルなら、拡張子が exe でなくても（main.bin など）取り出せる。
        /// </summary>
        public static Bitmap IconOf(string path, int size)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
            IntPtr large = IntPtr.Zero, small = IntPtr.Zero;
            try
            {
                // 大きさは「下位 16 ビット＝大きいアイコン、上位＝小さいアイコン」。戻り値 0 が成功（1 はアイコンなし）
                if (SHDefExtractIcon(path, 0, 0, out large, out small, (uint)(size | (16 << 16))) != 0 || large == IntPtr.Zero) return null;
                using (var icon = Icon.FromHandle(large)) return icon.ToBitmap();
            }
            catch { return null; }
            finally
            {
                if (large != IntPtr.Zero) DestroyIcon(large);
                if (small != IntPtr.Zero) DestroyIcon(small);
            }
        }

        // ---- 見た目（ダークモードのタイトルバーとスクロールバー） ----
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] public static extern int SetWindowTheme(IntPtr hwnd, string app, string idList);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    }
}
