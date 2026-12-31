using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ZeroDay.Engine.Core;
using ZeroDay.Engine.Persistence;

namespace ZeroDay.Engine.Training
{
    public enum LabTrack { Linux, PowerShell, Networking, Python }

    /// <summary>One guided task. Done is evaluated after each command the learner types.</summary>
    public sealed class LessonStep
    {
        public string Title;     // shown as the objective: what to do
        public string Hint;      // shown by the 'hint' command
        public string Teach;     // explanation printed when the step is completed
        public Func<SimulationState, bool> Done;
    }

    public sealed class Lesson
    {
        public string Id;
        public LabTrack Track;
        public string Title;
        public string Intro;
        public List<LessonStep> Steps = new List<LessonStep>();
    }

    /// <summary>
    /// The Training Lab: guided lessons in a fictional sandbox. Lessons are NOT campaign missions, give no pay or promotion,
    /// and never touch the player's computer. Official Academy progress and certificates belong to the NEXUS platform (Laravel);
    /// lab progress is a local practice record only.
    /// </summary>
    public static class LabCurriculum
    {
        private static List<Lesson> _all;
        public static IList<Lesson> All { get { return _all ?? (_all = Build()); } }
        public static Lesson Find(string id) { return All.FirstOrDefault(l => l.Id == id); }

        private static bool Ran(SimulationState s, string regex)
        {
            return s.LastExit == 0 && Regex.IsMatch((s.LastCommand ?? "").Trim(), regex, RegexOptions.IgnoreCase | RegexOptions.Singleline);
        }
        private static bool Printed(SimulationState s, string text) { return (s.LastOutput ?? "").IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0; }

        private static LessonStep Step(string title, string hint, string teach, Func<SimulationState, bool> done)
        {
            return new LessonStep { Title = title, Hint = hint, Teach = teach, Done = done };
        }

