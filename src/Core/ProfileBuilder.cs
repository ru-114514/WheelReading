using System.Collections.Generic;
using System.Runtime.Serialization;

namespace WheelReading.Core
{
    [DataContract]
    public class WizardAnswers
    {
        public const string Nothing = "nothing";
        public const string Opens = "opens";
        public const string Other = "other";

        [DataMember(Order = 1)] public string Template { get; set; } = "";
        /// <summary>上ホイールを回すと、元々ゲームで何が起きるか。</summary>
        [DataMember(Order = 2)] public string WheelUpOriginal { get; set; } = Nothing;
        [DataMember(Order = 3)] public string WheelDownOriginal { get; set; } = Nothing;
        /// <summary>ホイールで開く画面の呼び名。</summary>
        [DataMember(Order = 4)] public string ScreenName { get; set; } = "バックログ";
        /// <summary>その画面を閉じる操作。</summary>
        [DataMember(Order = 5)] public List<string> CloseInputs { get; set; } = new List<string>();
        /// <summary>ホイール以外でその画面が開く操作。</summary>
        [DataMember(Order = 6)] public List<string> ExtraOpenInputs { get; set; } = new List<string>();
        /// <summary>上ホイールでさせたい操作（空＝ゲームのまま）。</summary>
        [DataMember(Order = 7)] public string WheelUpSend { get; set; } = "";
        [DataMember(Order = 8)] public string WheelDownSend { get; set; } = "";

        /// <summary>バックログなどの別画面に入る操作があるか（ホイールでもキーでも）。</summary>
        public bool AnyOpens => WheelUpOriginal == Opens || WheelDownOriginal == Opens
            || (ExtraOpenInputs != null && ExtraOpenInputs.Count > 0);

        public WizardAnswers Clone()
        {
            var c = (WizardAnswers)MemberwiseClone();
            c.CloseInputs = new List<string>(CloseInputs ?? new List<string>());
            c.ExtraOpenInputs = new List<string>(ExtraOpenInputs ?? new List<string>());
            return c;
        }
    }

    public class Template
    {
        public string Id;
        public string Title;
        public string Description;
        public WizardAnswers Answers;
    }

    public static class ProfileBuilder
    {
        public const string Normal = "通常";

        public static readonly List<Template> Templates = new List<Template>
        {
            new Template
            {
                Id = "none", Title = "ホイールが全く効かない",
                Description = "回しても何も起きない。\n下ホイールで文章を進めたい。",
                Answers = new WizardAnswers
                {
                    Template = "none", WheelUpOriginal = WizardAnswers.Nothing, WheelDownOriginal = WizardAnswers.Nothing,
                    WheelDownSend = Inputs.Enter,
                }
            },
            new Template
            {
                Id = "both", Title = "上でも下でもバックログが開く",
                Description = "どちらに回してもバックログに入ってしまう。\n下ホイールは文章送りにしたい。",
                Answers = new WizardAnswers
                {
                    Template = "both", WheelUpOriginal = WizardAnswers.Opens, WheelDownOriginal = WizardAnswers.Opens,
                    CloseInputs = new List<string> { Inputs.RightClick, Inputs.Esc },
                    WheelDownSend = Inputs.Enter,
                }
            },
            new Template
            {
                Id = "up", Title = "上ホイールだけバックログが開く",
                Description = "上はバックログ、下は何も起きない。\n下ホイールで文章を進めたい。",
                Answers = new WizardAnswers
                {
                    Template = "up", WheelUpOriginal = WizardAnswers.Opens, WheelDownOriginal = WizardAnswers.Nothing,
                    CloseInputs = new List<string> { Inputs.RightClick, Inputs.Esc },
                    WheelDownSend = Inputs.Enter,
                }
            },
        };

        public static Profile Build(WizardAnswers a, string name, string exe)
        {
            var p = new Profile { Name = name, ExeName = exe, Answers = a.Clone() };
            p.Screens.Add(Normal);
            string screen = null;
            if (a.AnyOpens)
            {
                screen = string.IsNullOrWhiteSpace(a.ScreenName) ? "バックログ" : a.ScreenName.Trim();
                if (screen == Normal) screen += "画面";
                p.Screens.Add(screen);
            }

            AddWheel(p, Inputs.WheelUp, a.WheelUpOriginal, a.WheelUpSend, screen);
            AddWheel(p, Inputs.WheelDown, a.WheelDownOriginal, a.WheelDownSend, screen);

            if (screen != null)
            {
                foreach (var inp in a.ExtraOpenInputs ?? new List<string>())
                    if (p.Find(Normal, inp) == null)
                        p.Rules.Add(new Rule { Screen = Normal, Input = inp, PassToGame = true, NextScreen = screen });
                foreach (var inp in a.CloseInputs ?? new List<string>())
                    if (p.Find(screen, inp) == null)
                        p.Rules.Add(new Rule { Screen = screen, Input = inp, PassToGame = true, NextScreen = Normal });
            }
            return p;
        }

        static void AddWheel(Profile p, string input, string original, string send, string screen)
        {
            if (!string.IsNullOrEmpty(send))
                p.Rules.Add(new Rule { Screen = Normal, Input = input, PassToGame = false, Send = send });
            else if (original == WizardAnswers.Opens && screen != null)
                p.Rules.Add(new Rule { Screen = Normal, Input = input, PassToGame = true, NextScreen = screen });
        }

        /// <summary>プロファイルを、だれでも読める文にする。</summary>
        public static List<string> Explain(Profile p)
        {
            var lines = new List<string>();
            foreach (var s in p.Screens)
            {
                var rules = p.Rules.FindAll(r => r.Screen == s);
                if (rules.Count == 0) continue;
                lines.Add("【" + s + "のとき】");
                foreach (var r in rules) lines.Add("　・" + ExplainRule(r));
            }
            if (lines.Count == 0) lines.Add("（設定なし。ゲーム本来の動作のままです）");
            return lines;
        }

        public static string ExplainRule(Rule r)
        {
            string head = Inputs.Describe(r.Input) + "を";
            string body;
            if (!r.PassToGame && r.Send != null && r.Send != "")
                body = "ゲームに渡さず、代わりに「" + Inputs.Describe(r.Send) + "」を押す";
            else if (!r.PassToGame)
                body = "ゲームに渡さない";
            else if (r.Send != null && r.Send != "")
                body = "ゲームに渡し、さらに「" + Inputs.Describe(r.Send) + "」も押す";
            else
                body = "そのままゲームに渡す";
            if (!string.IsNullOrEmpty(r.NextScreen)) body += "。そのあと「" + r.NextScreen + "」の画面とみなす";
            return head + body;
        }
    }
}
