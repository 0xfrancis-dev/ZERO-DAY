using UnityEngine;

namespace ZeroDay
{
    [CreateAssetMenu(menuName = "ZERO-DAY/Evidence", fileName = "Evidence_")]
    public class EvidenceData : ScriptableObject
    {
        public string evidenceId;
        public string displayName;
        public EvidenceCategory category;
        [TextArea(2, 6)] public string description;
        public Severity riskSignificance;
        [Tooltip("True when this item is a genuine indicator of compromise. False items are normal activity (decoys).")]
        public bool isIndicator;
        [TextArea(2, 6)] public string investigationRelevance;
        [TextArea(3, 12)] public string rawData;
    }
}
