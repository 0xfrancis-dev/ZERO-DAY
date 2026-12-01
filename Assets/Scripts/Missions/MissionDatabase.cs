using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ZeroDay
{
    [CreateAssetMenu(menuName = "ZERO-DAY/Mission Database", fileName = "MissionDatabase")]
    public class MissionDatabase : ScriptableObject
    {
        public List<MissionData> missions = new List<MissionData>();

        public int Count { get { return missions == null ? 0 : missions.Count; } }

        public MissionData GetById(int id)
        {
            if (missions == null) return null;
            foreach (MissionData m in missions)
                if (m != null && m.missionId == id) return m;
            return null;
        }

        public MissionData GetNext(int id)
        {
            if (missions == null) return null;
            int idx = missions.FindIndex(m => m != null && m.missionId == id);
            return idx >= 0 && idx + 1 < missions.Count ? missions[idx + 1] : null;
        }

        /// <summary>Returns human-readable data problems. Empty list = data is structurally sound.</summary>
        public List<string> Validate()
        {
            var problems = new List<string>();
            if (missions == null || missions.Count == 0)
            {
                problems.Add("Mission database is empty.");
                return problems;
            }

            var ids = new HashSet<int>();
            for (int i = 0; i < missions.Count; i++)
            {
                MissionData m = missions[i];
                if (m == null) { problems.Add("Mission slot " + i + " is empty."); continue; }

                string n = "Mission " + m.missionId + " (" + m.title + ")";
                if (!ids.Add(m.missionId)) problems.Add(n + ": duplicate mission id.");
                if (string.IsNullOrWhiteSpace(m.title)) problems.Add(n + ": missing title.");
                if (string.IsNullOrWhiteSpace(m.briefing)) problems.Add(n + ": missing briefing.");
                if (string.IsNullOrWhiteSpace(m.alertTitle)) problems.Add(n + ": missing alert title.");
                if (m.expectedDecision == SecurityDecision.None) problems.Add(n + ": no expected decision.");
                if (m.partialDecision != SecurityDecision.None && m.partialDecision == m.expectedDecision)
                    problems.Add(n + ": partial decision equals expected decision.");
                if (m.evidence == null || m.evidence.Count < 3 || m.evidence.Any(e => e == null))
                    problems.Add(n + ": needs at least 3 evidence items and none may be empty.");
                if (m.KeyEvidenceCount < 2) problems.Add(n + ": needs at least 2 indicator evidence items.");
                foreach (SecurityDecision d in Enum.GetValues(typeof(SecurityDecision)))
                {
                    if (d == SecurityDecision.None) continue;
                    if (m.GetOutcome(d) == null) problems.Add(n + ": missing outcome for " + d + ".");
                }
            }
            return problems;
        }
    }
}
