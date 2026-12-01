using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace ZeroDay
{
    public class IncidentReport
    {
        public string reportId;
        public int missionId;
        public string missionTitle;
        public string affectedTarget;
        public Severity severity;
        public string detectionTime;
        public string incidentSummary;
        public string analysisSummary;
        public List<string> analysisReasoning = new List<string>();
        public List<string> evidenceLines = new List<string>();
        public List<string> timeline = new List<string>();
        public string decisionLabel;
        public DecisionEvaluation evaluation;
        public string outcomeText;
        public string explanation;
        public string recommendedAction;
        public string correctResponseExplanation;
        public int score;
        public PerformanceRating rating;
        public bool passed;
        public List<string> feedback = new List<string>();
        public List<string> improvements = new List<string>();

        public string ToText()
        {
            var sb = new StringBuilder();
            sb.AppendLine("NEXUS // SECURITY OPERATIONS CENTER");
            sb.AppendLine("INCIDENT REPORT " + reportId);
            sb.AppendLine("==================================================");
            sb.AppendLine("Mission:        " + missionId.ToString("00") + " - " + missionTitle);
            sb.AppendLine("Affected:       " + affectedTarget);
            sb.AppendLine("Severity:       " + severity.Upper());
            sb.AppendLine("Detected:       " + detectionTime);
            sb.AppendLine();
            sb.AppendLine("INCIDENT SUMMARY");
            sb.AppendLine(incidentSummary);
            sb.AppendLine();
            sb.AppendLine("EVIDENCE");
            foreach (string l in evidenceLines) sb.AppendLine("  " + l);
            sb.AppendLine();
            sb.AppendLine("THREAT ANALYSIS");
            sb.AppendLine(analysisSummary);
            foreach (string r in analysisReasoning) sb.AppendLine("  - " + r);
            sb.AppendLine();
            sb.AppendLine("RESPONSE");
            sb.AppendLine("Decision:       " + decisionLabel + " (" + evaluation.ToString().ToUpperInvariant() + ")");
            sb.AppendLine(outcomeText);
            sb.AppendLine("Why: " + explanation);
            sb.AppendLine();
            sb.AppendLine("CORRECT RESPONSE");
            sb.AppendLine(correctResponseExplanation);
            sb.AppendLine("Recommended action: " + recommendedAction);
            sb.AppendLine();
            sb.AppendLine("TIMELINE");
            foreach (string t in timeline) sb.AppendLine("  " + t);
            sb.AppendLine();
            sb.AppendLine("PERFORMANCE");
            sb.AppendLine("Score: " + score + "/100   Rating: " + rating.Label() + "   Status: " + (passed ? "MISSION COMPLETE" : "MISSION FAILED"));
            foreach (string f in feedback) sb.AppendLine("  + " + f);
            foreach (string im in improvements) sb.AppendLine("  ! " + im);
            return sb.ToString();
        }
    }

    public class IncidentReportManager : MonoBehaviour
    {
        public static IncidentReportManager Instance { get; private set; }
        public IncidentReport LastReport { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void ResetForMission() { LastReport = null; }

        public IncidentReport Generate(MissionData mission, DecisionResult decision, MissionScore score)
        {
            EvidenceManager ev = EvidenceManager.Instance;
            ThreatAnalysisResult analysis = ThreatAnalysisManager.Instance.Result;

            var r = new IncidentReport
            {
                reportId = "INC-" + mission.missionId.ToString("00") + "-" + DateTime.UtcNow.ToString("yyMMdd-HHmm"),
                missionId = mission.missionId,
                missionTitle = mission.title,
                affectedTarget = mission.affectedTarget,
                severity = mission.alertSeverity,
                detectionTime = mission.detectionTime,
                incidentSummary = mission.incidentSummary,
                analysisSummary = analysis != null ? analysis.summary : "No analysis was performed.",
                decisionLabel = decision.decision.Label(),
                evaluation = decision.evaluation,
                outcomeText = decision.outcome.outcomeText,
                explanation = decision.outcome.explanation,
                recommendedAction = mission.recommendedActionText,
                correctResponseExplanation = mission.correctResponseExplanation,
                score = score.total,
                rating = score.rating,
                passed = score.passed
            };

            if (analysis != null) r.analysisReasoning.AddRange(analysis.reasoning);

            foreach (EvidenceData e in ev.Available)
            {
                string status = ev.IsReviewed(e) ? "reviewed" : "NOT REVIEWED";
                string flag = ev.GetFlag(e).ToString().ToLowerInvariant();
                string truth = e.isIndicator ? "indicator of compromise" : "normal activity";
                r.evidenceLines.Add(e.displayName + " [" + e.category.Label() + ", " + e.riskSignificance.Upper() + "] - " + status + ", flagged " + flag + " (actually: " + truth + ")");
            }

            foreach (LogEntry entry in SecurityEventLogger.Instance.SnapshotChronological())
                r.timeline.Add(entry.Formatted);

            r.feedback.AddRange(score.feedback);
            r.improvements.AddRange(score.improvements);

            LastReport = r;
            return r;
        }

        /// <summary>Writes the report to persistentDataPath/Reports and returns the path (null on failure).</summary>
        public string Export(IncidentReport report)
        {
            if (report == null) return null;
            try
            {
                string dir = Path.Combine(Application.persistentDataPath, "Reports");
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, report.reportId + ".txt");
                File.WriteAllText(path, report.ToText());
                return path;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ZERO//DAY] Could not export report: " + ex.Message);
                return null;
            }
        }
    }
}
