using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using WheelReading.Core;

namespace WheelReading.UI
{
    /// <summary>クリックしてからキーを押すと、そのキーを覚える箱。自分のウィンドウ内だけで受け取る。</summary>
    class KeyBox : Control
    {
        int _vk;
        public event EventHandler Captured;
        public int Vk { get => _vk; set { _vk = value; Invalidate(); } }

        public KeyBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
            TabStop = true; Cursor = Cursors.Hand; Size = Theme.S(260, 44);
        }

        protected override void OnClick(EventArgs e) { Focus(); base.OnClick(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override bool IsInputKey(Keys keyData) => true;

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (Focused)
            {
                int vk = (int)(keyData & Keys.KeyCode);
                if (vk == (int)Keys.ControlKey || vk == (int)Keys.LControlKey || vk == (int)Keys.RControlKey) vk = 0x11;
                else if (vk == (int)Keys.ShiftKey || vk == (int)Keys.LShiftKey || vk == (int)Keys.RShiftKey) vk = 0x10;
                else if (vk == (int)Keys.Menu || vk == (int)Keys.LMenu || vk == (int)Keys.RMenu) vk = 0x12;
                if (vk > 0) { Vk = vk; Captured?.Invoke(this, EventArgs.Empty); }
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Theme.Smooth(g);
            g.Clear(Theme.Surface(this));
            var r = new Rectangle(1, 1, Width - 3, Height - 3);
            using (var path = Theme.Round(r, Theme.S(8)))
            using (var b = new SolidBrush(Focused ? Theme.KeyWait : Theme.Input))
            using (var p = new Pen(Focused ? Theme.Orange : Theme.Border, Focused ? 2.5f : 1.5f) { DashStyle = Focused ? DashStyle.Dash : DashStyle.Solid })
            {
                g.FillPath(b, path);
                g.DrawPath(p, path);
            }
            string text = _vk != 0
                ? (Focused ? "「" + KeyNames.Name(_vk) + "」キーに決定（別のキーを押すと変更）" : "「" + KeyNames.Name(_vk) + "」キー（クリックで変更）")
                : (Focused ? "キーを押してください…" : "ここをクリックしてキーを押す");
            using (var f = Theme.Font(_vk != 0 && Focused ? 10f : 11f, _vk != 0))
                TextRenderer.DrawText(g, text, f, r, _vk == 0 ? Theme.Sub : (Focused ? Theme.Green : Theme.Text),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }
}
