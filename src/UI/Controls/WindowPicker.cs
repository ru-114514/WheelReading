using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using WheelReading.Platform;

namespace WheelReading.UI
{
    /// <summary>照準をつかんでゲームの画面の上で離すと、そのウィンドウを選ぶ。離した先のウィンドウだけを調べる。</summary>
    class WindowPicker : Control
    {
        bool _drag;
        public event Action<IntPtr> Picked;

        public WindowPicker()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { _drag = true; Capture = true; Cursor = Cursors.Cross; Invalidate(); }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (_drag)
            {
                _drag = false; Capture = false; Cursor = Cursors.Hand; Invalidate();
                var pt = Cursor.Position;
                IntPtr root = Native.RootWindowAt(pt.X, pt.Y);
                if (root != IntPtr.Zero && Native.ProcessIdOf(root) != (uint)System.Diagnostics.Process.GetCurrentProcess().Id)
                    Picked?.Invoke(root);
            }
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Theme.Smooth(g);
            g.Clear(Theme.Surface(this));
            var r = new Rectangle(2, 2, Width - 5, Height - 5);
            using (var path = Theme.Round(r, Theme.S(16)))
            using (var b = new SolidBrush(_drag ? Theme.GrayLight : Theme.AccentLight))
            using (var p = new Pen(Theme.Accent, 2) { DashStyle = DashStyle.Dash })
            {
                g.FillPath(b, path);
                g.DrawPath(p, path);
            }
            if (_drag)
            {
                TextRenderer.DrawText(g, "ゲームの画面の\n上で離す", Theme.Font(11f, true), r, Theme.Accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }
            int cx = Width / 2, cy = Height / 2 - Theme.S(10), rad = Math.Min(Width, Height) / 4;
            using (var p = new Pen(Theme.Accent, Theme.S(4)))
            {
                g.DrawEllipse(p, cx - rad, cy - rad, rad * 2, rad * 2);
                g.DrawEllipse(p, cx - rad / 3, cy - rad / 3, rad * 2 / 3, rad * 2 / 3);
                g.DrawLine(p, cx, cy - rad - Theme.S(10), cx, cy - rad / 2);
                g.DrawLine(p, cx, cy + rad / 2, cx, cy + rad + Theme.S(10));
                g.DrawLine(p, cx - rad - Theme.S(10), cy, cx - rad / 2, cy);
                g.DrawLine(p, cx + rad / 2, cy, cx + rad + Theme.S(10), cy);
            }
            var tr = new Rectangle(0, cy + rad + Theme.S(14), Width, Theme.S(26));
            TextRenderer.DrawText(g, "ドラッグする", Theme.Font(10.5f, true), tr, Theme.Accent, TextFormatFlags.HorizontalCenter);
        }
    }
}
