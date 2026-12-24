using System;
using System.Collections.Generic;
using System.Linq;
using ZeroDay.Engine.Campaign;
using ZeroDay.Engine.Core;
using ZeroDay.Engine.Missions;
using ZeroDay.Engine.Narrative;
using ZeroDay.Engine.Persistence;
using ZeroDay.Engine.Presentation;
using ZeroDay.Engine.Server;
using System.IO;

namespace ZeroDay.Engine.Tests
{
    /// <summary>Dependency-free test runner: `dotnet run` exits non-zero if any test fails.</summary>
    public static partial class Program
    {
        private static int _passed, _failed;

        private static void Check(bool ok, string msg)
        {
            if (!ok) throw new Exception("Assertion failed: " + msg);
        }

        private static void Eq(object expected, object actual, string what)
        {
            if (!Equals(expected, actual))
                throw new Exception(what + "\n    expected: [" + expected + "]\n    actual:   [" + actual + "]");
        }

        private static List<object> Flatten(FsNode n)
        {
            var l = new List<object>();
            foreach (var c in n.Children.Values) { l.Add(c.Path + "|" + c.Owner + "|" + c.Mode + "|" + c.Content); if (c.IsDirectory) l.AddRange(Flatten(c)); }
            return l;
        }

        private static DialogueRunner Talk(string npc, TerminalSession s)
        {
            var g = DialogueLibrary.Create(npc, s.State);
            return g == null ? null : new DialogueRunner(g, new DialogueContext { Sim = s.State, NpcId = npc });
        }

        private static bool Pick(DialogueRunner r, string text)
        {
            var t = r.ChoiceTexts;
            for (int i = 0; i < t.Count; i++) if (t[i] == text) return r.Choose(i);
            return false;
        }

        private static void PerfectM01(TerminalSession s)
        {
            s.Execute("cat /var/log/auth.log");
            s.Execute("evidence add /var/log/auth.log \"FAILED.*src=203.0.113.47\"");
            s.Execute("evidence add /var/log/auth.log \"LOGIN SUCCESS user=dcarter src=203.0.113.47\"");
            s.Execute("evidence add /var/log/auth.log \"FILE ACCESS user=dcarter\"");
            s.Execute("cat /srv/it/vpn_geo.csv"); s.Execute("cat /srv/it/device_inventory.txt"); s.Execute("cat /srv/security/badge_log.txt");
            s.Execute("report --verdict compromised --account dcarter --ip 203.0.113.47 --action reset-credentials");
        }

        private sealed class AuthoritativeQuals : IQualificationProvider
        {
            public bool IsAuthoritative { get { return true; } }
            public bool HasCertificate(string id) { return true; }
        }

        private static CampaignManager Camp(bool devCerts = false)
        {
            return new CampaignManager(new CampaignProfile(), new OfflineQualifications { GrantAllForDevelopment = devCerts });
        }

        private static TerminalSession Start(CampaignManager m, string id)
        {
            string err; var s = m.StartMission(id, Difficulty.Beginner, out err);
            if (s == null) throw new Exception("could not start " + id + ": " + err);
            return s;
        }

        private static string PerfectM02(TerminalSession s)
        {
            s.Execute("cat /var/mail/inbox/m1002_jlee.eml");
            s.Execute("evidence add /var/mail/inbox/m1002_jlee.eml \"spf=fail\"");
            s.Execute("evidence add /var/mail/inbox/m1002_jlee.eml \"^From:\"");
            s.Execute("urlcheck https://nexussecurity-helpdesk.example/login?uid=jlee");
            string hash = s.Execute("sha256sum /var/mail/attachments/password_policy.docm").Stdout.Split(' ')[0];
            s.Execute("intel " + hash);
            s.Execute("evidence add /srv/mail/click_log.txt credentials_submitted");
            s.Execute("evidence add /srv/mail/endpoint_events.log macro_enabled");
            s.Execute("quarantine m1002 m1003 m1004 m1005");
            return s.Execute("report --verdict phishing --domain nexussecurity-helpdesk.example --users jlee,pnwosu --action quarantine-and-reset").Stdout;
        }

        private static string PerfectM03(TerminalSession s)
        {
            string h = Mission03SilentExecution.MalwareHash, d = "/srv/edr/hosts/";
            s.Execute("edr hosts"); s.Execute("ps --host DESKTOP-FN01 --tree"); s.Execute("intel " + h);
            s.Execute("evidence add " + d + "DESKTOP-FN01/files.txt " + h); s.Execute("evidence add " + d + "SRV-FILE02/files.txt " + h);
            s.Execute("evidence add " + d + "DESKTOP-FN01/telemetry.log dest=192.0.2.66");
            foreach (var host in new[] { "DESKTOP-FN01", "SRV-FILE02" }) { s.Execute("edr preserve " + host); s.Execute("edr isolate " + host); }
            return s.Execute("report --verdict malware --hosts desktop-fn01,srv-file02 --hash " + h + " --c2 192.0.2.66 --action isolate-preserve-block").Stdout;
        }

        private static string PerfectM04(TerminalSession s)
        {
            string cap = Mission04BlindSpot.Capture;
            s.Execute("pcap summary " + cap); s.Execute("pcap flows " + cap); s.Execute("cat /srv/net/known_services.txt"); s.Execute("pcap beacons " + cap);
            s.Execute("intel 198.51.100.200");
            s.Execute("evidence add " + cap + " \"01:03:12,10.20.5.23,198.51.100.200\"");
            s.Execute("evidence add " + cap + " \"2031-03-18 01:4.*cdn-sync.example\"");
            s.Execute("evidence add " + cap + " \",8443,8[0-9]{6},TLS upload\"");
            s.Execute("ss --host 10.20.5.23"); s.Execute("evidence add /srv/net/firewall_rules.txt FW-117");
            s.Execute("netctl isolate 10.20.5.23"); s.Execute("netctl block 198.51.100.200"); s.Execute("netctl rule disable FW-117");
            return s.Execute("report --verdict exfiltration --host 10.20.5.23 --c2 198.51.100.200 --start 01:03 --rule fw-117 --action isolate-block-close-rule").Stdout;
        }

        private static string PerfectM05(TerminalSession s)
        {
            string d = "/srv/insider/";
            s.Execute("cat " + d + "statements.txt"); s.Execute("cat " + d + "permissions.csv");
            s.Execute("timeline " + d + "group_changes.log " + d + "badge_log.txt " + d + "access_audit.log --user kbello");
            s.Execute("evidence add " + d + "group_changes.log \"group-add actor=dcarter.*target=kbello\"");
            s.Execute("evidence add " + d + "access_audit.log \"user=kbello action=(READ|COPY) path=/srv/vault/credentials.db\"");
            s.Execute("evidence add " + d + "badge_log.txt \"kbello.*Side door\"");
            s.Execute("evidence add " + d + "permissions.csv mokafor");
            s.Execute("iam preserve kbello"); s.Execute("iam suspend kbello"); s.Execute("iam revoke kbello vault-readers");
            return s.Execute("report --verdict insider --suspect kbello --cleared dcarter,mokafor --asset credentials.db --action suspend-and-refer").Stdout;
        }

        private static void PrepareM06(TerminalSession s)
        {
            string g = "/srv/ghost/";
            s.Execute("cat " + g + "cases.csv"); s.Execute("cat " + g + "your_case_notes.txt");
            s.Execute("pivot 203.0.113.47"); s.Execute("pivot cdn-sync.example"); s.Execute("pivot 198.51.100.200");
            s.Execute("evidence add " + g + "infra_links.csv GHOST-7");
            s.Execute("evidence add " + g + "partner_alerts.log \"partner=(meridian|harbour)\"");
            s.Execute("evidence add " + g + "identity/whois_cdn-sync.txt i.vale");
            s.Execute("evidence add " + g + "lantern/commit_log.txt idris.vale");
            s.Execute("evidence add " + g + "lantern/key_access.log LNT-K1");
            s.Execute("lantern revoke-key"); s.Execute("notify meridian"); s.Execute("notify harbour");
        }

        private static string FinishM06(TerminalSession s, string decision = "disclose", string verdict = "ghost-identified", string ghost = "idris.vale", string insider = "kbello", string affected = "meridian,harbour", string action = "revoke-and-disclose")
        {
            if (decision != null) s.Execute("lantern " + decision);
            return s.Execute("report --verdict " + verdict + " --ghost " + ghost + " --insider " + insider + " --affected " + affected + " --action " + action).Stdout;
        }

        private static string ServerRequest(string action, string profile, IEnumerable<string> certs, string mission = null, int attempt = 0, IEnumerable<TranscriptEntry> transcript = null, string difficulty = "Beginner", Dictionary<string, object> extra = null)
        {
            var d = new Dictionary<string, object> { { "action", action }, { "profile", profile }, { "certificates", (certs ?? new string[0]).Cast<object>().ToList() } };
            if (mission != null) d["missionId"] = mission;
            d["difficulty"] = difficulty; d["attemptId"] = attempt;
            d["transcript"] = (transcript ?? new TranscriptEntry[0]).Select(t => (object)new Dictionary<string, object>
                { { "k", t.Kind }, { "t", t.Text }, { "n", t.Npc ?? "" }, { "c", t.Conversation } }).ToList();
            if (extra != null) foreach (var kv in extra) d[kv.Key] = kv.Value;
            return Json.Serialize(d);
        }

        private static Dictionary<string, object> Parse(string json) { return (Dictionary<string, object>)Json.Parse(json); }

        private static string Verify(string json) { return ServerAuthority.Handle(json); }

        private static TerminalSession New(Difficulty d = Difficulty.Beginner)
        {
            return TerminalSession.ForMission(new Mission01UnknownLogin(), d);
        }

        private static void Run(string name, Action test)
        {
            try { test(); _passed++; Console.WriteLine("  PASS  " + name); }
            catch (Exception ex) { _failed++; Console.WriteLine("  FAIL  " + name + "\n        " + ex.Message.Replace("\n", "\n        ")); }
        }

