using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ZeroDay.Engine.Commands;
using ZeroDay.Engine.Core;

namespace ZeroDay.Engine.Missions
{
    /// <summary>
    /// MISSION 4 - THE BLIND SPOT.
    /// An operations workstation quietly beacons to an outside server, tunnels data through DNS and uploads
    /// 48 MB - all through a legacy firewall rule (FW-117) that allows port 8443 without logging. The loudest
    /// traffic in the capture (a 1 GB nightly backup) is harmless; the evidence is small, regular and unexpected.
    /// Capture data is generated deterministically. Addresses use documentation-only ranges.
    /// </summary>
    public sealed class Mission04BlindSpot : MissionDefinition
    {
        public const string Capture = "/srv/net/captures/edge.pcap";
        public const string InfectedHost = "10.20.5.23";
        public const string C2 = "198.51.100.200";
        public const string TunnelDomain = "cdn-sync.example";
        public const string BadRule = "fw-117";
        private static readonly string[] KnownGoodIps = { "198.51.100.50", "198.51.100.80", "198.51.100.90" };
        private static readonly string[] CriticalHosts = { "10.20.9.2", "10.20.9.9", "10.20.1.53" };
        private static readonly string[] CriticalRules = { "fw-101" };

        public override string Id { get { return "M04"; } }
        public override string Title { get { return "The Blind Spot"; } }
        public override string LeadNpc { get { return "elias"; } }
        public override IList<string> ValidVerdicts { get { return new[] { "exfiltration", "benign-backup", "scan" }; } }
        public override IList<string> ValidActions { get { return new[] { "isolate-block-close-rule", "isolate-and-block", "block-c2-only", "monitor", "ignore" }; } }
        public override IList<string> ReportFields { get { return new[] { "host", "c2", "start", "rule" }; } }
        public override UserAccount BuildPlayer() { return new UserAccount("analyst", "/home/analyst", "adm"); }

        public override string Briefing
        {
            get
            {
                return TextUtil.Join(new[]
                {
                    "NEXUS SECURITY - ASSIGNMENT BRIEF",
                    "From: Elias Reed, Incident Response Lead",
                    "",
                    "Our IDS saw nothing, but threat intel says one of our hosts has been talking to",
                    "infrastructure we do not recognise. I want to know what is leaving our network,",
                    "from where, since when - and why we did not see it.",
                    "",
                    "Where to look:",
                    "  " + Capture + "      edge capture, 00:30-03:00 (simulated flow records)",
                    "  /srv/net/known_services.txt        what SHOULD be talking to the outside",
                    "  /srv/net/firewall_rules.txt        current perimeter rules",
                    "  /srv/net/hosts.csv                 internal hosts, owners and roles",
                    "  /srv/net/hosts/<IP>/               per-host sockets and addresses (use 'ss' and 'ip')",
                    "",
                    "New tools: pcap, ss, ip, netctl. Use 'help pcap'. The biggest transfer is not always the bad one.",
                    "Reconstruct the timeline, contain it without breaking anything, and file your report."
                });
            }
        }

        public override IList<string> Alerts
        {
            get
            {
                return new[]
                {
                    "[HIGH] TI-8812   Threat intel match: internal address contacted an indicator associated with a data-theft toolkit.",
                    "[MED ] NET-0291  Unusual volume of DNS queries with very long names from one workstation.",
                    "[LOW ] FW-0044   Legacy rule matched: outbound TCP/8443 (no logging configured)."
                };
            }
        }

        // ---------- dataset ----------

        private static string Row(int no, DateTime t, string src, string dst, string proto, int sp, int dp, long len, string info)
        {
            return no + "," + t.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "," + src + "," + dst + "," + proto + "," + sp + "," + dp + "," + len + "," + info;
        }

