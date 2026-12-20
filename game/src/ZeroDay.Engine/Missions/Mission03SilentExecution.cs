using System;
using System.Collections.Generic;
using System.Linq;
using ZeroDay.Engine.Commands;
using ZeroDay.Engine.Core;

namespace ZeroDay.Engine.Missions
{
    /// <summary>
    /// MISSION 3 - SILENT EXECUTION.
    /// A disguised program ("updater_svc.exe") runs on a finance PC and has spread to a file server.
    /// A third PC has a legitimate vendor file with the SAME NAME but a different hash: hunting by name
    /// gives a false positive, hunting by hash is correct. The player must scope the infection, preserve
    /// evidence, isolate only the affected machines and name the command-and-control address.
    /// Fictional hosts; 192.0.2.0/24 is a documentation-only range.
    /// </summary>
    public sealed class Mission03SilentExecution : MissionDefinition
    {
        public static readonly string MalwareHash = TextUtil.Sha256Hex("updater_svc.exe malicious sample (simulated)");
        private static readonly string VendorHash = TextUtil.Sha256Hex("updater_svc.exe vendor build 4.2 (simulated)");
        public const string C2 = "192.0.2.66";
        private static readonly string[] Infected = { "desktop-fn01", "srv-file02" };
        private static readonly string[] Clean = { "desktop-hr02", "desktop-dv03" };

        public override string Id { get { return "M03"; } }
        public override string Title { get { return "Silent Execution"; } }
        public override IList<string> ValidVerdicts { get { return new[] { "malware", "false-positive", "policy-violation" }; } }
        public override IList<string> ValidActions { get { return new[] { "isolate-preserve-block", "isolate-only", "block-c2-only", "reimage-immediately", "ignore" }; } }
        public override string[] DebriefLines
        {
            get
            {
                return new[]
                {
                    "Hash hunting, evidence preserved, only the right machines isolated. Impressive, {player}. Score {score}.",
                    "Contained. Review where you lost points. Score {score}.",
                    "We lost ground there. Score {score}. Go through the feedback and try again."
                };
            }
        }

        public override void ApplyStoryEffects(SimulationState s, ReportSubmission r, MissionResult res)
        {
            if (r.Action == "reimage-immediately") { s.Story.Set("wiped_evidence"); s.Story.AddTrust("maya", -1); s.Story.AddTrust("elias", -1); }
            if (Clean.Any(h => s.HasEvent("everisolated:" + h.ToUpperInvariant()))) s.Story.AddTrust("elias", -1);
            if (res.Passed) s.Story.AddTrust("maya", 1);
            if (res.Score >= 90) s.Story.AddTrust("elias", 1);
            if (res.Passed && Infected.All(h => s.HasEvent("preserve:" + h.ToUpperInvariant())) && r.Action != "reimage-immediately") s.Story.Set("evidence_discipline");
        }

        public override IList<string> ReportFields { get { return new[] { "hosts", "hash", "c2" }; } }
        public override UserAccount BuildPlayer() { return new UserAccount("analyst", "/home/analyst", "adm"); }

        public override string Briefing
        {
            get
            {
                return TextUtil.Join(new[]
                {
                    "NEXUS SECURITY - ASSIGNMENT BRIEF",
                    "From: Maya Okafor, Senior Security Analyst",
                    "",
                    "EDR flagged an unsigned program running from a strange folder on a finance PC.",
                    "Find out whether it is malware, how far it has spread, and contain it - but",
                    "remember: evidence first, and do not take healthy machines offline.",
                    "",
                    "Where to look (monitored hosts are listed in /srv/edr/hosts.csv):",
                    "  /srv/edr/hosts/<HOST>/processes.txt   process list (use the 'ps' tool)",
                    "  /srv/edr/hosts/<HOST>/files.txt       file hashes: sha256, size, signature, path",
                    "  /srv/edr/hosts/<HOST>/telemetry.log   EDR event stream",
                    "",
                    "Tips: wildcards work across folders, e.g.  grep <text> /srv/edr/hosts/*/files.txt",
                    "New tools: ps, edr. Use 'help ps' and 'help edr'. File your findings with 'report'."
                });
            }
        }

