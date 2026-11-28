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
    /// <summary>メイン画面：状態の表示と全体の配置。通知領域・ショートカットは MainForm.Tray.cs、一覧は MainForm.List.cs。</summary>
    partial class MainForm : Form
    {
        const int HotkeyReset = 0x5742, HotkeyPause = 0x5743;
        readonly string _dir;
        readonly AppSettings _settings;
        readonly Engine _engine;
        List<Profile> _profiles = new List<Profile>();

        readonly CardPanel _status;
        readonly Label _statusMain, _statusSub;
        readonly StatusDot _dot;
        readonly FlatBtn _pauseBtn, _resetBtn;
        readonly CardPanel _elev;
        readonly Label _head, _noMatch;
        readonly TextBox _search;
        readonly FlatBtn _import;
        readonly FlowLayoutPanel _list;
        readonly FlatBtn _add;
        readonly HashSet<string> _notified = new HashSet<string>(StringComparer.OrdinalIgnoreCase);   // ファイルの場所で覚える（読み直しても同じゲーム）
        bool _reallyExit, _startHidden;
        readonly GlobalHotkeys _hotkeys = new GlobalHotkeys();
        string _hotkeyProblem;   // 登録できなかったショートカットの説明
        TryForm _try;

        public Engine Engine => _engine;

        public MainForm(string profileDir, AppSettings settings, bool startHidden)
        {
            _dir = profileDir;
            _settings = settings;
            _startHidden = startHidden && !App.RenderMode;
            Text = "ホイール読み ― どうしてもクリックしたくないアナタへ";
            Font = Theme.Font(11f);
            BackColor = Theme.Bg;
            Icon = App.AppIcon;
            ClientSize = Theme.S(820, 760);
            MinimumSize = SizeFromClientSize(Theme.S(820, 560));
            StartPosition = FormStartPosition.CenterScreen;

            var title = Theme.Label("ホイール読み", 20f, Theme.Text, true);
            title.Bounds = new Rectangle(Theme.P(28, 16), Theme.S(400, 44));
            var sub = Theme.Label("どうしてもクリックしたくないアナタへ", 11.5f, Theme.Accent, true);
            sub.Bounds = new Rectangle(Theme.P(30, 58), Theme.S(500, 26));
            var gear = new FlatBtn("⚙  設定", BtnKind.Secondary, 11f) { Bounds = new Rectangle(Theme.P(642, 24), Theme.S(150, 44)), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            gear.Click += (s, e) => OpenSettings();

            _status = new CardPanel { Bounds = new Rectangle(Theme.P(28, 94), Theme.S(764, 104)), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            _dot = new StatusDot { Bounds = new Rectangle(Theme.P(20, 24), Theme.S(56, 56)) };
            _statusMain = Theme.Label("", 15f, Theme.Text, true); _statusMain.Bounds = new Rectangle(Theme.P(92, 18), Theme.S(420, 36));
            _statusSub = Theme.Label("", 10.5f, Theme.Sub); _statusSub.Bounds = new Rectangle(Theme.P(94, 54), Theme.S(420, 44));
            _pauseBtn = new FlatBtn("一時停止", BtnKind.Secondary, 10.5f) { Bounds = new Rectangle(Theme.P(528, 14), Theme.S(220, 36)), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            _resetBtn = new FlatBtn("通常画面に戻す", BtnKind.Secondary, 10.5f) { Bounds = new Rectangle(Theme.P(528, 56), Theme.S(220, 36)), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            _pauseBtn.Click += (s, e) => TogglePause();
            _resetBtn.Click += (s, e) => _engine.ResetScreen();
            _status.Controls.AddRange(new Control[] { _dot, _statusMain, _statusSub, _pauseBtn, _resetBtn });

            _elev = new CardPanel { Bounds = new Rectangle(Theme.P(28, 208), Theme.S(764, 76)), Fill = Theme.OrangeLight, BorderColor = Theme.Orange, Visible = false, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            var el = Theme.Label("⚠ ゲームが管理者権限で動作しているため、このままでは効きません。\nこのアプリも管理者として再起動すると有効になります。", 10.5f, Theme.Text, true);
            el.Bounds = new Rectangle(Theme.P(16, 10), Theme.S(520, 56));
            var eb = new FlatBtn("管理者として再起動", BtnKind.Primary, 10.5f) { Bounds = new Rectangle(Theme.P(548, 16), Theme.S(200, 44)), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            eb.Click += (s, e) => App.RestartAsAdmin();
            _elev.Controls.AddRange(new Control[] { el, eb });

            // 一覧の見出しと、さがす欄
            _head = Theme.Label("登録したゲーム", 13f, Theme.Text, true);
            _search = new TextBox { Font = Theme.Font(11f) };
            _search.TextChanged += (s, e) => ApplyFilter();
            _search.HandleCreated += (s, e) => Native.SendMessage(_search.Handle, 0x1501 /*EM_SETCUEBANNER*/, (IntPtr)1, "🔍 名前や exe 名で検索");
            _import = new FlatBtn("📥 読み込む", BtnKind.Secondary, 10f);
            _import.Click += (s, e) => ImportProfile();

            _list = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Theme.Bg,
            };
            _list.Resize += (s, e) => FitCards();
            _noMatch = Theme.Label("該当するゲームがありません。検索語を短くしてみてください。", 11f, Theme.Sub);
            _noMatch.Visible = false;
            _noMatch.Size = Theme.S(700, 30);

            _add = new FlatBtn("＋  ゲームを登録する", BtnKind.Primary, 14f)
            {
                Bounds = new Rectangle(Theme.P(28, 652), Theme.S(764, 60)),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            };
            _add.Click += (s, e) => AddGame();
            var privacy = Theme.Label("🔒 登録したゲームが最前面のときだけ動作します。最前面のアプリを照合するだけで、操作の記録・送信は行いません。", 9.5f, Theme.Sub);
            privacy.Bounds = new Rectangle(Theme.P(30, 722), Theme.S(764, 28));
            privacy.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            Controls.AddRange(new Control[] { title, sub, gear, _status, _elev, _head, _search, _import, _list, _add, privacy });
            LayoutList();

            _engine = new Engine();
            _engine.ActiveChanged += OnActive;
            _engine.ScreenChanged += (p, s) => UpdateStatus();
            _engine.ElevationProblem += (p, bad) => SetElevBanner(bad);

            BuildTray();

            if (!App.RenderMode) SystemEvents.UserPreferenceChanged += OnSystemPreference;

            Reload();
            UpdateStatus();
            Theme.Prepare(this);
        }

        // ---- 見た目と設定 ----

        void OnSystemPreference(object sender, UserPreferenceChangedEventArgs e)
        {
            if (_settings.Theme != AppSettings.ThemeSystem || !IsHandleCreated) return;
            try { BeginInvoke((Action)ApplyTheme); } catch { }
        }

        void ApplyTheme()
        {
            bool dark = Theme.WantsDark(_settings.Theme);
            if (dark == Theme.IsDark) return;
            Theme.Switch(dark);
            Theme.StyleMenu(_menu);
            Reload();
        }

        void OpenSettings()
        {
            using (var f = new SettingsForm(_settings, () => _hotkeyProblem, () =>
            {
                SettingsStore.Save(_settings);
                RegisterHotkeys();
                ApplyTheme();
            }, suspend => { if (suspend) UnregisterHotkeys(); else RegisterHotkeys(); }))
                f.ShowDialog(this);
        }

        // ---- 状態の表示 ----

        void TogglePause()
        {
            _engine.SetPaused(!_engine.Paused);
            _pauseBtn.Text = _engine.Paused ? "▶ 再開する" : "一時停止";
            _trayPause.Text = _engine.Paused ? "再開する" : "一時停止";
            UpdateStatus();
        }

        void SetElevBanner(bool show)
        {
            _elev.Visible = show;
            LayoutList();
        }

        /// <summary>管理者の注意が出ているかで、一覧の位置を上下させる。</summary>
        void LayoutList()
        {
            if (_list == null || _add == null) return;
            int top = _elev.Visible ? Theme.S(294) : Theme.S(208);
            int right = ClientSize.Width - Theme.S(28);
            _head.SetBounds(Theme.S(30), top + Theme.S(8), Theme.S(340), Theme.S(30));
            _import.SetBounds(right - Theme.S(120), top + Theme.S(4), Theme.S(120), Theme.S(36));
            int sw = Theme.S(270);
            _search.SetBounds(_import.Left - Theme.S(10) - sw, top + Theme.S(7), sw, Theme.S(30));
            int listTop = top + Theme.S(46);
            _list.SetBounds(Theme.S(20), listTop, ClientSize.Width - Theme.S(40), Math.Max(Theme.S(80), _add.Top - Theme.S(12) - listTop));
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutList();
        }

        void UpdateStatus()
        {
            var p = _engine.Active;
            if (_engine.Paused)
            {
                _dot.Set(Theme.Gray, false);
                _statusMain.Text = "一時停止中";
                _statusSub.Text = "「再開する」を押すと、また動きます。";
                _tray.Icon = App.AppIconGray;
            }
            else if (p == null)
            {
                _dot.Set(Theme.Accent, false);
                _statusMain.Text = _profiles.Any(x => x.Enabled) ? "待機中" : "ゲームが登録されていません";
                _statusSub.Text = _profiles.Any(x => x.Enabled) ? "登録したゲームが最前面になると、自動で動作します。" : "下の「ゲームを登録する」から始めましょう。";
                _tray.Icon = App.AppIcon;
            }
            else
            {
                string screen = _engine.CurrentScreen;
                int idx = Math.Max(0, p.Screens.IndexOf(screen));
                Theme.ScreenColors(idx, out var main, out _);
                _dot.Set(main, true);
                _statusMain.Text = "動作中：" + p.Name;
                _statusSub.Text = idx == 0
                    ? "現在は「" + screen + "」の画面。下ホイールで読み進められます。"
                    : "現在は「" + screen + "」の画面。ホイールはゲーム本来の動作です。";
                _tray.Icon = App.AppIconActive;
            }
            _tray.Text = Trim("ホイール読み：" + _statusMain.Text, 63);
            foreach (var c in _list.Controls.OfType<ProfileCard>()) c.SetActive(c.Profile == p && !_engine.Paused);
        }

        static string Trim(string s, int n) => s.Length > n ? s.Substring(0, n) : s;
    }
}
