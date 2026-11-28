using System;
using System.Collections.Generic;
using System.Linq;
using WheelReading.Core;
using static WheelReading.Tests.T;

namespace WheelReading.Tests
{
    /// <summary>ウィザードの答えから作る決まり（ProfileBuilder）</summary>
    static class ProfileBuilderTests
    {
        public static void NoneTemplateHasSingleScreen()
        {
            var p = ProfileBuilder.Build(ProfileBuilder.Templates.First(t => t.Id == "none").Answers, "x", "x.exe");
            Check(p.Screens.Count == 1, "非対応型は画面1つ");
            var sm = new StateMachine(p);
            Check(!sm.Handle(Inputs.WheelDown).Pass, "非対応型: 下は置き換え");
            Check(sm.Handle(Inputs.WheelUp).Pass, "非対応型: 上は素通し");
        }

        public static void UpOnlyTemplate()
        {
            var p = ProfileBuilder.Build(ProfileBuilder.Templates.First(t => t.Id == "up").Answers, "x", "x.exe");
            var sm = new StateMachine(p);
            Check(!sm.Handle(Inputs.WheelDown).Pass, "上のみ型: 下は置き換え");
            sm.Handle(Inputs.WheelUp);
            Check(sm.Current == "バックログ", "上のみ型: 上でバックログ");
        }

        public static void AssignedUpWinsOverOpens()
        {
            var a = ProfileBuilder.Templates.First(t => t.Id == "both").Answers.Clone();
            a.WheelUpSend = Inputs.PageUp;
            var sm = new StateMachine(ProfileBuilder.Build(a, "x", "x.exe"));
            var d = sm.Handle(Inputs.WheelUp);
            Check(!d.Pass && d.Send == Inputs.PageUp && sm.Current == "通常", "上に割り当てたら握ってPageUp");
        }

        public static void ExtraOpenInput()
        {
            var a = ProfileBuilder.Templates.First(t => t.Id == "both").Answers.Clone();
            a.ExtraOpenInputs.Add(Inputs.Home);
            var sm = new StateMachine(ProfileBuilder.Build(a, "x", "x.exe"));
            sm.Handle(Inputs.Home);
            Check(sm.Current == "バックログ", "Homeでもバックログへ");
            Check(ProfileBuilder.Build(a, "x", "x.exe").UsesKeyboard, "キーの決まりがあればキーボードを見る");
        }

        public static void KeyOnlyBacklog()
        {
            var a = new WizardAnswers { WheelDownSend = Inputs.Enter };
            a.ExtraOpenInputs.Add(Inputs.Home);
            a.CloseInputs.Add(Inputs.RightClick);
            var sm = new StateMachine(ProfileBuilder.Build(a, "x", "x.exe"));
            Check(!sm.Handle(Inputs.WheelDown).Pass, "キーのみ型: 通常で下は置き換え");
            sm.Handle(Inputs.Home);
            Check(sm.Current == "バックログ", "キーのみ型: Homeでバックログ");
            Check(sm.Handle(Inputs.WheelDown).Pass, "キーのみ型: バックログ中の下はそのまま");
        }

        public static void ExplainIsPlain()
        {
            var lines = ProfileBuilder.Explain(Sample());
            Check(lines.Any(l => l.Contains("ゲームに渡さず、代わりに「Enter キー」を押す")), "説明文: 置き換え");
            Check(lines.Any(l => l.Contains("「バックログ」の画面とみなす")), "説明文: 画面の切り替え");
        }
    }
}
