using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using ZeroDay.Engine.Campaign;
using ZeroDay.Engine.Core;
using ZeroDay.Engine.Missions;
using ZeroDay.Engine.Training;

namespace ZeroDay.Engine.Tests
{
    public static partial class Program
    {
        private static readonly Dictionary<string, string[]> LabSolutions = new Dictionary<string, string[]>
        {
            { "linux-01", new[] { "pwd", "ls", "cd logs", "head server.log" } },
            { "linux-02", new[] { "grep FAILED logs/server.log", "grep -c FAILED logs/server.log", "grep FAILED logs/server.log | grep -o \"src=[0-9.]*\" | sort | uniq -c | sort -rn" } },
            { "linux-03", new[] { "grep FAILED logs/server.log > evidence/failed.txt", "echo \"203.0.113.50 is the attacker\" >> evidence/notes.txt", "cat evidence/notes.txt" } },
            { "ps-01", new[] { "Get-Location", "Get-ChildItem", "Get-ChildItem -Path logs", "Get-Content -Path logs/server.log -TotalCount 5" } },
            { "ps-02", new[] { "Select-String -Pattern FAILED -Path logs/server.log", "Get-Content logs/server.log | Select-String FAILED | Measure-Object", "Get-Content logs/server.log | Where-Object { $_ -match '203.0.113.50' }", "Get-FileHash -Path logs/server.log" } },
            { "net-01", new[] { "pcap summary net/capture.csv", "pcap flows net/capture.csv", "pcap beacons net/capture.csv", "pcap list net/capture.csv --dst 198.51.100.77" } },
            { "py-01", new[] { "python -c \"print(6 * 7)\"", "python -c \"host = 'WS-014'; print(host.lower())\"", "python -c \"for h in ['WS-1', 'WS-2', 'WS-3']: print('checking', h)\"" } },
            { "py-02", new[] { "cat scripts/count.py", "python scripts/count.py", "python -c \"lines = open('logs/server.log').read().splitlines(); print(len([x for x in lines if '203.0.113.50' in x]))\"" } },
            { "py-03", new[] { "python scripts/tally.py", "python -c \"def risky(n):\\n    return n > 5\\nprint(risky(12), risky(2))\"" } },
        };

