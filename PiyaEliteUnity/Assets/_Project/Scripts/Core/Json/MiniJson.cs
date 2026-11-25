// Minimal JSON reader (no Unity dependency) so the data layer can be tested outside the Editor.
// Produces Dictionary<string, object>, List<object>, double, string, bool and null.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace PiyaElite.Core.Json
{
    public static class MiniJson
    {
        public static object Parse(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            var p = new Parser(text);
            p.SkipWs();
            object v = p.ReadValue();
            p.SkipWs();
            if (!p.End) throw p.Error("Unexpected trailing characters");
            return v;
        }

        sealed class Parser
        {
            readonly string s;
            int i;
            public Parser(string text) { s = text; }
            public bool End => i >= s.Length;

            public FormatException Error(string msg) => new FormatException($"JSON: {msg} at offset {i}");

            public void SkipWs()
            {
                while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\n' || s[i] == '\r')) i++;
            }

            public object ReadValue()
            {
                if (End) throw Error("Unexpected end");
                char c = s[i];
                switch (c)
                {
                    case '{': return ReadObject();
                    case '[': return ReadArray();
                    case '"': return ReadString();
                    case 't': Expect("true"); return true;
                    case 'f': Expect("false"); return false;
                    case 'n': Expect("null"); return null;
                    default: return ReadNumber();
                }
            }

            void Expect(string word)
            {
                if (string.CompareOrdinal(s, i, word, 0, word.Length) != 0) throw Error("Expected " + word);
                i += word.Length;
            }

            Dictionary<string, object> ReadObject()
            {
                var d = new Dictionary<string, object>();
                i++; SkipWs();
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    SkipWs();
                    if (s[i] != '"') throw Error("Expected key");
                    string key = ReadString();
                    SkipWs();
                    if (s[i] != ':') throw Error("Expected ':'");
                    i++; SkipWs();
                    d[key] = ReadValue();
                    SkipWs();
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == '}') { i++; return d; }
                    throw Error("Expected ',' or '}'");
                }
            }

            List<object> ReadArray()
            {
                var l = new List<object>();
                i++; SkipWs();
                if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    SkipWs();
                    l.Add(ReadValue());
                    SkipWs();
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == ']') { i++; return l; }
                    throw Error("Expected ',' or ']'");
                }
            }

            string ReadString()
            {
                var sb = new StringBuilder();
                i++;
                while (true)
                {
                    if (End) throw Error("Unterminated string");
                    char c = s[i++];
                    if (c == '"') return sb.ToString();
                    if (c != '\\') { sb.Append(c); continue; }
                    char e = s[i++];
                    switch (e)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                            i += 4; break;
                        default: throw Error("Bad escape");
                    }
                }
            }

            double ReadNumber()
            {
                int start = i;
                while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
                if (start == i) throw Error("Unexpected character '" + s[i] + "'");
                return double.Parse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
            }
        }
    }

    /// <summary>Typed accessors over the MiniJson object model.</summary>
    public static class J
    {
        public static Dictionary<string, object> Obj(object o) => o as Dictionary<string, object>;
        public static List<object> Arr(object o) => o as List<object> ?? new List<object>();
        public static bool Has(Dictionary<string, object> d, string k) => d != null && d.ContainsKey(k) && d[k] != null;
        public static object Get(Dictionary<string, object> d, string k) => d != null && d.TryGetValue(k, out var v) ? v : null;
        public static double Num(object o, double fallback = 0) => o is double d ? d : o is bool b ? (b ? 1 : 0) : fallback;
        public static double Num(Dictionary<string, object> d, string k, double fallback = 0) => Num(Get(d, k), fallback);
        public static int Int(Dictionary<string, object> d, string k, int fallback = 0) => (int)Math.Round(Num(Get(d, k), fallback));
        public static string Str(Dictionary<string, object> d, string k, string fallback = "") => Get(d, k) as string ?? fallback;
        public static bool Bool(Dictionary<string, object> d, string k) => Get(d, k) is bool b ? b : (Get(d, k) is double n && n != 0);

        public static double[] Nums(object o)
        {
            var a = Arr(o);
            var r = new double[a.Count];
            for (int i = 0; i < a.Count; i++) r[i] = Num(a[i]);
            return r;
        }

        public static int[] Ints(object o)
        {
            var a = Arr(o);
            var r = new int[a.Count];
            for (int i = 0; i < a.Count; i++) r[i] = (int)Math.Round(Num(a[i]));
            return r;
        }
    }
}
