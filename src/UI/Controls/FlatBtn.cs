using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WheelReading.UI
{
    enum BtnKind { Primary, Secondary, Danger, Ghost }

    /// <summary>角の丸い大きなボタン。</summary>
    class FlatBtn : Button
    {
        public BtnKind Kind { get; set; }
        bool _hover, _press;

        public FlatBtn(string text, BtnKind kind = BtnKind.Secondary, float pt = 11f)
        {
            Text = text; Kind = kind; Font = Theme.Font(pt, kind == BtnKind.Primary);
            FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand; UseMnemonic = false;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _press = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _press = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _press = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Theme.Smooth(g);
            g.Clear(Theme.Surface(this));
            Color bg, fg, border;
            switch (Kind)
            {
                case BtnKind.Primary: bg = Theme.PrimaryBg; fg = Color.White; border = Theme.PrimaryBg; break;
                case BtnKind.Danger: bg = Theme.Card; fg = Theme.Red; border = Theme.DangerBorder; break;
                case BtnKind.Ghost: bg = Theme.Surface(this); fg = Theme.Sub; border = bg; break;
                default: bg = Theme.Card; fg = Theme.Text; border = Theme.Border; break;
            }
            if (!Enabled) { bg = Theme.GrayLight; fg = Theme.Gray; border = Theme.GrayLight; }
            else if (_press) bg = ControlPaint.Dark(bg, 0.08f);
            else if (_hover) bg = Kind == BtnKind.Primary ? ControlPaint.Light(bg, 0.25f) : Theme.AccentLight;

            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = Theme.Round(r, Theme.S(10)))
            using (var b = new SolidBrush(bg))
            using (var p = new Pen(Focused && ShowFocusCues ? Theme.Accent : border, Focused && ShowFocusCues ? 2 : 1))
            {
                g.FillPath(b, path);
                g.DrawPath(p, path);
            }
            TextRenderer.DrawText(g, Text, Font, r, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }
    }
}