        private static void RunLabTests()
        {
            RunPythonTests();

            Run("lab: every lesson has a verified solution that completes it, teaches on the way, and uses only the simulation", () =>
            {
                Eq(LabCurriculum.All.Count, LabSolutions.Count, "a solution exists for every lesson (add one when adding a lesson)");
                foreach (var lesson in LabCurriculum.All)
                {
                    Check(lesson.Steps.Count >= 2 && lesson.Intro.Length > 40, lesson.Id + " has an intro and steps");
                    var s = LabSessions.Start(lesson.Id, Difficulty.Beginner);
                    var sol = LabSolutions[lesson.Id];
                    Eq(lesson.Steps.Count, sol.Length, lesson.Id + " solution has one command per step");
                    for (int i = 0; i < sol.Length; i++)
                    {
                        Check(!LabSessions.IsComplete(s), lesson.Id + " not complete before step " + (i + 1));
                        var r = s.Execute(sol[i]);
                        Check(s.State.Objectives[i].Completed, lesson.Id + " step " + (i + 1) + " should complete after: " + sol[i] + "\n   exit=" + r.ExitCode + " out=" + r.Stdout + " err=" + r.Stderr);
                        Check(r.Stdout.Contains("[OK] " + lesson.Steps[i].Title), lesson.Id + " step " + (i + 1) + " prints its teaching note");
                    }
                    Check(LabSessions.IsComplete(s), lesson.Id + " complete");
                    Check(lesson.Steps.All(st => !string.IsNullOrEmpty(st.Hint) && !string.IsNullOrEmpty(st.Teach)), lesson.Id + " every step has a hint and an explanation");
                }
            });

            Run("lab: steps cannot be skipped, failed commands do not count, and wrong commands teach nothing", () =>
            {
                var s = LabSessions.Start("linux-01", Difficulty.Beginner);
                s.Execute("head logs/server.log");
                Check(!s.State.Objectives[3].Completed && s.State.CompletedCount == 0, "the last step cannot be done first");
                s.Execute("pwd");
                Check(s.State.Objectives[0].Completed && s.State.CompletedCount == 1, "step 1 completes in order");
                var bad = s.Execute("cd nowhere");
                Check(bad.ExitCode != 0 && s.State.CompletedCount == 1, "a failing command does not complete a step");
                var echo = s.Execute("echo cd logs");
                Check(!s.State.Objectives[2].Completed, "typing the words inside echo does not count");
                Check(s.Execute("hint").Stdout.Length > 0, "the hint command works in the lab");
            });

            Run("lab: is isolated - not a campaign mission, no host access, no secrets", () =>
            {
                Eq(6, CampaignManager.MissionOrder().Count, "the campaign still has exactly six missions");
                Check(!CampaignManager.MissionOrder().Any(id => id.StartsWith("LAB")), "labs are not in the campaign order");
                var s = LabSessions.Start("linux-01", Difficulty.Beginner);
                foreach (var cmd in new[] { "curl http://example.com", "bash", "ssh x", "cat /etc/shadow", "cat /var/log/auth.log", "powershell -c 1" })
                    Check(s.Execute(cmd).ExitCode != 0, "must fail: " + cmd);
                Check(LabSessions.Start("nope", Difficulty.Beginner) == null, "unknown lesson");
                Eq("trainee", s.User.Name, "lab user");
                Check(LabMission.ServerLog().Contains("203.0.113.50") && !LabMission.ServerLog().Contains("192.168"), "lab uses documentation addresses only");
            });

            Run("powershell: cmdlets are case-insensitive, Unix commands stay case-sensitive, pipelines and errors work", () =>
            {
                var s = LabSessions.Start("ps-01", Difficulty.Beginner);
                Check(s.Execute("GET-CHILDITEM").Stdout.Contains("Directory: /home/trainee"), "upper case cmdlet");
                Check(s.Execute("gci -Path logs").Stdout.Contains("server.log"), "alias and parameter");
                Check(s.Execute("Get-ChildItem -Recurse -Filter *.py").Stdout.Contains("count.py"), "recurse with filter");
                Eq(127, s.Execute("LS").ExitCode, "LS is not ls");
                Eq(0, s.Execute("ls").ExitCode, "ls works");
                var m = s.Execute("Get-Content logs/server.log | Measure-Object");
                Check(m.Stdout.Contains("Count") && m.Stdout.Contains("23"), "measure counts the 23 log lines: " + m.Stdout);
                Check(s.Execute("Get-Content logs/server.log | Select-Object -First 2").Stdout.Split('\n').Length == 2, "select first 2");
                Check(s.Execute("Get-Content logs/server.log | Where-Object { $_ -like '*bob*' }").Stdout.Contains("bob"), "like filter");
                Check(s.Execute("Get-Content logs/server.log | Where-Object { $_ -notmatch 'FAILED' }").Stdout.IndexOf("FAILED") < 0, "notmatch filter");
                Check(s.Execute("Get-Content nope.txt").Stderr.Contains("Cannot find path"), "missing file message");
                Check(s.Execute("Get-ChildItem -Bogus").Stderr.Contains("cannot be found"), "bad parameter message");
                Check(s.Execute("Select-String").ExitCode != 0, "usage error");
                Check(s.Execute("Select-String FAILED logs/server.log").Stdout.Contains("server.log:"), "positional pattern and file");
                Eq("True", s.Execute("Test-Path logs").Stdout, "test-path");
                Eq("False", s.Execute("Test-Path logs/nothing").Stdout, "test-path false");
                string h1 = s.Execute("Get-FileHash logs/server.log").Stdout;
                string h2 = s.Execute("Get-FileHash -Path ~/logs/server.log").Stdout;
                Eq(h1.Replace("Path: /home/trainee/logs/server.log", ""), h2.Replace("Path: /home/trainee/logs/server.log", ""), "same file same hash");
                Check(s.Execute("Get-FileHash -Algorithm MD5 logs/server.log").ExitCode != 0, "weak hashes are not offered");
                var guess = s.Execute("Get-ChildItm");
                Check(guess.ExitCode == 127 && guess.Stderr.Contains("Did you mean"), "typos get a suggestion: " + guess.Stderr);
                var mission = TerminalSession.ForMission(new Mission01UnknownLogin(), Difficulty.Beginner);
                Check(mission.Execute("Get-Content /etc/shadow").Stderr.Contains("denied"), "permissions apply to cmdlets too");
                Check(mission.Execute("Select-String -Pattern FAILED -Path /var/log/auth.log").Stdout.Contains("FAILED"), "cmdlets work on campaign data");
                Check(mission.State.HasEvent("read:/var/log/auth.log"), "and record reads for objectives");
            });

            Run("python command: multi-line code via \\n, semicolons, and string escapes survive", () =>
            {
                var s = LabSessions.Start("py-01", Difficulty.Beginner);
                Eq("3", s.Execute("python -c \"a = 1; b = 2; print(a + b)\"").Stdout, "semicolons");
                Eq("a\nb", s.Execute("python -c \"print('a\\nb')\"").Stdout, "\\n inside a string stays an escape");
                Eq("6", s.Execute("python -c \"def f(n):\\n    return n * 2\\nprint(f(3))\"").Stdout, "multi-line function");
                Eq("x 0\nx 1", s.Execute("python -c \"for i in range(2):\\n    print('x', i)\"").Stdout, "multi-line loop");
                Check(s.Execute("python -c \"if True: a = 1; b = 2\"").ExitCode != 0, "semicolons after a colon are rejected rather than silently misread");
                Check(s.Execute("python -c \"print(1\"").Stderr.Contains("SyntaxError") || s.Execute("python -c \"print(1\"").Stderr.Contains("Error"), "syntax errors are reported");
            });

            Run("lab progress: local practice record round-trips and ignores garbage", () =>
            {
                var p = new LabProgress();
                Eq("linux-01", p.Next().Id, "starts at the first lesson");
                p.MarkDone("linux-01"); p.MarkDone("py-02"); p.MarkDone("not-a-lesson");
                var back = LabProgress.FromJson(p.ToJson());
                Check(back.IsDone("linux-01") && back.IsDone("py-02"), "round trip");
                Eq(2, back.Count, "unknown ids are dropped (only 2 real lessons)" );
                Eq("linux-02", back.Next().Id, "next unfinished lesson");
                Eq(0, LabProgress.FromJson("{{{ not json").Count, "garbage is ignored, never throws");
                Eq(0, LabProgress.FromJson(null).Count, "null is ignored");
                Eq(LabCurriculum.All.Count, p.Total, "total");
            });
        }
    }
}

