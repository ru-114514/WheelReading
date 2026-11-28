using System;
using System.Drawing;
using System.Windows.Forms;
using WheelReading.Core;

namespace WheelReading.UI
{
    /// <summary>
    /// ウィザード ②〜④：文章を進める操作、バックログを開く操作、閉じる操作。
    /// カードの選択は ReadChoices / ApplyChoices で WizardChoices と行き来し、確かめや変換はそちらで行う。
    /// </summary>
    partial class WizardForm
    {
        // ② 読み進め
        ChoiceCard _advEnter, _advSpace, _advClick, _advOther;
        KeyBox _advKey;
        // ③ 開く
        ChoiceCard _openUp, _openDown, _openKey, _openNone;
        KeyBox _openKeyBox;
        // ④ 閉じる
        ChoiceCard _closeRight, _closeEsc, _closeLeft, _closeKey;
        KeyBox _closeKeyBox;

        void BuildAdvancePage()
        {
            var p = NewPanel();
            _advEnter = Card(p, "Enter キー", "最も一般的な文章送り。", 0, 0, (g, r) => Art.KeyCap(g, r, "Enter"), false);
            _advSpace = Card(p, "Space キー", "スペースキーで進むゲーム。", 1, 0, (g, r) => Art.KeyCap(g, r, "Space"), false);
            _advClick = Card(p, "左クリック", "クリックで進むゲーム。\nカーソルの場所でクリックします。", 0, 1, (g, r) => Art.Mouse(g, r, "left"), false);
            _advOther = Card(p, "その他のキー", "下で、実際にキーを押して決めます。", 1, 1, Art.Question, false);
            Single(_advEnter, _advSpace, _advClick, _advOther);
            _advKey = KeyUnder(p, _advOther, "使うキー：");
            AddNote(p, "通常画面では、下ホイールを回すたびに、ここで選んだ操作を1回行います。", 340, 26);

            _pages.Add(new Page
            {
                Question = "文章を進めるとき、ゲームで何を押していますか？",
                Hint = "下ホイールを回すと、ここで選んだ操作を行います。",
                Panel = p,
                Validate = () => ReadChoices().AdvanceProblem(),
            });
        }

