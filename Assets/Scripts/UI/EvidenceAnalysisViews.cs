using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace ZeroDay
{
    // ====================================================================== EVIDENCE

    public class EvidenceView : TerminalView
    {
        public override string Id { get { return "evidence"; } }

        RectTransform listContent;
        RectTransform detail;
        Button analysisButton;
        EvidenceData selected;

        protected override void Build(RectTransform root)
        {
            UIFactory.HLayout(root, 18f);

            // left column: list + navigation
            RectTransform left = UIFactory.Rect("Left", root);
            UIFactory.VLayout(left, 12f);
            UIFactory.Size(left.gameObject, prefW: 640f, minW: 640f, flexW: 0f);
            Header(left, "EVIDENCE LOCKER");
            ScrollRect sr = UIFactory.ScrollView(left, "List", out listContent, new Color(0f, 0f, 0f, 0.25f));
            UIFactory.Size(sr.gameObject, flexH: 1f);
            analysisButton = UIFactory.MakeButton(left, "RUN THREAT ANALYSIS", () => UI.Navigate("analysis"), 24);
            UIFactory.Size(analysisButton.gameObject, prefH: 62f);
            Button back = UIFactory.MakeButton(left, "BACK TO INVESTIGATION", () => UI.Navigate("investigation"), 24);
            UIFactory.Size(back.gameObject, prefH: 62f);

            // right column: detail
            detail = UIFactory.Card(root, "Detail", UiPalette.Cyan, 12f, 26);
            UIFactory.Size(detail.gameObject, flexW: 1f);
        }

        public override void Refresh()
        {
            EvidenceManager ev = EvidenceManager.Instance;
            bool closed = MissionManager.Instance.Phase >= MissionPhase.Decided;

            UIFactory.ClearChildren(listContent);
            foreach (EvidenceData e in ev.Available)
            {
                EvidenceData captured = e;
                string tag;
                Color tagColor;
                EvidenceFlag f = ev.GetFlag(e);
                if (f == EvidenceFlag.Suspicious) { tag = "FLAGGED SUSPICIOUS"; tagColor = UiPalette.Red; }
                else if (f == EvidenceFlag.Benign) { tag = "MARKED BENIGN"; tagColor = UiPalette.Green; }
                else if (ev.IsReviewed(e)) { tag = "REVIEWED: CLASSIFY"; tagColor = UiPalette.Yellow; }
                else { tag = "NEW"; tagColor = UiPalette.Cyan; }

                string label = e.displayName.ToUpperInvariant() + "\n<size=18>" + C(UiPalette.TextDim, e.category.Label()) + "   " + C(tagColor, tag) + "</size>";
                Button b = UIFactory.MakeButton(listContent, label, () => Select(captured), 22, e == selected ? UiPalette.Yellow : UiPalette.Cyan);
                UIFactory.Size(b.gameObject, prefH: 84f);
            }

            analysisButton.interactable = ev.ReviewedCount > 0 && !closed;
            RebuildDetail(ev);
        }

        void Select(EvidenceData e)
        {
            selected = e;
            EvidenceManager.Instance.Review(e);   // raises events that refresh this view
            Refresh();
        }

        void RebuildDetail(EvidenceManager ev)
        {
            UIFactory.ClearChildren(detail);
            if (selected == null || !ev.Available.Contains(selected))
            {
                selected = null;
                Line(detail, "SELECT AN EVIDENCE ITEM", 34, UiPalette.Cyan, TextAnchor.UpperLeft, false, FontStyle.Bold);
                Line(detail, "Examine each item, then decide whether it is a genuine indicator of compromise or normal activity. Not everything that looks unusual is malicious.", 26, UiPalette.TextDim);
                return;
            }

            EvidenceData e = selected;
            Line(detail, e.displayName.ToUpperInvariant(), 38, Color.white, TextAnchor.UpperLeft, false, FontStyle.Bold);
            Line(detail, "CATEGORY:  " + C(UiPalette.Cyan, e.category.Label()), 24);
            Line(detail, e.description, 28, new Color(0.8f, 0.87f, 0.94f));

            Line(detail, "RAW DATA", 22, UiPalette.TextDim, TextAnchor.UpperLeft, false, FontStyle.Bold);
            RectTransform raw = UIFactory.Card(detail, "Raw", UiPalette.BlueGrey, 4f, 16);
            raw.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f);
            Line(raw, e.rawData, 22, UiPalette.Green, TextAnchor.UpperLeft, true);

            UIFactory.Divider(detail, new Color(1f, 1f, 1f, 0.1f));
            EvidenceFlag flag = ev.GetFlag(e);
            bool closed = MissionManager.Instance.Phase >= MissionPhase.Decided;

            if (flag == EvidenceFlag.Unflagged)
            {
                Line(detail, closed ? "INCIDENT CLOSED" : "CLASSIFY THIS EVIDENCE  (final once chosen)", 24, UiPalette.Yellow, TextAnchor.UpperLeft, false, FontStyle.Bold);
                RectTransform row = ButtonRow(detail, 68f);
                Button sus = UIFactory.MakeButton(row, "FLAG AS SUSPICIOUS", () => Classify(e, EvidenceFlag.Suspicious), 24, UiPalette.Red);
                Button ben = UIFactory.MakeButton(row, "MARK AS BENIGN", () => Classify(e, EvidenceFlag.Benign), 24, UiPalette.Green);
                sus.interactable = !closed;
                ben.interactable = !closed;
            }
            else
            {
                bool correct = ev.IsFlagCorrect(e);
                Line(detail, correct ? "CLASSIFICATION CORRECT" : "CLASSIFICATION INCORRECT", 28,
                     correct ? UiPalette.Green : UiPalette.Red, TextAnchor.UpperLeft, false, FontStyle.Bold);
                Line(detail, "RISK SIGNIFICANCE:  " + C(UiPalette.For(e.riskSignificance), e.riskSignificance.Upper()) +
                             "      TYPE:  " + (e.isIndicator ? C(UiPalette.Red, "INDICATOR OF COMPROMISE") : C(UiPalette.Green, "NORMAL ACTIVITY")), 24);
                Line(detail, "ANALYST NOTE", 22, UiPalette.TextDim, TextAnchor.UpperLeft, false, FontStyle.Bold);
                Line(detail, e.investigationRelevance, 26, UiPalette.Text);
            }
        }

        void Classify(EvidenceData e, EvidenceFlag flag)
        {
            EvidenceManager ev = EvidenceManager.Instance;
            if (!ev.SetFlag(e, flag)) return;
            bool correct = ev.IsFlagCorrect(e);
            if (AudioManager.Instance != null) AudioManager.Instance.Play(correct ? SoundId.PanelOpen : SoundId.SecurityWarning);
            UI.Toast(correct ? "CORRECT CLASSIFICATION" : "INCORRECT CLASSIFICATION: READ THE ANALYST NOTE", 3f);
        }
    }

    // ====================================================================== ANALYSIS

    public class AnalysisView : TerminalView
    {
        public override string Id { get { return "analysis"; } }

        Text summary, foundVal, severityVal, confidenceVal, recommendVal, reasoning;
        Button runButton, decisionButton;

        protected override void Build(RectTransform root)
        {
            UIFactory.VLayout(root, 14f);
            Header(root, "THREAT ANALYSIS");

            RectTransform sumCard = UIFactory.Card(root, "Summary", UiPalette.Cyan, 8f, 22);
            summary = Line(sumCard, "", 28, UiPalette.Text);

            RectTransform tiles = UIFactory.Rect("Tiles", root);
            UIFactory.HLayout(tiles, 14f);
            UIFactory.Size(tiles.gameObject, prefH: 140f, minH: 140f);
            foundVal = Tile(tiles, "INDICATORS FOUND");
            severityVal = Tile(tiles, "ASSESSED SEVERITY");
            confidenceVal = Tile(tiles, "CONFIDENCE");
            recommendVal = Tile(tiles, "RECOMMENDED RESPONSE");
            recommendVal.fontSize = 30;

            RectTransform reasonCard = UIFactory.Card(root, "Reasoning", UiPalette.Cyan, 8f, 16);
            UIFactory.Size(reasonCard.gameObject, flexH: 1f);
            Line(reasonCard, "ASSESSMENT REASONING", 24, UiPalette.TextDim, TextAnchor.UpperLeft, false, FontStyle.Bold);
            RectTransform content;
            ScrollRect sr = UIFactory.ScrollView(reasonCard, "Scroll", out content, new Color(0f, 0f, 0f, 0.2f));
            UIFactory.Size(sr.gameObject, flexH: 1f);
            reasoning = UIFactory.Label(content, "", 24, UiPalette.Text);

            RectTransform row = ButtonRow(root, 64f);
            runButton = UIFactory.MakeButton(row, "RUN ANALYSIS", RunAnalysis, 22);
            UIFactory.MakeButton(row, "REVIEW MORE EVIDENCE", () => UI.Navigate("evidence"), 22);
            decisionButton = UIFactory.MakeButton(row, "OPEN DECISION CONSOLE", () => UI.Navigate("decision"), 22, UiPalette.Yellow);
            UIFactory.MakeButton(row, "BACK", () => UI.Navigate("investigation"), 22);
        }

        public override void Show()
        {
            // Opening the view analyses whatever has been reviewed so far.
            string reason;
            if (ThreatAnalysisManager.Instance.CanRun(out reason)) ThreatAnalysisManager.Instance.RunAnalysis();
            base.Show();
        }

        void RunAnalysis()
        {
            string reason;
            if (!ThreatAnalysisManager.Instance.CanRun(out reason)) { UI.Toast(reason); return; }
            ThreatAnalysisManager.Instance.RunAnalysis();
            Refresh();
        }

        public override void Refresh()
        {
            ThreatAnalysisManager tam = ThreatAnalysisManager.Instance;
            ThreatAnalysisResult r = tam.Result;
            string why;
            bool canRun = tam.CanRun(out why);
            bool closed = MissionManager.Instance.Phase >= MissionPhase.Decided;

            runButton.interactable = canRun;
            UIFactory.SetButtonLabel(runButton, tam.HasRun ? "RE-RUN ANALYSIS" : "RUN ANALYSIS");
            decisionButton.interactable = r != null && !closed;

            if (r == null)
            {
                summary.text = "No analysis has been run yet. Review evidence in the Evidence Locker, then run the analysis.";
                summary.color = UiPalette.TextDim;
                foundVal.text = severityVal.text = confidenceVal.text = recommendVal.text = "--";
                reasoning.text = "";
                return;
            }

            summary.text = r.summary;
            summary.color = r.isConclusive ? UiPalette.Text : UiPalette.Yellow;
            foundVal.text = r.indicatorsFound + " / " + r.indicatorsTotal;
            severityVal.text = r.assessedSeverity.Upper();
            severityVal.color = UiPalette.For(r.assessedSeverity);
            confidenceVal.text = Mathf.RoundToInt(r.confidence * 100f) + "%";
            confidenceVal.color = r.isConclusive ? UiPalette.Green : UiPalette.Yellow;
            recommendVal.text = r.recommendedDecision == SecurityDecision.None ? "INCONCLUSIVE" : r.recommendedDecision.Label();
            recommendVal.color = r.recommendedDecision == SecurityDecision.None ? UiPalette.Yellow : UiPalette.Cyan;

            var sb = new StringBuilder();
            foreach (string line in r.reasoning) sb.Append("- ").Append(line).Append("\n\n");
            reasoning.text = r.reasoning.Count == 0 ? "No indicators identified yet." : sb.ToString().TrimEnd();
        }
    }
}
