using System;
using System.Collections.Generic;
using System.Linq;
using ZeroDay.Engine.Core;

namespace ZeroDay.Engine.Narrative
{
    public sealed class DialogueContext
    {
        public SimulationState Sim;
        public string NpcId;
        public StoryState Story { get { return Sim.Story; } }
    }

    public sealed class DialogueChoice
    {
        public string Text;
        public string Next;                                // null ends the conversation
        public Func<DialogueContext, bool> When;           // null = always offered
        public Action<DialogueContext> Effect;
    }

    public sealed class DialogueVariant
    {
        public Func<DialogueContext, bool> When;           // null = default line
        public string Text;
    }

    public sealed class DialogueNode
    {
        public string Id;
        public List<DialogueVariant> Variants = new List<DialogueVariant>();
        public List<DialogueChoice> Choices = new List<DialogueChoice>();
    }

    public sealed class DialogueGraph
    {
        public string NpcId, Start;
        public Dictionary<string, DialogueNode> Nodes = new Dictionary<string, DialogueNode>(StringComparer.Ordinal);
    }

    /// <summary>Fluent builder. Variants are tried in the order added; add the unconditional line LAST.</summary>
    public sealed class GraphBuilder
    {
        private readonly DialogueGraph _g;
        private DialogueNode _cur;

        public GraphBuilder(string npcId, string start) { _g = new DialogueGraph { NpcId = npcId, Start = start }; }

        public GraphBuilder Node(string id)
        {
            _cur = new DialogueNode { Id = id };
            _g.Nodes[id] = _cur;
            return this;
        }

        public GraphBuilder SayWhen(Func<DialogueContext, bool> when, string text)
        {
            _cur.Variants.Add(new DialogueVariant { When = when, Text = text });
            return this;
        }

        public GraphBuilder Say(string text) { return SayWhen(null, text); }

        public GraphBuilder Choice(string text, string next, Func<DialogueContext, bool> when = null, Action<DialogueContext> effect = null)
        {
            _cur.Choices.Add(new DialogueChoice { Text = text, Next = next, When = when, Effect = effect });
            return this;
        }

        /// <summary>Validates the graph so authoring mistakes fail loudly and early.</summary>
        public DialogueGraph Build()
        {
            if (!_g.Nodes.ContainsKey(_g.Start)) throw new InvalidOperationException("Dialogue start node '" + _g.Start + "' does not exist.");
            foreach (var n in _g.Nodes.Values)
            {
                if (n.Variants.Count == 0) throw new InvalidOperationException("Dialogue node '" + n.Id + "' has no text.");
                foreach (var c in n.Choices)
                    if (c.Next != null && !_g.Nodes.ContainsKey(c.Next))
                        throw new InvalidOperationException("Dialogue node '" + n.Id + "' leads to missing node '" + c.Next + "'.");
            }
            return _g;
        }
    }

    public static class DialogueTemplates
    {
        public static string Apply(string text, DialogueContext c)
        {
            var sim = c.Sim;
            var next = sim.NextObjective;
            string weakest = "Nothing. A clean sheet.";
            if (sim.Result != null)
            {
                string w = sim.Result.Feedback.FirstOrDefault(f => f.StartsWith("- ")) ?? sim.Result.Feedback.FirstOrDefault(f => f.StartsWith("~ "));
                if (w != null) weakest = w.Substring(2);
            }
            return text
                .Replace("{player}", c.Story.PlayerName)
                .Replace("{hint}", next != null ? next.Hint : "You have done everything. File your report when you are sure.")
                .Replace("{next}", next != null ? next.Title : "filing your report")
                .Replace("{done}", sim.CompletedCount.ToString())
                .Replace("{total}", sim.Objectives.Count.ToString())
                .Replace("{evidence}", sim.Evidence.Count.ToString())
                .Replace("{hints}", sim.HintsUsed.ToString())
                .Replace("{score}", sim.Result != null ? sim.Result.Score.ToString() : "-")
                .Replace("{weakest}", weakest);
        }
    }

    /// <summary>Walks a graph. The text and choices are computed from the live story and simulation state.</summary>
    public sealed class DialogueRunner
    {
        private readonly DialogueGraph _graph;
        private readonly DialogueContext _ctx;
        private List<DialogueChoice> _choices = new List<DialogueChoice>();

        public int ConversationId { get; }
        public bool IsActive { get; private set; }
        public int Version { get; private set; }
        public string Text { get; private set; }
        public string NodeId { get; private set; }
        public Character Speaker { get { return Characters.Get(_graph.NpcId); } }
        public IReadOnlyList<string> ChoiceTexts { get { return _choices.Select(c => c.Text).ToList(); } }

        public DialogueRunner(DialogueGraph graph, DialogueContext ctx)
        {
            _graph = graph; _ctx = ctx;
            ConversationId = ctx.Sim.NextConversationId++;
            IsActive = true;
            Enter(graph.Start);
        }

        private void Enter(string id)
        {
            if (id == null) { IsActive = false; Version++; return; }
            var node = _graph.Nodes[id];
            NodeId = id;
            var v = node.Variants.FirstOrDefault(x => x.When == null || x.When(_ctx)) ?? node.Variants[node.Variants.Count - 1];
            Text = DialogueTemplates.Apply(v.Text, _ctx);
            _choices = node.Choices.Where(c => c.When == null || c.When(_ctx)).ToList();
            if (_choices.Count == 0) _choices.Add(new DialogueChoice { Text = "[End conversation]", Next = null });
            Version++;
        }

        public bool Choose(int index)
        {
            if (!IsActive || index < 0 || index >= _choices.Count) return false;
            var c = _choices[index];
            _ctx.Sim.Transcript.Add(new TranscriptEntry { Kind = TranscriptEntry.Talk, Npc = _graph.NpcId, Conversation = ConversationId, Text = c.Text });
            if (c.Effect != null) c.Effect(_ctx);
            Enter(c.Next);
            return true;
        }

        public void End() { IsActive = false; Version++; }
    }
}
