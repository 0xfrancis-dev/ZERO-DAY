using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ZeroDay.Engine.Core;

namespace ZeroDay.Engine.Commands
{
    /// <summary>Insider-investigation tools: a multi-log timeline and an identity and access console.</summary>
    public static class InsiderCommands
    {
        private const string Cat = "Investigation";
        public const string People = "/srv/insider/people.csv";
        public const string Permissions = "/srv/insider/permissions.csv";
        public const string GroupChanges = "/srv/insider/group_changes.log";
        private static readonly Regex Ts = new Regex(@"^(\d{4}-\d{2}-\d{2}) (\d{2}:\d{2})(:\d{2})?\s*(.*)$");

        public static void Register(CommandRegistry r)
        {
            r.Register(new DelegateCommand("timeline", Cat, "Merge several logs into one timeline", "timeline <file...> [--user NAME] [--contains TEXT] [--from \"YYYY-MM-DD HH:MM\"] [--to \"YYYY-MM-DD HH:MM\"] [--limit N]",
                "Each log tells part of the story in its own format. This puts their entries in time order so you can see, for example, a badge swipe next to a login next to a file access. Lines must start with a date and time. Use --user to follow one person.",
                Timeline));
            r.Register(new DelegateCommand("iam", Cat, "Identity and access console", "iam suspend <user> | restore <user> | revoke <user> <group> | preserve <user> | status",
                "Controls who can reach what. 'preserve' saves a snapshot of everything we hold about a person's activity, 'suspend' pauses their access pending a proper process, and 'revoke' removes a group membership. Suspending someone who has done nothing wrong is a serious mistake, so be certain.",
                Iam));
        }

        private static bool TryStamp(string raw, out DateTime t, out string rest)
        {
            t = default(DateTime); rest = null;
            var m = Ts.Match(raw);
            if (!m.Success) return false;
            string time = m.Groups[2].Value + (m.Groups[3].Success ? m.Groups[3].Value : ":00");
            if (!DateTime.TryParseExact(m.Groups[1].Value + " " + time, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out t)) return false;
            rest = m.Groups[4].Value;
            return true;
        }

