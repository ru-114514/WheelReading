using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using WheelReading.Core;
using WheelReading.UI;
using WheelReading.Dev;

namespace WheelReading
{
    static class App
    {
        static Mutex _mutex;
        public static bool RenderMode;
        public static Icon AppIcon, AppIconActive, AppIconGray;
        public static string Version => Application.ProductVersion;

        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            AppIcon = Theme.MakeIcon(Theme.IconBlue);
            AppIconActive = Theme.MakeIcon(Theme.IconGreen);
            AppIconGray = Theme.MakeIcon(Theme.IconGray);

            if (args.Length >= 2 && args[0] == "--render")
            {
                // 画面の確認用。本物の settings.json やレジストリには書かない
                RenderMode = true;
                Render.All(args[1], args.Length >= 3 && args[2] == "dark");
                return 0;
            }

            var settings = SettingsStore.Load(SettingsStore.DefaultPath);
            Theme.Use(Theme.WantsDark(settings.Theme));
            bool tray = Array.IndexOf(args, Startup.TrayArg) >= 0;

            _mutex = new Mutex(true, "WheelReading.SingleInstance", out bool first);
            if (!first)
            {
                // 自動起動のときは黙って終わる（手で開いたときだけ案内する）
                if (!tray)
                    MessageBox.Show("ホイール読みは既に起動しています。\n画面右下（通知領域）のアイコンから開けます。", "ホイール読み", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }
            Startup.MigrateLegacy(Application.ExecutablePath);   // 古い名前での自動起動の登録を、今の名前に移す
            Application.Run(new MainForm(ProfileStore.DefaultDir, settings, tray));
            try { _mutex?.ReleaseMutex(); } catch { }
            return 0;
        }

        /// <summary>エクスプローラーでフォルダを開く。</summary>
        public static void OpenFolder(string dir)
        {
            try
            {
                Directory.CreateDirectory(dir);
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + dir.TrimEnd('\\') + "\"") { UseShellExecute = true });
            }
            catch { }
        }

        /// <summary>管理者として開き直す。断られたら false（そのまま動き続ける）。</summary>
        public static bool RestartAsAdmin()
        {
            try
            {
                _mutex?.ReleaseMutex();
                _mutex?.Dispose();
                _mutex = null;
                Process.Start(new ProcessStartInfo(Application.ExecutablePath) { Verb = "runas", UseShellExecute = true });
                Application.Exit();
                return true;
            }
            catch
            {
                // 「いいえ」を押されたら、そのまま続ける
                _mutex = new Mutex(true, "WheelReading.SingleInstance", out _);
                return false;
            }
        }
    }
}
