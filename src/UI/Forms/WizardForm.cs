using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using WheelReading.Core;

namespace WheelReading.UI
{
    /// <summary>
    /// 質問に答えるだけでプロファイルを作る画面。1ページ1質問。
    /// このファイルは枠とページ送り。各ページは WizardForm.Game.cs（ゲーム）、WizardForm.Inputs.cs（読み進め・開く・閉じる）、
    /// WizardForm.Confirm.cs（確認）。選んだ内容と保存する答えの行き来は Core の WizardChoices が受け持つ。
    /// </summary>
    partial class WizardForm : Form
    {
        class Page
        {
            public string Question, Hint;
            public Panel Panel;
            public Func<string> Validate;   // エラー文。null なら OK
            public Func<bool> Visible = () => true;
            public Action OnShow;
        }

        readonly List<Page> _pages = new List<Page>();
        readonly Label _step, _question, _hint, _error;
        readonly Panel _body;
        readonly FlatBtn _back, _next;
        readonly StepDots _dots;
        int _index;

        readonly Profile _original;
        public Profile Result { get; private set; }

        public WizardForm(Profile existing = null)
        {
            _original = existing;
            Text = existing == null ? "ゲームを登録する" : "設定の編集：" + existing.Name;
            Font = Theme.Font(11f);
            BackColor = Theme.Bg;
            ClientSize = Theme.S(900, 660);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            Icon = App.AppIcon;
            KeyPreview = false;

            var header = new Panel { Dock = DockStyle.Top, Height = Theme.S(128), BackColor = Theme.Card };
            header.Paint += (s, e) => { using (var p = new Pen(Theme.Border)) e.Graphics.DrawLine(p, 0, header.Height - 1, header.Width, header.Height - 1); };
            _step = Theme.Label("", 11f, Theme.Accent, true); _step.Bounds = new Rectangle(Theme.P(36, 16), Theme.S(800, 26));
            _question = Theme.Label("", 18f, Theme.Text, true); _question.Bounds = new Rectangle(Theme.P(36, 42), Theme.S(830, 44));
            _hint = Theme.Label("", 11.5f, Theme.Sub); _hint.Bounds = new Rectangle(Theme.P(36, 88), Theme.S(830, 32));
            header.Controls.AddRange(new Control[] { _step, _question, _hint });

            var footer = new Panel { Dock = DockStyle.Bottom, Height = Theme.S(92), BackColor = Theme.Card };
            footer.Paint += (s, e) => { using (var p = new Pen(Theme.Border)) e.Graphics.DrawLine(p, 0, 0, footer.Width, 0); };
            _dots = new StepDots { Bounds = new Rectangle(Theme.P(36, 34), Theme.S(200, 24)) };
            _error = Theme.Label("", 11f, Theme.Red, true); _error.Bounds = new Rectangle(Theme.P(36, 58), Theme.S(480, 28));
            _back = new FlatBtn("← 戻る", BtnKind.Secondary, 12f) { Bounds = new Rectangle(Theme.P(520, 18), Theme.S(150, 56)) };
            _next = new FlatBtn("次へ →", BtnKind.Primary, 13f) { Bounds = new Rectangle(Theme.P(684, 18), Theme.S(180, 56)) };
            _back.Click += (s, e) => Go(-1);
            _next.Click += (s, e) => Go(+1);
            footer.Controls.AddRange(new Control[] { _dots, _error, _back, _next });

            _body = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Padding = new Padding(Theme.S(36), Theme.S(22), Theme.S(36), Theme.S(10)) };
            Controls.Add(_body);
            Controls.Add(header);
            Controls.Add(footer);

            BuildGamePage();
            BuildAdvancePage();
            BuildOpenPage();
            BuildClosePage();
            BuildConfirmPage();
            LoadFrom(existing);
            ShowPage(0);
            Theme.Prepare(this);
        }

        /// <summary>1ページ分の入れ物を作る（表示するページだけを見せる）。</summary>
        Panel NewPanel()
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Visible = false };
            _body.Controls.Add(p);
            return p;
        }

        // ---- 読み込みと保存 ----

        /// <summary>編集で開いたとき、保存してある内容を各ページに戻す。新規なら最初の状態。</summary>
        void LoadFrom(Profile p)
        {
            if (p != null) LoadGame(p);
            ApplyChoices(WizardChoices.FromAnswers(p?.Answers));
        }

        Profile BuildProfile()
        {
            var p = ProfileBuilder.Build(ReadChoices().ToAnswers(), _name.Text.Trim(), _exe);
            p.ExePath = _exePath;
            if (_original != null)
            {
                p.FilePath = _original.FilePath;
                p.Enabled = _original.Enabled;
                p.HoldMs = _original.HoldMs;
                p.UseScanCode = _original.UseScanCode;
            }
            return p;
        }

        // ---- ページ送り ----

        List<Page> VisiblePages => _pages.Where(x => x.Visible()).ToList();

        void Go(int dir)
        {
            var page = _pages[_index];
            if (dir > 0)
            {
                string err = page.Validate?.Invoke();
                if (err != null) { _error.Text = "⚠ " + err; return; }
                var vis = VisiblePages;
                int vi = vis.IndexOf(page);
                if (vi == vis.Count - 1) { Finish(); return; }
                ShowPage(_pages.IndexOf(vis[vi + 1]));
            }
            else
            {
                var vis = VisiblePages;
                int vi = vis.IndexOf(page);
                if (vi > 0) ShowPage(_pages.IndexOf(vis[vi - 1]));
            }
        }

        void ShowPage(int index)
        {
            _index = index;
            var page = _pages[index];
            foreach (var p in _pages) p.Panel.Visible = p == page;
            var vis = VisiblePages;
            int vi = vis.IndexOf(page);
            _step.Text = "ステップ " + (vi + 1) + " / " + vis.Count;
            _question.Text = page.Question;
            _hint.Text = page.Hint;
            _error.Text = "";
            _dots.Set(vi, vis.Count);
            _back.Visible = vi > 0;
            _next.Text = vi == vis.Count - 1 ? "保存する ✔" : "次へ →";
            page.OnShow?.Invoke();
        }

        void Finish()
        {
            Result = BuildProfile();
            DialogResult = DialogResult.OK;
            Close();
        }

        /// <summary>画面確認用：指定ページを表示する。</summary>
        public int PageCount => _pages.Count;
        public void ShowPageForRender(int i) => ShowPage(i);
    }
}
