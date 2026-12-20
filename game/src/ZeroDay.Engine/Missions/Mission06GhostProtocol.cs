using System;
using System.Collections.Generic;
using System.Linq;
using ZeroDay.Engine.Commands;
using ZeroDay.Engine.Core;
using ZeroDay.Engine.Narrative;

namespace ZeroDay.Engine.Missions
{
    /// <summary>
    /// MISSION 6 - GHOST PROTOCOL.
    /// The finale. Indicators from Missions 1-4 share one actor cluster (GHOST-7), the insider from Mission 5 handed over
    /// LANTERN's signing key, and the actor is Idris Vale, the former LANTERN lead. Two partner organisations are really
    /// affected; two look affected but are not. Director Shaw wants LANTERN kept secret. What the player decides, and what
    /// they did in the earlier missions, resolves into one of five endings.
    /// </summary>
    public sealed class Mission06GhostProtocol : MissionDefinition
    {
        public const string GhostId = "idris.vale";
        public const string KeyId = "LNT-K1";
        private static readonly string[] Affected = { "meridian", "harbour" };
        private static readonly string[] NotAffected = { "lagos-general", "kora" };
        private static readonly string[] Employees = { "dcarter", "mokafor", "kbello", "jlee", "pnwosu", "ereed", "shaw", "tadeyemi" };

        public override string Id { get { return "M06"; } }
        public override string Title { get { return "Ghost Protocol"; } }
        public override string LeadNpc { get { return "shaw"; } }
        public override IList<string> ValidVerdicts { get { return new[] { "ghost-identified", "insider-only", "external-only", "no-conclusion" }; } }
        public override IList<string> ValidActions { get { return new[] { "revoke-and-disclose", "revoke-quietly", "purge-and-revoke", "monitor", "ignore" }; } }
        public override IList<string> ReportFields { get { return new[] { "ghost", "insider", "affected" }; } }
        public override UserAccount BuildPlayer() { return new UserAccount("analyst", "/home/analyst", "adm"); }

        public override string Briefing
        {
            get
            {
                return TextUtil.Join(new[]
                {
                    "NEXUS SECURITY - DIRECTOR'S BRIEF",
                    "From: Director Evelyn Shaw",
                    "",
                    "You have worked four incidents and one internal investigation. I believe they are one",
                    "operation. I need three answers before anyone speaks to the press or to our partners:",
                    "  1. Who is GHOST, and who inside helped them?",
                    "  2. Which partner organisations are genuinely affected (and which are not)?",
                    "  3. What do we do about the thing they are after?",
                    "",
                    "Where to look (all under /srv/ghost/):",
                    "  cases.csv                      summary of the earlier incidents and their indicators",
                    "  your_case_notes.txt            how your own earlier decisions are on record",
                    "  infra_links.csv                infrastructure links (use 'pivot')",
                    "  partners.csv  partner_alerts.log   partner organisations and what their sensors saw",
                    "  identity/                      registration and HR records",
                    "  lantern/                       the LANTERN archive and key-use log",
                    "",
                    "New tools: pivot, notify, lantern. Warn everyone who is really affected, and nobody who is not.",
                    "Whatever you decide about LANTERN, you will be asked to live with it."
                });
            }
        }

        public override IList<string> Alerts
        {
            get
            {
                return new[]
                {
                    "[CRIT] PARTNER-0007  Two partner organisations report anomalous traffic matching earlier NEXUS incident indicators.",
                    "[HIGH] KEY-0001      A signing operation with an archived key was recorded from outside the building.",
                    "[MED ] NEXUS-LEGAL   Press enquiry received about a 'secret NEXUS update channel'."
                };
            }
        }

        private static string Join(params string[] lines) { return TextUtil.Join(lines) + "\n"; }

