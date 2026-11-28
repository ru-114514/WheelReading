using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WheelReading.UI
{
    /// <summary>メイン画面の状態を表す丸。動作中はチェックの印をつける。</summary>
    class StatusDot : Control
    {
        Color _c = Theme.Accent; bool _pulse;
        public StatusDot() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true); }
        public void Set(Color c, bool active) { _c = c; _pulse = active; Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Theme.Smooth(g); g.Clear(Theme.Surface(this));
            var r = new Rectangle(1, 1, Width - 3, Height - 3);
            using (var b = new SolidBrush(Color.FromArgb(50, _c))) g.FillEllipse(b, r);
            var inner = Rectangle.Inflate(r, -Width / 5, -Height / 5);
            using (var b = new SolidBrush(_c)) g.FillEllipse(b, inner);
            if (_pulse)
                using (var w = new Pen(Color.White, Theme.S(3)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    int cx = inner.X + inner.Width / 2, cy = inner.Y + inner.Height / 2, s = inner.Width / 4;
                    g.DrawLines(w, new[] { new Point(cx - s, cy), new Point(cx - s / 3, cy + s * 2 / 3), new Point(cx + s, cy - s * 2 / 3) });
                }
        }
    }
}
