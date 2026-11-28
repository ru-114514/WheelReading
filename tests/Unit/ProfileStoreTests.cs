using System;
using System.Collections.Generic;
using System.Linq;
using WheelReading.Core;
using static WheelReading.Tests.T;

namespace WheelReading.Tests
{
    /// <summary>ゲームごとの設定の保存と読み込み（ProfileStore）</summary>
    static class ProfileStoreTests
    {
        public static void JsonRoundTrip()
        {
            var p = Sample();
            var q = ProfileStore.FromJson(ProfileStore.ToJson(p));
            Check(q.Name == "サンプル" && q.ExeName == "sample.exe", "名前とexe");
            Check(q.Screens.SequenceEqual(p.Screens), "画面");
            Check(q.Rules.Count == p.Rules.Count, "決まりの数");
            Check(q.Answers != null && q.Answers.CloseInputs.Count == 2, "答えも保存");
            var sm = new StateMachine(q);
            Check(!sm.Handle(Inputs.WheelDown).Pass, "読み直しても同じ動き");
        }

        public static void OldScreenNameMigrates()
        {
            var json = "{\"Name\":\"x\",\"ExeName\":\"x.exe\",\"Enabled\":true,\"Screens\":[\"ふつう\",\"バックログ\"],\"Rules\":[" +
                "{\"Screen\":\"ふつう\",\"Input\":\"WheelUp\",\"PassToGame\":true,\"Send\":\"\",\"NextScreen\":\"バックログ\"}," +
                "{\"Screen\":\"バックログ\",\"Input\":\"RightClick\",\"PassToGame\":true,\"Send\":\"\",\"NextScreen\":\"ふつう\"}]}";
            var p = ProfileStore.FromJson(json);
            Check(p.Screens[0] == "通常" && p.Rules[0].Screen == "通常" && p.Rules[1].NextScreen == "通常", "古い画面名「ふつう」は「通常」に読み替える");
            var sm = new StateMachine(p);
            sm.Handle(Inputs.WheelUp); sm.Handle(Inputs.RightClick);
            Check(sm.Current == "通常", "読み替えたあとも行き来できる");
        }
    }
}
