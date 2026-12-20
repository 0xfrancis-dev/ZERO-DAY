using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ZeroDay.Engine.Core;

namespace ZeroDay.Engine.Missions
{
    /// <summary>
    /// MISSION 1 - THE UNKNOWN LOGIN.
    /// A systems administrator's account logs in at 03:12 from an unrecognised external address after a
    /// burst of failed attempts. The correct finding is "credentials compromised" - NOT "insider":
    /// badge records show the employee was physically absent. All data is fictional
    /// (203.0.113.0/24 is a documentation-only address range).
    /// </summary>
    public sealed class Mission01UnknownLogin : MissionDefinition
    {
        public const string AttackerIp = "203.0.113.47";
        public const string TargetAccount = "dcarter";

        private const string AuthLog = "/var/log/auth.log";
        private const string GeoFile = "/srv/it/vpn_geo.csv";
        private const string DeviceFile = "/srv/it/device_inventory.txt";
        private const string BadgeFile = "/srv/security/badge_log.txt";

        public override string Id { get { return "M01"; } }
        public override string Title { get { return "The Unknown Login"; } }

        public override string Briefing
        {
            get
            {
                return TextUtil.Join(new[]
                {
                    "NEXUS SECURITY - ASSIGNMENT BRIEF",
                    "From: Maya Okafor, Senior Security Analyst",
                    "",
                    "Welcome to the team. Your first live case:",
                    "",
                    "The SIEM flagged an after-hours login on a systems administrator's account.",
                    "Work out whether the account has been compromised, who or what is behind it,",
                    "and what we should do about it. Stick to the evidence - people's jobs depend",
                    "on us getting this right.",
                    "",
                    "Where to look:",
                    "  /var/log/auth.log             NEXUS authentication log",
                    "  /srv/it/vpn_geo.csv           address reputation / origin data",
                    "  /srv/it/device_inventory.txt  registered devices per employee",
                    "  /srv/security/badge_log.txt   physical building access",
                    "",
                    "Type 'alerts' for the alerts, 'objectives' for your tasks, and 'help' for commands.",
                    "When you are done, file your conclusion with the 'report' command."
                });
            }
        }

        public override IList<string> Alerts
        {
            get
            {
                return new[]
                {
                    "[HIGH] SIEM-1042  Successful login for 'dcarter' outside normal hours (03:12) from an unrecognised external address.",
                    "[MED ] SIEM-1043  Burst of failed logins (44) from a single external source between 03:02 and 03:12.",
                    "[LOW ] SIEM-1044  Finance export file accessed by a systems-administrator account at 03:14."
                };
            }
        }

        public override IList<string> ValidVerdicts { get { return new[] { "compromised", "insider", "benign" }; } }
        public override IList<string> ValidActions { get { return new[] { "reset-credentials", "disable-account", "block-ip", "monitor", "ignore" }; } }

        public override string[] DebriefLines
        {
            get
            {
                return new[]
                {
                    "That's textbook, {player}. You proved it was a compromise and you protected Daniel in the process. Score {score}.",
                    "Right call, {player}. Tighten up your evidence next time. Score {score}.",
                    "That's not a pass. Score {score}. Go through the feedback and we'll try again."
                };
            }
        }

        public override void ApplyStoryEffects(SimulationState s, ReportSubmission r, MissionResult res)
        {
            if (r.Verdict == "insider") { s.Story.Set("accused_carter"); s.Story.AddTrust("maya", -2); s.Story.AddTrust("elias", -1); }
            else if (res.Passed)
            {
                s.Story.AddTrust("maya", 1);
                if (s.HasEvent("read:" + BadgeFile)) s.Story.Set("protected_carter");
            }
        }

        public override IList<string> ReportFields { get { return new[] { "account", "ip" }; } }

        public override UserAccount BuildPlayer() { return new UserAccount("analyst", "/home/analyst", "adm"); }

