using System;
using System.Collections.Generic;
using System.Linq;
using ZeroDay.Engine.Narrative;

namespace ZeroDay.Engine.Campaign
{
    public sealed class MissionRecord
    {
        public string Id;
        public int Attempts, BestScore, LastScore;
        public bool Passed;
    }

    /// <summary>Everything that persists between missions: story, trust, rank, pay and results.</summary>
    public sealed class CampaignProfile
    {
        public string PlayerName = "Trainee";
        public int RankIndex;
        /// <summary>True when the current rank was granted locally and not yet confirmed by the server.</summary>
        public bool RankProvisional;
        public long Balance;
        public int AttemptCounter, LastRecordedAttempt;
        public StoryState Story = new StoryState();
        public Dictionary<string, MissionRecord> Missions = new Dictionary<string, MissionRecord>(StringComparer.Ordinal);
        public List<string> Log = new List<string>();

        public CareerRank Rank { get { return CareerLadder.Ranks[RankIndex]; } }
        public bool Passed(string id) { MissionRecord r; return Missions.TryGetValue(id, out r) && r.Passed; }
        public int PassedCount { get { return Missions.Values.Count(m => m.Passed); } }
        public double AverageScore { get { var p = Missions.Values.Where(m => m.Passed).ToList(); return p.Count == 0 ? 0 : p.Average(m => m.BestScore); } }
        public double AverageTrust { get { return (Story.GetTrust("maya") + Story.GetTrust("elias")) / 2.0; } }

        /// <summary>The campaign ending reached so far (null until Mission 6 has been attempted).</summary>
        public string EndingId { get { return Story.Flags.Where(f => f.StartsWith("ending:")).Select(f => f.Substring(7)).FirstOrDefault(); } }

        public void AddLog(string line)
        {
            Log.Add(line);
            if (Log.Count > 50) Log.RemoveRange(0, Log.Count - 50);
        }
    }
}
