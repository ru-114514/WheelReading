using System;
using System.Collections.Generic;
using WheelReading.Core;

namespace WheelReading.Platform
{
    /// <summary>
    /// どの窓が前にあっても効くショートカット（RegisterHotKey）。押されると、登録した窓に WM_HOTKEY が届く。
    /// 登録できた番号だけを覚えておき、外すときはそれだけを外す。
    /// </summary>
    sealed class GlobalHotkeys
    {
        const uint MOD_NOREPEAT = 0x4000;   // 押しっぱなしで何度も届かないようにする
        readonly HashSet<int> _ids = new HashSet<int>();

        /// <summary>登録し直す。組み合わせが 0（なし）のものは飛ばす。ほかのアプリが使っていて登録できなかった組み合わせを返す。</summary>
        public List<int> Register(IntPtr hwnd, params (int id, int code)[] keys)
        {
            Unregister(hwnd);
            var failed = new List<int>();
            foreach (var k in keys)
            {
                if (k.code == 0) continue;
                if (Native.RegisterHotKey(hwnd, k.id, (uint)Hotkey.Mods(k.code) | MOD_NOREPEAT, (uint)Hotkey.Vk(k.code))) _ids.Add(k.id);
                else failed.Add(k.code);
            }
            return failed;
        }

        public void Unregister(IntPtr hwnd)
        {
            foreach (var id in _ids) Native.UnregisterHotKey(hwnd, id);
            _ids.Clear();
        }
    }
}
