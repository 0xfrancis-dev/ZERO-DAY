using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ZeroDay.Engine.Core;

namespace ZeroDay.Engine.Commands
{
    /// <summary>Commands that bind the terminal to the active investigation (alerts, evidence, report...).</summary>
    public static class InvestigationCommands
    {
        private const string Cat = "Investigation";
        private const int MaxEvidencePerAdd = 60;

        public static void Register(CommandRegistry r)
        {
            r.Register(new DelegateCommand("alerts", Cat, "Show active SIEM alerts", "alerts",
                "Lists the warnings that started this investigation. Read them first: they tell you what to look for.",
                (c, a) =>
                {
                    c.Session.State.RecordEvent("alerts:viewed");
                    return CommandResult.Ok(TextUtil.Join(c.Session.State.Mission.Alerts));
                }));

            r.Register(new DelegateCommand("briefing", Cat, "Re-read the mission briefing", "briefing",
                "Shows the instructions you were given for this investigation.",
                (c, a) => CommandResult.Ok(c.Session.State.Mission.Briefing)));

            r.Register(new DelegateCommand("status", Cat, "Show your investigation status", "status",
                "A quick summary of who you are, what you are investigating and how far you have got.",
                Status));

            r.Register(new DelegateCommand("objectives", Cat, "List mission objectives", "objectives",
                "Your to-do list for this investigation. [x] means done.",
                (c, a) =>
                {
                    var st = c.Session.State;
                    return CommandResult.Ok(TextUtil.Join(st.Objectives.Select((o, i) =>
                        (o.Completed ? "[x] " : "[ ] ") + (i + 1) + ". " + o.Title)));
                }));

            r.Register(new DelegateCommand("hint", Cat, "Get a hint for the next objective", "hint",
                "Gives a nudge for your next unfinished task. Using hints is fine while you are learning.",
                (c, a) =>
                {
                    var st = c.Session.State;
                    var next = st.NextObjective;
                    if (next == null) return CommandResult.Ok("All objectives are complete.");
                    st.HintsUsed++;
                    return CommandResult.Ok("Next objective: " + next.Title + "\nHint: " + next.Hint);
                }));

            r.Register(new DelegateCommand("evidence", Cat, "Collect and review evidence", "evidence add <file> <pattern> [--note TEXT] | list | remove <id>",
                "Evidence is how you prove your findings. 'evidence add /var/log/auth.log \"FAILED\"' saves every matching line to your case file. Use 'evidence list' to review it.",
                Evidence));

            r.Register(new DelegateCommand("career", Cat, "Show your career record or request a promotion", "career [promote]",
                "Shows your rank, pay, mission results and exactly what you still need for the next promotion. 'career promote' applies once every requirement is met. Certificates, missions, performance and conduct all count; money never does.",
                (c, a) =>
                {
                    var camp = c.Session.Campaign;
                    if (camp == null) return CommandResult.Ok("Career records are not available in this session.");
                    if (a.Length == 0) return CommandResult.Ok(camp.RenderCareer());
                    if (a.Length == 1 && a[0] == "promote") return CommandResult.Ok(camp.TryPromote());
                    return BuiltinCommands.Usage("career", "career [promote]");
                }));

            r.Register(new DelegateCommand("report", Cat, "File your incident report", "report --verdict V --account NAME --ip ADDRESS --action A",
                "When you have finished investigating, file your conclusion. You can only file once, so check 'objectives' and 'evidence list' first.",
                Report));
        }

        private static CommandResult Status(CommandContext c, string[] a)
        {
            var s = c.Session; var st = s.State;
            var sb = new StringBuilder();
            sb.AppendLine("Operator   : " + s.User.Name + " (" + st.PlayerRank + ")");
            sb.AppendLine("Mission    : " + st.Mission.Id + " - " + st.Mission.Title);
            sb.AppendLine("Mode       : " + s.Mode);
            sb.AppendLine("Objectives : " + st.CompletedCount + "/" + st.Objectives.Count + " complete");
            sb.AppendLine("Evidence   : " + st.Evidence.Count + " item(s)");
            sb.AppendLine("Hints used : " + st.HintsUsed);
            sb.Append("Report     : " + (st.Result == null ? "not filed" : "filed (score " + st.Result.Score + ")"));
            return CommandResult.Ok(sb.ToString());
        }

