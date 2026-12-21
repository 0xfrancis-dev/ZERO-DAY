using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ZeroDay.Engine.Core;

namespace ZeroDay.Engine.Commands
{
    /// <summary>
    /// PowerShell-style cmdlets for the training lab, running on the SAME simulated file system as the Linux commands.
    /// They are case-insensitive like PowerShell, but they are simulations: no real PowerShell, no host access.
    /// The pipeline carries text lines (not objects), which is noted in the beginner help.
    /// </summary>
    public static class PowerShellCommands
    {
        private const string Cat = "PowerShell";

        public static void Register(CommandRegistry r)
        {
            Add(r, "get-childitem", "Lists files and folders (aliases: gci, dir)", "Get-ChildItem [-Path <p>] [-Recurse] [-Filter <glob>]",
                "Shows what is inside a folder, like ls. -Recurse also lists everything inside sub-folders. -Filter '*.log' keeps only matching names.", GetChildItem, "gci", "dir");
            Add(r, "get-content", "Reads a file (aliases: gc, type)", "Get-Content -Path <file> [-TotalCount <n>] [-Tail <n>]",
                "Prints the contents of a file, like cat. -TotalCount 5 shows the first 5 lines; -Tail 5 shows the last 5.", GetContent, "gc", "type");
            Add(r, "select-string", "Searches text for a pattern (alias: sls)", "Select-String -Pattern <regex> [-Path <file>] [-CaseSensitive]",
                "Finds lines that match a pattern, like grep. Give it -Path <file>, or pipe text into it: Get-Content app.log | Select-String FAILED.", SelectString, "sls");
            Add(r, "get-location", "Shows the current folder (aliases: gl, pwd is also available)", "Get-Location",
                "Prints the folder you are working in.", (c, a) => CommandResult.Ok("Path\n----\n" + c.Session.Cwd), "gl");
            Add(r, "set-location", "Changes the current folder (alias: sl)", "Set-Location <path>",
                "Moves into another folder, like cd.", SetLocation, "sl");
            Add(r, "measure-object", "Counts lines piped into it (alias: measure)", "<text> | Measure-Object",
                "Counts how many lines arrive from the pipeline. In real PowerShell it counts objects; here every line counts as one.", Measure, "measure");
            Add(r, "select-object", "Keeps the first or last lines", "<text> | Select-Object -First <n> | -Last <n>",
                "Trims a result to its first or last few lines, like head and tail.", SelectObject, "select");
            Add(r, "where-object", "Filters lines with a simple test (alias: where)", "<text> | Where-Object { $_ -match 'text' }",
                "Keeps only the lines that pass a test. The simulator understands one test per command: -match, -notmatch, -like, -notlike, -eq, -ne or -contains, written as { $_ -match 'FAILED' }.", WhereObject, "where");
            Add(r, "get-filehash", "Calculates a file's SHA-256 fingerprint", "Get-FileHash -Path <file>",
                "A hash is a fingerprint of a file. If even one byte changes the fingerprint changes, so investigators use it to prove a file is the one they think it is.", GetFileHash);
            Add(r, "test-path", "Checks whether a file or folder exists", "Test-Path <path>",
                "Prints True if the path exists and False if it does not.", (c, a) =>
                {
                    if (a.Length == 0) return BuiltinCommands.Usage("Test-Path", "Test-Path <path>");
                    return CommandResult.Ok(c.Session.Fs.Get(c.Session.ResolvePath(a[0])) != null ? "True" : "False");
                });
            Add(r, "write-output", "Prints text (aliases: write-host)", "Write-Output <text>",
                "Prints the text you give it, like echo.", (c, a) => CommandResult.Ok(string.Join(" ", a)), "write-host");
        }

        private static void Add(CommandRegistry r, string name, string summary, string usage, string help, Func<CommandContext, string[], CommandResult> run, params string[] aliases)
        {
            r.RegisterCaseInsensitive(new DelegateCommand(name, Cat, summary, usage, help + "\nNote: this is a SIMULATED PowerShell for learning. Your real computer is never touched.", run));
            foreach (var a in aliases)
                r.RegisterCaseInsensitive(new DelegateCommand(a, Cat, "Alias of " + name, usage, help, run));
        }

        // ---------- argument handling: -Name value, case-insensitive, prefixes allowed ----------

