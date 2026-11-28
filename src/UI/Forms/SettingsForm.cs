using System;
using System.Drawing;
using System.Windows.Forms;
using WheelReading.Core;

namespace WheelReading.UI
{
    /// <summary>アプリ全体の設定。押したらすぐ反映する（保存ボタンはない）。</summary>
    class SettingsForm : Form
    {
        readonly AppSettings _s;
        readonly Action _changed;
        readonly ChoiceCard[] _themes;
        readonly Label _startupNote;
        readonly Toggle _startup;

        readonly Func<string> _hotkeyStatus;
        Label _hkNote;
        HotkeyBox _hkReset, _hkPause;

        /// <param name="hotkeyStatus">登録できなかったショートカットの説明（なければ null）。</param>
        /// <param name="suspendHotkeys">キーを受け付けているあいだ、登録済みのショートカットを外す（true）／戻す（false）。</param>
        public SettingsForm(AppSettings s, Func<string> hotkeyStatus, Action changed, Action<bool> suspendHotkeys)
        {
            _s = s; _changed = changed; _hotkeyStatus = hotkeyStatus;
            Text = "設定";
            Font = Theme.Font(10.5f);
            BackColor = Theme.Bg;
            Icon = App.AppIcon;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            ClientSize = Theme.S(640, 760);
            StartPosition = FormStartPosition.CenterParent;

            var head = Theme.Label("設定", 17f, Theme.Text, true);
            head.Bounds = new Rectangle(Theme.P(24, 14), Theme.S(400, 38));
            var hint = Theme.Label("変更はすぐに反映されます。", 10f, Theme.Sub);
            hint.Bounds = new Rectangle(Theme.P(26, 52), Theme.S(560, 22));
            Controls.AddRange(new Control[] { head, hint });

            int y = 84;
            // 1. スタートアップ
            _startup = AddToggle(ref y, "Windows の起動時に自動で起動する",
                "通知領域（画面右下）に常駐した状態で起動します。ウィンドウは開きません。",
                !App.RenderMode && Startup.IsEnabled(Application.ExecutablePath), on =>
                {
                    if (App.RenderMode) return;
                    if (!Startup.Set(on, Application.ExecutablePath))
                        MessageBox.Show(this, "切り替えに失敗しました。", "設定", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    UpdateStartupNote();
                }, out _startupNote);
            UpdateStartupNote();

            // 2. 見た目
            var tc = new CardPanel { Bounds = new Rectangle(Theme.P(20, y), Theme.S(600, 146)) };
            var tt = Theme.Label("見た目", 12.5f, Theme.Text, true);
            tt.Bounds = new Rectangle(Theme.P(20, 12), Theme.S(400, 28));
            tc.Controls.Add(tt);
            string[] ids = { AppSettings.ThemeSystem, AppSettings.ThemeLight, AppSettings.ThemeDark };
            string[] names = { "自動", "ライト", "ダーク" };
            string[] descs = { "Windows と同じ", "常に明るい表示", "常に暗い表示" };
            _themes = new ChoiceCard[3];
            for (int i = 0; i < 3; i++)
            {
                var c = new ChoiceCard(names[i], descs[i]) { Bounds = new Rectangle(Theme.P(16 + i * 192, 46), Theme.S(184, 86)), Tag2 = ids[i], Selected = s.Theme == ids[i] };
                c.Click += (o, e) =>
                {
                    var me = (ChoiceCard)o;
                    foreach (var x in _themes) if (x != me) x.Selected = false;
                    me.Selected = true;
                    if (_s.Theme == (string)me.Tag2) return;
                    _s.Theme = (string)me.Tag2;
                    _changed();
                };
                _themes[i] = c;
                tc.Controls.Add(c);
            }
            Controls.Add(tc);
            y += 146 + 12;

            // 3. ×ボタン
            AddToggle(ref y, "×で閉じても通知領域に常駐する",
                "OFF にすると、×でアプリを終了します。",
                s.CloseToTray, on => { _s.CloseToTray = on; _changed(); }, out _, false);

            // 4. お知らせ
            AddToggle(ref y, "ゲームの検出時に通知する",
                "画面右下に表示します（起動後、ゲームごとに1回）。",
                s.NotifyOnDetect, on => { _s.NotifyOnDetect = on; _changed(); }, out _, false);

            // 5. ショートカットキー（組み合わせは自由に変えられる）
            var hc = new CardPanel { Bounds = new Rectangle(Theme.P(20, y), Theme.S(600, 196)) };
            var ht = new Toggle { Location = Theme.P(20, 32), On = s.Hotkeys };
            var hl = Theme.Label("ショートカットキーを使う", 12f, Theme.Text, true);
            hl.Bounds = new Rectangle(Theme.P(112, 12), Theme.S(330, 28));
            var hd = Theme.Label("欄をクリックして、使いたいキーを押します。", 10f, Theme.Sub);
            hd.Bounds = new Rectangle(Theme.P(114, 42), Theme.S(470, 24));
            var def = new FlatBtn("既定に戻す", BtnKind.Secondary, 9.5f) { Bounds = new Rectangle(Theme.P(458, 10), Theme.S(124, 32)) };
            var l1 = Theme.Label("通常画面に戻す", 10.5f, Theme.Text, true);
            l1.Bounds = new Rectangle(Theme.P(114, 74), Theme.S(200, 40)); l1.TextAlign = ContentAlignment.MiddleLeft;
            _hkReset = new HotkeyBox { Bounds = new Rectangle(Theme.P(322, 74), Theme.S(260, 40)), Code = s.ResetHotkey };
            var l2 = Theme.Label("一時停止・再開", 10.5f, Theme.Text, true);
            l2.Bounds = new Rectangle(Theme.P(114, 120), Theme.S(200, 40)); l2.TextAlign = ContentAlignment.MiddleLeft;
            _hkPause = new HotkeyBox { Bounds = new Rectangle(Theme.P(322, 120), Theme.S(260, 40)), Code = s.PauseHotkey };
            _hkNote = Theme.Label("", 9.5f, Theme.Orange);
            _hkNote.Bounds = new Rectangle(Theme.P(20, 166), Theme.S(570, 24));
            _hkNote.AutoEllipsis = true;
            hc.Controls.AddRange(new Control[] { ht, hl, hd, def, l1, _hkReset, l2, _hkPause, _hkNote });
            Controls.Add(hc);
            y += 196 + 12;

            _hkReset.Validate = code => code != 0 && code == _hkPause.Code ? "「一時停止・再開」と同じキーです。別のキーにしてください。" : null;
            _hkPause.Validate = code => code != 0 && code == _hkReset.Code ? "「通常画面に戻す」と同じキーです。別のキーにしてください。" : null;
            foreach (var box in new[] { _hkReset, _hkPause })
            {
                box.CapturingChanged += on =>
                {
                    if (App.RenderMode) return;
                    suspendHotkeys(on);   // 受付中は、今のショートカットに横取りされないよう外す
                    if (!on) UpdateHotkeyNote();
                };
                box.ErrorChanged += msg => { if (msg != null) { _hkNote.Text = "⚠ " + msg; _hkNote.ForeColor = Theme.Orange; } };
                box.CodeChanged += (o, e) => SaveHotkeys();
            }
            ht.Changed += (o, e) => { _s.Hotkeys = ht.On; _hkReset.Enabled = _hkPause.Enabled = def.Enabled = ht.On; _changed(); UpdateHotkeyNote(); };
            _hkReset.Enabled = _hkPause.Enabled = def.Enabled = s.Hotkeys;
            def.Click += (o, e) => { _hkReset.Code = Hotkey.DefaultReset; _hkPause.Code = Hotkey.DefaultPause; SaveHotkeys(); };
            UpdateHotkeyNote();
            // 下の段
            var folder = new FlatBtn("📂 設定フォルダを開く", BtnKind.Secondary, 10.5f) { Bounds = new Rectangle(Theme.P(20, y + 4), Theme.S(230, 44)) };
            folder.Click += (o, e) => App.OpenFolder(AppContext.BaseDirectory);
            var ver = Theme.Label("ホイール読み　バージョン " + App.Version, 9.5f, Theme.Sub);
            ver.Bounds = new Rectangle(Theme.P(262, y + 14), Theme.S(200, 24));   // 閉じる（x=480）と重ならないよう 462 で止める
            ver.AutoEllipsis = true;
            var close = new FlatBtn("閉じる", BtnKind.Primary, 12f) { Bounds = new Rectangle(Theme.P(480, y + 2), Theme.S(140, 48)) };
            close.Click += (o, e) => Close();
            Controls.AddRange(new Control[] { folder, ver, close });
            AcceptButton = close; CancelButton = close;
            // 画面が小さいときは、はみ出さないよう縦にスクロールできるようにする（--render のときは結果がそろうよう主モニターで測る）
            var screen = App.RenderMode ? Screen.PrimaryScreen : Screen.FromPoint(Cursor.Position);
            int want = Theme.S(y + 66), max = (int)(screen.WorkingArea.Height * 0.9) - (Height - ClientSize.Height);
            AutoScroll = want > max;
            ClientSize = new Size(Theme.S(640) + (AutoScroll ? SystemInformation.VerticalScrollBarWidth : 0), Math.Min(want, max));

            Theme.Prepare(this);
        }

        /// <summary>画面の確認用：キー欄に組み合わせを押したことにする。</summary>
        internal string SimulateHotkey(bool reset, Keys keys)
        {
            var box = reset ? _hkReset : _hkPause;
            box.Focus();
            box.Simulate(keys);
            return Hotkey.Describe(reset ? _s.ResetHotkey : _s.PauseHotkey) + " / note=" + _hkNote.Text;
        }

        void SaveHotkeys()
        {
            _s.ResetHotkey = _hkReset.Code;
            _s.PauseHotkey = _hkPause.Code;
            _changed();
            UpdateHotkeyNote();
        }

        void UpdateHotkeyNote()
        {
            if (_hkNote == null) return;
            string problem = _s.Hotkeys ? _hotkeyStatus?.Invoke() : null;
            _hkNote.Text = problem != null ? "⚠ " + problem : "";
            _hkNote.ForeColor = Theme.Orange;
        }

        Toggle AddToggle(ref int y, string title, string desc, bool on, Action<bool> changed, out Label note, bool withNote = true)
        {
            int h = withNote ? 100 : 80;
            var card = new CardPanel { Bounds = new Rectangle(Theme.P(20, y), Theme.S(600, h)) };
            var t = new Toggle { Location = Theme.P(20, withNote ? 32 : 23), On = on };
            var l = Theme.Label(title, 12f, Theme.Text, true);
            l.Bounds = new Rectangle(Theme.P(112, 12), Theme.S(470, 28));
            var d = Theme.Label(desc, 10f, Theme.Sub);
            d.Bounds = new Rectangle(Theme.P(114, 42), Theme.S(470, 24));
            note = Theme.Label("", 9.5f, Theme.Orange);
            note.Bounds = new Rectangle(Theme.P(114, 68), Theme.S(470, 24));
            t.Changed += (s, e) => changed(t.On);
            card.Controls.AddRange(new Control[] { t, l, d, note });
            Controls.Add(card);
            y += h + 12;
            return t;
        }

        void UpdateStartupNote()
        {
            if (_startupNote == null) return;
            if (App.RenderMode) { _startupNote.Text = ""; return; }   // 画面確認用の書き出しは、この PC の登録に左右されないようにする
            string exe = Application.ExecutablePath;
            if (Startup.IsStale(exe) && !Startup.IsEnabled(exe))
            {
                _startupNote.Text = "⚠ 以前の保存場所のまま登録されています。ON にすると現在の場所に更新します。";
                _startupNote.ForeColor = Theme.Orange;
            }
            else if (Startup.IsEnabled(exe))
            {
                _startupNote.Text = "フォルダを移動・削除する前に、ここを OFF にしてください。";
                _startupNote.ForeColor = Theme.Sub;
            }
            else _startupNote.Text = "";
        }
    }
}
