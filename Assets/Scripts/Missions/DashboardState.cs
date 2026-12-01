namespace ZeroDay
{
    /// <summary>Live SOC dashboard values. Every change raises GameEvents.DashboardChanged.</summary>
    public class DashboardState
    {
        public SystemStatus SystemStatus { get; private set; }
        public ThreatLevel ThreatLevel { get; private set; }
        public int ActiveAlerts { get; private set; }
        public NetworkStatus NetworkStatus { get; private set; }
        public string CurrentMissionTitle { get; private set; }

        public DashboardState() { SetDefaults(); }

        void SetDefaults()
        {
            SystemStatus = SystemStatus.Online;
            ThreatLevel = ThreatLevel.Low;
            ActiveAlerts = 0;
            NetworkStatus = NetworkStatus.Monitored;
            CurrentMissionTitle = "NO ACTIVE MISSION";
        }

        public void Reset()
        {
            SetDefaults();
            Notify();
        }

        public void BeginMission(MissionData mission)
        {
            SetDefaults();
            CurrentMissionTitle = "MISSION " + mission.missionId.ToString("00") + " // " + mission.title.ToUpperInvariant();
            Notify();
        }

        public void RaiseAlert(MissionData mission)
        {
            ThreatLevel = mission.initialThreatLevel;
            ActiveAlerts = 1;
            Notify();
        }

        public void ApplyOutcome(DecisionOutcome outcome)
        {
            if (outcome == null) return;
            ThreatLevel = outcome.resultingThreatLevel;
            SystemStatus = outcome.resultingSystemStatus;
            NetworkStatus = outcome.resultingNetworkStatus;
            if (outcome.resolvesAlert) ActiveAlerts = 0;
            Notify();
        }

        void Notify() { GameEvents.RaiseDashboardChanged(this); }
    }
}
