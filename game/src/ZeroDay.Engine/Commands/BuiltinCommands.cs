using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ZeroDay.Engine.Core;

namespace ZeroDay.Engine.Commands
{
    /// <summary>Linux-inspired utilities that operate on the simulated file system and pipes.</summary>
    public static class BuiltinCommands
    {
        private const string General = "General";
        private const string Text = "Text tools";
        private const string Investigation = "Investigation";

        public static CommandRegistry CreateDefault()
        {
            var r = new CommandRegistry();
            RegisterGeneral(r);
            RegisterTextTools(r);
            InvestigationCommands.Register(r);
            ThreatCommands.Register(r);
            EndpointCommands.Register(r);
            NetworkCommands.Register(r);
            InsiderCommands.Register(r);
            GhostCommands.Register(r);
            PythonCommands.Register(r);
            PowerShellCommands.Register(r);
            return r;
        }

        // ---------- shared helpers ----------

        internal static CommandResult Usage(string cmd, string usage)
        {
            return CommandResult.Fail(cmd + ": invalid usage\nUsage: " + usage, 2);
        }

        /// <summary>Collects (name, content) pairs from file arguments, or from stdin when no files given.</summary>
        internal static List<KeyValuePair<string, string>> Sources(CommandContext c, IList<string> files, string cmd, List<string> errors)
        {
            var list = new List<KeyValuePair<string, string>>();
            if (files.Count == 0)
            {
                if (c.Stdin == null) errors.Add(cmd + ": no input (give a file name or pipe data in)");
                else list.Add(new KeyValuePair<string, string>("(stdin)", c.Stdin));
                return list;
            }
            foreach (var f in files)
            {
                string content, reason;
                if (c.Session.TryReadFile(f, out content, out reason)) list.Add(new KeyValuePair<string, string>(f, content));
                else errors.Add(cmd + ": " + f + ": " + reason);
            }
            return list;
        }

        internal static CommandResult Finish(string stdout, List<string> errors, int okCode = 0)
        {
            return new CommandResult { Stdout = stdout, Stderr = string.Join("\n", errors), ExitCode = errors.Count > 0 ? 2 : okCode };
        }

        // ---------- general ----------

        private static void RegisterGeneral(CommandRegistry r)
        {
            r.Register(new DelegateCommand("pwd", General, "Print the current directory", "pwd",
                "Shows where you are in the file system, like checking your location on a map.",
                (c, a) => CommandResult.Ok(c.Session.Cwd)));

            r.Register(new DelegateCommand("whoami", General, "Show the current user", "whoami",
                "Tells you which account you are using. Your account decides which files you may open.",
                (c, a) => CommandResult.Ok(c.Session.User.Name)));

            r.Register(new DelegateCommand("cd", General, "Change directory", "cd [directory]",
                "Moves you into another folder. 'cd ..' goes up one level and 'cd' alone returns home.",
                (c, a) =>
                {
                    string reason;
                    string target = a.Length > 0 ? a[0] : "~";
                    if (c.Session.ChangeDirectory(target, out reason)) return CommandResult.Ok();
                    return CommandResult.Fail("cd: " + target + ": " + reason);
                }));

            r.Register(new DelegateCommand("ls", General, "List directory contents", "ls [-a] [-l] [path...]",
                "Lists the files in a folder. Add -l for details (permissions, owner, size) and -a to show hidden files.",
                Ls));

            r.Register(new DelegateCommand("echo", General, "Print text", "echo [text...]",
                "Prints whatever you type. Useful for checking variables, for example: echo $USER",
                (c, a) => CommandResult.Ok(string.Join(" ", a))));

            r.Register(new DelegateCommand("env", General, "List environment variables", "env",
                "Shows settings the terminal remembers, such as HOME (your home folder).",
                (c, a) => CommandResult.Ok(TextUtil.Join(c.Session.Env.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => k.Key + "=" + k.Value)))));

            r.Register(new DelegateCommand("export", General, "Set an environment variable", "export NAME=value",
                "Creates or changes a variable. Use it later as $NAME.",
                (c, a) =>
                {
                    foreach (var arg in a)
                    {
                        int eq = arg.IndexOf('=');
                        if (eq <= 0) return CommandResult.Fail("export: expected NAME=value, got '" + arg + "'");
                        c.Session.Env[arg.Substring(0, eq)] = arg.Substring(eq + 1);
                    }
                    return CommandResult.Ok();
                }));

            r.Register(new DelegateCommand("history", General, "Show command history", "history",
                "Lists the commands you have already typed in this session.",
                (c, a) =>
                {
                    var h = c.Session.History;
                    return CommandResult.Ok(TextUtil.Join(h.Select((l, i) => (i + 1).ToString().PadLeft(5) + "  " + l)));
                }));

