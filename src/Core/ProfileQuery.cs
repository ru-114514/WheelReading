using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace WheelReading.Core
{
    /// <summary>登録したゲームの一覧を、さがす・並べる・注意を出すための決まり（画面から切り離してテストする）。</summary>
    public static class ProfileQuery
    {
        /// <summary>名前か exe 名に、入れた文字が入っているか（大文字小文字・全角半角のちがいは気にしない）。</summary>
        public static bool Matches(Profile p, string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return true;
            string q = Norm(query);
            foreach (var word in q.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                if (!Norm(p.Name).Contains(word) && !Norm(p.ExeName).Contains(word)) return false;
            return true;
        }

        static string Norm(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            // 全角英数・全角スペースを半角に、カタカナはそのまま
            var chars = s.Select(c => c == '　' ? ' ' : (c >= '！' && c <= '～' ? (char)(c - 0xFEE0) : c)).ToArray();
            return new string(chars).ToLowerInvariant();
        }

        /// <summary>並べ方：ON のゲームを先に、そのあと名前順。</summary>
        public static List<Profile> Sort(IEnumerable<Profile> list) =>
            list.OrderBy(p => p.Enabled ? 0 : 1)
                .ThenBy(p => p.Name ?? "", StringComparer.CurrentCultureIgnoreCase)
                .ToList();

        static string Key(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return "";
            try { return Path.GetFullPath(path.Trim()).ToLowerInvariant(); } catch { return path.Trim().ToLowerInvariant(); }
        }

        /// <summary>
        /// 前に出ている exe（フルパス）に合うゲームを選ぶ。
        /// ① 場所まで同じゲーム → ② 場所を覚えていない（または覚えた場所にもう exe がない）同じ exe 名のゲーム。
        /// 場所を覚えていて、その場所に exe があるゲームは、別の場所の同名 exe には反応しない。
        /// </summary>
        public static Profile FindMatch(IEnumerable<Profile> list, string fullPath, Func<string, bool> exists)
        {
            if (string.IsNullOrEmpty(fullPath)) return null;
            string name = Path.GetFileName(fullPath), key = Key(fullPath);
            var same = list.Where(p => p.Enabled && string.Equals(p.ExeName, name, StringComparison.OrdinalIgnoreCase)).ToList();
            return same.FirstOrDefault(p => Key(p.ExePath) == key)
                ?? same.FirstOrDefault(p => string.IsNullOrWhiteSpace(p.ExePath) || !exists(p.ExePath));
        }

        /// <summary>
        /// ON のゲームの中で、区別できないもの（片方しか効かない）。
        /// exe 名が同じでも、場所がちがえば区別できる。場所を覚えていないもの同士、または場所まで同じもの同士が対象。
        /// </summary>
        public static HashSet<Profile> SameExe(IEnumerable<Profile> list)
        {
            var on = list.Where(p => p.Enabled && !string.IsNullOrEmpty(p.ExeName)).ToList();
            return new HashSet<Profile>(on
                .GroupBy(p => p.ExeName.ToLowerInvariant() + "|" + Key(p.ExePath))
                .Where(g => g.Count() > 1)
                .SelectMany(g => g));
        }

        /// <summary>人に渡す用の写し（exe の場所は外す）。</summary>
        public static Profile ForExport(Profile p)
        {
            var json = ProfileStore.ToJson(p);
            var c = ProfileStore.FromJson(json);
            c.ExePath = null;
            return c;
        }

        /// <summary>
        /// 人から受け取った設定（.json の中身）を、一覧に足す形にする。読めない・中身が足りないときは null。
        /// 中身を確かめるまで動かないよう OFF にし、作った人の PC の exe の場所と保存先は捨てる。
        /// </summary>
        public static Profile ForImport(string json, string fileName)
        {
            Profile p;
            try { p = ProfileStore.FromJson(json); }
            catch { return null; }
            if (p == null || string.IsNullOrWhiteSpace(p.ExeName) || p.Screens.Count == 0) return null;
            if (string.IsNullOrWhiteSpace(p.Name)) p.Name = Path.GetFileNameWithoutExtension(fileName);
            p.Enabled = false;
            p.ExePath = null;
            p.FilePath = null;   // 自分の profiles フォルダに新しく保存する
            return p;
        }
    }
}