        private static CommandResult Timeline(CommandContext c, string[] args)
        {
            var p = ParsedArgs.Parse(args, "user", "contains", "from", "to", "limit");
            if (p.Error != null) return CommandResult.Fail("timeline: " + p.Error, 2);
            if (p.Positionals.Count == 0) return BuiltinCommands.Usage("timeline", "timeline <file...> [--user NAME] [--contains TEXT] [--from \"YYYY-MM-DD HH:MM\"] [--to \"YYYY-MM-DD HH:MM\"] [--limit N]");

            DateTime from = DateTime.MinValue, to = DateTime.MaxValue; string rest;
            if (p.Get("from") != null && !TryStamp(p.Get("from"), out from, out rest)) return CommandResult.Fail("timeline: --from must look like \"2031-03-12 22:00\"", 2);
            if (p.Get("to") != null && !TryStamp(p.Get("to"), out to, out rest)) return CommandResult.Fail("timeline: --to must look like \"2031-03-14 03:00\"", 2);
            int limit = 80;
            if (p.Get("limit") != null && !int.TryParse(p.Get("limit"), out limit)) return CommandResult.Fail("timeline: --limit must be a number", 2);
            limit = Math.Max(1, Math.Min(limit, 300));
            Regex user = null;
            if (p.Get("user") != null) user = new Regex(@"\b" + Regex.Escape(p.Get("user")) + @"\b", RegexOptions.IgnoreCase);

            var rows = new List<Tuple<DateTime, int, string>>(); var errs = new List<string>(); int order = 0, skipped = 0;
            foreach (var file in p.Positionals)
            {
                string content, reason;
                if (!c.Session.TryReadFile(file, out content, out reason)) { errs.Add("timeline: " + file + ": " + reason); continue; }
                c.Session.State.RecordEvent("timeline-src:" + c.Session.ResolvePath(file));
                string tag = System.IO.Path.GetFileNameWithoutExtension(file); if (tag.Length > 14) tag = tag.Substring(0, 14);
                foreach (var line in TextUtil.Lines(content))
                {
                    DateTime t;
                    if (!TryStamp(line, out t, out rest)) { skipped++; continue; }
                    if (t < from || t > to) continue;
                    if (user != null && !user.IsMatch(line)) continue;
                    if (p.Get("contains") != null && line.IndexOf(p.Get("contains"), StringComparison.OrdinalIgnoreCase) < 0) continue;
                    rows.Add(Tuple.Create(t, order++, t.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  " + tag.PadRight(14) + " " + rest));
                }
            }
            c.Session.State.RecordEvent("timeline");
            var ordered = rows.OrderBy(r => r.Item1).ThenBy(r => r.Item2).ToList();
            var o = ordered.Take(limit).Select(r => r.Item3).ToList();
            if (ordered.Count == 0) o.Add("No entries match.");
            if (ordered.Count > limit) o.Add("... " + (ordered.Count - limit) + " more entries; narrow with --user, --from/--to or --contains.");
            return BuiltinCommands.Finish(TextUtil.Join(o), errs);
        }

        // ---------- iam ----------

        private static List<string> Users(TerminalSession s)
        {
            string content, reason;
            if (!s.TryReadFile(People, out content, out reason)) return null;
            return TextUtil.Lines(content).Skip(1).Select(l => l.Split(',')[0].Trim().ToLowerInvariant()).ToList();
        }

        /// <summary>Group membership = authorised members from the permissions file, adjusted by the group-change log.</summary>
        private static Dictionary<string, HashSet<string>> Membership(TerminalSession s)
        {
            var m = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            string perms, changes, reason;
            if (s.TryReadFile(Permissions, out perms, out reason))
                foreach (var l in TextUtil.Lines(perms).Skip(1))
                {
                    var f = l.Split(',');
                    if (f.Length >= 3) m[f[1].Trim()] = new HashSet<string>(f[2].Split(';').Select(x => x.Trim().ToLowerInvariant()));
                }
            if (s.TryReadFile(GroupChanges, out changes, out reason))
                foreach (var l in TextUtil.Lines(changes))
                {
                    var g = Regex.Match(l, @"group-(add|remove) .*group=(\S+) target=(\S+)");
                    if (!g.Success) continue;
                    HashSet<string> set;
                    if (!m.TryGetValue(g.Groups[2].Value, out set)) { set = new HashSet<string>(); m[g.Groups[2].Value] = set; }
                    if (g.Groups[1].Value == "add") set.Add(g.Groups[3].Value.ToLowerInvariant()); else set.Remove(g.Groups[3].Value.ToLowerInvariant());
                }
            return m;
        }

        private static CommandResult Iam(CommandContext c, string[] a)
        {
            string usage = "iam suspend <user> | restore <user> | revoke <user> <group> | preserve <user> | status";
            var s = c.Session; var st = s.State;
            if (a.Length == 0) return BuiltinCommands.Usage("iam", usage);
            string sub = a[0].ToLowerInvariant();

            if (sub == "status")
            {
                Func<string, string> list = prefix => { var l = st.Events.Where(e => e.StartsWith(prefix)).Select(e => e.Substring(prefix.Length)).OrderBy(x => x, StringComparer.Ordinal).ToList(); return l.Count == 0 ? "(none)" : string.Join(", ", l); };
                return CommandResult.Ok("Suspended accounts : " + list("suspend:") + "\nRevoked memberships: " + list("revoke:") + "\nSnapshots taken    : " + list("iam-preserve:"));
            }

            if (sub != "suspend" && sub != "restore" && sub != "revoke" && sub != "preserve") return BuiltinCommands.Usage("iam", usage);
            var users = Users(s);
            if (users == null) return CommandResult.Fail("iam: directory unavailable");
            if (a.Length < 2) return BuiltinCommands.Usage("iam", usage);
            string user = a[1].ToLowerInvariant();
            if (!users.Contains(user)) return CommandResult.Fail("iam: unknown user '" + a[1] + "'. Users are listed in " + People + ".");

            switch (sub)
            {
                case "suspend":
                    if (st.HasEvent("suspend:" + user)) return CommandResult.Fail("iam: " + user + " is already suspended");
                    st.RecordEvent("suspend:" + user); st.RecordEvent("eversuspend:" + user);
                    return CommandResult.Ok(user + " suspended: logins and badge access paused pending review. This is not a finding of guilt.");
                case "restore":
                    if (!st.HasEvent("suspend:" + user)) return CommandResult.Fail("iam: " + user + " is not suspended");
                    st.Events.Remove("suspend:" + user);
                    return CommandResult.Ok(user + " restored.");
                case "revoke":
                {
                    if (a.Length != 3) return BuiltinCommands.Usage("iam", usage);
                    var members = Membership(s); HashSet<string> set;
                    if (!members.TryGetValue(a[2], out set)) return CommandResult.Fail("iam: no such group '" + a[2] + "'");
                    if (st.HasEvent("revoke:" + user + ":" + a[2])) return CommandResult.Fail("iam: " + user + " was already removed from " + a[2]);
                    if (!set.Contains(user)) return CommandResult.Fail("iam: " + user + " is not a member of " + a[2]);
                    st.RecordEvent("revoke:" + user + ":" + a[2]); st.RecordEvent("everrevoke:" + user + ":" + a[2]);
                    return CommandResult.Ok(user + " removed from " + a[2] + ".");
                }
                case "preserve":
                {
                    var dir = s.Fs.Get("/srv/evidence");
                    if (dir == null || !dir.IsDirectory || !s.Fs.CanAccess(dir, s.User, 'w')) return CommandResult.Fail("iam: evidence store is not writable");
                    var sb = new StringBuilder("AUDIT SNAPSHOT (simulated) - " + user + " - collected by " + s.User.Name + "\n");
                    var word = new Regex(@"\b" + Regex.Escape(user) + @"\b", RegexOptions.IgnoreCase);
                    foreach (var path in new[] { "/srv/insider/access_audit.log", "/srv/insider/badge_log.txt", "/srv/insider/sessions.log", GroupChanges })
                    {
                        string content, reason;
                        if (!s.TryReadFile(path, out content, out reason)) continue;
                        sb.AppendLine("--- " + path + " ---");
                        foreach (var l in TextUtil.Lines(content).Where(l => word.IsMatch(l))) sb.AppendLine(l);
                    }
                    s.Fs.WriteFile("/srv/evidence/" + user + "_audit_snapshot.txt", sb.ToString(), s.User.Name, "adm", 640);
                    st.RecordEvent("iam-preserve:" + user);
                    return CommandResult.Ok(user + ": audit snapshot saved to /srv/evidence/" + user + "_audit_snapshot.txt");
                }
                default:
                    return BuiltinCommands.Usage("iam", usage);
            }
        }
    }
}
