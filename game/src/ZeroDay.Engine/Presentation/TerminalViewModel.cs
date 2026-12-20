using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ZeroDay.Engine.Core;
using ZeroDay.Engine.Narrative;

namespace ZeroDay.Engine.Presentation
{
    public enum LineKind { Prompt, Output, Error, System }

    public sealed class TermLine
    {
        public LineKind Kind;
        public string Prefix = "";   // prompt text for Prompt lines
        public string Text = "";
    }

    public static class RichText
    {
        /// <summary>
        /// Makes arbitrary text safe for Unity rich text. '&lt;' becomes the look-alike '‹' (U+2039) so that
        /// email headers such as &lt;helpdesk@x&gt; can never be parsed as markup. Display only: the engine data is untouched.
        /// </summary>
        public static string Escape(string s) { return (s ?? "").Replace('<', '\u2039'); }
    }

    /// <summary>
    /// Everything the on-screen terminal needs, with no Unity dependency: line editing, history,
    /// tab completion, scrollback and rich-text rendering. The Unity layer only forwards key presses
    /// and displays the strings this class produces.
    /// </summary>
    public sealed class TerminalViewModel
    {
        public const int MaxLines = 1000;
        public const string PromptColor = "#4ADE80", InputColor = "#E5E7EB", OutputColor = "#C9D1D9",
            ErrorColor = "#F87171", SystemColor = "#67E8F9", AmberColor = "#FBBF24", DimColor = "#6B7280";

        private readonly List<TermLine> _lines = new List<TermLine>();
        private string _input = "";
        private int _cursor;
        private int _historyIndex = -1;
        private string _draft = "";
        private int _scroll;

        public TerminalSession Session { get; }
        public int Version { get; private set; }
        public string Input { get { return _input; } }
        public int Cursor { get { return _cursor; } }
        public IReadOnlyList<TermLine> Lines { get { return _lines; } }
        public bool IsScrolled { get { return _scroll > 0; } }

        /// <summary>Raised after each non-empty command has run (used for autosave).</summary>
        public event Action CommandExecuted;

        public TerminalViewModel(TerminalSession session)
        {
            Session = session;
            var m = session.State.Mission;
            AddSystem("ZERO//DAY  -  NEXUS SOC TERMINAL");
            AddSystem("Mission " + m.Id + ": " + m.Title + "   [" + session.Mode + " mode]");
            AddSystem("");
            foreach (var l in TextUtil.Lines(m.Briefing)) AddSystem(l);
            AddSystem("");
            AddSystem("Type 'help' for commands. Press Tab to complete, Up/Down for history, Esc to stand up.");
            Version++;
        }

        // ---------- line editing ----------

        private void Touch() { _scroll = 0; Version++; }
        private void ResetHistoryNav() { _historyIndex = -1; }

        public void Insert(char c)
        {
            if (c < 32 || c == 127) return;
            _input = _input.Insert(_cursor, c.ToString());
            _cursor++; ResetHistoryNav(); Touch();
        }

        public void InsertText(string text) { foreach (char c in text ?? "") Insert(c); }

        public void Backspace()
        {
            if (_cursor == 0) return;
            _input = _input.Remove(_cursor - 1, 1); _cursor--; ResetHistoryNav(); Touch();
        }

        public void Delete()
        {
            if (_cursor >= _input.Length) return;
            _input = _input.Remove(_cursor, 1); ResetHistoryNav(); Touch();
        }

        public void Left() { if (_cursor > 0) { _cursor--; Version++; } }
        public void Right() { if (_cursor < _input.Length) { _cursor++; Version++; } }
        public void Home() { _cursor = 0; Version++; }
        public void End() { _cursor = _input.Length; _scroll = 0; Version++; }

        public void HistoryUp()
        {
            var h = Session.History;
            if (h.Count == 0) return;
            if (_historyIndex == -1) { _draft = _input; _historyIndex = h.Count - 1; }
            else if (_historyIndex > 0) _historyIndex--;
            _input = h[_historyIndex]; _cursor = _input.Length; Touch();
        }

        public void HistoryDown()
        {
            if (_historyIndex == -1) return;
            var h = Session.History;
            if (_historyIndex < h.Count - 1) { _historyIndex++; _input = h[_historyIndex]; }
            else { _historyIndex = -1; _input = _draft; }
            _cursor = _input.Length; Touch();
        }

        public void Tab()
        {
            string before = _input.Substring(0, _cursor), after = _input.Substring(_cursor);
            var c = Session.Complete(before);
            if (c.Candidates.Count == 0) return;
            string token = before.Substring(c.Prefix.Length);
            if (c.Candidates.Count == 1)
            {
                string word = c.Candidates[0] + (c.Candidates[0].EndsWith("/") ? "" : " ");
                _input = c.Prefix + word + after; _cursor = (c.Prefix + word).Length;
                ResetHistoryNav(); Touch();
                return;
            }
            if (c.Common.Length > token.Length)
            {
                _input = c.Prefix + c.Common + after; _cursor = (c.Prefix + c.Common).Length;
                ResetHistoryNav(); Touch();
                return;
            }
            // no further progress: show the options, like a real shell
            _lines.Add(new TermLine { Kind = LineKind.Prompt, Prefix = Session.Prompt, Text = _input });
            _lines.Add(new TermLine { Kind = LineKind.Output, Text = string.Join("  ", c.Candidates) });
            Trim(); Touch();
        }