        public static int Main()
        {
            Console.WriteLine("ZERO//DAY engine tests\n");

            Run("path normalisation", () =>
            {
                Eq("/home/x", VirtualFileSystem.Normalize("/home/analyst", "../x", "/home/analyst"), "..");
                Eq("/home/analyst/notes", VirtualFileSystem.Normalize("/", "~/notes", "/home/analyst"), "~");
                Eq("/", VirtualFileSystem.Normalize("/a", "../..", "/h"), "above root");
            });

            Run("parser: quotes, pipes, redirects, variables", () =>
            {
                Func<string, string> env = n => n == "USER" ? "analyst" : "";
                Func<string, List<string>> noGlob = t => new List<string>();
                var p = CommandLineParser.Parse("grep \"FAILED login\" a.log | wc -l >> out.txt", env, noGlob);
                Check(p.Error == null, "no error");
                Eq(2, p.Stages.Count, "stage count");
                Eq("FAILED login", p.Stages[0].Tokens[1], "quoted token");
                Eq("out.txt", p.Stages[1].RedirectPath, "redirect");
                Check(p.Stages[1].Append, "append");
                var q = CommandLineParser.Parse("echo 'a|b' \"$USER\" \\>", env, noGlob);
                Eq(1, q.Stages.Count, "single quoted pipe stays literal");
                Eq("a|b", q.Stages[0].Tokens[1], "single quotes");
                Eq("analyst", q.Stages[0].Tokens[2], "$USER");
                Check(CommandLineParser.Parse("echo 'oops", env, noGlob).Error != null, "unterminated quote");
                Check(CommandLineParser.Parse("ls |", env, noGlob).Error != null, "trailing pipe");
                Check(CommandLineParser.Parse("echo hi >", env, noGlob).Error != null, "missing redirect target");
            });

            Run("navigation: pwd, cd, ls", () =>
            {
                var s = New();
                Eq("/home/analyst", s.Execute("pwd").Stdout, "pwd");
                Check(s.Execute("cd /var/log").ExitCode == 0, "cd ok");
                Eq("/var/log", s.Execute("pwd").Stdout, "pwd after cd");
                Check(s.Execute("ls").Stdout.Contains("auth.log"), "ls shows auth.log");
                var bad = s.Execute("cd /nowhere");
                Eq(1, bad.ExitCode, "bad cd exit");
                Check(bad.Stderr.Contains("No such file or directory"), "bad cd message");
                s.Execute("cd");
                Eq("/home/analyst", s.Execute("pwd").Stdout, "cd home");
                Check(s.Execute("ls -l /var/log").Stdout.Contains("rw-r-----"), "ls -l shows permissions");
            });

            Run("permissions: shadow file is denied, hidden files respected", () =>
            {
                var s = New();
                var r = s.Execute("cat /etc/shadow");
                Eq(2, r.ExitCode, "exit code");
                Check(r.Stderr.Contains("Permission denied"), "denied message");
                Check(s.Execute("cat /var/log/auth.log").ExitCode == 0, "adm group can read auth.log");
            });

            Run("grep: count, case, invert, invalid regex, no match", () =>
            {
                var s = New();
                Eq("44", s.Execute("grep FAILED /var/log/auth.log | grep -c 203.0.113.47").Stdout, "attacker failed count");
                Eq("0", s.Execute("grep -c failed /var/log/auth.log").Stdout, "case-sensitive by default");
                Check(s.Execute("grep -ic failed /var/log/auth.log").Stdout != "0", "-i works");
                Eq(1, s.Execute("grep nosuchthing /var/log/auth.log").ExitCode, "no match exit 1");
                Eq(2, s.Execute("grep \"(\" /var/log/auth.log").ExitCode, "bad regex exit 2");
                Check(!s.Execute("grep -v FAILED /var/log/auth.log").Stdout.Contains("FAILED"), "-v");
            });

            Run("pipeline: top source address", () =>
            {
                var s = New();
                var r = s.Execute("grep FAILED /var/log/auth.log | grep -o \"src=[0-9.]*\" | sort | uniq -c | sort -rn | head -1");
                Check(r.Stdout.Contains("44 src=203.0.113.47"), "top attacker line, got: " + r.Stdout);
            });

            Run("redirection: > and >>", () =>
            {
                var s = New();
                s.Execute("grep SUCCESS /var/log/auth.log > ~/success.txt");
                int expected = s.Execute("grep -c SUCCESS /var/log/auth.log").Stdout == "" ? -1 : int.Parse(s.Execute("grep -c SUCCESS /var/log/auth.log").Stdout);
                Eq(expected.ToString(), s.Execute("wc -l ~/success.txt").Stdout.Trim().Split(' ')[0], "line count in file");
                s.Execute("echo note-one > ~/notes/a.txt");
                s.Execute("echo note-two >> ~/notes/a.txt");
                Eq("note-one\nnote-two", s.Execute("cat ~/notes/a.txt").Stdout, "append");
                var denied = s.Execute("echo x > /etc/passwd");
                Check(denied.Stderr.Contains("Permission denied"), "cannot overwrite /etc/passwd");
            });

            Run("variables, globbing, head/tail, cut, wc", () =>
            {
                var s = New();
                Eq("analyst", s.Execute("echo $USER").Stdout, "$USER");
                s.Execute("export CASE=M01");
                Eq("M01", s.Execute("echo $CASE").Stdout, "export");
                Eq("/var/log/auth.log", s.Execute("ls /var/log/*.log").Stdout, "glob");
                Eq(2, s.Execute("head -n 2 /var/log/auth.log").Stdout.Split('\n').Length, "head");
                Eq(1, s.Execute("tail -1 /var/log/auth.log").Stdout.Split('\n').Length, "tail -1");
                Eq("b", s.Execute("echo a,b,c | cut -d, -f2").Stdout, "cut");
                Eq("a,c", s.Execute("echo a,b,c | cut -d, -f1,3").Stdout, "cut multiple");
                Eq("3", s.Execute("echo \"one two three\" | wc -w").Stdout, "wc -w stdin");
            });

            Run("clear and history", () =>
            {
                var s = New();
                Check(s.Execute("clear").ClearScreen, "clear flag");
                Check(s.Execute("history").Stdout.Contains("clear"), "history");
            });

            Run("beginner vs advanced assistance", () =>
            {
                var b = New(Difficulty.Beginner).Execute("gerp FAILED x");
                Check(b.Stderr.Contains("Did you mean 'grep'?"), "beginner suggestion");
                var a = New(Difficulty.Advanced).Execute("gerp FAILED x");
                Check(!a.Stderr.Contains("Did you mean"), "advanced has no suggestion");
                Check(New(Difficulty.Beginner).Execute("help grep").Stdout.Contains("In plain words"), "beginner help has plain words");
                Check(!New(Difficulty.Advanced).Execute("help grep").Stdout.Contains("In plain words"), "advanced help is terse");
                Check(New(Difficulty.Beginner).Execute("cat /nope").Stderr.Contains("Tip:"), "beginner tip on failure");
                Check(!New(Difficulty.Advanced).Execute("cat /nope").Stderr.Contains("Tip:"), "no tip in advanced");
            });

            Run("tab completion", () =>
            {
                var s = New();
                Check(s.Complete("gre").Candidates.Contains("grep"), "command completion");
                Eq("/var/log/auth.log", s.Complete("cat /var/log/au").Common, "path completion");
                Check(s.Complete("cat /va").Candidates.Contains("/var/"), "directory gets a slash");
                Check(s.Complete("grep x file | so").Candidates.Contains("sort"), "completion after pipe");
            });

            Run("evidence: add, dedupe, list, remove, too-broad guard", () =>
            {
                var s = New();
                var add = s.Execute("evidence add /var/log/auth.log \"LOGIN SUCCESS user=dcarter src=203.0.113.47\" --note \"3am login\"");
                Check(add.Stdout.StartsWith("Added 1 evidence"), "added: " + add.Stdout + add.Stderr);
                Check(s.Execute("evidence add /var/log/auth.log \"LOGIN SUCCESS user=dcarter src=203.0.113.47\"").Stdout.Contains("already"), "dedupe");
                Check(s.Execute("evidence list").Stdout.Contains("3am login"), "note kept");
                Check(s.Execute("evidence add /var/log/auth.log .").Stderr.Contains("too broad"), "broad guard");
                Check(s.Execute("evidence add /var/log/auth.log zzzzz").ExitCode != 0, "no match fails");
                Check(s.Execute("evidence remove E-001").ExitCode == 0, "remove");
                Check(s.State.Evidence.Count == 0, "removed");
            });

            Run("hints are tracked", () =>
            {
                var s = New();
                var h = s.Execute("hint");
                Check(h.Stdout.Contains("auth.log"), "first hint points at the log");
                Eq(1, s.State.HintsUsed, "hint counter");
            });

            Run("report validation and single filing", () =>
            {
                var s = New();
                Check(s.Execute("report").ExitCode != 0, "needs options");
                Check(s.Execute("report --verdict nonsense --account a --ip 1.1.1.1 --action ignore").Stderr.Contains("Valid verdicts"), "bad verdict");
                Check(s.State.Result == null, "nothing filed after errors");
                s.Execute("report --verdict compromised --account dcarter --ip 203.0.113.47 --action reset-credentials");
                Check(s.State.Result != null, "filed");
                Check(s.Execute("report --verdict compromised --account dcarter --ip 203.0.113.47 --action reset-credentials").Stderr.Contains("already been filed"), "only once");
            });

            Run("mission 1: perfect investigation scores 100 and completes all objectives", () =>
            {
                var s = New();
                Eq(0, s.State.CompletedCount, "starts at zero");
                s.Execute("cat /var/log/auth.log");
                s.Execute("evidence add /var/log/auth.log \"FAILED.*src=203.0.113.47\"");
                s.Execute("evidence add /var/log/auth.log \"LOGIN SUCCESS user=dcarter src=203.0.113.47\"");
                s.Execute("evidence add /var/log/auth.log \"FILE ACCESS user=dcarter\"");
                s.Execute("grep 203.0.113.47 /srv/it/vpn_geo.csv");
                s.Execute("cat /srv/it/device_inventory.txt");
                s.Execute("cat /srv/security/badge_log.txt");
                Eq(6, s.State.CompletedCount, "six objectives before reporting");
                var r = s.Execute("report --verdict compromised --account dcarter --ip 203.0.113.47 --action reset-credentials");
                Eq(0, r.ExitCode, "report exit");
                Eq(100, s.State.Result.Score, "score");
                Check(s.State.Result.Passed, "passed");
                Eq("Excellent", s.State.Result.Rating, "rating");
                Eq(7, s.State.CompletedCount, "all seven objectives");
            });

            Run("mission 1: false accusation is penalised and fails", () =>
            {
                var s = New();
                s.Execute("report --verdict insider --account dcarter --ip 203.0.113.47 --action disable-account");
                var res = s.State.Result;
                Check(!res.Passed, "must not pass");
                Check(res.Feedback.Any(f => f.Contains("unsupported accusation")), "accusation feedback");
                Check(res.Feedback.Any(f => f.Contains("physical access")), "badge corroboration note");
                Eq(35, res.Score, "0 verdict + 10 + 10 + 15 action");
            });

            Run("session is sandboxed: unknown real-world commands do not exist", () =>
            {
                var s = New();
                foreach (var cmd in new[] { "bash", "sh", "curl", "rm -rf /", "perl -e 1", "pip install x", "node -e 1", "nc 1.1.1.1 80", "ssh x" })
                    Eq(127, s.Execute(cmd).ExitCode, cmd);
            });


            Run("json: round-trip with escapes, unicode, nesting, numbers", () =>
            {
                var d = new Dictionary<string, object>
                {
                    { "s", "quote\" back\\ nl\n tab\t \u00e9 \u4e2d" }, { "i", 42 }, { "neg", -7L }, { "f", 1.5 },
                    { "b", true }, { "n", null }, { "l", new List<object> { 1, "two", new List<object>() } },
                    { "o", new Dictionary<string, object> { { "k", "v" } } }
                };
                var back = (Dictionary<string, object>)Json.Parse(Json.Serialize(d));
                Eq(d["s"], back["s"], "string");
                Eq(42L, back["i"], "int"); Eq(-7L, back["neg"], "negative"); Eq(1.5, back["f"], "double");
                Eq(true, back["b"], "bool"); Check(back["n"] == null, "null");
                Eq(3, ((List<object>)back["l"]).Count, "list");
                Eq("v", ((Dictionary<string, object>)back["o"])["k"], "nested");
                foreach (var bad in new[] { "", "{", "{\"a\":}", "[1,2", "{\"a\" 1}", "\"abc", "nul", "{} extra" })
                {
                    bool threw = false;
                    try { Json.Parse(bad); } catch (FormatException) { threw = true; }
                    Check(threw, "malformed JSON rejected: [" + bad + "]");
                }
            });

            Run("save/load: full state survives a round trip", () =>
            {
                var s = New(Difficulty.Advanced);
                s.Execute("cd /var/log");
                s.Execute("export CASE=M01");
                s.Execute("grep SUCCESS auth.log > ~/success.txt");
                s.Execute("echo \"my note: \\\"quoted\\\" line\" > ~/notes/n.txt");
                s.Execute("evidence add /var/log/auth.log \"LOGIN SUCCESS user=dcarter src=203.0.113.47\" --note \"3am\"");
                s.Execute("hint");
                s.Execute("cat /srv/it/device_inventory.txt");
                string json = Json.Serialize(Json.Parse(SaveGame.Save(s)));   // must also be valid JSON
                string err;
                var l = SaveGame.Load(json, out err);
                Check(l != null, "load failed: " + err);
                Eq(Difficulty.Advanced, l.Mode, "difficulty");
                Eq("/var/log", l.Cwd, "cwd");
                Eq("M01", l.Env["CASE"], "env");
                Eq(s.Execute("cat ~/success.txt").Stdout, l.Execute("cat ~/success.txt").Stdout, "redirected file");
                Eq("my note: \"quoted\" line", l.Execute("cat ~/notes/n.txt").Stdout, "escaped content");
                Eq(1, l.State.Evidence.Count, "evidence");
                Eq("3am", l.State.Evidence[0].Note, "evidence note");
                Eq(1, l.State.HintsUsed, "hints");
                Eq(s.State.CompletedCount, l.State.CompletedCount, "objectives");
                Check(l.State.HasEvent("read:/srv/it/device_inventory.txt"), "events restored");
                Check(l.History.Count >= s.History.Count, "history restored");
                l.Execute("evidence add /var/log/auth.log \"FILE ACCESS user=dcarter\"");
                Eq("E-002", l.State.Evidence.Last().Id, "evidence ids continue without collision");
            });

            Run("save/load: a pristine session stores almost nothing and a filed report is kept", () =>
            {
                var s = New();
                Check(SaveGame.Save(s).Length < 2500, "pristine save is small");
                s.Execute("report --verdict compromised --account dcarter --ip 203.0.113.47 --action block-ip");
                string err;
                var l = SaveGame.Load(SaveGame.Save(s), out err);
                Check(l != null, err);
                Eq(s.State.Result.Score, l.State.Result.Score, "score kept");
                Check(l.Execute("report --verdict compromised --account dcarter --ip 203.0.113.47 --action reset-credentials").Stderr.Contains("already"), "cannot refile after load");
                Eq(s.State.Result.Feedback.Count, l.State.Result.Feedback.Count, "feedback kept");
            });

            Run("save/load: tampering, bad version, garbage and unknown mission are rejected cleanly", () =>
            {
                string good = SaveGame.Save(New()), err;
                Check(SaveGame.Load(good.Replace("Beginner", "Advanced"), out err) == null && err.Contains("integrity"), "tamper -> " + err);
                Check(SaveGame.Load(good.Replace("\"version\":1", "\"version\":99"), out err) == null && err.Contains("version"), "version -> " + err);
                Check(SaveGame.Load("not json at all", out err) == null && err.Contains("damaged"), "garbage -> " + err);
                Check(SaveGame.Load("", out err) == null && err.Contains("empty"), "empty -> " + err);
                Check(SaveGame.Load("[1,2,3]", out err) == null, "wrong shape");
                Check(SaveGame.Load("{\"version\":1}", out err) == null, "missing fields");
            });

            Run("file store: slots, atomic write, backup fallback", () =>
            {
                string dir = Path.Combine(Path.GetTempPath(), "zd-test-" + Guid.NewGuid().ToString("N"));
                try
                {
                    var store = new FileSaveStore(dir);
                    var s = New();
                    string err;
                    Check(SaveGame.LoadFromStore(store, "slot1", out err) == null && err.Contains("No save"), "missing slot");
                    SaveGame.SaveToStore(store, "slot1", s);
                    s.Execute("hint");
                    SaveGame.SaveToStore(store, "slot1", s);                         // creates .bak of the first save
                    Check(store.Exists("slot1.bak"), "backup created");
                    Eq(1, SaveGame.LoadFromStore(store, "slot1", out err).State.HintsUsed, "latest loads");
                    File.WriteAllText(Path.Combine(dir, "slot1.zdsave"), "corrupt!");   // simulate a damaged main file
                    var recovered = SaveGame.LoadFromStore(store, "slot1", out err);
                    Check(recovered != null, "recovered from backup");
                    Eq(0, recovered.State.HintsUsed, "backup holds the previous save");
                    bool threw = false;
                    try { store.Exists("../evil"); store.Write("..", "x"); } catch (ArgumentException) { threw = true; }
                    Check(threw, "path tricks rejected");
                    Check(!File.Exists(Path.Combine(dir, "..", "evil.zdsave")), "nothing written outside the save folder");
                }
                finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
            });


            Run("mission 2: tools - sha256sum, intel, urlcheck and headers behave", () =>
            {
                var s = TerminalSession.ForMission(new Mission02PerfectEmail(), Difficulty.Beginner);
                s.Execute("echo abc > ~/t.txt");
                Eq("edeaaff3f1774ad2888673770c6d64097e391bc362d7d6fb34982ddf0efd18cb  ~/t.txt".Replace("~/t.txt", "/home/analyst/t.txt"),
                   s.Execute("sha256sum /home/analyst/t.txt").Stdout, "known SHA-256 of 'abc\\n'");
                Check(s.Execute("intel nexussecurity-helpdesk.example").Stdout.Contains("MALICIOUS"), "intel hit");
                Check(s.Execute("intel example.org").Stdout.Contains("not proof it is safe"), "intel miss is honest about uncertainty");
                var u = s.Execute("urlcheck https://nexussecurity-helpdesk.example/login?uid=jlee");
                Check(u.Stdout.Contains("MALICIOUS") && u.Stdout.Contains("not visited"), "sandbox verdict");
                Check(s.Execute("urlcheck https://unknown.example/x").Stdout.Contains("UNKNOWN"), "unknown url");
                var h = s.Execute("headers /var/mail/inbox/m1002_jlee.eml").Stdout;
                Check(h.Contains("spf=fail") && !h.Contains("Verify here"), "headers only, no body");
                Check(s.Execute("headers /home/analyst/briefing.txt").ExitCode != 0, "non-email rejected");
                Check(s.Execute("grep -c spf=fail /var/mail/inbox/m1001_helpdesk.eml").Stdout == "0", "genuine mail has no spf failure");
            });

            Run("mission 2: quarantine moves files, rejects bad ids", () =>
            {
                var s = TerminalSession.ForMission(new Mission02PerfectEmail(), Difficulty.Beginner);
                Check(s.Execute("quarantine m1002").Stdout.Contains("Quarantined 1"), "quarantined");
                Check(!s.Execute("ls /var/mail/inbox").Stdout.Contains("m1002"), "gone from inbox");
                Check(s.Execute("ls /var/mail/quarantine").Stdout.Contains("m1002_jlee.eml"), "in quarantine");
                Check(s.Execute("quarantine m1002").Stderr.Contains("already quarantined"), "double quarantine");
                Check(s.Execute("quarantine m9999").Stderr.Contains("no such message"), "unknown id");
            });

            Run("mission 2: perfect investigation scores 100", () =>
            {
                var s = TerminalSession.ForMission(new Mission02PerfectEmail(), Difficulty.Advanced);
                Eq(0, s.State.CompletedCount, "starts at zero");
                s.Execute("cat /var/mail/inbox/m1002_jlee.eml");
                s.Execute("evidence add /var/mail/inbox/m1002_jlee.eml \"spf=fail\"");
                s.Execute("evidence add /var/mail/inbox/m1002_jlee.eml \"^From:\"");
                s.Execute("urlcheck https://nexussecurity-helpdesk.example/login?uid=jlee");
                string hash = s.Execute("sha256sum /var/mail/attachments/password_policy.docm").Stdout.Split(' ')[0];
                Check(s.Execute("intel " + hash).Stdout.Contains("MALICIOUS"), "attachment hash is known-bad");
                s.Execute("evidence add /srv/mail/click_log.txt credentials_submitted");
                s.Execute("evidence add /srv/mail/endpoint_events.log macro_enabled");
                s.Execute("quarantine m1002 m1003 m1004 m1005");
                Eq(7, s.State.CompletedCount, "seven objectives before reporting");
                var r = s.Execute("report --verdict phishing --domain nexussecurity-helpdesk.example --users jlee,pnwosu --action quarantine-and-reset");
                Eq(0, r.ExitCode, "report exit: " + r.Stderr);
                Eq(100, s.State.Result.Score, "score");
                Check(s.State.Result.Passed, "passed");
                Eq(8, s.State.CompletedCount, "all objectives");
            });

            Run("mission 2: quarantining the genuine notice and over-blaming are penalised", () =>
            {
                var s = TerminalSession.ForMission(new Mission02PerfectEmail(), Difficulty.Beginner);
                s.Execute("quarantine m1001 m1002 m1003 m1004 m1005");
                s.Execute("report --verdict phishing --domain nexussecurity-helpdesk.example --users jlee,pnwosu,tadeyemi,kbello --action quarantine-and-reset");
                var res = s.State.Result;
                // verdict 20 + domain 15 + users (20-10=10) + action 15 + containment (15-10=5) + evidence 0
                Eq(65, res.Score, "score");
                Check(res.Feedback.Any(f => f.Contains("GENUINE helpdesk")), "false-positive feedback");
                Check(res.Passed, "still passes on a correct verdict with score >= 60");
                var bad = TerminalSession.ForMission(new Mission02PerfectEmail(), Difficulty.Beginner);
                bad.Execute("report --verdict legitimate --domain nexussecurity.example --users nobody --action ignore");
                Check(!bad.State.Result.Passed && bad.State.Result.Score < 20, "calling it legitimate fails");
            });

            Run("mission 2: save/load keeps quarantined files out of the inbox; old saves still load", () =>
            {
                var s = TerminalSession.ForMission(new Mission02PerfectEmail(), Difficulty.Beginner);
                s.Execute("quarantine m1003");
                string err;
                var l = SaveGame.Load(SaveGame.Save(s), out err);
                Check(l != null, err);
                Check(!l.Execute("ls /var/mail/inbox").Stdout.Contains("m1003"), "still gone from inbox after load");
                Check(l.Execute("ls /var/mail/quarantine").Stdout.Contains("m1003_pnwosu.eml"), "still in quarantine after load");
                Check(l.State.HasEvent("quarantine:m1003"), "event kept");
                Eq(1, l.State.Events.Count(e => e.StartsWith("quarantine:")), "no phantom events");
                // a save written before 'deleted' existed must still load
                string json = SaveGame.Save(New());
                Check(SaveGame.Load(json, out err) != null, "m1 save loads: " + err);
            });

            Run("mission 2: report requires mission-specific fields", () =>
            {
                var s = TerminalSession.ForMission(new Mission02PerfectEmail(), Difficulty.Beginner);
                var r = s.Execute("report --verdict phishing --account x --ip 1.1.1.1 --action ignore");
                Check(r.ExitCode != 0 && r.Stderr.Contains("--domain") && r.Stderr.Contains("--users"), "usage names the right options: " + r.Stderr);
                Check(s.State.Result == null, "nothing filed");
            });

            Run("determinism: mission data is identical on every build, so pristine saves store no files", () =>
            {
                foreach (var m in new MissionDefinition[] { new Mission01UnknownLogin(), new Mission02PerfectEmail(), new Mission03SilentExecution(), new Mission04BlindSpot(), new Mission05Insider(), new Mission06GhostProtocol() })
                {
                    var a = m.BuildFileSystem(); var b = m.BuildFileSystem();
                    Eq(Json.Serialize(Flatten(a.Root)), Json.Serialize(Flatten(b.Root)), m.Id + " file systems match");
                    string save = SaveGame.Save(TerminalSession.ForMission(m, Difficulty.Beginner));
                    var payload = (Dictionary<string, object>)Json.Parse((string)((Dictionary<string, object>)Json.Parse(save))["payload"]);
                    Eq(0, ((List<object>)payload["files"]).Count, m.Id + " pristine save has no file diffs");
                    Eq(0, ((List<object>)payload["deleted"]).Count, m.Id + " pristine save has no deletions");
                }
            });


            Run("mission 3: wildcards work in any path segment (hash hunt across hosts)", () =>
            {
                var s = TerminalSession.ForMission(new Mission03SilentExecution(), Difficulty.Advanced);
                string h = Mission03SilentExecution.MalwareHash, d = "/srv/edr/hosts/";
                Eq(d + "DESKTOP-DV03/files.txt:0\n" + d + "DESKTOP-FN01/files.txt:1\n" + d + "DESKTOP-HR02/files.txt:0\n" + d + "SRV-FILE02/files.txt:1",
                   s.Execute("grep -c " + h + " /srv/edr/hosts/*/files.txt").Stdout, "hash appears on exactly two hosts");
                string byName = s.Execute("grep -c updater_svc /srv/edr/hosts/*/files.txt").Stdout;
                Check(byName.Contains("DESKTOP-HR02/files.txt:1"), "hunting by NAME also hits the harmless HR PC (false positive)");
                Eq(d + "DESKTOP-FN01/files.txt", s.Execute("ls /srv/edr/hosts/DESKTOP-F*/files.*").Stdout, "multi-segment ls");
                Eq("/var/log/auth.log", New().Execute("ls /var/*/auth.l?g").Stdout, "glob in a middle segment");
            });

            Run("mission 3: ps shows the parent/child chain and validates hosts", () =>
            {
                var s = TerminalSession.ForMission(new Mission03SilentExecution(), Difficulty.Beginner);
                var tree = s.Execute("ps --host DESKTOP-FN01 --tree").Stdout;
                Check(tree.Contains("\\_ invoice_viewer.exe"), "viewer is a child of explorer");
                Check(tree.Contains("      \\_ powershell.exe"), "powershell is a grandchild: " + tree);
                Check(tree.Contains("updater_svc.exe"), "service process present");
                Check(s.Execute("ps --host desktop-fn01").Stdout.StartsWith("PID"), "host names are case-insensitive, flat view");
                Check(s.Execute("ps").ExitCode == 2, "needs --host");
                Check(s.Execute("ps --host NOPE").Stderr.Contains("unknown host"), "unknown host");
                Check(s.Execute("ps --host DESKTOP-DV03 --tree").Stdout.Contains("explorer.exe"), "clean host works");
            });

            Run("mission 3: edr isolate / release / preserve, persisted through save and load", () =>
            {
                var s = TerminalSession.ForMission(new Mission03SilentExecution(), Difficulty.Beginner);
                Check(s.Execute("edr hosts").Stdout.Contains("online"), "hosts listed");
                Check(s.Execute("edr isolate DESKTOP-FN01").Stdout.Contains("isolated"), "isolate");
                Check(s.Execute("edr isolate DESKTOP-FN01").Stderr.Contains("already"), "double isolate");
                Check(s.Execute("edr hosts").Stdout.Contains("ISOLATED"), "status shown");
                Check(s.Execute("edr release SRV-FILE02").Stderr.Contains("not isolated"), "release needs isolation");
                Check(s.Execute("edr isolate BOGUS").Stderr.Contains("unknown host"), "unknown host");
                Check(s.Execute("edr preserve DESKTOP-FN01").Stdout.Contains("DESKTOP-FN01_triage.txt"), "preserve");
                Check(s.Execute("cat /srv/evidence/DESKTOP-FN01_triage.txt").Stdout.Contains("invoice_viewer.exe"), "triage package holds the data");
                string err;
                var l = SaveGame.Load(SaveGame.Save(s), out err);
                Check(l != null, err);
                Check(l.Execute("edr hosts").Stdout.Contains("ISOLATED"), "isolation survives load");
                Check(l.Execute("ls /srv/evidence").Stdout.Contains("DESKTOP-FN01_triage.txt"), "preserved file survives load");
                Check(l.Execute("edr release DESKTOP-FN01").Stdout.Contains("restored"), "release after load");
                Check(l.Execute("edr hosts").Stdout.Contains("online") && !l.Execute("edr hosts").Stdout.Contains("ISOLATED"), "released");
            });

            Run("mission 3: perfect investigation scores 100", () =>
            {
                var s = TerminalSession.ForMission(new Mission03SilentExecution(), Difficulty.Advanced);
                string h = Mission03SilentExecution.MalwareHash, d = "/srv/edr/hosts/";
                s.Execute("edr hosts");
                s.Execute("ps --host DESKTOP-FN01 --tree");
                Check(s.Execute("intel " + h).Stdout.Contains("MALICIOUS"), "intel confirms");
                s.Execute("evidence add " + d + "DESKTOP-FN01/files.txt " + h);
                s.Execute("evidence add " + d + "SRV-FILE02/files.txt " + h);
                s.Execute("evidence add " + d + "DESKTOP-FN01/telemetry.log dest=192.0.2.66");
                foreach (var host in new[] { "DESKTOP-FN01", "SRV-FILE02" }) { s.Execute("edr preserve " + host); s.Execute("edr isolate " + host); }
                Eq(6, s.State.CompletedCount, "six objectives before reporting");
                var r = s.Execute("report --verdict malware --hosts desktop-fn01,srv-file02 --hash " + h + " --c2 192.0.2.66:443 --action isolate-preserve-block");
                Eq(0, r.ExitCode, "exit: " + r.Stderr);
                Eq(100, s.State.Result.Score, "score");
                Check(s.State.Result.Passed, "passed");
            });

            Run("mission 3: name-based hunting and isolating a healthy PC are penalised", () =>
            {
                var s = TerminalSession.ForMission(new Mission03SilentExecution(), Difficulty.Beginner);
                foreach (var host in new[] { "DESKTOP-FN01", "SRV-FILE02" }) { s.Execute("edr preserve " + host); s.Execute("edr isolate " + host); }
                s.Execute("edr isolate DESKTOP-HR02");
                s.Execute("edr release DESKTOP-HR02");            // undoing it does not erase the outage
                s.Execute("report --verdict malware --hosts desktop-fn01,srv-file02,desktop-hr02 --hash " + Mission03SilentExecution.MalwareHash + " --c2 192.0.2.66 --action isolate-preserve-block");
                var res = s.State.Result;
                // verdict 15 + hosts (20-5=15) + hash 10 + c2 10 + action 10 + containment (15-10=5) + preserved 5 + evidence 0
                Eq(70, res.Score, "score");
                Check(res.Feedback.Any(f => f.Contains("healthy machine")), "isolation penalty explained");
                Check(res.Feedback.Any(f => f.Contains("same NAME")), "name-vs-hash lesson");
            });

            Run("mission 3: reimaging immediately destroys evidence and scores poorly", () =>
            {
                var s = TerminalSession.ForMission(new Mission03SilentExecution(), Difficulty.Beginner);
                s.Execute("report --verdict malware --hosts desktop-fn01,srv-file02 --hash " + Mission03SilentExecution.MalwareHash + " --c2 192.0.2.66 --action reimage-immediately");
                Eq(63, s.State.Result.Score, "15+25+10+10+3");
                Check(s.State.Result.Feedback.Any(f => f.Contains("destroys the evidence")), "evidence lesson");
                var fp = TerminalSession.ForMission(new Mission03SilentExecution(), Difficulty.Beginner);
                fp.Execute("report --verdict false-positive --hosts desktop-hr02 --hash x --c2 1.1.1.1 --action ignore");
                Check(!fp.State.Result.Passed, "false-positive verdict fails");
            });


            Run("view-model: typing, cursor editing, backspace/delete, control chars ignored", () =>
            {
                var vm = new TerminalViewModel(New());
                vm.InsertText("ecoh"); vm.Left(); vm.Left(); vm.Backspace(); vm.Insert('c');
                Eq("ecoh", vm.Input, "replace a character in the middle");
                vm.Home(); vm.Delete(); Eq("coh", vm.Input, "delete at start");
                vm.End(); vm.Insert('\n'); vm.Insert('\t'); vm.Insert((char)127); Eq("coh", vm.Input, "control characters ignored");
                vm.Backspace(); vm.Backspace(); vm.Backspace(); vm.Backspace(); Eq("", vm.Input, "backspace past start is safe");
                vm.InsertText("ls"); vm.Left(); vm.Insert('x'); Eq("lxs", vm.Input, "insert at cursor"); Eq(2, vm.Cursor, "cursor after insert");
            });

            Run("view-model: submit echoes the prompt, shows output and errors, clears, autosave hook fires", () =>
            {
                var vm = new TerminalViewModel(New());
                int fired = 0; vm.CommandExecuted += () => fired++;
                vm.InsertText("pwd"); vm.Submit();
                var plain = vm.Render(50, false, false);
                Check(plain.Contains("analyst@nexus-soc:~$ pwd") && plain.Contains("/home/analyst"), "echo + output");
                Eq("", vm.Input, "input cleared");
                vm.InsertText("cat /nope"); vm.Submit();
                Check(vm.Lines.Any(l => l.Kind == LineKind.Error && l.Text.Contains("No such file")), "error line kind");
                vm.Submit();                                   // empty line: echoes prompt only
                Eq(2, fired, "hook fires only for real commands");
                vm.InsertText("clear"); vm.Submit();
                Check(!vm.Render(50, false, false).Contains("/home/analyst"), "clear wipes the screen");
            });

            Run("view-model: history navigation keeps the draft", () =>
            {
                var vm = new TerminalViewModel(New());
                vm.InsertText("pwd"); vm.Submit(); vm.InsertText("whoami"); vm.Submit();
                vm.InsertText("ec"); vm.HistoryUp(); Eq("whoami", vm.Input, "last command");
                vm.HistoryUp(); Eq("pwd", vm.Input, "older");
                vm.HistoryUp(); Eq("pwd", vm.Input, "stays at oldest");
                vm.HistoryDown(); Eq("whoami", vm.Input, "newer");
                vm.HistoryDown(); Eq("ec", vm.Input, "draft restored");
                Eq(2, vm.Cursor, "cursor at end");
            });

            Run("view-model: tab completion - single, common prefix, listing, mid-line", () =>
            {
                var a = new TerminalViewModel(New());
                a.InsertText("whoa"); a.Tab(); Eq("whoami ", a.Input, "single candidate adds a space");
                var b = new TerminalViewModel(New());
                b.InsertText("cat /var/log/au"); b.Tab(); Eq("cat /var/log/auth.log ", b.Input, "path completion");
                var c = new TerminalViewModel(New());
                c.InsertText("h"); c.Tab();                                      // head, headers, help, hint, history ... common prefix is just "h"
                string listing = c.Render(50, false, false);
                Check(listing.Contains("head") && listing.Contains("history"), "ambiguous tab lists the options");
                Eq("h", c.Input, "input unchanged when there is no common progress");
                var d = new TerminalViewModel(New());
                d.InsertText("ls /v"); d.Tab(); Eq("ls /var/", d.Input, "directory completes with a slash and no space");
                var e = new TerminalViewModel(New());
                e.InsertText("cat /srv/it/vpn ok"); for (int i = 0; i < 3; i++) e.Left(); e.Tab();
                Eq("cat /srv/it/vpn_geo.csv  ok", e.Input, "text after the cursor is preserved");
            });

            Run("view-model: scrollback, line cap and version counter", () =>
            {
                var vm = new TerminalViewModel(New());
                for (int i = 0; i < 40; i++) { vm.InsertText("echo line" + i); vm.Submit(); }
                Check(vm.Render(5, false, false).Contains("line39") && !vm.Render(5, false, false).Contains("line10"), "shows only the tail");
                vm.ScrollBy(10);
                Check(vm.IsScrolled && vm.Render(5, false, false).Contains("scrolled back"), "scrolled indicator");
                Check(!vm.Render(5, false, false).Contains("line39"), "tail hidden while scrolled");
                vm.ScrollBy(-100); Check(!vm.IsScrolled, "scroll clamps at the bottom");
                vm.ScrollBy(10); vm.Insert('x'); Check(!vm.IsScrolled, "typing returns to the bottom");
                int before = vm.Version; vm.Left(); Check(vm.Version > before, "version changes so the UI knows to redraw");
                for (int i = 0; i < 1100; i++) { vm.InsertText("echo a"); vm.Submit(); }
                Check(vm.Lines.Count <= TerminalViewModel.MaxLines, "line cap");
            });

            Run("view-model: rich text is injection-safe and colours are applied", () =>
            {
                var vm = new TerminalViewModel(TerminalSession.ForMission(new Mission02PerfectEmail(), Difficulty.Beginner));
                vm.InsertText("headers /var/mail/inbox/m1002_jlee.eml"); vm.Submit();
                string rich = vm.Render(60, true, true);
                Check(rich.Contains("\u2039helpdesk@nexussecurity-helpdesk.example>"), "'<' in email data is neutralised");
                Check(!rich.Contains("<helpdesk"), "no raw angle bracket from data");
                Check(rich.Contains("<color=" + TerminalViewModel.PromptColor + ">"), "prompt coloured");
                Check(rich.Contains("<color=" + TerminalViewModel.SystemColor + ">|</color>"), "cursor drawn when on");
                Check(vm.Render(60, false, true).Contains("<color=" + TerminalViewModel.SystemColor + "> </color>"), "cursor hidden when blinking off");
                Check(!vm.Render(60, true, false).Contains("<color"), "plain mode has no markup");
                vm.InsertText("echo <b>bold</b>"); vm.Submit();
                Check(!vm.Render(60, true, true).Contains("<b>"), "user-typed tags cannot inject markup");
            });

            Run("view-model: objectives panel tracks progress and the filed report", () =>
            {
                var vm = new TerminalViewModel(New());
                Check(vm.RenderObjectives(false).Contains("OBJECTIVES  0/7") && vm.RenderObjectives(false).Contains("[ ] 1."), "initial");
                vm.InsertText("cat /var/log/auth.log"); vm.Submit();
                Check(vm.RenderObjectives(false).Contains("[x] 1.") && vm.RenderObjectives(false).Contains("OBJECTIVES  1/7"), "first objective ticks");
                vm.InsertText("report --verdict insider --account dcarter --ip 203.0.113.47 --action ignore"); vm.Submit();
                Check(vm.RenderObjectives(false).Contains("NOT PASSED"), "report result shown");
            });


            Run("story: trust is clamped, flags work, characters resolve", () =>
            {
                var st = new StoryState();
                Eq(0, st.GetTrust("maya"), "default trust");
                Eq(5, st.AddTrust("maya", 99), "upper clamp"); Eq(-5, st.AddTrust("elias", -99), "lower clamp");
                Eq("+3", StoryState.FormatTrust(3), "format +"); Eq("-2", StoryState.FormatTrust(-2), "format -"); Eq("0", StoryState.FormatTrust(0), "format 0");
                Check(!st.Has("x"), "flag starts unset"); st.Set("x"); Check(st.Has("x"), "flag");
                Eq("Maya Okafor", Characters.Get("maya").Name, "known character"); Check(!Characters.IsKnown("nobody"), "unknown");
            });

            Run("dialogue builder rejects broken graphs", () =>
            {
                bool a = false, b = false, c = false;
                try { new GraphBuilder("maya", "nope").Node("start").Say("hi").Build(); } catch (InvalidOperationException) { a = true; }
                try { new GraphBuilder("maya", "start").Node("start").Say("hi").Choice("x", "missing").Build(); } catch (InvalidOperationException) { b = true; }
                try { new GraphBuilder("maya", "start").Node("start").Build(); } catch (InvalidOperationException) { c = true; }
                Check(a && b && c, "missing start / missing target / empty node all rejected");
            });

            Run("dialogue: lead colleague per mission, unknown NPC is silent", () =>
            {
                Eq("maya", new Mission01UnknownLogin().LeadNpc, "M01 lead"); Eq("elias", new Mission02PerfectEmail().LeadNpc, "M02 lead");
                Eq("maya", new Mission03SilentExecution().LeadNpc, "M03 lead");
                Check(Talk("nobody", New()) == null, "unknown npc has no conversation");
                var r = Talk("maya", New());
                Check(r.Text.StartsWith("Good to see you, Trainee."), "greets the player by name: " + r.Text);
                Check(r.Text.Contains("Daniel Carter"), "mission-specific opening");
                Check(r.ChoiceTexts.Contains("Could I get a hint?") && !r.ChoiceTexts.Contains("What could I have done better?"), "active-mission choices only");
                var e = Talk("elias", TerminalSession.ForMission(new Mission02PerfectEmail(), Difficulty.Beginner));
                Check(e.Text.Contains("password expiry"), "Elias leads M02");
            });

            Run("dialogue: hint choice costs a hint and shows the real next-objective hint; progress reacts to state", () =>
            {
                var s = New();
                var r = Talk("maya", s);
                Check(Pick(r, "How am I doing?") && r.Text.Contains("barely started"), "no progress yet: " + r.Text);
                Pick(r, "Thanks.");
                Check(Pick(r, "Could I get a hint?"), "hint offered");
                Check(r.Text.Contains("/var/log/auth.log"), "hint text is the first objective's hint: " + r.Text);
                Eq(1, s.State.HintsUsed, "hint counted");
                Pick(r, "Got it.");
                s.Execute("cat /var/log/auth.log");
                var r2 = Talk("maya", s);
                Pick(r2, "How am I doing?");
                Check(r2.Text.Contains("1 of 7") && r2.Text.Contains("Next up: Collect evidence of the failed-login burst"), "progress reflects state: " + r2.Text);
                Check(Pick(r2, "Thanks.") && Pick(r2, "I'm good. Back to work.") && !r2.IsActive, "conversation can end");
            });

            Run("dialogue: accusing Daniel too early costs Maya's trust; not offered once the badge log is read", () =>
            {
                var s = New();
                var r = Talk("maya", s);
                Pick(r, "Do you think Daniel Carter did this?");
                Check(r.Text.Contains("I don't guess about colleagues"), "cautious answer before the badge log");
                Check(r.ChoiceTexts.Contains("Honestly, it looks like him."), "rash option offered");
                Pick(r, "Honestly, it looks like him.");
                Eq(-1, s.State.Story.GetTrust("maya"), "trust drops"); Check(s.State.Story.Has("suspected_carter"), "flag set");
                Check(r.Text.Contains("prove it or drop it"), "Maya pushes back");
                var s2 = New(); s2.Execute("cat /srv/security/badge_log.txt");
                var r2 = Talk("maya", s2);
                Pick(r2, "Do you think Daniel Carter did this?");
                Check(r2.Text.Contains("out of the building") && !r2.ChoiceTexts.Contains("Honestly, it looks like him."), "informed answer, no rash option");
            });

            Run("dialogue: debrief reflects the outcome and the story flags", () =>
            {
                var good = New(); PerfectM01(good);
                var r = Talk("maya", good);
                Check(r.Text.Contains("textbook") && r.Text.Contains("100"), "top-score debrief: " + r.Text);
                Eq(1, good.State.Story.GetTrust("maya"), "trust rewarded"); Check(good.State.Story.Has("protected_carter"), "protected_carter");
                Check(r.ChoiceTexts.Contains("What could I have done better?") && !r.ChoiceTexts.Contains("Could I get a hint?"), "debrief choices");
                var bad = New();
                bad.Execute("report --verdict insider --account dcarter --ip 203.0.113.47 --action disable-account");
                var rb = Talk("maya", bad);
                Check(rb.Text.Contains("accused Daniel without proof"), "accusation debrief: " + rb.Text);
                Eq(-2, bad.State.Story.GetTrust("maya"), "Maya's trust"); Eq(-1, bad.State.Story.GetTrust("elias"), "Elias's trust");
                Pick(rb, "What could I have done better?");
                Check(rb.Text.StartsWith("The biggest gap:") && rb.Text.Contains("Verdict wrong"), "feedback names the biggest gap: " + rb.Text);
            });

            Run("dialogue: the other colleague reacts to trust", () =>
            {
                var s = TerminalSession.ForMission(new Mission02PerfectEmail(), Difficulty.Beginner);
                Check(Talk("maya", s).Text.Contains("Elias Reed is your contact"), "points to the lead");
                s.State.Story.AddTrust("maya", 2); Check(Talk("maya", s).Text.Contains("good things"), "warm when trusted");
                s.State.Story.AddTrust("maya", -4); Check(Talk("maya", s).Text.Contains("your last call"), "cool when distrusted");
                var r = Talk("maya", s); Pick(r, "Any advice?");
                Check(r.Text.Contains("Slow down") && r.Text.Contains("headers"), "advice is sharper when distrusted: " + r.Text);
            });

            Run("story effects: each mission adjusts trust and flags from what the player actually did", () =>
            {
                var m2 = TerminalSession.ForMission(new Mission02PerfectEmail(), Difficulty.Beginner);
                m2.Execute("quarantine m1001");
                m2.Execute("report --verdict legitimate --domain x --users nobody --action ignore");
                Check(m2.State.Story.Has("quarantined_genuine"), "M02 flag"); Eq(-1, m2.State.Story.GetTrust("elias"), "M02 trust");
                var m3 = TerminalSession.ForMission(new Mission03SilentExecution(), Difficulty.Beginner);
                m3.Execute("report --verdict malware --hosts desktop-fn01,srv-file02 --hash " + Mission03SilentExecution.MalwareHash + " --c2 192.0.2.66 --action reimage-immediately");
                Check(m3.State.Story.Has("wiped_evidence"), "M03 flag"); Eq(-1, m3.State.Story.GetTrust("elias"), "M03 Elias");
                var hud = new TerminalViewModel(m3).RenderObjectives(false);
                Check(hud.Contains("Trust  Maya 0  Elias -1"), "HUD shows trust: " + hud);
            });

            Run("save/load: story state survives; saves from before the story system still load", () =>
            {
                var s = New();
                s.State.Story.PlayerName = "Ada"; s.State.Story.Set("suspected_carter"); s.State.Story.AddTrust("maya", -2); s.State.Story.AddTrust("elias", 3);
                string err; var l = SaveGame.Load(SaveGame.Save(s), out err);
                Check(l != null, err);
                Eq("Ada", l.State.Story.PlayerName, "name"); Check(l.State.Story.Has("suspected_carter"), "flag");
                Eq(-2, l.State.Story.GetTrust("maya"), "maya"); Eq(3, l.State.Story.GetTrust("elias"), "elias");
                Check(Talk("maya", l).Text.Contains("Ada"), "dialogue uses the restored name");
                // forge an old-format save: remove "story", recompute the checksum
                var env = (Dictionary<string, object>)Json.Parse(SaveGame.Save(s));
                var payload = (Dictionary<string, object>)Json.Parse((string)env["payload"]);
                payload.Remove("story");
                string pj = Json.Serialize(payload); env["payload"] = pj; env["checksum"] = TextUtil.Sha256Hex(pj);
                var old = SaveGame.Load(Json.Serialize(env), out err);
                Check(old != null, "old save loads: " + err); Eq("Trainee", old.State.Story.PlayerName, "defaults applied"); Eq(0, old.State.Story.GetTrust("maya"), "no trust");
            });

            Run("dialogue view: numbered choices, selection marker, safe markup", () =>
            {
                var r = Talk("maya", New());
                string plain = DialogueView.Render(r, 1, false);
                Check(plain.StartsWith("MAYA OKAFOR  -  Senior Security Analyst"), "speaker header");
                Check(plain.Contains("  1. Can you go over the brief again?") && plain.Contains("> 2. How am I doing?"), "numbering and marker: " + plain);
                Check(!plain.Contains("<color"), "plain has no markup");
                string rich = DialogueView.Render(r, 0, true);
                Check(rich.Contains("<color=" + TerminalViewModel.SystemColor + ">> 1."), "selected choice highlighted");
                var s = New(); s.State.Story.PlayerName = "<b>Eve</b>";
                Check(!DialogueView.Render(Talk("maya", s), 0, true).Contains("<b>"), "player-controlled text cannot inject markup");
            });

            Run("dialogue: every graph for every mission and colleague survives 600 random conversations", () =>
            {
                var rnd = new Random(7);
                int walked = 0;
                foreach (var m in new MissionDefinition[] { new Mission01UnknownLogin(), new Mission02PerfectEmail(), new Mission03SilentExecution(), new Mission04BlindSpot(), new Mission05Insider(), new Mission06GhostProtocol() })
                    foreach (var npc in new[] { "maya", "elias", "shaw" })
                        for (int game = 0; game < 100; game++)
                        {
                            var s = TerminalSession.ForMission(m, Difficulty.Beginner);
                            if (game % 3 == 0) s.Execute("report --verdict " + m.ValidVerdicts[0] + " " + string.Join(" ", m.ReportFields.Select(f => "--" + f + " x")) + " --action " + m.ValidActions[0]);
                            var r = Talk(npc, s);
                            for (int step = 0; step < 60 && r.IsActive; step++)
                            {
                                Check(r.Text.Length > 0 && !r.Text.Contains("{"), "text resolved, no raw template token: " + r.Text);
                                Check(r.ChoiceTexts.Count > 0, "never a dead end");
                                r.Choose(rnd.Next(r.ChoiceTexts.Count)); walked++;
                            }
                        }
                Check(walked > 1000, "walked " + walked + " steps");
            });


            Run("mission 4: pcap summary, flows and beacons tell the right story (and show the decoys)", () =>
            {
                var s = TerminalSession.ForMission(new Mission04BlindSpot(), Difficulty.Advanced);
                string cap = Mission04BlindSpot.Capture;
                var sum = s.Execute("pcap summary " + cap).Stdout;
                Check(sum.Contains("Start     : 2031-03-18 00:30") && sum.Contains("Protocols : "), "summary header: " + sum);
                Check(sum.Split('\n').SkipWhile(l => !l.StartsWith("Top talkers")).Skip(1).First().Contains("10.20.9.2 -> 198.51.100.50"), "biggest talker is the harmless backup");
                var flows = s.Execute("pcap flows " + cap).Stdout.Split('\n');
                Check(flows[1].StartsWith("10.20.9.2") && flows[1].Contains("198.51.100.50"), "largest flow is the backup: " + flows[1]);
                string beacons = s.Execute("pcap beacons " + cap).Stdout;
                var c2Rows = beacons.Split('\n').Where(l => l.Contains(Mission04BlindSpot.C2)).ToList();
                var c2Row = c2Rows.First(l => l.Contains(" small "));
                Check(c2Row.Contains("8443") && System.Text.RegularExpressions.Regex.IsMatch(c2Row, @"\b30[0-9]\b"), "small C2 records repeat every ~300 s: " + c2Row);
                Check(c2Rows.Any(l => l.Contains(" large ")), "the big uploads to the same server also show up as a regular pattern");
                Check(beacons.Split('\n').Any(l => l.Contains("198.51.100.80") && System.Text.RegularExpressions.Regex.IsMatch(l, @"\b60\b")), "monitoring heartbeat is also regular (benign decoy)");
                Check(flows.Skip(1).Any(l => l.StartsWith("198.51.100.90") && l.Contains(" 5 ")), "update downloads group into one flow of 5 records: " + string.Join("|", flows));
                Check(beacons.Contains("not proof of malice"), "tool warns that regular does not mean malicious");
                Check(s.Execute("pcap beacons " + cap + " --src 10.20.2.11").Stdout.Contains("No regular beaconing"), "filters apply to beacons");
            });

            Run("mission 4: pcap list filters and validation", () =>
            {
                var s = TerminalSession.ForMission(new Mission04BlindSpot(), Difficulty.Advanced);
                string cap = Mission04BlindSpot.Capture;
                string viaGrep = s.Execute("grep -c ,10.20.5.23,198.51.100.200, " + cap).Stdout;
                Eq(viaGrep, s.Execute("pcap list " + cap + " --src 10.20.5.23 --dst 198.51.100.200 --count").Stdout, "pcap filters agree with grep");
                Check(int.Parse(s.Execute("pcap list " + cap + " --contains cdn-sync.example --count").Stdout) > 60, "many tunnel queries");
                var big = s.Execute("pcap list " + cap + " --min-len 1000000 --host 10.20.5.23").Stdout;
                Check(big.Contains("TLS upload") && !big.Contains("backup"), "large records for one host: " + big);
                Check(s.Execute("pcap list " + cap + " --port 53 --proto udp --limit 3").Stdout.Split('\n').Length >= 3, "port/proto filters");
                Check(s.Execute("pcap list " + cap + " --limit 2").Stdout.Contains("more record(s)"), "truncation notice");
                Check(s.Execute("pcap list " + cap + " --src 9.9.9.9").Stdout.Contains("No records match"), "empty result is explained");
                Check(s.Execute("pcap list " + cap + " --port abc").ExitCode == 2, "bad number rejected");
                Check(s.Execute("pcap bogus " + cap).ExitCode == 2 && s.Execute("pcap summary").ExitCode == 2, "usage errors");
                Check(s.Execute("pcap summary /etc/passwd").Stderr.Contains("no capture records"), "non-capture file rejected");
                Check(s.Execute("pcap summary /nope").Stderr.Contains("No such file"), "missing file");
            });

            Run("mission 4: ss and ip read per-host files; netctl validates and records its actions", () =>
            {
                var s = TerminalSession.ForMission(new Mission04BlindSpot(), Difficulty.Beginner);
                Check(s.Execute("ss -tulnp --host 10.20.5.23").Stdout.Contains("svc_update"), "suspicious process owns the connection");
                Check(s.Execute("ss --host 10.20.9.2").Stdout.Contains("nightly_backup"), "backup host shows the real backup job");
                Check(s.Execute("ss --host 9.9.9.9").Stderr.Contains("unknown host") && s.Execute("ss").ExitCode == 2, "ss errors");
                Check(s.Execute("ip addr --host 10.20.5.23").Stdout.Contains("10.20.5.23/24"), "ip addr");
                Check(s.Execute("ip route --host 10.20.5.23").ExitCode == 2, "only 'ip addr' exists");
                Check(s.Execute("netctl block 10.20.5.23").Stderr.Contains("internal"), "cannot block an internal address");
                Check(s.Execute("netctl block 999.1.1.1").Stderr.Contains("valid IPv4") && s.Execute("netctl block abc").ExitCode == 1, "invalid IPs rejected");
                Check(s.Execute("netctl block 198.51.100.200").Stdout.Contains("blocked") && s.Execute("netctl block 198.51.100.200").Stderr.Contains("already"), "block, then duplicate");
                Check(s.Execute("netctl isolate 8.8.8.8").Stderr.Contains("unknown host"), "isolate needs a known host");
                Check(s.Execute("netctl sinkhole not_a_domain").ExitCode == 1 && s.Execute("netctl sinkhole t.cdn-sync.example").ExitCode == 0, "sinkhole validation");
                Check(s.Execute("netctl rule disable FW-999").Stderr.Contains("no such firewall rule"), "unknown rule");
                s.Execute("netctl rule disable FW-117");
                string status = s.Execute("netctl status").Stdout;
                Check(status.Contains("198.51.100.200") && status.Contains("t.cdn-sync.example") && status.Contains("fw-117"), "status lists actions: " + status);
                Check(s.Execute("netctl unblock 198.51.100.200").ExitCode == 0 && s.Execute("netctl rule enable fw-117").ExitCode == 0, "undo works");
                Check(s.Execute("netctl status").Stdout.Contains("Blocked addresses : (none)"), "status reflects undo");
                string err; var l = SaveGame.Load(SaveGame.Save(s), out err);
                Check(l != null && l.Execute("netctl status").Stdout.Contains("t.cdn-sync.example"), "actions survive save/load: " + err);
            });

            Run("mission 4: perfect investigation scores 100", () =>
            {
                var s = TerminalSession.ForMission(new Mission04BlindSpot(), Difficulty.Advanced);
                string cap = Mission04BlindSpot.Capture;
                s.Execute("pcap summary " + cap); s.Execute("pcap flows " + cap); s.Execute("cat /srv/net/known_services.txt");
                s.Execute("pcap beacons " + cap); Check(s.Execute("intel 198.51.100.200").Stdout.Contains("MALICIOUS"), "intel");
                s.Execute("evidence add " + cap + " \"01:03:12,10.20.5.23,198.51.100.200\"");
                Check(s.Execute("evidence add " + cap + " \"2031-03-18 01:4.*cdn-sync.example\"").Stdout.StartsWith("Added"), "dns slice fits the evidence cap");
                Check(s.Execute("evidence add " + cap + " \",8443,8[0-9]{6},TLS upload\"").Stdout.Contains("Added 6"), "all six upload records");
                s.Execute("ss --host 10.20.5.23"); s.Execute("evidence add /srv/net/firewall_rules.txt FW-117");
                Check(s.Execute("pcap list " + cap + " --contains cdn-sync.example").ExitCode == 0, "list still works");
                Eq(7, s.State.CompletedCount, "seven objectives before containment");
                s.Execute("netctl isolate 10.20.5.23"); s.Execute("netctl block 198.51.100.200"); s.Execute("netctl rule disable FW-117");
                Eq(8, s.State.CompletedCount, "containment done");
                var r = s.Execute("report --verdict exfiltration --host 10.20.5.23 --c2 198.51.100.200:8443 --start 01:03:12 --rule FW-117 --action isolate-block-close-rule");
                Eq(0, r.ExitCode, "report: " + r.Stderr);
                Eq(100, s.State.Result.Score, "score"); Check(s.State.Result.Passed, "passed");
                Eq(1, s.State.Story.GetTrust("elias"), "Elias trust"); Eq(1, s.State.Story.GetTrust("maya"), "Maya trust for a 90+ score");
            });

            Run("mission 4: blocking the backup is penalised even if undone; the backup verdict fails", () =>
            {
                var s = TerminalSession.ForMission(new Mission04BlindSpot(), Difficulty.Beginner);
                s.Execute("netctl isolate 10.20.5.23"); s.Execute("netctl block 198.51.100.200"); s.Execute("netctl rule disable fw-117");
                s.Execute("netctl block 198.51.100.50"); s.Execute("netctl unblock 198.51.100.50");
                s.Execute("report --verdict exfiltration --host ws-ops-23 --c2 198.51.100.200 --start 01:03 --rule fw-117 --action isolate-block-close-rule");
                // 10 + 15 + 15 + 10 + 10 + 10 + (15-10) + 0 evidence
                Eq(75, s.State.Result.Score, "score"); Check(s.State.Result.Feedback.Any(f => f.Contains("disrupted a legitimate service")), "penalty explained");
                Check(s.State.Story.Has("broke_production"), "story flag"); Eq(0, s.State.Story.GetTrust("elias"), "-1 for the outage, +1 for the pass");
                var bad = TerminalSession.ForMission(new Mission04BlindSpot(), Difficulty.Beginner);
                bad.Execute("report --verdict benign-backup --host 10.20.9.2 --c2 198.51.100.50 --start 02:00 --rule fw-101 --action ignore");
                Check(!bad.State.Result.Passed && bad.State.Result.Score == 0, "blaming the backup scores nothing");
            });

            Run("mission 4: Elias leads, reacts to what you have read, and punishes a rash choice", () =>
            {
                var s = TerminalSession.ForMission(new Mission04BlindSpot(), Difficulty.Beginner);
                var r = Talk("elias", s);
                Check(r.Text.Contains("infrastructure we don't recognise"), "opening: " + r.Text);
                Pick(r, "The backup is the biggest transfer. Is that the problem?");
                Check(r.Text.Contains("Check every large flow"), "before reading the list");
                Pick(r, "Understood."); s.Execute("cat /srv/net/known_services.txt");
                var r2 = Talk("elias", s); Pick(r2, "The backup is the biggest transfer. Is that the problem?");
                Check(r2.Text.Contains("backup is documented"), "after reading the list: " + r2.Text);
                Pick(r2, "Understood."); Pick(r2, "Why would a tiny periodic connection matter?");
                Pick(r2, "Just block the biggest talker.");
                Eq(-1, s.State.Story.GetTrust("elias"), "trust drops"); Check(r2.Text.Contains("nightly backup"), "Elias explains why: " + r2.Text);
                Check(Talk("maya", s).Text.Contains("Elias Reed is your contact") || Talk("maya", s).Text.Contains("last call") || Talk("maya", s).Text.Contains("good things"), "Maya is support");
            });


            Run("campaign: the ladder is well formed", () =>
            {
                var r = CareerLadder.Ranks;
                Eq(6, r.Count, "six ranks"); Eq("Cybersecurity Trainee", r[0].Title, "first rank"); Eq("Security Operations Manager", r[5].Title, "last rank");
                for (int i = 1; i < r.Count; i++)
                {
                    Check(r[i].MonthlySalary > r[i - 1].MonthlySalary, "salary rises with rank " + i);
                    Check(r[i].ToReach.Count >= 3, "rank " + i + " has real requirements");
                    Check(r[i].ToReach.Any(q => q.Id.StartsWith("cert:")) && r[i].ToReach.Any(q => q.Id.StartsWith("missions:") || q.Id.StartsWith("count:")), "needs BOTH certificates and practical missions");
                    Eq(r[i].ToReach.Count, r[i].ToReach.Select(q => q.Id).Distinct().Count(), "unique requirement ids");
                }
                Eq("Linux and Command Line", CareerLadder.CertName("linux-command-line"), "certificate names");
            });

            Run("campaign: missions unlock in order and report outcomes", () =>
            {
                var camp = Camp(); string err;
                Check(camp.IsUnlocked("M01") && !camp.IsUnlocked("M02"), "only M01 at the start");
                Check(camp.StartMission("M02", Difficulty.Beginner, out err) == null && err.Contains("locked: pass M01 first"), "locked: " + err);
                Check(camp.StartMission("M99", Difficulty.Beginner, out err) == null && err.Contains("Unknown"), "unknown mission");
                Eq("new", camp.StatusOf("M01"), "status new"); Eq("locked", camp.StatusOf("M03"), "status locked");
                var s = Start(camp, "M01"); PerfectM01(s);
                Check(camp.IsUnlocked("M02") && !camp.IsUnlocked("M03"), "passing M01 unlocks exactly M02");
                Eq("passed (best 100)", camp.StatusOf("M01"), "status passed");
                Eq("new", camp.StatusOf("M02"), "M02 is new");
            });

            Run("campaign: story and trust carry forward; attempts play on a copy; first pass pays once", () =>
            {
                var camp = Camp();
                var s1 = Start(camp, "M01");
                string out1 = s1.Execute("cat /var/log/auth.log").Stdout;
                PerfectM01(s1);
                Check(s1.State.Result != null, "report filed");
                Eq(1980, (int)camp.Profile.Balance, "1,800 salary + 180 performance bonus");
                Eq(1, camp.Profile.Story.GetTrust("maya"), "trust committed to the profile"); Check(camp.Profile.Story.Has("protected_carter"), "flag committed");
                var s2 = Start(camp, "M02");
                Eq(1, s2.State.Story.GetTrust("maya"), "next mission starts with the carried-over trust");
                Check(!object.ReferenceEquals(s2.State.Story, camp.Profile.Story), "but works on a copy");
                s2.State.Story.AddTrust("elias", 3);
                Eq(0, camp.Profile.Story.GetTrust("elias"), "profile untouched until the report is filed");
                var rep = PerfectM02(s2);
                Check(rep.Contains("CAREER") && rep.Contains("Pay: 1,800 credits + 180 performance bonus") && !rep.Contains("Next assignment unlocked: M0" + "2"), "report output: " + rep.Substring(rep.IndexOf("CAREER")));
                Check(rep.Contains("Next assignment unlocked: M03 - Silent Execution"), "next assignment announced");
                Eq(3960, (int)camp.Profile.Balance, "paid again for a different mission");
                Eq(4, s2.State.Story.GetTrust("elias"), "+3 manual +1 for passing"); Eq(4, camp.Profile.Story.GetTrust("elias"), "committed after the report");
            });

            Run("campaign: replays are practice - no pay, no trust farming, no new flags", () =>
            {
                var camp = Camp(); PerfectM01(Start(camp, "M01"));
                long balance = camp.Profile.Balance; int trust = camp.Profile.Story.GetTrust("maya");
                var again = Start(camp, "M01");
                again.Execute("report --verdict insider --account dcarter --ip 203.0.113.47 --action disable-account");
                Check(again.State.Story.Has("accused_carter"), "the replay itself does react to the choice");
                Eq(balance, camp.Profile.Balance, "no pay"); Eq(trust, camp.Profile.Story.GetTrust("maya"), "profile trust unchanged");
                Check(!camp.Profile.Story.Has("accused_carter"), "replay flags do not enter the record");
                var again2 = Start(camp, "M01"); PerfectM01(again2);
                Eq(balance, camp.Profile.Balance, "a second perfect run pays nothing");
                Eq(3, camp.Profile.Missions["M01"].Attempts, "every attempt is counted (first run + two replays)"); Eq(100, camp.Profile.Missions["M01"].BestScore, "best score kept");
                Check(camp.Profile.Log.Count == 3, "each recorded attempt is logged: " + camp.Profile.Log.Count);
            });

            Run("campaign: failing has lasting consequences; a later pass redeems them", () =>
            {
                var camp = Camp();
                var bad = Start(camp, "M01");
                var rep = bad.Execute("report --verdict insider --account dcarter --ip 203.0.113.47 --action disable-account").Stdout;
                Check(rep.Contains("Not passed: no pay") , "no pay for a fail");
                Eq(0, (int)camp.Profile.Balance, "no money"); Check(!camp.IsUnlocked("M02"), "M02 stays locked");
                Check(camp.Profile.Story.Has("accused_carter"), "the accusation is on record"); Eq(-2, camp.Profile.Story.GetTrust("maya"), "Maya's trust dropped");
                Eq("attempted (last 35)", camp.StatusOf("M01"), "status shows the attempt");
                var retry = Start(camp, "M01");
                Eq(-2, retry.State.Story.GetTrust("maya"), "the retry starts from the damaged trust");
                PerfectM01(retry);
                Check(camp.IsUnlocked("M02"), "passing unlocks M02"); Eq(-1, camp.Profile.Story.GetTrust("maya"), "-2 then +1: trust recovers only partly");
                Check(camp.Profile.Story.Has("accused_carter") && camp.Profile.Story.Has("protected_carter"), "both flags: the accusation was redeemed, not erased");
                Eq(2, camp.Profile.Missions["M01"].Attempts, "two attempts");
            });

            Run("campaign: promotion needs certificates AND missions AND conduct; offline promotions are provisional", () =>
            {
                var camp = Camp();
                PerfectM01(Start(camp, "M01")); PerfectM02(Start(camp, "M02"));
                var st = camp.Evaluate();
                Check(!st.Eligible && st.Next.Title == "Junior Security Analyst", "missions alone are not enough");
                var career = Start(camp, "M03").Execute("career").Stdout;
                Check(career.Contains("[ ] Academy certificate: Cybersecurity Foundations") && career.Contains("[x] Pass missions M01, M02") && career.Contains("cannot be verified offline"), "career screen: " + career);
                Check(camp.TryPromote().Contains("Not eligible") && camp.Profile.RankIndex == 0, "refused without the certificate");
                ((OfflineQualifications)camp.Qualifications).GrantAllForDevelopment = true;
                Check(camp.Evaluate().Eligible, "now eligible");
                var msg = camp.TryPromote();
                Check(msg.Contains("Promoted to Junior Security Analyst") && msg.Contains("PROVISIONAL") && camp.Profile.RankProvisional, "provisional promotion: " + msg);
                Check(camp.HudSummary().Contains("Junior Security Analyst (provisional)"), "HUD shows it");
                long before = camp.Profile.Balance; PerfectM03(Start(camp, "M03"));
                Eq(2860, (int)(camp.Profile.Balance - before), "new salary 2,600 + 260 bonus");
                Check(camp.TryPromote().Contains("Not eligible for Security Analyst"), "next rank still needs more");
                var auth = new CampaignManager(new CampaignProfile(), new AuthoritativeQuals());
                PerfectM01(Start(auth, "M01")); PerfectM02(Start(auth, "M02"));
                Check(auth.TryPromote().Contains("Promoted") && !auth.Profile.RankProvisional && !auth.TryPromote().Contains("PROVISIONAL"), "an authoritative provider gives a confirmed rank");
            });

            Run("campaign: an unresolved accusation blocks promotion until redeemed; money never matters", () =>
            {
                var p = new CampaignProfile();
                p.Missions["M01"] = new MissionRecord { Id = "M01", Passed = true, BestScore = 90, Attempts = 1 };
                p.Missions["M02"] = new MissionRecord { Id = "M02", Passed = true, BestScore = 90, Attempts = 1 };
                p.Story.Set("accused_carter"); p.Balance = 1000000;
                var camp = new CampaignManager(p, new OfflineQualifications { GrantAllForDevelopment = true });
                var st = camp.Evaluate();
                Check(!st.Eligible && st.Items.Count(i => !i.Value) == 1 && st.Items.First(i => !i.Value).Key.Description.Contains("accusation"), "only the conduct requirement fails");
                p.Story.Set("protected_carter"); Check(camp.Evaluate().Eligible, "redeemed");
                p.Story.Flags.Remove("protected_carter"); p.Story.Flags.Remove("accused_carter"); p.Missions["M02"].Passed = false;
                Check(!camp.Evaluate().Eligible, "a million credits cannot buy a missing mission");
                var top = new CampaignProfile { RankIndex = 5 };
                Check(new CampaignManager(top, new OfflineQualifications()).TryPromote().Contains("highest rank"), "no rank above the top");
            });

            Run("campaign: profile saves, rejects tampering and recovers from its backup", () =>
            {
                var camp = Camp(true);
                PerfectM01(Start(camp, "M01")); PerfectM02(Start(camp, "M02")); camp.TryPromote();
                camp.Profile.Story.PlayerName = "Ada";
                string json = CampaignSave.Save(camp.Profile), err;
                var l = CampaignSave.Load(json, out err);
                Check(l != null, err);
                Eq(camp.Profile.Balance, l.Balance, "balance"); Eq(1, l.RankIndex, "rank"); Check(l.RankProvisional, "provisional flag");
                Eq("Ada", l.Story.PlayerName, "name"); Eq(camp.Profile.Story.GetTrust("elias"), l.Story.GetTrust("elias"), "trust");
                Check(l.Passed("M01") && l.Passed("M02") && !l.Passed("M03"), "mission records"); Eq(camp.Profile.Log.Count, l.Log.Count, "log");
                Eq(camp.Profile.AttemptCounter, l.AttemptCounter, "attempt counter");
                Check(CampaignSave.Load(json.Replace("\"balance\\\":3960", "\"balance\\\":9999999"), out err) == null && err.Contains("integrity"), "edited balance detected: " + err);
                Check(CampaignSave.Load(json.Replace("\"version\":1", "\"version\":7"), out err) == null && err.Contains("version"), "version");
                Check(CampaignSave.Load("garbage", out err) == null && err.Contains("damaged"), "garbage"); Check(CampaignSave.Load("", out err) == null, "empty");
                var env = (Dictionary<string, object>)Json.Parse(json); var pl = (Dictionary<string, object>)Json.Parse((string)env["payload"]);
                pl["rank"] = 99; string pj = Json.Serialize(pl); env["payload"] = pj; env["checksum"] = TextUtil.Sha256Hex(pj);
                Check(CampaignSave.Load(Json.Serialize(env), out err) == null && err.Contains("invalid rank"), "forged rank with a valid checksum is still rejected: " + err);
                string dir = Path.Combine(Path.GetTempPath(), "zd-camp-" + Guid.NewGuid().ToString("N"));
                try
                {
                    var store = new FileSaveStore(dir);
                    Check(CampaignSave.LoadFromStore(store, out err) == null && err == null, "no profile yet is not an error");
                    CampaignSave.SaveToStore(store, camp.Profile); camp.Profile.Balance += 5; CampaignSave.SaveToStore(store, camp.Profile);
                    File.WriteAllText(Path.Combine(dir, "profile.zdsave"), "corrupt");
                    var rec = CampaignSave.LoadFromStore(store, out err);
                    Check(rec != null && rec.Balance == camp.Profile.Balance - 5, "recovered the previous profile from the backup");
                }
                finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
            });

            Run("campaign: a crash between the report and the profile save is recovered exactly once", () =>
            {
                var camp = Camp(); var s = Start(camp, "M01");
                string profileBefore = CampaignSave.Save(camp.Profile);          // saved when the mission started
                PerfectM01(s);
                string missionJson = SaveGame.Save(s);                            // the autosave has the filed report
                string err;
                var camp2 = new CampaignManager(CampaignSave.Load(profileBefore, out err), new OfflineQualifications());
                Check(!camp2.Profile.Passed("M01") && camp2.Profile.Balance == 0, "the old profile knows nothing yet");
                var restored = SaveGame.Load(missionJson, out err);
                Eq(1, restored.State.AttemptId, "attempt id survives the save");
                camp2.Attach(restored);
                Check(camp2.Profile.Passed("M01") && camp2.Profile.Balance == 1980, "result recorded on reload");
                camp2.Attach(restored); camp2.Attach(restored);
                Eq(1980, (int)camp2.Profile.Balance, "never paid twice"); Eq(1, camp2.Profile.Missions["M01"].Attempts, "never counted twice");
            });

            Run("campaign: terminal integration - career command, HUD, non-campaign sessions", () =>
            {
                var camp = Camp(); var s = Start(camp, "M01");
                var c = s.Execute("career").Stdout;
                Check(c.Contains("NEXUS CAREER RECORD") && c.Contains("M01") && c.Contains("locked") && c.Contains("Promotion to Junior Security Analyst"), "career screen: " + c);
                Check(s.Execute("career promote").Stdout.Contains("Not eligible"), "promote refused");
                Check(s.Execute("career bogus").ExitCode == 2, "usage");
                Check(new TerminalViewModel(s).RenderObjectives(false).Contains("Rank: Cybersecurity Trainee   Balance: 0 cr"), "HUD shows rank and balance");
                Check(New().Execute("career").Stdout.Contains("not available"), "a session outside the campaign says so");
                Check(New().Execute("report --verdict insider --account a --ip 1.1.1.1 --action ignore").Stdout.IndexOf("CAREER") < 0, "no career text without a campaign");
            });


            Run("timeline: merges logs in time order and filters by person and window", () =>
            {
                var s = TerminalSession.ForMission(new Mission05Insider(), Difficulty.Advanced);
                string d = "/srv/insider/", files = d + "group_changes.log " + d + "badge_log.txt " + d + "access_audit.log";
                var lines = s.Execute("timeline " + files + " --user kbello --limit 100").Stdout.Split('\n');
                Check(lines.Length >= 8, "kbello's events across three logs: " + lines.Length);
                Check(lines.Select(l => l.Substring(0, 19)).SequenceEqual(lines.Select(l => l.Substring(0, 19)).OrderBy(x => x, StringComparer.Ordinal)), "entries are in time order");
                Check(lines.Any(l => l.Contains("group_changes") && l.Contains("group-add")) && lines.Any(l => l.Contains("badge_log") && l.Contains("Side door")), "entries from different sources are interleaved");
                Check(!lines.Any(l => l.Contains("mokafor IN")), "--user keeps only that person");
                Eq(4, s.Execute("timeline " + files + " --user kbello --from \"2031-03-14 00:00\"").Stdout.Split('\n').Length, "window filter: two badge swipes and two file events on the 14th");
                Check(s.Execute("timeline " + files + " --user kbello --limit 2").Stdout.Contains("more entries"), "truncation notice");
                Check(s.Execute("timeline " + d + "badge_log.txt --contains \"after hours\" --limit 100").Stdout.Split('\n').Length == 4, "--contains");
                Check(s.Execute("timeline").ExitCode == 2 && s.Execute("timeline " + d + "badge_log.txt --from yesterday").ExitCode == 2, "usage and bad dates");
                Check(s.Execute("timeline /nope " + d + "badge_log.txt").Stderr.Contains("No such file") && s.Execute("timeline /etc/passwd").Stdout.Contains("No entries match"), "missing file reported, untimestamped file yields nothing");
                Check(s.State.Events.Count(e => e.StartsWith("timeline-src:")) >= 3, "sources recorded for the objective");
            });

            Run("iam: suspend, revoke, preserve and status behave and persist", () =>
            {
                var s = TerminalSession.ForMission(new Mission05Insider(), Difficulty.Beginner);
                Check(s.Execute("iam revoke kbello vault-readers").Stdout.Contains("removed"), "kbello is a member through the group-change log");
                Check(s.Execute("iam revoke kbello vault-readers").Stderr.Contains("already removed"), "no double revoke");
                Check(s.Execute("iam revoke mokafor vault-readers").Stderr.Contains("not a member"), "Maya was never in the vault group");
                Check(s.Execute("iam revoke dcarter vault-readers").ExitCode == 0, "Daniel is an authorised member, so it works (and would be a mistake)");
                Check(s.Execute("iam revoke kbello nonsense").Stderr.Contains("no such group") && s.Execute("iam suspend nobody").Stderr.Contains("unknown user"), "validation");
                Check(s.Execute("iam suspend kbello").Stdout.Contains("not a finding of guilt") && s.Execute("iam suspend kbello").Stderr.Contains("already"), "suspend");
                Check(s.Execute("iam restore jlee").Stderr.Contains("not suspended") && s.Execute("iam restore kbello").ExitCode == 0, "restore");
                Check(s.Execute("iam preserve kbello").Stdout.Contains("kbello_audit_snapshot.txt"), "preserve");
                string snap = s.Execute("cat /srv/evidence/kbello_audit_snapshot.txt").Stdout;
                Check(snap.Contains("Side door") && snap.Contains("target=kbello") && !snap.Contains("mokafor IN"), "snapshot holds only that person's activity");
                Check(s.Execute("iam status").Stdout.Contains("kbello") && s.Execute("iam").ExitCode == 2 && s.Execute("iam bogus x").ExitCode == 2, "status and usage");
                string err; var l = SaveGame.Load(SaveGame.Save(s), out err);
                Check(l != null && l.Execute("iam status").Stdout.Contains("revoke") == false && l.Execute("iam status").Stdout.Contains("kbello:vault-readers"), "actions survive save/load: " + err);
                Check(l.Execute("ls /srv/evidence").Stdout.Contains("kbello_audit_snapshot.txt"), "snapshot file survives");
            });

            Run("mission 5: perfect investigation scores 100 and records the story", () =>
            {
                var s = TerminalSession.ForMission(new Mission05Insider(), Difficulty.Advanced);
                Eq(0, s.State.CompletedCount, "starts at zero");
                var rep = PerfectM05(s);
                Check(rep.Contains("100/100"), "report: " + rep);
                Eq(100, s.State.Result.Score, "score"); Check(s.State.Result.Passed, "passed"); Eq(8, s.State.CompletedCount, "all objectives");
                Check(s.State.Story.Has("insider_caught"), "insider_caught flag"); Eq(1, s.State.Story.GetTrust("elias"), "Elias"); Eq(1, s.State.Story.GetTrust("shaw"), "Director Shaw is impressed by 90+");
            });

            Run("mission 5: accusing an innocent person, or suspending one, is punished", () =>
            {
                var s = TerminalSession.ForMission(new Mission05Insider(), Difficulty.Beginner);
                s.Execute("report --verdict insider --suspect mokafor --cleared dcarter --asset credentials.db --action confront-directly");
                var r = s.State.Result;
                Eq(27, r.Score, "10 verdict + 0 suspect + 7 cleared + 10 asset"); Check(!r.Passed, "fails");
                Check(r.Feedback.Any(f => f.Contains("WRONG PERSON")), "feedback"); Check(s.State.Story.Has("accused_innocent_m5"), "flag");
                Eq(-3, s.State.Story.GetTrust("maya"), "accusing Maya costs more with Maya"); Eq(-2, s.State.Story.GetTrust("elias"), "Elias");
                var t = TerminalSession.ForMission(new Mission05Insider(), Difficulty.Advanced);
                t.Execute("iam suspend dcarter"); t.Execute("iam restore dcarter");   // undone, but it happened
                var rep = PerfectM05(t);
                Eq(90, t.State.Result.Score, "containment 10 - 10 for suspending Daniel"); Check(t.State.Story.Has("suspended_innocent"), "flag");
                var c = TerminalSession.ForMission(new Mission05Insider(), Difficulty.Beginner);
                c.Execute("report --verdict external-only --suspect nobody --cleared kbello --asset x --action ignore");
                Check(c.State.Result.Score == 0 && c.State.Result.Feedback.Any(f => f.Contains("DESKTOP-KB01")), "calling it external-only and clearing the culprit scores nothing");
            });

            Run("mission 5 and 6: files adapt to the player's earlier decisions", () =>
            {
                var story = new StoryState(); story.Set("accused_carter");
                var m5 = TerminalSession.ForMission(new Mission05Insider(), Difficulty.Beginner, story);
                Check(m5.Execute("cat /srv/insider/hr_notes.txt").Stdout.Contains("administrative leave"), "Carter is on leave after the unproven accusation");
                story.Set("protected_carter");
                Check(!TerminalSession.ForMission(new Mission05Insider(), Difficulty.Beginner, story).Execute("cat /srv/insider/hr_notes.txt").Stdout.Contains("administrative leave"), "redeemed, so no such note");
                Check(!TerminalSession.ForMission(new Mission05Insider(), Difficulty.Beginner).Execute("cat /srv/insider/hr_notes.txt").Stdout.Contains("administrative leave"), "default story has no such note");
                var st = new StoryState(); st.Set("wiped_evidence"); st.Set("accused_innocent_m5"); st.AddTrust("elias", 3);
                string notes = TerminalSession.ForMission(new Mission06GhostProtocol(), Difficulty.Beginner, st).Execute("cat /srv/ghost/your_case_notes.txt").Stdout;
                Check(notes.Contains("wiped before preserving") && notes.Contains("accused an innocent colleague") && notes.Contains("Elias +3") && notes.Contains("back your recommendation"), "case notes reflect the decisions: " + notes);
                string err; var l = SaveGame.Load(SaveGame.Save(TerminalSession.ForMission(new Mission06GhostProtocol(), Difficulty.Beginner, st)), out err);
                Check(l != null && l.Execute("cat /srv/ghost/your_case_notes.txt").Stdout.Contains("wiped before preserving"), "personalised files survive save/load: " + err);
            });

            Run("ghost tools: pivot links the cluster and ignores commodity noise; notify and lantern are one-shot", () =>
            {
                var s = TerminalSession.ForMission(new Mission06GhostProtocol(), Difficulty.Advanced);
                var p = s.Execute("pivot 203.0.113.47").Stdout;
                Check(p.Contains("GHOST-7") && p.Contains("Also in cluster GHOST-7 (5)") && p.Contains("cdn-sync.example"), "pivot lists the other five indicators: " + p);
                Check(s.Execute("pivot 198.51.100.77").Stdout.Contains("commodity"), "the shared relay is not linked");
                Check(s.Execute("pivot 8.8.8.8").Stdout.Contains("not proof it is unrelated"), "unknown indicator is honest");
                Check(s.Execute("pivot").ExitCode == 2, "usage");
                Check(s.Execute("notify meridian").Stdout.Contains("First Meridian Bank") && s.Execute("notify meridian").Stderr.Contains("already"), "notify once");
                Check(s.Execute("notify nobody").Stderr.Contains("unknown partner"), "unknown partner");
                Check(s.Execute("lantern status").Stdout.Contains("ACTIVE (compromised)"), "key starts active");
                Check(s.Execute("lantern revoke-key").ExitCode == 0 && s.Execute("lantern revoke-key").ExitCode == 1 && s.Execute("lantern status").Stdout.Contains("REVOKED"), "revoke once");
                Check(s.Execute("lantern conceal").ExitCode == 0 && s.Execute("lantern disclose").Stderr.Contains("already been recorded"), "only one decision");
                var p2 = TerminalSession.ForMission(new Mission06GhostProtocol(), Difficulty.Advanced);
                Check(p2.Execute("cat /srv/ghost/lantern/README.txt").ExitCode == 0, "archive readable");
                Check(p2.Execute("lantern purge").Stdout.Contains("destroyed") && p2.Execute("cat /srv/ghost/lantern/README.txt").ExitCode != 0, "purge destroys it");
                Check(p2.Execute("lantern status").Stdout.Contains("DESTROYED"), "status shows it");
                string err; var l = SaveGame.Load(SaveGame.Save(p2), out err);
                Check(l != null && l.Execute("cat /srv/ghost/lantern/README.txt").ExitCode != 0 && l.Execute("lantern status").Stdout.Contains("purge"), "purge survives save/load: " + err);
            });

            Run("mission 6: a perfect finale scores 100 and resolves to PERFECT DEFENCE", () =>
            {
                var s = TerminalSession.ForMission(new Mission06GhostProtocol(), Difficulty.Advanced);
                s.State.Story.Set("insider_caught");
                PrepareM06(s);
                Eq(7, s.State.CompletedCount, "seven objectives before the decision");
                var rep = FinishM06(s);
                Check(rep.Contains("100/100"), "report: " + rep);
                Eq(100, s.State.Result.Score, "score"); Check(s.State.Result.Passed, "passed");
                Check(s.State.Story.Has("ending:" + Endings.PerfectDefence), "ending flag"); Eq(-1, s.State.Story.GetTrust("shaw"), "Shaw dislikes disclosure");
            });

            Run("endings: every one of the five is reachable and the precedence is right", () =>
            {
                Func<string> baseline = () => Endings.Resolve(false, true, true, true, 95, true, false, false, false);
                Eq(Endings.PerfectDefence, baseline(), "clean, honest, complete");
                Eq(Endings.FalseAccusation, Endings.Resolve(true, true, true, true, 100, true, false, false, false), "an innocent blamed beats a perfect score");
                Eq(Endings.GhostWins, Endings.Resolve(false, false, true, true, 40, false, false, false, false), "a failed finale loses");
                Eq(Endings.TheInsider, Endings.Resolve(false, true, false, true, 80, true, false, false, false), "traitor found, mastermind missed");
                Eq(Endings.ControlledCompromise, Endings.Resolve(false, true, true, true, 89, true, false, false, false), "score below 90");
                Eq(Endings.ControlledCompromise, Endings.Resolve(false, true, true, true, 100, false, false, false, false), "concealed");
                Eq(Endings.ControlledCompromise, Endings.Resolve(false, true, true, true, 100, true, true, false, false), "purged");
                Eq(Endings.ControlledCompromise, Endings.Resolve(false, true, true, true, 100, true, false, true, false), "false alarms to partners");
                Eq(Endings.ControlledCompromise, Endings.Resolve(false, true, true, true, 100, true, false, false, true), "earlier collateral damage");
                Eq(Endings.ControlledCompromise, Endings.Resolve(false, true, true, false, 100, true, false, false, false), "the insider was never caught");
                Eq(5, Endings.All.Count(), "five endings"); Check(Endings.All.All(e => Endings.Title(e) != "UNKNOWN" && Endings.Description(e).Length > 20), "all described");
            });

            Run("mission 6: choices lead to the other endings", () =>
            {
                Func<string, TerminalSession> fresh = decisionless => { var s = TerminalSession.ForMission(new Mission06GhostProtocol(), Difficulty.Advanced); s.State.Story.Set("insider_caught"); PrepareM06(s); return s; };
                var conceal = fresh(""); FinishM06(conceal, "conceal", action: "revoke-quietly");
                Check(conceal.State.Story.Has("ending:" + Endings.ControlledCompromise) && conceal.State.Result.Passed, "concealing gives a controlled compromise");
                Eq(2, conceal.State.Story.GetTrust("shaw"), "Shaw approves of silence");
                var purge = fresh(""); FinishM06(purge, "purge", action: "purge-and-revoke");
                Check(purge.State.Story.Has("ending:" + Endings.ControlledCompromise) && purge.State.Result.Feedback.Any(f => f.Contains("purged")), "purging costs the ending");
                var half = fresh(""); FinishM06(half, "disclose", verdict: "insider-only", ghost: "unknown");
                Check(half.State.Story.Has("ending:" + Endings.TheInsider) && half.State.Result.Passed, "insider caught, GHOST unnamed");
                var wrongMan = fresh(""); FinishM06(wrongMan, "disclose", ghost: "mokafor");
                Check(wrongMan.State.Story.Has("ending:" + Endings.FalseAccusation) && wrongMan.State.Result.Feedback.Any(f => f.Contains("WRONG PERSON")), "naming a colleague as GHOST");
                var alarm = fresh(""); alarm.Execute("notify kora"); FinishM06(alarm);
                Check(alarm.State.Story.Has("ending:" + Endings.ControlledCompromise) && alarm.State.Result.Feedback.Any(f => f.Contains("false alarm")), "a false alarm spoils perfection");
                var lost = TerminalSession.ForMission(new Mission06GhostProtocol(), Difficulty.Beginner);
                FinishM06(lost, null, "no-conclusion", "nobody", "nobody", "kora", "ignore");
                Check(lost.State.Story.Has("ending:" + Endings.GhostWins) && !lost.State.Result.Passed, "an empty report loses");
                var smear = TerminalSession.ForMission(new Mission06GhostProtocol(), Difficulty.Beginner);
                smear.State.Story.Set("accused_innocent_m5"); smear.State.Story.Set("insider_caught"); PrepareM06(smear); FinishM06(smear);
                Check(smear.State.Story.Has("ending:" + Endings.FalseAccusation), "an earlier false accusation still counts at the end");
                Eq(1, smear.State.Story.Flags.Count(f => f.StartsWith("ending:")), "exactly one ending flag");
            });

            Run("dialogue: Shaw leads the finale, argues for secrecy, and delivers the ending", () =>
            {
                var s = TerminalSession.ForMission(new Mission06GhostProtocol(), Difficulty.Beginner);
                var r = Talk("shaw", s);
                Check(r.Speaker.Name == "Director Evelyn Shaw" && r.Text.Contains("one operation"), "Shaw briefs the finale: " + r.Text);
                Pick(r, "What exactly is LANTERN?"); Check(r.Text.Contains("Read the archive"), "before reading the archive");
                Pick(r, "Understood."); s.Execute("cat /srv/ghost/lantern/README.txt");
                var r2 = Talk("shaw", s); Pick(r2, "What exactly is LANTERN?"); Check(r2.Text.Contains("You have read it"), "after reading it");
                Pick(r2, "Understood."); Pick(r2, "Should we tell the partners the truth?");
                Check(r2.Text.Contains("keep this quiet"), "Shaw argues for secrecy");
                Pick(r2, "I'll disclose it anyway."); Eq(-1, s.State.Story.GetTrust("shaw"), "defying Shaw costs trust"); Check(s.State.Story.Has("defied_shaw"), "flag");
                var m5 = TerminalSession.ForMission(new Mission05Insider(), Difficulty.Beginner);
                Check(Talk("elias", m5).Text.Contains("Someone inside helped the attacker"), "Elias leads M05");
                Check(Talk("maya", m5).Text.Contains("looking at me") && Talk("shaw", m5).Text.Contains("Bring me evidence"), "Maya and Shaw react as people under or above suspicion");
                var e = Talk("elias", m5); Pick(e, "Maya guards the secret archive. Should I be suspicious of her?"); Pick(e, "Suspect her anyway.");
                Eq(-1, m5.State.Story.GetTrust("maya"), "suspecting Maya without cause costs her trust"); Check(e.Text.Contains("permissions.csv"), "Elias warns you");
                var fin = TerminalSession.ForMission(new Mission06GhostProtocol(), Difficulty.Advanced); fin.State.Story.Set("insider_caught"); PrepareM06(fin); FinishM06(fin);
                var d = Talk("shaw", fin);
                Check(d.Text.Contains("[ENDING: PERFECT DEFENCE]") && d.Text.Contains("100"), "debrief names the ending: " + d.Text);
            });

            Run("campaign: all six missions in order lead to PERFECT DEFENCE, the Senior rank and a visible outcome", () =>
            {
                var camp = Camp(true);
                var order = CampaignManager.MissionOrder();
                Eq("M01,M02,M03,M04,M05,M06", string.Join(",", order), "six missions");
                PerfectM01(Start(camp, "M01")); PerfectM02(Start(camp, "M02")); PerfectM03(Start(camp, "M03")); PerfectM04(Start(camp, "M04"));
                Check(!camp.IsUnlocked("M06") && camp.IsUnlocked("M05"), "M06 stays locked until M05 is passed");
                var m5 = Start(camp, "M05"); PerfectM05(m5);
                Check(camp.Profile.Story.Has("insider_caught"), "M05 committed");
                var m6 = Start(camp, "M06");
                Check(m6.Execute("cat /srv/ghost/your_case_notes.txt").Stdout.Contains("You caught the insider by the book") && m6.Execute("cat /srv/ghost/your_case_notes.txt").Stdout.Contains("protected Daniel Carter"), "the finale knows what you did");
                PrepareM06(m6); var rep = FinishM06(m6);
                Check(rep.Contains("Pay:") && rep.Contains("CAREER"), "career text on the finale: " + rep);
                Eq(Endings.PerfectDefence, camp.Profile.EndingId, "ending recorded in the profile");
                var career = m6.Execute("career").Stdout;
                Check(career.Contains("Campaign outcome: PERFECT DEFENCE") && career.Contains("M06  Ghost Protocol"), "career screen: " + career);
                while (camp.TryPromote().StartsWith("Promoted")) { }
                Eq(3, camp.Profile.RankIndex, "Junior, Analyst and Senior are all reachable now that M05 and M06 exist; IR Specialist needs 8 missions");
                Check(camp.Profile.Passed("M05") && camp.Profile.Passed("M06") && camp.Profile.PassedCount == 6, "records");
                string err; var l = CampaignSave.Load(CampaignSave.Save(camp.Profile), out err);
                Check(l != null && l.EndingId == Endings.PerfectDefence, "the ending is saved with the profile: " + err);
            });


            Run("transcript: commands and dialogue choices are recorded, and survive save/load", () =>
            {
                var s = New();
                s.Execute("pwd"); s.Execute("   "); s.Execute("cat /var/log/auth.log | head -2");
                var r = Talk("maya", s); Pick(r, "Could I get a hint?"); Pick(r, "Got it.");
                var r2 = Talk("elias", s); Pick(r2, "Any advice?");
                var t = s.State.Transcript;
                Eq(5, t.Count, "two commands + two replies to Maya + one to Elias (the blank line is not recorded)");
                Eq("cmd", t[0].Kind, "first is a command"); Eq("talk", t[2].Kind, "then a reply"); Eq("maya", t[2].Npc, "who said it");
                Check(t[2].Conversation == t[3].Conversation && t[3].Conversation != t[4].Conversation, "replies are grouped per conversation");
                string err; var l = SaveGame.Load(SaveGame.Save(s), out err);
                Check(l != null && l.State.Transcript.Count == 5 && l.State.Transcript[4].Text == "Any advice?" && l.State.Transcript[4].Npc == "elias", "transcript persists: " + err);
                l.Execute("pwd"); Eq(6, l.State.Transcript.Count, "and keeps growing after a load");
                Check(l.State.NextConversationId == s.State.NextConversationId, "conversation numbering continues");
            });

            Run("server: replaying a recorded attempt reproduces the client's result and profile exactly", () =>
            {
                var camp = Camp(); var s = Start(camp, "M01");
                var talk = Talk("maya", s); Pick(talk, "Do you think Daniel Carter did this?"); Pick(talk, "Honestly, it looks like him."); Pick(talk, "Understood.");
                var hint = Talk("maya", s); Pick(hint, "Could I get a hint?");
                PerfectM01(s);
                string localProfile = CampaignSave.Save(camp.Profile);
                var resp = Parse(Verify(ServerRequest("submit-attempt", null, null, "M01", 1, s.State.Transcript, extra: new Dictionary<string, object> { { "score", 100 }, { "passed", true } })));
                Check((bool)resp["ok"], "server accepted: " + (resp.ContainsKey("error") ? resp["error"] : ""));
                var result = (Dictionary<string, object>)resp["result"];
                Eq(100, (int)Convert.ToInt64(result["score"]), "the server computed the score itself"); Check((bool)result["passed"], "passed");
                Check(((List<object>)result["feedback"]).Cast<string>().Any(f => f.Contains("Hints used: 1")), "the dialogue hint was replayed too");
                Eq(localProfile, (string)resp["profile"], "the server's profile is byte-identical to the client's");
                var sum = (Dictionary<string, object>)resp["summary"];
                Eq(1980, (int)Convert.ToInt64(sum["balance"]), "pay"); Eq("Cybersecurity Trainee", (string)sum["rank"], "rank");
                string err; var p = CampaignSave.Load((string)resp["profile"], out err);
                Eq(0, p.Story.GetTrust("maya"), "-1 from the rash reply, +1 for passing"); Check(p.Story.Has("suspected_carter") && p.Story.Has("protected_carter"), "story flags replayed");
            });

            Run("server: forged, replayed, out-of-order and malformed submissions are rejected", () =>
            {
                var camp = Camp(); var s = Start(camp, "M01"); PerfectM01(s);
                var good = s.State.Transcript;
                Func<string, bool> rejected = json => !(bool)Parse(json)["ok"];
                Func<string, string> err = json => (string)Parse(json)["error"];
                var first = Verify(ServerRequest("submit-attempt", null, null, "M01", 1, good));
                Check(!rejected(first), "baseline accepted");
                string updated = (string)Parse(first)["profile"];
                var again = Verify(ServerRequest("submit-attempt", updated, null, "M01", 1, good));
                Check(rejected(again) && err(again).Contains("next open attempt"), "the same attempt cannot be submitted twice: " + err(again));
                Check(err(Verify(ServerRequest("submit-attempt", null, null, "M01", 5, good))).Contains("expected 1"), "attempt numbers cannot be skipped");
                Check(err(Verify(ServerRequest("submit-attempt", null, null, "M02", 1, good))).Contains("locked"), "a locked mission cannot be submitted");
                Check(err(Verify(ServerRequest("submit-attempt", null, null, "M99", 1, good))).Contains("Unknown"), "unknown mission");
                Check(err(Verify(ServerRequest("submit-attempt", null, null, "M01", 1, new[] { new TranscriptEntry { Kind = "cmd", Text = "pwd" } }))).Contains("never files a report"), "no report, no result");
                Check(err(Verify(ServerRequest("submit-attempt", null, null, "M01", 1, new[] { new TranscriptEntry { Kind = "talk", Npc = "maya", Conversation = 1, Text = "Give me a perfect score." } }))).Contains("not an available reply"), "invented dialogue");
                Check(err(Verify(ServerRequest("submit-attempt", null, null, "M01", 1, new[] { new TranscriptEntry { Kind = "talk", Npc = "nobody", Conversation = 1, Text = "x" } }))).Contains("nothing to say"), "unknown colleague");
                Check(err(Verify(ServerRequest("submit-attempt", null, null, "M01", 1, new[] { new TranscriptEntry { Kind = "magic", Text = "x" } }))).Contains("Unknown transcript entry"), "unknown entry kind");
                Check(err(Verify(ServerRequest("submit-attempt", null, null, "M01", 1, Enumerable.Repeat(new TranscriptEntry { Kind = "cmd", Text = "pwd" }, 3001)))).Contains("too long"), "oversized transcript");
                Check(err(Verify(ServerRequest("submit-attempt", null, null, "M01", 1, new[] { new TranscriptEntry { Kind = "cmd", Text = new string('x', 601) } }))).Contains("too long"), "oversized entry");
                Check(err(Verify(ServerRequest("submit-attempt", null, null, "M01", 1, good, difficulty: "Godlike"))).Contains("difficulty"), "bad difficulty");
                string tampered = updated.Replace("\"version\":1", "\"version\":1").Replace("1980", "9999980");
                Check(err(Verify(ServerRequest("career", tampered, null))).Contains("integrity"), "an edited profile is refused: " + err(Verify(ServerRequest("career", tampered, null))));
                Check(rejected(Verify("not json")) && rejected(Verify("[1,2]")) && err(Verify("{\"action\":\"fly\"}")).Contains("Unknown action"), "malformed requests");
                var passthrough = Verify(ServerRequest("submit-attempt", null, null, "M01", 1, good));
                Check(!rejected(passthrough), "good transcripts still pass after all those rejections");
            });

            Run("server: promotion uses the certificates the SERVER holds, and a server promotion is confirmed", () =>
            {
                var camp = Camp(); var s1 = Start(camp, "M01"); PerfectM01(s1); var s2 = Start(camp, "M02"); PerfectM02(s2);
                string p1 = (string)Parse(Verify(ServerRequest("submit-attempt", null, null, "M01", 1, s1.State.Transcript)))["profile"];
                var r2 = Parse(Verify(ServerRequest("submit-attempt", p1, null, "M02", 2, s2.State.Transcript)));
                Check((bool)r2["ok"], "second mission accepted: " + (r2.ContainsKey("error") ? r2["error"] : ""));
                string p2 = (string)r2["profile"];
                var none = Parse(Verify(ServerRequest("promote", p2, new string[0])));
                Check(((string)none["message"]).Contains("Not eligible") && ((string)none["message"]).Contains("Academy certificate"), "no certificate, no promotion: " + none["message"]);
                var yes = Parse(Verify(ServerRequest("promote", p2, new[] { "cybersecurity-foundations" })));
                var sum = (Dictionary<string, object>)yes["summary"];
                Check(((string)yes["message"]).StartsWith("Promoted to Junior Security Analyst") && !((string)yes["message"]).Contains("PROVISIONAL"), "confirmed promotion: " + yes["message"]);
                Eq("Junior Security Analyst", (string)sum["rank"], "rank"); Check(!(bool)sum["provisional"], "not provisional");
                var career = Parse(Verify(ServerRequest("career", (string)yes["profile"], new[] { "cybersecurity-foundations" })));
                Check(((string)career["career"]).Contains("Junior Security Analyst") && !((string)career["career"]).Contains("cannot be verified offline"), "career screen is authoritative");
            });


            Run("campaign: online play never promotes locally - it asks the server", () =>
            {
                var camp = Camp(true); camp.RemotePromotion = true;
                int asked = 0; camp.PromotionRequested += () => asked++;
                Check(camp.TryPromote().Contains("Not eligible") && asked == 0, "not eligible: nothing is asked");
                PerfectM01(Start(camp, "M01")); PerfectM02(Start(camp, "M02"));
                var msg = camp.TryPromote();
                Check(msg.Contains("Asking the NEXUS server") && asked == 1 && camp.Profile.RankIndex == 0, "eligible: asks the server and does not promote itself: " + msg);
                var other = new CampaignProfile { RankIndex = 1 };
                camp.ReplaceProfile(other); Eq(1, camp.Profile.RankIndex, "the server's profile replaces the local one");
            });


            Run("server: start-attempt hands out the next attempt number and refuses locked or unknown missions", () =>
            {
                var ok = Parse(Verify(ServerRequest("start-attempt", null, null, "M01")));
                Check((bool)ok["ok"] && (int)Convert.ToInt64(ok["attemptId"]) == 1, "first attempt is number 1");
                Check(((string)Parse(Verify(ServerRequest("start-attempt", null, null, "M02")))["error"]).Contains("locked"), "M02 is locked at the start");
                Check(((string)Parse(Verify(ServerRequest("start-attempt", null, null, "M77")))["error"]).Contains("Unknown"), "unknown mission");
                Check(((string)Parse(Verify(ServerRequest("start-attempt", null, null, "M01", difficulty: "Easy")))["error"]).Contains("difficulty"), "bad difficulty");
                var camp = Camp(); var s = Start(camp, "M01"); PerfectM01(s);
                string p1 = (string)Parse(Verify(ServerRequest("submit-attempt", null, null, "M01", 1, s.State.Transcript)))["profile"];
                var next = Parse(Verify(ServerRequest("start-attempt", p1, null, "M02")));
                Check((bool)next["ok"] && (int)Convert.ToInt64(next["attemptId"]) == 2, "after passing M01 the next attempt is 2 and M02 is open");
            });

            RunTrainingTests();

            Console.WriteLine("\n" + _passed + " passed, " + _failed + " failed");
            return _failed == 0 ? 0 : 1;
        }
    }
}
