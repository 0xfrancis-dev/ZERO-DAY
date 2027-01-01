using System;
using System.Collections.Generic;
using System.Linq;
using ZeroDay.Engine.Commands;
using ZeroDay.Engine.Core;
using ZeroDay.Engine.Narrative;

namespace ZeroDay.Engine.Missions
{
    /// <summary>
    /// MISSION 5 - THE INSIDER.
    /// Someone inside NEXUS helped the attacker. Three people look suspicious on the surface: Daniel Carter (his credentials
    /// were used in Mission 1), Maya Okafor (guards the secret LANTERN archive) and Kemi Bello (the quiet one who reported the
    /// phishing email). The records clear Carter and Okafor and convict Bello, but only if the timestamps are correlated.
    /// A wrong accusation ends careers and feeds the FALSE ACCUSATION ending. All people and data are fictional.
    /// </summary>
    public sealed class Mission05Insider : MissionDefinition
    {
        public const string Insider = "kbello";
        private static readonly string[] Innocent = { "dcarter", "mokafor" };
        private static readonly string[] Staff = { "dcarter", "mokafor", "kbello", "jlee", "pnwosu", "ereed" };

        public override string Id { get { return "M05"; } }
        public override string Title { get { return "The Insider"; } }
        public override string LeadNpc { get { return "elias"; } }
        public override IList<string> ValidVerdicts { get { return new[] { "insider", "external-only", "inconclusive" }; } }
        public override IList<string> ValidActions { get { return new[] { "suspend-and-refer", "confront-directly", "disable-account-only", "monitor-covertly", "ignore" }; } }
        public override IList<string> ReportFields { get { return new[] { "suspect", "cleared", "asset" }; } }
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
                    "Too much about our attackers' timing and our own credentials points one way:",
                    "someone inside helped them. I need a name, backed by records. Not a hunch, not a",
                    "grudge, not 'he always seemed odd'. If you are wrong, you end a career and the real",
                    "culprit keeps working. If you are right, you must still do it by the book.",
                    "",
                    "Where to look (all under /srv/insider/):",
                    "  people.csv  permissions.csv     who exists and what each person is AUTHORISED to reach",
                    "  access_audit.log                file access (who touched what)",
                    "  group_changes.log               changes to access groups",
                    "  sessions.log                    logins, from which machine",
                    "  badge_log.txt                   building access, including the side door",
                    "  statements.txt  hr_notes.txt    interviews and HR notes (treat HR notes with care)",
                    "",
                    "New tools: timeline (merge logs by time), iam (suspend / revoke / preserve). Use 'help timeline'.",
                    "Correlate before you conclude. Report with: suspect, the people you have cleared, and the asset taken."
                });
            }
        }

        public override IList<string> Alerts
        {
            get
            {
                return new[]
                {
                    "[HIGH] HR-SEC-31  Attacker knowledge of internal account details exceeds anything obtainable from outside.",
                    "[MED ] IAM-0602   A privileged group membership was changed outside working hours.",
                    "[LOW ] PHYS-0119  Side-door badge reader used after hours."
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
            string d = "/srv/insider/";

            fs.WriteFile(InsiderCommands.People, Join(
                "user,name,role,department",
                "dcarter,Daniel Carter,Systems Administrator,IT",
                "mokafor,Maya Okafor,Senior Security Analyst,Security",
                "kbello,Kemi Bello,Operations Liaison,Operations",
                "jlee,James Lee,Software Engineer,Engineering",
                "pnwosu,Peter Nwosu,Finance Analyst,Finance",
                "ereed,Elias Reed,Incident Response Lead,Security"), "root", "adm", 644);

            fs.WriteFile(InsiderCommands.Permissions, Join(
                "resource,group,members,authorized_by",
                "/srv/vault/credentials.db,vault-readers,dcarter;ereed,Director Shaw 2030-01-10",
                "/srv/archive/lantern/,lantern-stewards,mokafor,Director Shaw 2029-12-01 (project steward)",
                "/srv/finance/payroll_export.csv,finance-export,pnwosu;dcarter,CFO 2029-03-02"), "root", "adm", 644);

            fs.WriteFile(InsiderCommands.GroupChanges, Join(
                "2029-12-01 10:15:00 group-add actor=shaw group=lantern-stewards target=mokafor result=OK",
                "2030-01-10 09:00:12 group-add actor=shaw group=vault-readers target=dcarter result=OK",
                "2030-01-10 09:00:40 group-add actor=shaw group=vault-readers target=ereed result=OK",
                "2031-03-12 22:10:07 group-add actor=dcarter group=vault-readers target=kbello result=OK session=S-77412"), "root", "adm", 640);

            fs.WriteFile(d + "sessions.log", Join(
                "2031-03-12 08:05:20 session=S-77001 user=dcarter src=10.20.4.17 device=DESKTOP-DC01 auth=password+totp",
                "2031-03-12 08:02:44 session=S-77000 user=mokafor src=10.20.2.11 device=DESKTOP-MO01 auth=password+totp",
                "2031-03-12 08:33:12 session=S-77020 user=kbello src=10.20.5.9 device=DESKTOP-KB01 auth=password+totp",
                "2031-03-12 18:42:31 session=S-77001 user=dcarter event=logout",
                "2031-03-12 22:03:10 session=S-77410 user=kbello src=10.20.5.9 device=DESKTOP-KB01 auth=password+totp",
                "2031-03-12 22:09:58 session=S-77412 user=dcarter src=10.20.5.9 device=DESKTOP-KB01 auth=token-reuse",
                "2031-03-12 22:11:30 session=S-77412 user=dcarter event=logout",
                "2031-03-13 08:06:01 session=S-77100 user=dcarter src=10.20.4.17 device=DESKTOP-DC01 auth=password+totp",
                "2031-03-13 08:01:15 session=S-77099 user=mokafor src=10.20.2.11 device=DESKTOP-MO01 auth=password+totp",
                "2031-03-14 02:22:40 session=S-81001 user=kbello src=10.20.5.9 device=DESKTOP-KB01 auth=password+totp",
                "2031-03-14 03:12:44 session=S-81003 user=dcarter src=203.0.113.47 device=unknown auth=password"), "root", "adm", 640);

            fs.WriteFile(d + "badge_log.txt", Join(
                "2031-03-12 07:58 mokafor IN Main entrance",
                "2031-03-12 08:02 dcarter IN Main entrance",
                "2031-03-12 08:31 kbello IN Main entrance",
                "2031-03-12 17:45 kbello OUT Main entrance",
                "2031-03-12 18:42 dcarter OUT Main entrance",
                "2031-03-12 19:10 mokafor OUT Main entrance",
                "2031-03-12 22:02 kbello IN Side door (after hours)",
                "2031-03-12 22:31 kbello OUT Side door (after hours)",
                "2031-03-13 07:55 mokafor IN Main entrance",
                "2031-03-13 08:03 dcarter IN Main entrance",
                "2031-03-14 02:20 kbello IN Side door (after hours)",
                "2031-03-14 02:55 kbello OUT Side door (after hours)",
                "2031-03-14 07:58 dcarter IN Main entrance"), "root", "adm", 640);

            fs.WriteFile(d + "access_audit.log", Join(
                "2031-03-10 10:12:30 user=mokafor action=READ path=/srv/archive/lantern/README.txt result=OK",
                "2031-03-10 10:14:02 user=mokafor action=READ path=/srv/archive/lantern/commit_log.txt result=OK",
                "2031-03-11 09:20:11 user=dcarter action=READ path=/srv/vault/credentials.db result=OK",
                "2031-03-11 11:03:50 user=mokafor action=READ path=/srv/archive/lantern/shutdown_memo.txt result=OK",
                "2031-03-12 09:45:21 user=jlee action=READ path=/srv/eng/build_notes.txt result=OK",
                "2031-03-13 09:21:45 user=ereed action=READ path=/srv/vault/credentials.db result=OK",
                "2031-03-13 14:02:19 user=kbello action=READ path=/srv/finance/payroll_export.csv result=DENIED",
                "2031-03-13 15:30:00 user=pnwosu action=READ path=/srv/finance/payroll_export.csv result=OK",
                "2031-03-14 02:41:03 user=kbello action=READ path=/srv/vault/credentials.db result=OK src=DESKTOP-KB01",
                "2031-03-14 02:42:10 user=kbello action=COPY path=/srv/vault/credentials.db dest=USB-REMOVABLE result=OK",
                "2031-03-14 03:14:37 user=dcarter action=READ path=/srv/finance/payroll_export.csv result=OK src=203.0.113.47"), "root", "adm", 640);

            fs.WriteFile(d + "statements.txt", Join(
                "INTERVIEW NOTES (recorded by the security team)",
                "",
                "Daniel Carter: \"I left at 18:40 on the 12th and I was asleep at 03:00 on the 14th. I did not add anyone to the vault group.\"",
                "Maya Okafor: \"I use the LANTERN archive as its project steward. Director Shaw authorised it in writing. I have never touched the vault.\"",
                "Kemi Bello: \"I was home by 18:30 on the 12th. I do not have vault access and I was at home on the night of the 14th.\"",
                "James Lee: \"I was not in the building after hours on either night.\""), "root", "adm", 640);

            fs.WriteFile(d + "hr_notes.txt", HrNotes(new StoryState()), "root", "adm", 640);
            fs.WriteFile("/srv/it/device_inventory.txt", Join(
                "NEXUS DEVICE INVENTORY (registered endpoints)",
                "account    device         address       mfa",
                "dcarter    DESKTOP-DC01   10.20.4.17    totp",
                "dcarter    LAPTOP-DC02    10.20.4.18    totp",
                "kbello     DESKTOP-KB01   10.20.5.9     totp",
                "mokafor    DESKTOP-MO01   10.20.2.11    totp"), "root", "root", 644);
            fs.WriteFile("/etc/passwd", "root:x:0:0:root:/root:/bin/bash\nanalyst:x:1001:1001:SOC Analyst:/home/analyst:/bin/nexussh\n", "root", "root", 644);
            return fs;
        }

        private static string HrNotes(StoryState story)
        {
            var l = new List<string>
            {
                "HR NOTES - CIRCUMSTANTIAL ONLY. Motive and mood are never evidence; use the records.",
                "",
                "Carter: written reminder in 2030 about late patching. Unrelated to security incidents.",
                "Okafor: no notes. Described by colleagues as protective of the LANTERN archive.",
                "Bello: passed over for the operations supervisor role in February 2031."
            };
            if (story.Has("accused_carter") && !story.Has("protected_carter"))
                l.Add("Carter: placed on administrative leave after an earlier accusation that was never substantiated. He is understandably bitter.");
            return TextUtil.Join(l) + "\n";
        }

        public override void Personalize(VirtualFileSystem fs, StoryState story)
        {
            fs.WriteFile("/srv/insider/hr_notes.txt", HrNotes(story), "root", "adm", 640);
        }

        // ---------- objectives ----------

        public override List<Objective> BuildObjectives()
        {
            string d = "/srv/insider/";
            return new List<Objective>
            {
                new Objective { Id = "statements", Title = "Read the interview statements",
                    Hint = "cat " + d + "statements.txt  - note exactly what each person claims about where they were.",
                    Check = s => s.HasEvent("read:" + d + "statements.txt") },
                new Objective { Id = "authorised", Title = "Check who is actually authorised to reach what",
                    Hint = "cat " + InsiderCommands.Permissions + "  - then save the line that explains Maya Okafor's access: evidence add " + InsiderCommands.Permissions + " mokafor",
                    Check = s => s.Evidence.Any(e => e.Path == InsiderCommands.Permissions && e.Text.Contains("mokafor")) },
                new Objective { Id = "timeline", Title = "Correlate at least two logs on a single timeline",
                    Hint = "timeline " + InsiderCommands.GroupChanges + " " + d + "badge_log.txt " + d + "access_audit.log --user kbello",
                    Check = s => s.Events.Count(e => e.StartsWith("timeline-src:")) >= 2 && s.HasEvent("timeline") },
                new Objective { Id = "groupchange", Title = "Collect evidence of the after-hours group change",
                    Hint = "Who really made it, and from which machine? Compare group_changes.log, sessions.log and badge_log.txt, then: evidence add " + InsiderCommands.GroupChanges + " \"target=kbello\"",
                    Check = s => s.Evidence.Any(e => e.Text.Contains("group-add") && e.Text.Contains("target=kbello")) },
                new Objective { Id = "vault", Title = "Collect evidence of the vault access and the copy to removable media",
                    Hint = "evidence add " + d + "access_audit.log \"user=kbello.*credentials.db\"",
                    Check = s => s.Evidence.Any(e => e.Text.Contains("user=kbello") && e.Text.Contains("credentials.db")) },
                new Objective { Id = "badge", Title = "Collect evidence of the after-hours side-door entries",
                    Hint = "Her statement says she was home. The side-door reader says otherwise: evidence add " + d + "badge_log.txt \"kbello.*Side door\"",
                    Check = s => s.Evidence.Any(e => e.Text.Contains("kbello") && e.Text.Contains("Side door")) },
                new Objective { Id = "contain", Title = "Preserve evidence, then suspend the suspect and revoke the access",
                    Hint = "iam preserve kbello   iam suspend kbello   iam revoke kbello vault-readers   (a suspension is not a finding of guilt)",
                    Check = s => s.HasEvent("iam-preserve:kbello") && s.HasEvent("suspend:kbello") && s.HasEvent("revoke:kbello:vault-readers") },
                new Objective { Id = "report", Title = "File your incident report",
                    Hint = "report --verdict <insider|external-only|inconclusive> --suspect <user> --cleared <user,user> --asset <file> --action <action>",
                    Check = s => s.Result != null }
            };
        }

        // ---------- grading ----------

        public override MissionResult Grade(SimulationState s, ReportSubmission r)
        {
            var res = new MissionResult(); int score = 0;
            string suspect = r.Fields["suspect"];

            if (r.Verdict == "insider") { score += 10; res.Feedback.Add("+ Verdict correct (10/10): the group change, the vault copy and the badge records all point inside."); }
            else if (r.Verdict == "inconclusive") { score += 3; res.Feedback.Add("~ Verdict (3/10): the records were enough to reach a conclusion."); }
            else res.Feedback.Add("- Verdict wrong (0/10): the dcarter session that changed the group came from DESKTOP-KB01 while Carter was out of the building.");

            if (suspect == Insider) { score += 25; res.Feedback.Add("+ Insider identified (25/25): Kemi Bello."); }
            else if (Staff.Contains(suspect)) res.Feedback.Add("- WRONG PERSON (0/25): you named " + suspect + ", who is innocent. A false accusation ends a career and lets the real culprit carry on.");
            else res.Feedback.Add("- Suspect not recognised (0/25).");

            var cleared = r.Fields["cleared"].Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim().ToLowerInvariant()).Distinct().ToList();
            int right = cleared.Count(x => Innocent.Contains(x)), wrong = cleared.Count - right;
            int cs = Math.Min(14, right * 7) + (right == Innocent.Length && wrong == 0 ? 1 : 0);
            cs = Math.Max(0, cs - wrong * 5);
            score += cs;
            res.Feedback.Add((cs == 15 ? "+" : "~") + " People cleared (" + cs + "/15): Carter was out of the building and Okafor's access was authorised in writing. Clearing the real culprit costs points.");

            string asset = r.Fields["asset"];
            if (asset.EndsWith("credentials.db")) { score += 10; res.Feedback.Add("+ Asset identified (10/10): the credentials vault."); }
            else res.Feedback.Add("- Asset wrong (0/10): what was copied to removable media was /srv/vault/credentials.db.");

            int act;
            switch (r.Action)
            {
                case "suspend-and-refer": act = 10; res.Feedback.Add("+ Response (10/10): preserve, suspend and refer to HR and legal. Process protects everyone, including the person under suspicion."); break;
                case "disable-account-only": act = 5; res.Feedback.Add("~ Response (5/10): cutting access is right but nothing is preserved and nobody is told to follow due process."); break;
                case "monitor-covertly": act = 4; res.Feedback.Add("~ Response (4/10): the vault key is already out; watching quietly lets the damage continue."); break;
                case "confront-directly": act = 0; res.Feedback.Add("- Response (0/10): confronting a suspect before preserving evidence invites deleted logs and a legal mess."); break;
                default: act = 0; res.Feedback.Add("- Response (0/10): doing nothing leaves the insider in place."); break;
            }
            score += act;

            int cont = 0;
            if (s.HasEvent("suspend:" + Insider)) cont += 4;
            if (s.HasEvent("revoke:" + Insider + ":vault-readers")) cont += 3;
            if (s.HasEvent("iam-preserve:" + Insider)) cont += 3;
            bool harmed = Staff.Any(u => u != Insider && s.HasEvent("eversuspend:" + u));
            if (harmed) cont = Math.Max(0, cont - 10);
            score += cont;
            res.Feedback.Add((cont == 10 ? "+" : "~") + " Containment (" + cont + "/10): suspend 4, revoke 3, preserve 3" + (harmed ? "; you suspended an innocent colleague (-10)" : "") + ".");

            int ev = 0;
            if (s.Evidence.Any(e => e.Text.Contains("group-add") && e.Text.Contains("target=kbello"))) ev += 7;
            if (s.Evidence.Any(e => e.Text.Contains("user=kbello") && e.Text.Contains("credentials.db"))) ev += 7;
            if (s.Evidence.Any(e => e.Text.Contains("kbello") && e.Text.Contains("Side door"))) ev += 6;
            score += ev;
            res.Feedback.Add((ev == 20 ? "+" : "~") + " Evidence quality (" + ev + "/20): the group change, the vault copy and the side-door entries.");
            if (!s.HasEvent("read:/srv/insider/permissions.csv")) res.Feedback.Add("! You never checked who was authorised to reach what. Access that looks suspicious may be exactly what someone's job requires.");

            if (s.HintsUsed > 0) res.Feedback.Add("i Hints used: " + s.HintsUsed + ". Nothing wrong with that while learning.");
            res.Score = score;
            res.Rating = score >= 90 ? "Excellent" : score >= 70 ? "Satisfactory" : score >= 50 ? "Needs improvement" : "Unsatisfactory";
            res.Passed = r.Verdict == "insider" && suspect == Insider && score >= 60;
            return res;
        }

        public override string[] DebriefLines
        {
            get
            {
                return new[]
                {
                    "Kemi Bello is suspended, the evidence is preserved and two good colleagues are cleared. That is how it is done, {player}. Score {score}.",
                    "You got the right person. Tighten the process next time. Score {score}.",
                    "Not good enough. Either the wrong person is under suspicion or the right one is still inside. Score {score}."
                };
            }
        }

        public override void ApplyStoryEffects(SimulationState s, ReportSubmission r, MissionResult res)
        {
            string suspect = r.Fields["suspect"];
            if (suspect != Insider && Staff.Contains(suspect))
            {
                s.Story.Set("accused_innocent_m5");
                s.Story.AddTrust("elias", -2); s.Story.AddTrust("maya", suspect == "mokafor" ? -3 : -1);
            }
            if (Staff.Any(u => u != Insider && s.HasEvent("eversuspend:" + u))) { s.Story.Set("suspended_innocent"); s.Story.AddTrust("elias", -1); }
            if (res.Passed)
            {
                s.Story.Set("insider_caught"); s.Story.AddTrust("elias", 1); s.Story.AddTrust("maya", 1);
                if (res.Score >= 90) s.Story.AddTrust("shaw", 1);
            }
        }
    }
}
