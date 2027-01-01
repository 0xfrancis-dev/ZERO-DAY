using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using ZeroDay.Engine.Core;
using ZeroDay.Engine.Narrative;
using ZeroDay.Engine.Persistence;

namespace ZeroDay.Engine.Campaign
{
    public sealed class PromotionStatus
    {
        public CareerRank Next;
        public List<KeyValuePair<PromotionRequirement, bool>> Items = new List<KeyValuePair<PromotionRequirement, bool>>();
        public List<string> Progress = new List<string>();
        public bool Eligible { get { return Next != null && Items.All(i => i.Value); } }
    }

    /// <summary>
    /// Runs the campaign: mission order and unlocks, carrying story and trust forward, pay, and promotion checks.
    ///
    /// Rules that keep it honest:
    ///  - Each attempt plays on a COPY of the story; it is committed to the profile only until the mission is first
    ///    passed. Replays are practice: no pay, no trust farming. Failing still has lasting consequences.
    ///  - Only the first pass of a mission pays, so replays cannot be farmed for money. Money never affects promotion.
    ///  - Promotion needs certificates + missions + performance + conduct. Offline, a promotion is PROVISIONAL:
    ///    the server must confirm it. The game cannot make official credentials or promotions by itself.
    /// </summary>
    public sealed class CampaignManager : ICampaignView
    {
        public CampaignProfile Profile { get; private set; }
        public IQualificationProvider Qualifications { get; set; }

        /// <summary>
        /// When true (online play) the client never promotes itself: an eligible 'career promote' raises
        /// <see cref="PromotionRequested"/> and the server decides.
        /// </summary>
        public bool RemotePromotion { get; set; }
        public event Action PromotionRequested;

        /// <summary>Replaces the local profile with the server's authoritative copy.</summary>
        public void ReplaceProfile(CampaignProfile profile) { Profile = profile; }

        public CampaignManager(CampaignProfile profile, IQualificationProvider qualifications)
        {
            Profile = profile; Qualifications = qualifications;
        }

        public static List<string> MissionOrder() { return MissionCatalog.Ids.OrderBy(x => x, StringComparer.Ordinal).ToList(); }

        public bool IsUnlocked(string missionId)
        {
            var order = MissionOrder();
            int i = order.IndexOf(missionId);
            return i == 0 || (i > 0 && Profile.Passed(order[i - 1]));
        }

        public string StatusOf(string missionId)
        {
            MissionRecord r;
            if (!IsUnlocked(missionId)) return "locked";
            return Profile.Missions.TryGetValue(missionId, out r) ? (r.Passed ? "passed (best " + r.BestScore + ")" : "attempted (last " + r.LastScore + ")") : "new";
        }

        public TerminalSession StartMission(string missionId, Difficulty mode, out string error)
        {
            error = null;
            var mission = MissionCatalog.Create(missionId);
            if (mission == null) { error = "Unknown mission '" + missionId + "'."; return null; }
            if (!IsUnlocked(missionId))
            {
                var order = MissionOrder();
                error = "Mission " + missionId + " is locked: pass " + order[order.IndexOf(missionId) - 1] + " first.";
                return null;
            }
            Profile.AttemptCounter++;
            var session = TerminalSession.ForMission(mission, mode, Profile.Story.Clone(), Profile.AttemptCounter);
            Attach(session);
            return session;
        }

        /// <summary>Connects a session (new or restored from a save) to this campaign. Safe to call more than once.</summary>
        public void Attach(TerminalSession session)
        {
            session.Campaign = this;
            session.State.PlayerRank = Profile.Rank.Title;
            // crash recovery: a report was filed but the profile was never saved
            if (session.State.Result != null) OnReportFiled(session.State);
        }

        public string OnReportFiled(SimulationState st)
        {
            if (st.AttemptId == 0 || st.AttemptId <= Profile.LastRecordedAttempt || st.Result == null) return "";
            var res = st.Result; string id = st.Mission.Id;
            MissionRecord rec;
            if (!Profile.Missions.TryGetValue(id, out rec)) { rec = new MissionRecord { Id = id }; Profile.Missions[id] = rec; }
            bool wasPassed = rec.Passed;
            rec.Attempts++; rec.LastScore = res.Score; rec.BestScore = Math.Max(rec.BestScore, res.Score); rec.Passed = rec.Passed || res.Passed;

            var lines = new List<string>();
            if (!wasPassed)
            {
                Profile.Story.CopyFrom(st.Story);
                lines.Add("Your decisions are now part of your record.");
                if (res.Passed)
                {
                    int salary = Profile.Rank.MonthlySalary, bonus = res.Score >= 90 ? salary / 10 : 0;
                    Profile.Balance += salary + bonus;
                    lines.Add("Pay: " + salary.ToString("N0", CultureInfo.InvariantCulture) + " credits" + (bonus > 0 ? " + " + bonus.ToString("N0", CultureInfo.InvariantCulture) + " performance bonus" : "")
                              + ". Balance: " + Profile.Balance.ToString("N0", CultureInfo.InvariantCulture) + " credits.");
                    var order = MissionOrder(); int i = order.IndexOf(id);
                    if (i >= 0 && i + 1 < order.Count) lines.Add("Next assignment unlocked: " + order[i + 1] + " - " + MissionCatalog.Create(order[i + 1]).Title + ".");
                }
                else lines.Add("Not passed: no pay and the next assignment stays locked.");
            }
            else lines.Add("Practice run: your record, trust and pay are unchanged.");

            Profile.LastRecordedAttempt = st.AttemptId;
            Profile.AddLog(id + " attempt " + rec.Attempts + ": " + res.Score + (res.Passed ? " passed" : " not passed"));
            if (Evaluate().Eligible) lines.Add("You now meet the requirements for promotion. Type 'career promote'.");
            return "\nCAREER\n" + string.Join("\n", lines);
        }

