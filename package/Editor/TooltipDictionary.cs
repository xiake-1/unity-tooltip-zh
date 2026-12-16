using System;
using System.Collections.Generic;
using System.Text;

namespace TooltipZh
{
    // T-006：字典载体与种子加载（纯 C#、无 Unity 依赖，可离线测试）。
    // 种子以 JSON 字符串内嵌（事实来源 package/Data/tooltip-dict.seed.json，
    // 由 tools/dict/extract_and_gen.py 生成 package/Editor/Generated/TooltipDictionarySeed.cs）。
    // 加载即预解析为内存字典；Lookup 仅一次哈希查找，回调路径零 IO。
    // 用户自定义覆盖/扩展文件（T-012）经 ApplyOverrides 注入。
    public static class TooltipDictionary
    {
        static Dictionary<string, string> _map;
        static Dictionary<string, string> _cats;

        public static int Count
        {
            get { EnsureLoaded(); return _map.Count; }
        }

        public static void EnsureLoaded()
        {
            if (_map != null) return;
            _map = Parse(TooltipDictionarySeed.Json);
            _cats = ParseCats(TooltipDictionarySeed.Json);
        }

        // T-011：条目分类（inspector / addcomponent / other），供分类开关判定；未收录返回 null。
        public static string Category(string en)
        {
            EnsureLoaded();
            if (en == null || _cats == null) return null;
            string cat;
            return _cats.TryGetValue(en, out cat) ? cat : null;
        }

