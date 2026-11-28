using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WheelReading.UI
{
    /// <summary>マウスやキーの絵。</summary>
    static class Art
    {
        /// <summary>マウスの絵。part: "up" "down" "left" "right" または null。</summary>
        public static void Mouse(Graphics g, Rectangle area, string part)
        {
            bool arrow = part == "up" || part == "down";
            int availW = arrow ? area.Width * 2 / 3 : area.Width;   // 矢印の場所を空けておく
            int h = Math.Min(area.Height, availW * 3 / 2);
            int w = h * 2 / 3;
            int total = arrow ? w + Math.Max(4, w / 6) + Math.Max(8, w / 3) : w;
            var r = new Rectangle(area.X + (area.Width - total) / 2, area.Y + (area.Height - h) / 2, w, h);
            using (var path = Theme.Round(r, w / 2))
            using (var b = new SolidBrush(Theme.Card))
            using (var p = new Pen(Theme.Text, Math.Max(2, w / 22)))
            {
                g.FillPath(b, path);
                if (part == "left" || part == "right")
                {
                    var half = part == "left" ? new Rectangle(r.X, r.Y, w / 2, h * 2 / 5) : new Rectangle(r.X + w / 2, r.Y, w / 2, h * 2 / 5);
                    var st = g.Save();
                    g.SetClip(path);
                    using (var hb = new SolidBrush(Color.FromArgb(150, Theme.Accent))) g.FillRectangle(hb, half);
                    g.Restore(st);
                }
                g.DrawPath(p, path);
                g.DrawLine(p, r.X + w / 2, r.Y, r.X + w / 2, r.Y + h * 2 / 5);
                g.DrawLine(p, r.X, r.Y + h * 2 / 5, r.Right, r.Y + h * 2 / 5);
                var wheel = new Rectangle(r.X + w / 2 - w / 9, r.Y + h / 10, w * 2 / 9, h / 5);
                using (var wb = new SolidBrush(part == "up" || part == "down" ? Theme.Accent : Theme.Gray))
                using (var wp = Theme.Round(wheel, wheel.Width / 2))
                    g.FillPath(wb, wp);
            }
            if (part == "up" || part == "down")
            {
                int ax = r.Right + Math.Max(4, w / 6), aw = Math.Max(8, w / 3);
                int ay = part == "up" ? r.Y + h / 20 : r.Y + h / 4;
                int ah = h / 4;
                using (var b = new SolidBrush(Theme.Accent))
                {
                    if (part == "up")
                        g.FillPolygon(b, new[] { new Point(ax + aw / 2, ay), new Point(ax + aw, ay + ah / 2), new Point(ax, ay + ah / 2) });
                    else
                        g.FillPolygon(b, new[] { new Point(ax, ay + ah / 2), new Point(ax + aw, ay + ah / 2), new Point(ax + aw / 2, ay + ah) });
                    g.FillRectangle(b, ax + aw / 3, part == "up" ? ay + ah / 2 : ay, aw / 3, ah / 2);
                }
            }
        }

        /// <summary>キーボードのキーの絵。</summary>
        public static void KeyCap(Graphics g, Rectangle area, string label)
        {
            int s = Math.Min(area.Width, area.Height);
            int w = Math.Min(area.Width, (int)(s * (label.Length > 2 ? 1.6 : 1.0)));
            var r = new Rectangle(area.X + (area.Width - w) / 2, area.Y + (area.Height - s) / 2, w, s);
            using (var path = Theme.Round(r, s / 6))
            using (var b = new SolidBrush(Theme.Card))
            using (var p = new Pen(Theme.Text, Math.Max(2, s / 24)))
            {
                g.FillPath(b, path);
                g.DrawPath(p, path);
            }
            using (var f = Theme.Font(Math.Max(8f, s / 4.2f / Theme.Scale), true))
                TextRenderer.DrawText(g, label, f, r, Theme.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        public static void Question(Graphics g, Rectangle area)
        {
            int s = Math.Min(area.Width, area.Height);
            var r = new Rectangle(area.X + (area.Width - s) / 2, area.Y + (area.Height - s) / 2, s, s);
            using (var b = new SolidBrush(Theme.GrayLight)) g.FillEllipse(b, r);
            using (var f = Theme.Font(Math.Max(8f, s / 2.6f / Theme.Scale), true))
                TextRenderer.DrawText(g, "？", f, r, Theme.Sub, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