        public override IList<string> Alerts
        {
            get
            {
                return new[]
                {
                    "[HIGH] EDR-3301  Unsigned process 'updater_svc.exe' running from C:\\ProgramData on DESKTOP-FN01.",
                    "[MED ] EDR-3302  Repeated outbound connections to a rare external address from DESKTOP-FN01.",
                    "[MED ] EDR-3305  Remote service installation on SRV-FILE02 shortly after a network logon."
                };
            }
        }

        private static string ProcLine(int pid, int ppid, string user, string start, string cmd)
        {
            return pid.ToString().PadRight(6) + ppid.ToString().PadRight(6) + user.PadRight(10) + start.PadRight(10) + cmd;
        }

        private static List<string> BaseProcs(string user)
        {
            return new List<string>
            {
                "PID   PPID  USER      START     COMMAND",
                ProcLine(4, 0, "SYSTEM", "08:00:01", "System"),
                ProcLine(620, 4, "SYSTEM", "08:00:09", "wininit.exe"),
                ProcLine(688, 620, "SYSTEM", "08:00:10", "services.exe"),
                ProcLine(1124, 688, "SYSTEM", "08:00:14", "svchost.exe -k netsvcs"),
                ProcLine(2210, 2188, user, "08:41:02", "explorer.exe")
            };
        }

        private static void Host(VirtualFileSystem fs, string name, IEnumerable<string> procs, IEnumerable<string> files, IEnumerable<string> telemetry)
        {
            string d = EndpointCommands.HostsDir + name + "/";
            fs.WriteFile(d + "processes.txt", TextUtil.Join(procs) + "\n", "root", "adm", 640);
            fs.WriteFile(d + "files.txt", TextUtil.Join(files) + "\n", "root", "adm", 640);
            fs.WriteFile(d + "telemetry.log", TextUtil.Join(telemetry) + "\n", "root", "adm", 640);
        }

        private static string F(string hash, int size, string sig, string path)
        {
            return hash + "  " + size.ToString().PadLeft(7) + "  " + sig.PadRight(8) + " " + path;
        }

