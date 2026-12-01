using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ZeroDay
{
    public class EvidenceManager : MonoBehaviour
    {
        public static EvidenceManager Instance { get; private set; }

        readonly List<EvidenceData> available = new List<EvidenceData>();
        readonly HashSet<string> reviewed = new HashSet<string>();
        readonly Dictionary<string, EvidenceFlag> flags = new Dictionary<string, EvidenceFlag>();

        public IReadOnlyList<EvidenceData> Available { get { return available; } }
        public int ReviewedCount { get { return reviewed.Count; } }
        public int KeyTotal { get { return available.Count(e => e.isIndicator); } }
        public int KeyReviewed { get { return available.Count(e => e.isIndicator && reviewed.Contains(e.evidenceId)); } }
        public IEnumerable<EvidenceData> Reviewed { get { return available.Where(e => reviewed.Contains(e.evidenceId)); } }

        public int CorrectFlagCount { get { return available.Count(IsFlagCorrect); } }
        public int FalsePositiveCount { get { return available.Count(e => !e.isIndicator && GetFlag(e) == EvidenceFlag.Suspicious); } }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void LoadForMission(MissionData mission)
        {
            available.Clear();
            reviewed.Clear();
            flags.Clear();
            if (mission == null || mission.evidence == null) return;
            foreach (EvidenceData e in mission.evidence)
                if (e != null) available.Add(e);
        }

        public bool IsReviewed(EvidenceData e) { return e != null && reviewed.Contains(e.evidenceId); }

        public EvidenceFlag GetFlag(EvidenceData e)
        {
            EvidenceFlag f;
            return e != null && flags.TryGetValue(e.evidenceId, out f) ? f : EvidenceFlag.Unflagged;
        }

        /// <summary>Marks evidence as examined. Returns true only the first time.</summary>
        public bool Review(EvidenceData e)
        {
            if (e == null || !available.Contains(e)) return false;
            bool first = reviewed.Add(e.evidenceId);
            if (first)
            {
                SecurityEventLogger.Instance.LogOnce("review:" + e.evidenceId,
                    "EVIDENCE REVIEWED: " + e.displayName.ToUpperInvariant(), LogCategory.Evidence);
                GameEvents.RaiseEvidenceReviewed(e);
            }
            return first;
        }

        /// <summary>Player classification of a reviewed item. Unreviewed items cannot be flagged.</summary>
        public bool SetFlag(EvidenceData e, EvidenceFlag flag)
        {
            if (!IsReviewed(e) || GetFlag(e) == flag) return false;
            flags[e.evidenceId] = flag;
            if (flag != EvidenceFlag.Unflagged)
            {
                SecurityEventLogger.Instance.LogOnce("flag:" + e.evidenceId + ":" + flag,
                    "EVIDENCE FLAGGED " + flag.ToString().ToUpperInvariant() + ": " + e.displayName.ToUpperInvariant(),
                    LogCategory.Evidence, flag == EvidenceFlag.Suspicious ? LogLevel.Warning : LogLevel.Info);
            }
            GameEvents.RaiseEvidenceFlagged(e, flag);
            return true;
        }

        public bool IsFlagCorrect(EvidenceData e)
        {
            EvidenceFlag f = GetFlag(e);
            return (f == EvidenceFlag.Suspicious && e.isIndicator) || (f == EvidenceFlag.Benign && !e.isIndicator);
        }
    }
}
