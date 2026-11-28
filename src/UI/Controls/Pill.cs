using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WheelReading.UI
{
    /// <summary>色つきの丸いラベル。</summary>
    class Pill : Control
    {
        public Color Main { get; set; } = Theme.Gray;
        public Color Light { get; set; } = Theme.GrayLight;

        public Pill()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Font = Theme.Font(12f, true);
        }

        public void Set(string text, Color main, Color light) { Text = text; Main = main; Light = light; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Theme.Smooth(g);
            g.Clear(Theme.Surface(this));
            var r = new Rectangle(1, 1, Width - 3, Height - 3);
            using (var path = Theme.Round(r, Math.Min(Height / 2, Theme.S(16))))
            using (var b = new SolidBrush(Light))
            using (var p = new Pen(Main, 2))
            {
                g.FillPath(b, path);
                g.DrawPath(p, path);
            }
            int d = Theme.S(12);
            using (var b = new SolidBrush(Main)) g.FillEllipse(b, Theme.S(14), (Height - d) / 2, d, d);
            var tr = new Rectangle(Theme.S(34), 0, Width - Theme.S(40), Height);
            TextRenderer.DrawText(g, Text, Font, tr, Main == Theme.Gray ? Theme.Sub : Main,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);
        }
    }
}