            r.Register(new DelegateCommand("clear", General, "Clear the screen", "clear",
                "Wipes the terminal display. Your work is not lost.",
                (c, a) => new CommandResult { ClearScreen = true }));

            r.Register(new DelegateCommand("help", General, "List commands or explain one", "help [command]",
                "Type 'help' for all commands, or 'help <command>' for details on one.",
                Help));
        }

        private static CommandResult Ls(CommandContext c, string[] args)
        {
            var p = ParsedArgs.Parse(args);
            bool all = p.Has("a"), lng = p.Has("l");
            var paths = p.Positionals.Count == 0 ? new List<string> { "." } : p.Positionals;
            var lines = new List<string>(); var errs = new List<string>();
            var s = c.Session;

            Func<FsNode, string, string> fmt = (n, label) => !lng ? label :
                VirtualFileSystem.FormatMode(n) + " " + n.Owner.PadRight(8) + " " + n.Group.PadRight(8) + " " + n.Size.ToString().PadLeft(6) + " " + n.Modified + " " + label;

            foreach (var path in paths)
            {
                var node = s.Fs.Get(s.ResolvePath(path));
                if (node == null) { errs.Add("ls: cannot access '" + path + "': No such file or directory"); continue; }
                if (!node.IsDirectory) { lines.Add(fmt(node, path)); continue; }
                if (!s.Fs.CanAccess(node, s.User, 'r')) { errs.Add("ls: cannot open directory '" + path + "': Permission denied"); continue; }
                if (paths.Count > 1) { if (lines.Count > 0) lines.Add(""); lines.Add(path + ":"); }
                foreach (var child in node.Children.Values)
                {
                    if (!all && child.Name.StartsWith(".")) continue;
                    lines.Add(fmt(child, child.Name));
                }
            }
            return Finish(TextUtil.Join(lines), errs);
        }

        private static CommandResult Help(CommandContext c, string[] args)
        {
            var s = c.Session;
            if (args.Length > 0)
            {
                ICommand cmd;
                if (!s.Registry.TryGet(args[0], out cmd)) return CommandResult.Fail("help: no such command '" + args[0] + "'");
                var sb = new StringBuilder();
                sb.AppendLine(cmd.Name + " - " + cmd.Summary);
                sb.Append("Usage: " + cmd.Usage);
                if (s.Mode == Difficulty.Beginner) sb.Append("\n\nIn plain words: " + cmd.BeginnerHelp);
                return CommandResult.Ok(sb.ToString());
            }
            var o = new StringBuilder();
            o.AppendLine("NEXUS SOC terminal - available commands");
            foreach (var group in s.Registry.All.GroupBy(x => x.Category))
            {
                o.AppendLine();
                o.AppendLine(group.Key + ":");
                foreach (var cmd in group) o.AppendLine("  " + cmd.Name.PadRight(Math.Max(10, group.Max(x => x.Name.Length) + 2)) + cmd.Summary);
            }
            if (s.Mode == Difficulty.Beginner)
            {
                o.AppendLine();
                o.AppendLine("New here? Start with 'objectives' to see your tasks, and 'hint' if you get stuck.");
                o.AppendLine("Type 'help <command>' for a plain-language explanation, e.g. help grep");
            }
            return CommandResult.Ok(o.ToString().TrimEnd());
        }

        // ---------- text tools ----------

        private static void RegisterTextTools(CommandRegistry r)
        {
            r.Register(new DelegateCommand("cat", Text, "Show file contents", "cat [-n] [file...]",
                "Prints a file on screen. Log files are plain text, so 'cat' lets you read them. -n adds line numbers.",
                Cat));
            r.Register(new DelegateCommand("grep", Text, "Search for matching lines", "grep [-i] [-v] [-c] [-n] [-o] [-F] pattern [file...]",
                "Finds lines containing a pattern. Example: grep \"FAILED\" auth.log shows only failed logins. -i ignores capital letters, -c counts matches, -o prints only the matching part.",
                Grep));
            r.Register(new DelegateCommand("head", Text, "Show the first lines", "head [-n N] [file...]",
                "Shows the top of a file (10 lines by default). Good for a quick look at a big log.",
                (c, a) => HeadTail(c, a, true)));
            r.Register(new DelegateCommand("tail", Text, "Show the last lines", "tail [-n N] [file...]",
                "Shows the end of a file (10 lines by default). The newest log entries are usually at the bottom.",
                (c, a) => HeadTail(c, a, false)));
            r.Register(new DelegateCommand("wc", Text, "Count lines, words, characters", "wc [-l] [-w] [-c] [file...]",
                "Counts things. 'wc -l' counts lines, which is a quick way to count matches: grep FAILED auth.log | wc -l",
                Wc));
            r.Register(new DelegateCommand("sort", Text, "Sort lines", "sort [-r] [-n] [-u] [file...]",
                "Puts lines in order. -n sorts by number, -r reverses, -u removes duplicates.",
                Sort));
            r.Register(new DelegateCommand("uniq", Text, "Collapse repeated lines", "uniq [-c] [file...]",
                "Merges identical neighbouring lines. Use 'sort | uniq -c' to count how often each value appears.",
                Uniq));
            r.Register(new DelegateCommand("cut", Text, "Extract columns", "cut -d DELIM -f FIELDS [file...]",
                "Pulls columns out of lines. Example: cut -d, -f1,3 file.csv keeps the 1st and 3rd comma-separated columns.",
                Cut));
        }

