using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;

namespace WheelReading.Core
{
    public static class ProfileStore
    {
        static readonly DataContractJsonSerializer Ser = new DataContractJsonSerializer(typeof(Profile));

        public static string DefaultDir =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "profiles");

        public static string ToJson(Profile p)
        {
            using (var ms = new MemoryStream())
            {
                using (var w = JsonReaderWriterFactory.CreateJsonWriter(ms, Encoding.UTF8, false, true, "  "))
                {
                    Ser.WriteObject(w, p);
                }
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public static Profile FromJson(string json)
        {
            using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                var p = (Profile)Ser.ReadObject(ms);
                if (p.Screens == null) p.Screens = new List<string>();
                if (p.Rules == null) p.Rules = new List<Rule>();
                if (p.HoldMs <= 0) p.HoldMs = 40;
                RenameScreen(p, "ふつう", "通常");   // 1.1.0 までの画面名を、今の呼び方にそろえる
                return p;
            }
        }

        static void RenameScreen(Profile p, string from, string to)
        {
            if (!p.Screens.Contains(from) || p.Screens.Contains(to)) return;
            for (int i = 0; i < p.Screens.Count; i++) if (p.Screens[i] == from) p.Screens[i] = to;
            foreach (var r in p.Rules)
            {
                if (r.Screen == from) r.Screen = to;
                if (r.NextScreen == from) r.NextScreen = to;
            }
        }

        public static List<Profile> LoadAll(string dir)
        {
            var list = new List<Profile>();
            if (!Directory.Exists(dir)) return list;
            foreach (var f in Directory.GetFiles(dir, "*.json").OrderBy(x => x))
            {
                try
                {
                    var p = FromJson(File.ReadAllText(f, Encoding.UTF8));
                    p.FilePath = f;
                    list.Add(p);
                }
                catch
                {
                    // 壊れたファイルは読み飛ばす（消さない）
                }
            }
            return list;
        }

        public static void Save(string dir, Profile p)
        {
            Directory.CreateDirectory(dir);
            if (string.IsNullOrEmpty(p.FilePath))
            {
                string baseName = SafeFileName(string.IsNullOrWhiteSpace(p.Name) ? p.ExeName : p.Name);
                string path = Path.Combine(dir, baseName + ".json");
                int n = 2;
                while (File.Exists(path)) path = Path.Combine(dir, baseName + "_" + n++ + ".json");
                p.FilePath = path;
            }
            File.WriteAllText(p.FilePath, ToJson(p), new UTF8Encoding(false));
        }

        public static void Delete(Profile p)
        {
            if (!string.IsNullOrEmpty(p.FilePath) && File.Exists(p.FilePath)) File.Delete(p.FilePath);
        }

        static string SafeFileName(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) s = "game";
            foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s.Length > 60 ? s.Substring(0, 60) : s;
        }
    }
}