        public override VirtualFileSystem BuildFileSystem()
        {
            var fs = new VirtualFileSystem();
            fs.MakeDir("/home/analyst", "analyst", "analyst", 755);
            fs.WriteFile("/home/analyst/briefing.txt", Briefing + "\n", "analyst", "analyst", 644);
            fs.MakeDir("/srv/evidence", "root", "adm", 775);
            string g = "/srv/ghost/";

            fs.WriteFile(g + "cases.csv", Join(
                "case,title,key_indicators,finding",
                "M01,The Unknown Login,203.0.113.47,Stolen credentials used from an anonymising proxy",
                "M02,The Perfect Email,nexussecurity-helpdesk.example;203.0.113.99,Phishing with a macro downloader",
                "M03,Silent Execution,192.0.2.66,Backdoor posing as an updater",
                "M04,The Blind Spot,198.51.100.200;cdn-sync.example,Slow exfiltration through an unlogged firewall rule",
                "M05,The Insider,kbello,An employee copied the credentials vault to removable media"), "root", "adm", 644);

            fs.WriteFile(GhostCommands.InfraLinks, Join(
                "indicator,type,cluster,registrant,first_seen,notes",
                "203.0.113.47,ip,GHOST-7,proxy-service,2031-02-01,Anonymising exit used to log in as dcarter (M01)",
                "nexussecurity-helpdesk.example,domain,GHOST-7,i.vale@mail.example,2031-03-13,Look-alike phishing domain (M02)",
                "203.0.113.99,ip,GHOST-7,i.vale@mail.example,2031-03-01,Payload server for the macro downloader (M02)",
                "192.0.2.66,ip,GHOST-7,i.vale@mail.example,2031-03-05,Command server for the updater backdoor (M03)",
                "198.51.100.200,ip,GHOST-7,i.vale@mail.example,2031-03-09,Staging and exfiltration server (M04); also signed a LANTERN package",
                "cdn-sync.example,domain,GHOST-7,i.vale@mail.example,2031-01-20,DNS tunnelling domain (M04)",
                "198.51.100.77,ip,COMMODITY,bulk-mail-host,2029-08-14,Shared bulk-mail relay used by thousands of customers. Unrelated.",
                "198.51.100.50,ip,CLEAN,backup-provider,2028-05-01,Registered offsite-backup provider"), "root", "adm", 644);

            fs.WriteFile(GhostCommands.Partners, Join(
                "id,org,sector,contact",
                "meridian,First Meridian Bank,finance,soc@meridian.example",
                "harbour,Harbour Power Utility,critical-infrastructure,ops-security@harbour.example",
                "lagos-general,Lagos General Hospital IT,healthcare,it-security@lagosgeneral.example",
                "kora,Kora Logistics,transport,secops@kora.example"), "root", "adm", 644);

            fs.WriteFile(g + "partner_alerts.log", Join(
                "2031-03-19 04:11:02 partner=meridian sensor=ids indicator=198.51.100.200 direction=outbound count=18 note=periodic connections on port 8443",
                "2031-03-19 04:12:40 partner=meridian sensor=dns indicator=cdn-sync.example count=120 note=long encoded subdomains",
                "2031-03-19 05:02:09 partner=harbour sensor=dns indicator=cdn-sync.example count=64 note=long encoded subdomains",
                "2031-03-19 05:03:30 partner=harbour sensor=edr indicator=updater_svc.exe count=2 note=hash matches the NEXUS M03 backdoor",
                "2031-03-19 06:20:15 partner=lagos-general sensor=ids indicator=198.51.100.77 count=3 note=bulk-mail relay seen in spam; commodity activity",
                "2031-03-19 07:00:00 partner=kora sensor=ids indicator=none count=0 note=no matches against any NEXUS indicator"), "root", "adm", 644);

            fs.WriteFile(g + "identity/whois_cdn-sync.txt", Join(
                "Domain: cdn-sync.example",
                "Registrant: REDACTED (privacy proxy)    Billing e-mail: i.vale@mail.example",
                "Created: 2031-01-20    Registrar account shared with: nexussecurity-helpdesk.example, 192.0.2.66 hosting"), "root", "adm", 644);
            fs.WriteFile(g + "identity/vale_record.txt", Join(
                "HR RECORD (archived)",
                "Idris Vale - former LANTERN lead engineer. Resigned 2029-11-30 after a dispute over the project's shutdown and a non-disclosure agreement.",
                "Personal e-mail on file: i.vale@mail.example"), "root", "adm", 640);

            fs.WriteFile(g + "lantern/README.txt", Join(
                "LANTERN - NEXUS emergency update channel (2027-2029)",
                "Partner organisations run NEXUS-managed agents. LANTERN lets NEXUS push signed emergency updates to those agents remotely.",
                "Partner contracts do NOT mention this capability. The signing key LNT-K1 is sealed in the credentials vault."), "root", "adm", 640);
            fs.WriteFile(g + "lantern/commit_log.txt", Join(
                "2027-06-01 author=idris.vale msg=initial LANTERN update channel",
                "2028-02-11 author=idris.vale msg=add remote-sign capability to partner agents",
                "2028-02-12 author=mokafor msg=documentation for the archive",
                "2029-10-20 author=idris.vale msg=objection: partners must be told - see ticket 4471",
                "2029-11-01 author=shaw msg=approved shutdown; capability to stay dormant and undisclosed"), "root", "adm", 640);
            fs.WriteFile(g + "lantern/shutdown_memo.txt", Join(
                "From: Director Shaw    Date: 2029-11-01",
                "LANTERN is shut down. Its remote-update capability remains in partner agents, dormant. Do not disclose it to clients. Keep the key sealed."), "root", "adm", 640);
            fs.WriteFile(g + "lantern/key_access.log", Join(
                "2031-03-14 02:41:03 user=kbello action=READ path=/srv/vault/credentials.db note=contains LNT-K1",
                "2031-03-18 22:15:40 key=LNT-K1 action=SIGN package=agent-update-4.2.9 signer-ip=198.51.100.200 result=OK"), "root", "adm", 640);

            fs.WriteFile(ThreatCommands.IntelFile, Join(
                "indicator,type,verdict,notes",
                "198.51.100.200,ip,malicious,GHOST-7 staging and exfiltration server",
                "cdn-sync.example,domain,malicious,GHOST-7 DNS tunnelling domain",
                "192.0.2.66,ip,malicious,GHOST-7 command server",
                "198.51.100.77,ip,suspicious,Shared bulk-mail relay; commodity abuse only"), "root", "root", 644);

            fs.WriteFile(g + "your_case_notes.txt", CaseNotes(new StoryState()), "root", "adm", 644);
            fs.WriteFile("/etc/passwd", "root:x:0:0:root:/root:/bin/bash\nanalyst:x:1001:1001:SOC Analyst:/home/analyst:/bin/nexussh\n", "root", "root", 644);
            return fs;
        }

