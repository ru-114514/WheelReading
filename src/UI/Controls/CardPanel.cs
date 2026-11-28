using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WheelReading.UI
{
    /// <summary>白い角丸カード。</summary>
    class CardPanel : Panel
    {
        public Color BorderColor { get; set; } = Theme.Border;
        public Color Fill { get; set; } = Theme.Card;
        public int BorderWidth { get; set; } = 1;

        public CardPanel()
        {
            DoubleBuffered = true;
            BackColor = Theme.Bg;
            SetStyle(ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Theme.Smooth(g);
            var r = new Rectangle(BorderWidth / 2, BorderWidth / 2, Width - 1 - BorderWidth, Height - 1 - BorderWidth);
            using (var path = Theme.Round(r, Theme.S(12)))
            using (var b = new SolidBrush(Fill))
            using (var p = new Pen(BorderColor, BorderWidth))
            {
                g.FillPath(b, path);
                g.DrawPath(p, path);
            }
        }
    }
}
