using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ZeroDay.Engine.Campaign;
using ZeroDay.Engine.Core;
using ZeroDay.Engine.Persistence;
using ZeroDay.Engine.Training;

namespace ZeroDay.Game
{
    /// <summary>Prototype start/pause menu drawn with IMGUI (no assets needed). Esc opens it when you are not seated or talking.</summary>
    public class StartMenu : MonoBehaviour
    {
        public FirstPersonController player;
        public TerminalUI terminalUI;
        public DialogueUI dialogueUI;

        private bool _open = true;
        private int _difficulty;           // 0 = Beginner, 1 = Advanced
        private string _message = "";
        private bool _confirmReset;
        private bool _showBadges;
        private Vector2 _scroll;
        private string _url = "", _email = "", _password = "";
        private bool _urlLoaded;
        private readonly Dictionary<string, string> _titles = new Dictionary<string, string>();

        private void Start()
        {
            foreach (var id in CampaignManager.MissionOrder()) _titles[id] = MissionCatalog.Create(id).Title;
            Show();
        }

        private void Show()
        {
            _open = true;
            _confirmReset = false;
            if (player != null) player.SetInputLocked(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Hide()
        {
            _open = false;
            if (player != null) player.SetInputLocked(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            SettingsStore.Save();
            if (GameSession.Instance != null) GameSession.Instance.Save();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
            var session = GameSession.Instance;
            if (_open) { if (session != null && session.HasActiveSession) Hide(); return; }
            if (terminalUI != null && (terminalUI.IsOpen || TerminalUI.ClosedFrame == Time.frameCount)) return;
            if (dialogueUI != null && (dialogueUI.IsOpen || DialogueUI.ClosedFrame == Time.frameCount)) return;
            Show();
        }

        private void OnGUI()
        {
            if (!_open) return;
            var session = GameSession.Instance;
            if (session == null) return;
            GUI.skin.label.richText = true;
            float s = Mathf.Max(1f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
            float w = Screen.width / s, h = Screen.height / s;

            GUI.color = new Color(0.02f, 0.04f, 0.08f, 0.94f);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;

            var camp = session.Campaign;
            if (!_urlLoaded) { _url = session.Backend.BaseUrl; _urlLoaded = true; }
            GUILayout.BeginArea(new Rect(w / 2f - 250f, 24f, 500f, h - 40f));
            _scroll = GUILayout.BeginScrollView(_scroll);
            GUILayout.Label("<size=28><b>ZERO//DAY: GHOST PROTOCOL</b></size>");
            GUILayout.Label("LEARN. INVESTIGATE. DEFEND. ADVANCE.");
            GUILayout.Space(6f);
            GUILayout.Label("<color=#FBBF24>" + camp.HudSummary() + "</color>");
            if (camp.Profile.EndingId != null)
                GUILayout.Label("<color=#67E8F9>Campaign outcome: " + ZeroDay.Engine.Narrative.Endings.Title(camp.Profile.EndingId) + "</color>");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Your name", GUILayout.Width(150f));
            string name = GUILayout.TextField(camp.Profile.Story.PlayerName, 20);
            GUILayout.EndHorizontal();
            name = name.Replace("<", "").Replace(">", "").Trim();
            if (name.Length > 0) { camp.Profile.Story.PlayerName = name; camp.Profile.PlayerName = name; }

            GUILayout.Space(8f);
            if (session.HasActiveSession && GUILayout.Button("Resume", GUILayout.Height(30f))) Hide();
            if (session.HasSave && GUILayout.Button("Continue last autosave", GUILayout.Height(30f)))
            {
                string err;
                if (session.Continue(out err)) { _message = ""; Hide(); } else _message = err;
            }

            GUILayout.Space(6f);
            GUILayout.Label("Assignments (pass one to unlock the next):");
            _difficulty = GUILayout.Toolbar(_difficulty, new[] { "Beginner (guided)", "Advanced" }, GUILayout.Height(26f));
            foreach (var id in CampaignManager.MissionOrder())
            {
                string status = camp.StatusOf(id);
                GUI.enabled = status != "locked" && !session.Busy;
                string title = _titles.ContainsKey(id) ? _titles[id] : id;
                if (GUILayout.Button(id + " - " + title + "    [" + status + "]", GUILayout.Height(28f)))
                {
                    _message = session.Online ? "Contacting the server..." : "";
                    session.NewGame(id, _difficulty == 0 ? Difficulty.Beginner : Difficulty.Advanced, (ok, error) =>
                    {
                        if (ok) { _message = ""; Hide(); } else _message = error;
                    });
                }
                GUI.enabled = true;
            }
            GUILayout.Label("<size=11>Starting an assignment replaces the current autosave. Replaying a passed mission is practice only: no pay.</size>");

            GUILayout.Space(8f);
            GUILayout.Label("Training Lab (practice, no pay or rank)   " + session.Lab.Count + "/" + session.Lab.Total + " done");
            foreach (var lesson in LabCurriculum.All)
            {
                GUI.enabled = !session.Busy;
                string label = (session.Lab.IsDone(lesson.Id) ? "[done] " : "") + lesson.Title;
                if (GUILayout.Button(label, GUILayout.Height(24f)))
                {
                    string err;
                    if (session.StartLab(lesson.Id, _difficulty == 0 ? Difficulty.Beginner : Difficulty.Advanced, out err)) { _message = ""; Hide(); } else _message = err;
                }
                GUI.enabled = true;
            }
            GUILayout.Label("<size=11>Lessons are a fictional sandbox. Official Academy courses and certificates are on the ZERO//DAY website.</size>");

            GUILayout.Space(8f);
            GUILayout.Label("Badges (local, unofficial)");
            int earnedCount = 0, totalCount = 0;
            foreach (var b in session.BadgeList()) { totalCount++; if (b.Value) earnedCount++; }
            GUILayout.Label(earnedCount + " of " + totalCount + " earned");
            _showBadges = GUILayout.Toggle(_showBadges, "Show all badges");
            if (_showBadges)
                foreach (var b in session.BadgeList())
                    GUILayout.Label((b.Value ? "<color=#FBBF24>[*] " : "<color=#6B7280>[ ] ") + b.Key.Title + " - " + b.Key.Description + "</color>");

            GUILayout.Space(8f);
            GUILayout.Label("Settings");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Mouse sensitivity", GUILayout.Width(150f));
            SettingsStore.MouseSensitivity = GUILayout.HorizontalSlider(SettingsStore.MouseSensitivity, 0.1f, 4f);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Terminal text size " + SettingsStore.TerminalFontSize, GUILayout.Width(150f));
            SettingsStore.TerminalFontSize = Mathf.RoundToInt(GUILayout.HorizontalSlider(SettingsStore.TerminalFontSize, 12f, 32f));
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Volume " + Mathf.RoundToInt(SettingsStore.MasterVolume * 100f) + "%", GUILayout.Width(150f));
            float vol = GUILayout.HorizontalSlider(SettingsStore.MasterVolume, 0f, 1f);
            if (vol != SettingsStore.MasterVolume) { SettingsStore.MasterVolume = vol; AudioManager.RefreshVolume(); }
            GUILayout.EndHorizontal();
            SettingsStore.ReduceMotion = GUILayout.Toggle(SettingsStore.ReduceMotion, "Reduce motion (no idle animation or screen flicker)");
            SettingsStore.InvertY = GUILayout.Toggle(SettingsStore.InvertY, "Invert vertical look");
            SettingsStore.HeadBob = GUILayout.Toggle(SettingsStore.HeadBob, "Head bob (off by default)");
            if (!session.Online)
                session.DevCertificates = GUILayout.Toggle(session.DevCertificates, "DEVELOPER (offline only): pretend all Academy certificates are held");

            GUILayout.Space(8f);
            GUILayout.Label("Account (optional: makes your progress official)");
            if (session.Online)
            {
                GUILayout.Label("<color=#4ADE80>Signed in as " + (session.AccountName == "" ? "..." : session.AccountName) + ". Scores, pay and promotions are verified by the server.</color>");
                if (GUILayout.Button("Sign out", GUILayout.Height(24f))) session.Logout();
                GUI.enabled = !session.Busy;
                if (GUILayout.Button("Sync cloud save", GUILayout.Height(24f))) session.SyncCloud(msg => _message = msg);
                if (session.HasCloudConflict)
                {
                    GUILayout.Label("<color=#FBBF24>Your PC and the cloud both changed. Pick one; the other is replaced.</color>");
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Keep this PC's save", GUILayout.Height(24f))) session.ResolveCloudConflict(true, msg => _message = msg);
                    if (GUILayout.Button("Use the cloud save", GUILayout.Height(24f))) session.ResolveCloudConflict(false, msg => _message = msg);
                    GUILayout.EndHorizontal();
                }
                GUI.enabled = true;
            }
            else
            {
                GUILayout.BeginHorizontal(); GUILayout.Label("Server", GUILayout.Width(150f)); _url = GUILayout.TextField(_url, 200); GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal(); GUILayout.Label("Email", GUILayout.Width(150f)); _email = GUILayout.TextField(_email, 190); GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal(); GUILayout.Label("Password", GUILayout.Width(150f)); _password = GUILayout.PasswordField(_password, '*', 200); GUILayout.EndHorizontal();
                GUI.enabled = !session.Busy;
                if (GUILayout.Button("Sign in", GUILayout.Height(24f)))
                {
                    _message = "Signing in...";
                    session.Login(_url.Trim(), _email.Trim(), _password, (ok, error) => { _message = ok ? "" : error; if (ok) _password = ""; });
                }
                GUI.enabled = true;
                GUILayout.Label("<size=11>Offline play works without an account, but its promotions stay provisional.</size>");
            }

            GUILayout.Space(6f);
            if (!_confirmReset)
            {
                if (GUILayout.Button("Reset career and saves...", GUILayout.Height(24f))) _confirmReset = true;
            }
            else
            {
                GUILayout.Label("<color=#F87171>This erases your rank, pay, trust and mission records. Sure?</color>");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Yes, erase everything", GUILayout.Height(24f))) { session.ResetCampaign(); _confirmReset = false; _message = "Career reset."; }
                if (GUILayout.Button("Cancel", GUILayout.Height(24f))) _confirmReset = false;
                GUILayout.EndHorizontal();
            }

            if (_message != "") GUILayout.Label("<color=#F87171>" + _message + "</color>");
            GUILayout.Space(6f);
            if (GUILayout.Button("Quit", GUILayout.Height(26f))) Application.Quit();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
