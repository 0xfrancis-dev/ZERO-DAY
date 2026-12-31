using System;
using System.Collections.Generic;
using System.Linq;
using ZeroDay.Engine.Narrative;
using ZeroDay.Engine.Persistence;
using ZeroDay.Engine.Training;

namespace ZeroDay.Engine.Campaign
{
    public sealed class AchievementDef
    {
        public string Id, Title, Description;
        public Func<CampaignProfile, LabProgress, bool> Earned;
    }

    /// <summary>
    /// Local game badges. They are DERIVED from the career profile and lab progress (nothing can be granted by editing a list),
    /// but they are UNOFFICIAL until the platform records them: Laravel owns official achievements and no endpoint for them exists yet.
    /// </summary>
    public static class Achievements
    {
        private static List<AchievementDef> _all;
        public static IList<AchievementDef> All { get { return _all ?? (_all = Build()); } }

        private static List<AchievementDef> Build()
        {
            var l = new List<AchievementDef>();
            Func<string, string, string, Func<CampaignProfile, LabProgress, bool>, AchievementDef> add = (id, t, d, f) => { var a = new AchievementDef { Id = id, Title = t, Description = d, Earned = f }; l.Add(a); return a; };

            foreach (var id in CampaignManager.MissionOrder())
            {
                string mid = id; var m = MissionCatalog.Create(mid);
                add("pass-" + mid, "Cleared: " + m.Title, "Pass mission " + mid + ".", (p, lab) => p.Passed(mid));
            }
            add("all-missions", "Case Closed", "Pass all six missions.", (p, lab) => CampaignManager.MissionOrder().All(p.Passed));
            add("flawless", "Flawless", "Score 100 on any mission.", (p, lab) => p.Missions.Values.Any(r => r.BestScore >= 100));
            add("sharp", "Sharp Eye", "Average 90 or more across passed missions (at least three).", (p, lab) => p.PassedCount >= 3 && p.AverageScore >= 90);
            add("promoted", "Moving Up", "Earn your first promotion.", (p, lab) => p.RankIndex >= 1);
            add("top-rank", "Top of the Ladder", "Reach the highest rank.", (p, lab) => p.RankIndex >= CareerLadder.Ranks.Count - 1);
            add("trusted", "Trusted Colleague", "Reach +3 average trust with Maya and Elias.", (p, lab) => p.AverageTrust >= 3);
            add("ending", "Campaign Complete", "Reach any campaign ending.", (p, lab) => p.EndingId != null);
            add("first-lesson", "First Steps", "Finish any Training Lab lesson.", (p, lab) => lab != null && lab.Count >= 1);
            foreach (LabTrack track in Enum.GetValues(typeof(LabTrack)))
            {
                LabTrack t = track;
                add("track-" + t.ToString().ToLowerInvariant(), t + " Graduate", "Finish every " + t + " lesson in the Training Lab.",
                    (p, lab) => lab != null && LabCurriculum.All.Where(x => x.Track == t).All(x => lab.IsDone(x.Id)));
            }
            add("lab-complete", "Lab Graduate", "Finish the whole Training Lab.", (p, lab) => lab != null && lab.Count >= lab.Total);
            return l;
        }

        public static HashSet<string> Evaluate(CampaignProfile profile, LabProgress lab)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (profile == null) return set;
            foreach (var a in All) { bool ok; try { ok = a.Earned(profile, lab); } catch (Exception) { ok = false; } if (ok) set.Add(a.Id); }
            return set;
        }

        public static AchievementDef Find(string id) { return All.FirstOrDefault(a => a.Id == id); }
    }

    /// <summary>Remembers which badges the player has already been told about, so a toast shows only once.</summary>
    public sealed class AchievementLedger
    {
        public HashSet<string> Seen = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Returns badges earned since the last call and marks them as seen.</summary>
        public List<AchievementDef> Collect(CampaignProfile profile, LabProgress lab)
        {
            var fresh = new List<AchievementDef>();
            foreach (var id in Achievements.Evaluate(profile, lab))
                if (Seen.Add(id)) fresh.Add(Achievements.Find(id));
            return fresh;
        }

        public string ToJson() { return Json.Serialize(new Dictionary<string, object> { { "version", 1 }, { "seen", Seen.OrderBy(x => x, StringComparer.Ordinal).Select(x => (object)x).ToList() } }); }

        public static AchievementLedger FromJson(string json)
        {
            var l = new AchievementLedger();
            try
            {
                var d = Json.Parse(json ?? "") as Dictionary<string, object>;
                var list = d != null && d.ContainsKey("seen") ? d["seen"] as List<object> : null;
                if (list != null) foreach (var o in list) { var id = o as string; if (id != null && Achievements.Find(id) != null) l.Seen.Add(id); }
            }
            catch (FormatException) { }
            return l;
        }
    }
}
