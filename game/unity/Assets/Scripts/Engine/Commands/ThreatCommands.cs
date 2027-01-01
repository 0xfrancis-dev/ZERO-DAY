using System;
using System.Collections.Generic;
using System.Linq;
using ZeroDay.Engine.Core;

namespace ZeroDay.Engine.Commands
{
    /// <summary>
    /// Safe, simulated analyst tools: header view, hashing, threat-intel lookup, link sandbox, mail quarantine.
    /// Nothing here touches the network or the real disk: lookups read data files inside the simulation.
    /// </summary>
    public static class ThreatCommands
    {
        private const string Cat = "Investigation";
        public const string IntelFile = "/srv/intel/iocs.csv";
        public const string UrlReportFile = "/srv/sandbox/url_reports.txt";
        public const string InboxDir = "/var/mail/inbox";
        public const string QuarantineDir = "/var/mail/quarantine";

        public static void Register(CommandRegistry r)
        {
            r.Register(new DelegateCommand("headers", Cat, "Show an email's header block", "headers <file.eml>",
                "Every email carries hidden 'headers' that record where it really came from. Look at Received (the path it took), From and Reply-To (who it claims to be) and Authentication-Results (spf, dkim and dmarc are the mail server's checks that the sender is genuine; 'fail' or 'none' is suspicious).",
                Headers));

            r.Register(new DelegateCommand("sha256sum", Cat, "Compute file fingerprints", "sha256sum <file...>",
                "A hash is a unique fingerprint of a file. If two files have the same hash they are identical, so you can look a hash up in threat intelligence without opening the file.",
                Sha256Sum));

            r.Register(new DelegateCommand("intel", Cat, "Look up an indicator in threat intelligence", "intel <domain | ip | sha256>",
                "Checks our threat-intelligence database for a domain, IP address or file hash and tells you whether it is known to be malicious.",
                Intel));

            r.Register(new DelegateCommand("urlcheck", Cat, "Analyse a link in the safe sandbox", "urlcheck <url>",
                "Never click a suspicious link. This looks the link up in the sandbox's records instead and tells you what the page does. Nothing is ever actually visited.",
                UrlCheck));

            r.Register(new DelegateCommand("quarantine", Cat, "Quarantine delivered email", "quarantine <message-id...>",
                "Pulls a message out of employees' inboxes so nobody else can open it. Use the id at the start of the file name, e.g. quarantine m1002. Only quarantine what you are sure is malicious - removing genuine mail disrupts people.",
                Quarantine));
        }

        private static CommandResult Headers(CommandContext c, string[] a)
        {
            if (a.Length != 1) return BuiltinCommands.Usage("headers", "headers <file.eml>");
            string content, reason;
            if (!c.Session.TryReadFile(a[0], out content, out reason)) return CommandResult.Fail("headers: " + a[0] + ": " + reason);
            var lines = TextUtil.Lines(content);
            var block = lines.TakeWhile(l => l.Trim() != "").ToList();
            bool hasFrom = block.Any(l => l.StartsWith("From:"));
            bool hasMailMarker = block.Any(l => l.StartsWith("Received:") || l.StartsWith("Message-ID:") || l.StartsWith("Return-Path:"));
            if (!hasFrom || !hasMailMarker)
                return CommandResult.Fail("headers: " + a[0] + ": not an email message");
            return CommandResult.Ok(TextUtil.Join(block));
        }

        private static CommandResult Sha256Sum(CommandContext c, string[] a)
        {
            if (a.Length == 0) return BuiltinCommands.Usage("sha256sum", "sha256sum <file...>");
            var lines = new List<string>(); var errs = new List<string>();
            foreach (var f in a)
            {
                string content, reason;
                if (c.Session.TryReadFile(f, out content, out reason)) lines.Add(TextUtil.Sha256Hex(content) + "  " + f);
                else errs.Add("sha256sum: " + f + ": " + reason);
            }
            return BuiltinCommands.Finish(TextUtil.Join(lines), errs);
        }

        private static CommandResult Intel(CommandContext c, string[] a)
        {
            if (a.Length != 1) return BuiltinCommands.Usage("intel", "intel <domain | ip | sha256>");
            string key = a[0].Trim().ToLowerInvariant();
            string content, reason;
            if (!c.Session.TryReadFile(IntelFile, out content, out reason))
                return CommandResult.Fail("intel: threat-intelligence database unavailable (" + reason + ")");
            c.Session.State.RecordEvent("intel:" + key);
            foreach (var line in TextUtil.Lines(content).Skip(1))
            {
                var f = line.Split(new[] { ',' }, 4);
                if (f.Length == 4 && f[0].Trim().ToLowerInvariant() == key)
                    return CommandResult.Ok("Indicator : " + f[0] + "\nType      : " + f[1] + "\nVerdict   : " + f[2].ToUpperInvariant() + "\nNotes     : " + f[3]);
            }
            return CommandResult.Ok("No intelligence on '" + a[0] + "'. That is not proof it is safe - only that it is unknown.");
        }

        private static CommandResult UrlCheck(CommandContext c, string[] a)
        {
            if (a.Length != 1) return BuiltinCommands.Usage("urlcheck", "urlcheck <url>");
            string url = a[0].Trim();
            string baseUrl = url.Split('?')[0].ToLowerInvariant();
            string content, reason;
            if (!c.Session.TryReadFile(UrlReportFile, out content, out reason))
                return CommandResult.Fail("urlcheck: sandbox unavailable (" + reason + ")");
            c.Session.State.RecordEvent("urlcheck:" + baseUrl);
            foreach (var line in TextUtil.Lines(content))
            {
                var f = line.Split(new[] { '|' }, 3);
                if (f.Length == 3 && f[0].Trim().ToLowerInvariant() == baseUrl)
                    return CommandResult.Ok("URL     : " + url + "\nVerdict : " + f[1].Trim() + "\nDetails : " + f[2].Trim() + "\n(Analysed in the sandbox - the link was not visited.)");
            }
            return CommandResult.Ok("URL     : " + url + "\nVerdict : UNKNOWN\nDetails : No sandbox record. Treat as untrusted until analysed.");
        }

        private static CommandResult Quarantine(CommandContext c, string[] a)
        {
            if (a.Length == 0) return BuiltinCommands.Usage("quarantine", "quarantine <message-id...>");
            var s = c.Session;
            var inbox = s.Fs.Get(InboxDir); var qdir = s.Fs.Get(QuarantineDir);
            if (inbox == null || qdir == null) return CommandResult.Fail("quarantine: no mail system in this environment");
            var done = new List<string>(); var errs = new List<string>();
            foreach (var raw in a)
            {
                string id = raw.Trim().ToLowerInvariant();
                var node = inbox.Children.Values.FirstOrDefault(n => !n.IsDirectory && (n.Name.ToLowerInvariant() == id || n.Name.ToLowerInvariant().StartsWith(id + "_")));
                if (node == null)
                {
                    bool already = qdir.Children.Values.Any(n => n.Name.ToLowerInvariant().StartsWith(id + "_"));
                    errs.Add("quarantine: " + raw + ": " + (already ? "already quarantined" : "no such message in the inbox"));
                    continue;
                }
                string name = node.Name;
                if (!s.Fs.MoveInto(node.Path, QuarantineDir)) { errs.Add("quarantine: " + raw + ": could not move message"); continue; }
                s.State.RecordEvent("quarantine:" + id);
                done.Add(name);
            }
            return BuiltinCommands.Finish(done.Count == 0 ? "" : "Quarantined " + done.Count + " message(s): " + string.Join(", ", done), errs);
        }
    }
}
