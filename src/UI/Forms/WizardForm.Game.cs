using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using WheelReading.Core;
using WheelReading.Platform;

namespace WheelReading.UI
{
    /// <summary>ウィザード ①：どのゲームで使うか（照準でゲームの画面を選ぶ、または exe ファイルを選ぶ）。</summary>
    partial class WizardForm
    {
        string _exe, _exePath;   // exe 名と、その場所（同じ exe 名の別ゲームと区別するため）
        TextBox _name;
        Label _foundTitle, _foundSub;
        CardPanel _foundCard;

        void BuildGamePage()
        {
            var p = NewPanel();
            var picker = new WindowPicker { Bounds = new Rectangle(Theme.P(0, 0), Theme.S(180, 180)) };
            picker.Picked += OnPicked;
            var s1 = Theme.Label("① 先に、ゲームを起動しておきます。", 13f, Theme.Text, true);
            s1.Bounds = new Rectangle(Theme.P(210, 6), Theme.S(620, 30));
            var s2 = Theme.Label("② 左の「ドラッグする」をマウスで押したまま、\n　 ゲームの画面の上まで動かして離します。", 13f, Theme.Text, true);
            s2.Bounds = new Rectangle(Theme.P(210, 44), Theme.S(620, 62));
            var alt = new FlatBtn("うまくいかない場合：exe ファイルから選ぶ", BtnKind.Secondary, 10.5f) { Bounds = new Rectangle(Theme.P(210, 122), Theme.S(400, 48)) };
            alt.Click += (s, e) => PickExeFile();

            _foundCard = new CardPanel { Bounds = new Rectangle(Theme.P(0, 190), Theme.S(828, 84)) };
            _foundTitle = Theme.Label("未選択", 14f, Theme.Sub, true); _foundTitle.Bounds = new Rectangle(Theme.P(22, 14), Theme.S(780, 32));
            _foundSub = Theme.Label("上の手順で、ゲームを選んでください。", 10.5f, Theme.Sub); _foundSub.Bounds = new Rectangle(Theme.P(22, 48), Theme.S(780, 28));
            _foundCard.Controls.AddRange(new Control[] { _foundTitle, _foundSub });

            var nl = Theme.Label("このゲームの表示名（一覧に表示されます）", 11.5f, Theme.Text, true);
            nl.Bounds = new Rectangle(Theme.P(0, 288), Theme.S(600, 28));
            _name = new TextBox { Font = Theme.Font(14f), Bounds = new Rectangle(Theme.P(0, 318), Theme.S(480, 40)) };

            var privacy = Theme.Label("🔒 調べるのは、照準を離した先のウィンドウ1つだけです。他のアプリは参照しません。", 10f, Theme.Sub);
            privacy.Bounds = new Rectangle(Theme.P(0, 372), Theme.S(828, 26));
            p.Controls.AddRange(new Control[] { picker, s1, s2, alt, _foundCard, nl, _name, privacy });

            _pages.Add(new Page
            {
                Question = "どのゲームで使いますか？",
                Hint = "ゲームの画面を、照準で選びます。",
                Panel = p,
                Validate = () =>
                {
                    if (string.IsNullOrEmpty(_exe)) return "ゲームを選んでください。";
                    if (string.IsNullOrWhiteSpace(_name.Text)) _name.Text = Path.GetFileNameWithoutExtension(_exe);
                    return null;
                }
            });
        }

        /// <summary>編集で開いたとき、登録済みのゲームを表示する。</summary>
        void LoadGame(Profile p)
        {
            _exe = p.ExeName;
            _exePath = p.ExePath;
            _name.Text = p.Name;
            if (string.IsNullOrWhiteSpace(p.ExePath))
                SetFound(p.ExeName, "✔ " + p.ExeName, "⚠ 場所が未登録です。同じ exe 名のゲームと区別するには、もう一度選択してください。", true);
            else
                SetFound(p.ExeName, "✔ " + p.ExeName, "場所：" + Path.GetDirectoryName(p.ExePath) + "（別のゲームにする場合は、もう一度選択）", false);
        }

        void OnPicked(IntPtr hwnd)
        {
            string path = Native.ExePathOf(hwnd);
            string exe = path == null ? null : Path.GetFileName(path);
            if (exe == null)
            {
                SetFound(null, "このゲームの情報を取得できませんでした。管理者権限で動作している可能性があります。", "下の「exe ファイルから選ぶ」を使ってください。", true);
                return;
            }
            string title = Native.TitleOf(hwnd);
            bool elevated = !Native.SelfIsAdmin && Native.IsElevated(hwnd);
            _exePath = path;
            SetFound(exe, "✔ " + exe, "場所：" + Path.GetDirectoryName(path) + (string.IsNullOrWhiteSpace(title) ? "" : "　画面の名前：" + title) +
                (elevated ? "　⚠ 管理者権限で動作しています（後で案内します）" : ""), elevated);
            SuggestName(string.IsNullOrWhiteSpace(title) ? Path.GetFileNameWithoutExtension(exe) : title.Trim());
        }

        void PickExeFile()
        {
            using (var d = new OpenFileDialog { Filter = "ゲームの本体 (*.exe)|*.exe", Title = "ゲームの exe ファイルを選んでください" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string exe = Path.GetFileName(d.FileName);
                _exePath = d.FileName;
                SetFound(exe, "✔ " + exe, "場所：" + Path.GetDirectoryName(d.FileName), false);
                SuggestName(Path.GetFileNameWithoutExtension(exe));
            }
        }

        /// <summary>表示名が空か、前に自動で入れた名前のままなら、選んだゲームの名前を入れる（自分で書いた名前は消さない）。</summary>
        void SuggestName(string name)
        {
            if (!string.IsNullOrWhiteSpace(_name.Text) && _name.Tag as string != "auto") return;
            _name.Text = name;
            _name.Tag = "auto";
        }

        void SetFound(string exe, string title, string sub, bool warn)
        {
            _exe = exe ?? _exe;
            _foundTitle.Text = title;
            _foundTitle.ForeColor = exe == null ? Theme.Red : Theme.Green;
            _foundSub.Text = sub;
            _foundSub.ForeColor = warn ? Theme.Orange : Theme.Sub;
            _foundCard.BorderColor = exe == null ? Theme.Red : Theme.Green;
            _foundCard.BorderWidth = 2;
            _foundCard.Invalidate();
            _error.Text = "";
        }
    }
}
