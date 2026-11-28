using System.Drawing;
using System.IO;
using System.Windows.Forms;
using WheelReading.Core;
using WheelReading.Platform;
using WheelReading.UI;

namespace WheelReading.Dev
{
    /// <summary>画面の見た目を確かめるため、各画面を PNG に保存する（--render フォルダ [dark]）。</summary>
    static class Render
    {
        public static void All(string dir, bool dark)
        {
            Theme.Use(dark);
            Directory.CreateDirectory(dir);
            string profDir = Path.Combine(dir, "profiles");
            if (Directory.Exists(profDir)) Directory.Delete(profDir, true);
            var settings = new AppSettings();   // FilePath なし＝保存しない

            var both = ProfileBuilder.Templates.Find(t => t.Id == "both").Answers;
            var sample = ProfileBuilder.Build(both, "サンプルのノベルゲーム", "sample.exe");

            // ゲームのアイコンの取り出し：自分の exe を main.bin という名前で写して試す（拡張子が exe でなくても取れるか）
            string iconDir = Path.Combine(dir, "icon_test");
            Directory.CreateDirectory(iconDir);
            string bin = Path.Combine(iconDir, "main.bin"), text = Path.Combine(iconDir, "text.bin");
            File.Copy(Application.ExecutablePath, bin, true);
            File.WriteAllText(text, "not an exe");
            var fromBin = Native.IconOf(bin, Theme.S(40));
            File.WriteAllLines(Path.Combine(dir, "icon_check.txt"), new[]
            {
                "renamed exe (main.bin) -> " + (fromBin == null ? "null" : fromBin.Width + "x" + fromBin.Height),
                "text file              -> " + (Native.IconOf(text, Theme.S(40)) == null ? "null" : "icon"),
                "missing file           -> " + (Native.IconOf(Path.Combine(iconDir, "none.exe"), Theme.S(40)) == null ? "null" : "icon"),
            });
            Directory.Delete(iconDir, true);
            GameIcon.SeedForRender(@"D:\Games\Hoshizora\main.bin", fromBin);   // 「星空の手紙」は、取り出したアイコンで表示する

            using (var main = new MainForm(profDir, settings, false)) Snap(main, Path.Combine(dir, "main_empty.png"));
            ProfileStore.Save(profDir, sample);
            ProfileStore.Save(profDir, ProfileBuilder.Build(ProfileBuilder.Templates.Find(t => t.Id == "none").Answers, "むかしのアドベンチャー", "adv.exe"));
            var off = ProfileBuilder.Build(both, "夏の日の物語", "main.bin"); off.Enabled = false;
            ProfileStore.Save(profDir, off);
            var star = ProfileBuilder.Build(both, "星空の手紙", "main.bin"); star.ExePath = @"D:\Games\Hoshizora\main.bin";
            ProfileStore.Save(profDir, star);
            var rain = ProfileBuilder.Build(both, "雨の図書館", "main.bin"); rain.ExePath = @"D:\Games\Ame\main.bin";
            ProfileStore.Save(profDir, rain);
            using (var main = new MainForm(profDir, settings, false)) Snap(main, Path.Combine(dir, "main.png"));
            using (var main = new MainForm(profDir, settings, false)) { main.SetSearchForRender("main.bin"); Snap(main, Path.Combine(dir, "main_search.png")); main.SetSearchForRender("該当なしの言葉"); Snap(main, Path.Combine(dir, "main_nomatch.png")); }

            using (var wz = new WizardForm())
                for (int i = 0; i < wz.PageCount; i++) { wz.ShowPageForRender(i); Snap(wz, Path.Combine(dir, "wizard_new_" + i + ".png")); }
            using (var wz = new WizardForm(sample))
                for (int i = 0; i < wz.PageCount; i++) { wz.ShowPageForRender(i); Snap(wz, Path.Combine(dir, "wizard_edit_" + i + ".png")); }

            using (var engine = new Engine())
            using (var t = new TryForm(engine, sample)) Snap(t, Path.Combine(dir, "try.png"));
            using (var a = new AdvancedForm(sample)) Snap(a, Path.Combine(dir, "advanced.png"));
            using (var s = new SettingsForm(settings, () => null, () => { }, _ => { })) Snap(s, Path.Combine(dir, "settings.png"));

            // ショートカットの受付（本物のキーは使わない）
            var hs = new AppSettings();
            using (var s = new SettingsForm(hs, () => null, () => { }, _ => { }))
            {
                Snap(s, Path.Combine(dir, "settings_hk0.png"));
                var log = new System.Collections.Generic.List<string>
                {
                    "Ctrl+Shift+R -> " + s.SimulateHotkey(true, Keys.Control | Keys.Shift | Keys.R),
                    "A only       -> " + s.SimulateHotkey(true, Keys.A),
                    "F9           -> " + s.SimulateHotkey(false, Keys.F9),
                    "same as reset-> " + s.SimulateHotkey(false, Keys.Control | Keys.Shift | Keys.R),
                    "Delete       -> " + s.SimulateHotkey(false, Keys.Delete),
                };
                Snap(s, Path.Combine(dir, "settings_hk1.png"));
                File.WriteAllLines(Path.Combine(dir, "hotkey_check.txt"), log);
            }

            // 開いたまま見た目を切り替えたときに、塗り残しがないか
            using (var main = new MainForm(profDir, settings, false))
            using (var t = new TryForm(main.Engine, sample))
            using (var st = new SettingsForm(settings, () => null, () => { }, _ => { }))
            {
                Snap(st, Path.Combine(dir, "switch_settings_before.png"));
                Snap(main, Path.Combine(dir, "switch_before.png"));
                Snap(t, Path.Combine(dir, "switch_try_before.png"));
                Theme.Switch(!dark);
                main.Reload();
                Snap(main, Path.Combine(dir, "switch_after.png"));
                Snap(t, Path.Combine(dir, "switch_try_after.png"));
                Snap(st, Path.Combine(dir, "switch_settings_after.png"));
                Theme.Use(dark);
            }
        }

        static void Snap(Form f, string path)
        {
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(-20000, -20000);
            f.ShowInTaskbar = false;
            if (!f.Visible) f.Show();
            Application.DoEvents();
            f.Refresh();
            Application.DoEvents();
            using (var bmp = new Bitmap(f.Width, f.Height))
            {
                f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }
        }
    }
}
