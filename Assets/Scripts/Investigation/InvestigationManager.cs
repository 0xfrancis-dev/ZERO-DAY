using UnityEngine;

namespace ZeroDay
{
    public class InvestigationManager : MonoBehaviour
    {
        public static InvestigationManager Instance { get; private set; }
        public bool HasStarted { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void ResetForMission() { HasStarted = false; }

        /// <summary>Called when the player presses INVESTIGATE on the alert.</summary>
        public bool Begin()
        {
            MissionManager mm = MissionManager.Instance;
            if (mm == null || mm.CurrentMission == null || mm.Phase < MissionPhase.AlertActive) return false;
            if (HasStarted) return true;

            HasStarted = true;
            mm.SetPhase(MissionPhase.Investigating);
            SecurityEventLogger.Instance.LogOnce("investigation", "INVESTIGATION STARTED", LogCategory.Investigation);
            GameEvents.RaiseInvestigationStarted(mm.CurrentMission);
            return true;
        }

        public bool IsOptionAvailable(InvestigationOption option, out string reason)
        {
            reason = null;
            if (!HasStarted) { reason = "Start the investigation from the alert first."; return false; }

            switch (option)
            {
                case InvestigationOption.RunThreatAnalysis:
                    if (EvidenceManager.Instance.ReviewedCount == 0)
                    { reason = "Review at least one piece of evidence first."; return false; }
                    break;
                case InvestigationOption.OpenDecisionConsole:
                    if (!ThreatAnalysisManager.Instance.HasRun)
                    { reason = "Complete a threat analysis first."; return false; }
                    break;
            }
            return true;
        }

        public static string Label(InvestigationOption option)
        {
            switch (option)
            {
                case InvestigationOption.ReviewEvidence: return "REVIEW EVIDENCE";
                case InvestigationOption.RunThreatAnalysis: return "RUN THREAT ANALYSIS";
                default: return "OPEN DECISION CONSOLE";
            }
        }
    }
}