        public override VirtualFileSystem BuildFileSystem()
        {
            var fs = new VirtualFileSystem();
            fs.MakeDir("/home/analyst", "analyst", "analyst", 755);
            fs.MakeDir("/home/analyst/notes", "analyst", "analyst", 755);
            fs.WriteFile("/home/analyst/briefing.txt", Briefing + "\n", "analyst", "analyst", 644);

            fs.WriteFile(AuthLog, BuildAuthLog(), "root", "adm", 640);

            fs.WriteFile(GeoFile, TextUtil.Join(new[]
            {
                "ip,origin,network_type,reputation",
                "10.20.2.0/24,NEXUS HQ - Security floor,internal,trusted",
                "10.20.3.0/24,NEXUS HQ - Engineering floor,internal,trusted",
                "10.20.4.0/24,NEXUS HQ - IT floor,internal,trusted",
                "10.20.5.0/24,NEXUS HQ - Operations floor,internal,trusted",
                "198.51.100.12,Lagos office VPN gateway,vpn,trusted",
                AttackerIp + ",Unknown (anonymising proxy),tor-exit,listed-malicious"
            }) + "\n", "root", "root", 644);

            fs.WriteFile(DeviceFile, TextUtil.Join(new[]
            {
                "NEXUS DEVICE INVENTORY (registered endpoints)",
                "account    device         address       mfa",
                "mokafor    DESKTOP-MO01   10.20.2.11    totp",
                "ereed      DESKTOP-ER01   10.20.2.14    totp",
                "dcarter    DESKTOP-DC01   10.20.4.17    totp",
                "dcarter    LAPTOP-DC02    10.20.4.18    totp",
                "jlee       DESKTOP-JL03   10.20.3.22    totp",
                "pnwosu     DESKTOP-PN02   10.20.3.25    totp",
                "tadeyemi   LAPTOP-TA04    10.20.5.8     totp",
                "kbello     DESKTOP-KB01   10.20.5.9     totp",
                "",
                "Note: the legacy VPN profile 'legacy-vpn' is still enabled for administrators and does not enforce MFA."
            }) + "\n", "root", "root", 644);

            fs.WriteFile(BadgeFile, TextUtil.Join(new[]
            {
                "NEXUS PHYSICAL ACCESS LOG (badge readers)",
                "2031-03-13 07:55  mokafor   IN   Main entrance",
                "2031-03-13 08:02  dcarter   IN   Main entrance",
                "2031-03-13 18:42  dcarter   OUT  Main entrance",
                "2031-03-13 19:10  mokafor   OUT  Main entrance",
                "2031-03-14 07:58  dcarter   IN   Main entrance",
                "2031-03-14 08:01  mokafor   IN   Main entrance"
            }) + "\n", "root", "adm", 640);

            fs.WriteFile("/etc/passwd", TextUtil.Join(new[]
            {
                "root:x:0:0:root:/root:/bin/bash",
                "analyst:x:1001:1001:SOC Analyst:/home/analyst:/bin/nexussh",
                "dcarter:x:1004:1004:Daniel Carter:/home/dcarter:/bin/bash"
            }) + "\n", "root", "root", 644);
            fs.WriteFile("/etc/shadow", "root:<redacted>\n", "root", "shadow", 640);
            return fs;
        }