        public override VirtualFileSystem BuildFileSystem()
        {
            var fs = new VirtualFileSystem();
            fs.MakeDir("/home/analyst", "analyst", "analyst", 755);
            fs.WriteFile("/home/analyst/briefing.txt", Briefing + "\n", "analyst", "analyst", 644);
            fs.MakeDir(EndpointCommands.EvidenceDir, "root", "adm", 775);

            fs.WriteFile(EndpointCommands.HostsFile, TextUtil.Join(new[]
            {
                "host,owner,role",
                "DESKTOP-FN01,cokafor,finance-pc",
                "SRV-FILE02,svc,file-server",
                "DESKTOP-HR02,hrodrig,hr-pc",
                "DESKTOP-DV03,devteam,dev-pc"
            }) + "\n", "root", "adm", 644);

            string sys = TextUtil.Sha256Hex("explorer.exe (simulated)");
            string office = TextUtil.Sha256Hex("outlook.exe (simulated)");

            // --- infected finance PC ---
            var fn = BaseProcs("cokafor");
            fn.Add(ProcLine(3340, 2210, "cokafor", "09:05:17", "outlook.exe"));
            fn.Add(ProcLine(5120, 2210, "cokafor", "11:02:14", "invoice_viewer.exe"));
            fn.Add(ProcLine(5188, 5120, "cokafor", "11:02:19", "powershell.exe -enc JABzAD0ATgBlAHcALQBPAGIAagBl..."));
            fn.Add(ProcLine(5410, 688, "SYSTEM", "11:02:27", "C:\\ProgramData\\Intel\\updater_svc.exe"));
            Host(fs, "DESKTOP-FN01", fn,
                new[]
                {
                    F(sys, 4668416, "signed", "C:\\Windows\\explorer.exe"),
                    F(office, 41238016, "signed", "C:\\Program Files\\Office\\outlook.exe"),
                    F(TextUtil.Sha256Hex("invoice_viewer.exe (simulated)"), 902144, "unsigned", "C:\\Users\\cokafor\\Downloads\\invoice_viewer.exe"),
                    F(MalwareHash, 184320, "unsigned", "C:\\ProgramData\\Intel\\updater_svc.exe")
                },
                new[]
                {
                    "2031-03-17 11:02:14 event=process_start proc=invoice_viewer.exe parent=explorer.exe path=C:\\Users\\cokafor\\Downloads\\invoice_viewer.exe",
                    "2031-03-17 11:02:19 event=process_start proc=powershell.exe parent=invoice_viewer.exe flags=encoded_command",
                    "2031-03-17 11:02:26 event=file_create path=C:\\ProgramData\\Intel\\updater_svc.exe sha256=" + MalwareHash,
                    "2031-03-17 11:02:27 event=service_install name=IntelUpdaterSvc path=C:\\ProgramData\\Intel\\updater_svc.exe",
                    "2031-03-17 11:02:31 event=network_connect proc=updater_svc.exe dest=" + C2 + ":443 bytes_out=1204",
                    "2031-03-17 11:03:31 event=network_connect proc=updater_svc.exe dest=" + C2 + ":443 bytes_out=1198",
                    "2031-03-17 11:04:31 event=network_connect proc=updater_svc.exe dest=" + C2 + ":443 bytes_out=1210",
                    "2031-03-17 11:05:31 event=network_connect proc=updater_svc.exe dest=" + C2 + ":443 bytes_out=1201",
                    "2031-03-17 11:20:05 event=network_connect proc=updater_svc.exe dest=SRV-FILE02:445 note=smb_admin_share"
                });

            // --- infected file server (lateral movement) ---
            var fl = BaseProcs("svc");
            fl.Add(ProcLine(2980, 688, "SYSTEM", "11:21:45", "C:\\ProgramData\\Intel\\updater_svc.exe"));
            Host(fs, "SRV-FILE02", fl,
                new[]
                {
                    F(sys, 4668416, "signed", "C:\\Windows\\explorer.exe"),
                    F(MalwareHash, 184320, "unsigned", "C:\\ProgramData\\Intel\\updater_svc.exe")
                },
                new[]
                {
                    "2031-03-17 11:21:40 event=logon type=network user=cokafor src=DESKTOP-FN01",
                    "2031-03-17 11:21:44 event=file_create path=C:\\ProgramData\\Intel\\updater_svc.exe sha256=" + MalwareHash,
                    "2031-03-17 11:21:45 event=service_install name=IntelUpdaterSvc path=C:\\ProgramData\\Intel\\updater_svc.exe",
                    "2031-03-17 11:22:50 event=network_connect proc=updater_svc.exe dest=" + C2 + ":443 bytes_out=1190"
                });

            // --- decoy: same file NAME, different (legitimate, signed) hash ---
            var hr = BaseProcs("hrodrig");
            hr.Add(ProcLine(4102, 688, "SYSTEM", "08:45:00", "C:\\Program Files\\VendorSoft\\updater_svc.exe"));
            Host(fs, "DESKTOP-HR02", hr,
                new[]
                {
                    F(sys, 4668416, "signed", "C:\\Windows\\explorer.exe"),
                    F(VendorHash, 220160, "signed", "C:\\Program Files\\VendorSoft\\updater_svc.exe")
                },
                new[]
                {
                    "2031-03-17 08:45:00 event=process_start proc=updater_svc.exe parent=services.exe path=C:\\Program Files\\VendorSoft\\updater_svc.exe",
                    "2031-03-17 08:45:03 event=network_connect proc=updater_svc.exe dest=updates.vendorsoft.example:443 bytes_out=512"
                });

            // --- clean ---
            Host(fs, "DESKTOP-DV03", BaseProcs("devteam"),
                new[] { F(sys, 4668416, "signed", "C:\\Windows\\explorer.exe") },
                new[] { "2031-03-17 09:10:11 event=process_start proc=code.exe parent=explorer.exe path=C:\\Program Files\\Editor\\code.exe" });

            fs.WriteFile(ThreatCommands.IntelFile, TextUtil.Join(new[]
            {
                "indicator,type,verdict,notes",
                MalwareHash + ",sha256,malicious,Backdoor masquerading as an updater; installs a service and beacons to its controller",
                VendorHash + ",sha256,clean,Legitimate VendorSoft updater (signed)",
                C2 + ",ip,malicious,Command-and-control server for the updater_svc backdoor"
            }) + "\n", "root", "root", 644);
            fs.WriteFile("/etc/passwd", "root:x:0:0:root:/root:/bin/bash\nanalyst:x:1001:1001:SOC Analyst:/home/analyst:/bin/nexussh\n", "root", "root", 644);
            return fs;
        }

