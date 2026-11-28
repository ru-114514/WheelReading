using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using WheelReading.Core;

namespace WheelReading.UI
{
    /// <summary>なれた人向け：決まりを表で直接直す。</summary>
    class AdvancedForm : Form
    {
        class Item
        {
            public string Value { get; set; }
            public string Text { get; set; }
        }

        static readonly int[] CommonKeys =
        {
            0x0D, 0x20, 0x1B, 0x11, 0x10, 0x21, 0x22, 0x24, 0x23, 0x26, 0x28, 0x25, 0x27, 0x08, 0x09, 0x2E,
            0x70, 0x71, 0x72, 0x73, 0x74, 0x75, 0x76, 0x77, 0x78, 0x79, 0x7A, 0x7B,
            0x41, 0x42, 0x43, 0x44, 0x45, 0x46, 0x47, 0x48, 0x49, 0x4A, 0x4B, 0x4C, 0x4D, 0x4E, 0x4F, 0x50, 0x51, 0x52, 0x53, 0x54, 0x55, 0x56, 0x57, 0x58, 0x59, 0x5A,
            0x30, 0x31, 0x32, 0x33, 0x34, 0x35, 0x36, 0x37, 0x38, 0x39,
        };

        readonly Profile _p;
        readonly TextBox _exe, _screens;
        readonly DataGridView _grid;
        readonly NumericUpDown _hold;
        readonly CheckBox _scan;
        readonly Label _error;
        DataGridViewComboBoxColumn _colScreen, _colInput, _colSend, _colNext;

        public Profile Result { get; private set; }