        void BuildOpenPage()
        {
            var p = NewPanel();
            _openUp = Card(p, "上ホイールで開く", "上に回すとバックログが表示される。", 0, 0, (g, r) => Art.Mouse(g, r, "up"), true);
            _openDown = Card(p, "下ホイールで開く", "下に回してもバックログが表示される。\n（アプリが文章送りに置き換えます）", 1, 0, (g, r) => Art.Mouse(g, r, "down"), true);
            _openKey = Card(p, "キーで開く", "下で、そのキーを押して決めます。", 0, 1, Art.Question, true);
            _openNone = Card(p, "なし・不明", "バックログがない、\nまたはホイールでは開かない。", 1, 1, null, true);
            // 「なし」はほかと一緒には選べない
            _openNone.SelectedChanged += (s, e) => { if (_openNone.Selected) _openUp.Selected = _openDown.Selected = _openKey.Selected = false; };
            foreach (var c in new[] { _openUp, _openDown, _openKey })
                c.SelectedChanged += (s, e) => { if (((ChoiceCard)s).Selected) _openNone.Selected = false; };
            _openKeyBox = KeyUnder(p, _openKey, "バックログを開くキー：");
            AddNote(p, "ここで選んだ操作でバックログに入ると、アプリは「現在はバックログ」と判断し、\n上下のホイールはゲーム本来の動作になります（スクロールできます）。", 336, 48);

            _pages.Add(new Page
            {
                Question = "バックログは、どうやって開きますか？",
                Hint = "バックログ＝過去の文章を読み返す画面。当てはまるものをすべて選択します。",
                Panel = p,
                Validate = () =>
                {
                    var c = ReadChoices();
                    string err = c.OpenProblem();
                    if (err != null) return err;
                    if (c.ShouldAskAboutWheelUp && !App.RenderMode)
                    {
                        // 下ホイールは文章送りに変えるので、上ホイールで開くかどうかがとても大事
                        var r = MessageBox.Show(this,
                            "上ホイールを回したときも、バックログは開きますか？\n\n" +
                            "下ホイールは文章送りに置き換えるため、上ホイールで開いたことを\nアプリが検知できないと、バックログ内でも下ホイールが文章送りになります。\n\n" +
                            "［はい］上ホイールでも開く　　［いいえ］上ホイールでは開かない",
                            "確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                        if (r == DialogResult.Yes) _openUp.Selected = true;
                    }
                    return null;
                }
            });
        }

        void BuildClosePage()
        {
            var p = NewPanel();
            _closeRight = Card(p, "右クリック", "右クリックで元の画面に戻る。", 0, 0, (g, r) => Art.Mouse(g, r, "right"), true);
            _closeEsc = Card(p, "Esc キー", "Esc キーで戻る。", 1, 0, (g, r) => Art.KeyCap(g, r, "Esc"), true);
            _closeLeft = Card(p, "左クリック", "クリックすると戻る。", 0, 1, (g, r) => Art.Mouse(g, r, "left"), true);
            _closeKey = Card(p, "その他のキー", "下で、そのキーを押して決めます。", 1, 1, Art.Question, true);
            _closeKeyBox = KeyUnder(p, _closeKey, "バックログを閉じるキー：");
            AddNote(p, "ここで選んだ操作を検知すると、アプリは「通常画面に戻った」と判断し、\n下ホイールを再び文章送りにします。該当するものをすべて選ぶと、ずれにくくなります。", 336, 48);

            _pages.Add(new Page
            {
                Question = "バックログを閉じるときは、何をしますか？",
                Hint = "通常画面（文章を読む画面）に戻る操作です。当てはまるものをすべて選択します。",
                Panel = p,
                Visible = () => ReadChoices().AnyOpen,   // バックログに入る操作がなければ、閉じる操作も聞かない
                Validate = () => ReadChoices().CloseProblem(),
            });
        }

        // ---- カードの選択 ⇔ WizardChoices ----

        WizardChoices ReadChoices() => new WizardChoices
        {
            Advance = _advEnter.Selected ? AdvanceChoice.Enter
                : _advSpace.Selected ? AdvanceChoice.Space
                : _advClick.Selected ? AdvanceChoice.LeftClick
                : _advOther.Selected ? AdvanceChoice.OtherKey
                : (AdvanceChoice?)null,
            AdvanceKey = _advKey.Vk,
            OpenUp = _openUp.Selected, OpenDown = _openDown.Selected, OpenKey = _openKey.Selected, OpenNone = _openNone.Selected,
            OpenKeyVk = _openKeyBox.Vk,
            CloseRight = _closeRight.Selected, CloseEsc = _closeEsc.Selected, CloseLeft = _closeLeft.Selected, CloseKey = _closeKey.Selected,
            CloseKeyVk = _closeKeyBox.Vk,
        };

        /// <summary>選択をカードに反映する（最初はどれも選ばれていない状態から呼ぶ）。キーはカードより先に入れる。</summary>
        void ApplyChoices(WizardChoices c)
        {
            switch (c.Advance)
            {
                case AdvanceChoice.Enter: _advEnter.Selected = true; break;
                case AdvanceChoice.Space: _advSpace.Selected = true; break;
                case AdvanceChoice.LeftClick: _advClick.Selected = true; break;
                case AdvanceChoice.OtherKey: _advKey.Vk = c.AdvanceKey; _advOther.Selected = true; break;
            }
            if (c.OpenUp) _openUp.Selected = true;
            if (c.OpenDown) _openDown.Selected = true;
            if (c.OpenKey) { _openKeyBox.Vk = c.OpenKeyVk; _openKey.Selected = true; }
            if (c.OpenNone) _openNone.Selected = true;
            if (c.CloseRight) _closeRight.Selected = true;
            if (c.CloseEsc) _closeEsc.Selected = true;
            if (c.CloseLeft) _closeLeft.Selected = true;
            if (c.CloseKey) { _closeKeyBox.Vk = c.CloseKeyVk; _closeKey.Selected = true; }
        }

        // ---- ページを作る部品 ----

        /// <summary>2列×2段に並べる選択カード。</summary>
        ChoiceCard Card(Panel p, string title, string desc, int col, int row, Action<Graphics, Rectangle> art, bool multi)
        {
            var c = new ChoiceCard(title, desc)
            {
                Multi = multi, Art = art, ArtWidth = art != null ? 90 : 0,
                Bounds = new Rectangle(Theme.P(col * 420, row * 132), Theme.S(408, 120)),
            };
            c.SelectedChanged += (s, e) => _error.Text = "";
            p.Controls.Add(c);
            return c;
        }

        /// <summary>1つだけ選べるようにする。</summary>
        static void Single(params ChoiceCard[] cards)
        {
            foreach (var c in cards)
                c.SelectedChanged += (s, e) => { if (((ChoiceCard)s).Selected) foreach (var o in cards) if (o != s) o.Selected = false; };
        }

        /// <summary>「その他のキー」を選んだときだけ出る、キーを押して決める欄。</summary>
        KeyBox KeyUnder(Panel p, ChoiceCard owner, string label)
        {
            var l = Theme.Label(label, 11f, Theme.Text, true);
            l.Bounds = new Rectangle(Theme.P(0, 280), Theme.S(330, 44));
            l.TextAlign = ContentAlignment.MiddleLeft;
            var k = new KeyBox { Bounds = new Rectangle(Theme.P(330, 280), Theme.S(400, 46)) };
            k.Captured += (s, e) => { owner.Selected = true; _error.Text = ""; };
            l.Visible = k.Visible = false;
            owner.SelectedChanged += (s, e) => { l.Visible = k.Visible = owner.Selected; if (owner.Selected && Visible) k.Focus(); };
            p.Controls.Add(l); p.Controls.Add(k);
            return k;
        }

        static void AddNote(Panel p, string text, int y, int height)
        {
            var note = Theme.Label(text, 10.5f, Theme.Sub);
            note.Bounds = new Rectangle(Theme.P(0, y), Theme.S(828, height));
            p.Controls.Add(note);
        }
    }
}
