using System.Collections.Generic;
using UnityEngine;

namespace ZeroDay
{
    public class ScoreInput
    {
        public int keyTotal;
        public int keyReviewed;
        public int evidenceTotal;
        public int correctFlags;
        public int falsePositives;
        public bool investigationStarted;
        public bool analysisCompleted;
        public DecisionEvaluation evaluation;
        public bool dangerousAllow;
        public float elapsedSeconds;
        public float targetSeconds;
    }

    public class MissionScore
    {
        public int evidencePoints;
        public int identificationPoints;
        public int investigationPoints;
        public int decisionPoints;
        public int timePoints;
        public int penalty;
        public int total;
        public float elapsedSeconds;
        public PerformanceRating rating;
        public bool passed;
        public List<string> feedback = new List<string>();
        public List<string> improvements = new List<string>();
    }

    /// <summary>Pure scoring maths (unit-testable). Max 100 points.</summary>
    public static class ScoreCalculator
    {
        public const int EvidenceMax = 25;
        public const int IdentificationMax = 20;
        public const int InvestigationMax = 5;
        public const int DecisionMax = 40;
        public const int TimeMax = 10;
        public const int DangerousAllowPenalty = 15;
        public const int PassMark = 70;

        public static MissionScore Calculate(ScoreInput i)
        {
            var s = new MissionScore { elapsedSeconds = i.elapsedSeconds };

            s.evidencePoints = i.keyTotal <= 0 ? 0 : Mathf.RoundToInt(EvidenceMax * Mathf.Clamp01((float)i.keyReviewed / i.keyTotal));
            s.identificationPoints = i.evidenceTotal <= 0 ? 0 : Mathf.RoundToInt(IdentificationMax * Mathf.Clamp01((float)i.correctFlags / i.evidenceTotal));
            s.investigationPoints = (i.investigationStarted ? 2 : 0) + (i.analysisCompleted ? 3 : 0);

            switch (i.evaluation)
            {
                case DecisionEvaluation.Correct: s.decisionPoints = DecisionMax; break;
                case DecisionEvaluation.Partial: s.decisionPoints = DecisionMax / 2; break;
                default: s.decisionPoints = 0; break;
            }

            if (i.targetSeconds <= 0f || i.elapsedSeconds <= i.targetSeconds) s.timePoints = TimeMax;
            else if (i.elapsedSeconds >= i.targetSeconds * 3f) s.timePoints = 0;
            else s.timePoints = Mathf.RoundToInt(TimeMax * (1f - (i.elapsedSeconds - i.targetSeconds) / (i.targetSeconds * 2f)));

            s.penalty = i.dangerousAllow ? DangerousAllowPenalty : 0;
            int raw = s.evidencePoints + s.identificationPoints + s.investigationPoints + s.decisionPoints + s.timePoints - s.penalty;
            s.total = Mathf.Clamp(raw, 0, 100);

            if (s.total >= 90) s.rating = PerformanceRating.Excellent;
            else if (s.total >= 75) s.rating = PerformanceRating.Good;
            else if (s.total >= 60) s.rating = PerformanceRating.Satisfactory;
            else if (s.total >= 40) s.rating = PerformanceRating.NeedsImprovement;
            else s.rating = PerformanceRating.Failed;

            s.passed = i.evaluation != DecisionEvaluation.Incorrect && i.evaluation != DecisionEvaluation.None && s.total >= PassMark;

            if (i.keyTotal > 0 && i.keyReviewed == i.keyTotal) s.feedback.Add("You examined every key indicator before responding.");
            else s.improvements.Add("Review all key evidence before deciding (" + i.keyReviewed + " of " + i.keyTotal + " key indicators examined).");

            if (i.evidenceTotal > 0 && i.correctFlags == i.evidenceTotal) s.feedback.Add("Every evidence item was classified correctly.");
            else s.improvements.Add("Evidence classification: " + i.correctFlags + " of " + i.evidenceTotal + " items classified correctly. Review each item and flag it Suspicious or Benign.");

            if (i.falsePositives > 0)
                s.improvements.Add(i.falsePositives + " normal activity item(s) were flagged as suspicious. False positives waste analyst time and can disrupt legitimate users.");

            if (!i.analysisCompleted) s.improvements.Add("Run a threat analysis so your response is based on assessed evidence.");

            if (s.timePoints < TimeMax) s.improvements.Add("Response time exceeded the target of " + Mathf.RoundToInt(i.targetSeconds) + " seconds.");
            else s.feedback.Add("You responded within the target time.");

            if (i.dangerousAllow) s.improvements.Add("Allowing access during an active threat caused a severe penalty.");

            return s;
        }
    }
}
