using System;
using System.Drawing;
using System.Windows.Forms;
using WheelReading.Core;
using WheelReading.Platform;

namespace WheelReading.UI
{
    /// <summary>ゲームを動かしながら、いまの画面と処理した内容を見る小さな窓。記録はメモリだけで保存しない。</summary>
    class TryForm : Form
    {
        readonly Engine _engine;
        Profile _profile;
        readonly Pill _pill;
        readonly FlowDiagram _diagram;
        readonly ListBox _log;

        protected override bool ShowWithoutActivation => true;
        public string ProfilePath => _profile.FilePath;

        public TryForm(Engine engine, Profile profile)
        {
            _engine = engine; _profile = profile;
            Text = "動作確認：" + profile.Name;
            Font = Theme.Font(10.5f);
            BackColor = Theme.Bg;
            Icon = App.AppIcon;
            TopMost = true;
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            ClientSize = Theme.S(560, 640);
            StartPosition = FormStartPosition.Manual;
            var wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Right - Width - Theme.S(16), wa.Top + Theme.S(16));

            var steps = Theme.Label("① ゲームの画面をクリックして、最前面にします。\n② 下ホイールを回して、文章が進むか確認します。\n③ バックログを開いて、上下ホイールでスクロールできるか確認します。", 10.5f, Theme.Text, true);
            steps.Bounds = new Rectangle(Theme.P(16, 12), Theme.S(530, 76));

            _pill = new Pill { Bounds = new Rectangle(Theme.P(16, 96), Theme.S(528, 52)), Font = Theme.Font(13f, true) };
            _diagram = new FlowDiagram { Bounds = new Rectangle(Theme.P(16, 160), Theme.S(528, 220)), Profile = profile, Compact = true };

            var lh = Theme.Label("動作の履歴（新しい順・保存しません）", 10f, Theme.Sub, true);
            lh.Bounds = new Rectangle(Theme.P(16, 390), Theme.S(528, 24));
            _log = new ListBox
            {
                Bounds = new Rectangle(Theme.P(16, 416), Theme.S(528, 150)), Font = Theme.Font(10f),
                BorderStyle = BorderStyle.FixedSingle, IntegralHeight = false, HorizontalScrollbar = true,
            };
            var reset = new FlatBtn("通常画面に戻す", BtnKind.Secondary, 11f) { Bounds = new Rectangle(Theme.P(16, 578), Theme.S(300, 48)) };
            reset.Click += (s, e) => _engine.ResetScreen();
            var close = new FlatBtn("閉じる", BtnKind.Secondary, 11f) { Bounds = new Rectangle(Theme.P(328, 578), Theme.S(216, 48)) };
            close.Click += (s, e) => Close();
            Controls.AddRange(new Control[] { steps, _pill, _diagram, lh, _log, reset, close });

            _engine.Activity += OnActivity;
            _engine.ActiveChanged += OnActive;
            _engine.ScreenChanged += OnScreen;
            Refresh2();
            Theme.Prepare(this);
        }

        /// <summary>「なおす」などで設定が変わったとき、窓は開いたまま中身だけ差しかえる。</summary>
        public void SetProfile(Profile p)
        {
            _profile = p;
            Text = "動作確認：" + p.Name;
            _diagram.Profile = p;
            Refresh2();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _engine.Activity -= OnActivity;
            _engine.ActiveChanged -= OnActive;
            _engine.ScreenChanged -= OnScreen;
            base.OnFormClosed(e);
        }

        void OnActivity(string text)
        {
            if (_engine.Active != _profile) return;
            _log.Items.Insert(0, DateTime.Now.ToString("HH:mm:ss") + "  " + text);
            while (_log.Items.Count > 60) _log.Items.RemoveAt(_log.Items.Count - 1);
        }

        void OnActive(Profile p) => Refresh2();
        void OnScreen(Profile p, string s) => Refresh2();

        void Refresh2()
        {
            if (!_profile.Enabled)
                _pill.Set("このゲームは OFF になっています", Theme.Gray, Theme.GrayLight);
            else if (_engine.Paused)
                _pill.Set("一時停止中", Theme.Gray, Theme.GrayLight);
            else if (_engine.Active != _profile)
                _pill.Set("ゲームが最前面にありません", Theme.Gray, Theme.GrayLight);
            else
            {
                string s = _engine.CurrentScreen;
                int idx = Math.Max(0, _profile.Screens.IndexOf(s));
                Theme.ScreenColors(idx, out var main, out var light);
                _pill.Set("現在は「" + s + "」の画面", main, light);
            }
            _diagram.Highlight = _engine.Active == _profile ? _engine.CurrentScreen : null;
            _diagram.Invalidate();
        }
    }
}
