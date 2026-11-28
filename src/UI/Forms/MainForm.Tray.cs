using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;
using WheelReading.Core;
using WheelReading.Platform;

namespace WheelReading.UI
{
    /// <summary>メイン画面のうち、通知領域・隠したままの起動・ショートカットキー・閉じ方。</summary>
    partial class MainForm
    {
        NotifyIcon _tray;
        ContextMenuStrip _menu;
        ToolStripMenuItem _trayPause;

        void BuildTray()
        {
            _menu = new ContextMenuStrip { Font = Theme.Font(10.5f) };
            _menu.Items.Add("開く", null, (s, e) => ShowFromTray());
            _trayPause = new ToolStripMenuItem("一時停止", null, (s, e) => TogglePause());
            _menu.Items.Add(_trayPause);
            _menu.Items.Add("通常画面に戻す", null, (s, e) => _engine.ResetScreen());
            _menu.Items.Add("設定", null, (s, e) => { ShowFromTray(); OpenSettings(); });
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add("終了", null, (s, e) => { _reallyExit = true; Close(); });
            Theme.StyleMenu(_menu);
            _tray = new NotifyIcon { Icon = App.AppIcon, Text = "ホイール読み", ContextMenuStrip = _menu, Visible = !App.RenderMode };
            _tray.DoubleClick += (s, e) => ShowFromTray();
        }

        /// <summary>自動起動のときは窓を出さずに始める（ホットキーのため、窓の中身だけは作る）。</summary>
        protected override void SetVisibleCore(bool value)
        {
            if (_startHidden)
            {
                _startHidden = false;
                if (!IsHandleCreated) CreateHandle();
                value = false;
            }
            base.SetVisibleCore(value);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            RegisterHotkeys();
        }

        void UnregisterHotkeys()
        {
            if (IsHandleCreated) _hotkeys.Unregister(Handle);
        }

        void RegisterHotkeys()
        {
            if (App.RenderMode || !IsHandleCreated) return;
            UnregisterHotkeys();
            _hotkeyProblem = null;
            if (!_settings.Hotkeys) return;
            var failed = _hotkeys.Register(Handle, (HotkeyReset, _settings.ResetHotkey), (HotkeyPause, _settings.PauseHotkey));
            if (failed.Count > 0)
                _hotkeyProblem = string.Join("・", failed.Select(Hotkey.Describe)) + " は他のアプリが使用中のため使えません。別のキーにしてください。";
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_HOTKEY)
            {
                if (m.WParam.ToInt32() == HotkeyReset) _engine.ResetScreen();
                else if (m.WParam.ToInt32() == HotkeyPause) TogglePause();
            }
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_reallyExit && e.CloseReason == CloseReason.UserClosing && !App.RenderMode && _settings.CloseToTray)
            {
                e.Cancel = true;
                Hide();
                if (!_settings.TrayTipShown)
                {
                    _settings.TrayTipShown = true;
                    SettingsStore.Save(_settings);
                    _tray.ShowBalloonTip(4000, "ホイール読みは動作中です", "画面右下（通知領域）のアイコンから、開く・終了ができます。", ToolTipIcon.Info);
                }
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (!App.RenderMode) SystemEvents.UserPreferenceChanged -= OnSystemPreference;
            UnregisterHotkeys();
            _tray.Visible = false;
            _tray.Dispose();
            _engine.Dispose();
            base.OnFormClosed(e);
        }

        void ShowFromTray()
        {
            Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
        }

        /// <summary>ゲームを見つけたときのお知らせ（設定で ON のとき、ゲームごとに1回）。</summary>
        void OnActive(Profile p)
        {
            UpdateStatus();
            // 遊んでいるあいだだけ現れる exe（main.bin など）もあるので、見つけたときにアイコンを覚える
            if (p != null && GameIcon.Remember(p.ExePath))
                foreach (var c in _list.Controls.OfType<ProfileCard>())
                    if (string.Equals(c.Profile.ExePath, p.ExePath, StringComparison.OrdinalIgnoreCase)) c.ReloadIcon();
            if (p != null && _settings.NotifyOnDetect && _notified.Add(p.FilePath ?? p.Name))
                _tray.ShowBalloonTip(3000, "ホイール読み", "「" + p.Name + "」で動作を開始しました。", ToolTipIcon.Info);
        }
    }
}
