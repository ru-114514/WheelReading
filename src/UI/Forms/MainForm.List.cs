using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;
using WheelReading.Core;
using WheelReading.Platform;

namespace WheelReading.UI
{
    /// <summary>メイン画面のうち、登録したゲームの一覧と、登録・編集・削除・書き出し・読み込み。</summary>
    partial class MainForm
    {
        public void Reload()
        {
            _profiles = ProfileStore.LoadAll(_dir);
            GameIcon.Folder = App.RenderMode ? null : Path.Combine(_dir, "icons");   // 画面確認用の書き出しでは保存しない
            GameIcon.Prune(_profiles.Select(p => p.ExePath));
            _engine.SetProfiles(_profiles);
            _list.SuspendLayout();
            foreach (Control c in _list.Controls.Cast<Control>().Where(x => x != _noMatch).ToList()) c.Dispose();
            _list.Controls.Clear();
            if (_profiles.Count == 0)
            {
                var empty = new CardPanel { Size = Theme.S(740, 150), Margin = new Padding(Theme.S(8)) };
                var l = Theme.Label("ゲームが未登録です。\n\n下の「＋ ゲームを登録する」を押して、質問に答えるだけで設定できます。", 12f, Theme.Sub);
                l.Bounds = new Rectangle(Theme.P(24, 20), Theme.S(690, 110));
                empty.Controls.Add(l);
                _list.Controls.Add(empty);
            }
            foreach (var p in ProfileQuery.Sort(_profiles))
            {
                var card = new ProfileCard(p) { Margin = new Padding(Theme.S(8), Theme.S(5), Theme.S(8), Theme.S(5)) };
                card.ToggleChanged += pr => { ProfileStore.Save(_dir, pr); _engine.SetProfiles(_profiles); UpdateWarnings(); UpdateStatus(); };
                card.TryClicked += OpenTry;
                card.EditClicked += EditGame;
                card.AdvancedClicked += AdvancedEdit;
                card.ExportClicked += ExportProfile;
                card.DeleteClicked += DeleteGame;
                _list.Controls.Add(card);
            }
            // 「該当なし」の案内は一覧の中に置く（一覧の裏に隠れないように）
            _noMatch.Margin = new Padding(Theme.S(14), Theme.S(16), 0, 0);
            _list.Controls.Add(_noMatch);
            _list.ResumeLayout();
            UpdateWarnings();
            ApplyFilter();
            UpdateStatus();
            // 開いている「ためす」窓は、読み直した設定に差しかえる（新しく開き直したり、前に出したりはしない）
            if (_try != null && !_try.IsDisposed)
            {
                var same = _profiles.FirstOrDefault(p => p.FilePath == _try.ProfilePath);
                if (same != null) _try.SetProfile(same);
                else { _try.Close(); _try = null; }
            }
        }

        void UpdateWarnings()
        {
            var same = ProfileQuery.SameExe(_profiles);
            foreach (var c in _list.Controls.OfType<ProfileCard>()) c.SetSameExe(same.Contains(c.Profile));
            int on = _profiles.Count(p => p.Enabled);
            _head.Text = _profiles.Count == 0 ? "登録したゲーム" : "登録したゲーム（" + _profiles.Count + "件・ON " + on + "件）";
        }

        void ApplyFilter()
        {
            string q = _search.Text;
            int shown = 0;
            _list.SuspendLayout();
            foreach (var c in _list.Controls.OfType<ProfileCard>())
            {
                // 窓が隠れているあいだは c.Visible が常に false になるため、照合の結果で数える
                bool hit = ProfileQuery.Matches(c.Profile, q);
                c.Visible = hit;
                if (hit) shown++;
            }
            _list.ResumeLayout();
            _noMatch.Visible = !string.IsNullOrWhiteSpace(q) && _profiles.Count > 0 && shown == 0;
            FitCards();
        }

        public void SetSearchForRender(string q) => _search.Text = q;

        void FitCards()
        {
            int w = _list.ClientSize.Width - Theme.S(20);
            foreach (Control c in _list.Controls) c.Width = Math.Max(Theme.S(600), w);
        }

