namespace WheelReading.Core
{
    /// <summary>入力の名前。文字列で保存して JSON を読みやすくする。</summary>
    public static class Inputs
    {
        public const string WheelUp = "WheelUp";
        public const string WheelDown = "WheelDown";
        public const string LeftClick = "LeftClick";
        public const string RightClick = "RightClick";
        public const string MiddleClick = "MiddleClick";
        public const string Side1 = "Side1";
        public const string Side2 = "Side2";

        // よく使うキー（中身は Key(仮想キー番号) と同じ文字列）
        public const string Enter = "Key:13";
        public const string Space = "Key:32";
        public const string Esc = "Key:27";
        public const string PageUp = "Key:33";
        public const string Home = "Key:36";

        public static string Key(int vk) => "Key:" + vk;

        public static bool IsKey(string input, out int vk)
        {
            vk = 0;
            return input != null && input.StartsWith("Key:") && int.TryParse(input.Substring(4), out vk);
        }

        /// <summary>画面に出す言い方。</summary>
        public static string Describe(string input)
        {
            if (string.IsNullOrEmpty(input)) return "なし";
            switch (input)
            {
                case WheelUp: return "ホイール上";
                case WheelDown: return "ホイール下";
                case LeftClick: return "左クリック";
                case RightClick: return "右クリック";
                case MiddleClick: return "ホイール押し込み";
                case Side1: return "サイドボタン（手前）";
                case Side2: return "サイドボタン（奥）";
            }
            int vk;
            if (IsKey(input, out vk)) return KeyNames.Name(vk) + " キー";
            return input;
        }

        public static readonly string[] MouseInputs = { WheelUp, WheelDown, LeftClick, RightClick, MiddleClick, Side1, Side2 };
    }

    public static class KeyNames
    {
        public static string Name(int vk)
        {
            switch (vk)
            {
                case 0x0D: return "Enter";
                case 0x20: return "Space";
                case 0x1B: return "Esc";
                case 0x11: return "Ctrl";
                case 0x10: return "Shift";
                case 0x12: return "Alt";
                case 0x21: return "PageUp";
                case 0x22: return "PageDown";
                case 0x24: return "Home";
                case 0x23: return "End";
                case 0x26: return "↑";
                case 0x28: return "↓";
                case 0x25: return "←";
                case 0x27: return "→";
                case 0x08: return "BackSpace";
                case 0x09: return "Tab";
                case 0x2D: return "Insert";
                case 0x2E: return "Delete";
            }
            if (vk >= 0x30 && vk <= 0x39) return ((char)vk).ToString();
            if (vk >= 0x41 && vk <= 0x5A) return ((char)vk).ToString();
            if (vk >= 0x70 && vk <= 0x87) return "F" + (vk - 0x6F);
            if (vk >= 0x60 && vk <= 0x69) return "テンキー" + (vk - 0x60);
            return "キー(" + vk + ")";
        }
    }
}
