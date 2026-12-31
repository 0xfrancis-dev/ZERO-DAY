using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ZeroDay.Engine.Campaign;
using ZeroDay.Engine.Core;
using ZeroDay.Engine.Persistence;
using ZeroDay.Engine.Presentation;

namespace ZeroDay.Game
{
    /// <summary>The sign-in hub (button grid) and the lobby (profile, tiles, mode list), laid out like a modern shooter's front end.</summary>
    public sealed partial class FrontEnd
    {
        private void BottomShade(Transform parent, float height)
        {
            UiKit.Picture(parent, "BottomShade", UiKit.VerticalGradient(new Color(0f, 0f, 0f, 0f), new Color(0f, 0f, 0f, 0.82f)), Color.white, Corner.BottomLeft, 0, 0, 0, height).rectTransform.anchorMax = new Vector2(1, 0);
        }

        private static void Tint(UiButton b, Color normal, Color hover, Color label)
        {
            b.Normal = normal; b.Hover = hover; b.Down = Color.Lerp(hover, Color.black, 0.25f); b.LabelColor = label; b.LabelHover = label;
            if (b.Bg != null) b.Bg.color = normal;
        }

        /// <summary>One wide sign-in button: a coloured badge with a letter, then the label.</summary>
        private UiButton EntryButton(Transform parent, string label, string badge, float x, float y, Color normal, Color hover, Color text, Action onClick, bool soon)
        {
            var b = Ui.Button(parent, label, Corner.Center, x, y, 400, 86, ButtonStyle.Secondary, onClick);
            Tint(b, normal, hover, text);
            b.Accent.color = Theme.A(text, 0.9f);
            b.Label.fontSize = 28;
            b.Label.rectTransform.offsetMin = new Vector2(84f, 0f);
            b.Label.alignment = TextAnchor.MiddleLeft;
            var badgeBox = UiKit.Box(b.transform, "Badge", Theme.A(text, 0.14f), Corner.TopLeft, 22, 19, 48, 48);
            Txt(badgeBox.transform, badge, 26, text, TextAnchor.MiddleCenter, Corner.Stretch, 0, 0, 0, 0, true, true);
            if (soon)
            {
                b.Interactable = false;
                b.OnBlockedClick = () => Toast("Social sign-in is not available yet. It needs server support that has not been built. Please use email or play as a guest.", true);
                Txt(b.transform, "SOON", 13, Theme.Amber, TextAnchor.UpperRight, Corner.TopRight, 10, 8, 70, 18, true, true);
            }
            return b;
        }

        // ---------- sign-in hub ----------

        private void BuildEntry(Transform parent)
        {
            BottomShade(parent, 700f);
            Txt(parent, "v" + Application.version, 20, Theme.A(Theme.Text, 0.85f), TextAnchor.UpperRight, Corner.TopRight, 40, 24, 400, 30, true);
            Txt(parent, "ZERO<color=" + Hex(Theme.Accent) + ">//</color>DAY", 54, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 70, 46, 600, 70, true, true);
            Txt(parent, "S I G N   I N   T O   P L A Y", 18, Theme.Amber, TextAnchor.UpperLeft, Corner.TopLeft, 74, 116, 600, 26, true, true);

            const float dx = 414f;
            // row 1: ways to play now; row 2: social sign-in (not built on the server yet)
            _menu.Add(EntryButton(parent, "GUEST", "G", -dx, -290, new Color(0.35f, 0.42f, 0.55f, 0.95f), new Color(0.48f, 0.57f, 0.72f, 1f), Color.white, ChooseGuest, false));
            _menu.Add(EntryButton(parent, "SIGN IN", "@", 0, -290, new Color(0.10f, 0.14f, 0.22f, 0.95f), new Color(0.14f, 0.28f, 0.38f, 1f), Theme.Accent, () => Push(FrontScreen.Login), false));
            _menu.Add(EntryButton(parent, "CREATE ACCOUNT", "+", dx, -290, Theme.Accent, new Color(0.45f, 0.92f, 1f, 1f), Theme.Bg0, () => Push(FrontScreen.Register), false));
            EntryButton(parent, "Google", "G", -dx, -392, new Color(0.93f, 0.95f, 0.97f, 0.95f), new Color(1f, 1f, 1f, 1f), new Color(0.15f, 0.17f, 0.2f), null, true);
            EntryButton(parent, "Microsoft", "M", 0, -392, new Color(0.08f, 0.09f, 0.1f, 0.95f), new Color(0.15f, 0.16f, 0.18f, 1f), Color.white, null, true);
            EntryButton(parent, "GitHub", "<>", dx, -392, new Color(0.14f, 0.16f, 0.2f, 0.95f), new Color(0.2f, 0.23f, 0.28f, 1f), Color.white, null, true);

            var terms = Ui.Button(parent, "TERMS OF USE   &   PRIVACY POLICY", Corner.Center, 0, -470, 620, 40, ButtonStyle.Link, ShowTerms);
            terms.LabelColor = Theme.Amber; terms.LabelHover = Color.white; terms.Label.fontSize = 20;
            UiKit.Box(parent, "TermsLine", Theme.A(Theme.Amber, 0.8f), Corner.Center, 0, -490, 470, 2);
            if (_menu.Count > 0) { _menuIndex = 0; _menu[0].Selected = true; }
        }

