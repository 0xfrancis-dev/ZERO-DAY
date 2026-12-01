using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace ZeroDay
{
    // ====================================================================== DECISION

    public class DecisionView : TerminalView
    {
        public override string Id { get { return "decision"; } }

        class Option
        {
            public SecurityDecision decision;
            public Image background;
            public Outline outline;
            public Color accent;
            public Button select;
        }

        readonly List<Option> options = new List<Option>();
        SecurityDecision selected = SecurityDecision.None;
        Text recommendation, selectedText;
        Button execute;

        protected override void Build(RectTransform root)
        {
            UIFactory.VLayout(root, 14f);
            Header(root, "SECURITY DECISION CONSOLE");
            recommendation = Line(root, "", 26, UiPalette.Cyan, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UIFactory.Size(recommendation.gameObject, prefH: 44f);

            RectTransform row = UIFactory.Rect("Options", root);
            UIFactory.HLayout(row, 18f);
            UIFactory.Size(row.gameObject, flexH: 1f);

            AddOption(row, SecurityDecision.BlockAccess, UiPalette.Cyan,
                "Deny the suspicious access, terminate its sessions and block the source.\n\nBest when the threat is an account, a sender, a link or a connection.");
            AddOption(row, SecurityDecision.AllowAccess, UiPalette.Yellow,
                "Approve the access as legitimate and let it continue.\n\nOnly appropriate when the evidence shows normal, expected activity.");
            AddOption(row, SecurityDecision.IsolateDevice, UiPalette.ElectricBlue,
                "Cut the affected device off from the network to contain it.\n\nBest when a workstation or server is compromised and must be contained.");

            selectedText = Line(root, "", 26, UiPalette.Text, TextAnchor.MiddleCenter);
            UIFactory.Size(selectedText.gameObject, prefH: 40f);

            RectTransform btnRow = ButtonRow(root, 72f);
            execute = UIFactory.MakeButton(btnRow, "EXECUTE RESPONSE", OnExecute, 28, UiPalette.Red);
            UIFactory.MakeButton(btnRow, "BACK TO ANALYSIS", () => UI.Navigate("analysis"), 24);
        }

        void AddOption(RectTransform parent, SecurityDecision decision, Color accent, string description)
        {
            RectTransform card = UIFactory.Card(parent, decision.Label(), accent, 14f, 24);
            UIFactory.Size(card.gameObject, flexW: 1f);

            Line(card, decision.Label(), 38, accent, TextAnchor.UpperLeft, false, FontStyle.Bold);
            UIFactory.Divider(card, new Color(accent.r, accent.g, accent.b, 0.4f));
            Line(card, description, 26, UiPalette.Text);
            Spacer(card);
            Button b = UIFactory.MakeButton(card, "SELECT", () => { selected = decision; UpdateSelection(); }, 26, accent);
            UIFactory.Size(b.gameObject, prefH: 66f);

            options.Add(new Option
            {
                decision = decision,
                background = card.GetComponent<Image>(),
                outline = card.GetComponent<Outline>(),
                accent = accent,
                select = b
            });
        }

        void OnExecute()
        {
            if (selected == SecurityDecision.None) return;
            string reason;
            if (!MissionManager.Instance.SubmitDecision(selected, out reason)) UI.Toast(reason);
        }

        void UpdateSelection()
        {
            bool closed = MissionManager.Instance.Phase >= MissionPhase.Decided;
            foreach (Option o in options)
            {
                bool on = o.decision == selected;
                o.background.color = on ? new Color(0.06f, 0.16f, 0.24f, 1f) : UiPalette.Panel;
                o.outline.effectColor = new Color(o.accent.r, o.accent.g, o.accent.b, on ? 1f : 0.4f);
                o.select.interactable = !closed;
            }
            selectedText.text = selected == SecurityDecision.None
                ? "Select a response, then execute it."
                : "SELECTED:  " + C(UiPalette.Cyan, selected.Label());
            execute.interactable = selected != SecurityDecision.None && !closed;
        }

        public override void Refresh()
        {
            ThreatAnalysisResult r = ThreatAnalysisManager.Instance.Result;
            if (r == null) recommendation.text = "No analysis available.";
            else if (r.isConclusive) recommendation.text = "ANALYSIS RECOMMENDS:  " + r.recommendedDecision.Label();
            else recommendation.text = "ANALYSIS IS INCONCLUSIVE: consider reviewing more evidence first.";
            UpdateSelection();
        }
    }

    // ====================================================================== COMPLETION

    public class CompletionView : TerminalView
    {
        public override string Id { get { return "completion"; } }

        RectTransform body;
        Button nextButton;

        protected override void Build(RectTransform root)
        {
            UIFactory.VLayout(root, 14f);
            RectTransform content;
            ScrollRect sr = UIFactory.ScrollView(root, "Body", out content, new Color(0f, 0f, 0f, 0.2f));
            UIFactory.Size(sr.gameObject, flexH: 1f);
            body = content;

            RectTransform row = ButtonRow(root, 68f);
            UIFactory.MakeButton(row, "VIEW INCIDENT REPORT", () => UI.Navigate("report"), 22);
            nextButton = UIFactory.MakeButton(row, "NEXT MISSION", OnNext, 22, UiPalette.Green);
            UIFactory.MakeButton(row, "REPLAY MISSION", OnReplay, 22, UiPalette.Yellow);
            UIFactory.MakeButton(row, "MAIN MENU", () => GameFlowManager.Instance.ReturnToMenu(), 22);
        }

        void OnNext()
        {
            MissionData next = MissionManager.Instance.NextMission();
            if (next != null) GameFlowManager.Instance.StartMission(next.missionId);
        }

        void OnReplay()
        {
            MissionData m = MissionManager.Instance.CurrentMission;
            if (m != null) GameFlowManager.Instance.StartMission(m.missionId);
        }

        public override void Refresh()
        {
            UIFactory.ClearChildren(body);
            MissionResult r = MissionManager.Instance.LastResult;
            if (r == null)
            {
                Line(body, "No completed mission yet.", 30, UiPalette.TextDim);
                nextButton.interactable = false;
                return;
            }

            MissionScore s = r.score;
            Color verdict = r.passed ? UiPalette.Green : UiPalette.Red;
            Line(body, r.passed ? "MISSION COMPLETE" : "MISSION FAILED", 64, verdict, TextAnchor.UpperLeft, false, FontStyle.Bold);
            Line(body, "MISSION " + r.mission.missionId.ToString("00") + ":  " + r.mission.title.ToUpperInvariant(), 30, UiPalette.TextDim);
            Line(body, "SCORE  " + C(verdict, s.total + " / 100") + "      RATING  " + C(verdict, s.rating.Label()), 40, UiPalette.Text, TextAnchor.UpperLeft, false, FontStyle.Bold);

            var sb = new StringBuilder();
            sb.AppendLine("EVIDENCE REVIEWED      " + s.evidencePoints.ToString().PadLeft(2) + " / " + ScoreCalculator.EvidenceMax);
            sb.AppendLine("EVIDENCE CLASSIFIED    " + s.identificationPoints.ToString().PadLeft(2) + " / " + ScoreCalculator.IdentificationMax);
            sb.AppendLine("INVESTIGATION          " + s.investigationPoints.ToString().PadLeft(2) + " / " + ScoreCalculator.InvestigationMax);
            sb.AppendLine("DECISION ACCURACY      " + s.decisionPoints.ToString().PadLeft(2) + " / " + ScoreCalculator.DecisionMax);
            sb.AppendLine("TIME EFFICIENCY        " + s.timePoints.ToString().PadLeft(2) + " / " + ScoreCalculator.TimeMax);
            if (s.penalty > 0) sb.AppendLine("SECURITY BREACH PENALTY  -" + s.penalty);
            sb.Append("TIME TAKEN             " + Mathf.RoundToInt(s.elapsedSeconds) + " s");
            RectTransform bd = UIFactory.Card(body, "Breakdown", UiPalette.Cyan, 4f, 18);
            Line(bd, sb.ToString(), 24, UiPalette.Text, TextAnchor.UpperLeft, true);

            DecisionResult d = r.decision;
            Color evalColor = d.evaluation == DecisionEvaluation.Correct ? UiPalette.Green
                            : d.evaluation == DecisionEvaluation.Partial ? UiPalette.Yellow : UiPalette.Red;
            Line(body, "YOUR RESPONSE:  " + C(UiPalette.Cyan, d.decision.Label()) + "   (" + C(evalColor, d.evaluation.ToString().ToUpperInvariant()) + ")", 30, UiPalette.Text, TextAnchor.UpperLeft, false, FontStyle.Bold);

            RectTransform outcome = UIFactory.Card(body, "Outcome", evalColor, 8f, 18);
            Line(outcome, "OUTCOME", 22, UiPalette.TextDim, TextAnchor.UpperLeft, false, FontStyle.Bold);
            Line(outcome, d.outcome.outcomeText, 26, UiPalette.Text);
            Line(outcome, "WHY", 22, UiPalette.TextDim, TextAnchor.UpperLeft, false, FontStyle.Bold);
            Line(outcome, d.outcome.explanation, 26, UiPalette.Text);
            if (d.evaluation != DecisionEvaluation.Correct)
            {
                Line(outcome, "CORRECT RESPONSE:  " + C(UiPalette.Green, r.mission.expectedDecision.Label()), 26, UiPalette.Text, TextAnchor.UpperLeft, false, FontStyle.Bold);
                Line(outcome, r.mission.correctResponseExplanation, 26, UiPalette.Text);
            }

            if (s.feedback.Count > 0 || s.improvements.Count > 0)
            {
                RectTransform fb = UIFactory.Card(body, "Feedback", UiPalette.Cyan, 6f, 18);
                Line(fb, "ANALYST FEEDBACK", 22, UiPalette.TextDim, TextAnchor.UpperLeft, false, FontStyle.Bold);
                foreach (string f in s.feedback) Line(fb, C(UiPalette.Green, "+  ") + f, 24);
                foreach (string im in s.improvements) Line(fb, C(UiPalette.Yellow, "!  ") + im, 24);
            }

            if (r.mission.debriefDialogue != null && r.mission.debriefDialogue.Length > 0)
            {
                RectTransform deb = UIFactory.Card(body, "Debrief", UiPalette.Cyan, 6f, 18);
                Line(deb, "DEBRIEF", 22, UiPalette.TextDim, TextAnchor.UpperLeft, false, FontStyle.Bold);
                foreach (DialogueLine line in r.mission.debriefDialogue)
                    Line(deb, C(UiPalette.Cyan, line.speaker) + "\n" + line.text, 24);
            }

            if (r.passed && r.isFinalMission)
                Line(body, "CAMPAIGN COMPLETE: the intrusion has been contained. Replay any mission to improve your score.", 28, UiPalette.Green, TextAnchor.UpperLeft, false, FontStyle.Bold);

            MissionData next = MissionManager.Instance.NextMission();
            nextButton.interactable = r.passed && next != null;
            UIFactory.SetButtonLabel(nextButton, next == null ? "NO MORE MISSIONS" : (r.passed ? "NEXT MISSION" : "NEXT MISSION (LOCKED)"));
        }
    }

    // ====================================================================== REPORT

    public class ReportView : TerminalView
    {
        public override string Id { get { return "report"; } }

        Text reportText;

        protected override void Build(RectTransform root)
        {
            UIFactory.VLayout(root, 14f);
            Header(root, "INCIDENT REPORT");
            RectTransform content;
            ScrollRect sr = UIFactory.ScrollView(root, "Scroll", out content, new Color(0f, 0f, 0f, 0.3f));
            UIFactory.Size(sr.gameObject, flexH: 1f);
            reportText = UIFactory.Label(content, "", 22, UiPalette.Text, TextAnchor.UpperLeft, true);

            RectTransform row = ButtonRow(root, 64f);
            UIFactory.MakeButton(row, "EXPORT REPORT TO FILE", OnExport, 22);
            UIFactory.MakeButton(row, "BACK TO RESULTS", () => UI.Navigate("completion"), 22);
        }

        void OnExport()
        {
            IncidentReport r = IncidentReportManager.Instance.LastReport;
            string path = IncidentReportManager.Instance.Export(r);
            UI.Toast(path != null ? "REPORT EXPORTED: " + System.IO.Path.GetFileName(path) : "COULD NOT EXPORT REPORT", 4f);
        }

        public override void Refresh()
        {
            IncidentReport r = IncidentReportManager.Instance.LastReport;
            reportText.text = r == null ? "No incident report has been generated yet." : r.ToText();
        }
    }
}
