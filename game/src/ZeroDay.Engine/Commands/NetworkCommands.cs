using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ZeroDay.Engine.Core;

namespace ZeroDay.Engine.Commands
{
    /// <summary>
    /// Simulated network-forensics tools. Captures are text files of flow records
    /// (no,time,src,dst,proto,sport,dport,len,info), so nothing real is ever sniffed or sent.
    /// </summary>
    public static class NetworkCommands
    {
        private const string Cat = "Investigation";
        public const string KnownServices = "/srv/net/known_services.txt";
        public const string Firewall = "/srv/net/firewall_rules.txt";
        public const string HostsCsv = "/srv/net/hosts.csv";
        public const string HostsDir = "/srv/net/hosts/";
        private static readonly Regex Ipv4 = new Regex(@"^(\d{1,3})\.(\d{1,3})\.(\d{1,3})\.(\d{1,3})$");
        private static readonly Regex DomainName = new Regex(@"^[a-z0-9]([a-z0-9-]*[a-z0-9])?(\.[a-z0-9]([a-z0-9-]*[a-z0-9])?)+$");

        public sealed class Rec
        {
            public int No; public DateTime Time; public string Src, Dst, Proto, Info; public int SPort, DPort; public long Len;
            /// <summary>The server-side port: the well-known (&lt;1024) side if only one side is, otherwise the destination port.</summary>
            public int Svc { get { return SPort < 1024 && DPort >= 1024 ? SPort : DPort; } }
            public string SizeClass { get { return Len < 10000 ? "small" : Len < 1000000 ? "medium" : "large"; } }
            public string Group { get { return Src + "|" + Dst + "|" + Proto + "|" + Svc; } }
            public string BeaconGroup { get { return Group + "|" + SizeClass; } }
        }

        public static bool TryParseRecord(string line, out Rec r)
        {
            r = null;
            var f = line.Split(new[] { ',' }, 9);
            DateTime t; int no, sp, dp; long len;
            if (f.Length < 9 || !int.TryParse(f[0], out no) || !DateTime.TryParseExact(f[1], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out t)
                || !int.TryParse(f[5], out sp) || !int.TryParse(f[6], out dp) || !long.TryParse(f[7], out len)) return false;
            r = new Rec { No = no, Time = t, Src = f[2], Dst = f[3], Proto = f[4].ToLowerInvariant(), SPort = sp, DPort = dp, Len = len, Info = f[8] };
            return true;
        }

        public static void Register(CommandRegistry r)
        {
            r.Register(new DelegateCommand("pcap", Cat, "Analyse a packet capture", "pcap summary|flows|beacons|list <file> [--src IP] [--dst IP] [--host IP] [--proto P] [--port N] [--min-len N] [--contains TEXT] [--limit N] [--count]",
                "A capture is a recording of network traffic. 'summary' gives the big picture, 'flows' groups traffic into conversations ranked by size, 'beacons' finds connections that repeat on a timer (a sign of malware phoning home), and 'list' shows individual records. Filters narrow any of them, for example: pcap list edge.pcap --host 10.20.5.23 --dst 198.51.100.200",
                Pcap));
            r.Register(new DelegateCommand("ss", Cat, "Show sockets on a host", "ss [-tulnp] --host <IP>",
                "Lists the network connections and listening services on a machine, and which program owns each one. Compare the program names with what should be running.",
                (c, a) => HostFile(c, a, "ss", "sockets.txt")));
            r.Register(new DelegateCommand("ip", Cat, "Show a host's network addresses", "ip addr --host <IP>",
                "Shows a machine's network interfaces and addresses.",
                (c, a) =>
                {
                    if (a.Length == 0 || a[0] != "addr") return CommandResult.Fail("ip: only 'ip addr --host <IP>' is supported in the simulation", 2);
                    return HostFile(c, a.Skip(1).ToArray(), "ip", "ip_addr.txt");
                }));
            r.Register(new DelegateCommand("netctl", Cat, "Network response console", "netctl block <ip> | unblock <ip> | isolate <ip> | release <ip> | sinkhole <domain> | rule disable|enable <id> | status",
                "Your response controls. 'block' stops an outside address at the perimeter, 'isolate' cuts an internal machine off, 'sinkhole' redirects a malicious domain to a dead end, and 'rule disable' turns off a firewall rule. Each can break legitimate services if aimed at the wrong target, so check the known-services list first.",
                Netctl));
        }

        // ---------- helpers ----------

