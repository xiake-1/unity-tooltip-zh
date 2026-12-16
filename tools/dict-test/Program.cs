using System;
using System.Collections.Generic;
using TooltipZh;

namespace TooltipDictTest
{
    // T-006 离线验证：种子预加载、命中查找、未命中返回 null、覆盖注入。
    internal static class Program
    {
        private static int Main()
        {
            int failures = 0;

            TooltipDictionary.EnsureLoaded();
            Console.WriteLine("count=" + TooltipDictionary.Count);
            if (TooltipDictionary.Count < 200) { Console.WriteLine("FAIL: seed too small"); failures++; }

            string hitKey = "The local position of this GameObject relative to the parent.";
            string hit = TooltipDictionary.Lookup(hitKey);
            Console.WriteLine("hit=" + hit);
            if (hit != "此游戏对象相对于父级的局部位置。") { Console.WriteLine("FAIL: position tooltip mismatch"); failures++; }

            string massKey = "Mass of this rigid body.";
            string mass = TooltipDictionary.Lookup(massKey);
            if (mass != "此刚体的质量。") { Console.WriteLine("FAIL: mass tooltip mismatch"); failures++; }
            else Console.WriteLine("mass hit OK");

            string miss = TooltipDictionary.Lookup("This string is not in the dictionary.");
            if (miss != null) { Console.WriteLine("FAIL: miss should return null"); failures++; }
            else Console.WriteLine("miss=null OK");

            string nullEn = TooltipDictionary.Lookup(null);
            if (nullEn != null) { Console.WriteLine("FAIL: null input should return null"); failures++; }

            int before = TooltipDictionary.Count;
            TooltipDictionary.ApplyOverrides(new[] { "[{\"en\":\"" + hitKey + "\",\"zh\":\"覆盖译文\"}]" });
            string overridden = TooltipDictionary.Lookup(hitKey);
            if (overridden != "覆盖译文") { Console.WriteLine("FAIL: override not applied"); failures++; }
            else Console.WriteLine("override OK");
            if (TooltipDictionary.Count != before) { Console.WriteLine("FAIL: override changed count"); failures++; }

            // T-012：覆盖文件解析（数组形/映射形/非法）
            Dictionary<string, string> m1, m2, m3, m4;
            bool ok1 = TooltipDictionary.TryParseOverrides("[{\"en\":\"A\",\"zh\":\"甲\"},{\"en\":\"B\",\"zh\":\"乙\"}]", out m1);
            bool ok2 = TooltipDictionary.TryParseOverrides("{\"A\":\"甲\",\"B\":\"乙\"}", out m2);
            bool ok3 = TooltipDictionary.TryParseOverrides("{oops", out m3);
            bool ok4 = TooltipDictionary.TryParseOverrides("not json", out m4);
            if (!ok1 || m1["A"] != "甲" || m1["B"] != "乙") { Console.WriteLine("FAIL: array form parse"); failures++; }
            else Console.WriteLine("array form OK");
            if (!ok2 || m2["A"] != "甲" || m2["B"] != "乙") { Console.WriteLine("FAIL: map form parse"); failures++; }
            else Console.WriteLine("map form OK");
            if (ok3) { Console.WriteLine("FAIL: unbalanced should be invalid"); failures++; }
            else Console.WriteLine("unbalanced invalid OK");
            if (ok4) { Console.WriteLine("FAIL: scalar should be invalid"); failures++; }
            else Console.WriteLine("scalar invalid OK");
            foreach (var bad in new[] {
                "{\"A\":\"B\" \"C\":\"D\"}", "[{\"en\":\"A\",\"zh\":\"B\"}]garbage",
                "{\"A\":1}", "{\"A\":\"\\q\"}", "{\"A\":\"\\uZZZZ\"}", "{\"A\":\"B\",}",
                "[{\"en\":\"A\",\"zh\":\"B\"},{\"en\":\"C\"}]", "{\"A\":\"a\nb\"}", "[}", ""
            })
            {
                if (TooltipDictionary.TryParseOverrides(bad, out var invalid) || invalid.Count != 0)
                {
                    Console.WriteLine("FAIL: accepted invalid input " + bad);
                    failures++;
                }
            }
            TooltipDictionary.ApplyOverrides(new[] { "{\"new\":\"\\u4e2d\\n\\t\\\"\"}" });
            if (TooltipDictionary.Lookup("new") != "中\n\t\"" || TooltipDictionary.Count != before + 1) failures++;
            TooltipDictionary.ResetToBase();
            if (TooltipDictionary.Lookup("new") != null || TooltipDictionary.Count != before) failures++;
            if (TooltipDictionary.Lookup(hitKey) != "此游戏对象相对于父级的局部位置。") { Console.WriteLine("FAIL: ResetToBase"); failures++; }
            else Console.WriteLine("ResetToBase OK");

            Console.WriteLine(failures == 0 ? "ALL PASS" : ("FAILURES=" + failures));
            return failures == 0 ? 0 : 1;
        }
    }
}
