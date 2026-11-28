using System;
using System.Collections.Generic;
using System.Linq;
using WheelReading.Core;
using static WheelReading.Tests.T;

namespace WheelReading.Tests
{
    /// <summary>アプリ全体の設定・自動起動・ショートカット（AppSettings, Startup, Hotkey）</summary>
    static class SettingsTests
    {
        public static void SettingsDefaultsAndRoundTrip()
        {
            var d = new AppSettings();
            Check(d.Theme == AppSettings.ThemeSystem && d.CloseToTray && d.Hotkeys && !d.NotifyOnDetect, "設定の既定値");
            var old = SettingsStore.FromJson("{\"Theme\":\"dark\"}");
            Check(old.Theme == "dark" && old.CloseToTray && old.Hotkeys, "項目が欠けた設定は既定値で補う");
            Check(SettingsStore.FromJson("{\"Theme\":\"purple\"}").Theme == AppSettings.ThemeSystem, "知らない見た目はパソコンに合わせる");
            var s = new AppSettings { Theme = "light", CloseToTray = false, NotifyOnDetect = true, Hotkeys = false, TrayTipShown = true };
            var r = SettingsStore.FromJson(SettingsStore.ToJson(s));
            Check(r.Theme == "light" && !r.CloseToTray && r.NotifyOnDetect && !r.Hotkeys && r.TrayTipShown, "設定の保存と読み込み");
            Check(SettingsStore.Load(@"Z:\does\not\exist\settings.json").Theme == AppSettings.ThemeSystem, "設定ファイルがなくても始められる");
        }

        public static void StartupCommandPointsToExe()
        {
            string exe = @"D:\Apps\WheelReading\WheelReading.exe";
            string cmd = Startup.Command(exe);
            Check(cmd == "\"" + exe + "\" --tray", "スタートアップの文字列");
            Check(Startup.PointsTo(cmd, exe), "同じ exe を指している");
            Check(Startup.PointsTo(cmd, exe.ToUpperInvariant()), "大文字小文字は気にしない");
            Check(!Startup.PointsTo(cmd, @"E:\WheelReading.exe"), "フォルダを動かしたら別物");
            Check(!Startup.PointsTo(null, exe), "登録なし");
        }

        public static void LegacyStartupIsTakenOverSafely()
        {
            string exe = @"D:\Apps\WheelReading\WheelReading.exe";
            Func<string, bool> all = x => true, none = x => false;
            Check(Startup.ValueName == "WheelReading" && Startup.LegacyValueNames.SequenceEqual(new[] { "HoiruYomi", "WheelBridge" }), "今の登録名と以前の登録名");
            Check(Startup.LegacyBelongsHere("\"D:\\Apps\\WheelReading\\ホイール読み.exe\" --tray", exe, all), "同じフォルダの古い exe なら引き継ぐ");
            Check(Startup.LegacyBelongsHere("\"d:\\apps\\wheelreading\\ホイール読み.exe\" --tray", exe, all), "大文字小文字は気にしない");
            Check(!Startup.LegacyBelongsHere("\"E:\\Old\\ホイール読み.exe\" --tray", exe, all), "別の場所に残っている古い版には触らない");
            Check(Startup.LegacyBelongsHere("\"D:\\WheelBridge\\dist\\WheelBridge.exe\" --tray", exe, none), "指している exe がもうない（フォルダごと移した）なら引き継ぐ");
            Check(!Startup.LegacyBelongsHere(null, exe, none) && !Startup.LegacyBelongsHere("\"", exe, none), "空や壊れた値は引き継がない");
        }

        public static void HotkeyRules()
        {
            Check(Hotkey.Describe(Hotkey.DefaultReset) == "Ctrl+Alt+Home" && Hotkey.Describe(Hotkey.DefaultPause) == "Ctrl+Alt+End", "既定のショートカット");
            int c = Hotkey.Encode(Hotkey.Ctrl | Hotkey.Shift, 0x52);
            Check(Hotkey.Mods(c) == (Hotkey.Ctrl | Hotkey.Shift) && Hotkey.Vk(c) == 0x52 && Hotkey.Describe(c) == "Ctrl+Shift+R", "組み合わせの保存と表示");
            Check(Hotkey.Problem(Hotkey.Ctrl, 0x52) == null && Hotkey.Problem(Hotkey.Alt, 0x31) == null, "Ctrl/Alt との組み合わせは使える");
            Check(Hotkey.Problem(0, 0x52) != null && Hotkey.Problem(Hotkey.Shift, 0x52) != null, "文字キー単独・Shift だけは使えない");
            Check(Hotkey.Problem(0, 0x78) == null, "F9 は単独でも使える");
            Check(Hotkey.Problem(Hotkey.Ctrl, 0x11) != null, "修飾キーだけは使えない");
            Check(Hotkey.Problem(Hotkey.Ctrl | Hotkey.Alt, 0x2E) != null, "Ctrl+Alt+Delete は使えない");
            Check(Hotkey.Describe(0) == "なし", "なし");
            var s = SettingsStore.FromJson("{\"ResetHotkey\":" + Hotkey.Encode(0, 0x41) + ",\"PauseHotkey\":" + Hotkey.Encode(Hotkey.Ctrl, 0x50) + "}");
            Check(s.ResetHotkey == Hotkey.DefaultReset && s.PauseHotkey == Hotkey.Encode(Hotkey.Ctrl, 0x50), "使えないキーの設定は既定に戻す");
            var d = SettingsStore.FromJson("{\"ResetHotkey\":" + Hotkey.DefaultPause + ",\"PauseHotkey\":" + Hotkey.DefaultPause + "}");
            Check(d.ResetHotkey == Hotkey.DefaultPause && d.PauseHotkey == 0, "同じキーが2つなら片方を外す");
            Check(SettingsStore.FromJson("{\"Theme\":\"dark\"}").PauseHotkey == Hotkey.DefaultPause, "古い設定ファイルは既定のキー");
        }
    }
}
