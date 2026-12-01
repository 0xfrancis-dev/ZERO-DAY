using UnityEngine;

namespace ZeroDay
{
    public class ThreatAnalysisManager : MonoBehaviour
    {
        public static ThreatAnalysisManager Instance { get; private set; }
        public ThreatAnalysisResult Result { get; private set; }
        public bool HasRun { get { return Result != null; } }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void ResetForMission() { Result = null; }

        public bool CanRun(out string reason)
        {
            reason = null;
            MissionManager mm = MissionManager.Instance;
            if (mm == null || mm.CurrentMission == null) { reason = "No active mission."; return false; }
            if (!InvestigationManager.Instance.HasStarted) { reason = "Start the investigation first."; return false; }
            if (mm.Phase >= MissionPhase.Decided) { reason = "This incident has already been resolved."; return false; }
            if (EvidenceManager.Instance.ReviewedCount == 0) { reason = "Review at least one piece of evidence first."; return false; }
            return true;
        }

        /// <summary>Analyses only the evidence the player has reviewed. Can be re-run after reviewing more.</summary>
        public ThreatAnalysisResult RunAnalysis()
        {
            string reason;
            if (!CanRun(out reason)) return null;

            EvidenceManager ev = EvidenceManager.Instance;
            bool firstRun = Result == null;
            Result = ThreatAnalyzer.Analyze(MissionManager.Instance.CurrentMission, ev.Reviewed, ev.GetFlag);

            SecurityEventLogger.Instance.LogOnce("analysis:" + ev.ReviewedCount,
                firstRun ? "THREAT ANALYSIS COMPLETED" : "THREAT ANALYSIS UPDATED",
                LogCategory.Analysis, Result.isConclusive ? LogLevel.Warning : LogLevel.Info);

            GameEvents.RaiseAnalysisCompleted(Result);
            return Result;
        }
    }
}
