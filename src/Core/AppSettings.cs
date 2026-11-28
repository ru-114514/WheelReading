using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace WheelReading.Core
{
    /// <summary>アプリ全体の設定。exe の横の settings.json に保存する（スタートアップだけはレジストリが正）。</summary>
    [DataContract]
    public class AppSettings
    {
        public const string ThemeSystem = "system", ThemeLight = "light", ThemeDark = "dark";

        /// <summary>見た目："system"（パソコンに合わせる）/"light"/"dark"。</summary>
        [DataMember(Order = 1)] public string Theme { get; set; } = ThemeSystem;
        /// <summary>×ボタンで閉じても、通知領域で動き続ける。</summary>
        [DataMember(Order = 2)] public bool CloseToTray { get; set; } = true;
        /// <summary>登録したゲームが前に出たら、画面の右下でお知らせする。</summary>
        [DataMember(Order = 3)] public bool NotifyOnDetect { get; set; }
        /// <summary>ショートカットキーを使うか（キーの組み合わせは下の2つ）。</summary>
        [DataMember(Order = 4)] public bool Hotkeys { get; set; } = true;
        /// <summary>「通知領域で動いています」の案内を一度出したか。</summary>
        [DataMember(Order = 5)] public bool TrayTipShown { get; set; }
        /// <summary>「通常画面に戻す」のキー。Hotkey.Encode の値。0 なら使わない。</summary>
        [DataMember(Order = 6)] public int ResetHotkey { get; set; } = Hotkey.DefaultReset;
        /// <summary>「一時停止・再開」のキー。0 なら使わない。</summary>
        [DataMember(Order = 7)] public int PauseHotkey { get; set; } = Hotkey.DefaultPause;

        /// <summary>保存先（保存しない）。null なら保存しない（画面の確認用など）。</summary>
        public string FilePath { get; set; }

        [OnDeserializing]
        void Defaults(StreamingContext c)
        {
            // 古い settings.json に項目がないときも、既定値で始める
            Theme = ThemeSystem; CloseToTray = true; Hotkeys = true;
            ResetHotkey = Hotkey.DefaultReset; PauseHotkey = Hotkey.DefaultPause;
        }

        public bool IsValidTheme => Theme == ThemeSystem || Theme == ThemeLight || Theme == ThemeDark;
    }

    public static class SettingsStore
    {
        static readonly DataContractJsonSerializer Ser = new DataContractJsonSerializer(typeof(AppSettings));

        public static string DefaultPath =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json");

        public static string ToJson(AppSettings s)
        {
            using (var ms = new MemoryStream())
            {
                using (var w = JsonReaderWriterFactory.CreateJsonWriter(ms, Encoding.UTF8, false, true, "  "))
                    Ser.WriteObject(w, s);
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public static AppSettings FromJson(string json)
        {
            using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                var s = (AppSettings)Ser.ReadObject(ms);
                if (!s.IsValidTheme) s.Theme = AppSettings.ThemeSystem;
                // 壊れた値や、使えない組み合わせは既定に戻す
                if (s.ResetHotkey != 0 && Hotkey.Problem(Hotkey.Mods(s.ResetHotkey), Hotkey.Vk(s.ResetHotkey)) != null) s.ResetHotkey = Hotkey.DefaultReset;
                if (s.PauseHotkey != 0 && Hotkey.Problem(Hotkey.Mods(s.PauseHotkey), Hotkey.Vk(s.PauseHotkey)) != null) s.PauseHotkey = Hotkey.DefaultPause;
                if (s.ResetHotkey != 0 && s.ResetHotkey == s.PauseHotkey) s.PauseHotkey = 0;
                return s;
            }
        }

        /// <summary>読めなければ既定値で始める（壊れたファイルは消さない）。</summary>
        public static AppSettings Load(string path)
        {
            AppSettings s;
            try { s = File.Exists(path) ? FromJson(File.ReadAllText(path, Encoding.UTF8)) : new AppSettings(); }
            catch { s = new AppSettings(); }
            s.FilePath = path;
            return s;
        }

        /// <summary>書けない場所（読み取り専用のフォルダなど）では、黙って保存をあきらめる。</summary>
        public static bool Save(AppSettings s)
        {
            if (string.IsNullOrEmpty(s.FilePath)) return false;
            try { File.WriteAllText(s.FilePath, ToJson(s), new UTF8Encoding(false)); return true; }
            catch { return false; }
        }
    }
}
