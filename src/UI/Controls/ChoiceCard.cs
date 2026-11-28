using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WheelReading.UI
{
    /// <summary>選ぶカード。絵・見出し・説明つき。Multi なら複数選べる見た目（□）、そうでなければ（○）。</summary>
    class ChoiceCard : Control
    {
        public string Title { get; set; }
        public string Desc { get; set; }
        public bool Multi { get; set; }
        public Action<Graphics, Rectangle> Art { get; set; }
        public int ArtWidth { get; set; } = 0;
        public object Tag2 { get; set; }
        bool _sel, _hover;

        public event EventHandler SelectedChanged;

        public bool Selected
        {
            get => _sel;
            set { if (_sel == value) return; _sel = value; Invalidate(); SelectedChanged?.Invoke(this, EventArgs.Empty); }
        }

        public ChoiceCard(string title, string desc = null)
        {
            Title = title; Desc = desc;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Cursor = Cursors.Hand; TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnClick(EventArgs e)
        {
            Focus();
            Selected = Multi ? !Selected : true;
            base.OnClick(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Theme.Smooth(g);
            g.Clear(Theme.Surface(this));
            var r = new Rectangle(1, 1, Width - 3, Height - 3);
            Color border = _sel ? Theme.Accent : (_hover || Focused ? Theme.HoverBorder : Theme.Border);
            using (var path = Theme.Round(r, Theme.S(12)))
            using (var b = new SolidBrush(_sel ? Theme.AccentLight : Theme.Card))
            using (var p = new Pen(border, _sel ? 3 : 1.5f))
            {
                g.FillPath(b, path);
                g.DrawPath(p, path);
            }

            int pad = Theme.S(14);
            // 選択マーク
            int m = Theme.S(22);
            var mr = new Rectangle(pad, pad, m, m);
            using (var p = new Pen(_sel ? Theme.Accent : Theme.Gray, 2))
            {
                if (Multi)
                {
                    using (var path = Theme.Round(mr, Theme.S(5)))
                    {
                        if (_sel) using (var b = new SolidBrush(Theme.Accent)) g.FillPath(b, path);
                        g.DrawPath(p, path);
                    }
                    if (_sel)
                        using (var w = new Pen(Color.White, Theme.S(3)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                            g.DrawLines(w, new[] { new Point(mr.X + m / 4, mr.Y + m / 2), new Point(mr.X + m * 5 / 12, mr.Y + m * 3 / 4), new Point(mr.X + m * 3 / 4, mr.Y + m / 4) });
                }
                else
                {
                    g.DrawEllipse(p, mr);
                    if (_sel) using (var b = new SolidBrush(Theme.Accent)) g.FillEllipse(b, Rectangle.Inflate(mr, -Theme.S(5), -Theme.S(5)));
                }
            }

            int textX = pad + m + Theme.S(10);
            if (Art != null && ArtWidth > 0)
            {
                var ar = new Rectangle(Width - pad - Theme.S(ArtWidth), pad, Theme.S(ArtWidth), Height - pad * 2);
                Art(g, ar);
            }
            int textW = Width - textX - pad - (Art != null && ArtWidth > 0 ? Theme.S(ArtWidth) + pad : 0);
            using (var tf = Theme.Font(13f, true))
            {
                var tr = new Rectangle(textX, pad - Theme.S(2), textW, Theme.S(30));
                TextRenderer.DrawText(g, Title, tf, tr, Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }
            if (!string.IsNullOrEmpty(Desc))
                using (var df = Theme.Font(10.5f))
                {
                    var dr = new Rectangle(textX, pad + Theme.S(32), textW, Height - pad - Theme.S(32) - Theme.S(6));
                    TextRenderer.DrawText(g, Desc, df, dr, Theme.Sub, TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                }
        }
    }
}
