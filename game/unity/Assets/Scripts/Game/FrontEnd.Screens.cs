using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ZeroDay.Engine.Campaign;
using ZeroDay.Engine.Core;
using ZeroDay.Engine.Persistence;
using ZeroDay.Engine.Presentation;
using ZeroDay.Engine.Training;

namespace ZeroDay.Game
{
    public sealed partial class FrontEnd
    {
        // ---------- title and pause ----------

        private void BuildTitle(Transform parent, bool pause)
        {
            var s = Session;
            var camp = s.Campaign;
            BuildLogo(parent, 110, 70, 150, 1300);
            Txt(parent, pause ? "P A U S E D" : "G H O S T   P R O T O C O L", 38, Theme.Amber, TextAnchor.UpperLeft, Corner.TopLeft, 118, 232, 1200, 50, true, true);
            Txt(parent, "LEARN.  INVESTIGATE.  DEFEND.  ADVANCE.", 18, Theme.Dim, TextAnchor.UpperLeft, Corner.TopLeft, 120, 282, 1200, 28, true);

            // left: main menu
            float y = 350f;
            Action<string, Action, bool> add = (label, action, enabled) =>
            {
                var b = Ui.Button(parent, label, Corner.TopLeft, 120, y, 520, 58, ButtonStyle.Menu, action);
                b.Interactable = enabled;
                _menu.Add(b);
                y += 66f;
            };
            if (pause) add("RESUME", () => { Hide(); }, true);
            else if (s.HasSave) add("CONTINUE", ContinueLast, true);
            add(pause ? "ASSIGNMENTS" : "CAMPAIGN", () => Push(FrontScreen.MissionSelect), true);
            add("TRAINING LAB", () => Push(FrontScreen.Lab), true);
            add("BADGES", () => Push(FrontScreen.Badges), true);
            add(s.Online ? "ACCOUNT" : "SIGN IN  /  ACCOUNT", () => Push(FrontScreen.Account), true);
            add("SETTINGS", () => Push(FrontScreen.Settings), true);
            if (pause) add("MAIN MENU", ToTitle, true);
            else add("CREDITS", () => Push(FrontScreen.Credits), true);
            add("QUIT", () => Confirm("QUIT THE GAME?", "Your progress is saved automatically.", "QUIT", Application.Quit, true), true);

            // right: operative card and the next assignment
            var card = Card(parent, Corner.TopRight, 110, 90, 560, 300);
            Txt(card, "OPERATIVE", 16, Theme.Accent, TextAnchor.UpperLeft, Corner.TopLeft, 28, 22, 300, 24, true, true);
            Txt(card, camp.Profile.PlayerName.ToUpperInvariant(), 44, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 28, 48, 500, 56, true, true);
            Txt(card, camp.Profile.Rank.Title.ToUpperInvariant() + (camp.Profile.RankProvisional ? "  (PROVISIONAL)" : ""), 22, Theme.Amber, TextAnchor.UpperLeft, Corner.TopLeft, 28, 108, 500, 30, true, true);
            int earned = 0, total = 0;
            foreach (var b in s.BadgeList()) { total++; if (b.Value) earned++; }
            Stat(card, "BALANCE", camp.Profile.Balance.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " cr", 28, 160);
            Stat(card, "ASSIGNMENTS", camp.Profile.PassedCount + " / " + CampaignManager.MissionOrder().Count, 210, 160);
            Stat(card, "BADGES", earned + " / " + total, 410, 160);
            UiKit.Box(card, "Sep", Theme.Line, Corner.TopLeft, 28, 222, 504, 2);
            var dot = UiKit.Box(card, "Dot", s.Online ? Theme.Good : Theme.Dim, Corner.TopLeft, 28, 249, 12, 12);
            Txt(card, s.Online ? "SIGNED IN  -  " + (s.AccountName == "" ? "ACCOUNT" : s.AccountName.ToUpperInvariant()) : "OFFLINE GUEST  -  PROGRESS STAYS ON THIS DEVICE", 16,
                s.Online ? Theme.Good : Theme.Dim, TextAnchor.MiddleLeft, Corner.TopLeft, 50, 238, 490, 34, true, true);

            string next = NextAssignment(camp);
            if (next != null && !pause)
            {
                var m = MissionCatalog.Create(next);
                var feat = Card(parent, Corner.TopRight, 110, 420, 560, 300);
                Txt(feat, "NEXT ASSIGNMENT  -  " + next, 16, Theme.Accent, TextAnchor.UpperLeft, Corner.TopLeft, 28, 22, 500, 24, true, true);
                Txt(feat, m.Title.ToUpperInvariant(), 38, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 28, 50, 504, 100, true, true);
                Txt(feat, Excerpt(m.Briefing, 130), 19, Theme.Dim, TextAnchor.UpperLeft, Corner.TopLeft, 28, 120, 504, 80);
                Ui.Button(feat, "DEPLOY", Corner.BottomLeft, 28, 24, 504, 60, ButtonStyle.Primary, () => Deploy(next));
            }

            Txt(parent, "v" + Application.version + "   -   FICTIONAL TRAINING SIMULATION   -   MUSIC AND VOICE EFFECTS ARE GENERATED IN CODE", 14, Theme.A(Theme.Dim, 0.7f),
                TextAnchor.LowerLeft, Corner.BottomLeft, 120, 24, 1400, 22, true);
            Txt(parent, "UP / DOWN  SELECT      ENTER  CONFIRM" + (pause ? "      ESC  RESUME" : ""), 14, Theme.A(Theme.Dim, 0.7f), TextAnchor.LowerRight, Corner.BottomRight, 120, 24, 700, 22, true);
        }

