using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using WheelReading.Core;

namespace WheelReading.UI
{
    /// <summary>「ふつうの画面」と「バックログ」の箱と、行き来する矢印を描く。</summary>
    class FlowDiagram : Control
    {
        Profile _p;
        public Profile Profile { get => _p; set { _p = value; Invalidate(); } }
        /// <summary>いまの画面を強調する（ためす画面用）。</summary>
        public string Highlight { get; set; }

        public FlowDiagram()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        /// <summary>小さい窓用：文字を小さく、説明を短くする。</summary>
        public bool Compact { get; set; }

        public string Short(Rule r)
        {
            string a = Inputs.Describe(r.Input) + " → ";
            if (!string.IsNullOrEmpty(r.Send) && !r.PassToGame) a += Inputs.Describe(r.Send) + (r.Input == Inputs.WheelDown && !Compact ? "（読み進める）" : "");
            else if (!string.IsNullOrEmpty(r.Send)) a += "そのまま＋" + Inputs.Describe(r.Send);
            else if (!r.PassToGame) a += "止める";
            else if (!string.IsNullOrEmpty(r.NextScreen)) a += Compact ? "そのまま" : "そのまま（" + r.NextScreen + "が開く）";
            else a += "そのまま";
            return a;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Theme.Smooth(g);
            g.Clear(Theme.Surface(this));
            if (_p == null || _p.Screens.Count == 0) return;

            if (_p.Screens.Count == 1)
            {
                int w = Math.Min(Width, Theme.S(440));
                DrawBox(g, new Rectangle((Width - w) / 2, 0, w, Height - 1), 0);
                return;
            }
            if (_p.Screens.Count > 2)
            {
                TextRenderer.DrawText(g, string.Join("\n", ProfileBuilder.Explain(_p)), Theme.Font(11f), ClientRectangle, Theme.Text, TextFormatFlags.WordBreak);
                return;
            }

            int gap = Width * 24 / 100;
            int bw = (Width - gap) / 2;
            var left = new Rectangle(0, 0, bw, Height - 1);
            var right = new Rectangle(bw + gap, 0, bw, Height - 1);
            DrawBox(g, left, 0);
            DrawBox(g, right, 1);

            string s0 = _p.Screens[0], s1 = _p.Screens[1];
            var opens = _p.Rules.Where(r => r.Screen == s0 && r.NextScreen == s1).Select(r => Inputs.Describe(r.Input)).ToList();
            var closes = _p.Rules.Where(r => r.Screen == s1 && r.NextScreen == s0).Select(r => Inputs.Describe(r.Input)).ToList();

            int x1 = left.Right + Theme.S(8), x2 = right.Left - Theme.S(8);
            int yTop = Height * 30 / 100, yBot = Height * 70 / 100;
            Theme.ScreenColors(1, out var c1, out _);
            Theme.ScreenColors(0, out var c0, out _);
            Arrow(g, x1, yTop, x2, yTop, c1);
            Arrow(g, x2, yBot, x1, yBot, c0);
            using (var f = Theme.Font(10f, true))
            {
                var tr1 = new Rectangle(x1, yTop - Theme.S(78), x2 - x1, Theme.S(72));
                TextRenderer.DrawText(g, opens.Count > 0 ? string.Join("\n", opens) + "\nで開く" : "（開く操作なし）", f, tr1, c1,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom | TextFormatFlags.WordBreak);
                var tr2 = new Rectangle(x1, yBot + Theme.S(8), x2 - x1, Theme.S(72));
                TextRenderer.DrawText(g, closes.Count > 0 ? string.Join("\n", closes) + "\nで閉じる" : "（閉じる操作なし）", f, tr2, c0,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak);
            }
        }

        void Arrow(Graphics g, int x1, int y1, int x2, int y2, Color c)
        {
            using (var p = new Pen(c, Theme.S(4)) { CustomEndCap = new AdjustableArrowCap(4, 4, true) })
                g.DrawLine(p, x1, y1, x2, y2);
        }

        void DrawBox(Graphics g, Rectangle r, int index)
        {
            string screen = _p.Screens[index];
            r = Rectangle.Inflate(r, -Theme.S(3), -Theme.S(3));
            float big = Compact ? 11.5f : 13f, body = Compact ? 9.5f : 11f;
            Theme.ScreenColors(index, out var main, out var light);
            bool hl = Highlight == screen;
            using (var path = Theme.Round(r, Theme.S(14)))
            using (var b = new SolidBrush(Theme.Card))
            using (var p = new Pen(main, hl ? Theme.S(5) : Theme.S(2)))
            {
                g.FillPath(b, path);
                g.DrawPath(p, path);
            }
            int head = Theme.S(52);
            var hr = new Rectangle(r.X + Theme.S(3), r.Y + Theme.S(3), r.Width - Theme.S(6), head);
            using (var path = Theme.Round(hr, Theme.S(11)))
            using (var b = new SolidBrush(light))
                g.FillPath(b, path);
            string title = index == 0 ? screen + "の画面" : screen;
            string sub = index == 0 ? (_p.Screens.Count > 1 ? "文章を読んでいるとき" : "常時") : (Compact ? "読み返しているとき" : "前の文章を読み返しているとき");
            using (var f = Theme.Font(big, true))
                TextRenderer.DrawText(g, (hl ? "▶ " : "") + title, f, new Rectangle(hr.X + Theme.S(12), hr.Y + Theme.S(2), hr.Width - Theme.S(16), Theme.S(28)), main, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            using (var f = Theme.Font(9.5f))
                TextRenderer.DrawText(g, sub, f, new Rectangle(hr.X + Theme.S(12), hr.Y + Theme.S(28), hr.Width - Theme.S(16), Theme.S(22)), Theme.Sub, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            var lines = new List<KeyValuePair<string, bool>>();
            foreach (var rule in _p.Rules.Where(x => x.Screen == screen && !(x.PassToGame && string.IsNullOrEmpty(x.Send) && x.Input != Inputs.WheelUp && x.Input != Inputs.WheelDown)))
                lines.Add(new KeyValuePair<string, bool>(Short(rule), !rule.PassToGame || !string.IsNullOrEmpty(rule.Send)));
            foreach (var w in new[] { Inputs.WheelUp, Inputs.WheelDown })
                if (!_p.Rules.Any(x => x.Screen == screen && x.Input == w))
                    lines.Add(new KeyValuePair<string, bool>(Inputs.Describe(w) + " → " + (index > 0 && !Compact ? "ゲーム本来の動作（スクロール）" : "そのまま"), false));
            lines.Add(new KeyValuePair<string, bool>("他の操作 → そのまま", false));

            int y = r.Y + head + Theme.S(14);
            int lh = Theme.S(Compact ? 26 : 30);
            foreach (var l in lines)
            {
                if (y + lh > r.Bottom - Theme.S(4)) break;
                using (var f = Theme.Font(body, l.Value))
                    TextRenderer.DrawText(g, "・" + l.Key, f, new Rectangle(r.X + Theme.S(14), y, r.Width - Theme.S(22), lh), l.Value ? Theme.Text : Theme.Sub,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                y += lh;
            }
        }
    }
}