        public AdvancedForm(Profile p)
        {
            _p = p;
            Text = "詳細設定：" + p.Name;
            Font = Theme.Font(10.5f);
            BackColor = Theme.Bg;
            Icon = App.AppIcon;
            ClientSize = Theme.S(920, 640);
            MinimumSize = SizeFromClientSize(Theme.S(820, 560));
            StartPosition = FormStartPosition.CenterParent;

            var head = Theme.Label("詳細設定（上級者向け）", 15f, Theme.Text, true);
            head.Bounds = new Rectangle(Theme.P(20, 12), Theme.S(600, 34));
            var hint = Theme.Label("表の1行が「その画面のとき、その操作が来たらどうするか」です。表にない操作は、そのままゲームに渡ります。", 10f, Theme.Sub);
            hint.Bounds = new Rectangle(Theme.P(22, 46), Theme.S(880, 24));

            var le = Theme.Label("ゲームの exe 名", 10.5f, Theme.Text, true); le.Bounds = new Rectangle(Theme.P(20, 82), Theme.S(200, 24));
            _exe = new TextBox { Text = p.ExeName, Bounds = new Rectangle(Theme.P(20, 108), Theme.S(260, 30)) };
            var ls = Theme.Label("画面の名前（1行に1つ・上が最初）", 10.5f, Theme.Text, true); ls.Bounds = new Rectangle(Theme.P(300, 82), Theme.S(270, 24));
            _screens = new TextBox { Multiline = true, Text = string.Join("\r\n", p.Screens), Bounds = new Rectangle(Theme.P(300, 108), Theme.S(260, 70)), ScrollBars = ScrollBars.Vertical };
            _screens.Leave += (s, e) => RefreshScreenItems();

            var lh = Theme.Label("キーを押している時間（ミリ秒）", 10.5f, Theme.Text, true); lh.Bounds = new Rectangle(Theme.P(580, 82), Theme.S(320, 24));
            _hold = new NumericUpDown { Minimum = 10, Maximum = 500, Value = Math.Max(10, Math.Min(500, p.HoldMs)), Bounds = new Rectangle(Theme.P(580, 108), Theme.S(100, 30)) };
            _scan = new CheckBox { Text = "スキャンコードで送信（古いゲーム向け。通常は ON）", Checked = p.UseScanCode, Bounds = new Rectangle(Theme.P(580, 144), Theme.S(330, 30)) };

            _grid = new DataGridView
            {
                Bounds = new Rectangle(Theme.P(20, 190), Theme.S(880, 360)),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                BackgroundColor = Theme.Card, AllowUserToAddRows = true, AllowUserToDeleteRows = true,
                RowHeadersWidth = Theme.S(30), AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EditMode = DataGridViewEditMode.EditOnEnter, ColumnHeadersHeight = Theme.S(36),
            };
            _grid.RowTemplate.Height = Theme.S(32);
            _grid.DataError += (s, e) => e.ThrowException = false;
            BuildColumns();

            _error = Theme.Label("", 10.5f, Theme.Red, true);
            _error.Bounds = new Rectangle(Theme.P(20, 566), Theme.S(520, 56));
            _error.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            var save = new FlatBtn("保存する", BtnKind.Primary, 12f) { Bounds = new Rectangle(Theme.P(740, 568), Theme.S(160, 52)), Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            var cancel = new FlatBtn("キャンセル", BtnKind.Secondary, 12f) { Bounds = new Rectangle(Theme.P(566, 568), Theme.S(160, 52)), Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            save.Click += (s, e) => Save();
            cancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[] { head, hint, le, _exe, ls, _screens, lh, _hold, _scan, _grid, _error, cancel, save });

            foreach (var r in p.Rules)
                _grid.Rows.Add(r.Screen, r.Input, r.PassToGame, r.Send ?? "", r.NextScreen ?? "");
            Theme.Prepare(this);
        }

        List<string> ScreenNames() =>
            _screens.Lines.Select(x => x.Trim()).Where(x => x != "").Distinct().ToList();

        static List<Item> InputItems(IEnumerable<string> extra)
        {
            var l = Inputs.MouseInputs.Select(i => new Item { Value = i, Text = Inputs.Describe(i) }).ToList();
            l.AddRange(CommonKeys.Select(k => new Item { Value = Inputs.Key(k), Text = Inputs.Describe(Inputs.Key(k)) }));
            foreach (var e in extra)
                if (!string.IsNullOrEmpty(e) && l.All(x => x.Value != e)) l.Add(new Item { Value = e, Text = Inputs.Describe(e) });
            return l;
        }

        void BuildColumns()
        {
            var extra = _p.Rules.Select(r => r.Input).Concat(_p.Rules.Select(r => r.Send)).ToList();
            _colScreen = new DataGridViewComboBoxColumn { HeaderText = "現在の画面", DisplayMember = "Text", ValueMember = "Value", FlatStyle = FlatStyle.Flat };
            _colInput = new DataGridViewComboBoxColumn { HeaderText = "この操作が来たら", DisplayMember = "Text", ValueMember = "Value", FlatStyle = FlatStyle.Flat, DataSource = InputItems(extra) };
            var colPass = new DataGridViewCheckBoxColumn { HeaderText = "ゲームにも渡す", FillWeight = 60 };
            var sendItems = new List<Item> { new Item { Value = "", Text = "（なし）" } };
            sendItems.AddRange(InputItems(extra).Where(i => i.Value == Inputs.LeftClick || i.Value.StartsWith("Key:")));
            _colSend = new DataGridViewComboBoxColumn { HeaderText = "代わりに／追加で送る", DisplayMember = "Text", ValueMember = "Value", FlatStyle = FlatStyle.Flat, DataSource = sendItems };
            _colNext = new DataGridViewComboBoxColumn { HeaderText = "そのあとの画面", DisplayMember = "Text", ValueMember = "Value", FlatStyle = FlatStyle.Flat };
            _grid.Columns.AddRange(_colScreen, _colInput, colPass, _colSend, _colNext);
            RefreshScreenItems();
        }

        void RefreshScreenItems()
        {
            var names = ScreenNames();
            // 表にすでにある名前も残す（消すと表示できなくなるため）
            foreach (DataGridViewRow row in _grid.Rows)
            {
                if (row.IsNewRow) continue;
                foreach (int c in new[] { 0, 4 })
                {
                    var v = row.Cells[c].Value as string;
                    if (!string.IsNullOrEmpty(v) && !names.Contains(v)) names.Add(v);
                }
            }
            _colScreen.DataSource = names.Select(n => new Item { Value = n, Text = n }).ToList();
            var next = new List<Item> { new Item { Value = "", Text = "（変わらない）" } };
            next.AddRange(names.Select(n => new Item { Value = n, Text = n }));
            _colNext.DataSource = next;
        }

        void Save()
        {
            var screens = ScreenNames();
            if (string.IsNullOrWhiteSpace(_exe.Text)) { _error.Text = "⚠ exe 名を入れてください。"; return; }
            if (screens.Count == 0) { _error.Text = "⚠ 画面の名前を1つ以上入れてください。"; return; }
            var rules = new List<Rule>();
            foreach (DataGridViewRow row in _grid.Rows)
            {
                if (row.IsNewRow) continue;
                string screen = row.Cells[0].Value as string, input = row.Cells[1].Value as string;
                if (string.IsNullOrEmpty(screen) && string.IsNullOrEmpty(input)) continue;
                if (string.IsNullOrEmpty(screen) || !screens.Contains(screen)) { _error.Text = "⚠ " + (row.Index + 1) + "行目：「現在の画面」が、上の画面の名前にありません。"; return; }
                if (string.IsNullOrEmpty(input)) { _error.Text = "⚠ " + (row.Index + 1) + "行目：「この操作が来たら」を選んでください。"; return; }
                string next = row.Cells[4].Value as string ?? "";
                if (next != "" && !screens.Contains(next)) { _error.Text = "⚠ " + (row.Index + 1) + "行目：「そのあとの画面」が、上の画面の名前にありません。"; return; }
                if (rules.Any(r => r.Screen == screen && r.Input == input)) { _error.Text = "⚠ " + (row.Index + 1) + "行目：同じ画面・同じ操作の行が2つあります。"; return; }
                rules.Add(new Rule
                {
                    Screen = screen, Input = input,
                    PassToGame = row.Cells[2].Value is bool b && b,
                    Send = row.Cells[3].Value as string ?? "",
                    NextScreen = next,
                });
            }
            Result = new Profile
            {
                Name = _p.Name, ExeName = _exe.Text.Trim(), Enabled = _p.Enabled, Screens = screens, Rules = rules,
                HoldMs = (int)_hold.Value, UseScanCode = _scan.Checked, Answers = _p.Answers, FilePath = _p.FilePath, ExePath = _p.ExePath,
                ManuallyEdited = true,
            };
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
