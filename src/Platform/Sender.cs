using System;
using System.Collections.Concurrent;
using System.Threading;
using WheelReading.Core;

namespace WheelReading.Platform
{
    /// <summary>キーやクリックを別スレッドで送る。フックの中では待たないため。</summary>
    sealed class Sender : IDisposable
    {
        const int MinGapMs = 50;   // 連続で送るときの最低間隔
        const int MaxQueue = 6;    // 回しすぎたときに溜めすぎない

        readonly BlockingCollection<Job> _q = new BlockingCollection<Job>();
        readonly Thread _t;

        struct Job { public string Send; public int HoldMs; public bool ScanCode; }

        public Sender()
        {
            _t = new Thread(Run) { IsBackground = true, Name = "WheelReading.Sender" };
            _t.Start();
        }

        public void Enqueue(string send, int holdMs, bool scanCode)
        {
            if (string.IsNullOrEmpty(send) || _q.Count >= MaxQueue) return;
            _q.Add(new Job { Send = send, HoldMs = Math.Max(10, Math.Min(500, holdMs)), ScanCode = scanCode });
        }

        void Run()
        {
            foreach (var j in _q.GetConsumingEnumerable())
            {
                try
                {
                    if (j.Send == Inputs.LeftClick)
                    {
                        Native.LeftButton(false); Thread.Sleep(j.HoldMs); Native.LeftButton(true);
                    }
                    else if (Inputs.IsKey(j.Send, out int vk))
                    {
                        Native.Key(vk, false, j.ScanCode); Thread.Sleep(j.HoldMs); Native.Key(vk, true, j.ScanCode);
                    }
                }
                catch { }
                Thread.Sleep(MinGapMs);
            }
        }

        public void Dispose() => _q.CompleteAdding();
    }
}