        // 44 failed attempts from the attacker (30 unknown users + 14 against dcarter), then a success.
        private static string BuildAuthLog()
        {
            var entries = new List<KeyValuePair<string, string>>();
            var rnd = new Random(1031);
            Action<string, string> add = (ts, msg) =>
                entries.Add(new KeyValuePair<string, string>(ts, ts + " nexus-auth[" + rnd.Next(2000, 3000) + "]: " + msg));

            var staff = new[]
            {
                new[] { "mokafor", "10.20.2.11", "DESKTOP-MO01" },
                new[] { "ereed", "10.20.2.14", "DESKTOP-ER01" },
                new[] { "dcarter", "10.20.4.17", "DESKTOP-DC01" },
                new[] { "jlee", "10.20.3.22", "DESKTOP-JL03" },
                new[] { "pnwosu", "10.20.3.25", "DESKTOP-PN02" },
                new[] { "tadeyemi", "10.20.5.8", "LAPTOP-TA04" },
                new[] { "kbello", "10.20.5.9", "DESKTOP-KB01" }
            };

            foreach (var day in new[] { "2031-03-13", "2031-03-14" })
            {
                int i = 0;
                foreach (var s in staff)
                {
                    string time = "08:" + (5 + i * 6 + rnd.Next(0, 3)).ToString("00") + ":" + rnd.Next(0, 60).ToString("00");
                    add(day + " " + time, "LOGIN SUCCESS user=" + s[0] + " src=" + s[1] + " method=password mfa=totp device=" + s[2]);
                    i++;
                }
            }
            add("2031-03-13 12:41:09", "LOGIN FAILED user=pnwosu src=10.20.3.25 method=password reason=bad_password");
            add("2031-03-13 12:41:31", "LOGIN SUCCESS user=pnwosu src=10.20.3.25 method=password mfa=totp device=DESKTOP-PN02");
            add("2031-03-13 15:20:44", "LOGIN FAILED user=kbello src=10.20.5.9 method=password reason=bad_password");
            add("2031-03-13 15:21:02", "LOGIN SUCCESS user=kbello src=10.20.5.9 method=password mfa=totp device=DESKTOP-KB01");
            add("2031-03-13 18:42:30", "LOGOUT user=dcarter src=10.20.4.17");
            add("2031-03-14 02:00:03", "JOB OK user=svc_backup src=10.20.9.2 job=nightly_backup");

            // --- the attack ---
            var names = new[] { "admin", "root", "test", "backup", "svc_sql", "oracle", "guest", "ubuntu", "support", "postgres" };
            var t = new DateTime(2031, 3, 14, 3, 2, 10);
            for (int n = 0; n < 30; n++)
            {
                add(t.ToString("yyyy-MM-dd HH:mm:ss"), "LOGIN FAILED user=" + names[n % names.Length] + " src=" + AttackerIp + " method=password reason=unknown_user");
                t = t.AddSeconds(7);
            }
            t = new DateTime(2031, 3, 14, 3, 7, 0);
            for (int n = 0; n < 14; n++)
            {
                add(t.ToString("yyyy-MM-dd HH:mm:ss"), "LOGIN FAILED user=dcarter src=" + AttackerIp + " method=password reason=bad_password");
                t = t.AddSeconds(20);
            }
            add("2031-03-14 03:12:44", "LOGIN SUCCESS user=dcarter src=" + AttackerIp + " method=password mfa=none device=unknown");
            add("2031-03-14 03:13:02", "SESSION OPEN user=dcarter src=" + AttackerIp + " profile=legacy-vpn");
            add("2031-03-14 03:14:37", "PRIV sudo user=dcarter cmd=\"cat /srv/finance/payroll_export.csv\"");
            add("2031-03-14 03:14:38", "FILE ACCESS user=dcarter path=/srv/finance/payroll_export.csv bytes=48213");
            add("2031-03-14 03:19:02", "SESSION CLOSE user=dcarter src=" + AttackerIp);

            return TextUtil.Join(entries.Select((e, idx) => new { e, idx })
                .OrderBy(x => x.e.Key, StringComparer.Ordinal).ThenBy(x => x.idx).Select(x => x.e.Value)) + "\n";
        }

        public override List<Objective> BuildObjectives()
        {
            return new List<Objective>
            {
                new Objective { Id = "read-log", Title = "Review the authentication log",
                    Hint = "The log lives at /var/log/auth.log. Try: cat /var/log/auth.log | head -20  (or tail).",
                    Check = s => s.HasEvent("read:" + AuthLog) },
                new Objective { Id = "failed", Title = "Collect evidence of the failed-login burst",
                    Hint = "Failed attempts are marked FAILED. Find the busiest address with: grep FAILED /var/log/auth.log | grep -o \"src=[0-9.]*\" | sort | uniq -c | sort -rn  then: evidence add /var/log/auth.log \"FAILED.*src=<that ip>\"",
                    Check = s => s.Evidence.Count(e => e.Text.Contains("LOGIN FAILED") && e.Text.Contains(AttackerIp)) >= 3 },
                new Objective { Id = "success", Title = "Collect evidence of the suspicious successful login",
                    Hint = "Look for 'LOGIN SUCCESS' on account dcarter from the same address as the failures, then save it with 'evidence add'.",
                    Check = s => s.Evidence.Any(e => e.Text.Contains("LOGIN SUCCESS") && e.Text.Contains("user=" + TargetAccount) && e.Text.Contains(AttackerIp)) },
                new Objective { Id = "origin", Title = "Check where the source address comes from",
                    Hint = "Reputation data is in " + GeoFile + ". Try: grep <ip> " + GeoFile,
                    Check = s => s.HasEvent("read:" + GeoFile) },
                new Objective { Id = "device", Title = "Check dcarter's registered devices",
                    Hint = "Compare the device in the login with " + DeviceFile + ". Is it registered? Was MFA used?",
                    Check = s => s.HasEvent("read:" + DeviceFile) },
                new Objective { Id = "badge", Title = "Corroborate with physical access records",
                    Hint = "Was Daniel Carter in the building at 03:12? Check " + BadgeFile + " before drawing conclusions about a person.",
                    Check = s => s.HasEvent("read:" + BadgeFile) },
                new Objective { Id = "report", Title = "File your incident report",
                    Hint = "Use: report --verdict <compromised|insider|benign> --account <name> --ip <address> --action <action>",
                    Check = s => s.Result != null }
            };
        }

