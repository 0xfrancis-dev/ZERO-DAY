using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ZeroDay.Engine.Core
{
    /// <summary>Text helpers. Convention: command output has NO trailing newline.</summary>
    public static class TextUtil
    {
        public static List<string> Lines(string text)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(text)) return list;
            list.AddRange(text.Replace("\r\n", "\n").Split('\n'));
            if (list.Count > 0 && list[list.Count - 1] == "") list.RemoveAt(list.Count - 1);
            return list;
        }

        public static string Join(IEnumerable<string> lines) { return string.Join("\n", lines); }

        public static int Levenshtein(string a, string b)
        {
            var d = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (int j = 0; j <= b.Length; j++) d[0, j] = j;
            for (int i = 1; i <= a.Length; i++)
                for (int j = 1; j <= b.Length; j++)
                {
                    int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
                }
            return d[a.Length, b.Length];
        }

        public static string ClosestMatch(string input, IEnumerable<string> options, int maxDistance)
        {
            string best = null; int bestD = int.MaxValue;
            foreach (var o in options)
            {
                int dist = Levenshtein(input, o);
                if (dist < bestD) { bestD = dist; best = o; }
            }
            return bestD <= maxDistance ? best : null;
        }

        public static bool GlobMatch(string pattern, string text) { return Match(pattern, 0, text, 0); }

        private static bool Match(string p, int pi, string t, int ti)
        {
            while (pi < p.Length)
            {
                char c = p[pi];
                if (c == '*')
                {
                    while (pi < p.Length && p[pi] == '*') pi++;
                    if (pi == p.Length) return true;
                    for (int k = ti; k <= t.Length; k++) if (Match(p, pi, t, k)) return true;
                    return false;
                }
                if (ti >= t.Length) return false;
                if (c != '?' && c != t[ti]) return false;
                pi++; ti++;
            }
            return ti == t.Length;
        }

        public static string Sha256Hex(string text)
        {
            using (var sha = SHA256.Create())
                return string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(text ?? "")).Select(b => b.ToString("x2")));
        }

        public static string CommonPrefix(IList<string> items)
        {
            if (items.Count == 0) return "";
            string prefix = items[0];
            foreach (var s in items)
                while (!s.StartsWith(prefix, StringComparison.Ordinal)) prefix = prefix.Substring(0, prefix.Length - 1);
            return prefix;
        }
    }
}