        private static string FindHost(TerminalSession s, string ip, out string error)
        {
            error = null;
            string content, reason;
            if (!s.TryReadFile(HostsCsv, out content, out reason)) { error = "host inventory unavailable (" + reason + ")"; return null; }
            foreach (var line in TextUtil.Lines(content).Skip(1))
                if (line.Split(',')[0].Trim() == (ip ?? "").Trim()) return ip.Trim();
            error = "unknown host '" + ip + "'. Known hosts are in " + HostsCsv + ".";
            return null;
        }

        private static CommandResult HostFile(CommandContext c, string[] args, string cmd, string file)
        {
            var p = ParsedArgs.Parse(args, "host");
            if (p.Error != null) return CommandResult.Fail(cmd + ": " + p.Error, 2);
            if (p.Get("host") == null) return BuiltinCommands.Usage(cmd, cmd == "ss" ? "ss [-tulnp] --host <IP>" : "ip addr --host <IP>");
            string err;
            string host = FindHost(c.Session, p.Get("host"), out err);
            if (host == null) return CommandResult.Fail(cmd + ": " + err);
            string content, reason;
            if (!c.Session.TryReadFile(HostsDir + host + "/" + file, out content, out reason)) return CommandResult.Fail(cmd + ": " + host + ": " + reason);
            c.Session.State.RecordEvent(cmd + ":" + host);
            return CommandResult.Ok(content.TrimEnd('\n'));
        }

        private static string N(long v) { return v.ToString("N0", CultureInfo.InvariantCulture); }

        // ---------- pcap ----------

