using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using WheelReading.Platform;

namespace WheelReading.UI
{
    /// <summary>
    /// 一覧のカードに出すゲームのアイコン。覚えた exe の場所からアイコンを取り出す。
    /// exe 以外の名前（.log・.bin など）で動いていて、そこから取り出せないときは、同じフォルダの同じ名前の .exe から取り出す。
    /// exe がないときは、前に保存したアイコン（profiles\icons）を使う。それもなければ、共通の絵（窓の形）を描く。OFF のときは薄く表示する。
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

        /// <summary>
        /// 取り出したアイコンを保存するフォルダ（profiles\icons）。null なら保存しない。
        /// main.bin のように、ゲームを遊んでいるあいだだけ現れる exe があるため、一度読めたアイコンを残しておく。
        /// </summary>
        public static string Folder { get; set; }

        // この起動中に、exe から取り出し直した場所（保存し直すのは1回だけ）
        static readonly HashSet<string> Fresh = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public void Load(string exePath)
        {
            _img = Get(exePath);
            Invalidate();
        }

        /// <summary>
        /// ゲームを見つけたときに呼ぶ。exe からアイコンを取り出して保存する。
        /// この起動中に初めて取り出せたら true（一覧のカードを描き直す）。
        /// </summary>
        public static bool Remember(string exePath)
        {
            if (string.IsNullOrWhiteSpace(exePath) || Fresh.Contains(exePath)) return false;
            return Extract(exePath) != null;
        }

        static Bitmap Get(string exePath)
        {
            if (string.IsNullOrWhiteSpace(exePath)) return null;
            if (Cache.TryGetValue(exePath, out var img)) return img;
            img = Extract(exePath);
            if (img != null) return img;
            // exe が今はない（ゲームを閉じている・ドライブを外している）ときは、前に保存したアイコンを使う
            string f = FileFor(exePath);
            if (f == null || !File.Exists(f)) return null;   // 見つからなかったときは覚えない（あとでゲームを戻したら出るように）
            try
            {
                using (var saved = Image.FromFile(f)) img = new Bitmap(saved);   // 写してから閉じる（ファイルをつかんだままにしない）
            }
            catch { return null; }
            Cache[exePath] = img;
            return img;
        }

        static Bitmap Extract(string exePath)
        {
            var img = File.Exists(exePath) ? Native.IconOf(exePath, Theme.S(40)) : null;
            // DC2SCDL.log のように exe 以外の名前で動くゲームは、アイコンが起動役の exe（同じフォルダの同じ名前）にあることが多い
            string sibling = Path.ChangeExtension(exePath, ".exe");
            if (img == null && !string.Equals(sibling, exePath, StringComparison.OrdinalIgnoreCase) && File.Exists(sibling))
                img = Native.IconOf(sibling, Theme.S(40));
            if (img == null) return null;
            Cache[exePath] = img;
            Fresh.Add(exePath);
            string f = FileFor(exePath);
            if (f != null)
                try { Directory.CreateDirectory(Folder); img.Save(f, ImageFormat.Png); }
                catch { }   // 保存できなくても、表示はできる
            return img;
        }

        /// <summary>保存するファイルの名前。場所そのものはファイル名に出さない（ハッシュの先頭16文字）。</summary>
        public static string FileFor(string exePath)
        {
            if (Folder == null || string.IsNullOrWhiteSpace(exePath)) return null;
            using (var sha = SHA256.Create())
            {
                var h = sha.ComputeHash(Encoding.UTF8.GetBytes(exePath.ToLowerInvariant()));
                return Path.Combine(Folder, BitConverter.ToString(h, 0, 8).Replace("-", "").ToLowerInvariant() + ".png");
            }
        }

        /// <summary>登録から消えたゲームのアイコンを消す。</summary>
        public static void Prune(IEnumerable<string> exePaths)
        {
            if (Folder == null || !Directory.Exists(Folder)) return;
            var keep = new HashSet<string>(exePaths.Select(FileFor).Where(x => x != null), StringComparer.OrdinalIgnoreCase);
            foreach (var f in Directory.GetFiles(Folder, "*.png"))
                if (!keep.Contains(f)) try { File.Delete(f); } catch { }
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