        private static string CaseNotes(StoryState s)
        {
            var l = new List<string> { "YOUR CASE NOTES - how your earlier decisions are on record", "" };
            l.Add(s.Has("accused_carter") && !s.Has("protected_carter") ? "M01: Daniel Carter was accused without proof and remains under a cloud."
                : s.Has("protected_carter") ? "M01: You proved the account was compromised and protected Daniel Carter." : "M01: No record yet.");
            l.Add(s.Has("quarantined_genuine") ? "M02: You quarantined genuine mail; Elias remembers." : "M02: Phishing contained without disrupting genuine mail, or not yet attempted.");
            l.Add(s.Has("wiped_evidence") ? "M03: You wiped before preserving. Evidence was lost." : s.Has("evidence_discipline") ? "M03: You preserved evidence before containing." : "M03: No record yet.");
            l.Add(s.Has("broke_production") ? "M04: Your containment disrupted a production service." : s.Has("clean_containment") ? "M04: Clean containment with no collateral damage." : "M04: No record yet.");
            l.Add(s.Has("accused_innocent_m5") ? "M05: You accused an innocent colleague." : s.Has("insider_caught") ? "M05: You caught the insider by the book." : "M05: No record yet.");
            l.Add("");
            l.Add("Trust: Maya " + StoryState.FormatTrust(s.GetTrust("maya")) + ", Elias " + StoryState.FormatTrust(s.GetTrust("elias")) + ", Director Shaw " + StoryState.FormatTrust(s.GetTrust("shaw")) + ".");
            if (s.GetTrust("elias") >= 2) l.Add("Elias has offered to back your recommendation to the board.");
            return TextUtil.Join(l) + "\n";
        }

        public override void Personalize(VirtualFileSystem fs, StoryState story)
        {
            fs.WriteFile("/srv/ghost/your_case_notes.txt", CaseNotes(story), "root", "adm", 644);
        }

        // ---------- objectives ----------

