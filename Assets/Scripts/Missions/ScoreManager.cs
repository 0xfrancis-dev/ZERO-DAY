using UnityEngine;

namespace ZeroDay
{
    public class ScoreManager : MonoBehaviour
    {
        public static ScoreManager Instance { get; private set; }
        public MissionScore LastScore { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public MissionScore Calculate(MissionData mission, DecisionResult decision, float elapsedSeconds)
        {
            EvidenceManager ev = EvidenceManager.Instance;
            var input = new ScoreInput
            {
                keyTotal = ev.KeyTotal,
                keyReviewed = ev.KeyReviewed,
                evidenceTotal = ev.Available.Count,
                correctFlags = ev.CorrectFlagCount,
                falsePositives = ev.FalsePositiveCount,
                investigationStarted = InvestigationManager.Instance.HasStarted,
                analysisCompleted = ThreatAnalysisManager.Instance.HasRun,
                evaluation = decision.evaluation,
                dangerousAllow = decision.dangerousAllow,
                elapsedSeconds = elapsedSeconds,
                targetSeconds = mission.targetTimeSeconds
            };
            LastScore = ScoreCalculator.Calculate(input);
            return LastScore;
        }
    }
}
