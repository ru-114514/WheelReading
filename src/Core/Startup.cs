using System;
using System.IO;
using Microsoft.Win32;

namespace WheelReading.Core
{
    /// <summary>
    /// 「パソコンを起動したら自動で動かす」。今のユーザーの Run キー（HKCU）に、この exe の場所を1つ書くだけ。
    /// 管理者の権限はいらない。exe を動かした場合は、古い場所を指したままになるので比べて確かめる。
    /// </summary>
    public static class Startup
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string ValueName = "WheelReading";
        /// <summary>
        /// 以前の登録名。HoiruYomi は exe 名が「ホイール読み.exe」だったころ、WheelBridge は名前をそろえる途中の一時的なもの。
        /// </summary>
        public static readonly string[] LegacyValueNames = { "HoiruYomi", "WheelBridge" };
        public const string TrayArg = "--tray";

        /// <summary>Run キーに書く文字列。</summary>
        public static string Command(string exePath) => "\"" + exePath + "\" " + TrayArg;

        /// <summary>書かれている文字列が、この exe を指しているか。</summary>
        public static bool PointsTo(string command, string exePath)
        {
            if (string.IsNullOrEmpty(command) || string.IsNullOrEmpty(exePath)) return false;
            string c = command.Trim();
            string path = c.StartsWith("\"") ? c.Substring(1, Math.Max(0, c.IndexOf('"', 1) - 1)) : c.Split(' ')[0];
            return string.Equals(Path.GetFullPath(path), Path.GetFullPath(exePath), StringComparison.OrdinalIgnoreCase);
        }

        public static string Read()
        {
            try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k?.GetValue(ValueName) as string; }
            catch { return null; }
        }

        /// <summary>登録されていて、しかもこの exe を指しているか。</summary>
        public static bool IsEnabled(string exePath) => PointsTo(Read(), exePath);

        /// <summary>別の場所の exe を指したまま残っているか（フォルダを動かしたとき）。</summary>
        public static bool IsStale(string exePath) { var c = Read(); return c != null && !PointsTo(c, exePath); }

        /// <summary>
        /// 以前の名前の登録を、この exe が引き継いでよいか。
        /// 同じフォルダの exe（名前だけ変わった古い exe）を指している、または指している exe がもうない（フォルダごと移した・消した）ときは引き継ぐ。
        /// 別の場所に残っている古い版を指しているときは、その版のものなので引き継がない。
        /// </summary>
        public static bool LegacyBelongsHere(string command, string exePath, Func<string, bool> exists)
        {
            if (string.IsNullOrEmpty(command) || string.IsNullOrEmpty(exePath)) return false;
            try
            {
                string c = command.Trim();
                string path = c.StartsWith("\"") ? c.Substring(1, Math.Max(0, c.IndexOf('"', 1) - 1)) : c.Split(' ')[0];
                if (string.IsNullOrWhiteSpace(path)) return false;
                bool sameFolder = string.Equals(Path.GetDirectoryName(Path.GetFullPath(path)), Path.GetDirectoryName(Path.GetFullPath(exePath)), StringComparison.OrdinalIgnoreCase);
                return sameFolder || !exists(path);
            }
            catch { return false; }
        }

        /// <summary>
        /// 以前の名前で自動起動を登録していたら、今の名前に移す（ON のまま、この exe を指すように直す）。
        /// </summary>
        public static void MigrateLegacy(string exePath)
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null) return;
                    foreach (var name in LegacyValueNames)
                    {
                        var old = k.GetValue(name) as string;
                        if (old == null || !LegacyBelongsHere(old, exePath, File.Exists)) continue;
                        k.SetValue(ValueName, Command(exePath), RegistryValueKind.String);
                        k.DeleteValue(name, false);
                    }
                }
            }
            catch { }
        }

        public static bool Set(bool on, string exePath)
        {
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (on) k.SetValue(ValueName, Command(exePath), RegistryValueKind.String);
                    else if (k.GetValue(ValueName) != null) k.DeleteValue(ValueName, false);
                }
                return true;
            }
            catch { return false; }
        }
    }
}
