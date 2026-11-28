using System;
using System.Collections.Generic;
using System.Linq;
using WheelReading.Core;
using static WheelReading.Tests.T;

namespace WheelReading.Tests
{
    /// <summary>「いまの画面」と入力ごとの判断（StateMachine, WheelAccumulator）</summary>
    static class StateMachineTests
    {
        public static void SampleNormalWheelDownSwallowsAndSendsEnter()
        {
            var sm = new StateMachine(Sample());
            var d = sm.Handle(Inputs.WheelDown);
            Check(!d.Pass, "下ホイールはゲームに渡さない");
            Check(d.Send == Inputs.Enter, "下ホイールでEnterを送る");
            Check(sm.Current == "通常", "画面は通常のまま");
        }

        public static void SampleWheelUpOpensBacklog()
        {
            var sm = new StateMachine(Sample());
            var d = sm.Handle(Inputs.WheelUp);
            Check(d.Pass && d.Send == null, "上ホイールはそのまま渡す");
            Check(d.Changed && sm.Current == "バックログ", "上ホイールでバックログへ");
            var d2 = sm.Handle(Inputs.WheelDown);
            Check(d2.Pass && d2.Send == null, "バックログ中の下ホイールはそのまま");
            var d3 = sm.Handle(Inputs.WheelUp);
            Check(d3.Pass && sm.Current == "バックログ", "バックログ中の上ホイールもそのまま");
        }

        public static void SampleCloseByRightClickOrEsc()
        {
            foreach (var close in new[] { Inputs.RightClick, Inputs.Esc })
            {
                var sm = new StateMachine(Sample());
                sm.Handle(Inputs.WheelUp);
                var d = sm.Handle(close);
                Check(d.Pass, close + " はゲームに渡す");
                Check(sm.Current == "通常", close + " で通常へ戻る");
                Check(!sm.Handle(Inputs.WheelDown).Pass, close + " のあと下ホイールはまた置き換え");
            }
        }

        public static void RightClickInNormalStaysNormal()
        {
            var sm = new StateMachine(Sample());
            var d = sm.Handle(Inputs.RightClick);
            Check(d.Pass && !d.Changed && sm.Current == "通常", "通常での右クリックは素通し");
        }

        // 一番の目的: 通常では下で読み進め、バックログ中は上下ともゲームのまま
        public static void MainGoalBacklogWheelUntouched()
        {
            var sm = new StateMachine(Sample());
            for (int i = 0; i < 3; i++) Check(sm.Handle(Inputs.WheelDown).Send == Inputs.Enter, "読み進め" + i);
            sm.Handle(Inputs.WheelUp);
            for (int i = 0; i < 5; i++)
            {
                var d = sm.Handle(i % 2 == 0 ? Inputs.WheelDown : Inputs.WheelUp);
                Check(d.Pass && d.Send == null, "バックログ中は何も足さない" + i);
            }
        }

        public static void ResetGoesToFirst()
        {
            var sm = new StateMachine(Sample());
            sm.Handle(Inputs.WheelUp);
            sm.Reset();
            Check(sm.Current == "通常", "通常に戻す");
        }

        public static void PartialDeltaAccumulates()
        {
            var acc = new WheelAccumulator();
            Check(acc.Add(40) == 0 && acc.Add(40) == 0 && acc.Add(40) == 1, "40×3で1回");
            Check(acc.Add(-120) == -1, "下へ1回");
            Check(acc.Add(-60) == 0 && acc.Add(30) == 0 && acc.Add(90) == 1, "向きが変わったら溜めを捨てる");
            Check(acc.Add(240) == 2, "240で2回");
        }
    }
}