        private static string BuildCapture()
        {
            var rnd = new Random(404);
            var day = new DateTime(2031, 3, 18, 0, 30, 0);
            var rows = new List<KeyValuePair<DateTime, Func<int, string>>>();
            Action<DateTime, string, string, string, int, int, long, string> add = (t, src, dst, proto, sp, dp, len, info) =>
                rows.Add(new KeyValuePair<DateTime, Func<int, string>>(t, no => Row(no, t, src, dst, proto, sp, dp, len, info)));

            var staff = new[] { "10.20.2.11", "10.20.2.14", "10.20.3.22", "10.20.3.25", "10.20.4.17", "10.20.5.8", "10.20.5.9", "10.20.5.23" };
            var sites = new[] { "intranet", "mail", "news", "docs", "wiki", "tickets" };
            var cdn = new[] { "198.51.100.101", "198.51.100.102", "198.51.100.103", "198.51.100.104" };

            // ordinary background: DNS and web browsing
            for (int i = 0; i < 150; i++)
            {
                var t = day.AddSeconds(rnd.Next(0, 9000));
                add(t, staff[rnd.Next(staff.Length)], "10.20.1.53", "udp", 40000 + rnd.Next(2000), 53, 70 + rnd.Next(60), "A? " + sites[rnd.Next(sites.Length)] + ".example");
            }
            for (int i = 0; i < 150; i++)
            {
                var t = day.AddSeconds(rnd.Next(0, 9000));
                add(t, staff[rnd.Next(staff.Length - 1)], cdn[rnd.Next(cdn.Length)], "tcp", 50000 + rnd.Next(5000), 443, 2000 + rnd.Next(400000), "TLS");
            }
            // BENIGN: monitoring heartbeat, perfectly regular, documented service
            for (int k = 0; k < 150; k++)
                add(day.AddSeconds(10 + k * 60), "10.20.9.9", "198.51.100.80", "tcp", 52000 + k, 443, 560 + rnd.Next(80), "TLS heartbeat");
            // BENIGN: vendor update download (inbound, large)
            for (int k = 0; k < 5; k++)
                add(new DateTime(2031, 3, 18, 1, 20, 0).AddSeconds(k * 70), "198.51.100.90", "10.20.3.40", "tcp", 443, 49000 + k, 58000000 + rnd.Next(4000000), "TLS update download");
            // BENIGN: nightly backup, the LARGEST transfer in the capture
            for (int k = 0; k < 12; k++)
                add(new DateTime(2031, 3, 18, 2, 0, 0).AddSeconds(k * 150), "10.20.9.2", "198.51.100.50", "tcp", 53000 + k, 443, 88000000 + rnd.Next(6000000), "TLS backup upload");

            // MALICIOUS 1: beacon every 5 minutes on 8443, first at 01:03:12
            var first = new DateTime(2031, 3, 18, 1, 3, 12);
            for (int k = 0; ; k++)
            {
                var t = first.AddSeconds(k * 300 + (k == 0 ? 0 : rnd.Next(0, 7)));
                if (t.Hour >= 3) break;
                add(t, InfectedHost, C2, "tcp", 51800 + k, 8443, 430 + rnd.Next(90), "TLS");
            }
            // MALICIOUS 2: DNS tunnelling, 01:40-02:10
            var dt = new DateTime(2031, 3, 18, 1, 40, 0);
            while (dt < new DateTime(2031, 3, 18, 2, 10, 0))
            {
                string hex = string.Concat(Enumerable.Range(0, 20).Select(_ => rnd.Next(256).ToString("x2")));
                add(dt, InfectedHost, "10.20.1.53", "udp", 41000 + rnd.Next(1000), 53, 180 + rnd.Next(50), "A? " + hex + ".t." + TunnelDomain);
                dt = dt.AddSeconds(15 + rnd.Next(11));
            }
            // MALICIOUS 3: upload of about 48 MB, 02:14-02:21
            for (int k = 0; k < 6; k++)
                add(new DateTime(2031, 3, 18, 2, 14, 5).AddSeconds(k * 75), InfectedHost, C2, "tcp", 51900 + k, 8443, 8000000 + rnd.Next(600000), "TLS upload");

            int n = 0;
            return "no,time,src,dst,proto,sport,dport,len,info\n" +
                   TextUtil.Join(rows.Select((r, i) => new { r, i }).OrderBy(x => x.r.Key).ThenBy(x => x.i).Select(x => x.r.Value(++n))) + "\n";
        }

