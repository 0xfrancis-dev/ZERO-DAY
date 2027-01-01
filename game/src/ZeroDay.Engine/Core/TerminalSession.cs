using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ZeroDay.Engine.Commands;
using ZeroDay.Engine.Narrative;

namespace ZeroDay.Engine.Core
{
    public sealed class CompletionResult
    {
        /// <summary>Text of the line before the token being completed.</summary>
        public string Prefix = "";
        /// <summary>Full replacement tokens that match.</summary>
        public List<string> Candidates = new List<string>();
        /// <summary>Longest common prefix of the candidates (what Tab should insert).</summary>
        public string Common = "";
    }

    /// <summary>
    /// One player's terminal. Parses lines, runs pipelines against the virtual file system and
    /// the active SimulationState, and enforces permissions. No real OS access, ever.
    /// </summary>
    public sealed class TerminalSession
    {
        public VirtualFileSystem Fs { get; }
        public UserAccount User { get; }
        public SimulationState State { get; }
        public CommandRegistry Registry { get; }
        public Difficulty Mode { get; set; }
        public string Cwd { get; internal set; }
        public Dictionary<string, string> Env { get; } = new Dictionary<string, string>();
        public List<string> History { get; } = new List<string>();
        public int LastExitCode { get; private set; }
        public string Hostname = "nexus-soc";

        public TerminalSession(VirtualFileSystem fs, UserAccount user, SimulationState state, Difficulty mode, CommandRegistry registry = null)
        {
            Fs = fs; User = user; State = state; Mode = mode;
            Registry = registry ?? BuiltinCommands.CreateDefault();
            var home = fs.Get(user.Home);
            Cwd = home != null && home.IsDirectory ? user.Home : "/";
            Env["HOME"] = user.Home;
            Env["USER"] = user.Name;
            Env["HOSTNAME"] = Hostname;
            Env["SHELL"] = "/bin/nexussh";
        }

        public ICampaignView Campaign { get; set; }

        public static TerminalSession ForMission(MissionDefinition mission, Difficulty mode, StoryState story = null, int attemptId = 0)
        {
            var state = new SimulationState(mission);
            if (story != null) state.Story = story;
            state.AttemptId = attemptId;
            var fs = mission.BuildFileSystem();
            if (story != null) mission.Personalize(fs, story);
            return new TerminalSession(fs, mission.BuildPlayer(), state, mode);
        }

        public string Prompt
        {
            get
            {
                string d = Cwd;
                if (d == User.Home) d = "~";
                else if (d.StartsWith(User.Home + "/")) d = "~" + d.Substring(User.Home.Length);
                return User.Name + "@" + Hostname + ":" + d + "$ ";
            }
        }

        public string ResolvePath(string path) { return VirtualFileSystem.Normalize(Cwd, path, User.Home); }

        public bool ChangeDirectory(string path, out string reason)
        {
            string abs = ResolvePath(path);
            var node = Fs.Get(abs);
            if (node == null) { reason = "No such file or directory"; return false; }
            if (!node.IsDirectory) { reason = "Not a directory"; return false; }
            if (!Fs.CanAccess(node, User, 'x')) { reason = "Permission denied"; return false; }
            Cwd = abs; reason = null; return true;
        }

        /// <summary>Reads a file with permission checks and records a "read:&lt;abs path&gt;" event.</summary>
        public bool TryReadFile(string path, out string content, out string reason)
        {
            content = null;
            string abs = ResolvePath(path);
            var node = Fs.Get(abs);
            if (node == null) { reason = "No such file or directory"; return false; }
            if (node.IsDirectory) { reason = "Is a directory"; return false; }
            if (!Fs.CanAccess(node, User, 'r')) { reason = "Permission denied"; return false; }
            State.RecordEvent("read:" + abs);
            content = node.Content; reason = null; return true;
        }

        public bool TryWriteFile(string path, string content, bool append, out string reason)
        {
            string abs = ResolvePath(path);
            var parent = Fs.Get(VirtualFileSystem.ParentPath(abs));
            if (parent == null || !parent.IsDirectory) { reason = "No such file or directory"; return false; }
            var existing = Fs.Get(abs);
            if (existing != null && existing.IsDirectory) { reason = "Is a directory"; return false; }
            if (existing != null ? !Fs.CanAccess(existing, User, 'w') : !Fs.CanAccess(parent, User, 'w'))
            { reason = "Permission denied"; return false; }
            string text = content.Length == 0 ? "" : content + "\n";
            if (existing != null)
            {
                if (append)
                {
                    string old = existing.Content;
                    if (old.Length > 0 && !old.EndsWith("\n")) old += "\n";
                    existing.Content = old + text;
                }
                else existing.Content = text;
            }
            else Fs.WriteFile(abs, text, User.Name, User.Name, 644);
            reason = null; return true;
        }

        private string LookupEnv(string name)
        {
            if (name == "?") return LastExitCode.ToString();
            if (name == "_") return "$_"; // PowerShell's current-item variable stays literal for Where-Object
            string v; return Env.TryGetValue(name, out v) ? v : "";
        }

