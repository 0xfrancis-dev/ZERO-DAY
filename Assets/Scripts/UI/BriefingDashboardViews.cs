using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace ZeroDay
{
    // ====================================================================== BRIEFING

    public class BriefingView : TerminalView
    {
        public override string Id { get { return "briefing"; } }

        Text missionNo, title, subtitle, briefing, dialogue;
        Button action;

        protected override void Build(RectTransform root)
        {
            UIFactory.VLayout(root, 14f, new RectOffset(60, 60, 20, 10));
            missionNo = Line(root, "", 28, UiPalette.Cyan, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UIFactory.Size(missionNo.gameObject, prefH: 38f);
            title = Line(root, "", 66, Color.white, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UIFactory.Size(title.gameObject, prefH: 84f);
            subtitle = Line(root, "", 30, UiPalette.TextDim, TextAnchor.MiddleLeft);
            UIFactory.Size(subtitle.gameObject, prefH: 40f);
            UIFactory.Divider(root, new Color(UiPalette.Cyan.r, UiPalette.Cyan.g, UiPalette.Cyan.b, 0.5f));
            briefing = Line(root, "", 30, UiPalette.Text);

            RectTransform card = UIFactory.Card(root, "Dialogue", UiPalette.Cyan, 8f, 22);
            dialogue = Line(card, "", 26, UiPalette.Text);

            Spacer(root);
            action = UIFactory.MakeButton(root, "BEGIN SHIFT", OnAction, 32);
            UIFactory.Size(action.gameObject, prefH: 76f);
        }

        void OnAction()
        {
            MissionManager mm = MissionManager.Instance;
            if (mm.Phase == MissionPhase.Briefing) mm.AcknowledgeBriefing();   // AlertRaised navigates to the dashboard
            else UI.Navigate("dashboard");
        }

        public override void Refresh()
        {
            MissionManager mm = MissionManager.Instance;
            MissionData m = mm.CurrentMission;
            if (m == null) { title.text = "NO ACTIVE MISSION"; return; }

            int total = mm.Database != null ? mm.Database.Count : 5;
            missionNo.text = "MISSION " + m.missionId.ToString("00") + " OF " + total.ToString("00");
            title.text = m.title.ToUpperInvariant();
            subtitle.text = m.subtitle;
            briefing.text = m.briefing;

            var sb = new StringBuilder();
            if (m.briefingDialogue != null)
            {
                foreach (DialogueLine line in m.briefingDialogue)
                    sb.Append(C(UiPalette.Cyan, line.speaker)).Append('\n').Append(line.text).Append("\n\n");
            }
            dialogue.text = sb.ToString().TrimEnd();

            UIFactory.SetButtonLabel(action, mm.Phase == MissionPhase.Briefing ? "BEGIN SHIFT  >  RECEIVE ALERT" : "BACK TO DASHBOARD");
        }
    }

    // ====================================================================== DASHBOARD

    public class DashboardView : TerminalView
    {
        public override string Id { get { return "dashboard"; } }

        Text sysVal, threatVal, alertVal, netVal, missionText;
        RectTransform alertCard, optionsCard;
        UIPulse pulse;
        Outline alertOutline;

        protected override void Build(RectTransform root)
        {
            UIFactory.VLayout(root, 16f);

            RectTransform tiles = UIFactory.Rect("Tiles", root);
            UIFactory.HLayout(tiles, 16f);
            UIFactory.Size(tiles.gameObject, prefH: 150f, minH: 150f);
            sysVal = Tile(tiles, "SYSTEM STATUS");
            threatVal = Tile(tiles, "THREAT LEVEL");
            alertVal = Tile(tiles, "ACTIVE ALERTS");
            netVal = Tile(tiles, "NETWORK");

            missionText = Line(root, "", 28, UiPalette.Cyan, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UIFactory.Size(missionText.gameObject, prefH: 42f);

            RectTransform cols = UIFactory.Rect("Columns", root);
            UIFactory.HLayout(cols, 16f);
            UIFactory.Size(cols.gameObject, flexH: 1f);

            alertCard = UIFactory.Card(cols, "Alert Card", UiPalette.Red, 10f, 24);
            UIFactory.Size(alertCard.gameObject, flexW: 3f);
            alertOutline = alertCard.GetComponent<Outline>();
            pulse = alertCard.gameObject.AddComponent<UIPulse>();
            pulse.outline = alertOutline;
            pulse.min = 0.25f;
            pulse.max = 0.95f;
            pulse.speed = 3f;

            optionsCard = UIFactory.Card(cols, "Options Card", UiPalette.Cyan, 10f, 24);
            UIFactory.Size(optionsCard.gameObject, flexW: 2f);
        }

        public override void Refresh()
        {
            MissionManager mm = MissionManager.Instance;
            DashboardState d = mm.Dashboard;

            SetTile(sysVal, d.SystemStatus.Upper(), UiPalette.For(d.SystemStatus));
            SetTile(threatVal, d.ThreatLevel.Upper(), UiPalette.For(d.ThreatLevel));
            SetTile(alertVal, d.ActiveAlerts.ToString("00"), d.ActiveAlerts > 0 ? UiPalette.Red : UiPalette.Green);
            SetTile(netVal, d.NetworkStatus.Upper(), UiPalette.For(d.NetworkStatus));
            missionText.text = "CURRENT MISSION:  " + d.CurrentMissionTitle;

            RebuildAlert(mm);
            RebuildOptions(mm);
        }

        static void SetTile(Text t, string value, Color color)
        {
            t.text = value;
            t.color = color;
        }

        void RebuildAlert(MissionManager mm)
        {
            UIFactory.ClearChildren(alertCard);
            MissionData m = mm.CurrentMission;
            bool active = false;

            if (m == null || mm.Phase <= MissionPhase.Briefing)
            {
                Line(alertCard, "NO ACTIVE ALERTS", 36, UiPalette.Green, TextAnchor.UpperLeft, false, FontStyle.Bold);
                Line(alertCard, "Awaiting assignment briefing.", 26, UiPalette.TextDim);
                Spacer(alertCard);
                Button brief = UIFactory.MakeButton(alertCard, "OPEN BRIEFING", () => UI.Navigate("briefing"), 28);
                UIFactory.Size(brief.gameObject, prefH: 68f);
            }
            else
            {
                bool resolved = mm.Phase >= MissionPhase.Decided;
                active = !resolved;
                Line(alertCard, resolved ? "ALERT CLOSED" : "ACTIVE ALERT", 26, resolved ? UiPalette.Green : UiPalette.Red, TextAnchor.UpperLeft, false, FontStyle.Bold);
                Line(alertCard, m.alertTitle.ToUpperInvariant(), 38, Color.white, TextAnchor.UpperLeft, false, FontStyle.Bold);
                Line(alertCard,
                    "SEVERITY:  " + C(UiPalette.For(m.alertSeverity), m.alertSeverity.Upper()) +
                    "      DETECTED:  " + m.detectionTime + "\nAFFECTED:  " + m.affectedTarget, 26);
                Line(alertCard, m.alertDescription, 26, new Color(0.75f, 0.82f, 0.9f));
                Spacer(alertCard);

                string label = mm.Phase == MissionPhase.AlertActive ? "INVESTIGATE"
                             : mm.Phase == MissionPhase.Reported ? "VIEW MISSION RESULTS" : "OPEN INVESTIGATION";
                Button b = UIFactory.MakeButton(alertCard, label, OnAlertButton, 32, active ? UiPalette.Red : UiPalette.Cyan);
                UIFactory.Size(b.gameObject, prefH: 76f);
            }

            pulse.enabled = active;
            if (!active)
            {
                Color c = alertOutline.effectColor;
                c.a = 0.45f;
                alertOutline.effectColor = c;
            }
        }

        void OnAlertButton()
        {
            MissionManager mm = MissionManager.Instance;
            if (mm.Phase == MissionPhase.Reported) { UI.Navigate("completion"); return; }
            if (mm.Phase == MissionPhase.AlertActive) mm.BeginInvestigation();
            UI.Navigate("investigation");
        }

        void RebuildOptions(MissionManager mm)
        {
            UIFactory.ClearChildren(optionsCard);
            Line(optionsCard, "INVESTIGATION OPTIONS", 28, UiPalette.Cyan, TextAnchor.UpperLeft, false, FontStyle.Bold);
            UIFactory.Divider(optionsCard, new Color(1f, 1f, 1f, 0.1f));

            if (mm.CurrentMission == null || mm.Phase < MissionPhase.AlertActive)
            {
                Line(optionsCard, "Options unlock when an alert is received.", 24, UiPalette.TextDim);
                return;
            }
            InvestigationOptionsUI.Build(optionsCard, UI);
        }
    }

    // ====================================================================== SHARED OPTION BUTTONS

    public static class InvestigationOptionsUI
    {
        public static string TargetView(InvestigationOption option)
        {
            switch (option)
            {
                case InvestigationOption.ReviewEvidence: return "evidence";
                case InvestigationOption.RunThreatAnalysis: return "analysis";
                default: return "decision";
            }
        }

        public static void Build(RectTransform parent, SOCUIManager ui)
        {
            MissionManager mm = MissionManager.Instance;
            foreach (InvestigationOption option in Enum.GetValues(typeof(InvestigationOption)))
            {
                InvestigationOption captured = option;
                string reason;
                bool ok = InvestigationManager.Instance.IsOptionAvailable(option, out reason);
                if (mm.Phase >= MissionPhase.Decided) { ok = false; reason = "Incident closed."; }

                Button b = UIFactory.MakeButton(parent, InvestigationManager.Label(option), () => ui.Navigate(TargetView(captured)), 24);
                b.interactable = ok;
                UIFactory.Size(b.gameObject, prefH: 64f);

                if (!ok && !string.IsNullOrEmpty(reason))
                {
                    Text t = UIFactory.Label(parent, reason, 18, UiPalette.TextDim, TextAnchor.MiddleCenter);
                    UIFactory.Size(t.gameObject, prefH: 26f);
                }
            }
        }
    }

    // ====================================================================== INVESTIGATION

    public class InvestigationView : TerminalView
    {
        public override string Id { get { return "investigation"; } }

        RectTransform incidentCard, optionsCard;

        protected override void Build(RectTransform root)
        {
            UIFactory.VLayout(root, 16f);
            Header(root, "INVESTIGATION");

            incidentCard = UIFactory.Card(root, "Incident", UiPalette.Red, 10f, 24);
            optionsCard = UIFactory.Card(root, "Options", UiPalette.Cyan, 10f, 24);

            Spacer(root);
            Button back = UIFactory.MakeButton(root, "BACK TO DASHBOARD", () => UI.Navigate("dashboard"), 26);
            UIFactory.Size(back.gameObject, prefH: 64f);
        }

        public override void Refresh()
        {
            MissionManager mm = MissionManager.Instance;
            MissionData m = mm.CurrentMission;
            UIFactory.ClearChildren(incidentCard);
            UIFactory.ClearChildren(optionsCard);
            if (m == null) return;

            EvidenceManager ev = EvidenceManager.Instance;
            Line(incidentCard, m.alertTitle.ToUpperInvariant(), 36, Color.white, TextAnchor.UpperLeft, false, FontStyle.Bold);
            Line(incidentCard, m.alertDescription, 28, new Color(0.78f, 0.85f, 0.92f));
            Line(incidentCard,
                "AFFECTED TARGET:  " + C(UiPalette.Cyan, m.affectedTarget) +
                "\nSEVERITY:  " + C(UiPalette.For(m.alertSeverity), m.alertSeverity.Upper()) +
                "      DETECTED:  " + m.detectionTime +
                "\nEVIDENCE REVIEWED:  " + ev.ReviewedCount + " / " + ev.Available.Count, 26);

            Line(optionsCard, "INVESTIGATION OPTIONS", 28, UiPalette.Cyan, TextAnchor.UpperLeft, false, FontStyle.Bold);
            UIFactory.Divider(optionsCard, new Color(1f, 1f, 1f, 0.1f));
            InvestigationOptionsUI.Build(optionsCard, UI);
        }
    }
}