namespace ZeroDay.Engine.Tests
{
    public static partial class Program
    {
        private static void RunVaultTests()
        {
            Run("token vault: encrypted at rest, round-trips, rejects tampering, wrong machine and garbage", () =>
            {
                string token = "17|AbCdEfSecretToken123";
                var blob = ZeroDay.Engine.Persistence.TokenVault.Encrypt(token, "machine-A");
                Check(!Encoding.UTF8.GetString(blob).Contains("SecretToken"), "token is not readable in the stored bytes");
                Eq(token, ZeroDay.Engine.Persistence.TokenVault.Decrypt(blob, "machine-A"), "round trip");
                Check(ZeroDay.Engine.Persistence.TokenVault.Decrypt(blob, "machine-B") == null, "another machine cannot decrypt");
                for (int i = 0; i < blob.Length; i += 7) { var bad = (byte[])blob.Clone(); bad[i] ^= 0x40; Check(ZeroDay.Engine.Persistence.TokenVault.Decrypt(bad, "machine-A") == null, "flipped byte " + i + " is detected"); }
                Check(ZeroDay.Engine.Persistence.TokenVault.Decrypt(new byte[0], "x") == null && ZeroDay.Engine.Persistence.TokenVault.Decrypt(null, "x") == null && ZeroDay.Engine.Persistence.TokenVault.Decrypt(new byte[200], "x") == null, "garbage and empty");
                Check(!blob.SequenceEqual(ZeroDay.Engine.Persistence.TokenVault.Encrypt(token, "machine-A")), "fresh salt and IV every time");
                string dir = Path.Combine(Path.GetTempPath(), "zdvault" + Guid.NewGuid().ToString("N"));
                var v = new ZeroDay.Engine.Persistence.TokenVault(Path.Combine(dir, "sub", "t.bin"), "m");
                Check(v.Load() == null, "nothing saved yet");
                Check(v.Save(token), "save"); Eq(token, v.Load(), "load from disk");
                Check(!File.ReadAllText(Path.Combine(dir, "sub", "t.bin"), Encoding.Latin1).Contains("SecretToken"), "plaintext never on disk");
                v.Clear(); Check(v.Load() == null, "cleared");
                Directory.Delete(dir, true);
            });
        }
    }
}
