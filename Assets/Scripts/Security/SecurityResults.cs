using System;
using System.Collections.Generic;

namespace ZeroDay
{
    [Serializable]
    public class LogEntry
    {
        public string timestamp;
        public LogCategory category;
        public LogLevel level;
        public string message;
        public string Formatted { get { return "[" + timestamp + "] " + message; } }
    }

    public class ThreatAnalysisResult
    {
        public int missionId;
        public int evidenceReviewed;
        public int indicatorsFound;
        public int indicatorsTotal;
        public float confidence;
        public bool isConclusive;
        public Severity assessedSeverity;
        public SecurityDecision recommendedDecision;
        public string summary;
        public List<string> indicatorNames = new List<string>();
        public List<string> reasoning = new List<string>();
        public List<string> falsePositives = new List<string>();
    }

    public class DecisionResult
    {
        public int missionId;
        public SecurityDecision decision;
        public DecisionEvaluation evaluation;
        public bool dangerousAllow;
        public string timestamp;
        public DecisionOutcome outcome;
    }
}
