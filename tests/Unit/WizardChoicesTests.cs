using System.Linq;
using WheelReading.Core;
using static WheelReading.Tests.T;

namespace WheelReading.Tests
{
    /// <summary>ウィザードで選んだ内容と、保存する答えの行き来（WizardChoices）。</summary>
    static class WizardChoicesTests
    {
        static WizardChoices RoundTrip(WizardChoices c) => WizardChoices.FromAnswers(ProfileStore.FromJson(ProfileStore.ToJson(
            ProfileBuilder.Build(c.ToAnswers(), "x", "x.exe"))).Answers);

        public static void NamedKeysMatchCodes()
        {
            Check(Inputs.Enter == Inputs.Key(0x0D) && Inputs.Space == Inputs.Key(0x20) && Inputs.Esc == Inputs.Key(0x1B)
                && Inputs.PageUp == Inputs.Key(0x21) && Inputs.Home == Inputs.Key(0x24), "キーの名前と番号が合っている");
        }

        public static void NewWizardStartsWithEnter()
        {
            var c = WizardChoices.FromAnswers(null);
            Check(c.Advance == AdvanceChoice.Enter && c.AdvanceSend == Inputs.Enter, "新規は Enter を選んだ状態");
            Check(!c.OpenUp && !c.OpenDown && !c.OpenKey && !c.OpenNone, "新規は開き方を選んでいない");
            Check(c.OpenProblem() != null, "開き方を選ばないと先へ進めない");
        }

        public static void EditRestoresEverySelection()
        {
            var c = new WizardChoices
            {
                Advance = AdvanceChoice.OtherKey, AdvanceKey = 0x5A,
                OpenUp = true, OpenKey = true, OpenKeyVk = 0x24,
                CloseRight = true, CloseEsc = true, CloseLeft = true, CloseKey = true, CloseKeyVk = 0x42,
            };
            var r = RoundTrip(c);
            Check(r.Advance == AdvanceChoice.OtherKey && r.AdvanceKey == 0x5A, "その他のキー（Z）が戻る");
            Check(r.OpenUp && !r.OpenDown && r.OpenKey && r.OpenKeyVk == 0x24 && !r.OpenNone, "開き方（上ホイール＋Home）が戻る");
            Check(r.CloseRight && r.CloseEsc && r.CloseLeft && r.CloseKey && r.CloseKeyVk == 0x42, "閉じ方（4つとも）が戻る");
        }

        public static void EditRestoresSimpleChoices()
        {
            foreach (var adv in new AdvanceChoice?[] { AdvanceChoice.Enter, AdvanceChoice.Space, AdvanceChoice.LeftClick })
                Check(RoundTrip(new WizardChoices { Advance = adv, OpenNone = true }).Advance == adv, "読み進め " + adv + " が戻る");
            var none = RoundTrip(new WizardChoices { OpenNone = true, CloseRight = true });
            Check(none.OpenNone && !none.AnyOpen && !none.CloseRight, "開き方「なし」なら閉じ方は保存しない");
        }

        public static void TemplatesRestore()
        {
            var both = WizardChoices.FromAnswers(ProfileBuilder.Templates.First(t => t.Id == "both").Answers);
            Check(both.Advance == AdvanceChoice.Enter && both.OpenUp && both.OpenDown && both.CloseRight && both.CloseEsc, "見本「両方で開く」");
            var none = WizardChoices.FromAnswers(ProfileBuilder.Templates.First(t => t.Id == "none").Answers);
            Check(none.OpenNone && !none.AnyOpen, "見本「バックログなし」");
        }

        public static void ChoicesBuildSameRulesAsBefore()
        {
            var c = new WizardChoices { OpenUp = true, CloseRight = true, CloseEsc = true };
            var sm = new StateMachine(ProfileBuilder.Build(c.ToAnswers(), "x", "x.exe"));
            Check(sm.Handle(Inputs.WheelDown).Send == Inputs.Enter, "下ホイールで Enter");
            sm.Handle(Inputs.WheelUp);
            Check(sm.Current == "バックログ" && sm.Handle(Inputs.WheelDown).Pass, "上でバックログ、中では下ホイールはそのまま");
            sm.Handle(Inputs.Esc);
            Check(sm.Current == "通常", "Esc で戻る");
        }

        public static void PageChecks()
        {
            Check(new WizardChoices { Advance = AdvanceChoice.OtherKey }.AdvanceProblem() == "使うキーを押して決めてください。", "その他のキーはキーが必要");
            Check(new WizardChoices { Advance = null }.AdvanceProblem() == "どれか1つ選んでください。", "読み進めは1つ必要");
            Check(new WizardChoices { OpenKey = true }.OpenProblem() == "バックログを開くキーを押して決めてください。", "開くキーが必要");
            Check(new WizardChoices { OpenNone = true }.OpenProblem() == null, "「なし」でも進める");
            Check(new WizardChoices { CloseKey = true }.CloseProblem() == "閉じるキーを押して決めてください。", "閉じるキーが必要");
            Check(new WizardChoices().CloseProblem() == "どれか選んでください。" && new WizardChoices { CloseLeft = true }.CloseProblem() == null, "閉じ方は1つ必要");
            Check(new WizardChoices { CloseKey = true, CloseKeyVk = 0x1B, CloseEsc = true }.CloseInputs().Count == 1, "同じ閉じ方は1回だけ");
            Check(new WizardChoices { OpenDown = true }.ShouldAskAboutWheelUp && !new WizardChoices { OpenDown = true, OpenUp = true }.ShouldAskAboutWheelUp, "下だけのときは上ホイールを確かめる");
            Check(!new WizardChoices { OpenKey = true }.AnyOpen && new WizardChoices { OpenKey = true, OpenKeyVk = 0x24 }.AnyOpen, "キーが決まって初めて開き方あり");
        }

        public static void ConfirmNotes()
        {
            var downOnly = new WizardChoices { OpenDown = true }.ConfirmNotes(false);
            Check(downOnly.Count == 1 && downOnly[0].StartsWith("⚠ 下ホイールは文章送りに使うため"), "下だけで開くときの注意");
            Check(new WizardChoices { OpenDown = true, OpenKey = true, OpenKeyVk = 0x24 }.ConfirmNotes(false).Count == 0, "キーでも開けるなら注意しない");
            var none = new WizardChoices { OpenNone = true }.ConfirmNotes(true);
            Check(none.Count == 2 && none[0].Contains("検知できない") && none[1].Contains("詳細設定"), "開き方なし・詳細設定の上書きの注意");
            Check(new WizardChoices { OpenUp = true }.ConfirmNotes(false).Count == 0, "通常の設定では注意しない");
        }
    }
}