        private static List<Lesson> Build()
        {
            var l = new List<Lesson>();

            l.Add(new Lesson
            {
                Id = "linux-01", Track = LabTrack.Linux, Title = "Linux 1: Finding your way",
                Intro = "Welcome to the NEXUS Training Lab. Everything here is a simulation, so you cannot break anything. Analysts live in the terminal, so let us learn to move around it.",
                Steps =
                {
                    Step("Find out where you are", "Type: pwd", "pwd means 'print working directory'. It tells you which folder you are standing in.", s => Ran(s, @"^pwd$") && Printed(s, "/home/trainee")),
                    Step("List the files in this folder", "Type: ls   (add -l for details)", "ls lists what is in a folder. Folders such as logs and notes are where analysts keep their material.", s => Ran(s, @"^ls(\s+-[a-z]+)*\s*$")),
                    Step("Move into the logs folder", "Type: cd logs", "cd means 'change directory'. 'cd ..' goes back up one level and 'cd ~' goes home.", s => Ran(s, @"^cd\s+(\./)?logs/?$")),
                    Step("Read the first lines of server.log", "Type: head server.log", "head shows the start of a file; tail shows the end. They are the safest way to peek at a big log.", s => Ran(s, @"^(head|cat|tail)\b.*server\.log") && Printed(s, "LOGIN")),
                }
            });

            l.Add(new Lesson
            {
                Id = "linux-02", Track = LabTrack.Linux, Title = "Linux 2: Searching for evidence",
                Intro = "A log can hold thousands of lines. Real investigators do not read them all; they search. Your target is the failed logins in logs/server.log.",
                Steps =
                {
                    Step("Show only the FAILED lines", "From your home folder: grep FAILED logs/server.log", "grep prints only the lines that contain your search word. It is the analyst's most-used tool.", s => Ran(s, @"^grep\s+(-\w+\s+)*[""']?FAILED[""']?\s+(\./)?(logs/)?server\.log") && Printed(s, "FAILED")),
                    Step("Count the FAILED lines", "Add -c to grep, or pipe into wc -l:  grep -c FAILED logs/server.log", "A count turns a pile of text into a number you can compare. 14 failures in half an hour is worth a closer look.", s => Ran(s, @"(grep\s+(-\w+\s+)*-c\w*\s+.*FAILED|FAILED.*\|\s*wc\s+-l|grep\s+.*-c)") ),
                    Step("Find which address failed most often", "Try: grep FAILED logs/server.log | grep -o \"src=[0-9.]*\" | sort | uniq -c | sort -rn", "Pipes (|) chain small tools together. This one finds the loudest source: the top line is the address to investigate.", s => Ran(s, @"uniq\s+-c") && Printed(s, "203.0.113.50")),
                }
            });

            l.Add(new Lesson
            {
                Id = "linux-03", Track = LabTrack.Linux, Title = "Linux 3: Keeping notes",
                Intro = "Good analysts write down what they find. You can send any command's output into a file with > (replace) or >> (add to the end).",
                Steps =
                {
                    Step("Save the failed logins into a file", "grep FAILED logs/server.log > evidence/failed.txt", "The > symbol redirects output into a file instead of the screen. Your evidence folder is the right place for it.", s => Ran(s, @"grep\b.*FAILED.*>\s*(\./)?(evidence/)?failed\.txt")),
                    Step("Add a note to the end of a file", "echo \"203.0.113.50 is the attacker\" >> evidence/notes.txt", ">> appends, so you never lose what was already there. > would have overwritten it.", s => Ran(s, @"^echo\b.*>>\s*(\./)?(evidence/)?notes\.txt")),
                    Step("Read your notes back", "cat evidence/notes.txt", "Always read back what you saved. Evidence you cannot read later is not evidence.", s => Ran(s, @"^cat\s+(\./)?(evidence/)?notes\.txt") && Printed(s, "203.0.113.50")),
                }
            });

            l.Add(new Lesson
            {
                Id = "ps-01", Track = LabTrack.PowerShell, Title = "PowerShell 1: Cmdlets",
                Intro = "PowerShell is the main tool on Windows machines. Its commands are called cmdlets and are named Verb-Noun, like Get-ChildItem. They are not case-sensitive. This is a simulated PowerShell, so your real computer is safe.",
                Steps =
                {
                    Step("Show your current location", "Type: Get-Location", "Get-Location is PowerShell's pwd. It tells you which folder you are in.", s => Ran(s, @"^(get-location|gl)$") && Printed(s, "/home/trainee")),
                    Step("List the files here", "Type: Get-ChildItem", "Get-ChildItem lists files and folders. Its short names (aliases) are gci and dir.", s => Ran(s, @"^(get-childitem|gci|dir)\s*$") && Printed(s, "Directory")),
                    Step("List only the logs folder", "Type: Get-ChildItem -Path logs", "Parameters start with a dash and take a value: -Path chooses the folder.", s => Ran(s, @"^(get-childitem|gci|dir)\s+(-path\s+)?(\./)?logs/?$") && Printed(s, "server.log")),
                    Step("Read the log file", "Type: Get-Content -Path logs/server.log -TotalCount 5", "Get-Content reads a file. -TotalCount 5 limits it to the first five lines.", s => Ran(s, @"^(get-content|gc|type)\s+(-path\s+)?(\./)?logs/server\.log") && Printed(s, "LOGIN")),
                }
            });

            l.Add(new Lesson
            {
                Id = "ps-02", Track = LabTrack.PowerShell, Title = "PowerShell 2: Hunting with the pipeline",
                Intro = "PowerShell chains cmdlets with the pipe symbol, just like Linux. In this simulator the pipe carries lines of text.",
                Steps =
                {
                    Step("Search the log for FAILED", "Select-String -Pattern FAILED -Path logs/server.log", "Select-String is PowerShell's grep. It shows file:line number:text, so you can cite exactly where evidence came from.", s => Ran(s, @"^(select-string|sls)\b.*FAILED.*server\.log") && Printed(s, "server.log:")),
                    Step("Count the failures with a pipeline", "Get-Content logs/server.log | Select-String FAILED | Measure-Object", "Three cmdlets, one answer. Measure-Object counts the lines it receives.", s => Ran(s, @"^(get-content|gc|type)\b.*\|\s*(select-string|sls)\b.*\|\s*(measure-object|measure)") && Printed(s, "Count")),
                    Step("Filter with Where-Object", "Get-Content logs/server.log | Where-Object { $_ -match '203.0.113.50' }", "Where-Object keeps only the lines that pass a test. $_ means 'the current line'.", s => Ran(s, @"\|\s*(where-object|where)\b.*203") && Printed(s, "203.0.113.50")),
                    Step("Fingerprint the log with Get-FileHash", "Get-FileHash -Path logs/server.log", "A hash is a fingerprint. If the file changes by one character, the hash changes, so it proves the evidence was not altered.", s => Ran(s, @"^get-filehash\b.*server\.log") && Printed(s, "SHA256")),
                }
            });

            l.Add(new Lesson
            {
                Id = "net-01", Track = LabTrack.Networking, Title = "Networking 1: Reading traffic",
                Intro = "A packet capture is a recording of network traffic. Hidden inside net/capture.csv is a computer that is quietly phoning a server outside the company. Find it. (It is only a file of made-up records; nothing is scanned or sent.)",
                Steps =
                {
                    Step("Get the big picture of the capture", "Type: pcap summary net/capture.csv", "A summary shows how much traffic there is, who talks most and over which ports. Start broad, then zoom in.", s => Ran(s, @"^pcap\s+summary\s+(\./)?net/capture\.csv")),
                    Step("Group the traffic into conversations", "Type: pcap flows net/capture.csv", "A flow is one conversation between two computers on one port. Odd conversations stand out when they are listed side by side.", s => Ran(s, @"^pcap\s+flows\s+(\./)?net/capture\.csv")),
                    Step("Look for connections that repeat on a timer", "Type: pcap beacons net/capture.csv", "Malware often 'beacons': it calls its controller at a steady interval. A human never clicks every five minutes exactly.", s => Ran(s, @"^pcap\s+beacons\s+(\./)?net/capture\.csv") && Printed(s, "198.51.100.77")),
                    Step("Show the individual records for that server", "pcap list net/capture.csv --dst 198.51.100.77", "Filters let you prove your case: every record sent to 198.51.100.77 is a piece of evidence.", s => Ran(s, @"^pcap\s+list\s+(\./)?net/capture\.csv\b.*198\.51\.100\.77") && Printed(s, "8443")),
                }
            });

            l.Add(new Lesson
            {
                Id = "py-01", Track = LabTrack.Python, Title = "Python 1: First programs",
                Intro = "Python lets you automate the boring parts of an investigation. This is a safe, small Python that only works on the training files. Put one statement on each line; inside python -c you can join short ones with ; or start a new line by typing \\n.",
                Steps =
                {
                    Step("Print a calculation", "Type: python -c \"print(6 * 7)\"", "print() shows a value. Python does the arithmetic first, so this prints 42.", s => Ran(s, @"^python3?\s+-c\b.*print") && Printed(s, "42")),
                    Step("Store text in a variable", "Type: python -c \"host = 'WS-014'; print(host.lower())\"", "A variable is a name for a value. Methods like .lower() change text; here it becomes ws-014.", s => Ran(s, @"^python3?\s+-c\b.*\.lower\(\)") && Printed(s, "ws-014")),
                    Step("Loop over a list", "Type: python -c \"for h in ['WS-1', 'WS-2', 'WS-3']: print('checking', h)\"", "A for loop repeats work for every item, which is how scripts check hundreds of machines.", s => Ran(s, @"^python3?\s+-c\b.*for\b.*\bin\b") && Printed(s, "checking WS-3")),
                }
            });

            l.Add(new Lesson
            {
                Id = "py-02", Track = LabTrack.Python, Title = "Python 2: Scripts and log files",
                Intro = "Real scripts live in files. The lab has one at scripts/count.py. Read it, run it, then write your own one-liner.",
                Steps =
                {
                    Step("Read the script before you run it", "Type: cat scripts/count.py", "Never run a script you have not read. Here every line is safe and it only reads one log.", s => Ran(s, @"^cat\s+(\./)?scripts/count\.py") && Printed(s, "open(")),
                    Step("Run the script", "Type: python scripts/count.py", "The script opens the log, loops over every line and counts the failed logins.", s => Ran(s, @"^python3?\s+(\./)?scripts/count\.py") && Printed(s, "failed logins: 14")),
                    Step("Count every log line from the attacker's address", "Type: python -c \"lines = open('logs/server.log').read().splitlines(); print(len([x for x in lines if '203.0.113.50' in x]))\"", "A list comprehension [x for x in lines if ...] filters in one line. The answer is 13: 12 failed attempts PLUS the one login that finally succeeded from the same address. That last line is the alarming one.", s => Ran(s, @"^python3?\s+-c\b.*open\(.*server\.log.*203\.0\.113\.50") && Printed(s, "13")),
                }
            });

            l.Add(new Lesson
            {
                Id = "py-03", Track = LabTrack.Python, Title = "Python 3: Functions and evidence",
                Intro = "Last Python lesson: package an idea as a function and use a dictionary to count things, two tools you will use constantly in forensics.",
                Steps =
                {
                    Step("Count each source address with a dictionary", "Type: python scripts/tally.py", "A dictionary maps a key to a value. Here it maps each address to how many failures it caused. Open the script with cat to see how.", s => Ran(s, @"^python3?\s+(\./)?scripts/tally\.py") && Printed(s, "203.0.113.50")),
                    Step("Write your own function", "Type: python -c \"def risky(n):\\n    return n > 5\\nprint(risky(12), risky(2))\"   (the \\n starts a new line)", "A function packages logic under a name. risky(12) is True because 12 is greater than 5, so you can reuse the rule on any count.", s => Ran(s, @"^python3?\s+-c\b.*def\s+risky") && Printed(s, "True False")),
                }
            });

            return l;
        }
    }

