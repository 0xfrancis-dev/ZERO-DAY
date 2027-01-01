using System;
using System.Collections.Generic;
using System.Linq;
using ZeroDay.Engine.Core;
using ZeroDay.Engine.Narrative;
using ZeroDay.Engine.Persistence;

namespace ZeroDay.Engine.Campaign
{
    /// <summary>Versioned, checksummed profile file (same envelope as mission saves). Local only: the server stays authoritative.</summary>
    public static class CampaignSave
    {
        public const int CurrentVersion = 1;
        public const string Slot = "profile";

        public static string Save(CampaignProfile p)
        {
            var payload = new Dictionary<string, object>
            {
                { "rank", p.RankIndex }, { "provisional", p.RankProvisional }, { "balance", p.Balance },
                { "attemptCounter", p.AttemptCounter }, { "lastRecorded", p.LastRecordedAttempt },
                { "story", StoryJson.ToJson(p.Story) },
                { "missions", p.Missions.Values.OrderBy(m => m.Id, StringComparer.Ordinal).Select(m => (object)new Dictionary<string, object>
                    { { "id", m.Id }, { "attempts", m.Attempts }, { "best", m.BestScore }, { "last", m.LastScore }, { "passed", m.Passed } }).ToList() },
                { "log", p.Log.Cast<object>().ToList() }
            };
            string pj = Json.Serialize(payload);
            return Json.Serialize(new Dictionary<string, object> { { "version", CurrentVersion }, { "checksum", TextUtil.Sha256Hex(pj) }, { "payload", pj } });
        }

        public static CampaignProfile Load(string json, out string error)
        {
            error = null;
            try
            {
                if (string.IsNullOrWhiteSpace(json)) { error = "Profile file is empty."; return null; }
                var env = Json.Parse(json) as Dictionary<string, object>;
                if (env == null) { error = "Profile file is not valid."; return null; }
                long version = Convert.ToInt64(env["version"]);
                if (version != CurrentVersion) { error = "Unsupported profile version " + version + "."; return null; }
                string pj = (string)env["payload"];
                if (!string.Equals(TextUtil.Sha256Hex(pj), (string)env["checksum"], StringComparison.OrdinalIgnoreCase))
                { error = "Profile failed its integrity check (corrupted or modified)."; return null; }

                var d = (Dictionary<string, object>)Json.Parse(pj);
                var p = new CampaignProfile();
                p.RankIndex = (int)Convert.ToInt64(d["rank"]);
                if (p.RankIndex < 0 || p.RankIndex >= CareerLadder.Ranks.Count) { error = "Profile has an invalid rank."; return null; }
                p.RankProvisional = (bool)d["provisional"];
                p.Balance = Convert.ToInt64(d["balance"]);
                p.AttemptCounter = (int)Convert.ToInt64(d["attemptCounter"]);
                p.LastRecordedAttempt = (int)Convert.ToInt64(d["lastRecorded"]);
                StoryJson.ReadInto(p.Story, (Dictionary<string, object>)d["story"]);
                p.PlayerName = p.Story.PlayerName;
                foreach (var m in ((List<object>)d["missions"]).Cast<Dictionary<string, object>>())
                {
                    var r = new MissionRecord
                    {
                        Id = (string)m["id"], Attempts = (int)Convert.ToInt64(m["attempts"]), BestScore = (int)Convert.ToInt64(m["best"]),
                        LastScore = (int)Convert.ToInt64(m["last"]), Passed = (bool)m["passed"]
                    };
                    p.Missions[r.Id] = r;
                }
                p.Log.AddRange(((List<object>)d["log"]).Cast<string>());
                return p;
            }
            catch (Exception ex) when (ex is FormatException || ex is InvalidCastException || ex is KeyNotFoundException || ex is OverflowException || ex is ArgumentException)
            {
                error = "Profile is damaged: " + ex.Message;
                return null;
            }
        }

        public static void SaveToStore(ISaveStore store, CampaignProfile p) { store.Write(Slot, Save(p)); }

        /// <summary>Loads the profile, falling back to its backup; a missing profile yields a fresh one (error stays null).</summary>
        public static CampaignProfile LoadFromStore(ISaveStore store, out string error)
        {
            error = null; string first = null;
            foreach (var name in new[] { Slot, Slot + ".bak" })
            {
                if (!store.Exists(name)) continue;
                string err; var p = Load(store.Read(name), out err);
                if (p != null) return p;
                if (first == null) first = err;
            }
            error = first;                       // null when there was simply no profile yet
            return null;
        }
    }
}
