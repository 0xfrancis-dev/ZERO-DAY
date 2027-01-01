using System;
using System.Collections.Generic;
using System.Linq;
using ZeroDay.Engine.Campaign;
using ZeroDay.Engine.Core;
using ZeroDay.Engine.Narrative;
using ZeroDay.Engine.Persistence;

namespace ZeroDay.Engine.Server
{
    /// <summary>Certificates the server holds for a user. Authoritative: promotions it grants are confirmed, not provisional.</summary>
    public sealed class ServerQualifications : IQualificationProvider
    {
        private readonly HashSet<string> _held;
        public ServerQualifications(IEnumerable<string> certificates) { _held = new HashSet<string>(certificates ?? new string[0], StringComparer.Ordinal); }
        public bool IsAuthoritative { get { return true; } }
        public bool HasCertificate(string id) { return _held.Contains(id); }
    }

    /// <summary>
    /// The authoritative game logic that a server runs. A client never reports a SCORE: it submits the transcript of what it
    /// did (commands and dialogue choices) and the server replays it on its own copy of the deterministic engine, computing the
    /// result, pay, story and promotion itself. Request and response are JSON strings so any host (PHP, a CLI, a service) can call it.
    ///
    /// What this prevents: fabricated scores, fabricated certificates and fabricated promotions.
    /// What it cannot prevent: a player who knows the answers and scripts a perfect transcript (true of any client-side game).
    /// </summary>
    public static class ServerAuthority
    {
        public const int MaxTranscriptEntries = 3000, MaxEntryLength = 600;

        public static string Handle(string requestJson)
        {
            try
            {
                var req = Json.Parse(requestJson) as Dictionary<string, object>;
                if (req == null) return Fail("Request must be a JSON object.");
                string action = Str(req, "action");
                string err;
                CampaignProfile profile = LoadProfile(req, out err);
                if (err != null) return Fail(err);
                var certs = req.ContainsKey("certificates") && req["certificates"] != null ? ((List<object>)req["certificates"]).Cast<string>().ToList() : new List<string>();
                var mgr = new CampaignManager(profile, new ServerQualifications(certs));

                switch (action)
                {
                    case "career": return Ok(new Dictionary<string, object> { { "career", mgr.RenderCareer() }, { "profile", CampaignSave.Save(profile) }, { "summary", Summary(profile) } });
                    case "promote":
                    {
                        string msg = mgr.TryPromote();
                        return Ok(new Dictionary<string, object> { { "message", msg }, { "profile", CampaignSave.Save(profile) }, { "summary", Summary(profile) } });
                    }
                    case "start-attempt":
                    {
                        string missionId = Str(req, "missionId");
                        Difficulty mode;
                        if (!Enum.TryParse(Str(req, "difficulty"), out mode)) return Fail("Invalid difficulty.");
                        if (MissionCatalog.Create(missionId) == null) return Fail("Unknown mission '" + missionId + "'.");
                        if (!mgr.IsUnlocked(missionId)) return Fail("Mission " + missionId + " is locked: pass the previous mission first.");
                        return Ok(new Dictionary<string, object> { { "attemptId", profile.AttemptCounter + 1 }, { "missionId", missionId }, { "difficulty", mode.ToString() }, { "profile", CampaignSave.Save(profile) }, { "summary", Summary(profile) } });
                    }
                    case "submit-attempt": return SubmitAttempt(req, mgr, profile);
                    default: return Fail("Unknown action '" + action + "'.");
                }
            }
            catch (Exception ex) when (ex is FormatException || ex is InvalidCastException || ex is KeyNotFoundException || ex is ArgumentException || ex is OverflowException || ex is NullReferenceException)
            {
                return Fail("Malformed request: " + ex.Message);
            }
        }