        public override List<Objective> BuildObjectives()
        {
            string dir = EndpointCommands.HostsDir;
            return new List<Objective>
            {
                new Objective { Id = "survey", Title = "Survey the monitored hosts",
                    Hint = "Run: edr hosts", Check = s => s.HasEvent("read:" + EndpointCommands.HostsFile) },
                new Objective { Id = "process", Title = "Inspect the alerting host's processes as a tree",
                    Hint = "Run: ps --host DESKTOP-FN01 --tree  and see who launched what. A document viewer starting PowerShell is a bad sign.",
                    Check = s => s.HasEvent("ps:DESKTOP-FN01") },
                new Objective { Id = "hash", Title = "Fingerprint the suspicious file and confirm it with threat intel",
                    Hint = "Find the hash: grep updater_svc " + dir + "DESKTOP-FN01/files.txt   then look it up: intel <hash>",
                    Check = s => s.HasEvent("intel:" + MalwareHash) },
                new Objective { Id = "scope", Title = "Collect evidence of the malicious hash on BOTH affected hosts",
                    Hint = "Search every host at once: grep <hash> " + dir + "*/files.txt   (hunt by HASH, not by file name - names can be shared by harmless files). Then: evidence add <file> <hash>",
                    Check = s => Infected.All(h => s.Evidence.Any(e => e.Path.ToLowerInvariant().Contains("/" + h + "/") && e.Text.Contains(MalwareHash))) },
                new Objective { Id = "c2", Title = "Collect evidence of the command-and-control connection",
                    Hint = "Look in a telemetry.log for network_connect events to the same rare external address, then: evidence add <file> \"dest=<ip>\"",
                    Check = s => s.Evidence.Any(e => e.Path.EndsWith("telemetry.log") && e.Text.Contains(C2)) },
                new Objective { Id = "contain", Title = "Preserve evidence, then isolate every infected host",
                    Hint = "For each infected host: edr preserve <host>  then  edr isolate <host>. Do not isolate healthy machines.",
                    Check = s => Infected.All(h => s.HasEvent("preserve:" + h.ToUpperInvariant()) && s.HasEvent("isolate:" + h.ToUpperInvariant())) },
                new Objective { Id = "report", Title = "File your incident report",
                    Hint = "report --verdict <malware|false-positive|policy-violation> --hosts <h1,h2> --hash <sha256> --c2 <ip> --action <action>",
                    Check = s => s.Result != null }
            };
        }

