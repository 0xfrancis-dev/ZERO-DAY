using System.Text;
using ZeroDay.Engine.Narrative;

namespace ZeroDay.Engine.Presentation
{
    /// <summary>Renders a conversation as text (rich or plain) for the on-screen dialogue box.</summary>
    public static class DialogueView
    {
        private static string Wrap(string color, string text, bool rich)
        {
            return rich ? "<color=" + color + ">" + RichText.Escape(text) + "</color>" : text;
        }

        public static string Render(DialogueRunner r, int selected, bool rich)
        {
            var sp = r.Speaker;
            var sb = new StringBuilder();
            sb.Append(Wrap(TerminalViewModel.AmberColor, sp.Name.ToUpperInvariant() + (sp.Title != "" ? "  -  " + sp.Title : ""), rich)).Append("\n\n");
            sb.Append(Wrap(TerminalViewModel.InputColor, r.Text, rich)).Append("\n\n");
            var choices = r.ChoiceTexts;
            for (int i = 0; i < choices.Count; i++)
            {
                bool on = i == selected;
                string line = (on ? "> " : "  ") + (i + 1) + ". " + choices[i];
                sb.Append(Wrap(on ? TerminalViewModel.SystemColor : TerminalViewModel.OutputColor, line, rich));
                if (i < choices.Count - 1) sb.Append('\n');
            }
            return sb.ToString();
        }
    }
}