        private static void Stat(Transform card, string label, string value, float x, float y)
        {
            Txt(card, label, 13, Theme.Dim, TextAnchor.UpperLeft, Corner.TopLeft, x, y, 190, 20, true, true);
            Txt(card, value, 28, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, x, y + 20, 190, 36, true, true);
        }

        private static string Excerpt(string text, int max)
        {
            string flat = (text ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
            while (flat.Contains("  ")) flat = flat.Replace("  ", " ");
            if (flat.Length <= max) return flat;
            int cut = flat.LastIndexOf(' ', max);
            return flat.Substring(0, cut > 40 ? cut : max) + "...";
        }

        private static string NextAssignment(CampaignManager camp)
        {
            var order = CampaignManager.MissionOrder();
            foreach (var id in order) if (camp.StatusOf(id) != "locked" && !camp.Profile.Passed(id)) return id;
            return order.Count > 0 ? order[order.Count - 1] : null;
        }

        private void ContinueLast()
        {
            string err;
            if (Session.Continue(out err)) { _inWorld = true; Hide(); }
            else Toast(err, true);
        }

        private void Deploy(string id)
        {
            var s = Session;
            if (s.Busy) return;
            if (s.Online) Toast("Contacting the server...");
            s.NewGame(id, _difficulty == 0 ? Difficulty.Beginner : Difficulty.Advanced, (ok, error) =>
            {
                if (ok) { _inWorld = true; Hide(); } else Toast(error, true);
            });
        }

        // ---------- assignments ----------

        private void BuildMissions(Transform parent)
        {
            var s = Session; var camp = s.Campaign;
            var body = Frame(parent, "ASSIGNMENTS", "Pass one to unlock the next");
            Txt(body, camp.HudSummary(), 22, Theme.Amber, TextAnchor.MiddleLeft, Corner.TopLeft, 0, 0, 900, 44, true, true);
            BuildDifficultyChips(body, Corner.TopRight, 0, 0);
            var ids = CampaignManager.MissionOrder();
            const float cw = 540f, ch = 285f, gap = 30f;
            for (int i = 0; i < ids.Count; i++)
            {
                string id = ids[i];
                int col = i % 3, row = i / 3;
                float x = col * (cw + gap), y = 64f + row * (ch + 20f);
                string status = camp.StatusOf(id);
                bool locked = status == "locked", passed = status.StartsWith("passed");
                var m = MissionCatalog.Create(id);
                var b = Ui.Button(body, "", Corner.TopLeft, x, y, cw, ch, ButtonStyle.Secondary, () => Deploy(id));
                b.Interactable = !locked;
                b.OnBlockedClick = () => Toast("Pass the previous assignment to unlock this one.", true);
                b.Normal = Theme.Panel; b.Hover = Theme.PanelLight;
                var t = b.transform;
                UiKit.Border(t, locked ? Theme.Line : Theme.A(Theme.Accent, 0.45f), 2f);
                Txt(t, id, 64, Theme.A(locked ? Theme.Dim : Theme.Accent, 0.55f), TextAnchor.UpperLeft, Corner.TopLeft, 28, 14, 200, 80, true, true);
                string chip = locked ? "LOCKED" : passed ? "PASSED" : status.StartsWith("attempted") ? "IN PROGRESS" : "AVAILABLE";
                Color chipColor = locked ? Theme.Dim : passed ? Theme.Good : Theme.Accent;
                Txt(t, chip, 16, chipColor, TextAnchor.UpperRight, Corner.TopRight, 24, 26, 220, 24, true, true);
                Txt(t, m.Title.ToUpperInvariant(), 34, locked ? Theme.Dim : Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 28, 100, cw - 56, 90, true, true);
                Txt(t, locked ? "Locked until the previous assignment is passed." : Excerpt(m.Briefing, 120), 17, Theme.Dim, TextAnchor.UpperLeft, Corner.TopLeft, 28, 168, cw - 56, 80);
                MissionRecord rec;
                if (camp.Profile.Missions.TryGetValue(id, out rec) && rec.Attempts > 0)
                    Txt(t, "BEST " + rec.BestScore + "   -   " + rec.Attempts + (rec.Attempts == 1 ? " ATTEMPT" : " ATTEMPTS"), 14, Theme.Amber, TextAnchor.LowerLeft, Corner.BottomLeft, 28, 14, 400, 22, true, true);
            }
            Txt(body, "Starting an assignment replaces the current autosave. Replaying a passed mission is practice only: no pay.", 16, Theme.Dim, TextAnchor.UpperLeft, Corner.BottomLeft, 0, 0, 1400, 24);
        }

        // ---------- training lab ----------

        private void BuildLab(Transform parent)
        {
            var s = Session;
            var body = Frame(parent, "TRAINING LAB", "Practice only: no pay, no rank, no certificates");
            Txt(body, s.Lab.Count + " OF " + s.Lab.Total + " LESSONS COMPLETE", 22, Theme.Amber, TextAnchor.MiddleLeft, Corner.TopLeft, 0, 0, 800, 44, true, true);
            BuildDifficultyChips(body, Corner.TopRight, 0, 0);
            var tracks = new[] { LabTrack.Linux, LabTrack.PowerShell, LabTrack.Networking, LabTrack.Python };
            string[] blurb = { "Files, text and permissions", "Cmdlets and pipelines", "Addresses, ports and logs", "Scripting to investigate" };
            for (int c = 0; c < tracks.Length; c++)
            {
                float x = c * 420f;
                var card = Card(body, Corner.TopLeft, x, 64, 400, 560, false);
                Txt(card, tracks[c].ToString().ToUpperInvariant(), 34, Theme.Accent, TextAnchor.UpperLeft, Corner.TopLeft, 24, 22, 350, 44, true, true);
                Txt(card, blurb[c], 17, Theme.Dim, TextAnchor.UpperLeft, Corner.TopLeft, 24, 68, 350, 26);
                float ly = 114f;
                foreach (var lesson in LabCurriculum.All)
                {
                    if (lesson.Track != tracks[c]) continue;
                    bool done = s.Lab.IsDone(lesson.Id);
                    var lid = lesson.Id;
                    var b = Ui.Button(card, "", Corner.TopLeft, 16, ly, 368, 84, ButtonStyle.Secondary, () => StartLesson(lid));
                    var tr = b.transform;
                    Txt(tr, lesson.Title, 20, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 20, 10, 270, 64);
                    Txt(tr, done ? "DONE" : lesson.Steps.Count + " STEPS", 14, done ? Theme.Good : Theme.Dim, TextAnchor.UpperRight, Corner.TopRight, 16, 12, 90, 22, true, true);
                    ly += 94f;
                }
            }
            Txt(body, "Lessons run in a fictional sandbox. Official Academy courses and certificates are on the ZERO//DAY website.", 16, Theme.Dim, TextAnchor.UpperLeft, Corner.BottomLeft, 0, 0, 1400, 24);
        }

        private void StartLesson(string id)
        {
            string err;
            if (Session.StartLab(id, _difficulty == 0 ? Difficulty.Beginner : Difficulty.Advanced, out err)) { _inWorld = true; Hide(); }
            else Toast(err, true);
        }

        // ---------- badges ----------

        private void BuildBadges(Transform parent)
        {
            var s = Session;
            var body = Frame(parent, "BADGES", "Local and unofficial: they are not certificates");
            int earned = 0, total = 0;
            foreach (var b in s.BadgeList()) { total++; if (b.Value) earned++; }
            Txt(body, earned + " OF " + total + " EARNED", 22, Theme.Amber, TextAnchor.MiddleLeft, Corner.TopLeft, 0, 0, 800, 44, true, true);
            var scroll = Ui.Scroll(body, Corner.TopLeft, 0, 56, 1680, 640);
            int i = 0;
            foreach (var kv in s.BadgeList())
            {
                int col = i % 4, row = i / 4;
                float x = col * 420f, y = row * 140f;
                var card = Card(scroll.Content, Corner.TopLeft, x, y, 400, 124, false);
                bool on = kv.Value;
                if (!on) card.GetComponent<Image>().color = Theme.A(Theme.Panel, 0.6f);
                UiKit.Box(card, "Medal", on ? Theme.Amber : Theme.Line, Corner.TopLeft, 20, 22, 56, 56);
                Txt(card, on ? "*" : "-", 40, Theme.Bg0, TextAnchor.MiddleCenter, Corner.TopLeft, 20, 22, 56, 56, true, true);
                Txt(card, kv.Key.Title.ToUpperInvariant(), 20, on ? Theme.Text : Theme.Dim, TextAnchor.UpperLeft, Corner.TopLeft, 94, 18, 290, 30, true, true);
                Txt(card, kv.Key.Description, 15, Theme.Dim, TextAnchor.UpperLeft, Corner.TopLeft, 94, 50, 290, 66);
                i++;
            }
            scroll.SetContentHeight(((i + 3) / 4) * 140f);
        }

        // ---------- settings ----------

        private void BuildSettings(Transform parent)
        {
            var s = Session;
            var body = Frame(parent, "SETTINGS", "Saved automatically");
            var left = Card(body, Corner.TopLeft, 0, 0, 820, 640, false);
            Txt(left, "GAMEPLAY", 28, Theme.Accent, TextAnchor.UpperLeft, Corner.TopLeft, 30, 24, 400, 40, true, true);
            float y = 90f;
            Txt(left, "Mouse sensitivity", 20, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 30, y, 400, 28);
            Ui.Slider(left, Corner.TopLeft, 30, y + 30, 760, 0.1f, 4f, SettingsStore.MouseSensitivity, v => v.ToString("0.0") + "x", v => SettingsStore.MouseSensitivity = v);
            y += 100f;
            Txt(left, "Terminal text size", 20, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 30, y, 400, 28);
            Ui.Slider(left, Corner.TopLeft, 30, y + 30, 760, 12f, 32f, SettingsStore.TerminalFontSize, v => Mathf.RoundToInt(v) + " pt", v => SettingsStore.TerminalFontSize = Mathf.RoundToInt(v));
            y += 100f;
            Ui.Toggle(left, "Invert vertical look", Corner.TopLeft, 30, y, 700, SettingsStore.InvertY, v => SettingsStore.InvertY = v); y += 54f;
            Ui.Toggle(left, "Head bob (off by default)", Corner.TopLeft, 30, y, 700, SettingsStore.HeadBob, v => SettingsStore.HeadBob = v); y += 54f;
            Ui.Toggle(left, "Reduce motion (no idle animation, flicker or menu effects)", Corner.TopLeft, 30, y, 760, SettingsStore.ReduceMotion, v => SettingsStore.ReduceMotion = v);

            var right = Card(body, Corner.TopLeft, 860, 0, 820, 640, false);
            Txt(right, "AUDIO", 28, Theme.Accent, TextAnchor.UpperLeft, Corner.TopLeft, 30, 24, 400, 40, true, true);
            y = 90f;
            Txt(right, "Master volume", 20, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 30, y, 400, 28);
            Ui.Slider(right, Corner.TopLeft, 30, y + 30, 760, 0f, 1f, SettingsStore.MasterVolume, v => Mathf.RoundToInt(v * 100f) + "%", v => { SettingsStore.MasterVolume = v; AudioManager.RefreshVolume(); });
            y += 90f;
            Txt(right, "Music", 20, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 30, y, 400, 28);
            Ui.Slider(right, Corner.TopLeft, 30, y + 30, 760, 0f, 1f, SettingsStore.MusicVolume, v => Mathf.RoundToInt(v * 100f) + "%", v => SettingsStore.MusicVolume = v);
            y += 90f;
            Txt(right, "Character voices", 20, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 30, y, 400, 28);
            Ui.Slider(right, Corner.TopLeft, 30, y + 30, 760, 0f, 1f, SettingsStore.VoiceVolume, v => Mathf.RoundToInt(v * 100f) + "%", v => { SettingsStore.VoiceVolume = v; AudioManager.RefreshVolume(); });
            y += 96f;
            Txt(right, "DATA", 28, Theme.Accent, TextAnchor.UpperLeft, Corner.TopLeft, 30, y, 400, 40, true, true);
            y += 54f;
            if (!s.Online) { Ui.Toggle(right, "DEVELOPER (offline): pretend all Academy certificates are held", Corner.TopLeft, 30, y, 780, s.DevCertificates, v => s.DevCertificates = v); y += 56f; }
            Ui.Button(right, "RESET CAREER AND SAVES...", Corner.TopLeft, 30, y, 420, 56, ButtonStyle.Danger, () =>
                Confirm("ERASE EVERYTHING?", "This erases your rank, pay, trust and mission records on this device. It cannot be undone.", "YES, ERASE", () => { s.ResetCampaign(); Toast("Career reset."); }, true));
        }

        // ---------- credits ----------

        private void BuildCredits(Transform parent)
        {
            var body = Frame(parent, "CREDITS", "");
            var card = Card(body, Corner.TopLeft, 0, 0, 1100, 640);
            Txt(card, "ZERO<color=" + Hex(Theme.Accent) + ">//</color>DAY: GHOST PROTOCOL", 54, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 50, 36, 1000, 70, true, true);
            Txt(card, "A cybersecurity training simulation", 24, Theme.Amber, TextAnchor.UpperLeft, Corner.TopLeft, 52, 104, 1000, 34, true, true);
            Txt(card,
                "Created by the ZERO//DAY team.\nBuilt with Unity and the Unity Input System.\n\n" +
                "Music, sound effects, character voice effects, characters and the city are produced in code for this game. Recorded audio, voice acting and artist-made models can be added later by dropping files into the Resources folders.\n\n" +
                "All people, companies, systems and events are fictional. Exercises run in a closed simulation and never touch your computer.\n\n" +
                "Certificates on the ZERO//DAY Academy website are course-completion records. They are not government-recognised or accredited qualifications.",
                22, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 52, 170, 1000, 440);
        }
    }
}