        private sealed class Ps
        {
            public Dictionary<string, string> Values = new Dictionary<string, string>();
            public HashSet<string> Switches = new HashSet<string>();
            public List<string> Positional = new List<string>();
            public string Error;
            public string Get(string n) { string v; return Values.TryGetValue(n, out v) ? v : null; }
        }

        private static Ps Parse(string[] args, string[] valueParams, string[] switchParams)
        {
            var ps = new Ps();
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (a.Length > 1 && a[0] == '-' && char.IsLetter(a[1]))
                {
                    string key = a.Substring(1).ToLowerInvariant();
                    string vm = valueParams.FirstOrDefault(v => v == key) ?? Unique(valueParams, key);
                    string sm = switchParams.FirstOrDefault(v => v == key) ?? Unique(switchParams, key);
                    if (vm != null)
                    {
                        if (i + 1 >= args.Length) { ps.Error = "parameter -" + a.Substring(1) + " needs a value"; return ps; }
                        ps.Values[vm] = args[++i];
                    }
                    else if (sm != null) ps.Switches.Add(sm);
                    else { ps.Error = "a parameter cannot be found that matches '" + a + "'"; return ps; }
                }
                else ps.Positional.Add(a);
            }
            return ps;
        }

        private static string Unique(string[] names, string prefix)
        {
            var m = names.Where(n => n.StartsWith(prefix, StringComparison.Ordinal)).ToList();
            return m.Count == 1 ? m[0] : null;
        }

        private static CommandResult Bad(string cmd, string msg) { return CommandResult.Fail(cmd + ": " + msg, 2); }

        // ---------- cmdlets ----------

        private static CommandResult GetChildItem(CommandContext c, string[] args)
        {
            var ps = Parse(args, new[] { "path", "filter" }, new[] { "recurse", "force" });
            if (ps.Error != null) return Bad("Get-ChildItem", ps.Error);
            string path = ps.Get("path") ?? (ps.Positional.Count > 0 ? ps.Positional[0] : ".");
            var s = c.Session;
            var node = s.Fs.Get(s.ResolvePath(path));
            if (node == null) return CommandResult.Fail("Get-ChildItem: Cannot find path '" + path + "' because it does not exist.");
            string filter = ps.Get("filter");
            bool force = ps.Switches.Contains("force");
            var sb = new StringBuilder();
            var errs = new List<string>();
            Action<FsNode, bool> list = null;
            list = (dir, recurse) =>
            {
                if (!dir.IsDirectory) { Row(sb, dir, true); return; }
                if (!s.Fs.CanAccess(dir, s.User, 'r')) { errs.Add("Get-ChildItem: Access to the path '" + dir.Path + "' is denied."); return; }
                var kids = dir.Children.Values.Where(k => (force || !k.Name.StartsWith(".")) && (filter == null || TextUtil.GlobMatch(filter, k.Name) || (recurse && k.IsDirectory))).ToList();
                var shown = kids.Where(k => filter == null || TextUtil.GlobMatch(filter, k.Name)).ToList();
                if (sb.Length > 0) sb.AppendLine();
                sb.AppendLine("    Directory: " + dir.Path);
                sb.AppendLine();
                sb.AppendLine("Mode   Owner       Length Name");
                sb.AppendLine("----   -----       ------ ----");
                foreach (var k in shown) Row(sb, k, false);
                if (recurse) foreach (var k in kids.Where(k => k.IsDirectory)) list(k, true);
            };
            list(node, ps.Switches.Contains("recurse"));
            s.State.RecordEvent("pwsh:get-childitem");
            return BuiltinCommands.Finish(sb.ToString().TrimEnd('\r', '\n'), errs);
        }

        private static void Row(StringBuilder sb, FsNode n, bool single)
        {
            sb.AppendLine((n.IsDirectory ? "d----" : "-a---").PadRight(7) + n.Owner.PadRight(10) + (n.IsDirectory ? "" : n.Size.ToString()).PadLeft(8) + " " + n.Name);
        }

