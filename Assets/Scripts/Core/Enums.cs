namespace ZeroDay
{
    public enum Severity { Low, Medium, High, Critical }
    public enum ThreatLevel { Low, Elevated, High, Critical }
    public enum SystemStatus { Online, Degraded, Compromised }
    public enum NetworkStatus { Monitored, Restricted, Degraded, Compromised }
    public enum SecurityDecision { None, BlockAccess, AllowAccess, IsolateDevice }
    public enum DecisionEvaluation { None, Correct, Partial, Incorrect }
    public enum EvidenceFlag { Unflagged, Suspicious, Benign }
    public enum PerformanceRating { Failed, NeedsImprovement, Satisfactory, Good, Excellent }
    public enum MissionPhase { None, Briefing, AlertActive, Investigating, Analysed, Decided, Reported }
    public enum InvestigationOption { ReviewEvidence, RunThreatAnalysis, OpenDecisionConsole }
    public enum LogCategory { System, Alert, Investigation, Evidence, Analysis, Decision }
    public enum LogLevel { Info, Success, Warning, Critical }

    public enum GameState
    {
        MainMenu, Briefing, SOC, Investigation, EvidenceReview,
        ThreatAnalysis, Decision, Report, MissionComplete
    }

    public enum EvidenceCategory
    {
        IPAddress, LoginHistory, AuthenticationFailure, DeviceFingerprint, EmailHeader, EmailContent,
        SuspiciousLink, FileInformation, ProcessActivity, NetworkTraffic, PrivilegeChange, SystemAudit
    }

    public enum SoundId
    {
        ButtonClick, ButtonHover, PanelOpen, PanelClose, TerminalBlip,
        AlertNotification, SecurityWarning, MissionComplete, MissionFailed,
        MenuAmbience, SocAmbience
    }

    public static class EnumLabels
    {
        public static string Label(this SecurityDecision d)
        {
            switch (d)
            {
                case SecurityDecision.BlockAccess: return "BLOCK ACCESS";
                case SecurityDecision.AllowAccess: return "ALLOW ACCESS";
                case SecurityDecision.IsolateDevice: return "ISOLATE DEVICE";
                default: return "NO DECISION";
            }
        }

        public static string Label(this PerformanceRating r)
        {
            switch (r)
            {
                case PerformanceRating.Excellent: return "EXCELLENT";
                case PerformanceRating.Good: return "GOOD";
                case PerformanceRating.Satisfactory: return "SATISFACTORY";
                case PerformanceRating.NeedsImprovement: return "NEEDS IMPROVEMENT";
                default: return "FAILED";
            }
        }

        public static string Label(this EvidenceCategory c)
        {
            switch (c)
            {
                case EvidenceCategory.IPAddress: return "IP ADDRESS";
                case EvidenceCategory.LoginHistory: return "LOGIN HISTORY";
                case EvidenceCategory.AuthenticationFailure: return "AUTHENTICATION FAILURE";
                case EvidenceCategory.DeviceFingerprint: return "DEVICE FINGERPRINT";
                case EvidenceCategory.EmailHeader: return "EMAIL HEADER";
                case EvidenceCategory.EmailContent: return "EMAIL CONTENT";
                case EvidenceCategory.SuspiciousLink: return "SUSPICIOUS LINK";
                case EvidenceCategory.FileInformation: return "FILE INFORMATION";
                case EvidenceCategory.ProcessActivity: return "PROCESS ACTIVITY";
                case EvidenceCategory.NetworkTraffic: return "NETWORK TRAFFIC";
                case EvidenceCategory.PrivilegeChange: return "PRIVILEGE CHANGE";
                default: return "SYSTEM AUDIT";
            }
        }

        public static string Upper(this Severity s) { return s.ToString().ToUpperInvariant(); }
        public static string Upper(this ThreatLevel t) { return t.ToString().ToUpperInvariant(); }
        public static string Upper(this SystemStatus s) { return s.ToString().ToUpperInvariant(); }
        public static string Upper(this NetworkStatus n) { return n.ToString().ToUpperInvariant(); }
    }
}