        public static string Lookup(string en)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(en)) return null;
            string zh;
            return _map.TryGetValue(en, out zh) ? zh : null;
        }

        public static void ApplyOverrides(IEnumerable<string> jsonTexts)
        {
            if (jsonTexts == null) return;
            EnsureLoaded();
            foreach (var text in jsonTexts)
            {
                if (string.IsNullOrEmpty(text)) continue;
                foreach (var kv in Parse(text)) _map[kv.Key] = kv.Value;
            }
        }

        // T-012：覆盖文件加载器用——重置为内建基线（清掉历史覆盖），再按序重放。
        internal static void ResetToBase()
        {
            _map = Parse(TooltipDictionarySeed.Json);
            _cats = ParseCats(TooltipDictionarySeed.Json);
        }

        internal static void ApplyMap(Dictionary<string, string> map)
        {
            EnsureLoaded();
            if (map == null) return;
            foreach (var kv in map) _map[kv.Key] = kv.Value;
        }

        // T-012：覆盖文件解析——支持数组形 [{"en":..,"zh":..}] 与映射形 {"en":..,"zh":..}；
        // 结构非法（括号失衡/未闭合字符串/顶层标量/无可识别条目）返回 false（调用方警告并跳过）。
        internal static bool TryParseOverrides(string json, out Dictionary<string, string> result)
        {
            result = new Dictionary<string, string>();
            if (json == null) return true;
            string t = json.Trim();
            if (t.Length == 0) return true; // 空文件：合法 0 条
            if (!(t.StartsWith("[", StringComparison.Ordinal) || t.StartsWith("{", StringComparison.Ordinal))) return false;

            int depth = 0;
            bool inStr = false;
            bool esc = false;
            foreach (char c in t)
            {
                if (inStr)
                {
                    if (esc) esc = false;
                    else if (c == '\\') esc = true;
                    else if (c == '"') inStr = false;
                }
                else
                {
                    if (c == '"') inStr = true;
                    else if (c == '{' || c == '[') depth++;
                    else if (c == '}' || c == ']')
                    {
                        depth--;
                        if (depth < 0) return false;
                    }
                }
            }
            if (inStr || depth != 0) return false;

            var pairs = Parse(t);
            if (pairs.Count > 0)
            {
                foreach (var kv in pairs) result[kv.Key] = kv.Value;
                return true;
            }
            if (t == "[]" || t == "{}") return true; // 空容器：合法 0 条

            // 映射形 {"en":"zh"}：顶层 string→string 对
            if (t.StartsWith("{", StringComparison.Ordinal))
            {
                int i = 1;
                bool any = false;
                bool ok = true;
                while (true)
                {
                    int kq = t.IndexOf('"', i);
                    if (kq < 0) break;
                    // 跳过空白/逗号
                    while (kq < t.Length && (t[kq] == ',' || char.IsWhiteSpace(t[kq]))) kq = t.IndexOf('"', kq + 1);
                    if (kq < 0) break;
                    int ke = ReadStringEnd(t, kq);
                    if (ke < 0) { ok = false; break; }
                    string key = ReadString(t, kq);
                    int colon = t.IndexOf(':', ke);
                    if (colon < 0) { ok = false; break; }
                    int vq = t.IndexOf('"', colon + 1);
                    if (vq < 0) { ok = false; break; }
                    int ve = ReadStringEnd(t, vq);
                    if (ve < 0) { ok = false; break; }
                    result[key] = ReadString(t, vq);
                    any = true;
                    i = ve + 1;
                }
                if (ok && any) return true;
            }
            return false;
        }

        static int ReadStringEnd(string s, int openQuote)
        {
            int k = openQuote + 1;
            while (k < s.Length)
            {
                char c = s[k];
                if (c == '"') return k;
                if (c == '\\') k += 2;
                else k++;
            }
            return -1;
        }

        // 针对 [{"en":"...","zh":"...","cat":"..."},...] 形状的手写解析器：
        // 大括号感知 + 字符串感知，处理 \n \t \r \" \\ \/ \uXXXX 转义。
        internal static Dictionary<string, string> Parse(string json)
        {
            var result = new Dictionary<string, string>();
            ParseObjects(json, (en, zh, cat) =>
            {
                // 首现优先：同 msgid 多源译文时取 po 顺序首条，避免后载覆盖（Properties... 实测）
                if (en != null && zh != null && !result.ContainsKey(en)) result[en] = zh;
            });
            return result;
        }

        internal static Dictionary<string, string> ParseCats(string json)
        {
            var result = new Dictionary<string, string>();
            ParseObjects(json, (en, zh, cat) =>
            {
                if (en != null && cat != null && !result.ContainsKey(en)) result[en] = cat;
            });
            return result;
        }

        static void ParseObjects(string json, Action<string, string, string> visit)
        {
            if (string.IsNullOrEmpty(json)) return;
            int i = 0;
            while (true)
            {
                int b = json.IndexOf('{', i);
                if (b < 0) break;
                int e = FindObjectEnd(json, b);
                if (e < 0) break;
                string obj = json.Substring(b + 1, e - b - 1);
                i = e + 1;
                visit(GetField(obj, "en"), GetField(obj, "zh"), GetField(obj, "cat"));
            }
        }

        static int FindObjectEnd(string s, int start)
        {
            int depth = 0;
            bool inStr = false;
            bool esc = false;
            for (int k = start; k < s.Length; k++)
            {
                char c = s[k];
                if (inStr)
                {
                    if (esc) esc = false;
                    else if (c == '\\') esc = true;
                    else if (c == '"') inStr = false;
                }
                else
                {
                    if (c == '"') inStr = true;
                    else if (c == '{') depth++;
                    else if (c == '}')
                    {
                        depth--;
                        if (depth == 0) return k;
                    }
                }
            }
            return -1;
        }

        static string GetField(string obj, string name)
        {
            int idx = obj.IndexOf("\"" + name + "\"", StringComparison.Ordinal);
            if (idx < 0) return null;
            idx = obj.IndexOf(':', idx + name.Length + 2);
            if (idx < 0) return null;
            int q = obj.IndexOf('"', idx + 1);
            if (q < 0) return null;
            return ReadString(obj, q);
        }

        static string ReadString(string s, int openQuote)
        {
            var sb = new StringBuilder();
            int k = openQuote + 1;
            while (k < s.Length)
            {
                char c = s[k];
                if (c == '"') break;
                if (c == '\\' && k + 1 < s.Length)
                {
                    char e = s[k + 1];
                    switch (e)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': sb.Append('\r'); break;
                        case 'u':
                            if (k + 6 <= s.Length)
                            {
                                sb.Append((char)Convert.ToInt32(s.Substring(k + 2, 4), 16));
                                k += 4;
                            }
                            break;
                        default: sb.Append(e); break;
                    }
                    k += 2;
                }
                else
                {
                    sb.Append(c);
                    k++;
                }
            }
            return sb.ToString();
        }
    }
}
