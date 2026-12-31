using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ZeroDay.Engine.Persistence
{
    /// <summary>
    /// Minimal JSON reader/writer (no dependencies, so the engine stays Unity-free).
    /// Values: null, bool, long, double, string, List&lt;object&gt;, Dictionary&lt;string,object&gt;.
    /// </summary>
    public static class Json
    {
        public static string Serialize(object value)
        {
            var sb = new StringBuilder();
            Write(sb, value);
            return sb.ToString();
        }

        private static void Write(StringBuilder sb, object v)
        {
            if (v == null) { sb.Append("null"); return; }
            if (v is string) { WriteString(sb, (string)v); return; }
            if (v is bool) { sb.Append((bool)v ? "true" : "false"); return; }
            if (v is int || v is long) { sb.Append(Convert.ToInt64(v).ToString(CultureInfo.InvariantCulture)); return; }
            if (v is double) { sb.Append(((double)v).ToString("R", CultureInfo.InvariantCulture)); return; }
            var dict = v as IDictionary<string, object>;
            if (dict != null)
            {
                sb.Append('{');
                bool first = true;
                foreach (var kv in dict)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    WriteString(sb, kv.Key); sb.Append(':'); Write(sb, kv.Value);
                }
                sb.Append('}');
                return;
            }
            var list = v as IEnumerable;
            if (list != null)
            {
                sb.Append('[');
                bool first = true;
                foreach (var item in list)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    Write(sb, item);
                }
                sb.Append(']');
                return;
            }
            throw new ArgumentException("Cannot serialise type " + v.GetType().Name);
        }

        private static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        /// <summary>Parses JSON text. Throws FormatException on malformed input.</summary>
        public static object Parse(string text)
        {
            if (text == null) throw new FormatException("null input");
            int pos = 0;
            object v = ReadValue(text, ref pos);
            SkipWs(text, ref pos);
            if (pos != text.Length) throw new FormatException("unexpected data after JSON value at " + pos);
            return v;
        }

        private static void SkipWs(string t, ref int p) { while (p < t.Length && char.IsWhiteSpace(t[p])) p++; }

        private static object ReadValue(string t, ref int p)
        {
            SkipWs(t, ref p);
            if (p >= t.Length) throw new FormatException("unexpected end of JSON");
            char c = t[p];
            if (c == '{') return ReadObject(t, ref p);
            if (c == '[') return ReadArray(t, ref p);
            if (c == '"') return ReadString(t, ref p);
            if (Match(t, p, "true")) { p += 4; return true; }
            if (Match(t, p, "false")) { p += 5; return false; }
            if (Match(t, p, "null")) { p += 4; return null; }
            return ReadNumber(t, ref p);
        }

        private static bool Match(string t, int p, string word) { return string.CompareOrdinal(t, p, word, 0, word.Length) == 0; }

        private static Dictionary<string, object> ReadObject(string t, ref int p)
        {
            var d = new Dictionary<string, object>();
            p++; SkipWs(t, ref p);
            if (p < t.Length && t[p] == '}') { p++; return d; }
            while (true)
            {
                SkipWs(t, ref p);
                if (p >= t.Length || t[p] != '"') throw new FormatException("expected property name at " + p);
                string key = ReadString(t, ref p);
                SkipWs(t, ref p);
                if (p >= t.Length || t[p] != ':') throw new FormatException("expected ':' at " + p);
                p++;
                d[key] = ReadValue(t, ref p);
                SkipWs(t, ref p);
                if (p >= t.Length) throw new FormatException("unterminated object");
                if (t[p] == ',') { p++; continue; }
                if (t[p] == '}') { p++; return d; }
                throw new FormatException("expected ',' or '}' at " + p);
            }
        }

        private static List<object> ReadArray(string t, ref int p)
        {
            var l = new List<object>();
            p++; SkipWs(t, ref p);
            if (p < t.Length && t[p] == ']') { p++; return l; }
            while (true)
            {
                l.Add(ReadValue(t, ref p));
                SkipWs(t, ref p);
                if (p >= t.Length) throw new FormatException("unterminated array");
                if (t[p] == ',') { p++; continue; }
                if (t[p] == ']') { p++; return l; }
                throw new FormatException("expected ',' or ']' at " + p);
            }
        }

        private static string ReadString(string t, ref int p)
        {
            var sb = new StringBuilder();
            p++; // opening quote
            while (p < t.Length)
            {
                char c = t[p++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                if (p >= t.Length) break;
                char e = t[p++];
                switch (e)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u':
                        if (p + 4 > t.Length) throw new FormatException("bad unicode escape");
                        sb.Append((char)Convert.ToInt32(t.Substring(p, 4), 16)); p += 4; break;
                    default: throw new FormatException("bad escape \\" + e);
                }
            }
            throw new FormatException("unterminated string");
        }

        private static object ReadNumber(string t, ref int p)
        {
            int start = p;
            while (p < t.Length && "+-0123456789.eE".IndexOf(t[p]) >= 0) p++;
            if (p == start) throw new FormatException("unexpected character '" + t[p] + "' at " + p);
            string s = t.Substring(start, p - start);
            long l; double d;
            if (s.IndexOfAny(new[] { '.', 'e', 'E' }) < 0 && long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out l)) return l;
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return d;
            throw new FormatException("bad number '" + s + "'");
        }
    }
}
