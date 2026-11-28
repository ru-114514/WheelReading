using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using WheelReading.Platform;

namespace WheelReading.UI
{
    /// <summary>
    /// 一覧のカードに出すゲームのアイコン。覚えた exe の場所からアイコンを取り出す。
    /// 場所を覚えていない・見つからない・アイコンがないときは、共通の絵（窓の形）を描く。OFF のときは薄く表示する。
    /// </summary>
    class GameIcon : Control
    {
        // 取り出したアイコンは、起動しているあいだ覚えておく（一覧を作り直すたびにファイルを読まない）
        static readonly Dictionary<string, Bitmap> Cache = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        Bitmap _img;
        bool _dim;

        public GameIcon()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Size = Theme.S(40, 40);
        }

        public bool Dimmed { get => _dim; set { if (_dim == value) return; _dim = value; Invalidate(); } }

        /// <summary>アイコンを取り出せたか（取り出せなければ共通の絵）。</summary>
        public bool HasIcon => _img != null;

        public void Load(string exePath)
        {
            _img = null;
            if (!string.IsNullOrWhiteSpace(exePath) && !Cache.TryGetValue(exePath, out _img))
            {
                _img = Native.IconOf(exePath, Theme.S(40));
                if (_img != null) Cache[exePath] = _img;   // 見つからなかったときは覚えない（あとでゲームを戻したら出るように）
            }
            Invalidate();
        }

        /// <summary>画面確認用：その場所のアイコンを先に入れておく（ファイルがなくても絵を確かめられるように）。</summary>
        internal static void SeedForRender(string exePath, Bitmap img) { if (img != null) Cache[exePath] = img; }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Theme.Smooth(g);
            g.Clear(Theme.Surface(this));
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            if (_img != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                if (!_dim) g.DrawImage(_img, r);
                else
                    using (var ia = new ImageAttributes())
                    {
                        ia.SetColorMatrix(new ColorMatrix { Matrix33 = 0.4f });
                        g.DrawImage(_img, r, 0, 0, _img.Width, _img.Height, GraphicsUnit.Pixel, ia);
                    }
                return;
            }
            // 共通の絵：角の丸い四角の中に、小さな窓（タイトルバーつき）
            Color fill = _dim ? Theme.GrayLight : Theme.AccentLight, line = _dim ? Theme.Gray : Theme.Accent;
            var box = Rectangle.Inflate(r, -1, -1);
            using (var path = Theme.Round(box, Theme.S(8)))
            using (var b = new SolidBrush(fill))
                g.FillPath(b, path);
            var win = new Rectangle(box.X + box.Width / 5, box.Y + box.Height / 4, box.Width * 3 / 5, box.Height / 2);
            using (var p = new Pen(line, Math.Max(1.5f, Theme.S(2))))
            using (var b = new SolidBrush(line))
            {
                g.DrawRectangle(p, win);
                g.FillRectangle(b, win.X, win.Y, win.Width, Math.Max(2, win.Height / 4));
            }
        }
    }
}
