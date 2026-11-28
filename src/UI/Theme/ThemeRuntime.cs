using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;
using WheelReading.Core;
using WheelReading.Platform;

namespace WheelReading.UI
{
    /// <summary>ダークモードの切り替え（アプリの中だけで使う。アイコン作りのツールには入れない）。</summary>
    static partial class Theme
    {
        /// <summary>Windows の「アプリのモード」がダークか（読めなければライト）。</summary>
        public static bool SystemIsDark()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                    return k?.GetValue("AppsUseLightTheme") is int v && v == 0;
            }
            catch { return false; }
        }

        /// <summary>その部品の下の色（カードの上ならカードの色）。角を丸く描くときの外側に使う。</summary>
        public static Color Surface(Control c)
        {
            var p = c.Parent;
            if (p is CardPanel cp) return cp.Fill;
            return p?.BackColor ?? Bg;
        }

        public static bool WantsDark(string mode) =>
            mode == AppSettings.ThemeDark || (mode != AppSettings.ThemeLight && SystemIsDark());

        static Color[] Palette() => new[]
        {
            Bg, Card, Border, Text, Sub, Accent, AccentLight, Green, GreenLight, Purple, PurpleLight,
            Orange, OrangeLight, Red, Gray, GrayLight, Input, Off, DangerBorder, HoverBorder, KeyWait, PrimaryBg,
        };

        /// <summary>
        /// 色の組を切り替えて、開いている窓を塗り直す。作ったときに覚えた色（文字色・カードの色など）は、
        /// 前の組の同じ役の色を新しい組の色に置きかえる。
        /// </summary>
        public static void Switch(bool dark)
        {
            if (dark == IsDark) return;
            var from = Palette();
            Use(dark);
            var to = Palette();
            var map = new Dictionary<int, Color>();
            // 同じ色が2つの役にあるときは、先に並べた役（カードなど、よく使うほう）で置きかえる
            for (int i = 0; i < from.Length; i++) if (!map.ContainsKey(from[i].ToArgb())) map[from[i].ToArgb()] = to[i];
            foreach (Form f in Application.OpenForms) { Restyle(f, map); TitleBar(f); f.Invalidate(true); }
        }

        static Color M(Dictionary<int, Color> map, Color c) => map != null && map.TryGetValue(c.ToArgb(), out var n) && c.A == 255 ? n : c;

        static void Restyle(Control c, Dictionary<int, Color> map)
        {
            if (c.BackColor != Color.Transparent) c.BackColor = M(map, c.BackColor);
            c.ForeColor = M(map, c.ForeColor);
            if (c is CardPanel cp) { cp.Fill = M(map, cp.Fill); cp.BorderColor = M(map, cp.BorderColor); }
            if (c is Pill pl) { pl.Main = M(map, pl.Main); pl.Light = M(map, pl.Light); }
            StyleNative(c);
            foreach (Control ch in c.Controls) Restyle(ch, map);
        }

        /// <summary>Windows 標準の部品（入力欄・表・リスト・チェック）に今の色をつける。</summary>
        public static void StyleNative(Control c)
        {
            switch (c)
            {
                case TextBox t: t.BackColor = Input; t.ForeColor = Text; t.BorderStyle = BorderStyle.FixedSingle; break;
                case ListBox l: l.BackColor = Input; l.ForeColor = Text; break;
                case NumericUpDown n: n.BackColor = Input; n.ForeColor = Text; break;
                case ComboBox cb: cb.BackColor = Input; cb.ForeColor = Text; break;
                case CheckBox ck: ck.ForeColor = Text; ck.BackColor = Color.Transparent; break;
                case DataGridView g:
                    g.EnableHeadersVisualStyles = false;
                    g.BackgroundColor = Card; g.GridColor = Border; g.BorderStyle = BorderStyle.FixedSingle;
                    g.DefaultCellStyle.BackColor = Input; g.DefaultCellStyle.ForeColor = Text;
                    g.DefaultCellStyle.SelectionBackColor = AccentLight; g.DefaultCellStyle.SelectionForeColor = Text;
                    g.ColumnHeadersDefaultCellStyle.BackColor = Bg; g.ColumnHeadersDefaultCellStyle.ForeColor = Text;
                    g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Bg;
                    g.RowHeadersDefaultCellStyle.BackColor = Bg; g.RowHeadersDefaultCellStyle.SelectionBackColor = AccentLight;
                    g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
                    break;
            }
            if (c.IsHandleCreated && (c is ScrollableControl || c is ListBox || c is TextBox || c is DataGridView || c is ComboBox))
                try { Native.SetWindowTheme(c.Handle, IsDark ? "DarkMode_Explorer" : "Explorer", null); } catch { }
        }

        /// <summary>窓を作ったら呼ぶ：入力欄の色、タイトルバー、スクロールバーを今の見た目に合わせる。</summary>
        public static void Prepare(Form f)
        {
            Restyle(f, null);
            f.HandleCreated += (s, e) => TitleBar(f);
            f.Shown += (s, e) => Restyle(f, null);
        }

        static void TitleBar(Form f)
        {
            if (!f.IsHandleCreated) return;
            int on = IsDark ? 1 : 0;
            try
            {
                if (Native.DwmSetWindowAttribute(f.Handle, 20, ref on, 4) != 0) Native.DwmSetWindowAttribute(f.Handle, 19, ref on, 4);
                // 枠を描き直させる
                Native.SetWindowPos(f.Handle, IntPtr.Zero, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0004 | 0x0010 | 0x0020);
            }
            catch { }
        }

        /// <summary>タスクトレイのメニューの色。</summary>
        public static void StyleMenu(ToolStrip m)
        {
            m.Renderer = new ToolStripProfessionalRenderer(new MenuColors());
            m.BackColor = Card; m.ForeColor = Text;
            foreach (ToolStripItem i in m.Items) { i.ForeColor = Text; i.BackColor = Card; }
        }

        class MenuColors : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground => Card;
            public override Color ImageMarginGradientBegin => Card;
            public override Color ImageMarginGradientMiddle => Card;
            public override Color ImageMarginGradientEnd => Card;
            public override Color MenuBorder => Border;
            public override Color MenuItemBorder => Accent;
            public override Color MenuItemSelected => AccentLight;
            public override Color MenuItemSelectedGradientBegin => AccentLight;
            public override Color MenuItemSelectedGradientEnd => AccentLight;
            public override Color SeparatorDark => Border;
            public override Color SeparatorLight => Card;
        }

    }
}