    /// <summary>One lesson's sandbox. It plugs into the normal terminal, objectives panel and hints.</summary>
    public sealed class LabMission : MissionDefinition
    {
        private readonly Lesson _lesson;
        public LabMission(Lesson lesson) { _lesson = lesson; }
        public Lesson Lesson { get { return _lesson; } }

        public override string Id { get { return "LAB:" + _lesson.Id; } }
        public override string Title { get { return _lesson.Title; } }
        public override string Briefing { get { return _lesson.Intro; } }
        public override IList<string> Alerts { get { return new List<string>(); } }
        public override IList<string> ValidVerdicts { get { return new List<string>(); } }
        public override IList<string> ValidActions { get { return new List<string>(); } }
        public override IList<string> ReportFields { get { return new List<string>(); } }
        public override UserAccount BuildPlayer() { return new UserAccount("trainee", "/home/trainee", "analysts"); }

        public override List<Objective> BuildObjectives()
        {
            var list = new List<Objective>();
            for (int i = 0; i < _lesson.Steps.Count; i++)
            {
                var step = _lesson.Steps[i]; int idx = i;
                list.Add(new Objective
                {
                    Id = _lesson.Id + "-" + (i + 1), Title = step.Title, Hint = step.Hint, Teach = step.Teach,
                    Check = s => (idx == 0 || s.Objectives[idx - 1].Completed) && step.Done(s)
                });
            }
            return list;
        }