        private void ChooseGuest()
        {
            Go(() => _model.ResetTo(FrontScreen.Title));
            _pendingToast = "Playing as a guest. Progress stays on this device and promotions are provisional.";
            _pendingToastError = false;
            AudioManager.PlayMusic(MusicTrack.Menu);
        }

        private void ShowTerms()
        {
            Confirm("TERMS OF USE AND PRIVACY",
                "This game is a fictional training simulation. Nothing you type runs on your computer. Your sign-in token is encrypted on this device. " +
                "The full terms of use and privacy policy will be linked here once the ZERO//DAY website publishes them.",
                "CLOSE", () => { }, false);
        }

        // ---------- lobby ----------

        private void BuildLobby(Transform parent)
        {
            var s = Session; var camp = s.Campaign; var prof = camp.Profile;
            var order = CampaignManager.MissionOrder();
            int earned = 0, total = 0;
            foreach (var b in s.BadgeList()) { total++; if (b.Value) earned++; }
            string next = NextAssignment(camp);
            BottomShade(parent, 420f);

            // ----- top-left: profile chip and currency chips -----
            var chip = UiKit.Box(parent, "Profile", Theme.A(Theme.Panel, 0.88f), Corner.TopLeft, 60, 40, 440, 84);
            UiKit.Border(chip.transform, Theme.Line, 2f);
            var avatar = UiKit.Box(chip.transform, "Avatar", Theme.AccentDark, Corner.TopLeft, 0, 0, 84, 84);
            string initial = string.IsNullOrEmpty(prof.PlayerName) ? "?" : prof.PlayerName.Substring(0, 1).ToUpperInvariant();
            Txt(avatar.transform, initial, 46, Theme.Accent, TextAnchor.MiddleCenter, Corner.Stretch, 0, 0, 0, 0, true, true);
            UiKit.Box(chip.transform, "Pip", Theme.Amber, Corner.TopLeft, 80, -6, 12, 12).rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Txt(chip.transform, prof.PlayerName.ToUpperInvariant(), 28, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 100, 8, 330, 36, true, true);
            Txt(chip.transform, prof.Rank.Title.ToUpperInvariant() + (prof.RankProvisional ? " (PROV.)" : ""), 16, Theme.Amber, TextAnchor.UpperLeft, Corner.TopLeft, 100, 42, 330, 22, true, true);
            UiKit.Box(chip.transform, "XpTrack", Theme.Line, Corner.TopLeft, 100, 68, 320, 6);
            float frac = order.Count > 0 ? (float)prof.PassedCount / order.Count : 0f;
            UiKit.Box(chip.transform, "XpFill", Theme.Accent, Corner.TopLeft, 100, 68, 320f * Mathf.Clamp01(frac), 6);
            CurrencyChip(parent, "CR", prof.Balance.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), 520, Theme.Amber);
            CurrencyChip(parent, "BG", earned + " / " + total, 740, Theme.Accent);

