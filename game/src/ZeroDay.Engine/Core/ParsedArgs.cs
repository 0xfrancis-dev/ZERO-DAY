using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ZeroDay.Engine.Core
{
    /// <summary>Parses flags (-la, --verbose), valued options (-n 5, --ip=1.2.3.4) and positionals.</summary>
    public sealed class ParsedArgs
    {
        public HashSet<string> Flags { get; } = new HashSet<string>();
        public Dictionary<string, string> Options { get; } = new Dictionary<string, string>();
        public List<string> Positionals { get; } = new List<string>();
        public string Error { get; private set; }

        private static readonly Regex NegNum = new Regex(@"^-\d+$");

        public bool Has(string flag) { return Flags.Contains(flag); }
        public string Get(string key, string def = null) { string v; return Options.TryGetValue(key, out v) ? v : def; }

        public static ParsedArgs Parse(string[] args, params string[] valueOptions)
        {
            var r = new ParsedArgs();
            var vo = new HashSet<string>(valueOptions ?? new string[0]);
            bool end = false;
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (end || a == "-" || a.Length < 2 || a[0] != '-') { r.Positionals.Add(a); continue; }
                if (a == "--") { end = true; continue; }
                if (NegNum.IsMatch(a)) { r.Options["n"] = a.Substring(1); continue; }
                if (a.StartsWith("--"))
                {
                    string body = a.Substring(2);
                    int eq = body.IndexOf('=');
                    if (eq >= 0) r.Options[body.Substring(0, eq)] = body.Substring(eq + 1);
                    else if (vo.Contains(body))
                    {
                        if (i + 1 < args.Length) r.Options[body] = args[++i];
                        else r.Error = "option '--" + body + "' requires an argument";
                    }
                    else r.Flags.Add(body);
                    continue;
                }
                for (int j = 1; j < a.Length; j++)
                {
                    string ch = a[j].ToString();
                    if (vo.Contains(ch))
                    {
                        string rest = a.Substring(j + 1);
                        if (rest != "") r.Options[ch] = rest;
                        else if (i + 1 < args.Length) r.Options[ch] = args[++i];
                        else r.Error = "option requires an argument -- '" + ch + "'";
                        break;
                    }
                    r.Flags.Add(ch);
                }
            }
            return r;
        }
    }
}