        public override VirtualFileSystem BuildFileSystem()
        {
            var fs = new VirtualFileSystem();
            fs.MakeDir("/home/analyst", "analyst", "analyst", 755);
            fs.WriteFile("/home/analyst/briefing.txt", Briefing + "\n", "analyst", "analyst", 644);
            fs.WriteFile(Capture, BuildCapture(), "root", "adm", 640);

            fs.WriteFile(NetworkCommands.KnownServices, TextUtil.Join(new[]
            {
                "address,service,owner,notes",
                "198.51.100.50,offsite-backup,BACKUP-01,nightly upload 02:00-02:30 over TLS/443",
                "198.51.100.80,monitoring-saas,MON-01,heartbeat every 60s over TLS/443",
                "198.51.100.90,vendor-updates,patch-mgmt,inbound downloads over TLS/443",
                "10.20.1.53,internal-dns,DNS-01,resolver for all staff"
            }) + "\n", "root", "adm", 644);

            fs.WriteFile(NetworkCommands.Firewall, TextUtil.Join(new[]
            {
                "FW-101 ALLOW tcp internal any 443 LOG   standard web access",
                "FW-102 ALLOW udp internal 10.20.1.53 53 LOG   internal DNS",
                "FW-110 ALLOW tcp backup-vlan 198.51.100.50 443 LOG   offsite backup",
                "FW-117 ALLOW tcp internal any 8443 NOLOG   legacy vendor portal (owner unknown, added 2029-06, never reviewed)",
                "FW-199 DENY any any any any LOG   default deny"
            }) + "\n", "root", "adm", 644);

            fs.WriteFile(NetworkCommands.HostsCsv, TextUtil.Join(new[]
            {
                "ip,hostname,owner,role",
                "10.20.5.23,WS-OPS-23,tadeyemi,operations-workstation",
                "10.20.9.2,BACKUP-01,svc_backup,backup-server",
                "10.20.9.9,MON-01,svc_mon,monitoring-server",
                "10.20.1.53,DNS-01,svc_dns,dns-resolver",
                "10.20.3.40,WS-ENG-40,jlee,engineering-workstation"
            }) + "\n", "root", "adm", 644);

            string h = NetworkCommands.HostsDir;
            fs.WriteFile(h + "10.20.5.23/sockets.txt", TextUtil.Join(new[]
            {
                "Netid State  Recv-Q Send-Q Local Address:Port    Peer Address:Port      Process",
                "tcp   ESTAB  0      0      10.20.5.23:51944      " + C2 + ":8443    users:((\"svc_update\",pid=4412))",
                "tcp   ESTAB  0      0      10.20.5.23:49712      198.51.100.101:443     users:((\"browser\",pid=2201))",
                "udp   ESTAB  0      0      10.20.5.23:41533      10.20.1.53:53          users:((\"svc_update\",pid=4412))",
                "tcp   LISTEN 0      128    0.0.0.0:445           0.0.0.0:*              users:((\"System\",pid=4))"
            }) + "\n", "root", "adm", 644);
            fs.WriteFile(h + "10.20.5.23/ip_addr.txt", "2: eth0: <UP> mtu 1500\n    inet 10.20.5.23/24 brd 10.20.5.255 scope global eth0\n", "root", "adm", 644);
            fs.WriteFile(h + "10.20.9.2/sockets.txt", TextUtil.Join(new[]
            {
                "Netid State  Recv-Q Send-Q Local Address:Port    Peer Address:Port      Process",
                "tcp   ESTAB  0      0      10.20.9.2:53007       198.51.100.50:443      users:((\"nightly_backup\",pid=1180))",
                "tcp   LISTEN 0      128    0.0.0.0:22            0.0.0.0:*              users:((\"sshd\",pid=801))"
            }) + "\n", "root", "adm", 644);
            fs.WriteFile(h + "10.20.9.2/ip_addr.txt", "2: eth0: <UP> mtu 1500\n    inet 10.20.9.2/24 brd 10.20.9.255 scope global eth0\n", "root", "adm", 644);

            fs.WriteFile(ThreatCommands.IntelFile, TextUtil.Join(new[]
            {
                "indicator,type,verdict,notes",
                C2 + ",ip,malicious,Command-and-control and staging server for a data-theft toolkit",
                TunnelDomain + ",domain,malicious,Used for DNS tunnelling; subdomains carry encoded data",
                "198.51.100.50,ip,clean,Registered offsite-backup provider (known service)",
                "198.51.100.80,ip,clean,Registered monitoring provider (known service)"
            }) + "\n", "root", "root", 644);
            fs.WriteFile("/etc/passwd", "root:x:0:0:root:/root:/bin/bash\nanalyst:x:1001:1001:SOC Analyst:/home/analyst:/bin/nexussh\n", "root", "root", 644);
            return fs;
        }

        // ---------- objectives ----------

        private static bool IsC2Line(string text, long minLen, out NetworkCommands.Rec rec)
        {
            return NetworkCommands.TryParseRecord(text, out rec) && rec.Dst == C2 && rec.Len >= minLen;
        }

