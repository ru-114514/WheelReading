using System.Drawing;
using System.Windows.Forms;

namespace WheelReading.UI
{
    /// <summary>ウィザードの進み具合を表す点（今のページだけ横長にする）。</summary>
    class StepDots : Control
    {
        int _cur, _count;
        public StepDots() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true); }
        public void Set(int cur, int count) { _cur = cur; _count = count; Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Theme.Smooth(g); g.Clear(Theme.Surface(this));
            int d = Theme.S(14), gap = Theme.S(12);
            for (int i = 0; i < _count; i++)
            {
                var r = new Rectangle(i * (d + gap) + (i > _cur ? Theme.S(14) : 0), (Height - d) / 2, i == _cur ? d + Theme.S(14) : d, d);
                using (var b = new SolidBrush(i <= _cur ? Theme.Accent : Theme.Off))
                using (var path = Theme.Round(r, d / 2))
                    g.FillPath(b, path);
            }
        }
    }
}
