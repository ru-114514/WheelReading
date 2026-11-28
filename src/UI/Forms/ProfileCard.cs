using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using WheelReading.Core;

namespace WheelReading.UI
{
    /// <summary>一覧に並ぶゲーム1つ分のカード（たくさん並んでも見やすいよう、低めにする）。</summary>
    class ProfileCard : CardPanel
    {
        public Profile Profile { get; }
        public event Action<Profile> ToggleChanged, TryClicked, EditClicked, AdvancedClicked, ExportClicked, DeleteClicked;
        readonly Label _name, _line1, _line2;
        readonly GameIcon _icon;
        readonly FlatBtn[] _btns;
        readonly string _exeText, _summary;
        bool _active, _same;

        /// <summary>ゲームのアイコンを読み直す（ゲームを見つけて、アイコンを覚えたとき）。</summary>
        public void ReloadIcon() => _icon.Load(Profile.ExePath);

        public ProfileCard(Profile p)
        {
            Profile = p;
            Height = Theme.S(100);
            var toggle = new Toggle { Location = Theme.P(20, 33), On = p.Enabled };
            toggle.Changed += (s, e) => { p.Enabled = toggle.On; Dim(); ToggleChanged?.Invoke(p); };
            _icon = new GameIcon { Location = Theme.P(106, 30) };   // スイッチと名前のあいだ
            _icon.Load(p.ExePath);
            _name = Theme.Label(p.Name, 13.5f, Theme.Text, true);
            _name.AutoEllipsis = true;
            _exeText = "exe 名：" + p.ExeName + (string.IsNullOrWhiteSpace(p.ExePath) ? "" : "　場所：" + Path.GetDirectoryName(p.ExePath));
            _line1 = Theme.Label(_exeText, 9.5f, Theme.Sub);
            _line1.AutoEllipsis = true;
            _summary = Summary(p);
            _line2 = Theme.Label(_summary, 10f, Theme.Text);
            _line2.AutoEllipsis = true;

            var more = new FlatBtn("その他 ▾", BtnKind.Secondary, 10.5f);
            _btns = new[] { new FlatBtn("▶ 試す", BtnKind.Primary, 10.5f), new FlatBtn("編集", BtnKind.Secondary, 10.5f), more };
            _btns[0].Click += (s, e) => TryClicked?.Invoke(p);
            _btns[1].Click += (s, e) => EditClicked?.Invoke(p);

            var menu = new ContextMenuStrip { Font = Theme.Font(10.5f) };
            menu.Items.Add("詳細設定（上級者向け）", null, (s, e) => AdvancedClicked?.Invoke(p));
            menu.Items.Add("設定をファイルに書き出す…", null, (s, e) => ExportClicked?.Invoke(p));
            menu.Items.Add(new ToolStripSeparator());
            var del = menu.Items.Add("この設定を削除", null, (s, e) => DeleteClicked?.Invoke(p));
            Theme.StyleMenu(menu);
            del.ForeColor = Theme.Red;
            more.Click += (s, e) => menu.Show(more, new Point(0, more.Height));
            Disposed += (s, e) => menu.Dispose();

            var tip = new ToolTip();
            tip.SetToolTip(_line2, string.Join("\n", ProfileBuilder.Explain(p)));
            tip.SetToolTip(_name, p.Name);
            Disposed += (s, e) => tip.Dispose();

            Controls.AddRange(new Control[] { toggle, _icon, _name, _line1, _line2 });
            Controls.AddRange(_btns);
            Dim();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_btns == null) return;
            int[] widths = { 104, 82, 96 };
            int x = Width - Theme.S(18);
            for (int i = _btns.Length - 1; i >= 0; i--)
            {
                x -= Theme.S(widths[i]);
                _btns[i].SetBounds(x, Theme.S(32), Theme.S(widths[i]), Theme.S(36));
                x -= Theme.S(8);
            }
            int textX = Theme.S(158);   // スイッチ（20〜96）とアイコン（106〜146）の右
            int textW = Math.Max(Theme.S(120), x - textX - Theme.S(10));
            _name.SetBounds(textX, Theme.S(10), textW, Theme.S(30));
            _line1.SetBounds(textX + Theme.S(2), Theme.S(42), textW, Theme.S(22));
            _line2.SetBounds(textX + Theme.S(2), Theme.S(66), textW, Theme.S(24));
        }

        public void SetActive(bool on) { if (_active == on) return; _active = on; Dim(); }
        public void SetSameExe(bool on) { if (_same == on) return; _same = on; Dim(); }

        /// <summary>動いている・注意がある・OFF を、枠と文字の色で見分けられるようにする。</summary>
        void Dim()
        {
            BorderColor = _active ? Theme.Green : (_same ? Theme.Orange : Theme.Border);
            BorderWidth = _active || _same ? 3 : 1;
            _name.ForeColor = Profile.Enabled ? Theme.Text : Theme.Sub;
            _icon.Dimmed = !Profile.Enabled;
            if (_active) { _line1.Text = "● 動作中"; _line1.ForeColor = Theme.Green; }
            else { _line1.Text = Profile.Enabled ? _exeText : _exeText + "　（OFF：無効）"; _line1.ForeColor = Theme.Sub; }
            if (_same) { _line2.Text = "⚠ 同じ exe 名と区別できません（「編集」でゲームを選び直す）"; _line2.ForeColor = Theme.Orange; }
            else { _line2.Text = _summary; _line2.ForeColor = Profile.Enabled ? Theme.Text : Theme.Sub; }
            Invalidate();
        }

        static string Summary(Profile p)
        {
            var down = p.Find(ProfileBuilder.Normal, Inputs.WheelDown) ?? p.Rules.FirstOrDefault(r => r.Input == Inputs.WheelDown && !r.PassToGame);
            string a = down != null && !string.IsNullOrEmpty(down.Send) ? "下ホイール → " + Inputs.Describe(down.Send) : "下ホイール → そのまま";
            if (p.Screens.Count > 1)
            {
                string s1 = p.Screens[1];
                a += "（" + s1 + "あり）";
            }
            return a;
        }
    }
}