            // ----- top-right: quick icon buttons -----
            string[] labels = { "SETTINGS", "ACCOUNT", "BADGES", "CREDITS" };
            FrontScreen[] targets = { FrontScreen.Settings, FrontScreen.Account, FrontScreen.Badges, FrontScreen.Credits };
            for (int i = 0; i < 4; i++)
            {
                var target = targets[i];
                float x = 60f + i * 96f;
                var ib = Ui.Button(parent, "", Corner.TopRight, x, 40, 80, 80, ButtonStyle.Secondary, () => Push(target));
                Tint(ib, Theme.A(Theme.Panel, 0.88f), Theme.AccentDark, Color.white);
                Txt(ib.transform, labels[i].Substring(0, 1), 36, Theme.Accent, TextAnchor.MiddleCenter, Corner.TopLeft, 0, 4, 80, 50, true, true);
                Txt(ib.transform, labels[i], 11, Theme.Dim, TextAnchor.LowerCenter, Corner.TopLeft, 0, 54, 80, 22, true, true);
            }

            // ----- left tiles -----
            var feat = Ui.Button(parent, "", Corner.TopLeft, 60, 160, 400, 190, ButtonStyle.Secondary, () => { if (next != null) Deploy(next); });
            Tint(feat, Theme.A(Theme.Panel, 0.9f), Theme.A(Theme.AccentDark, 0.95f), Color.white);
            UiKit.Border(feat.transform, Theme.A(Theme.Accent, 0.55f), 2f);
            if (next != null)
            {
                var m = MissionCatalog.Create(next);
                Txt(feat.transform, "NEXT ASSIGNMENT  -  " + next, 14, Theme.Accent, TextAnchor.UpperLeft, Corner.TopLeft, 20, 16, 360, 20, true, true);
                Txt(feat.transform, m.Title.ToUpperInvariant(), 30, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 20, 40, 360, 80, true, true);
                Txt(feat.transform, Excerpt(m.Briefing, 90), 16, Theme.Dim, TextAnchor.UpperLeft, Corner.TopLeft, 20, 118, 360, 60);
            }
            Tile(parent, "TRAINING LAB", s.Lab.Count + " / " + s.Lab.Total + " LESSONS", 60, 366, 400, 110, () => Push(FrontScreen.Lab));
            Tile(parent, "ASSIGNMENTS", prof.PassedCount + " / " + order.Count + " PASSED", 60, 492, 192, 96, () => Push(FrontScreen.MissionSelect));
            Tile(parent, "PROFILE", s.Online ? "SIGNED IN" : "GUEST", 268, 492, 192, 96, () => Push(FrontScreen.Account));

            // ----- right: vertical mode list with a marker line -----
            UiKit.Box(parent, "ModeLine", Theme.A(Theme.Line, 0.9f), Corner.TopRight, 58, 170, 3, 580);
            var modes = new List<string[]>();                                        // label, subtitle, action key
            if (s.HasSave) modes.Add(new[] { "CONTINUE", "RESUME YOUR AUTOSAVE", "continue" });
            modes.Add(new[] { "CAMPAIGN", prof.PassedCount + " OF " + order.Count + " ASSIGNMENTS PASSED", "campaign" });
            modes.Add(new[] { "TRAINING LAB", "LINUX  -  POWERSHELL  -  NETWORKING  -  PYTHON", "lab" });
            modes.Add(new[] { "BADGES", earned + " OF " + total + " EARNED", "badges" });
            modes.Add(new[] { "CREDITS", "ABOUT THIS SIMULATION", "credits" });
            float my = 170f;
            for (int i = 0; i < modes.Count; i++)
            {
                string key = modes[i][2];
                var mb = Ui.Button(parent, "", Corner.TopRight, 100, my, 520, 100, ButtonStyle.Menu, () => ModeAction(key));
                mb.Accent.gameObject.SetActive(false);
                Tint(mb, Theme.A(Theme.Panel, 0f), Theme.A(Theme.Accent, 0.12f), Color.white);
                mb.Slide = 0f;
                Txt(mb.transform, modes[i][0], 44, Theme.Text, TextAnchor.UpperRight, Corner.TopLeft, 0, 10, 500, 56, true, true);
                Txt(mb.transform, modes[i][1], 15, Theme.Amber, TextAnchor.UpperRight, Corner.TopLeft, 0, 66, 500, 22, true, true);
                var marker = UiKit.Box(parent, "Marker", i == 0 ? Theme.Accent : Theme.A(Theme.Dim, 0.8f), Corner.TopRight, 46, my + 40, 22, 22);
                marker.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                _menu.Add(mb);
                my += 112f;
            }
            if (_menu.Count > 0) { _menuIndex = 0; _menu[0].Selected = true; }