        private static CommandResult Pcap(CommandContext c, string[] args)
        {
            var p = ParsedArgs.Parse(args, "src", "dst", "host", "proto", "port", "min-len", "contains", "limit");
            if (p.Error != null) return CommandResult.Fail("pcap: " + p.Error, 2);
            if (p.Positionals.Count != 2) return BuiltinCommands.Usage("pcap", "pcap summary|flows|beacons|list <file> [filters]");
            string sub = p.Positionals[0].ToLowerInvariant(), file = p.Positionals[1];
            if (sub != "summary" && sub != "flows" && sub != "beacons" && sub != "list") return BuiltinCommands.Usage("pcap", "pcap summary|flows|beacons|list <file> [filters]");

            string content, reason;
            if (!c.Session.TryReadFile(file, out content, out reason)) return CommandResult.Fail("pcap: " + file + ": " + reason);

            var recs = new List<Rec>(); int bad = 0;
            foreach (var line in TextUtil.Lines(content))
            {
                if (line.StartsWith("no,")) continue;
                Rec r;
                if (TryParseRecord(line, out r)) recs.Add(r); else bad++;
            }
            if (recs.Count == 0) return CommandResult.Fail("pcap: " + file + ": no capture records found (is this a capture file?)");

            int port = 0, minLen = 0, limit = 0;
            if (p.Get("port") != null && !int.TryParse(p.Get("port"), out port)) return CommandResult.Fail("pcap: --port must be a number", 2);
            if (p.Get("min-len") != null && !int.TryParse(p.Get("min-len"), out minLen)) return CommandResult.Fail("pcap: --min-len must be a number", 2);
            if (p.Get("limit") != null && !int.TryParse(p.Get("limit"), out limit)) return CommandResult.Fail("pcap: --limit must be a number", 2);

            IEnumerable<Rec> q = recs;
            if (p.Get("src") != null) q = q.Where(r => r.Src == p.Get("src"));
            if (p.Get("dst") != null) q = q.Where(r => r.Dst == p.Get("dst"));
            if (p.Get("host") != null) q = q.Where(r => r.Src == p.Get("host") || r.Dst == p.Get("host"));
            if (p.Get("proto") != null) q = q.Where(r => r.Proto == p.Get("proto").ToLowerInvariant());
            if (port > 0) q = q.Where(r => r.SPort == port || r.DPort == port);
            if (minLen > 0) q = q.Where(r => r.Len >= minLen);
            if (p.Get("contains") != null) q = q.Where(r => r.Info.IndexOf(p.Get("contains"), StringComparison.OrdinalIgnoreCase) >= 0);
            var set = q.OrderBy(r => r.Time).ThenBy(r => r.No).ToList();

            c.Session.State.RecordEvent("pcap:" + sub);
            var o = new List<string>();

            if (sub == "summary")
            {
                if (set.Count == 0) return CommandResult.Ok("No records match those filters.");
                var start = set.First().Time; var end = set.Last().Time;
                o.Add("Capture   : " + file + "  (simulated flow records)");
                o.Add("Records   : " + N(set.Count));
                o.Add("Start     : " + start.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                o.Add("End       : " + end.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                o.Add("Duration  : " + (end - start).ToString(@"hh\:mm\:ss"));
                o.Add("Protocols : " + string.Join(", ", set.GroupBy(r => r.Proto).OrderByDescending(g => g.Count()).Select(g => g.Key + " " + g.Count())));
                o.Add("Top talkers by bytes:");
                foreach (var g in set.GroupBy(r => r.Src + " -> " + r.Dst).Select(g => new { g.Key, Bytes = g.Sum(r => r.Len), Count = g.Count() }).OrderByDescending(x => x.Bytes).Take(5))
                    o.Add("  " + g.Key.PadRight(34) + N(g.Bytes).PadLeft(15) + " bytes  (" + g.Count + " records)");
            }
            else if (sub == "flows")
            {
                if (limit <= 0) limit = 15;
                o.Add("SRC".PadRight(15) + "DST".PadRight(16) + "PROTO " + "PORT  " + "RECORDS".PadLeft(8) + "BYTES".PadLeft(15) + "  FIRST     LAST");
                foreach (var g in set.GroupBy(r => r.Group).Select(g => new { F = g.First(), Bytes = g.Sum(r => r.Len), Count = g.Count(), First = g.Min(r => r.Time), Last = g.Max(r => r.Time) })
                                     .OrderByDescending(x => x.Bytes).Take(limit))
                    o.Add(g.F.Src.PadRight(15) + g.F.Dst.PadRight(16) + g.F.Proto.PadRight(6) + g.F.Svc.ToString().PadRight(6) + g.Count.ToString().PadLeft(8) + N(g.Bytes).PadLeft(15)
                          + "  " + g.First.ToString("HH:mm:ss") + "  " + g.Last.ToString("HH:mm:ss"));
            }
            else if (sub == "beacons")
            {
                var rows = new List<string>();
                var found = new List<Tuple<double, int, string>>();
                foreach (var g in set.GroupBy(r => r.BeaconGroup))
                {
                    var times = g.Select(r => r.Time).OrderBy(t => t).ToList();
                    if (times.Count < 5) continue;
                    var gaps = new List<double>();
                    for (int i = 1; i < times.Count; i++) gaps.Add((times[i] - times[i - 1]).TotalSeconds);
                    double mean = gaps.Average();
                    if (mean <= 0) continue;
                    double sd = Math.Sqrt(gaps.Sum(x => (x - mean) * (x - mean)) / gaps.Count);
                    double jitter = sd / mean * 100.0;
                    if (jitter > 25.0) continue;
                    var f = g.First();
                    found.Add(Tuple.Create(jitter, -times.Count,
                        f.Src.PadRight(15) + f.Dst.PadRight(16) + f.Proto.PadRight(6) + f.Svc.ToString().PadRight(6) + f.SizeClass.PadRight(7) + times.Count.ToString().PadLeft(6)
                        + mean.ToString("F0", CultureInfo.InvariantCulture).PadLeft(13) + jitter.ToString("F1", CultureInfo.InvariantCulture).PadLeft(9) + "  " + times[0].ToString("HH:mm:ss")));
                }
                if (found.Count == 0) return CommandResult.Ok("No regular beaconing found (needs 5+ records of similar size at steady intervals).");
                o.Add("SRC".PadRight(15) + "DST".PadRight(16) + "PROTO " + "PORT  " + "SIZE   " + "COUNT".PadLeft(6) + "INTERVAL(s)".PadLeft(13) + "JITTER%".PadLeft(9) + "  FIRST");
                o.AddRange(found.OrderBy(x => x.Item1).ThenBy(x => x.Item2).Select(x => x.Item3));
                o.Add("");
                o.Add("Regular timing alone is not proof of malice - monitoring agents and updaters also repeat. Check each destination against " + KnownServices + ".");
            }
            else // list
            {
                if (p.Has("count")) return CommandResult.Ok(set.Count.ToString());
                if (limit <= 0) limit = 50;
                limit = Math.Min(limit, 200);
                foreach (var r in set.Take(limit))
                    o.Add(r.No.ToString().PadLeft(5) + " " + r.Time.ToString("HH:mm:ss") + " " + (r.Src + ":" + r.SPort).PadRight(21) + " -> " + (r.Dst + ":" + r.DPort).PadRight(21) + " " + r.Proto.PadRight(4) + N(r.Len).PadLeft(12) + "  " + r.Info);
                if (set.Count > limit) o.Add("... " + (set.Count - limit) + " more record(s); narrow the filters or raise --limit (max 200).");
                if (set.Count == 0) o.Add("No records match those filters.");
            }
            if (bad > 0) o.Add("(" + bad + " malformed record(s) skipped)");
            return CommandResult.Ok(TextUtil.Join(o));
        }

        // ---------- netctl ----------

        private static bool ValidIp(string s)
        {
            var m = Ipv4.Match(s ?? "");
            return m.Success && Enumerable.Range(1, 4).All(i => int.Parse(m.Groups[i].Value) <= 255);
        }

        private static CommandResult Netctl(CommandContext c, string[] a)
        {
            string usage = "netctl block <ip> | unblock <ip> | isolate <ip> | release <ip> | sinkhole <domain> | rule disable|enable <id> | status";
            var s = c.Session; var st = s.State;
            if (a.Length == 0) return BuiltinCommands.Usage("netctl", usage);
            string sub = a[0].ToLowerInvariant();

            if (sub == "status")
            {
                Func<string, List<string>> list = prefix => st.Events.Where(e => e.StartsWith(prefix)).Select(e => e.Substring(prefix.Length)).OrderBy(x => x, StringComparer.Ordinal).ToList();
                Func<List<string>, string> show = l => l.Count == 0 ? "(none)" : string.Join(", ", l);
                return CommandResult.Ok("Blocked addresses : " + show(list("block:")) + "\nIsolated hosts    : " + show(list("nisolate:")) +
                                        "\nSinkholed domains : " + show(list("sinkhole:")) + "\nDisabled rules    : " + show(list("rule-disable:")));
            }

            if (sub == "rule")
            {
                if (a.Length != 3 || (a[1] != "disable" && a[1] != "enable")) return BuiltinCommands.Usage("netctl", usage);
                string content, reason;
                if (!s.TryReadFile(Firewall, out content, out reason)) return CommandResult.Fail("netctl: " + reason);
                string id = a[2].ToLowerInvariant();
                if (!TextUtil.Lines(content).Any(l => l.Split(' ')[0].ToLowerInvariant() == id)) return CommandResult.Fail("netctl: no such firewall rule '" + a[2] + "'");
                if (a[1] == "disable")
                {
                    if (st.HasEvent("rule-disable:" + id)) return CommandResult.Fail("netctl: rule " + a[2] + " is already disabled");
                    st.RecordEvent("rule-disable:" + id); st.RecordEvent("everrule:" + id);
                    return CommandResult.Ok("Rule " + id.ToUpperInvariant() + " disabled. Traffic it allowed is now subject to the default policy.");
                }
                if (!st.HasEvent("rule-disable:" + id)) return CommandResult.Fail("netctl: rule " + a[2] + " is not disabled");
                st.Events.Remove("rule-disable:" + id);
                return CommandResult.Ok("Rule " + id.ToUpperInvariant() + " re-enabled.");
            }

            if (a.Length != 2) return BuiltinCommands.Usage("netctl", usage);
            string target = a[1].Trim().ToLowerInvariant();

            switch (sub)
            {
                case "block":
                    if (!ValidIp(target)) return CommandResult.Fail("netctl: '" + a[1] + "' is not a valid IPv4 address");
                    if (target.StartsWith("10.")) return CommandResult.Fail("netctl: " + target + " is an internal address - use 'isolate' for internal hosts");
                    if (st.HasEvent("block:" + target)) return CommandResult.Fail("netctl: " + target + " is already blocked");
                    st.RecordEvent("block:" + target); st.RecordEvent("everblock:" + target);
                    return CommandResult.Ok(target + " blocked at the perimeter firewall (all ports, both directions).");
                case "unblock":
                    if (!st.HasEvent("block:" + target)) return CommandResult.Fail("netctl: " + target + " is not blocked");
                    st.Events.Remove("block:" + target);
                    return CommandResult.Ok(target + " unblocked.");
                case "isolate":
                {
                    string err; string host = FindHost(s, target, out err);
                    if (host == null) return CommandResult.Fail("netctl: " + err);
                    if (st.HasEvent("nisolate:" + host)) return CommandResult.Fail("netctl: " + host + " is already isolated");
                    st.RecordEvent("nisolate:" + host); st.RecordEvent("evernisolate:" + host);
                    return CommandResult.Ok(host + " moved to the quarantine VLAN. The machine stays powered on, so memory and disk are intact.");
                }
                case "release":
                    if (!st.HasEvent("nisolate:" + target)) return CommandResult.Fail("netctl: " + target + " is not isolated");
                    st.Events.Remove("nisolate:" + target);
                    return CommandResult.Ok(target + " released from the quarantine VLAN.");
                case "sinkhole":
                    if (!DomainName.IsMatch(target)) return CommandResult.Fail("netctl: '" + a[1] + "' is not a valid domain name");
                    st.RecordEvent("sinkhole:" + target); st.RecordEvent("eversinkhole:" + target);
                    return CommandResult.Ok(target + " and all its subdomains now resolve to the sinkhole.");
                default:
                    return BuiltinCommands.Usage("netctl", usage);
            }
        }
    }
}
