using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WheelReading.UI
{
    /// <summary>ON / OFF の切り替えスイッチ。</summary>
    class Toggle : Control
    {
        bool _on;
        public event EventHandler Changed;
        public bool On { get => _on; set { if (_on == value) return; _on = value; Invalidate(); Changed?.Invoke(this, EventArgs.Empty); } }

        public Toggle()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.Selectable, true);
            Size = Theme.S(76, 34); Cursor = Cursors.Hand; TabStop = true;
        }

        protected override void OnClick(EventArgs e) { On = !On; base.OnClick(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space) On = !On; base.OnKeyDown(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Theme.Smooth(g);
            g.Clear(Theme.Surface(this));
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = Theme.Round(r, Height / 2))
            using (var b = new SolidBrush(_on ? Theme.Green : Theme.Off))
                g.FillPath(b, path);
            int k = Height - Theme.S(8);
            var kr = new Rectangle(_on ? Width - k - Theme.S(4) : Theme.S(4), Theme.S(4), k, k);
            using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, kr);
            using (var f = Theme.Font(9.5f, true))
            {
                var tr = _on ? new Rectangle(Theme.S(6), 0, Width - k - Theme.S(12), Height) : new Rectangle(k + Theme.S(8), 0, Width - k - Theme.S(12), Height);
                TextRenderer.DrawText(g, _on ? "ON" : "OFF", f, tr, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
    }
}