        public PromotionStatus Evaluate()
        {
            var st = new PromotionStatus();
            if (Profile.RankIndex + 1 >= CareerLadder.Ranks.Count) return st;
            st.Next = CareerLadder.Ranks[Profile.RankIndex + 1];
            foreach (var req in st.Next.ToReach)
            {
                st.Items.Add(new KeyValuePair<PromotionRequirement, bool>(req, req.Check(Profile, Qualifications)));
                st.Progress.Add(req.Progress(Profile, Qualifications));
            }
            return st;
        }

        public string TryPromote()
        {
            var st = Evaluate();
            if (st.Next == null) return "You already hold the highest rank.";
            if (!st.Eligible)
                return "Not eligible for " + st.Next.Title + " yet. Unmet: " + string.Join("; ", st.Items.Where(i => !i.Value).Select(i => i.Key.Description)) + ".";
            if (RemotePromotion)
            {
                if (PromotionRequested != null) PromotionRequested();
                return "Requirements met. Asking the NEXUS server to confirm your promotion to " + st.Next.Title + "...";
            }
            Profile.RankIndex = st.Next.Index;
            Profile.RankProvisional = !Qualifications.IsAuthoritative;
            Profile.AddLog("Promoted to " + st.Next.Title + (Profile.RankProvisional ? " (provisional)" : ""));
            return "Promoted to " + st.Next.Title + ". Salary is now " + st.Next.MonthlySalary.ToString("N0", CultureInfo.InvariantCulture) + " credits per period." +
                   (Profile.RankProvisional ? "\nThis promotion is PROVISIONAL: official ranks are confirmed by the NEXUS Academy server, which is not connected yet." : "");
        }

        public string HudSummary()
        {
            return "Rank: " + Profile.Rank.Title + (Profile.RankProvisional ? " (provisional)" : "") + "   Balance: " + Profile.Balance.ToString("N0", CultureInfo.InvariantCulture) + " cr";
        }

        public string RenderCareer()
        {
            var sb = new StringBuilder();
            sb.AppendLine("NEXUS CAREER RECORD");
            sb.AppendLine("Operator : " + Profile.Story.PlayerName);
            sb.AppendLine("Rank     : " + Profile.Rank.Title + (Profile.RankProvisional ? " (provisional)" : ""));
            sb.AppendLine("Salary   : " + Profile.Rank.MonthlySalary.ToString("N0", CultureInfo.InvariantCulture) + " credits per period     Balance: " + Profile.Balance.ToString("N0", CultureInfo.InvariantCulture) + " credits");
            sb.AppendLine("Trust    : Maya " + StoryState.FormatTrust(Profile.Story.GetTrust("maya")) + "   Elias " + StoryState.FormatTrust(Profile.Story.GetTrust("elias")));
            sb.AppendLine("Missions :");
            foreach (var id in MissionOrder())
                sb.AppendLine("  " + id + "  " + MissionCatalog.Create(id).Title.PadRight(24) + StatusOf(id));
            if (Profile.EndingId != null) sb.AppendLine("Campaign outcome: " + Endings.Title(Profile.EndingId));
            var st = Evaluate();
            if (st.Next == null) { sb.Append("\nYou hold the highest rank."); return sb.ToString(); }
            sb.AppendLine("\nPromotion to " + st.Next.Title + " (" + st.Next.MonthlySalary.ToString("N0", CultureInfo.InvariantCulture) + " credits per period):");
            for (int i = 0; i < st.Items.Count; i++)
                sb.AppendLine("  [" + (st.Items[i].Value ? "x" : " ") + "] " + st.Items[i].Key.Description + "   (" + st.Progress[i] + ")");
            sb.Append(st.Eligible ? "Status: ELIGIBLE - type 'career promote'." : "Status: not yet eligible (" + st.Items.Count(i => !i.Value) + " requirement(s) unmet).");
            if (!Qualifications.IsAuthoritative)
                sb.Append("\nNote: certificates cannot be verified offline, and promotions are provisional until the Academy server confirms them.");
            return sb.ToString();
        }
    }
}
