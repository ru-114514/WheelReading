using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace WheelReading.Core
{
    [DataContract]
    public class Rule
    {
        /// <summary>どの画面のときの決まりか。</summary>
        [DataMember(Order = 1)] public string Screen { get; set; }
        /// <summary>きっかけになる入力。</summary>
        [DataMember(Order = 2)] public string Input { get; set; }
        /// <summary>その入力をゲームにも渡すか。</summary>
        [DataMember(Order = 3)] public bool PassToGame { get; set; } = true;
        /// <summary>かわりに（または追加で）送る操作。空ならなし。</summary>
        [DataMember(Order = 4)] public string Send { get; set; }
        /// <summary>このあと切り替わる画面。空なら変わらない。</summary>
        [DataMember(Order = 5)] public string NextScreen { get; set; }

        public Rule Clone() => (Rule)MemberwiseClone();
    }

    [DataContract]
    public class Profile
    {
        [DataMember(Order = 1)] public string Name { get; set; } = "";
        /// <summary>照合する exe のファイル名（例: game.exe）。大文字小文字は区別しない。</summary>
        [DataMember(Order = 2)] public string ExeName { get; set; } = "";
        [DataMember(Order = 3)] public bool Enabled { get; set; } = true;
        /// <summary>画面の名前。先頭が「最初の画面」。</summary>
        [DataMember(Order = 4)] public List<string> Screens { get; set; } = new List<string>();
        [DataMember(Order = 5)] public List<Rule> Rules { get; set; } = new List<Rule>();
        /// <summary>キーを押している時間（ミリ秒）。</summary>
        [DataMember(Order = 6)] public int HoldMs { get; set; } = 40;
        /// <summary>スキャンコードで送る（古いゲーム向け）。</summary>
        [DataMember(Order = 7)] public bool UseScanCode { get; set; } = true;
        /// <summary>ウィザードの答え。あとで「なおす」ときに使う。</summary>
        [DataMember(Order = 8)] public WizardAnswers Answers { get; set; }
        /// <summary>「くわしく」画面で直接直したか（なおすと上書きされる注意を出す）。</summary>
        [DataMember(Order = 9)] public bool ManuallyEdited { get; set; }
        /// <summary>
        /// exe の場所（フルパス）。同じ exe 名の別のゲームと区別するために使う。空なら exe 名だけで照合する。
        /// 書き出したファイルには入れない（フォルダ名に個人の情報が入ることがあるため）。
        /// </summary>
        [DataMember(Order = 10, EmitDefaultValue = false)] public string ExePath { get; set; }

        /// <summary>保存先ファイル名（保存しない）。</summary>
        public string FilePath { get; set; }

        public string FirstScreen => Screens.Count > 0 ? Screens[0] : "";

        public bool UsesKeyboard => Rules.Any(r => Inputs.IsKey(r.Input, out _));

        public Rule Find(string screen, string input) =>
            Rules.FirstOrDefault(r => r.Screen == screen && r.Input == input);
    }
}
