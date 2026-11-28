using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WheelReading.UI
{
    static partial class Theme
    {
        // アイコンの色は見た目（ライト／ダーク）で変えない。exe とタスクトレイで同じ絵にするため。
        public static readonly Color IconBlue = Color.FromArgb(47, 111, 235);
        public static readonly Color IconGreen = Color.FromArgb(30, 150, 90);
        public static readonly Color IconGray = Color.FromArgb(150, 150, 150);

        public static bool IsDark { get; private set; }
        public static Color Bg { get; private set; }
        public static Color Card { get; private set; }
        public static Color Border { get; private set; }
        public static Color Text { get; private set; }
        public static Color Sub { get; private set; }
        public static Color Accent { get; private set; }
        public static Color AccentLight { get; private set; }
        public static Color Green { get; private set; }
        public static Color GreenLight { get; private set; }
        public static Color Purple { get; private set; }
        public static Color PurpleLight { get; private set; }
        public static Color Orange { get; private set; }
        public static Color OrangeLight { get; private set; }
        public static Color Red { get; private set; }
        public static Color Gray { get; private set; }
        public static Color GrayLight { get; private set; }
        /// <summary>入力欄の背景。</summary>
        public static Color Input { get; private set; }
        /// <summary>OFF のスイッチ、まだの段階の点。</summary>
        public static Color Off { get; private set; }
        public static Color DangerBorder { get; private set; }
        public static Color HoverBorder { get; private set; }
        /// <summary>キーを待っている箱の背景。</summary>
        public static Color KeyWait { get; private set; }
        /// <summary>目立つボタンの地の色（白い文字が読める濃さ）。</summary>
        public static Color PrimaryBg { get; private set; }

        static Theme() { Use(false); }

        /// <summary>色の組を切り替える。画面の作り直しは呼んだ側で行う。</summary>
        public static void Use(bool dark)
        {
            IsDark = dark;
            if (!dark)
            {
                Bg = Color.FromArgb(246, 244, 240); Card = Color.FromArgb(255, 255, 255); Border = Color.FromArgb(224, 218, 208);
                Text = Color.FromArgb(40, 40, 40); Sub = Color.FromArgb(105, 105, 105);
                Accent = Color.FromArgb(47, 111, 235); AccentLight = Color.FromArgb(230, 238, 253);
                Green = Color.FromArgb(30, 150, 90); GreenLight = Color.FromArgb(225, 244, 233);
                Purple = Color.FromArgb(124, 77, 204); PurpleLight = Color.FromArgb(239, 232, 251);
                Orange = Color.FromArgb(210, 115, 0); OrangeLight = Color.FromArgb(255, 241, 220);
                Red = Color.FromArgb(205, 60, 60); Gray = Color.FromArgb(150, 150, 150); GrayLight = Color.FromArgb(236, 236, 236);
                Input = Color.FromArgb(255, 255, 255); Off = Color.FromArgb(200, 200, 200);
                DangerBorder = Color.FromArgb(235, 190, 190); HoverBorder = Color.FromArgb(160, 185, 235); KeyWait = Color.FromArgb(255, 252, 230); PrimaryBg = Accent;
            }
            else
            {
                Bg = Color.FromArgb(30, 31, 34); Card = Color.FromArgb(43, 45, 49); Border = Color.FromArgb(68, 71, 77);
                Text = Color.FromArgb(232, 232, 234); Sub = Color.FromArgb(165, 167, 172);
                Accent = Color.FromArgb(98, 152, 255); AccentLight = Color.FromArgb(37, 52, 82);
                Green = Color.FromArgb(76, 194, 128); GreenLight = Color.FromArgb(30, 58, 43);
                Purple = Color.FromArgb(172, 135, 240); PurpleLight = Color.FromArgb(52, 42, 74);
                Orange = Color.FromArgb(240, 162, 64); OrangeLight = Color.FromArgb(70, 52, 28);
                Red = Color.FromArgb(240, 110, 110); Gray = Color.FromArgb(135, 137, 142); GrayLight = Color.FromArgb(56, 58, 63);
                Input = Color.FromArgb(36, 38, 41); Off = Color.FromArgb(88, 91, 97);
                DangerBorder = Color.FromArgb(120, 60, 60); HoverBorder = Color.FromArgb(70, 100, 160); KeyWait = Color.FromArgb(64, 58, 34); PrimaryBg = Color.FromArgb(46, 98, 206);
            }
        }

        static readonly string FontName = PickFont();

        static string PickFont()
        {
            foreach (var n in new[] { "Yu Gothic UI", "Meiryo UI", "MS UI Gothic" })
                using (var f = new Font(n, 10f))
                    if (f.Name == n) return n;
            return SystemFonts.DefaultFont.Name;
        }

        public static Font Font(float pt, bool bold = false) =>
            new Font(FontName, pt, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point);

        /// <summary>画面の拡大率（96dpi = 1.0）。</summary>
        public static readonly float Scale = GetScale();

        static float GetScale()
        {
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96f;
        }

        public static int S(int px) => (int)Math.Round(px * Scale);
        public static Size S(int w, int h) => new Size(S(w), S(h));
        public static Point P(int x, int y) => new Point(S(x), S(y));

        public static GraphicsPath Round(Rectangle r, int radius)
        {
            int d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        /// <summary>画面ごとの色（最初の画面＝緑、次＝紫、その先＝オレンジ）。</summary>
        public static void ScreenColors(int index, out Color main, out Color light)
        {
            if (index <= 0) { main = Green; light = GreenLight; }
            else if (index == 1) { main = Purple; light = PurpleLight; }
            else { main = Orange; light = OrangeLight; }
        }

        public static void Smooth(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        }

        public static Label Label(string text, float pt, Color color, bool bold = false)
        {
            return new Label
            {
                Text = text, Font = Font(pt, bold), ForeColor = color, AutoSize = false,
                BackColor = Color.Transparent, UseMnemonic = false,
            };
        }

        /// <summary>アプリのアイコン（マウスと下向き矢印）を描く。</summary>
        public static Icon MakeIcon(Color color)
        {
            using (var bmp = DrawIcon(32, color)) return Icon.FromHandle(bmp.GetHicon());
        }

        /// <summary>アイコンの絵（32px で設計し、任意の大きさに拡大縮小して描く）。タスクトレイと exe で同じ絵を使う。</summary>
        public static Bitmap DrawIcon(int size, Color color)
        {
            var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                Smooth(g);
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.ScaleTransform(size / 32f, size / 32f);
                using (var b = new SolidBrush(color))
                using (var path = new GraphicsPath())
                {
                    // 角丸の四角（float で描いて、拡大してもなめらかにする）
                    float x = 1, y = 1, w = 30, h = 30, d = 14;
                    path.AddArc(x, y, d, d, 180, 90);
                    path.AddArc(x + w - d, y, d, d, 270, 90);
                    path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
                    path.AddArc(x, y + h - d, d, d, 90, 90);
                    path.CloseFigure();
                    g.FillPath(b, path);
                }
                using (var w = new Pen(Color.White, 2.4f))
                using (var path = Round(new Rectangle(8, 5, 13, 20), 6))
                {
                    g.DrawPath(w, path);
                    g.DrawLine(w, 14.5f, 8, 14.5f, 13);
                }
                using (var wb = new SolidBrush(Color.White))
                    g.FillPolygon(wb, new[] { new PointF(21, 19), new PointF(29, 19), new PointF(25, 27) });
            }
            return bmp;
        }

        /// <summary>複数の大きさを入れた .ico を書く（256px は PNG、それ未満はどこでも読めるビットマップ形式）。</summary>
        public static void WriteIco(string path, Color color, params int[] sizes)
        {
            var pngs = new System.Collections.Generic.List<byte[]>();
            foreach (int s in sizes)
                using (var bmp = DrawIcon(s, color))
                using (var ms = new System.IO.MemoryStream())
                {
                    if (s >= 256) bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                    else WriteDib(ms, bmp);
                    pngs.Add(ms.ToArray());
                }
            using (var fs = System.IO.File.Create(path))
            using (var w = new System.IO.BinaryWriter(fs))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                    w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                    w.Write((byte)0); w.Write((byte)0);
                    w.Write((short)1); w.Write((short)32);
                    w.Write(pngs[i].Length); w.Write(offset);
                    offset += pngs[i].Length;
                }
                foreach (var p in pngs) w.Write(p);
            }
        }

        /// <summary>アイコン用の 32bit ビットマップ（BITMAPINFOHEADER＋下から上の BGRA＋AND マスク）。</summary>
        static void WriteDib(System.IO.Stream s, Bitmap bmp)
        {
            int n = bmp.Width;
            var w = new System.IO.BinaryWriter(s);
            w.Write(40); w.Write(n); w.Write(n * 2);      // 高さは XOR＋AND の2枚分
            w.Write((short)1); w.Write((short)32);
            w.Write(0); w.Write(0); w.Write(0); w.Write(0); w.Write(0); w.Write(0);
            for (int y = n - 1; y >= 0; y--)
                for (int x = 0; x < n; x++)
                {
                    var c = bmp.GetPixel(x, y);
                    w.Write(c.B); w.Write(c.G); w.Write(c.R); w.Write(c.A);
                }
            int maskRow = ((n + 31) / 32) * 4;
            w.Write(new byte[maskRow * n]);                 // 透明度はアルファで表すので、マスクは全部 0
            w.Flush();
        }
    }
}