        private static CommandResult GetContent(CommandContext c, string[] args)
        {
            var ps = Parse(args, new[] { "path", "totalcount", "head", "tail" }, new string[0]);
            if (ps.Error != null) return Bad("Get-Content", ps.Error);
            string path = ps.Get("path") ?? (ps.Positional.Count > 0 ? ps.Positional[0] : null);
            if (path == null) return BuiltinCommands.Usage("Get-Content", "Get-Content -Path <file> [-TotalCount <n>] [-Tail <n>]");
            string content, reason;
            if (!c.Session.TryReadFile(path, out content, out reason))
                return CommandResult.Fail("Get-Content: " + (reason == "Permission denied" ? "Access to the path '" + path + "' is denied." : "Cannot find path '" + path + "' because it does not exist."));
            var lines = TextUtil.Lines(content);
            string first = ps.Get("totalcount") ?? ps.Get("head"), tail = ps.Get("tail");
            int n;
            if (first != null) { if (!int.TryParse(first, out n) || n < 0) return Bad("Get-Content", "-TotalCount must be a whole number"); lines = lines.Take(n).ToList(); }
            if (tail != null) { if (!int.TryParse(tail, out n) || n < 0) return Bad("Get-Content", "-Tail must be a whole number"); lines = lines.Skip(Math.Max(0, lines.Count - n)).ToList(); }
            return CommandResult.Ok(TextUtil.Join(lines));
        }

        private static CommandResult SelectString(CommandContext c, string[] args)
        {
            var ps = Parse(args, new[] { "pattern", "path" }, new[] { "casesensitive", "simplematch", "notmatch" });
            if (ps.Error != null) return Bad("Select-String", ps.Error);
            string pattern = ps.Get("pattern") ?? (ps.Positional.Count > 0 ? ps.Positional[0] : null);
            if (pattern == null) return BuiltinCommands.Usage("Select-String", "Select-String -Pattern <regex> [-Path <file>] [-CaseSensitive]");
            string file = ps.Get("path") ?? (ps.Get("pattern") != null ? (ps.Positional.Count > 0 ? ps.Positional[0] : null) : (ps.Positional.Count > 1 ? ps.Positional[1] : null));
            Regex rx;
            try
            {
                var opts = ps.Switches.Contains("casesensitive") ? RegexOptions.None : RegexOptions.IgnoreCase;
                rx = new Regex(ps.Switches.Contains("simplematch") ? Regex.Escape(pattern) : pattern, opts, TimeSpan.FromMilliseconds(500));
            }
            catch (ArgumentException) { return Bad("Select-String", "invalid pattern '" + pattern + "'"); }
            bool invert = ps.Switches.Contains("notmatch");
            var sb = new List<string>();
            try
            {
                if (file != null)
                {
                    string content, reason;
                    if (!c.Session.TryReadFile(file, out content, out reason))
                        return CommandResult.Fail("Select-String: " + (reason == "Permission denied" ? "Access to the path '" + file + "' is denied." : "Cannot find path '" + file + "' because it does not exist."));
                    var lines = TextUtil.Lines(content);
                    for (int i = 0; i < lines.Count; i++) if (rx.IsMatch(lines[i]) != invert) sb.Add(file + ":" + (i + 1) + ":" + lines[i]);
                }
                else if (c.Stdin != null)
                    foreach (var l in TextUtil.Lines(c.Stdin)) if (rx.IsMatch(l) != invert) sb.Add(l);
                else return Bad("Select-String", "no input: give -Path <file> or pipe text in");
            }
            catch (RegexMatchTimeoutException) { return Bad("Select-String", "the pattern took too long to evaluate"); }
            return new CommandResult { Stdout = TextUtil.Join(sb), ExitCode = 0 };
        }

        private static CommandResult SetLocation(CommandContext c, string[] args)
        {
            var ps = Parse(args, new[] { "path" }, new string[0]);
            if (ps.Error != null) return Bad("Set-Location", ps.Error);
            string path = ps.Get("path") ?? (ps.Positional.Count > 0 ? ps.Positional[0] : "~");
            string reason;
            if (!c.Session.ChangeDirectory(path, out reason))
                return CommandResult.Fail("Set-Location: " + (reason == "Permission denied" ? "Access to the path '" + path + "' is denied." : "Cannot find path '" + path + "' because it does not exist."));
            return CommandResult.Ok();
        }

        private static CommandResult Measure(CommandContext c, string[] args)
        {
            if (c.Stdin == null) return Bad("Measure-Object", "no input: pipe text into it, for example Get-Content app.log | Measure-Object");
            return CommandResult.Ok("Count    : " + TextUtil.Lines(c.Stdin).Count);
        }

