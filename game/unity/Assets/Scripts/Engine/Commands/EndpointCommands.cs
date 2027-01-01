using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ZeroDay.Engine.Core;

namespace ZeroDay.Engine.Commands
{
    /// <summary>Simulated endpoint-detection tools: process viewer and an EDR console (isolate / preserve).</summary>
    public static class EndpointCommands
    {
        private const string Cat = "Investigation";
        public const string HostsFile = "/srv/edr/hosts.csv";
        public const string HostsDir = "/srv/edr/hosts/";
        public const string EvidenceDir = "/srv/evidence";

        public static void Register(CommandRegistry r)
        {
            r.Register(new DelegateCommand("ps", Cat, "List processes on a monitored host", "ps --host <HOSTNAME> [--tree]",
                "Shows the programs running on a machine. Each has a PID (its number) and a PPID (the process that started it). --tree draws the parent/child chain, which is how you spot an innocent-looking program launching something nasty.",
                Ps));
            r.Register(new DelegateCommand("edr", Cat, "Endpoint response console", "edr hosts | isolate <host> | release <host> | preserve <host>",
                "'edr hosts' lists monitored machines. 'edr preserve <host>' saves a forensic snapshot so evidence survives. 'edr isolate <host>' cuts a machine off the network to stop an attack spreading. Isolating a healthy machine stops someone working, so be sure first.",
                Edr));
        }

        private static string HostKey(TerminalSession s, string name, out string error)
        {
            error = null;
            string up = (name ?? "").Trim().ToUpperInvariant();
            string content, reason;
            if (!s.TryReadFile(HostsFile, out content, out reason)) { error = "EDR unavailable (" + reason + ")"; return null; }
            foreach (var line in TextUtil.Lines(content).Skip(1))
                if (line.Split(',')[0].ToUpperInvariant() == up) return up;
            error = "unknown host '" + name + "'. Run 'edr hosts' to see monitored machines.";
            return null;
        }

        private sealed class Proc { public int Pid, Ppid; public string User, Start, Cmd; }

        private static CommandResult Ps(CommandContext c, string[] args)
        {
            var p = ParsedArgs.Parse(args, "host");
            if (p.Error != null) return CommandResult.Fail("ps: " + p.Error, 2);
            string host = p.Get("host");
            if (host == null) return BuiltinCommands.Usage("ps", "ps --host <HOSTNAME> [--tree]");
            string err;
            string key = HostKey(c.Session, host, out err);
            if (key == null) return CommandResult.Fail("ps: " + err);
            string content, reason;
            if (!c.Session.TryReadFile(HostsDir + key + "/processes.txt", out content, out reason))
                return CommandResult.Fail("ps: " + key + ": " + reason);
            c.Session.State.RecordEvent("ps:" + key);

            var lines = TextUtil.Lines(content);
            if (!p.Has("tree")) return CommandResult.Ok(TextUtil.Join(lines));

            var procs = new List<Proc>();
            foreach (var l in lines.Skip(1))
            {
                var f = l.Split(new[] { ' ' }, 5, StringSplitOptions.RemoveEmptyEntries);
                int pid, ppid;
                if (f.Length < 5 || !int.TryParse(f[0], out pid) || !int.TryParse(f[1], out ppid)) continue;
                procs.Add(new Proc { Pid = pid, Ppid = ppid, User = f[2], Start = f[3], Cmd = f[4] });
            }
            var pids = new HashSet<int>(procs.Select(x => x.Pid));
            var output = new List<string> { "PID    USER      COMMAND" };
            Action<Proc, int> draw = null;
            draw = (proc, depth) =>
            {
                output.Add(proc.Pid.ToString().PadRight(6) + " " + proc.User.PadRight(9) + " " + new string(' ', depth * 3) + (depth > 0 ? "\\_ " : "") + proc.Cmd);
                foreach (var child in procs.Where(x => x.Ppid == proc.Pid && x.Pid != proc.Pid).OrderBy(x => x.Pid)) draw(child, depth + 1);
            };
            foreach (var root in procs.Where(x => !pids.Contains(x.Ppid)).OrderBy(x => x.Pid)) draw(root, 0);
            return CommandResult.Ok(TextUtil.Join(output));
        }

        private static CommandResult Edr(CommandContext c, string[] args)
        {
            var s = c.Session;
            if (args.Length == 0) return BuiltinCommands.Usage("edr", "edr hosts | isolate <host> | release <host> | preserve <host>");
            string sub = args[0].ToLowerInvariant();

            if (sub == "hosts")
            {
                string content, reason;
                if (!s.TryReadFile(HostsFile, out content, out reason)) return CommandResult.Fail("edr: " + reason);
                var rows = new List<string> { "HOST".PadRight(14) + "OWNER".PadRight(10) + "ROLE".PadRight(16) + "NETWORK" };
                foreach (var l in TextUtil.Lines(content).Skip(1))
                {
                    var f = l.Split(',');
                    if (f.Length < 3) continue;
                    string net = s.State.HasEvent("isolate:" + f[0].ToUpperInvariant()) ? "ISOLATED" : "online";
                    rows.Add(f[0].PadRight(14) + f[1].PadRight(10) + f[2].PadRight(16) + net);
                }
                return CommandResult.Ok(TextUtil.Join(rows));
            }

            if (args.Length != 2) return BuiltinCommands.Usage("edr", "edr hosts | isolate <host> | release <host> | preserve <host>");
            string err;
            string key = HostKey(s, args[1], out err);
            if (key == null) return CommandResult.Fail("edr: " + err);

            if (sub == "isolate")
            {
                if (s.State.HasEvent("isolate:" + key)) return CommandResult.Fail("edr: " + key + " is already isolated");
                s.State.RecordEvent("isolate:" + key);
                s.State.RecordEvent("everisolated:" + key);
                return CommandResult.Ok(key + ": network isolated. The machine stays powered on, so memory and disk are intact. Only the EDR channel remains.");
            }
            if (sub == "release")
            {
                if (!s.State.HasEvent("isolate:" + key)) return CommandResult.Fail("edr: " + key + " is not isolated");
                s.State.Events.Remove("isolate:" + key);
                return CommandResult.Ok(key + ": network access restored.");
            }
            if (sub == "preserve")
            {
                string procs, tele, r1, r2;
                if (!s.TryReadFile(HostsDir + key + "/processes.txt", out procs, out r1) || !s.TryReadFile(HostsDir + key + "/telemetry.log", out tele, out r2))
                    return CommandResult.Fail("edr: cannot collect data from " + key);
                var dir = s.Fs.Get(EvidenceDir);
                if (dir == null || !dir.IsDirectory || !s.Fs.CanAccess(dir, s.User, 'w')) return CommandResult.Fail("edr: evidence store is not writable");
                string path = EvidenceDir + "/" + key + "_triage.txt";
                var sb = new StringBuilder();
                sb.AppendLine("TRIAGE PACKAGE (simulated) - host " + key + " - collected by " + s.User.Name);
                sb.AppendLine("--- process snapshot ---"); sb.AppendLine(procs.TrimEnd('\n'));
                sb.AppendLine("--- telemetry ---"); sb.AppendLine(tele.TrimEnd('\n'));
                s.Fs.WriteFile(path, sb.ToString(), s.User.Name, "adm", 640);
                s.State.RecordEvent("preserve:" + key);
                return CommandResult.Ok(key + ": forensic snapshot saved to " + path);
            }
            return BuiltinCommands.Usage("edr", "edr hosts | isolate <host> | release <host> | preserve <host>");
        }
    }
}
