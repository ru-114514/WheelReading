using System.Collections.Generic;
using System.Linq;

namespace WheelReading.Core
{
    /// <summary>「文章を進めるとき、何を押すか」の選択肢。</summary>
    public enum AdvanceChoice { Enter, Space, LeftClick, OtherKey }

    /// <summary>
    /// ウィザードの画面で選んだ内容（どのカードを選び、どのキーを押したか）。
    /// 画面の部品からは切り離してあり、保存する答え（WizardAnswers）との行き来と、入力の確かめをここで行う。
    /// キーの番号が 0 のときは「まだ押していない」。
    /// </summary>
    public class WizardChoices
    {
        // ② 読み進め（1つだけ選ぶ。null はどれも選んでいない）
        public AdvanceChoice? Advance = AdvanceChoice.Enter;
        public int AdvanceKey;
        // ③ バックログを開く（いくつでも選べる。「なし」はほかと一緒には選ばない）
        public bool OpenUp, OpenDown, OpenKey, OpenNone;
        public int OpenKeyVk;
        // ④ バックログを閉じる（いくつでも選べる）
        public bool CloseRight, CloseEsc, CloseLeft, CloseKey;
        public int CloseKeyVk;

        /// <summary>下ホイールの代わりに送る操作。「その他のキー」でキーが未定なら null。</summary>
        public string AdvanceSend
        {
            get
            {
                switch (Advance)
                {
                    case AdvanceChoice.Enter: return Inputs.Enter;
                    case AdvanceChoice.Space: return Inputs.Space;
                    case AdvanceChoice.LeftClick: return Inputs.LeftClick;
                    case AdvanceChoice.OtherKey: return AdvanceKey != 0 ? Inputs.Key(AdvanceKey) : null;
                    default: return null;
                }
            }
        }

        /// <summary>バックログに入る操作が1つでも決まっているか。ないなら「閉じる」のページは出さない。</summary>
        public bool AnyOpen => OpenUp || OpenDown || (OpenKey && OpenKeyVk != 0);

        /// <summary>バックログを閉じる操作（同じものは1回だけ）。</summary>
        public List<string> CloseInputs()
        {
            var l = new List<string>();
            if (CloseRight) l.Add(Inputs.RightClick);
            if (CloseEsc) l.Add(Inputs.Esc);
            if (CloseLeft) l.Add(Inputs.LeftClick);
            if (CloseKey && CloseKeyVk != 0 && !l.Contains(Inputs.Key(CloseKeyVk))) l.Add(Inputs.Key(CloseKeyVk));
            return l;
        }

        // ---- 各ページの確かめ（使えないときは理由、よければ null）----

        public string AdvanceProblem() =>
            AdvanceSend != null ? null : (Advance == AdvanceChoice.OtherKey ? "使うキーを押して決めてください。" : "どれか1つ選んでください。");

        public string OpenProblem()
        {
            if (!OpenUp && !OpenDown && !OpenKey && !OpenNone) return "どれか選んでください。";
            if (OpenKey && OpenKeyVk == 0) return "バックログを開くキーを押して決めてください。";
            return null;
        }

        /// <summary>下ホイールで開くとだけ答えたとき（上ホイールでも開くか、念のため確かめたほうがよい）。</summary>
        public bool ShouldAskAboutWheelUp => OpenDown && !OpenUp;

        public string CloseProblem() =>
            CloseInputs().Count > 0 ? null : (CloseKey ? "閉じるキーを押して決めてください。" : "どれか選んでください。");

        /// <summary>確認のページに出す注意。</summary>
        public List<string> ConfirmNotes(bool manuallyEdited)
        {
            var notes = new List<string>();
            if (OpenDown && !OpenUp && !OpenKey)
                notes.Add("⚠ 下ホイールは文章送りに使うため、ホイールではバックログを開けなくなります。上ホイールやキーで開ける場合は、前のページで選んでください。");
            if (!AnyOpen)
                notes.Add("※ バックログを検知できないため、バックログ内でも下ホイールは文章送りになります。");
            if (manuallyEdited)
                notes.Add("※「詳細設定」で変更した内容は、この保存で上書きされます。");
            return notes;
        }

        // ---- 保存する答えとの行き来 ----

        public WizardAnswers ToAnswers()
        {
            var a = new WizardAnswers
            {
                Template = "wizard",
                WheelUpOriginal = OpenUp ? WizardAnswers.Opens : WizardAnswers.Nothing,
                WheelDownOriginal = OpenDown ? WizardAnswers.Opens : WizardAnswers.Nothing,
                WheelDownSend = AdvanceSend ?? Inputs.Enter,
                WheelUpSend = "",
            };
            if (OpenKey && OpenKeyVk != 0) a.ExtraOpenInputs.Add(Inputs.Key(OpenKeyVk));
            if (a.AnyOpens) a.CloseInputs = CloseInputs();
            return a;
        }

        /// <summary>保存してある答えから、画面の選択を戻す（編集で開いたとき）。答えがなければ最初の状態。</summary>
        public static WizardChoices FromAnswers(WizardAnswers a)
        {
            var c = new WizardChoices();
            if (a == null) return c;

            string send = a.WheelDownSend ?? "";
            if (send == Inputs.Space) c.Advance = AdvanceChoice.Space;
            else if (send == Inputs.LeftClick) c.Advance = AdvanceChoice.LeftClick;
            else if (send != Inputs.Enter && Inputs.IsKey(send, out int vk)) { c.Advance = AdvanceChoice.OtherKey; c.AdvanceKey = vk; }

            c.OpenUp = a.WheelUpOriginal == WizardAnswers.Opens;
            c.OpenDown = a.WheelDownOriginal == WizardAnswers.Opens;
            var ek = (a.ExtraOpenInputs ?? new List<string>()).FirstOrDefault(x => Inputs.IsKey(x, out _));
            if (ek != null && Inputs.IsKey(ek, out int ovk)) { c.OpenKey = true; c.OpenKeyVk = ovk; }
            c.OpenNone = !a.AnyOpens;

            foreach (var x in a.CloseInputs ?? new List<string>())
            {
                if (x == Inputs.RightClick) c.CloseRight = true;
                else if (x == Inputs.Esc) c.CloseEsc = true;
                else if (x == Inputs.LeftClick) c.CloseLeft = true;
                else if (Inputs.IsKey(x, out int cvk)) { c.CloseKey = true; c.CloseKeyVk = cvk; }
            }
            return c;
        }
    }
}