        private static string SubmitAttempt(Dictionary<string, object> req, CampaignManager mgr, CampaignProfile profile)
        {
            string missionId = Str(req, "missionId");
            Difficulty mode;
            if (!Enum.TryParse(Str(req, "difficulty"), out mode)) return Fail("Invalid difficulty.");
            int attemptId = (int)Convert.ToInt64(req["attemptId"]);
            if (attemptId != profile.AttemptCounter + 1) return Fail("Attempt " + attemptId + " is not the next open attempt (expected " + (profile.AttemptCounter + 1) + "). Each attempt can be submitted once.");

            var entries = new List<TranscriptEntry>();
            var raw = (List<object>)req["transcript"];
            if (raw.Count > MaxTranscriptEntries) return Fail("Transcript too long (max " + MaxTranscriptEntries + " entries).");
            foreach (var e in raw.Cast<Dictionary<string, object>>())
            {
                var t = new TranscriptEntry { Kind = Str(e, "k"), Text = Str(e, "t"), Npc = e.ContainsKey("n") && Str(e, "n") != "" ? Str(e, "n") : null, Conversation = e.ContainsKey("c") ? (int)Convert.ToInt64(e["c"]) : 0 };
                if (t.Text.Length > MaxEntryLength) return Fail("A transcript entry is too long.");
                if (t.Kind != TranscriptEntry.Command && t.Kind != TranscriptEntry.Talk) return Fail("Unknown transcript entry kind '" + t.Kind + "'.");
                entries.Add(t);
            }

            string err;
            var session = mgr.StartMission(missionId, mode, out err);
            if (session == null) return Fail(err);
            if (!Replay(session, entries, out err)) return Fail("Transcript rejected: " + err);
            if (session.State.Result == null) return Fail("Transcript rejected: it never files a report, so there is no result to record.");

            var r = session.State.Result;
            return Ok(new Dictionary<string, object>
            {
                { "result", new Dictionary<string, object>
                    { { "passed", r.Passed }, { "score", r.Score }, { "rating", r.Rating }, { "feedback", r.Feedback.Cast<object>().ToList() } } },
                { "profile", CampaignSave.Save(profile) },
                { "summary", Summary(profile) }
            });
        }

        /// <summary>Re-performs a transcript on a session. Fails (never throws) if an entry cannot have happened.</summary>
        public static bool Replay(TerminalSession session, IEnumerable<TranscriptEntry> entries, out string error)
        {
            error = null;
            var runners = new Dictionary<int, DialogueRunner>();
            int i = 0;
            foreach (var e in entries)
            {
                i++;
                if (e.Kind == TranscriptEntry.Command)
                {
                    session.Execute(e.Text);
                    continue;
                }
                DialogueRunner r;
                if (!runners.TryGetValue(e.Conversation, out r))
                {
                    var graph = DialogueLibrary.Create(e.Npc, session.State);
                    if (graph == null) { error = "entry " + i + ": " + e.Npc + " has nothing to say."; return false; }
                    r = new DialogueRunner(graph, new DialogueContext { Sim = session.State, NpcId = e.Npc });
                    runners[e.Conversation] = r;
                }
                var texts = r.ChoiceTexts;
                int idx = -1;
                for (int k = 0; k < texts.Count; k++) if (texts[k] == e.Text) { idx = k; break; }
                if (!r.IsActive || idx < 0) { error = "entry " + i + ": '" + e.Text + "' was not an available reply."; return false; }
                r.Choose(idx);
            }
            return true;
        }

        private static CampaignProfile LoadProfile(Dictionary<string, object> req, out string error)
        {
            error = null;
            if (!req.ContainsKey("profile") || req["profile"] == null) return new CampaignProfile();
            var p = CampaignSave.Load((string)req["profile"], out error);
            return p;
        }

        private static Dictionary<string, object> Summary(CampaignProfile p)
        {
            return new Dictionary<string, object>
            {
                { "rank", p.Rank.Title }, { "rankIndex", p.RankIndex }, { "provisional", p.RankProvisional }, { "balance", p.Balance },
                { "passed", p.Missions.Values.Where(m => m.Passed).Select(m => (object)m.Id).OrderBy(x => (string)x, StringComparer.Ordinal).ToList() },
                { "attemptCounter", p.AttemptCounter }, { "ending", p.EndingId }
            };
        }

        private static string Str(Dictionary<string, object> d, string k) { return (string)d[k]; }

        private static string Ok(Dictionary<string, object> body)
        {
            body["ok"] = true;
            return Json.Serialize(body);
        }

        private static string Fail(string message)
        {
            return Json.Serialize(new Dictionary<string, object> { { "ok", false }, { "error", message } });
        }
    }
}