        private static CommandResult SelectObject(CommandContext c, string[] args)
        {
            var ps = Parse(args, new[] { "first", "last" }, new string[0]);
            if (ps.Error != null) return Bad("Select-Object", ps.Error);
            if (c.Stdin == null) return Bad("Select-Object", "no input: pipe text into it");
            var lines = TextUtil.Lines(c.Stdin); int n;
            if (ps.Get("first") != null) { if (!int.TryParse(ps.Get("first"), out n) || n < 0) return Bad("Select-Object", "-First must be a whole number"); return CommandResult.Ok(TextUtil.Join(lines.Take(n))); }
            if (ps.Get("last") != null) { if (!int.TryParse(ps.Get("last"), out n) || n < 0) return Bad("Select-Object", "-Last must be a whole number"); return CommandResult.Ok(TextUtil.Join(lines.Skip(Math.Max(0, lines.Count - n)))); }
            return Bad("Select-Object", "use -First <n> or -Last <n>");
        }

        private static readonly Regex Test = new Regex(@"^\{?\s*\$_\s+-(match|notmatch|like|notlike|eq|ne|contains)\s+(.+?)\s*\}?$", RegexOptions.IgnoreCase | RegexOptions.Singleline);

        private static CommandResult WhereObject(CommandContext c, string[] args)
        {
            if (c.Stdin == null) return Bad("Where-Object", "no input: pipe text into it");
            var m = Test.Match(string.Join(" ", args).Trim());
            if (!m.Success) return Bad("Where-Object", "the simulator understands tests like { $_ -match 'FAILED' } (operators: -match -notmatch -like -notlike -eq -ne -contains)");
            string op = m.Groups[1].Value.ToLowerInvariant(), val = m.Groups[2].Value.Trim().Trim('\'', '"');
            Func<string, bool> keep;
            try
            {
                switch (op)
                {
                    case "match": { var rx = new Regex(val, RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(500)); keep = l => rx.IsMatch(l); break; }
                    case "notmatch": { var rx = new Regex(val, RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(500)); keep = l => !rx.IsMatch(l); break; }
                    case "like": keep = l => TextUtil.GlobMatch(val.ToLowerInvariant(), l.ToLowerInvariant()); break;
                    case "notlike": keep = l => !TextUtil.GlobMatch(val.ToLowerInvariant(), l.ToLowerInvariant()); break;
                    case "eq": keep = l => string.Equals(l, val, StringComparison.OrdinalIgnoreCase); break;
                    case "ne": keep = l => !string.Equals(l, val, StringComparison.OrdinalIgnoreCase); break;
                    default: keep = l => l.IndexOf(val, StringComparison.OrdinalIgnoreCase) >= 0; break;
                }
                return CommandResult.Ok(TextUtil.Join(TextUtil.Lines(c.Stdin).Where(keep)));
            }
            catch (ArgumentException) { return Bad("Where-Object", "invalid pattern '" + val + "'"); }
            catch (RegexMatchTimeoutException) { return Bad("Where-Object", "the pattern took too long to evaluate"); }
        }

        private static CommandResult GetFileHash(CommandContext c, string[] args)
        {
            var ps = Parse(args, new[] { "path", "algorithm" }, new string[0]);
            if (ps.Error != null) return Bad("Get-FileHash", ps.Error);
            string path = ps.Get("path") ?? (ps.Positional.Count > 0 ? ps.Positional[0] : null);
            if (path == null) return BuiltinCommands.Usage("Get-FileHash", "Get-FileHash -Path <file>");
            if (ps.Get("algorithm") != null && !string.Equals(ps.Get("algorithm"), "SHA256", StringComparison.OrdinalIgnoreCase))
                return Bad("Get-FileHash", "only SHA256 is available in the simulator");
            string content, reason;
            if (!c.Session.TryReadFile(path, out content, out reason)) return CommandResult.Fail("Get-FileHash: " + (reason == "Permission denied" ? "Access to the path '" + path + "' is denied." : "Cannot find path '" + path + "' because it does not exist."));
            return CommandResult.Ok("Algorithm       Hash\n---------       ----\nSHA256          " + TextUtil.Sha256Hex(content).ToUpperInvariant() + "\nPath: " + c.Session.ResolvePath(path));
        }
    }
}