        public override MissionResult Grade(SimulationState s, ReportSubmission r)
        {
            var res = new MissionResult(); int score = 0;

            if (r.Verdict == "malware") { score += 15; res.Feedback.Add("+ Verdict correct (15/15): unsigned backdoor, launched by a document viewer, beaconing to a known-bad address."); }
            else res.Feedback.Add("- Verdict wrong (0/15): this is confirmed malware, not a false positive or a policy issue.");

            var named = r.Fields["hosts"].Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim().ToLowerInvariant()).Distinct().ToList();
            int correct = named.Count(h => Infected.Contains(h)), extra = named.Count - correct;
            int hs = Math.Min(20, correct * 10);
            if (correct == Infected.Length && extra == 0) hs += 5;
            hs = Math.Max(0, hs - extra * 5);
            score += hs;
            res.Feedback.Add((hs == 25 ? "+" : "~") + " Affected hosts (" + hs + "/25): desktop-fn01 and srv-file02 are infected. desktop-hr02 has a file with the same NAME but a different, vendor-signed hash.");

            if (r.Fields["hash"] == MalwareHash) { score += 10; res.Feedback.Add("+ Malware hash identified (10/10)."); }
            else res.Feedback.Add("- Hash wrong (0/10): the malicious file's SHA-256 is " + MalwareHash + ".");

            if (r.Fields["c2"].Split(':')[0] == C2) { score += 10; res.Feedback.Add("+ Command-and-control address identified (10/10)."); }
            else res.Feedback.Add("- C2 address wrong (0/10): the beacons go to " + C2 + ".");

            int act;
            switch (r.Action)
            {
                case "isolate-preserve-block": act = 10; res.Feedback.Add("+ Response (10/10): isolate, preserve and block the controller is the standard containment sequence."); break;
                case "isolate-only": act = 6; res.Feedback.Add("~ Response (6/10): the attacker's address is still reachable from other machines; also block it."); break;
                case "block-c2-only": act = 4; res.Feedback.Add("~ Response (4/10): the malware stays installed and can spread; isolate the hosts too."); break;
                case "reimage-immediately": act = 3; res.Feedback.Add("~ Response (3/10): wiping machines destroys the evidence needed to learn how it got in. Preserve first."); break;
                default: act = 0; res.Feedback.Add("- Response (0/10): leaving it running lets the attacker keep working."); break;
            }
            score += act;

            int isolated = Infected.Count(h => s.HasEvent("isolate:" + h.ToUpperInvariant()));
            int cont = isolated == Infected.Length ? 15 : isolated == 1 ? 8 : 0;
            int falseHits = Clean.Count(h => s.HasEvent("everisolated:" + h.ToUpperInvariant()));
            if (falseHits > 0) cont = Math.Max(0, cont - 10);
            score += cont;
            res.Feedback.Add((cont == 15 ? "+" : "~") + " Containment (" + cont + "/15): " + isolated + " of " + Infected.Length + " infected hosts isolated" +
                (falseHits > 0 ? "; you also isolated " + falseHits + " healthy machine(s) (-10) - that cuts off real work." : "."));

            int kept = Infected.Count(h => s.HasEvent("preserve:" + h.ToUpperInvariant()));
            int pres = kept == Infected.Length ? 5 : kept == 1 ? 2 : 0;
            score += pres;
            res.Feedback.Add((pres == 5 ? "+" : "~") + " Evidence preserved (" + pres + "/5): " + kept + " of " + Infected.Length + " forensic snapshots taken.");

            int ev = 0;
            if (s.Evidence.Any(e => e.Text.Contains(MalwareHash))) ev += 5;
            if (s.Evidence.Any(e => e.Text.Contains(C2))) ev += 5;
            score += ev;
            res.Feedback.Add((ev == 10 ? "+" : "~") + " Evidence quality (" + ev + "/10): save the malicious hash and the beacon to the controller.");

            if (s.HintsUsed > 0) res.Feedback.Add("i Hints used: " + s.HintsUsed + ". Nothing wrong with that while learning.");
            res.Score = score;
            res.Rating = score >= 90 ? "Excellent" : score >= 70 ? "Satisfactory" : score >= 50 ? "Needs improvement" : "Unsatisfactory";
            res.Passed = r.Verdict == "malware" && score >= 60;
            return res;
        }
    }
}
