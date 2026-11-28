using System.Collections.Generic;

namespace WheelReading.Core
{
    public struct Decision
    {
        public bool Pass;
        public string Send;
        public bool Changed;
        public string Screen;
    }

    /// <summary>「いまの画面」× 入力 → どう処理するか。フックやOSに触れない純粋なクラス。</summary>
    public class StateMachine
    {
        readonly Profile _p;
        public string Current { get; private set; }

        public StateMachine(Profile p)
        {
            _p = p;
            Current = p.FirstScreen;
        }

        public void Reset() => Current = _p.FirstScreen;

        /// <summary>この入力をゲームに渡すかだけを調べる（画面は変えない）。</summary>
        public bool WouldPass(string input)
        {
            var r = _p.Find(Current, input);
            return r == null || r.PassToGame;
        }

        /// <summary>この入力に決まりがあるか（なければ何もせず素通し）。</summary>
        public bool HasRule(string input) => _p.Find(Current, input) != null;

        public Decision Handle(string input)
        {
            var r = _p.Find(Current, input);
            if (r == null) return new Decision { Pass = true, Screen = Current };
            var d = new Decision { Pass = r.PassToGame, Send = string.IsNullOrEmpty(r.Send) ? null : r.Send };
            if (!string.IsNullOrEmpty(r.NextScreen) && r.NextScreen != Current && _p.Screens.Contains(r.NextScreen))
            {
                Current = r.NextScreen;
                d.Changed = true;
            }
            d.Screen = Current;
            return d;
        }
    }

    /// <summary>高精度ホイールの細かい回転量を 120 ごとの「1回」にまとめる。</summary>
    public class WheelAccumulator
    {
        int _acc;

        /// <summary>回転量を足し、たまった回数（符号つき）を返す。向きが変わったら溜めを捨てる。</summary>
        public int Add(int delta)
        {
            if (delta == 0) return 0;
            if ((_acc > 0 && delta < 0) || (_acc < 0 && delta > 0)) _acc = 0;
            _acc += delta;
            int n = _acc / 120;
            _acc -= n * 120;
            return n;
        }
    }
}
