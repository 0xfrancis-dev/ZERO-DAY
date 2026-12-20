using System;
using System.Collections.Generic;
using System.Linq;
using ZeroDay.Engine.Commands;
using ZeroDay.Engine.Core;

namespace ZeroDay.Engine.Missions
{
    /// <summary>
    /// MISSION 2 - THE PERFECT EMAIL.
    /// A convincing "password expires" email lands in four inboxes. Two employees are actually compromised
    /// (one submitted credentials, one enabled a malicious macro); one only clicked; one reported it.
    /// A genuine IT notice sits in the same inbox and must NOT be quarantined.
    /// All domains use the reserved ".example" TLD and all addresses are documentation-only ranges.
    /// </summary>
    public sealed class Mission02PerfectEmail : MissionDefinition
    {
        public const string PhishDomain = "nexussecurity-helpdesk.example";
        private const string PhishUrl = "https://nexussecurity-helpdesk.example/login";
        private static readonly string[] PhishIds = { "m1002", "m1003", "m1004", "m1005" };
        private static readonly string[] Compromised = { "jlee", "pnwosu" };

        private const string Inbox = "/var/mail/inbox/";
        private const string AttachPath = "/var/mail/attachments/password_policy.docm";
        private const string ClickLog = "/srv/mail/click_log.txt";
        private const string EndpointLog = "/srv/mail/endpoint_events.log";

        // Harmless text stand-in for a macro-enabled document (clearly simulated).
        private const string AttachmentContent =
            "[SIMULATED DOCUMENT - password_policy.docm]\n" +
            "Visible text: 'Enable editing to view the new password policy.'\n" +
            "Embedded macro (simulated): AutoOpen -> download and run http://203.0.113.99/up.bin\n";

        public override string Id { get { return "M02"; } }
        public override string Title { get { return "The Perfect Email"; } }
        public override IList<string> ValidVerdicts { get { return new[] { "phishing", "spam", "legitimate" }; } }
        public override IList<string> ValidActions { get { return new[] { "quarantine-and-reset", "quarantine-only", "reset-credentials", "block-domain", "awareness-only", "ignore" }; } }
        public override string LeadNpc { get { return "elias"; } }

        public override string[] DebriefLines
        {
            get
            {
                return new[]
                {
                    "Clean containment, {player}. That's exactly the response I want. Score {score}.",
                    "Good. A little messy but contained. Score {score}.",
                    "Not good enough. A phishing campaign is still live because of that report. Score {score}."
                };
            }
        }

        public override void ApplyStoryEffects(SimulationState s, ReportSubmission r, MissionResult res)
        {
            if (s.HasEvent("quarantine:m1001")) { s.Story.Set("quarantined_genuine"); s.Story.AddTrust("elias", -1); }
            if (res.Passed) s.Story.AddTrust("elias", 1);
            if (res.Score >= 90) s.Story.AddTrust("maya", 1);
        }