        public override MissionResult Grade(SimulationState state, ReportSubmission report)
        {
            bool done = state.Objectives.All(o => o.Completed);
            return new MissionResult { Passed = done, Score = state.Objectives.Count == 0 ? 0 : 100 * state.CompletedCount / state.Objectives.Count, Rating = done ? "Lesson complete" : "In progress" };
        }

        public override VirtualFileSystem BuildFileSystem()
        {
            var fs = new VirtualFileSystem();
            string u = "trainee";
            foreach (var d in new[] { "/home", "/home/trainee", "/home/trainee/logs", "/home/trainee/notes", "/home/trainee/evidence", "/home/trainee/scripts", "/home/trainee/net" })
                fs.MakeDir(d, u, u, 755);
            fs.WriteFile("/home/trainee/welcome.txt", "Welcome to the NEXUS Training Lab.\nEverything here is a simulation. Type 'objectives' to see your tasks and 'hint' if you are stuck.\n", u, u, 644);
            fs.WriteFile("/home/trainee/notes/todo.txt", "1. Learn the terminal\n2. Catch the attacker in server.log\n", u, u, 644);
            fs.WriteFile("/home/trainee/logs/server.log", ServerLog(), u, u, 644);
            fs.WriteFile("/home/trainee/net/capture.csv", Capture(), u, u, 644);
            fs.WriteFile("/home/trainee/scripts/count.py",
                "# Counts failed logins in the training log.\n" +
                "text = open('logs/server.log').read()\n" +
                "count = 0\n" +
                "for line in text.splitlines():\n" +
                "    if 'FAILED' in line:\n" +
                "        count += 1\n" +
                "print('failed logins:', count)\n", u, u, 644);
            fs.WriteFile("/home/trainee/scripts/tally.py",
                "# Tallies failed logins per source address.\n" +
                "tally = {}\n" +
                "for line in open('logs/server.log').read().splitlines():\n" +
                "    if 'FAILED' in line:\n" +
                "        src = line.split('src=')[1]\n" +
                "        tally[src] = tally.get(src, 0) + 1\n" +
                "for src, n in sorted(tally.items()):\n" +
                "    print(src, n)\n", u, u, 644);
            return fs;
        }

