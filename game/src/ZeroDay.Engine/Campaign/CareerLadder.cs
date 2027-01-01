using System;
using System.Collections.Generic;
using System.Linq;
using ZeroDay.Engine.Narrative;
using ZeroDay.Engine.Persistence;

namespace ZeroDay.Engine.Campaign
{
    /// <summary>Source of Academy certificates. Offline builds cannot verify them; the real provider will ask the backend.</summary>
    public interface IQualificationProvider
    {
        /// <summary>True only when answers come from the authoritative server.</summary>
        bool IsAuthoritative { get; }
        bool HasCertificate(string certificateId);
    }

    /// <summary>Development stand-in used until the Laravel backend exists. Never authoritative.</summary>
    public sealed class OfflineQualifications : IQualificationProvider
    {
        public bool GrantAllForDevelopment;
        public HashSet<string> Granted = new HashSet<string>(StringComparer.Ordinal);
        public bool IsAuthoritative { get { return false; } }
        public bool HasCertificate(string id) { return GrantAllForDevelopment || Granted.Contains(id); }
    }

    public sealed class PromotionRequirement
    {
        public string Id, Description;
        public Func<CampaignProfile, IQualificationProvider, bool> Check;
        public Func<CampaignProfile, IQualificationProvider, string> Progress;
    }

    public sealed class CareerRank
    {
        public int Index;
        public string Id, Title;
        /// <summary>Fictional NEXUS credits per pay period.</summary>
        public int MonthlySalary;
        /// <summary>Everything needed to be promoted INTO this rank.</summary>
        public List<PromotionRequirement> ToReach = new List<PromotionRequirement>();
    }

    /// <summary>
    /// The fictional NEXUS career ladder. Promotion combines Academy certificates, practical missions,
    /// performance and professional conduct. A certificate alone never promotes anyone, and neither does money.
    /// </summary>
    public static class CareerLadder
    {
        public static readonly IReadOnlyList<CareerRank> Ranks;

        private static readonly Dictionary<string, string> CertNames = new Dictionary<string, string>
        {
            { "cybersecurity-foundations", "Cybersecurity Foundations" },
            { "linux-command-line", "Linux and Command Line" },
            { "networking-fundamentals", "Networking Fundamentals" },
            { "siem-log-analysis", "SIEM and Log Analysis" },
            { "digital-forensics", "Digital Forensics" },
            { "incident-response", "Incident Response" },
            { "security-governance-risk", "Security Governance and Risk" },
            { "cloud-security", "Cloud Security" }
        };

        public static string CertName(string id) { string n; return CertNames.TryGetValue(id, out n) ? n : id; }

        private static PromotionRequirement Cert(string id)
        {
            return new PromotionRequirement
            {
                Id = "cert:" + id, Description = "Academy certificate: " + CertName(id),
                Check = (p, q) => q.HasCertificate(id),
                Progress = (p, q) => q.HasCertificate(id) ? "held" : "not held"
            };
        }

        private static PromotionRequirement Missions(params string[] ids)
        {
            return new PromotionRequirement
            {
                Id = "missions:" + string.Join("+", ids), Description = "Pass missions " + string.Join(", ", ids),
                Check = (p, q) => ids.All(p.Passed),
                Progress = (p, q) => string.Join(" ", ids.Select(i => i + (p.Passed(i) ? " passed" : MissionCatalog.Create(i) == null ? " (not yet available)" : " not passed")))
            };
        }

        private static PromotionRequirement PassedCount(int n)
        {
            return new PromotionRequirement
            {
                Id = "count:" + n, Description = "Pass at least " + n + " missions",
                Check = (p, q) => p.PassedCount >= n, Progress = (p, q) => p.PassedCount + "/" + n
            };
        }

        private static PromotionRequirement AvgScore(int min)
        {
            return new PromotionRequirement
            {
                Id = "avg:" + min, Description = "Average mission score of " + min + " or more",
                Check = (p, q) => p.PassedCount > 0 && p.AverageScore >= min,
                Progress = (p, q) => p.PassedCount == 0 ? "no passed missions" : p.AverageScore.ToString("F0") + "/" + min
            };
        }

        private static PromotionRequirement Trust(int min)
        {
            return new PromotionRequirement
            {
                Id = "trust:" + min, Description = "Colleague trust averaging +" + min + " or better",
                Check = (p, q) => p.AverageTrust >= min,
                Progress = (p, q) => p.AverageTrust.ToString("+0.0;-0.0;0.0") + "/+" + min
            };
        }

        private static PromotionRequirement Redeemed(string bad, string good, string description)
        {
            return new PromotionRequirement
            {
                Id = "conduct:" + bad, Description = description,
                Check = (p, q) => !p.Story.Has(bad) || p.Story.Has(good),
                Progress = (p, q) => !p.Story.Has(bad) ? "clear" : p.Story.Has(good) ? "resolved" : "unresolved"
            };
        }

        private static CareerRank Rank(int i, string id, string title, int salary, params PromotionRequirement[] reqs)
        {
            return new CareerRank { Index = i, Id = id, Title = title, MonthlySalary = salary, ToReach = reqs.ToList() };
        }

        static CareerLadder()
        {
            Ranks = new List<CareerRank>
            {
                Rank(0, "trainee", "Cybersecurity Trainee", 1800),
                Rank(1, "junior", "Junior Security Analyst", 2600,
                    Cert("cybersecurity-foundations"), Missions("M01", "M02"), AvgScore(70),
                    Redeemed("accused_carter", "protected_carter", "No unresolved accusation made without evidence")),
                Rank(2, "analyst", "Security Analyst", 3500,
                    Cert("linux-command-line"), Cert("networking-fundamentals"), Missions("M03", "M04"), AvgScore(75), Trust(1),
                    Redeemed("wiped_evidence", "evidence_discipline", "No unresolved destruction of evidence"),
                    Redeemed("broke_production", "clean_containment", "No unresolved disruption of production services")),
                Rank(3, "senior", "Senior Security Analyst", 4800,
                    Cert("siem-log-analysis"), Cert("digital-forensics"), Missions("M05", "M06"), AvgScore(80), Trust(2)),
                Rank(4, "ir-specialist", "Incident Response Specialist", 6200,
                    Cert("incident-response"), PassedCount(8), AvgScore(85), Trust(3)),
                Rank(5, "secops-manager", "Security Operations Manager", 8000,
                    Cert("security-governance-risk"), Cert("cloud-security"), PassedCount(12), AvgScore(88), Trust(4))
            };
        }
    }
}
