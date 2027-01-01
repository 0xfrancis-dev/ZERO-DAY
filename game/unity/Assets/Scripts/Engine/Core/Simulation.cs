using System;
using System.Collections.Generic;
using System.Linq;
using ZeroDay.Engine.Narrative;

namespace ZeroDay.Engine.Core
{
    public enum Difficulty { Beginner, Advanced }

    public sealed class Objective
    {
        public string Id;
        public string Title;
        public string Hint;
        /// <summary>Optional explanation printed in the terminal when this objective is completed (used by training lessons).</summary>
        public string Teach;
        public Func<SimulationState, bool> Check;
        public bool Completed;
    }

    public sealed class EvidenceItem
    {
        public string Id;
        public string Path;
        public int Line;
        public string Text;
        public string Note;
    }

    public sealed class ReportSubmission
    {
        public string Verdict;
        public string Action;
        /// <summary>Mission-specific fields (e.g. account, ip, domain, users), lower-cased.</summary>
        public Dictionary<string, string> Fields = new Dictionary<string, string>();
    }

    public sealed class MissionResult
    {
        public bool Passed;
        public int Score;
        public string Rating;
        public List<string> Feedback = new List<string>();
    }

    /// <summary>A mission supplies its dataset (file system), objectives, alerts and grading rules.</summary>
    public abstract class MissionDefinition
    {
        public abstract string Id { get; }
        public abstract string Title { get; }
        public abstract string Briefing { get; }
        public abstract IList<string> Alerts { get; }
        public abstract IList<string> ValidVerdicts { get; }
        public abstract IList<string> ValidActions { get; }
        /// <summary>Names of the extra --options the report command requires for this mission.</summary>
        public abstract IList<string> ReportFields { get; }
        public abstract VirtualFileSystem BuildFileSystem();
        public abstract UserAccount BuildPlayer();
        public abstract List<Objective> BuildObjectives();
        public abstract MissionResult Grade(SimulationState state, ReportSubmission report);

        /// <summary>
        /// Lets a mission adapt its files to the player's earlier decisions. BuildFileSystem must already apply the DEFAULT
        /// story so a fresh session equals the baseline; sessions started with a real story are personalised on top.
        /// </summary>
        public virtual void Personalize(VirtualFileSystem fs, StoryState story) { }

        /// <summary>Id of the colleague who briefs and debriefs this mission.</summary>
        public virtual string LeadNpc { get { return "maya"; } }
        /// <summary>Debrief lines: [0] pass with 90+, [1] pass, [2] fail.</summary>
        public virtual string[] DebriefLines { get { return new[] { "Well done.", "Acceptable.", "Not good enough." }; } }
        /// <summary>Called once when the report is filed: adjusts trust and sets story flags.</summary>
        public virtual void ApplyStoryEffects(SimulationState state, ReportSubmission report, MissionResult result) { }
    }

    /// <summary>One thing the player did: a terminal command or a dialogue choice. Replaying these reproduces the whole session.</summary>
    public sealed class TranscriptEntry
    {
        public const string Command = "cmd", Talk = "talk";
        public string Kind;       // "cmd" or "talk"
        public string Text;       // the command line, or the exact text of the chosen reply
        public string Npc;        // talk only
        public int Conversation;  // talk only: groups the choices of one conversation
    }

    /// <summary>Mutable state of one active investigation. Commands read and write this.</summary>
    public sealed class SimulationState
    {
        public int NextEvidenceId = 1;

        public MissionDefinition Mission { get; }
        public List<Objective> Objectives { get; }
        public List<EvidenceItem> Evidence { get; } = new List<EvidenceItem>();
        public HashSet<string> Events { get; } = new HashSet<string>();
        public int HintsUsed;
        public int CommandCount;
        public MissionResult Result;
        public string PlayerRank = "Cybersecurity Trainee";
        public StoryState Story = new StoryState();
        /// <summary>Campaign attempt number (0 = not part of a campaign). Makes recording a result idempotent.</summary>
        public int AttemptId;
        public List<TranscriptEntry> Transcript = new List<TranscriptEntry>();
        /// <summary>The most recent command line, its exit code and its visible output (so objectives can check what the player just did).</summary>
        public string LastCommand = "", LastOutput = "";
        public int LastExit;
        /// <summary>Messages queued by objectives that completed during the last command.</summary>
        public List<string> Notices = new List<string>();
        public int NextConversationId = 1;

        public SimulationState(MissionDefinition mission)
        {
            Mission = mission;
            Objectives = mission.BuildObjectives();
        }

        public void RecordEvent(string e) { Events.Add(e); }
        public bool HasEvent(string e) { return Events.Contains(e); }

        public EvidenceItem AddEvidence(string path, int line, string text, string note)
        {
            var existing = Evidence.FirstOrDefault(e => e.Path == path && e.Line == line);
            if (existing != null)
            {
                if (!string.IsNullOrEmpty(note)) existing.Note = note;
                return null; // already collected
            }
            var item = new EvidenceItem { Id = "E-" + (NextEvidenceId++).ToString("000"), Path = path, Line = line, Text = text, Note = note ?? "" };
            Evidence.Add(item);
            return item;
        }

        public bool RemoveEvidence(string id)
        {
            return Evidence.RemoveAll(e => string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase)) > 0;
        }

        public void EvaluateObjectives()
        {
            foreach (var o in Objectives)
                if (!o.Completed && o.Check(this))
                {
                    o.Completed = true;
                    if (!string.IsNullOrEmpty(o.Teach)) Notices.Add("[OK] " + o.Title + "\n     " + o.Teach.Replace("\n", "\n     "));
                }
        }

        public Objective NextObjective { get { return Objectives.FirstOrDefault(o => !o.Completed); } }
        public int CompletedCount { get { return Objectives.Count(o => o.Completed); } }
    }
}
