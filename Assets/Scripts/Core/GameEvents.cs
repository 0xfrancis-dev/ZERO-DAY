using System;
using UnityEngine;

namespace ZeroDay
{
    /// <summary>
    /// Central static event hub. Systems publish here; UI and other systems subscribe.
    /// Subscribers must unsubscribe in OnDisable. All events are cleared on Play Mode entry.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<LogEntry> LogEntryAdded;
        public static event Action LogCleared;
        public static event Action<MissionData> MissionStarted;
        public static event Action<MissionData> AlertRaised;
        public static event Action<MissionData> InvestigationStarted;
        public static event Action<EvidenceData> EvidenceReviewed;
        public static event Action<EvidenceData, EvidenceFlag> EvidenceFlagged;
        public static event Action<ThreatAnalysisResult> AnalysisCompleted;
        public static event Action<DecisionResult> DecisionMade;
        public static event Action<MissionResult> MissionCompleted;
        public static event Action<MissionPhase> PhaseChanged;
        public static event Action<DashboardState> DashboardChanged;
        public static event Action ProgressChanged;
        public static event Action<SettingsData> SettingsChanged;
        public static event Action<GameState> GameStateChanged;

        public static void RaiseLogEntryAdded(LogEntry e) { if (LogEntryAdded != null) LogEntryAdded(e); }
        public static void RaiseLogCleared() { if (LogCleared != null) LogCleared(); }
        public static void RaiseMissionStarted(MissionData m) { if (MissionStarted != null) MissionStarted(m); }
        public static void RaiseAlertRaised(MissionData m) { if (AlertRaised != null) AlertRaised(m); }
        public static void RaiseInvestigationStarted(MissionData m) { if (InvestigationStarted != null) InvestigationStarted(m); }
        public static void RaiseEvidenceReviewed(EvidenceData e) { if (EvidenceReviewed != null) EvidenceReviewed(e); }
        public static void RaiseEvidenceFlagged(EvidenceData e, EvidenceFlag f) { if (EvidenceFlagged != null) EvidenceFlagged(e, f); }
        public static void RaiseAnalysisCompleted(ThreatAnalysisResult r) { if (AnalysisCompleted != null) AnalysisCompleted(r); }
        public static void RaiseDecisionMade(DecisionResult r) { if (DecisionMade != null) DecisionMade(r); }
        public static void RaiseMissionCompleted(MissionResult r) { if (MissionCompleted != null) MissionCompleted(r); }
        public static void RaisePhaseChanged(MissionPhase p) { if (PhaseChanged != null) PhaseChanged(p); }
        public static void RaiseDashboardChanged(DashboardState d) { if (DashboardChanged != null) DashboardChanged(d); }
        public static void RaiseProgressChanged() { if (ProgressChanged != null) ProgressChanged(); }
        public static void RaiseSettingsChanged(SettingsData s) { if (SettingsChanged != null) SettingsChanged(s); }
        public static void RaiseGameStateChanged(GameState s) { if (GameStateChanged != null) GameStateChanged(s); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            LogEntryAdded = null; LogCleared = null; MissionStarted = null; AlertRaised = null;
            InvestigationStarted = null; EvidenceReviewed = null; EvidenceFlagged = null;
            AnalysisCompleted = null; DecisionMade = null; MissionCompleted = null; PhaseChanged = null;
            DashboardChanged = null; ProgressChanged = null; SettingsChanged = null; GameStateChanged = null;
        }
    }
}