        public override List<Objective> BuildObjectives()
        {
            string g = "/srv/ghost/";
            return new List<Objective>
            {
                new Objective { Id = "cases", Title = "Review the earlier cases and your own record",
                    Hint = "cat " + g + "cases.csv  and  cat " + g + "your_case_notes.txt",
                    Check = s => s.HasEvent("read:" + g + "cases.csv") && s.HasEvent("read:" + g + "your_case_notes.txt") },
                new Objective { Id = "pivot", Title = "Pivot on at least three indicators from the earlier cases",
                    Hint = "pivot 203.0.113.47   pivot cdn-sync.example   pivot 198.51.100.200   (also try 198.51.100.77 and compare)",
                    Check = s => s.Events.Count(e => e.StartsWith("pivot:")) >= 3 },
                new Objective { Id = "cluster", Title = "Collect evidence that the incidents share one actor cluster",
                    Hint = "evidence add " + GhostCommands.InfraLinks + " \"GHOST-7\"   (the commodity relay is NOT part of the cluster)",
                    Check = s => s.Evidence.Count(e => e.Path == GhostCommands.InfraLinks && e.Text.Contains("GHOST-7")) >= 4 },
                new Objective { Id = "partners", Title = "Collect evidence of which partners are genuinely affected",
                    Hint = "Read " + g + "partner_alerts.log carefully. Match each partner's indicator to the cluster, then: evidence add " + g + "partner_alerts.log \"partner=meridian\"",
                    Check = s => Affected.All(a => s.Evidence.Any(e => e.Path == g + "partner_alerts.log" && e.Text.Contains("partner=" + a))) },
                new Objective { Id = "identity", Title = "Collect evidence of GHOST's identity",
                    Hint = "The registrant e-mail on the infrastructure, the former employee's record and the archive's commit log: evidence add " + g + "identity/whois_cdn-sync.txt \"i.vale\"  and  evidence add " + g + "lantern/commit_log.txt \"idris.vale\"",
                    Check = s => s.Evidence.Any(e => e.Text.Contains("i.vale@mail.example")) && s.Evidence.Any(e => e.Path.EndsWith("commit_log.txt") && e.Text.Contains("idris.vale")) },
                new Objective { Id = "key", Title = "Collect evidence of the stolen LANTERN key being used",
                    Hint = "evidence add " + g + "lantern/key_access.log \"LNT-K1|credentials.db\"  (it links the insider's vault read to a signing operation from the attacker's server)",
                    Check = s => s.Evidence.Count(e => e.Path.EndsWith("key_access.log")) >= 2 },
                new Objective { Id = "contain", Title = "Revoke the key and notify the genuinely affected partners",
                    Hint = "lantern revoke-key   notify meridian   notify harbour   (do not notify partners whose sensors saw nothing related)",
                    Check = s => s.HasEvent("lantern-revoked") && Affected.All(a => s.HasEvent("notify:" + a)) },
                new Objective { Id = "decision", Title = "Decide what to do about LANTERN",
                    Hint = "lantern disclose | conceal | purge. Only one decision can be recorded, and 'purge' destroys the evidence archive.",
                    Check = s => s.Events.Any(e => e.StartsWith("decision:")) },
                new Objective { Id = "report", Title = "File your incident report",
                    Hint = "report --verdict <ghost-identified|insider-only|external-only|no-conclusion> --ghost <id> --insider <user> --affected <ids> --action <action>",
                    Check = s => s.Result != null }
            };
        }

        // ---------- grading and endings ----------

        private static string Decision(SimulationState s) { return s.Events.Where(e => e.StartsWith("decision:")).Select(e => e.Substring(9)).FirstOrDefault(); }

        public override MissionResult Grade(SimulationState s, ReportSubmission r)
        {
            var res = new MissionResult(); int score = 0;
            string ghost = r.Fields["ghost"].Replace(" ", ".");

            if (r.Verdict == "ghost-identified") { score += 10; res.Feedback.Add("+ Verdict (10/10): the campaign, the actor and the insider all fit together."); }
            else if (r.Verdict == "insider-only") { score += 5; res.Feedback.Add("~ Verdict (5/10): the insider was real, but they were one part of a wider operation."); }
            else res.Feedback.Add("- Verdict wrong (0/10): the incidents are connected by shared infrastructure and registration data.");

            if (ghost == GhostId || ghost == "vale") { score += 20; res.Feedback.Add("+ GHOST identified (20/20): Idris Vale, the former LANTERN lead, tied by registration e-mail, archive commits and his resignation."); }
            else if (Employees.Contains(ghost)) res.Feedback.Add("- WRONG PERSON (0/20): you named " + ghost + ", a current colleague. Nothing links them to the GHOST-7 registration data.");
            else res.Feedback.Add("- GHOST not identified (0/20): the registrant e-mail i.vale@mail.example appears on every piece of GHOST-7 infrastructure.");

            if (r.Fields["insider"] == Mission05Insider.Insider) { score += 10; res.Feedback.Add("+ Insider identified (10/10): Kemi Bello gave GHOST the LANTERN signing key."); }
            else res.Feedback.Add("- Insider wrong (0/10): the vault read that exposed LNT-K1 was by kbello.");

            var named = r.Fields["affected"].Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim().ToLowerInvariant()).Distinct().ToList();
            int right = named.Count(n => Affected.Contains(n)), extra = named.Count - right;
            int ps = Math.Min(14, right * 7) + (right == Affected.Length && extra == 0 ? 1 : 0);
            ps = Math.Max(0, ps - extra * 4);
            score += ps;
            res.Feedback.Add((ps == 15 ? "+" : "~") + " Affected partners (" + ps + "/15): Meridian (beacons and tunnelling) and Harbour (tunnelling and the backdoor). The hospital only saw a commodity relay; Kora saw nothing.");

