using UnityEngine;

namespace ZeroDay
{
    public class SecurityDecisionManager : MonoBehaviour
    {
        public static SecurityDecisionManager Instance { get; private set; }
        public DecisionResult LastResult { get; private set; }
        public bool HasDecided { get { return LastResult != null; } }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void ResetForMission() { LastResult = null; }

        public bool CanDecide(out string reason)
        {
            reason = null;
            MissionManager mm = MissionManager.Instance;
            if (mm == null || mm.CurrentMission == null) { reason = "No active mission."; return false; }
            if (HasDecided) { reason = "A response has already been recorded for this incident."; return false; }
            if (!ThreatAnalysisManager.Instance.HasRun) { reason = "Run a threat analysis before committing to a response."; return false; }
            return true;
        }

        /// <summary>Grades and applies a response. Normally called through MissionManager.SubmitDecision.</summary>
        public DecisionResult Execute(SecurityDecision decision)
        {
            string reason;
            if (decision == SecurityDecision.None || !CanDecide(out reason)) return null;

            MissionManager mm = MissionManager.Instance;
            MissionData mission = mm.CurrentMission;
            DecisionOutcome outcome = mission.GetOutcome(decision);
            if (outcome == null) return null;

            DecisionEvaluation eval = DecisionEvaluator.Evaluate(mission, decision);
            bool dangerous = DecisionEvaluator.IsDangerousAllow(mission, decision);
            string target = mission.affectedTarget.ToUpperInvariant();

            string actionLine;
            switch (decision)
            {
                case SecurityDecision.BlockAccess: actionLine = "ACCESS BLOCKED: " + target; break;
                case SecurityDecision.AllowAccess: actionLine = "ACCESS ALLOWED: " + target; break;
                default: actionLine = "DEVICE ISOLATED: " + target; break;
            }

            LogLevel level = eval == DecisionEvaluation.Correct ? LogLevel.Success
                           : eval == DecisionEvaluation.Partial ? LogLevel.Warning : LogLevel.Critical;
            SecurityEventLogger log = SecurityEventLogger.Instance;
            log.LogOnce("decision", actionLine, LogCategory.Decision, level);

            string resultLine = eval == DecisionEvaluation.Correct ? "THREAT CONTAINED"
                              : eval == DecisionEvaluation.Partial ? "THREAT PARTIALLY CONTAINED"
                              : dangerous ? "UNAUTHORISED ACCESS PERMITTED: SECURITY BREACH" : "RESPONSE INEFFECTIVE: THREAT PERSISTS";
            log.LogOnce("decision-result", resultLine, LogCategory.Decision, level);

            mm.Dashboard.ApplyOutcome(outcome);
            AudioManager.Instance.Play(eval == DecisionEvaluation.Incorrect ? SoundId.SecurityWarning : SoundId.PanelOpen);

            LastResult = new DecisionResult
            {
                missionId = mission.missionId,
                decision = decision,
                evaluation = eval,
                dangerousAllow = dangerous,
                timestamp = SimClock.NowString,
                outcome = outcome
            };
            GameEvents.RaiseDecisionMade(LastResult);
            return LastResult;
        }
    }
}