        public void CancelLine()
        {
            _lines.Add(new TermLine { Kind = LineKind.Prompt, Prefix = Session.Prompt, Text = _input + "^C" });
            _input = ""; _cursor = 0; ResetHistoryNav(); Trim(); Touch();
        }

        public void Submit()
        {
            string line = _input;
            _lines.Add(new TermLine { Kind = LineKind.Prompt, Prefix = Session.Prompt, Text = line });
            _input = ""; _cursor = 0; ResetHistoryNav();
            bool ran = line.Trim() != "";
            if (ran)
            {
                var r = Session.Execute(line);
                if (r.ClearScreen) _lines.Clear();
                foreach (var l in TextUtil.Lines(r.Stdout)) _lines.Add(new TermLine { Kind = LineKind.Output, Text = l });
                foreach (var l in TextUtil.Lines(r.Stderr)) _lines.Add(new TermLine { Kind = LineKind.Error, Text = l });
            }
            Trim(); Touch();
            if (ran && CommandExecuted != null) CommandExecuted();
        }

        public void Clear() { _lines.Clear(); Touch(); }

        public void ScrollBy(int lines)
        {
            _scroll = Math.Max(0, Math.Min(Math.Max(0, _lines.Count - 1), _scroll + lines));
            Version++;
        }

        public void AddSystemLine(string text) { AddSystem(text); Trim(); Touch(); }

        private void AddSystem(string text) { _lines.Add(new TermLine { Kind = LineKind.System, Text = text }); }
        private void Trim() { if (_lines.Count > MaxLines) _lines.RemoveRange(0, _lines.Count - MaxLines); }

        // ---------- rendering ----------

        private static string Wrap(string color, string text, bool rich)
        {
            return rich ? "<color=" + color + ">" + RichText.Escape(text) + "</color>" : text;
        }

        /// <summary>Returns the visible tail of the terminal (most recent <paramref name="maxLines"/> lines).</summary>
        public string Render(int maxLines, bool cursorOn, bool rich = true)
        {
            int end = Math.Max(0, _lines.Count - _scroll);
            int start = Math.Max(0, end - Math.Max(1, maxLines));
            var sb = new StringBuilder();
            for (int i = start; i < end; i++)
            {
                var l = _lines[i];
                switch (l.Kind)
                {
                    case LineKind.Prompt: sb.Append(Wrap(PromptColor, l.Prefix, rich)).Append(Wrap(InputColor, l.Text, rich)); break;
                    case LineKind.Error: sb.Append(Wrap(ErrorColor, l.Text, rich)); break;
                    case LineKind.System: sb.Append(Wrap(SystemColor, l.Text, rich)); break;
                    default: sb.Append(Wrap(OutputColor, l.Text, rich)); break;
                }
                sb.Append('\n');
            }
            if (_scroll > 0)
            {
                sb.Append(Wrap(DimColor, "-- scrolled back " + _scroll + " line(s): PageDown or type to return --", rich));
            }
            else
            {
                string left = _input.Substring(0, _cursor), right = _input.Substring(_cursor);
                sb.Append(Wrap(PromptColor, Session.Prompt, rich)).Append(Wrap(InputColor, left, rich));
                sb.Append(rich ? "<color=" + SystemColor + ">" + (cursorOn ? "|" : " ") + "</color>" : (cursorOn ? "|" : ""));
                sb.Append(Wrap(InputColor, right, rich));
            }
            return sb.ToString();
        }

        /// <summary>Side panel: mission, objectives and status.</summary>
        public string RenderObjectives(bool rich = true)
        {
            var st = Session.State;
            var sb = new StringBuilder();
            sb.Append(Wrap(AmberColor, st.Mission.Id + "  " + st.Mission.Title.ToUpperInvariant(), rich)).Append("\n");
            sb.Append(Wrap(DimColor, Session.Campaign != null ? Session.Campaign.HudSummary() : "Rank: " + st.PlayerRank, rich)).Append("\n\n");
            sb.Append(Wrap(SystemColor, "OBJECTIVES  " + st.CompletedCount + "/" + st.Objectives.Count, rich)).Append("\n");
            var next = st.NextObjective;
            for (int i = 0; i < st.Objectives.Count; i++)
            {
                var o = st.Objectives[i];
                string mark = o.Completed ? "[x] " : "[ ] ";
                string color = o.Completed ? PromptColor : (o == next ? AmberColor : OutputColor);
                sb.Append(Wrap(color, mark + (i + 1) + ". " + o.Title, rich)).Append("\n");
            }
            sb.Append("\n").Append(Wrap(DimColor, "Evidence: " + st.Evidence.Count + "   Hints: " + st.HintsUsed, rich)).Append("\n");
            sb.Append(Wrap(DimColor, "Trust  Maya " + StoryState.FormatTrust(st.Story.GetTrust("maya")) + "  Elias " + StoryState.FormatTrust(st.Story.GetTrust("elias")) + "  Shaw " + StoryState.FormatTrust(st.Story.GetTrust("shaw")), rich)).Append("\n");
            if (st.Result != null)
                sb.Append("\n").Append(Wrap(st.Result.Passed ? PromptColor : ErrorColor,
                    "REPORT FILED: " + st.Result.Score + "/100 " + st.Result.Rating + (st.Result.Passed ? " - PASSED" : " - NOT PASSED"), rich));
            return sb.ToString();
        }
    }
}