        public override IList<string> ReportFields { get { return new[] { "domain", "users" }; } }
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
                    "Several staff received an urgent 'password expiry' email this morning, and one",
                    "of them reported it. It looks very convincing. I need to know:",
                    "  1. Is it genuine or phishing - and prove it from the message itself.",
                    "  2. Which employees are actually compromised (not just contacted).",
                    "  3. Contain it: remove the malicious mail, and leave genuine mail alone.",
                    "",
                    "Where to look:",
                    "  /var/mail/inbox/               delivered messages (.eml files)",
                    "  /var/mail/attachments/         attachments pulled from the messages",
                    "  /srv/mail/click_log.txt        web-proxy activity",
                    "  /srv/mail/endpoint_events.log  endpoint telemetry",
                    "  /srv/mail/user_reports.txt     reports from staff",
                    "",
                    "New tools: headers, sha256sum, intel, urlcheck, quarantine. Try 'help <tool>'.",
                    "Never open links or attachments - analyse them with the tools. File your findings with 'report'."
                });
            }
        }

        public override IList<string> Alerts
        {
            get
            {
                return new[]
                {
                    "[HIGH] MAIL-2210  Staff report (kbello): suspicious 'password expiry' email.",
                    "[MED ] MAIL-2211  Multiple messages with an identical subject delivered 09:12-09:14 from an external sender.",
                    "[LOW ] PROXY-0517 Internal hosts contacted a newly registered external domain."
                };
            }
        }

        private static string Phish(string id, string user, string time, bool attachment)
        {
            var l = new List<string>
            {
                "Return-Path: <bounce@mailer." + PhishDomain + ">",
                "Received: from mail-gw.nexussecurity.example (10.20.1.5) by mx." + user + ".nexussecurity.example; Sat, 15 Mar 2031 " + time + " +0100",
                "Received: from relay7.bulkhost.example (198.51.100.77) by mail-gw.nexussecurity.example; Sat, 15 Mar 2031 " + time + " +0100",
                "Authentication-Results: mail-gw.nexussecurity.example; spf=fail smtp.mailfrom=" + PhishDomain + "; dkim=none; dmarc=fail header.from=" + PhishDomain,
                "From: \"NEXUS IT Helpdesk\" <helpdesk@" + PhishDomain + ">",
                "Reply-To: <collect@" + PhishDomain + ">",
                "To: " + user + "@nexussecurity.example",
                "Subject: [ACTION REQUIRED] Your password expires in 2 hours",
                "Date: Sat, 15 Mar 2031 " + time + " +0100",
                "Message-ID: <" + id + "." + (user.Sum(ch => (int)ch) * 37 % 9000 + 1000) + "@bulkhost.example>",
                "",
                "Hello " + user + ",",
                "",
                "Your NEXUS password will expire in 2 hours. To keep access to your account you must verify it now.",
                "",
                "Verify here: " + PhishUrl + "?uid=" + user
            };
            if (attachment)
            {
                l.Add("");
                l.Add("The new password policy is attached. Please enable editing to read it.");
                l.Add("Attachment: password_policy.docm");
            }
            l.Add("");
            l.Add("NEXUS IT Helpdesk");
            return TextUtil.Join(l) + "\n";
        }

        public override VirtualFileSystem BuildFileSystem()
        {
            var fs = new VirtualFileSystem();
            fs.MakeDir("/home/analyst", "analyst", "analyst", 755);
            fs.MakeDir("/home/analyst/notes", "analyst", "analyst", 755);
            fs.WriteFile("/home/analyst/briefing.txt", Briefing + "\n", "analyst", "analyst", 644);

            fs.MakeDir("/var/mail/inbox", "root", "root", 755);
            fs.MakeDir("/var/mail/quarantine", "root", "adm", 775);
            fs.WriteFile(Inbox + "m1001_helpdesk.eml", TextUtil.Join(new[]
            {
                "Return-Path: <helpdesk@nexussecurity.example>",
                "Received: from mail-gw.nexussecurity.example (10.20.1.5) by mx.all-staff.nexussecurity.example; Sat, 15 Mar 2031 08:30:11 +0100",
                "Authentication-Results: mail-gw.nexussecurity.example; spf=pass smtp.mailfrom=nexussecurity.example; dkim=pass header.d=nexussecurity.example; dmarc=pass",
                "From: \"NEXUS IT Helpdesk\" <helpdesk@nexussecurity.example>",
                "To: all-staff@nexussecurity.example",
                "Subject: Scheduled maintenance tonight 22:00",
                "Date: Sat, 15 Mar 2031 08:30:11 +0100",
                "Message-ID: <7c21@nexussecurity.example>",
                "",
                "Hello team,",
                "",
                "File servers will be briefly unavailable tonight from 22:00 to 22:30.",
                "Details: https://intranet.nexussecurity.example/maintenance",
                "",
                "NEXUS IT Helpdesk"
            }) + "\n", "root", "root", 644);
            fs.WriteFile(Inbox + "m1002_jlee.eml", Phish("a81f", "jlee", "09:12:03", false), "root", "root", 644);
            fs.WriteFile(Inbox + "m1003_pnwosu.eml", Phish("b92c", "pnwosu", "09:12:41", true), "root", "root", 644);
            fs.WriteFile(Inbox + "m1004_tadeyemi.eml", Phish("c03d", "tadeyemi", "09:13:20", false), "root", "root", 644);
            fs.WriteFile(Inbox + "m1005_kbello.eml", Phish("d14e", "kbello", "09:13:58", false), "root", "root", 644);

            fs.WriteFile(AttachPath, AttachmentContent, "root", "adm", 640);

            fs.WriteFile(ClickLog, TextUtil.Join(new[]
            {
                "2031-03-15 09:15:02 user=jlee GET " + PhishUrl + "?uid=jlee status=200",
                "2031-03-15 09:15:48 user=jlee POST " + PhishUrl + " status=200 form=credentials_submitted",
                "2031-03-15 09:31:10 user=tadeyemi GET " + PhishUrl + "?uid=tadeyemi status=200",
                "2031-03-15 09:31:25 user=tadeyemi NAVIGATE away (page closed, no form submitted)",
                "2031-03-15 09:20:00 user=mokafor GET https://intranet.nexussecurity.example/maintenance status=200"
            }) + "\n", "root", "adm", 640);

            fs.WriteFile(EndpointLog, TextUtil.Join(new[]
            {
                "2031-03-15 09:40:12 host=DESKTOP-PN02 user=pnwosu event=macro_enabled file=password_policy.docm process=WINWORD.EXE",
                "2031-03-15 09:40:15 host=DESKTOP-PN02 user=pnwosu event=outbound_connection dest=203.0.113.99:80 process=WINWORD.EXE",
                "2031-03-15 09:40:17 host=DESKTOP-PN02 user=pnwosu event=file_created path=C:\\Users\\pnwosu\\AppData\\up.bin",
                "2031-03-15 10:02:44 host=DESKTOP-KB01 user=kbello event=email_reported id=m1005"
            }) + "\n", "root", "adm", 640);

            fs.WriteFile("/srv/mail/user_reports.txt", "2031-03-15 09:18:30 kbello: 'This password-expiry email looks odd, the sender address is not our usual one.'\n", "root", "adm", 644);

            fs.WriteFile(ThreatCommands.IntelFile, TextUtil.Join(new[]
            {
                "indicator,type,verdict,notes",
                PhishDomain + ",domain,malicious,Lookalike of the NEXUS domain; credential-harvesting phishing infrastructure",
                TextUtil.Sha256Hex(AttachmentContent) + ",sha256,malicious,Macro-enabled document that downloads a second-stage payload",
                "203.0.113.99,ip,malicious,Payload hosting server",
                "198.51.100.77,ip,suspicious,Bulk mail relay with a history of abuse"
            }) + "\n", "root", "root", 644);

            fs.WriteFile(ThreatCommands.UrlReportFile, TextUtil.Join(new[]
            {
                PhishUrl + "|MALICIOUS|Fake NEXUS sign-in page. The form sends typed credentials to an attacker-controlled collector. Domain registered 2 days ago.",
                "https://intranet.nexussecurity.example/maintenance|CLEAN|Genuine internal NEXUS intranet page."
            }) + "\n", "root", "root", 644);

            fs.WriteFile("/etc/passwd", "root:x:0:0:root:/root:/bin/bash\nanalyst:x:1001:1001:SOC Analyst:/home/analyst:/bin/nexussh\n", "root", "root", 644);
            return fs;
        }

        public override List<Objective> BuildObjectives()
        {
            string hash = TextUtil.Sha256Hex(AttachmentContent);
            return new List<Objective>
            {
                new Objective { Id = "read-mail", Title = "Read one of the suspicious emails",
                    Hint = "Messages are in /var/mail/inbox. Try: ls /var/mail/inbox  then: cat /var/mail/inbox/m1002_jlee.eml",
                    Check = s => PhishIds.Any(id => s.Events.Any(e => e.StartsWith("read:" + Inbox + id + "_"))) },
                new Objective { Id = "spf", Title = "Collect evidence that the sender failed authentication",
                    Hint = "Use 'headers' on the message and look at Authentication-Results. Save it: evidence add <file> \"spf=fail\"",
                    Check = s => s.Evidence.Any(e => e.Text.Contains("spf=fail")) },
                new Objective { Id = "lookalike", Title = "Collect evidence of the look-alike sender domain",
                    Hint = "Compare the From address domain with the real company domain (nexussecurity.example). Save the From line: evidence add <file> \"^From:\"",
                    Check = s => s.Evidence.Any(e => e.Text.StartsWith("From:") && e.Text.Contains(PhishDomain)) },
                new Objective { Id = "url", Title = "Analyse the link in the sandbox",
                    Hint = "Copy the 'Verify here' link and run: urlcheck <url>   (never open it)",
                    Check = s => s.HasEvent("urlcheck:" + PhishUrl) },
                new Objective { Id = "attachment", Title = "Identify the attachment as malicious",
                    Hint = "Fingerprint it with sha256sum " + AttachPath + " then look the hash up with: intel <hash>",
                    Check = s => s.HasEvent("intel:" + hash) },
                new Objective { Id = "victims", Title = "Work out who actually fell for it",
                    Hint = "Compare " + ClickLog + " and " + EndpointLog + ". Clicking a link is not the same as submitting credentials or running a macro.",
                    Check = s => s.HasEvent("read:" + ClickLog) && s.HasEvent("read:" + EndpointLog) },
                new Objective { Id = "contain", Title = "Quarantine all four phishing messages",
                    Hint = "quarantine m1002 m1003 m1004 m1005   - and leave the genuine helpdesk notice (m1001) alone.",
                    Check = s => PhishIds.All(id => s.HasEvent("quarantine:" + id)) },
                new Objective { Id = "report", Title = "File your incident report",
                    Hint = "report --verdict <phishing|spam|legitimate> --domain <sender domain> --users <comma,separated> --action <action>",
                    Check = s => s.Result != null }
            };
        }

        public override MissionResult Grade(SimulationState s, ReportSubmission r)
        {
            var res = new MissionResult(); int score = 0;

            // Verdict (20)
            if (r.Verdict == "phishing") { score += 20; res.Feedback.Add("+ Verdict correct (20/20): sender authentication failed, the domain is a look-alike and the link steals credentials."); }
            else if (r.Verdict == "spam") { score += 5; res.Feedback.Add("~ Verdict (5/20): spam is merely unwanted. This message is targeted credential theft, a much more serious class of threat."); }
            else res.Feedback.Add("- Verdict wrong (0/20): the message failed SPF and DMARC and points to a credential-harvesting page.");

            // Domain (15)
            if (r.Fields["domain"] == PhishDomain) { score += 15; res.Feedback.Add("+ Malicious sender domain identified (15/15)."); }
            else res.Feedback.Add("- Sender domain wrong (0/15): the attacker's domain was " + PhishDomain + ".");

            // Affected users (25)
            var named = r.Fields["users"].Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim().ToLowerInvariant()).Distinct().ToList();
            int correct = named.Count(u => Compromised.Contains(u)), extra = named.Count - correct;
            int us = Math.Min(20, correct * 10);
            if (correct == Compromised.Length && extra == 0) us += 5;
            us = Math.Max(0, us - extra * 5);
            score += us;
            res.Feedback.Add((us == 25 ? "+" : "~") + " Compromised users (" + us + "/25): jlee submitted credentials and pnwosu enabled a malicious macro. " +
                "tadeyemi only clicked, and kbello reported the email, so neither is compromised (tadeyemi is worth a courtesy warning).");

            // Response (15)
            int act;
            switch (r.Action)
            {
                case "quarantine-and-reset": act = 15; res.Feedback.Add("+ Response (15/15): removing the mail AND resetting exposed credentials closes both gaps."); break;
                case "quarantine-only": act = 8; res.Feedback.Add("~ Response (8/15): the stolen password and the infected machine are still a problem."); break;
                case "reset-credentials": act = 8; res.Feedback.Add("~ Response (8/15): the malicious mail is still sitting in other inboxes."); break;
                case "block-domain": act = 6; res.Feedback.Add("~ Response (6/15): blocking the domain helps but does not fix the already-compromised accounts."); break;
                case "awareness-only": act = 3; res.Feedback.Add("~ Response (3/15): staff awareness alone does not contain an active incident."); break;
                default: act = 0; res.Feedback.Add("- Response (0/15): doing nothing leaves two compromised accounts exposed."); break;
            }
            score += act;

            // Containment (15)
            int q = PhishIds.Count(id => s.HasEvent("quarantine:" + id));
            bool legitQuarantined = s.HasEvent("quarantine:m1001");
            int cont = (int)Math.Round(15.0 * q / PhishIds.Length);
            if (legitQuarantined) cont = Math.Max(0, cont - 10);
            score += cont;
            res.Feedback.Add((cont == 15 ? "+" : "~") + " Containment (" + cont + "/15): " + q + " of " + PhishIds.Length + " phishing messages quarantined" +
                (legitQuarantined ? "; you also removed the GENUINE helpdesk notice (-10) - false positives disrupt real work." : "."));

            // Evidence (10)
            int ev = 0;
            if (s.Evidence.Any(e => e.Text.Contains("spf=fail"))) ev += 5;
            if (s.Evidence.Any(e => (e.Path == ClickLog && e.Text.Contains("credentials_submitted")) || (e.Path == EndpointLog && e.Text.Contains("macro_enabled")))) ev += 5;
            score += ev;
            res.Feedback.Add((ev == 10 ? "+" : "~") + " Evidence quality (" + ev + "/10): save the failed authentication result and proof of who was actually compromised.");

            if (s.HintsUsed > 0) res.Feedback.Add("i Hints used: " + s.HintsUsed + ". Nothing wrong with that while learning.");
            res.Score = score;
            res.Rating = score >= 90 ? "Excellent" : score >= 70 ? "Satisfactory" : score >= 50 ? "Needs improvement" : "Unsatisfactory";
            res.Passed = r.Verdict == "phishing" && score >= 60;
            return res;
        }
    }
}
