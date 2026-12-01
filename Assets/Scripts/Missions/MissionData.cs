using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace ZeroDay
{
    [Serializable]
    public class DialogueLine
    {
        public string speaker;
        [TextArea(1, 4)] public string text;
    }

    [Serializable]
    public class DecisionOutcome
    {
        public SecurityDecision decision;
        [TextArea(2, 6)] public string outcomeText;
        [TextArea(2, 6)] public string explanation;
        public ThreatLevel resultingThreatLevel;
        public SystemStatus resultingSystemStatus;
        public NetworkStatus resultingNetworkStatus;
        public bool resolvesAlert;
    }

    [CreateAssetMenu(menuName = "ZERO-DAY/Mission", fileName = "Mission_")]
    public class MissionData : ScriptableObject
    {
        [Header("Identity")]
        public int missionId = 1;
        public string title;
        public string subtitle;
        public string conceptsTaught;

        [Header("Narrative")]
        [TextArea(3, 10)] public string briefing;
        public DialogueLine[] briefingDialogue;
        public DialogueLine[] debriefDialogue;

        [Header("Alert")]
        public string alertTitle;
        [TextArea(2, 6)] public string alertDescription;
        public string affectedTarget;
        public Severity alertSeverity = Severity.High;
        public ThreatLevel initialThreatLevel = ThreatLevel.Elevated;
        [Tooltip("hh:mm:ss shown as the SOC clock before the alert fires")] public string simulationStartTime = "14:32:00";
        [Tooltip("hh:mm:ss detection time shown on the alert")] public string detectionTime = "14:32:08";

        [Header("Evidence")]
        public List<EvidenceData> evidence = new List<EvidenceData>();

        [Header("Assessment")]
        [TextArea(2, 6)] public string incidentSummary;
        [TextArea(2, 6)] public string recommendedActionText;
        [TextArea(2, 8)] public string correctResponseExplanation;
        public SecurityDecision expectedDecision = SecurityDecision.BlockAccess;
        [Tooltip("A response that partially contains the incident (half decision credit). None = no partial credit.")]
        public SecurityDecision partialDecision = SecurityDecision.None;
        public DecisionOutcome[] outcomes;
        public float targetTimeSeconds = 300f;

        public int KeyEvidenceCount
        {
            get { return evidence == null ? 0 : evidence.Count(e => e != null && e.isIndicator); }
        }

        public IEnumerable<EvidenceData> KeyEvidence
        {
            get { return evidence == null ? Enumerable.Empty<EvidenceData>() : evidence.Where(e => e != null && e.isIndicator); }
        }

        public DecisionOutcome GetOutcome(SecurityDecision decision)
        {
            if (outcomes == null) return null;
            foreach (DecisionOutcome o in outcomes)
                if (o != null && o.decision == decision) return o;
            return null;
        }

        public TimeSpan GetSimulationStart() { return ParseTime(simulationStartTime, new TimeSpan(14, 32, 0)); }
        public TimeSpan GetDetectionTime() { return ParseTime(detectionTime, new TimeSpan(14, 32, 8)); }

        static TimeSpan ParseTime(string s, TimeSpan fallback)
        {
            TimeSpan t;
            return TimeSpan.TryParse(s, CultureInfo.InvariantCulture, out t) ? t : fallback;
        }
    }
}