        // Addresses use the documentation ranges (RFC 5737) so they can never belong to a real system.
        internal static string ServerLog()
        {
            var sb = new StringBuilder();
            string[] ok = { "alice", "bob", "carol", "dave" };
            int t = 0;
            for (int i = 0; i < 8; i++) sb.AppendLine("2026-03-14 09:" + (t += 3).ToString("00") + ":10 LOGIN SUCCESS user=" + ok[i % 4] + " src=10.0.0." + (10 + i));
            sb.AppendLine("2026-03-14 09:31:02 LOGIN FAILED user=bob src=10.0.0.11");
            sb.AppendLine("2026-03-14 09:31:19 LOGIN FAILED user=bob src=10.0.0.11");
            for (int i = 0; i < 12; i++) sb.AppendLine("2026-03-14 09:4" + (i / 4) + ":" + (10 + (i % 4) * 12).ToString("00") + " LOGIN FAILED user=admin src=203.0.113.50");
            sb.AppendLine("2026-03-14 09:58:41 LOGIN SUCCESS user=admin src=203.0.113.50");
            return sb.ToString();
        }

        internal static string Capture()
        {
            var sb = new StringBuilder();
            int no = 1;
            var start = new DateTime(2026, 3, 14, 9, 0, 0);
            for (int i = 0; i < 12; i++)
                sb.AppendLine((no++) + "," + start.AddSeconds(i * 300).ToString("yyyy-MM-dd HH:mm:ss") + ",10.0.0.23,198.51.100.77,tcp," + (50000 + i) + ",8443,420,TLS keepalive");
            string[] web = { "10.0.0.5", "10.0.0.6", "10.0.0.7" };
            for (int i = 0; i < 12; i++)
                sb.AppendLine((no++) + "," + start.AddSeconds(37 + i * 211 + (i % 3) * 53).ToString("yyyy-MM-dd HH:mm:ss") + "," + web[i % 3] + ",192.0.2.10,tcp," + (41000 + i) + ",443," + (20000 + i * 9500) + ",HTTPS page");
            for (int i = 0; i < 6; i++)
                sb.AppendLine((no++) + "," + start.AddSeconds(15 + i * 487).ToString("yyyy-MM-dd HH:mm:ss") + "," + web[i % 3] + ",192.0.2.53,udp," + (53000 + i) + ",53,86,DNS query");
            return sb.ToString();
        }
    }

    /// <summary>Local practice record of finished lessons (NOT an official Academy record).</summary>
    public sealed class LabProgress
    {
        public HashSet<string> Completed = new HashSet<string>(StringComparer.Ordinal);

        public bool IsDone(string lessonId) { return Completed.Contains(lessonId); }
        public void MarkDone(string lessonId) { Completed.Add(lessonId); }
        public int Count { get { return Completed.Count; } }
        public int Total { get { return LabCurriculum.All.Count; } }

        /// <summary>First lesson not yet finished, in curriculum order (null when everything is done).</summary>
        public Lesson Next() { return LabCurriculum.All.FirstOrDefault(l => !Completed.Contains(l.Id)); }

        public string ToJson()
        {
            return Json.Serialize(new Dictionary<string, object>
            {
                { "version", 1 },
                { "completed", LabCurriculum.All.Where(l => Completed.Contains(l.Id)).Select(l => (object)l.Id).ToList() }
            });
        }

        public static LabProgress FromJson(string json)
        {
            var p = new LabProgress();
            try
            {
                var d = Json.Parse(json ?? "") as Dictionary<string, object>;
                var list = d != null && d.ContainsKey("completed") ? d["completed"] as List<object> : null;
                if (list != null)
                    foreach (var o in list) { var id = o as string; if (id != null && LabCurriculum.Find(id) != null) p.Completed.Add(id); }
            }
            catch (FormatException) { }
            return p;
        }
    }

    public static class LabSessions
    {
        public static TerminalSession Start(string lessonId, Difficulty mode)
        {
            var lesson = LabCurriculum.Find(lessonId);
            return lesson == null ? null : TerminalSession.ForMission(new LabMission(lesson), mode);
        }

        public static bool IsComplete(TerminalSession s) { return s != null && s.State.Objectives.Count > 0 && s.State.Objectives.All(o => o.Completed); }
    }
}
