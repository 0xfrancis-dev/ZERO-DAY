using UnityEngine;

namespace ZeroDay
{
    /// <summary>Orchestrates one mission from briefing to report. UI talks to this class.</summary>
    public class MissionManager : MonoBehaviour
    {
        public static MissionManager Instance { get; private set; }

        public MissionDatabase Database { get; private set; }
        public MissionData CurrentMission { get; private set; }
        public MissionPhase Phase { get; private set; }
        public DashboardState Dashboard { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public MissionResult LastResult { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            Dashboard = new DashboardState();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }
        void OnEnable() { GameEvents.AnalysisCompleted += OnAnalysisCompleted; }
        void OnDisable() { GameEvents.AnalysisCompleted -= OnAnalysisCompleted; }

        void OnAnalysisCompleted(ThreatAnalysisResult result) { SetPhase(MissionPhase.Analysed); }

        void Update()
        {
            // The mission timer and SOC clock run from the moment the alert fires until a decision is made.
            if (Phase >= MissionPhase.AlertActive && Phase <= MissionPhase.Analysed)
            {
                ElapsedSeconds += Time.deltaTime;
                SimClock.Tick(Time.deltaTime);
            }
        }

        public void Initialize(MissionDatabase database) { Database = database; }

        public bool IsUnlocked(int missionId)
        {
            return SaveManager.Instance != null && SaveManager.Instance.IsMissionUnlocked(missionId);
        }

        /// <summary>Phases only move forward within a mission.</summary>
        public void SetPhase(MissionPhase phase)
        {
            if (phase <= Phase) return;
            Phase = phase;
            GameEvents.RaisePhaseChanged(phase);
        }

        public bool StartMission(int missionId)
        {
            if (Database == null) return false;
            MissionData mission = Database.GetById(missionId);
            if (mission == null || !IsUnlocked(missionId)) return false;

            CurrentMission = mission;
            LastResult = null;
            ElapsedSeconds = 0f;
            Phase = MissionPhase.None;

            SimClock.Reset(mission.GetSimulationStart());
            SecurityEventLogger.Instance.Clear();
            EvidenceManager.Instance.LoadForMission(mission);
            InvestigationManager.Instance.ResetForMission();
            ThreatAnalysisManager.Instance.ResetForMission();
            SecurityDecisionManager.Instance.ResetForMission();
            IncidentReportManager.Instance.ResetForMission();
            Dashboard.BeginMission(mission);
            SaveManager.Instance.MarkMissionStarted(missionId);

            SetPhase(MissionPhase.Briefing);
            GameEvents.RaiseMissionStarted(mission);
            return true;
        }

        /// <summary>Player accepts the briefing: the alert fires and the clock jumps to the detection time.</summary>
        public bool AcknowledgeBriefing()
        {
            if (CurrentMission == null || Phase != MissionPhase.Briefing) return false;

            SimClock.Reset(CurrentMission.GetDetectionTime());
            SetPhase(MissionPhase.AlertActive);
            Dashboard.RaiseAlert(CurrentMission);
            SecurityEventLogger.Instance.LogOnce("alert",
                "SECURITY ALERT RECEIVED: " + CurrentMission.alertTitle.ToUpperInvariant(), LogCategory.Alert, LogLevel.Warning);
            AudioManager.Instance.Play(SoundId.AlertNotification);
            GameEvents.RaiseAlertRaised(CurrentMission);
            return true;
        }

        public bool BeginInvestigation() { return InvestigationManager.Instance.Begin(); }

        public bool SubmitDecision(SecurityDecision decision, out string reason)
        {
            reason = null;
            if (CurrentMission == null) { reason = "No active mission."; return false; }
            if (!SecurityDecisionManager.Instance.CanDecide(out reason)) return false;

            DecisionResult decisionResult = SecurityDecisionManager.Instance.Execute(decision);
            if (decisionResult == null) { reason = "That response is not available."; return false; }
            SetPhase(MissionPhase.Decided);

            MissionScore score = ScoreManager.Instance.Calculate(CurrentMission, decisionResult, ElapsedSeconds);
            SecurityEventLogger.Instance.LogOnce("report", "INCIDENT REPORT GENERATED", LogCategory.System);
            IncidentReport report = IncidentReportManager.Instance.Generate(CurrentMission, decisionResult, score);

            SaveManager.Instance.RecordMissionResult(CurrentMission.missionId, score.total, score.rating, score.passed);

            int unlocked = 0;
            MissionData next = Database.GetNext(CurrentMission.missionId);
            if (score.passed && next != null && SaveManager.Instance.UnlockMission(next.missionId))
                unlocked = next.missionId;

            LastResult = new MissionResult
            {
                mission = CurrentMission,
                decision = decisionResult,
                score = score,
                report = report,
                passed = score.passed,
                unlockedMissionId = unlocked,
                isFinalMission = next == null
            };

            SetPhase(MissionPhase.Reported);
            AudioManager.Instance.Play(score.passed ? SoundId.MissionComplete : SoundId.MissionFailed);
            GameEvents.RaiseMissionCompleted(LastResult);
            return true;
        }

        public MissionData NextMission()
        {
            return CurrentMission == null || Database == null ? null : Database.GetNext(CurrentMission.missionId);
        }

        /// <summary>Leaves the mission (e.g. returning to the main menu). Does not touch saved progress.</summary>
        public void EndSession()
        {
            CurrentMission = null;
            Phase = MissionPhase.None;
            ElapsedSeconds = 0f;
            Dashboard.Reset();
        }
    }
}
