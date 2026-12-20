using System;
using System.Collections.Generic;
using System.Linq;
using ZeroDay.Engine.Core;

namespace ZeroDay.Engine.Commands
{
    /// <summary>Finale tools: infrastructure pivoting, partner notification and the LANTERN decision.</summary>
    public static class GhostCommands
    {
        private const string Cat = "Investigation";
        public const string InfraLinks = "/srv/ghost/infra_links.csv";
        public const string Partners = "/srv/ghost/partners.csv";
        public const string LanternDir = "/srv/ghost/lantern";

        public static void Register(CommandRegistry r)
        {
            r.Register(new DelegateCommand("pivot", Cat, "Find infrastructure linked to an indicator", "pivot <ip | domain | hash>",
                "Attackers reuse infrastructure. 'pivot' looks up an indicator and lists every other indicator tied to the same actor cluster, so separate incidents can be connected into one campaign. Unrelated 'commodity' infrastructure is deliberately mixed in.",
                Pivot));
            r.Register(new DelegateCommand("notify", Cat, "Notify a partner organisation", "notify <partner-id>",
                "Warns a partner organisation that its systems are affected. Warn everyone who is genuinely affected, and nobody who is not: a false alarm costs trust and sends people to their incident rooms for nothing.",
                Notify));
            r.Register(new DelegateCommand("lantern", Cat, "Act on the LANTERN update channel", "lantern status | revoke-key | disclose | conceal | purge",
                "LANTERN is NEXUS's old emergency update channel. 'revoke-key' cancels the stolen signing key. Then you must decide what to do about the secret itself: 'disclose' it to partners and the regulator, 'conceal' it, or 'purge' (destroy) the archive. Only one decision can be recorded, and purging destroys evidence.",
                Lantern));
        }

        private static List<string[]> Rows(TerminalSession s, string path, out string error)
        {
            string content, reason; error = null;
            if (!s.TryReadFile(path, out content, out reason)) { error = path + ": " + reason; return null; }
            return TextUtil.Lines(content).Skip(1).Select(l => l.Split(new[] { ',' }, 6)).ToList();
        }

        private static CommandResult Pivot(CommandContext c, string[] a)
        {
            if (a.Length != 1) return BuiltinCommands.Usage("pivot", "pivot <ip | domain | hash>");
            string err; var rows = Rows(c.Session, InfraLinks, out err);
            if (rows == null) return CommandResult.Fail("pivot: " + err);
            string key = a[0].Trim().ToLowerInvariant();
            c.Session.State.RecordEvent("pivot:" + key);
            var hit = rows.FirstOrDefault(r => r.Length >= 6 && r[0].Trim().ToLowerInvariant() == key);
            if (hit == null) return CommandResult.Ok("No pivot data for '" + a[0] + "'. That is not proof it is unrelated - only that we hold nothing on it.");
            var o = new List<string> { "Indicator : " + hit[0], "Type      : " + hit[1], "Cluster   : " + hit[2], "Registrant: " + hit[3], "First seen: " + hit[4], "Notes     : " + hit[5] };
            string cluster = hit[2].Trim();
            if (cluster.ToUpperInvariant().StartsWith("GHOST"))
            {
                var related = rows.Where(r => r.Length >= 6 && r[2].Trim() == cluster && r[0].Trim().ToLowerInvariant() != key).ToList();
                o.Add(""); o.Add("Also in cluster " + cluster + " (" + related.Count + "):");
                foreach (var r in related) o.Add("  " + r[0].PadRight(34) + r[1].PadRight(8) + r[5]);
            }
            else o.Add("\nNo link to other infrastructure: this looks like commodity or unrelated activity.");
            return CommandResult.Ok(TextUtil.Join(o));
        }

        private static CommandResult Notify(CommandContext c, string[] a)
        {
            if (a.Length != 1) return BuiltinCommands.Usage("notify", "notify <partner-id>");
            string err; var rows = Rows(c.Session, Partners, out err);
            if (rows == null) return CommandResult.Fail("notify: " + err);
            string id = a[0].Trim().ToLowerInvariant();
            var row = rows.FirstOrDefault(r => r[0].Trim().ToLowerInvariant() == id);
            if (row == null) return CommandResult.Fail("notify: unknown partner '" + a[0] + "'. Partners are listed in " + Partners + ".");
            var st = c.Session.State;
            if (st.HasEvent("notify:" + id)) return CommandResult.Fail("notify: " + row[1] + " has already been notified");
            st.RecordEvent("notify:" + id);
            return CommandResult.Ok("Notification sent to " + row[1] + " (" + (row.Length > 3 ? row[3] : "security contact") + ").");
        }

        private static CommandResult Lantern(CommandContext c, string[] a)
        {
            string usage = "lantern status | revoke-key | disclose | conceal | purge";
            if (a.Length != 1) return BuiltinCommands.Usage("lantern", usage);
            var s = c.Session; var st = s.State;
            Func<string> decision = () => st.Events.Where(e => e.StartsWith("decision:")).Select(e => e.Substring(9)).FirstOrDefault();

            switch (a[0].ToLowerInvariant())
            {
                case "status":
                    return CommandResult.Ok("Signing key LNT-K1 : " + (st.HasEvent("lantern-revoked") ? "REVOKED" : "ACTIVE (compromised)") +
                                            "\nDecision           : " + (decision() ?? "none recorded") +
                                            "\nArchive            : " + (s.Fs.Get(LanternDir) != null ? "present" : "DESTROYED"));
                case "revoke-key":
                    if (st.HasEvent("lantern-revoked")) return CommandResult.Fail("lantern: the key is already revoked");
                    st.RecordEvent("lantern-revoked");
                    return CommandResult.Ok("LNT-K1 revoked. Partner update agents will now refuse packages signed with it.");
                case "disclose": case "conceal": case "purge":
                {
                    string d = decision();
                    if (d != null) return CommandResult.Fail("lantern: a decision has already been recorded (" + d + ")");
                    string choice = a[0].ToLowerInvariant();
                    st.RecordEvent("decision:" + choice);
                    if (choice == "disclose") return CommandResult.Ok("Advisory published to every notified partner and filed with the regulator: LANTERN's remote-update capability, the stolen key and the response.");
                    if (choice == "conceal") return CommandResult.Ok("Recorded: LANTERN stays undisclosed. Partners who were already notified keep their notices.");
                    s.Fs.Remove(LanternDir);
                    return CommandResult.Ok("The LANTERN archive has been destroyed. It cannot be recovered or inspected again.");
                }
                default:
                    return BuiltinCommands.Usage("lantern", usage);
            }
        }
    }
}