        /// <summary>Expands * and ? in ANY path segment (e.g. /srv/edr/hosts/*/files.txt). Results are sorted.</summary>
        private List<string> GlobExpand(string token)
        {
            bool absolute = token.StartsWith("/");
            var segs = token.Split('/').Where(x => x != "").ToList();
            var prefixes = new List<string> { absolute ? "/" : "" };
            for (int i = 0; i < segs.Count; i++)
            {
                string seg = segs[i];
                bool last = i == segs.Count - 1;
                var next = new List<string>();
                foreach (var pre in prefixes)
                {
                    string p = pre;
                    Func<string, string> join = name => p == "" ? name : p == "/" ? "/" + name : p + "/" + name;
                    if (seg.IndexOfAny(new[] { '*', '?' }) < 0)
                    {
                        var n = Fs.Get(ResolvePath(join(seg)));
                        if (n != null && (last || n.IsDirectory)) next.Add(join(seg));
                        continue;
                    }
                    var dir = Fs.Get(ResolvePath(p == "" ? "." : p));
                    if (dir == null || !dir.IsDirectory) continue;
                    foreach (var child in dir.Children.Values)
                    {
                        if (child.Name.StartsWith(".") && !seg.StartsWith(".")) continue;
                        if (!last && !child.IsDirectory) continue;
                        if (TextUtil.GlobMatch(seg, child.Name)) next.Add(join(child.Name));
                    }
                }
                prefixes = next;
            }
            return prefixes.OrderBy(x => x, StringComparer.Ordinal).ToList();
        }

        public CommandResult Execute(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return CommandResult.Ok();
            History.Add(line);
            State.CommandCount++;
            State.Transcript.Add(new TranscriptEntry { Kind = TranscriptEntry.Command, Text = line });

            var parsed = CommandLineParser.Parse(line, LookupEnv, GlobExpand);
            if (parsed.Error != null)
            {
                LastExitCode = 2;
                return CommandResult.Fail("terminal: " + parsed.Error, 2);
            }

            var err = new StringBuilder();
            string stdin = null;
            CommandResult last = CommandResult.Ok();
            bool clear = false, notFound = false;
            string lastName = null;

            foreach (var stage in parsed.Stages)
            {
                string name = stage.Tokens[0];
                string[] args = stage.Tokens.Skip(1).ToArray();
                lastName = name;
                ICommand cmd;
                if (!Registry.TryGet(name, out cmd))
                {
                    err.AppendLine(name + ": command not found");
                    if (Mode == Difficulty.Beginner)
                    {
                        string guess = TextUtil.ClosestMatch(name, Registry.Names, 2) ?? TextUtil.ClosestMatch(name.ToLowerInvariant(), Registry.Names, 2);
                        if (guess != null) err.AppendLine("Did you mean '" + guess + "'?");
                    }
                    last = new CommandResult { ExitCode = 127 };
                    stdin = ""; notFound = true;
                    continue;
                }
                try { last = cmd.Execute(new CommandContext(this, stdin), args); }
                catch (Exception ex) { last = CommandResult.Fail(name + ": internal error: " + ex.Message, 70); }
                if (last.ClearScreen) clear = true;
                if (!string.IsNullOrEmpty(last.Stderr)) err.AppendLine(last.Stderr.TrimEnd('\n'));
                string stdout = last.Stdout ?? "";

                if (stage.RedirectPath != null)
                {
                    string reason;
                    if (!TryWriteFile(stage.RedirectPath, stdout, stage.Append, out reason))
                    {
                        err.AppendLine("terminal: " + stage.RedirectPath + ": " + reason);
                        last = new CommandResult { ExitCode = 1 };
                    }
                    stdout = "";
                }
                stdin = stdout;
            }

            var final = new CommandResult
            {
                Stdout = stdin ?? "",
                ExitCode = last.ExitCode,
                ClearScreen = clear
            };

            if (Mode == Difficulty.Beginner && final.ExitCode != 0 && !notFound && lastName != null)
                err.AppendLine("Tip: run 'help " + lastName + "' to see how this command works.");

            final.Stderr = err.ToString().TrimEnd('\n', '\r');
            LastExitCode = final.ExitCode;
            State.LastCommand = line; State.LastExit = final.ExitCode; State.LastOutput = final.Stdout + (final.Stderr.Length > 0 ? "\n" + final.Stderr : "");
            State.EvaluateObjectives();
            if (State.Notices.Count > 0)
            {
                final.Stdout = (final.Stdout.Length > 0 ? final.Stdout + "\n\n" : "") + string.Join("\n", State.Notices);
                State.Notices.Clear();
            }
            return final;
        }

        public CompletionResult Complete(string line)
        {
            var res = new CompletionResult();
            int idx = line.LastIndexOfAny(new[] { ' ', '|', '>' });
            res.Prefix = line.Substring(0, idx + 1);
            string token = line.Substring(idx + 1);
            bool commandPosition = res.Prefix.Trim() == "" || res.Prefix.TrimEnd().EndsWith("|");

            if (commandPosition)
            {
                foreach (var n in Registry.Names)
                    if (n.StartsWith(token, StringComparison.Ordinal)) res.Candidates.Add(n);
            }
            else
            {
                int slash = token.LastIndexOf('/');
                string dirPart = slash >= 0 ? token.Substring(0, slash + 1) : "";
                string namePart = token.Substring(slash + 1);
                var dir = Fs.Get(ResolvePath(dirPart == "" ? "." : dirPart));
                if (dir != null && dir.IsDirectory && Fs.CanAccess(dir, User, 'r'))
                    foreach (var child in dir.Children.Values)
                    {
                        if (child.Name.StartsWith(".") && !namePart.StartsWith(".")) continue;
                        if (child.Name.StartsWith(namePart, StringComparison.Ordinal))
                            res.Candidates.Add(dirPart + child.Name + (child.IsDirectory ? "/" : ""));
                    }
            }
            res.Common = TextUtil.CommonPrefix(res.Candidates);
            return res;
        }
    }
}