        private static CommandResult Cat(CommandContext c, string[] args)
        {
            var p = ParsedArgs.Parse(args);
            var errs = new List<string>();
            var src = Sources(c, p.Positionals, "cat", errs);
            var outLines = new List<string>();
            int n = 0;
            foreach (var s in src)
                foreach (var line in TextUtil.Lines(s.Value))
                {
                    n++;
                    outLines.Add(p.Has("n") ? n.ToString().PadLeft(6) + "  " + line : line);
                }
            return Finish(TextUtil.Join(outLines), errs);
        }

        private static CommandResult Grep(CommandContext c, string[] args)
        {
            var p = ParsedArgs.Parse(args);
            if (p.Error != null) return CommandResult.Fail("grep: " + p.Error, 2);
            if (p.Positionals.Count == 0) return BuiltinCommands.Usage("grep", "grep [-i] [-v] [-c] [-n] [-o] [-F] pattern [file...]");
            string pattern = p.Positionals[0];
            var files = p.Positionals.Skip(1).ToList();
            Regex rx;
            try { rx = new Regex(p.Has("F") ? Regex.Escape(pattern) : pattern, p.Has("i") ? RegexOptions.IgnoreCase : RegexOptions.None); }
            catch (ArgumentException) { return CommandResult.Fail("grep: invalid pattern: " + pattern, 2); }

            var errs = new List<string>();
            var src = Sources(c, files, "grep", errs);
            bool multi = src.Count > 1;
            var outLines = new List<string>();
            int totalMatches = 0;

            foreach (var s in src)
            {
                int count = 0, lineNo = 0;
                foreach (var line in TextUtil.Lines(s.Value))
                {
                    lineNo++;
                    bool isMatch = rx.IsMatch(line);
                    if (isMatch == p.Has("v")) continue;
                    count++;
                    if (p.Has("c")) continue;
                    string prefix = (multi ? s.Key + ":" : "") + (p.Has("n") ? lineNo + ":" : "");
                    if (p.Has("o") && !p.Has("v"))
                        foreach (Match m in rx.Matches(line)) { if (m.Length > 0) outLines.Add(prefix + m.Value); }
                    else outLines.Add(prefix + line);
                }
                totalMatches += count;
                if (p.Has("c")) outLines.Add((multi ? s.Key + ":" : "") + count);
            }
            var res = Finish(TextUtil.Join(outLines), errs);
            if (res.ExitCode == 0 && totalMatches == 0) res.ExitCode = 1;
            return res;
        }

        private static CommandResult HeadTail(CommandContext c, string[] args, bool head)
        {
            string name = head ? "head" : "tail";
            var p = ParsedArgs.Parse(args, "n");
            if (p.Error != null) return CommandResult.Fail(name + ": " + p.Error, 2);
            int n = 10;
            if (p.Get("n") != null && (!int.TryParse(p.Get("n"), out n) || n < 0))
                return CommandResult.Fail(name + ": invalid number of lines: '" + p.Get("n") + "'", 2);
            var errs = new List<string>();
            var src = Sources(c, p.Positionals, name, errs);
            var outLines = new List<string>();
            foreach (var s in src)
            {
                if (src.Count > 1) { if (outLines.Count > 0) outLines.Add(""); outLines.Add("==> " + s.Key + " <=="); }
                var lines = TextUtil.Lines(s.Value);
                outLines.AddRange(head ? lines.Take(n) : lines.Skip(Math.Max(0, lines.Count - n)));
            }
            return Finish(TextUtil.Join(outLines), errs);
        }