            // ----- bottom: status bar, deploy and quit -----
            var bar = UiKit.Box(parent, "StatusBar", Theme.A(Theme.Panel, 0.9f), Corner.BottomLeft, 60, 40, 860, 72);
            UiKit.Border(bar.transform, Theme.Line, 2f);
            UiKit.Box(bar.transform, "Dot", s.Online ? Theme.Good : Theme.Dim, Corner.TopLeft, 22, 30, 14, 14);
            Txt(bar.transform, s.Online ? "SIGNED IN  -  " + s.AccountName.ToUpperInvariant() : "OFFLINE GUEST  -  PROGRESS STAYS ON THIS DEVICE", 20, s.Online ? Theme.Good : Theme.Text,
                TextAnchor.MiddleLeft, Corner.TopLeft, 50, 0, 560, 72, true, true);
            var sign = Ui.Button(bar.transform, s.Online ? "ACCOUNT" : "SIGN IN", Corner.TopRight, 12, 12, 200, 48, ButtonStyle.Chip, () => Push(s.Online ? FrontScreen.Account : FrontScreen.Login));
            Tint(sign, Theme.A(Theme.Amber, 0.12f), Theme.A(Theme.Amber, 0.35f), Theme.Amber);

            var deploy = Ui.Button(parent, "DEPLOY", Corner.BottomRight, 170, 40, 330, 76, ButtonStyle.Primary, () => { if (next != null) Deploy(next); });
            deploy.Label.fontSize = 32;
            var quit = Ui.Button(parent, "QUIT", Corner.BottomRight, 60, 40, 96, 76, ButtonStyle.Danger, () => Confirm("QUIT THE GAME?", "Your progress is saved automatically.", "QUIT", Application.Quit, true));
            Txt(parent, "FICTIONAL TRAINING SIMULATION   -   v" + Application.version, 13, Theme.A(Theme.Dim, 0.7f), TextAnchor.LowerCenter, Corner.BottomLeft, 0, 8, 1920, 20, true);
        }

        private void CurrencyChip(Transform parent, string badge, string value, float x, Color accent)
        {
            var c = UiKit.Box(parent, "Chip", Theme.A(Theme.Panel, 0.88f), Corner.TopLeft, x, 56, 200, 52);
            UiKit.Border(c.transform, Theme.Line, 2f);
            var b = UiKit.Box(c.transform, "Badge", Theme.A(accent, 0.2f), Corner.TopLeft, 0, 0, 52, 52);
            Txt(b.transform, badge, 20, accent, TextAnchor.MiddleCenter, Corner.Stretch, 0, 0, 0, 0, true, true);
            Txt(c.transform, value, 26, Theme.Text, TextAnchor.MiddleLeft, Corner.TopLeft, 64, 0, 130, 52, true, true);
        }

        private void Tile(Transform parent, string title, string sub, float x, float y, float w, float h, Action onClick)
        {
            var t = Ui.Button(parent, "", Corner.TopLeft, x, y, w, h, ButtonStyle.Secondary, onClick);
            Tint(t, Theme.A(Theme.Panel, 0.9f), Theme.A(Theme.AccentDark, 0.95f), Color.white);
            UiKit.Border(t.transform, Theme.Line, 2f);
            Txt(t.transform, title, 26, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 18, 14, w - 30, 36, true, true);
            Txt(t.transform, sub, 14, Theme.Amber, TextAnchor.UpperLeft, Corner.TopLeft, 18, h - 38, w - 30, 22, true, true);
        }

        private void ModeAction(string key)
        {
            switch (key)
            {
                case "continue": ContinueLast(); break;
                case "campaign": Push(FrontScreen.MissionSelect); break;
                case "lab": Push(FrontScreen.Lab); break;
                case "badges": Push(FrontScreen.Badges); break;
                case "credits": Push(FrontScreen.Credits); break;
            }
        }
    }
}