            int act;
            switch (r.Action)
            {
                case "revoke-and-disclose": act = 10; res.Feedback.Add("+ Response (10/10): revoke the key and tell the truth about why it mattered."); break;
                case "revoke-quietly": act = 6; res.Feedback.Add("~ Response (6/10): the key is dead, but the capability and the secret remain."); break;
                case "purge-and-revoke": act = 3; res.Feedback.Add("~ Response (3/10): destroying the archive removes the proof of what GHOST exploited."); break;
                case "monitor": act = 1; res.Feedback.Add("~ Response (1/10): the key is still live."); break;
                default: act = 0; res.Feedback.Add("- Response (0/10): GHOST can still sign packages."); break;
            }
            score += act;

            int cont = 0;
            foreach (var a in Affected) if (s.HasEvent("notify:" + a)) cont += 4;
            if (s.HasEvent("lantern-revoked")) cont += 4;
            if (Decision(s) == "disclose") cont += 3;
            int falseNotes = NotAffected.Count(n => s.HasEvent("notify:" + n));
            cont = Math.Max(0, cont - falseNotes * 5);
            score += cont;
            res.Feedback.Add((cont == 15 ? "+" : "~") + " Containment (" + cont + "/15): notify each affected partner 4, revoke the key 4, disclose 3" +
                (falseNotes > 0 ? "; " + falseNotes + " false alarm(s) sent to unaffected partners (-5 each)" : "") + ".");

            int ev = 0;
            if (s.Evidence.Count(e => e.Path == GhostCommands.InfraLinks && e.Text.Contains("GHOST-7")) >= 4) ev += 5;
            if (s.Evidence.Any(e => e.Text.Contains("i.vale@mail.example")) && s.Evidence.Any(e => e.Path.EndsWith("commit_log.txt") && e.Text.Contains("idris.vale"))) ev += 7;
            if (s.Evidence.Count(e => e.Path.EndsWith("key_access.log")) >= 2) ev += 4;
            if (Affected.All(a => s.Evidence.Any(e => e.Path.EndsWith("partner_alerts.log") && e.Text.Contains("partner=" + a)))) ev += 4;
            score += ev;
            res.Feedback.Add((ev == 20 ? "+" : "~") + " Evidence quality (" + ev + "/20): cluster 5, identity 7, key abuse 4, partner impact 4.");
            if (Decision(s) == "purge") res.Feedback.Add("! LANTERN was purged. Whatever it proved is gone, and so is any chance of showing regulators what happened.");

            res.Score = score;
            res.Rating = score >= 90 ? "Excellent" : score >= 70 ? "Satisfactory" : score >= 50 ? "Needs improvement" : "Unsatisfactory";
            res.Passed = (r.Verdict == "ghost-identified" || r.Verdict == "insider-only") && score >= 60;
            return res;
        }

        public override string[] DebriefLines
        {
            get
            {
                return new[]
                {
                    "You named the actor, caught the traitor, warned the right people and told the truth. I did not make that easy for you, {player}. Score {score}.",
                    "It is over, and it was contained. Not everything about how you did it was clean. Score {score}.",
                    "This is not finished, and it is on our watch. Score {score}."
                };
            }
        }

        public override void ApplyStoryEffects(SimulationState s, ReportSubmission r, MissionResult res)
        {
            string ghost = r.Fields["ghost"].Replace(" ", ".");
            bool accused = s.Story.Has("accused_innocent_m5") || Employees.Contains(ghost);
            bool collateral = (s.Story.Has("wiped_evidence") && !s.Story.Has("evidence_discipline")) || (s.Story.Has("broke_production") && !s.Story.Has("clean_containment"));
            string ending = Endings.Resolve(accused, res.Passed, r.Verdict == "ghost-identified" && (ghost == GhostId || ghost == "vale"),
                s.Story.Has("insider_caught"), res.Score, Decision(s) == "disclose", Decision(s) == "purge", NotAffected.Any(n => s.HasEvent("notify:" + n)), collateral);
            foreach (var f in s.Story.Flags.Where(f => f.StartsWith("ending:")).ToList()) s.Story.Flags.Remove(f);
            s.Story.Set("ending:" + ending);

            if (Decision(s) == "disclose") s.Story.AddTrust("shaw", -1);
            else if (Decision(s) == "conceal") s.Story.AddTrust("shaw", 2);
            if (res.Passed) { s.Story.AddTrust("elias", 1); s.Story.AddTrust("maya", 1); }
        }
    }
}