        private static CommandResult Wc(CommandContext c, string[] args)
        {
            var p = ParsedArgs.Parse(args);
            bool l = p.Has("l"), w = p.Has("w"), ch = p.Has("c");
            if (!l && !w && !ch) { l = w = ch = true; }
            var errs = new List<string>();
            var src = Sources(c, p.Positionals, "wc", errs);
            var outLines = new List<string>();
            foreach (var s in src)
            {
                var cols = new List<string>();
                var lines = TextUtil.Lines(s.Value);
                if (l) cols.Add(lines.Count.ToString());
                if (w) cols.Add(lines.Sum(x => x.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length).ToString());
                if (ch) cols.Add(s.Value.Length.ToString());
                string row = cols.Count == 1 && s.Key == "(stdin)" ? cols[0] : string.Join(" ", cols.Select(x => x.PadLeft(7)));
                if (s.Key != "(stdin)") row += " " + s.Key;
                outLines.Add(row);
            }
            return Finish(TextUtil.Join(outLines), errs);
        }

        private static readonly Regex NumPrefix = new Regex(@"^\s*(-?\d+(?:\.\d+)?)");

        private static double NumKey(string line)
        {
            var m = NumPrefix.Match(line);
            double v;
            return m.Success && double.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : 0;
        }

        private static CommandResult Sort(CommandContext c, string[] args)
        {
            var p = ParsedArgs.Parse(args);
            var errs = new List<string>();
            var src = Sources(c, p.Positionals, "sort", errs);
            var lines = src.SelectMany(s => TextUtil.Lines(s.Value)).ToList();
            bool numeric = p.Has("n"), reverse = p.Has("r");
            lines.Sort((x, y) =>
            {
                int cmp = numeric ? NumKey(x).CompareTo(NumKey(y)) : 0;
                if (cmp == 0) cmp = string.CompareOrdinal(x, y);
                return reverse ? -cmp : cmp;
            });
            IEnumerable<string> result = lines;
            if (p.Has("u")) result = lines.Distinct();
            return Finish(TextUtil.Join(result), errs);
        }

        private static CommandResult Uniq(CommandContext c, string[] args)
        {
            var p = ParsedArgs.Parse(args);
            var errs = new List<string>();
            var src = Sources(c, p.Positionals, "uniq", errs);
            var outLines = new List<string>();
            string prev = null; int count = 0;
            Action emit = () => { if (prev != null) outLines.Add(p.Has("c") ? count.ToString().PadLeft(7) + " " + prev : prev); };
            foreach (var line in src.SelectMany(s => TextUtil.Lines(s.Value)))
            {
                if (prev != null && line == prev) { count++; continue; }
                emit(); prev = line; count = 1;
            }
            emit();
            return Finish(TextUtil.Join(outLines), errs);
        }

        private static CommandResult Cut(CommandContext c, string[] args)
        {
            var p = ParsedArgs.Parse(args, "d", "f");
            if (p.Error != null) return CommandResult.Fail("cut: " + p.Error, 2);
            string fieldSpec = p.Get("f");
            if (fieldSpec == null) return BuiltinCommands.Usage("cut", "cut -d DELIM -f FIELDS [file...]");
            string delim = p.Get("d", "\t");
            if (delim.Length != 1) return CommandResult.Fail("cut: the delimiter must be a single character", 2);

            var wanted = new List<KeyValuePair<int, int>>(); // inclusive ranges, max = int.MaxValue for open end
            foreach (var part in fieldSpec.Split(','))
            {
                int a, b;
                int dash = part.IndexOf('-');
                if (dash < 0) { if (!int.TryParse(part, out a) || a < 1) return CommandResult.Fail("cut: invalid field list", 2); b = a; }
                else
                {
                    string lo = part.Substring(0, dash), hi = part.Substring(dash + 1);
                    a = lo == "" ? 1 : int.TryParse(lo, out a) ? a : -1;
                    b = hi == "" ? int.MaxValue : int.TryParse(hi, out b) ? b : -1;
                    if (a < 1 || b < 1) return CommandResult.Fail("cut: invalid field list", 2);
                }
                wanted.Add(new KeyValuePair<int, int>(a, b));
            }

            var errs = new List<string>();
            var src = Sources(c, p.Positionals, "cut", errs);
            var outLines = new List<string>();
            foreach (var line in src.SelectMany(s => TextUtil.Lines(s.Value)))
            {
                if (line.IndexOf(delim[0]) < 0) { outLines.Add(line); continue; }
                var fields = line.Split(delim[0]);
                var picked = new List<string>();
                for (int i = 0; i < fields.Length; i++)
                    if (wanted.Any(w => i + 1 >= w.Key && i + 1 <= w.Value)) picked.Add(fields[i]);
                outLines.Add(string.Join(delim, picked));
            }
            return Finish(TextUtil.Join(outLines), errs);
        }
    }
}