        public override List<Objective> BuildObjectives()
        {
            return new List<Objective>
            {
                new Objective { Id = "survey", Title = "Survey the capture and compare big talkers with known services",
                    Hint = "Run: pcap summary " + Capture + "  and  pcap flows " + Capture + "  then read " + NetworkCommands.KnownServices + ". Which large flows are documented?",
                    Check = s => s.HasEvent("pcap:summary") && s.HasEvent("pcap:flows") && s.HasEvent("read:" + NetworkCommands.KnownServices) },
                new Objective { Id = "beacons", Title = "Find regular beaconing and check the destination with threat intel",
                    Hint = "Run: pcap beacons " + Capture + "  Two destinations repeat on a timer; one is a documented monitoring service. Look up the other: intel <ip>",
                    Check = s => s.HasEvent("pcap:beacons") && s.HasEvent("intel:" + C2) },
                new Objective { Id = "first", Title = "Collect evidence of the first malicious connection (the start of the timeline)",
                    Hint = "List the traffic between the suspect host and the outside server: pcap list " + Capture + " --src " + InfectedHost + " --dst " + C2 + "   then: evidence add " + Capture + " \"01:03:12.*" + C2 + "\"  (adjust to the earliest line you find)",
                    Check = s => s.Evidence.Any(e => { NetworkCommands.Rec r; return IsC2Line(e.Text, 0, out r) && r.Time.TimeOfDay < new TimeSpan(1, 4, 0); }) },
                new Objective { Id = "dns", Title = "Collect evidence of DNS tunnelling",
                    Hint = "Long random subdomains of " + TunnelDomain + ": pcap list " + Capture + " --contains " + TunnelDomain + " --limit 5. Save a narrow slice: evidence add " + Capture + " \"2031-03-18 01:4.*" + TunnelDomain + "\"  (one command may save at most 60 lines).",
                    Check = s => s.Evidence.Count(e => e.Text.Contains("." + TunnelDomain)) >= 3 },
                new Objective { Id = "upload", Title = "Collect evidence of the data upload",
                    Hint = "Find big records to the outside server: pcap list " + Capture + " --dst " + C2 + " --min-len 1000000   then save them with evidence add.",
                    Check = s => s.Evidence.Any(e => { NetworkCommands.Rec r; return IsC2Line(e.Text, 5000000, out r); }) },
                new Objective { Id = "host", Title = "Identify the infected host and what is running on it",
                    Hint = "Check the sockets on the host talking to the server: ss --host " + InfectedHost + "  Which program owns the connection?",
                    Check = s => s.HasEvent("ss:" + InfectedHost) },
                new Objective { Id = "rule", Title = "Find the firewall rule that created the blind spot",
                    Hint = "Why was an unusual port allowed without logging? Read " + NetworkCommands.Firewall + " and save the culprit: evidence add " + NetworkCommands.Firewall + " \"FW-117\"",
                    Check = s => s.Evidence.Any(e => e.Text.StartsWith("FW-117")) },
                new Objective { Id = "contain", Title = "Contain it: isolate the host, block the server, close the rule",
                    Hint = "netctl isolate " + InfectedHost + "   netctl block " + C2 + "   netctl rule disable FW-117   - and do NOT touch the backup or monitoring services.",
                    Check = s => s.HasEvent("nisolate:" + InfectedHost) && s.HasEvent("block:" + C2) && s.HasEvent("rule-disable:" + BadRule) },
                new Objective { Id = "report", Title = "File your incident report",
                    Hint = "report --verdict <exfiltration|benign-backup|scan> --host <ip> --c2 <ip> --start <HH:MM> --rule <id> --action <action>",
                    Check = s => s.Result != null }
            };
        }

        // ---------- grading ----------

        private static bool Harmful(SimulationState s)
        {
            return KnownGoodIps.Any(ip => s.HasEvent("everblock:" + ip))
                || CriticalHosts.Any(h => s.HasEvent("evernisolate:" + h))
                || CriticalRules.Any(r => s.HasEvent("everrule:" + r));
        }

