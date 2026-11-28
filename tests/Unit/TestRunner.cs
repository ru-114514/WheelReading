using System;
using System.Linq;
using System.Reflection;
using WheelReading.Core;

namespace WheelReading.Tests
{
    /// <summary>
    /// 小さなテストの仕組み（NuGet を使わないため自作）。
    /// 名前が「〜Tests」のクラスにある、引数のない public static void メソッドを、書いた順にすべて実行する。
    /// </summary>
    static class T
    {
        static int _fail, _pass;
        static string _current;

        public static void Check(bool cond, string name)
        {
            if (cond) { _pass++; }
            else { _fail++; Console.WriteLine("FAIL: " + _current + " - " + name); }
        }

        /// <summary>よく使う見本：「上でバックログを開き、右クリックか Esc で閉じる」ゲーム。</summary>
        public static Profile Sample() =>
            ProfileBuilder.Build(ProfileBuilder.Templates.First(t => t.Id == "both").Answers, "サンプル", "sample.exe");

        static int Main()
        {
            var tests = typeof(T).Assembly.GetTypes()
                .Where(c => c.Namespace == typeof(T).Namespace && c.Name.EndsWith("Tests"))
                .OrderBy(c => c.Name)
                .SelectMany(c => c.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .Where(m => m.ReturnType == typeof(void) && m.GetParameters().Length == 0)
                    .OrderBy(m => m.MetadataToken));
            int methods = 0;
            foreach (var m in tests)
            {
                _current = m.DeclaringType.Name + "." + m.Name;
                methods++;
                try { m.Invoke(null, null); }
                catch (TargetInvocationException ex) { _fail++; Console.WriteLine("FAIL: " + _current + " - 例外 " + ex.InnerException); }
            }
            Console.WriteLine("pass " + _pass + " / fail " + _fail + "  (" + methods + " tests)");
            return _fail == 0 && methods > 0 ? 0 : 1;
        }
    }
}