        public override MissionResult Grade(SimulationState s, ReportSubmission r)
        {
            var res = new MissionResult();
            int score = 0;

            // Verdict (40)
            if (r.Verdict == "compromised")
            { score += 40; res.Feedback.Add("+ Verdict correct (40/40): the account was used by someone else with stolen or guessed credentials."); }
            else if (r.Verdict == "insider")
                res.Feedback.Add("- Verdict wrong (0/40): this was an unsupported accusation. Badge records show Daniel Carter was out of the building; blaming him without evidence is how innocent people get hurt.");
            else
                res.Feedback.Add("- Verdict wrong (0/40): an unrecognised address, no MFA and sensitive file access is not benign.");

            // Account (10) and address (10)
            if (r.Fields["account"] == TargetAccount) { score += 10; res.Feedback.Add("+ Affected account identified (10/10)."); }
            else res.Feedback.Add("- Affected account wrong (0/10): the compromised account was '" + TargetAccount + "'.");
            if (r.Fields["ip"] == AttackerIp) { score += 10; res.Feedback.Add("+ Source address identified (10/10)."); }
            else res.Feedback.Add("- Source address wrong (0/10): the attacking address was " + AttackerIp + ".");

            // Response action (20)
            switch (r.Action)
            {
                case "reset-credentials": score += 20; res.Feedback.Add("+ Response (20/20): resetting credentials removes the attacker's access and keeps the employee working."); break;
                case "disable-account": score += 15; res.Feedback.Add("~ Response (15/20): disabling the account contains the threat, but resetting credentials is more proportionate."); break;
                case "block-ip": score += 10; res.Feedback.Add("~ Response (10/20): blocking the address helps, but the attacker still knows the password and can return from elsewhere."); break;
                default: res.Feedback.Add("- Response (0/20): taking no real action leaves the compromised account open."); break;
            }

            // Evidence quality (20)
            int ev = 0;
            if (s.Evidence.Any(e => e.Text.Contains("LOGIN SUCCESS") && e.Text.Contains(AttackerIp) && e.Text.Contains("user=" + TargetAccount))) ev += 10;
            if (s.Evidence.Count(e => e.Text.Contains("LOGIN FAILED") && e.Text.Contains(AttackerIp)) >= 3) ev += 5;
            if (s.Evidence.Any(e => e.Text.Contains("PRIV sudo") || e.Text.Contains("FILE ACCESS"))) ev += 5;
            score += ev;
            res.Feedback.Add((ev == 20 ? "+" : "~") + " Evidence quality (" + ev + "/20): key items are the successful login, the failed-login burst and the file access.");

            if (!s.HasEvent("read:" + BadgeFile)) res.Feedback.Add("! Note: you never checked physical access records. Always corroborate before concluding anything about a person.");
            if (s.HintsUsed > 0) res.Feedback.Add("i Hints used: " + s.HintsUsed + ". Nothing wrong with that while learning.");

            res.Score = score;
            res.Rating = score >= 90 ? "Excellent" : score >= 70 ? "Satisfactory" : score >= 50 ? "Needs improvement" : "Unsatisfactory";
            res.Passed = r.Verdict == "compromised" && score >= 60;
            return res;
        }
    }
}