        public override MissionResult Grade(SimulationState s, ReportSubmission r)
        {
            var res = new MissionResult(); int score = 0;

            if (r.Verdict == "exfiltration") { score += 10; res.Feedback.Add("+ Verdict correct (10/10): beaconing, DNS tunnelling and a 48 MB upload to an unknown server is data theft."); }
            else if (r.Verdict == "benign-backup") res.Feedback.Add("- Verdict wrong (0/10): the backup is the biggest transfer but it is documented and legitimate. The theft was small, regular and unexpected.");
            else res.Feedback.Add("- Verdict wrong (0/10): this was not a scan; data left the network.");

            string host = r.Fields["host"];
            if (host == InfectedHost || host == "ws-ops-23") { score += 15; res.Feedback.Add("+ Infected host identified (15/15)."); }
            else res.Feedback.Add("- Host wrong (0/15): the source of the traffic was " + InfectedHost + " (WS-OPS-23).");

            if (r.Fields["c2"].Split(':')[0] == C2) { score += 15; res.Feedback.Add("+ Command-and-control server identified (15/15)."); }
            else res.Feedback.Add("- Server wrong (0/15): the outside server was " + C2 + ".");

            if (r.Fields["start"].StartsWith("01:03")) { score += 10; res.Feedback.Add("+ Timeline start correct (10/10): the first beacon was at 01:03:12."); }
            else res.Feedback.Add("- Timeline start wrong (0/10): the first malicious connection was at 01:03:12; beacons repeat every five minutes.");

            if (r.Fields["rule"] == BadRule) { score += 10; res.Feedback.Add("+ Blind-spot rule identified (10/10): FW-117 allowed port 8443 without logging."); }
            else res.Feedback.Add("- Rule wrong (0/10): the unlogged legacy rule was FW-117.");

            int act;
            switch (r.Action)
            {
                case "isolate-block-close-rule": act = 10; res.Feedback.Add("+ Response (10/10): isolate the host, block the server and close the rule that hid it."); break;
                case "isolate-and-block": act = 7; res.Feedback.Add("~ Response (7/10): good containment, but the legacy rule will let the next attacker in the same way."); break;
                case "block-c2-only": act = 4; res.Feedback.Add("~ Response (4/10): the infected host is still inside and can switch to another server."); break;
                case "monitor": act = 1; res.Feedback.Add("~ Response (1/10): monitoring alone lets the theft continue."); break;
                default: act = 0; res.Feedback.Add("- Response (0/10): data is still leaving the network."); break;
            }
            score += act;

            int cont = 0;
            if (s.HasEvent("nisolate:" + InfectedHost)) cont += 5;
            if (s.HasEvent("block:" + C2)) cont += 5;
            if (s.HasEvent("rule-disable:" + BadRule)) cont += 5;
            bool harm = Harmful(s);
            if (harm) cont = Math.Max(0, cont - 10);
            score += cont;
            res.Feedback.Add((cont == 15 ? "+" : "~") + " Containment (" + cont + "/15): host isolated, server blocked and rule closed count 5 each" +
                (harm ? "; you also disrupted a legitimate service (-10): the backup, monitoring, DNS or a core rule" : "") + ".");

            int ev = 0;
            if (s.Evidence.Any(e => { NetworkCommands.Rec rr; return IsC2Line(e.Text, 0, out rr) && rr.Time.TimeOfDay < new TimeSpan(1, 4, 0); })) ev += 5;
            if (s.Evidence.Count(e => e.Text.Contains("." + TunnelDomain)) >= 3) ev += 5;
            if (s.Evidence.Any(e => { NetworkCommands.Rec rr; return IsC2Line(e.Text, 5000000, out rr); })) ev += 5;
            score += ev;
            res.Feedback.Add((ev == 15 ? "+" : "~") + " Evidence quality (" + ev + "/15): the first beacon, the DNS tunnelling and the upload tell the whole story.");

            if (s.HintsUsed > 0) res.Feedback.Add("i Hints used: " + s.HintsUsed + ". Nothing wrong with that while learning.");
            res.Score = score;
            res.Rating = score >= 90 ? "Excellent" : score >= 70 ? "Satisfactory" : score >= 50 ? "Needs improvement" : "Unsatisfactory";
            res.Passed = r.Verdict == "exfiltration" && score >= 60;
            return res;
        }

        public override string[] DebriefLines
        {
            get
            {
                return new[]
                {
                    "You found it by the pattern, not the volume. And you closed the hole that hid it. Excellent, {player}. Score {score}.",
                    "Contained, and the story holds together. Review where you lost points. Score {score}.",
                    "Data is still at risk after that report. Score {score}. Go through the feedback and try again."
                };
            }
        }

        public override void ApplyStoryEffects(SimulationState s, ReportSubmission r, MissionResult res)
        {
            if (Harmful(s)) { s.Story.Set("broke_production"); s.Story.AddTrust("elias", -1); }
            if (res.Passed) s.Story.AddTrust("elias", 1);
            if (res.Score >= 90) s.Story.AddTrust("maya", 1);
            if (res.Passed && !Harmful(s)) s.Story.Set("clean_containment");
        }
    }
}
