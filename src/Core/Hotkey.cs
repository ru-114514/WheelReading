namespace WheelReading.Core
{
    /// <summary>
    /// ショートカットキーの組み合わせ。1つの int に「修飾キー（RegisterHotKey の値）×0x10000 ＋ 仮想キー」で入れる。
    /// </summary>
    public static class Hotkey
    {
        public const int Alt = 0x1, Ctrl = 0x2, Shift = 0x4;
        public static readonly int DefaultReset = Encode(Ctrl | Alt, 0x24);   // Ctrl+Alt+Home
        public static readonly int DefaultPause = Encode(Ctrl | Alt, 0x23);   // Ctrl+Alt+End

        public static int Encode(int mods, int vk) => vk == 0 ? 0 : ((mods & 0x7) << 16) | (vk & 0xFFFF);
        public static int Mods(int code) => (code >> 16) & 0x7;
        public static int Vk(int code) => code & 0xFFFF;

        static bool IsFunctionKey(int vk) => vk >= 0x70 && vk <= 0x87;
        static bool IsModifierKey(int vk) => vk == 0x10 || vk == 0x11 || vk == 0x12 || (vk >= 0xA0 && vk <= 0xA5) || vk == 0x5B || vk == 0x5C;

        /// <summary>
        /// 使える組み合わせか。ふだんの入力を横取りしないよう、Ctrl か Alt を含むこと（F1～F24 は単独でも可）。
        /// 理由を返す（null なら使える）。
        /// </summary>
        public static string Problem(int mods, int vk)
        {
            if (vk == 0 || IsModifierKey(vk)) return "Ctrl や Alt と一緒に、ほかのキーを押してください。";
            if (IsFunctionKey(vk)) return null;
            if ((mods & (Ctrl | Alt)) == 0) return "文字の入力を邪魔しないよう、Ctrl か Alt と組み合わせてください（F1～F12 は単独でも使えます）。";
            if (vk == 0x2E && (mods & (Ctrl | Alt)) == (Ctrl | Alt)) return "Ctrl+Alt+Delete は Windows が使うため、選べません。";
            return null;
        }

        public static string Describe(int code)
        {
            if (code == 0) return "なし";
            int m = Mods(code);
            string s = "";
            if ((m & Ctrl) != 0) s += "Ctrl+";
            if ((m & Alt) != 0) s += "Alt+";
            if ((m & Shift) != 0) s += "Shift+";
            return s + KeyNames.Name(Vk(code));
        }
    }
}