        void AddGame()
        {
            using (var wz = new WizardForm())
            {
                if (wz.ShowDialog(this) != DialogResult.OK) return;
                ProfileStore.Save(_dir, wz.Result);
                _search.Text = "";
                Reload();
                // 「ためす」窓が自動で開くのは、登録した直後の1回だけ。あとは「ためす」を押したときだけ。
                OpenTry(_profiles.FirstOrDefault(p => p.FilePath == wz.Result.FilePath) ?? wz.Result);
            }
        }

        void EditGame(Profile p)
        {
            using (var wz = new WizardForm(p))
            {
                if (wz.ShowDialog(this) != DialogResult.OK) return;
                ProfileStore.Save(_dir, wz.Result);
                Reload();
            }
        }

        void AdvancedEdit(Profile p)
        {
            using (var f = new AdvancedForm(p))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                ProfileStore.Save(_dir, f.Result);
                Reload();
            }
        }

        void DeleteGame(Profile p)
        {
            var r = MessageBox.Show(this, "「" + p.Name + "」の設定を削除しますか？\n（ゲーム本体は削除されません）", "設定の削除",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (r != DialogResult.Yes) return;
            ProfileStore.Delete(p);
            Reload();
        }

        /// <summary>設定を1つのファイルにして書き出す（人に渡したり、別のパソコンに移したりする用）。</summary>
        void ExportProfile(Profile p)
        {
            using (var d = new SaveFileDialog
            {
                Title = "設定を書き出す", Filter = "ホイール読みの設定 (*.json)|*.json",
                FileName = Path.GetFileName(p.FilePath ?? (p.Name + ".json")),
            })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try { File.WriteAllText(d.FileName, ProfileStore.ToJson(ProfileQuery.ForExport(p)), new System.Text.UTF8Encoding(false)); }   // 場所（フォルダ名）は書き出さない
                catch (Exception ex) { MessageBox.Show(this, "書き出せませんでした。\n" + ex.Message, "設定を書き出す", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            }
        }

        /// <summary>
        /// 書き出した設定（.json）を読み込んで、一覧に足す。
        /// 人から受け取ったファイルは中身（反応する exe 名）が正しいとは限らないので、OFF で足して、確かめてから ON にしてもらう。
        /// </summary>
        void ImportProfile()
        {
            using (var d = new OpenFileDialog { Title = "設定を読み込む", Filter = "ホイール読みの設定 (*.json)|*.json", Multiselect = true })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                var bad = new List<string>();
                var added = new List<Profile>();
                foreach (var f in d.FileNames)
                {
                    try
                    {
                        var p = ProfileQuery.ForImport(File.ReadAllText(f, System.Text.Encoding.UTF8), f);
                        if (p == null) { bad.Add(Path.GetFileName(f)); continue; }
                        ProfileStore.Save(_dir, p);
                        added.Add(p);
                    }
                    catch { bad.Add(Path.GetFileName(f)); }
                }
                _search.Text = "";
                Reload();
                MessageBox.Show(this, ImportMessage(added, bad), "設定を読み込む", MessageBoxButtons.OK,
                    bad.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
        }

        static string ImportMessage(List<Profile> added, List<string> bad)
        {
            const int MaxLines = 10;
            var sb = new System.Text.StringBuilder();
            if (added.Count > 0)
            {
                sb.Append(added.Count + "件を読み込みました。読み込んだ設定は、まだ OFF です。\n\n");
                foreach (var p in added.Take(MaxLines)) sb.Append("・" + p.Name + "　→　反応する exe 名：" + p.ExeName + "\n");
                if (added.Count > MaxLines) sb.Append("・ほか " + (added.Count - MaxLines) + "件\n");
                sb.Append("\nexe 名がそのゲームのものか確かめてから、一覧で ON にしてください。\n（ブラウザなど別のアプリの名前になっていると、そのアプリで動いてしまいます）");
            }
            if (bad.Count > 0)
            {
                if (sb.Length > 0) sb.Append("\n\n");
                sb.Append("読めなかったファイル：\n" + string.Join("\n", bad.Take(MaxLines)));
                if (bad.Count > MaxLines) sb.Append("\nほか " + (bad.Count - MaxLines) + "件");
            }
            return sb.ToString();
        }

        void OpenTry(Profile p)
        {
            if (_try != null && !_try.IsDisposed) _try.Close();
            _try = new TryForm(_engine, p);
            _try.Show();
        }
    }
}
