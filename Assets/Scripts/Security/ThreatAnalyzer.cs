using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ZeroDay
{
    /// <summary>
    /// Pure analysis logic: turns the evidence the player has actually reviewed into an assessment.
    /// Unreviewed evidence is never revealed, so the investigation genuinely matters.
    /// </summary>
    public static class ThreatAnalyzer
    {
        public const float ConclusiveConfidence = 0.6f;

        public static ThreatAnalysisResult Analyze(MissionData mission, IEnumerable<EvidenceData> reviewedEvidence,
                                                   Func<EvidenceData, EvidenceFlag> flagOf)
        {
            var result = new ThreatAnalysisResult { missionId = mission.missionId };
            List<EvidenceData> reviewed = reviewedEvidence == null ? new List<EvidenceData>() : reviewedEvidence.ToList();
            List<EvidenceData> indicators = reviewed.Where(e => e.isIndicator).ToList();

            result.evidenceReviewed = reviewed.Count;
            result.indicatorsFound = indicators.Count;
            result.indicatorsTotal = mission.KeyEvidenceCount;
            result.confidence = result.indicatorsTotal == 0 ? 0f : (float)indicators.Count / result.indicatorsTotal;
            result.isConclusive = result.confidence >= ConclusiveConfidence;

            if (indicators.Count == 0)
            {
                result.assessedSeverity = Severity.Low;
            }
            else
            {
                Severity top = indicators.Max(e => e.riskSignificance);
                if (result.confidence >= 1f && top < Severity.Critical) top = (Severity)((int)top + 1);
                result.assessedSeverity = top;
            }

            foreach (EvidenceData e in indicators)
            {
                result.indicatorNames.Add(e.displayName);
                result.reasoning.Add(e.displayName + ": " + e.investigationRelevance);
            }

            if (flagOf != null)
            {
                foreach (EvidenceData e in reviewed.Where(x => !x.isIndicator && flagOf(x) == EvidenceFlag.Suspicious))
                {
                    string note = e.displayName + " was flagged suspicious, but it is consistent with normal activity. " + e.investigationRelevance;
                    result.falsePositives.Add(note);
                    result.reasoning.Add("FALSE POSITIVE: " + note);
                }
            }

            int missing = result.indicatorsTotal - result.indicatorsFound;
            if (missing > 0)
                result.reasoning.Add(missing + " potential indicator(s) not yet confirmed. Confidence is reduced until more evidence is reviewed.");

            int pct = Mathf.RoundToInt(result.confidence * 100f);
            if (result.indicatorsFound == 0)
            {
                result.summary = "No indicators of compromise identified in the evidence reviewed so far. Review more evidence before committing to a response.";
            }
            else if (result.isConclusive)
            {
                result.summary = mission.incidentSummary + " Assessed severity: " + result.assessedSeverity.Upper() + " (confidence " + pct + "%).";
            }
            else
            {
                result.summary = "INCONCLUSIVE: " + result.indicatorsFound + " of " + result.indicatorsTotal
                    + " key indicators confirmed (confidence " + pct + "%). Review additional evidence before committing to a response.";
            }

            result.recommendedDecision = result.isConclusive ? mission.expectedDecision : SecurityDecision.None;
            return result;
        }
    }
}
