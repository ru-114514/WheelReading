using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using WheelReading.Core;

namespace WheelReading.UI
{
    /// <summary>
    /// クリックしてから組み合わせ（例：Ctrl+Alt+Home）を押すと、それを覚える箱。
    /// Esc でやめる、BackSpace／Delete で「なし」にする。自分のウィンドウ内だけで受け取る。
    /// </summary>
    class HotkeyBox : Control
    {
        int _code;
        bool _capturing;
        string _pending, _error;

        /// <summary>選んだ組み合わせ。0 は「なし」。</summary>
        public int Code { get => _code; set { _code = value; Invalidate(); } }
        /// <summary>新しい組み合わせが選ばれる前の確認（ほかと重なったときなど）。</summary>
        public Func<int, string> Validate { get; set; }   // 使えないときは理由を返す（null なら使える）
        public event EventHandler CodeChanged;
        /// <summary>受付を始めた（true）／終えた（false）。受付中は登録済みのショートカットを外しておく。</summary>
        public event Action<bool> CapturingChanged;

        public HotkeyBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
            TabStop = true; Cursor = Cursors.Hand; Size = Theme.S(240, 40);
        }

        protected override void OnClick(EventArgs e) { Focus(); base.OnClick(e); }
        protected override void OnGotFocus(EventArgs e) { SetCapturing(true); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { SetCapturing(false); base.OnLostFocus(e); }
        protected override bool IsInputKey(Keys keyData) => true;

        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        void SetCapturing(bool on)
        {
            if (_capturing == on) return;
            _capturing = on; _pending = null; if (on) _error = null;
            Invalidate();
            CapturingChanged?.Invoke(on);
        }

        /// <summary>受付を終えて、ほかの所へフォーカスを移す。</summary>
        void Finish()
        {
            SetCapturing(false);
            var f = FindForm();
            if (f != null) f.ActiveControl = null;
        }

        /// <summary>画面の確認用：本物のキー入力を使わずに、押したことにする。</summary>
        internal void Simulate(Keys keyData) { var m = new Message(); ProcessCmdKey(ref m, keyData); }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (!Focused) return base.ProcessCmdKey(ref msg, keyData);
            if (!_capturing) SetCapturing(true);
            int vk = (int)(keyData & Keys.KeyCode);
            int mods = ((keyData & Keys.Control) != 0 ? Hotkey.Ctrl : 0) | ((keyData & Keys.Alt) != 0 ? Hotkey.Alt : 0) | ((keyData & Keys.Shift) != 0 ? Hotkey.Shift : 0);

            if (mods == 0 && vk == (int)Keys.Escape) { Finish(); return true; }
            if (mods == 0 && (vk == (int)Keys.Back || vk == (int)Keys.Delete))
            {
                Set(0);
                return true;
            }
            if (vk == (int)Keys.ControlKey || vk == (int)Keys.ShiftKey || vk == (int)Keys.Menu ||
                vk == (int)Keys.LControlKey || vk == (int)Keys.RControlKey || vk == (int)Keys.LShiftKey || vk == (int)Keys.RShiftKey ||
                vk == (int)Keys.LMenu || vk == (int)Keys.RMenu)
            {
                _pending = Hotkey.Describe(Hotkey.Encode(mods, 0x41)).Replace("A", "") + "…";
                Invalidate();
                return true;
            }
            string problem = Hotkey.Problem(mods, vk);
            if (problem != null) { ShowError(problem); return true; }
            Set(Hotkey.Encode(mods, vk));
            return true;
        }

        void Set(int code)
        {
            string problem = Validate?.Invoke(code);
            if (problem != null) { ShowError(problem); return; }
            _code = code; _error = null; ErrorChanged?.Invoke(null);
            CodeChanged?.Invoke(this, EventArgs.Empty);
            Finish();
        }

        /// <summary>選べなかった理由が出た（null で消えた）。</summary>
        public event Action<string> ErrorChanged;

        void ShowError(string problem)
        {
            _error = problem; _pending = null; Invalidate();
            ErrorChanged?.Invoke(problem);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Theme.Smooth(g);
            g.Clear(Theme.Surface(this));
            var r = new Rectangle(1, 1, Width - 3, Height - 3);
            bool cap = _capturing && Enabled;
            using (var path = Theme.Round(r, Theme.S(8)))
            using (var b = new SolidBrush(cap ? Theme.KeyWait : (Enabled ? Theme.Input : Theme.GrayLight)))
            using (var p = new Pen(cap ? Theme.Orange : Theme.Border, cap ? 2.5f : 1.5f) { DashStyle = cap ? DashStyle.Dash : DashStyle.Solid })
            {
                g.FillPath(b, path);
                g.DrawPath(p, path);
            }
            string text; Color color; bool bold;
            if (cap && _pending != null) { text = _pending; color = Theme.Orange; bold = true; }
            else if (cap) { text = "キーを押してください（Esc：やめる）"; color = Theme.Sub; bold = false; }
            else { text = _code == 0 ? "なし（クリックして設定）" : Hotkey.Describe(_code); color = !Enabled ? Theme.Gray : (_code == 0 ? Theme.Sub : Theme.Text); bold = _code != 0; }
            using (var f = Theme.Font(cap && _pending == null ? 9.5f : 11f, bold))
                TextRenderer.DrawText(g, text, f, r, color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }
}
