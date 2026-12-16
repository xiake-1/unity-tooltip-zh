using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace TooltipZh
{
    public static class TooltipDictionary
    {
        // CLR 保证首次访问时只解析一次。覆盖层构建完成后再发布，读取期间不修改。
        static class Seed
        {
            internal static readonly Dictionary<string, string> Words = new Dictionary<string, string>();
            internal static readonly Dictionary<string, string> Categories = new Dictionary<string, string>();

            static Seed()
            {
                new Reader(TooltipDictionarySeed.Json).Read(Words, Categories);
            }
        }

        static volatile Dictionary<string, string> _overrides = new Dictionary<string, string>();

        public static int Count
        {
            get
            {
                int n = Seed.Words.Count;
                foreach (var key in _overrides.Keys)
                    if (!Seed.Words.ContainsKey(key)) n++;
                return n;
            }
        }

        public static void EnsureLoaded() { _ = Seed.Words; }

        public static string Category(string en)
        {
            return en != null && Seed.Categories.TryGetValue(en, out var cat) ? cat : null;
        }

        public static string Lookup(string en)
        {
            if (string.IsNullOrEmpty(en)) return null;
            var layer = _overrides;
            if (layer.Count != 0 && layer.TryGetValue(en, out var custom)) return custom;
            return Seed.Words.TryGetValue(en, out var zh) ? zh : null;
        }

        public static void ApplyOverrides(IEnumerable<string> jsonTexts)
        {
            if (jsonTexts == null) return;
            var next = new Dictionary<string, string>(_overrides);
            foreach (var text in jsonTexts)
                if (TryParseOverrides(text, out var map))
                    foreach (var pair in map) next[pair.Key] = pair.Value;
            ReplaceOverrides(next);
        }

        internal static void ResetToBase() => ReplaceOverrides(new Dictionary<string, string>());
        internal static void ReplaceOverrides(Dictionary<string, string> next) => _overrides = next;

        internal static bool TryParseOverrides(string json, out Dictionary<string, string> result)
        {
            result = new Dictionary<string, string>();
            if (string.IsNullOrWhiteSpace(json)) return false;
            try
            {
                new Reader(json).Read(result, null);
                return true;
            }
            catch (FormatException)
            {
                result.Clear();
                return false;
            }
        }

        // 仅接受字符串映射或 en/zh 对象数组。按语法消费整个输入，禁止部分提交。
        sealed class Reader
        {
            readonly string _text;
            int _pos;

            internal Reader(string text) { _text = text; }

            void Space()
            {
                while (_pos < _text.Length && " \r\n\t".IndexOf(_text[_pos]) >= 0) _pos++;
            }

            bool Take(char c)
            {
                Space();
                if (_pos == _text.Length || _text[_pos] != c) return false;
                _pos++;
                return true;
            }

            void Require(char c)
            {
                if (!Take(c)) throw new FormatException("Expected " + c + " at " + _pos);
            }

            internal void Read(Dictionary<string, string> words, Dictionary<string, string> categories)
            {
                if (Take('['))
                {
                    if (!Take(']'))
                    {
                        do
                        {
                            Require('{');
                            string en = null, zh = null, cat = null;
                            do
                            {
                                string key = Token();
                                Require(':');
                                string value = Token();
                                switch (key)
                                {
                                    case "en" when en == null: en = value; break;
                                    case "zh" when zh == null: zh = value; break;
                                    case "cat" when cat == null: cat = value; break;
                                    default: throw new FormatException();
                                }
                            } while (Take(','));
                            Require('}');
                            if (string.IsNullOrEmpty(en) || zh == null) throw new FormatException();
                            // 官方词典多来源同键保留首条。
                            if (!words.ContainsKey(en))
                            {
                                words.Add(en, zh);
                                if (cat != null) categories?.Add(en, cat);
                            }
                        } while (Take(','));
                        Require(']');
                    }
                }
                else
                {
                    Require('{');
                    if (!Take('}'))
                    {
                        do
                        {
                            string key = Token();
                            Require(':');
                            if (key.Length == 0 || words.ContainsKey(key)) throw new FormatException();
                            words.Add(key, Token());
                        } while (Take(','));
                        Require('}');
                    }
                }
                Space();
                if (_pos != _text.Length) throw new FormatException();
            }

            string Token()
            {
                Require('"');
                int start = _pos;
                StringBuilder sb = null;
                while (_pos < _text.Length)
                {
                    char c = _text[_pos++];
                    if (c == '"')
                    {
                        int length = _pos - 1 - start;
                        return sb == null ? _text.Substring(start, length) : sb.Append(_text, start, length).ToString();
                    }
                    if (c < ' ') throw new FormatException();
                    if (c != '\\') continue;
                    if (_pos == _text.Length) throw new FormatException();
                    if (sb == null) sb = new StringBuilder();
                    sb.Append(_text, start, _pos - 1 - start);
                    char e = _text[_pos++];
                    if (e == 'u')
                    {
                        if (_pos + 4 > _text.Length) throw new FormatException();
                        sb.Append((char)ushort.Parse(_text.Substring(_pos, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
                        _pos += 4;
                    }
                    else
                    {
                        int index = "\"\\/bfnrt".IndexOf(e);
                        if (index < 0) throw new FormatException();
                        sb.Append("\"\\/\b\f\n\r\t"[index]);
                    }
                    start = _pos;
                }
                throw new FormatException();
            }
        }
    }
}
