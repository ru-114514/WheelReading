using System;
using System.Collections.Generic;
using System.Linq;
using WheelReading.Core;
using static WheelReading.Tests.T;

namespace WheelReading.Tests
{
    /// <summary>一覧の検索・並び・照合・注意（ProfileQuery）</summary>
    static class ProfileQueryTests
    {
        public static void SearchAndSort()
        {
            var a = new Profile { Name = "Ｂゲーム", ExeName = "b.exe", Enabled = true };
            var b = new Profile { Name = "あいうえお物語", ExeName = "MAIN.BIN", Enabled = false };
            var c = new Profile { Name = "Aゲーム", ExeName = "a.exe", Enabled = true };
            Check(ProfileQuery.Matches(a, "ｂ") && ProfileQuery.Matches(a, "B"), "全角半角・大文字小文字を気にせずさがす");
            Check(ProfileQuery.Matches(b, "main.bin") && ProfileQuery.Matches(b, "物語"), "exe 名でも名前でもさがせる");
            Check(ProfileQuery.Matches(b, "あいう　bin") && !ProfileQuery.Matches(b, "あいう exe"), "言葉を並べると全部ふくむものだけ");
            Check(ProfileQuery.Matches(c, "  "), "空ならぜんぶ出す");
            var sorted = ProfileQuery.Sort(new[] { b, a, c });
            Check(sorted[0] == c && sorted[1] == a && sorted[2] == b, "ON が先、そのあと名前順");
        }

        public static void SameExeWarning()
        {
            var a = new Profile { Name = "A", ExeName = "main.bin", Enabled = true };
            var b = new Profile { Name = "B", ExeName = "MAIN.BIN", Enabled = true };
            var c = new Profile { Name = "C", ExeName = "main.bin", Enabled = false };
            var d = new Profile { Name = "D", ExeName = "d.exe", Enabled = true };
            var same = ProfileQuery.SameExe(new[] { a, b, c, d });
            Check(same.Contains(a) && same.Contains(b) && !same.Contains(c) && !same.Contains(d), "ON 同士で exe 名が同じものだけ注意");
            b.Enabled = false;
            Check(ProfileQuery.SameExe(new[] { a, b, c, d }).Count == 0, "片方を OFF にすれば注意は消える");
        }

        public static void PathDistinguishesSameExe()
        {
            var a = new Profile { Name = "A", ExeName = "main.bin", Enabled = true, ExePath = @"D:\Games\A\main.bin" };
            var b = new Profile { Name = "B", ExeName = "main.bin", Enabled = true, ExePath = @"D:\Games\B\main.bin" };
            var old = new Profile { Name = "Old", ExeName = "main.bin", Enabled = true };
            Func<string, bool> all = x => true;
            Check(ProfileQuery.FindMatch(new[] { a, b }, @"D:\Games\B\main.bin", all) == b, "場所が同じゲームを選ぶ");
            Check(ProfileQuery.FindMatch(new[] { a, b }, @"d:\games\a\MAIN.BIN", all) == a, "場所の大文字小文字は気にしない");
            Check(ProfileQuery.FindMatch(new[] { a, b }, @"E:\Other\main.bin", all) == null, "場所を覚えたゲームは、別の場所の同名 exe に反応しない");
            Check(ProfileQuery.FindMatch(new[] { a, old }, @"E:\Other\main.bin", all) == old, "場所が未登録のゲームは exe 名で照合する");
            Check(ProfileQuery.FindMatch(new[] { old, a }, @"D:\Games\A\main.bin", all) == a, "場所が合うほうを優先する");
            Check(ProfileQuery.FindMatch(new[] { a }, @"F:\Moved\main.bin", x => false) == a, "覚えた場所に exe がなくなったら（移動）exe 名で照合する");
            Check(ProfileQuery.SameExe(new[] { a, b }).Count == 0, "場所がちがえば注意しない");
            Check(ProfileQuery.SameExe(new[] { a, b, old }).Count == 0, "場所未登録が1つだけなら区別できる");
            var old2 = new Profile { Name = "Old2", ExeName = "main.bin", Enabled = true };
            Check(ProfileQuery.SameExe(new[] { a, old, old2 }).SetEquals(new[] { old, old2 }), "場所未登録同士は注意する");
            var a2 = new Profile { Name = "A2", ExeName = "main.bin", Enabled = true, ExePath = @"D:\Games\A\main.bin" };
            Check(ProfileQuery.SameExe(new[] { a, a2 }).Count == 2, "場所まで同じなら注意する");
            var ex = ProfileQuery.ForExport(a);
            Check(ex.ExePath == null && a.ExePath != null && ex.Name == "A" && !ProfileStore.ToJson(ex).Contains("Games"), "書き出しには場所を入れない");
            Check(ProfileStore.FromJson(ProfileStore.ToJson(a)).ExePath == a.ExePath, "場所は保存される");
        }

        public static void ImportStartsOffWithoutPath()
        {
            var src = Sample();
            src.Enabled = true;
            src.ExePath = @"C:\Users\someone\Games\sample.exe";
            src.FilePath = @"C:\Users\someone\profiles\sample.json";
            var p = ProfileQuery.ForImport(ProfileStore.ToJson(src), @"D:\受け取った\sample.json");
            Check(p != null && !p.Enabled, "読み込んだ設定は OFF");
            Check(p.ExePath == null && p.FilePath == null, "作った人の exe の場所と保存先は捨てる");
            Check(p.ExeName == "sample.exe" && p.Name == "サンプル" && p.Rules.Count == src.Rules.Count, "中身（exe 名・名前・決まり）はそのまま");
            Check(ProfileQuery.FindMatch(new[] { p }, @"D:\Games\sample.exe", x => true) == null, "OFF のあいだは反応しない");

            var noName = Sample(); noName.Name = "";
            Check(ProfileQuery.ForImport(ProfileStore.ToJson(noName), @"D:\x\ほしぞら.json").Name == "ほしぞら", "名前がなければファイル名を使う");
            Check(ProfileQuery.ForImport("これは JSON ではない", "x.json") == null, "壊れたファイルは読まない");
            Check(ProfileQuery.ForImport("{\"Name\":\"x\",\"Screens\":[\"通常\"]}", "x.json") == null, "exe 名がないものは読まない");
            Check(ProfileQuery.ForImport("{\"Name\":\"x\",\"ExeName\":\"x.exe\"}", "x.json") == null, "画面がないものは読まない");
        }
    }
}