        private static CommandResult Evidence(CommandContext c, string[] args)
        {
            var st = c.Session.State;
            var p = ParsedArgs.Parse(args, "note");
            if (p.Error != null) return CommandResult.Fail("evidence: " + p.Error, 2);
            string sub = p.Positionals.Count > 0 ? p.Positionals[0] : "list";

            if (sub == "list")
            {
                if (st.Evidence.Count == 0) return CommandResult.Ok("No evidence collected yet. Use: evidence add <file> <pattern>");
                var lines = new List<string>();
                foreach (var e in st.Evidence)
                {
                    lines.Add(e.Id + "  " + e.Path + ":" + e.Line + (e.Note != "" ? "  [" + e.Note + "]" : ""));
                    lines.Add("       " + e.Text);
                }
                return CommandResult.Ok(TextUtil.Join(lines));
            }

            if (sub == "remove")
            {
                if (p.Positionals.Count != 2) return BuiltinCommands.Usage("evidence", "evidence remove <id>");
                return st.RemoveEvidence(p.Positionals[1])
                    ? CommandResult.Ok("Removed " + p.Positionals[1].ToUpperInvariant())
                    : CommandResult.Fail("evidence: no such item '" + p.Positionals[1] + "'");
            }

            if (sub == "add")
            {
                if (p.Positionals.Count != 3) return BuiltinCommands.Usage("evidence", "evidence add <file> <pattern> [--note TEXT]");
                string file = p.Positionals[1], pattern = p.Positionals[2];
                Regex rx;
                try { rx = new Regex(pattern); }
                catch (ArgumentException) { return CommandResult.Fail("evidence: invalid pattern: " + pattern, 2); }
                string content, reason;
                if (!c.Session.TryReadFile(file, out content, out reason)) return CommandResult.Fail("evidence: " + file + ": " + reason);

                string abs = c.Session.ResolvePath(file);
                var matches = new List<KeyValuePair<int, string>>();
                var all = TextUtil.Lines(content);
                for (int i = 0; i < all.Count; i++) if (rx.IsMatch(all[i])) matches.Add(new KeyValuePair<int, string>(i + 1, all[i]));
                if (matches.Count == 0) return CommandResult.Fail("evidence: no lines in " + file + " match '" + pattern + "'");
                if (matches.Count > MaxEvidencePerAdd)
                    return CommandResult.Fail("evidence: " + matches.Count + " lines match - too broad. Narrow the pattern (limit " + MaxEvidencePerAdd + " per command).");

                var added = new List<EvidenceItem>();
                foreach (var m in matches)
                {
                    var item = st.AddEvidence(abs, m.Key, m.Value, p.Get("note"));
                    if (item != null) added.Add(item);
                }
                if (added.Count == 0) return CommandResult.Ok("Those lines are already in your case file.");
                string range = added.Count == 1 ? added[0].Id : added[0].Id + " to " + added[added.Count - 1].Id;
                return CommandResult.Ok("Added " + added.Count + " evidence item(s): " + range);
            }

            return BuiltinCommands.Usage("evidence", "evidence add <file> <pattern> [--note TEXT] | list | remove <id>");
        }

        private static CommandResult Report(CommandContext c, string[] args)
        {
            var st = c.Session.State; var m = st.Mission;
            string usage = "report --verdict <" + string.Join("|", m.ValidVerdicts) + "> "
                + string.Join(" ", m.ReportFields.Select(f => "--" + f + " VALUE"))
                + " --action <" + string.Join("|", m.ValidActions) + ">";
            if (st.Result != null) return CommandResult.Fail("report: a report has already been filed for this mission.");

            var valueOptions = new[] { "verdict", "action" }.Concat(m.ReportFields).ToArray();
            var p = ParsedArgs.Parse(args, valueOptions);
            if (p.Error != null) return CommandResult.Fail("report: " + p.Error + "\nUsage: " + usage, 2);
            string verdict = (p.Get("verdict") ?? "").Trim().ToLowerInvariant();
            string action = (p.Get("action") ?? "").Trim().ToLowerInvariant();
            var fields = new Dictionary<string, string>();
            foreach (var f in m.ReportFields) fields[f] = (p.Get(f) ?? "").Trim().ToLowerInvariant();

            if (verdict == "" || action == "" || fields.Values.Any(v => v == ""))
                return CommandResult.Fail("report: every option is required.\nUsage: " + usage, 2);
            if (!m.ValidVerdicts.Contains(verdict))
                return CommandResult.Fail("report: unknown verdict '" + verdict + "'. Valid verdicts: " + string.Join(", ", m.ValidVerdicts), 2);
            if (!m.ValidActions.Contains(action))
                return CommandResult.Fail("report: unknown action '" + action + "'. Valid actions: " + string.Join(", ", m.ValidActions), 2);

            st.EvaluateObjectives();
            var submission = new ReportSubmission { Verdict = verdict, Action = action, Fields = fields };
            var result = m.Grade(st, submission);
            st.Result = result;
            m.ApplyStoryEffects(st, submission, result);
            st.RecordEvent("report:filed");

            var sb = new StringBuilder();
            sb.AppendLine("=== INCIDENT REPORT FILED: " + m.Id + " - " + m.Title + " ===");
            sb.AppendLine("Score : " + result.Score + "/100 (" + result.Rating + ")");
            sb.AppendLine("Result: " + (result.Passed ? "MISSION PASSED" : "MISSION NOT PASSED"));
            sb.AppendLine();
            foreach (var f in result.Feedback) sb.AppendLine(f);
            string career = c.Session.Campaign != null ? c.Session.Campaign.OnReportFiled(st) : "";
            return CommandResult.Ok(sb.ToString().TrimEnd() + career);
        }
    }
}
