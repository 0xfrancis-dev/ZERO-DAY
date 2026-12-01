using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ZeroDay
{
    /// <summary>Main menu scene: title, navigation, mission selection, settings, credits.</summary>
    public class MainMenuController : MonoBehaviour
    {
        public static MainMenuController Instance { get; private set; }

        /// <summary>Shown on the credits screen. Replace with your own name before publishing.</summary>
        const string DeveloperName = "PROMISE FRANCIS";

        Canvas canvas;
        Button continueButton;
        Text warning;
        Text feed;
        GameObject missionPanel, creditsPanel, settingsPanel;
        float feedTimer;
        readonly List<string> feedLines = new List<string>();

        static readonly string[] FeedTemplates =
        {
            "<color=#00E676>[AUTH]</color> login ok  user=m.chen  src=10.20.4.17",
            "<color=#00E676>[AUTH]</color> login ok  user=t.okafor  src=10.20.4.52",
            "<color=#FFD600>[WARN]</color> 3 failed logins  user=svc-backup  src=10.20.7.9",
            "<color=#00E5FF>[NET ]</color> flow 10.20.2.4 > 10.20.9.12:443  4.1 MB",
            "<color=#00E5FF>[NET ]</color> dns query  intranet.nexus-corp.example",
            "<color=#00E676>[MAIL]</color> delivered 212 messages  spam blocked 31",
            "<color=#FFD600>[WARN]</color> unsigned binary seen on 1 endpoint",
            "<color=#00E676>[SYS ]</color> patch window closed  0 pending",
            "<color=#00E5FF>[NET ]</color> gateway latency 4 ms  OK",
            "<color=#FF3D57>[ALRT]</color> rule SOC-114 matched  severity=HIGH",
            "<color=#00E676>[SYS ]</color> backup job completed  180 GB",
            "<color=#00E5FF>[AUTH]</color> token refresh  svc-reporting"
        };

        void Start()
        {
            Instance = this;
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            var camGo = new GameObject("Menu Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = UiPalette.Navy;
            camGo.AddComponent<AudioListener>();

            UIFactory.EnsureEventSystem();
            Build();
            RefreshMenu();

            if (AudioManager.Instance != null) AudioManager.Instance.PlayMusic(SoundId.MenuAmbience);
            if (GameManager.Instance != null) GameManager.Instance.SetState(GameState.MainMenu);
        }

        void Build()
        {
            canvas = UIFactory.CreateCanvas("Main Menu", 0, transform);
            UIFactory.Panel(canvas.transform, "Background", UiPalette.Navy);

            // decorative live feed on the right
            RectTransform feedRt = UIFactory.Rect("Feed", canvas.transform);
            UIFactory.Anchor(feedRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-70f, 0f), new Vector2(760f, 760f));
            var feedBg = feedRt.gameObject.AddComponent<Image>();
            feedBg.color = new Color(0.02f, 0.05f, 0.09f, 0.9f);
            var feedOl = feedRt.gameObject.AddComponent<Outline>();
            feedOl.effectColor = new Color(UiPalette.Cyan.r, UiPalette.Cyan.g, UiPalette.Cyan.b, 0.4f);
            feedOl.effectDistance = new Vector2(2f, -2f);
            Text feedTitle = UIFactory.Label(feedRt, "NEXUS // LIVE SECURITY FEED", 24, UiPalette.Cyan, TextAnchor.UpperLeft, false, FontStyle.Bold);
            UIFactory.Stretch(feedTitle.rectTransform, 24f, 18f, 24f, 700f);
            feed = UIFactory.Label(feedRt, "", 21, UiPalette.Text, TextAnchor.UpperLeft, true);
            UIFactory.Stretch(feed.rectTransform, 24f, 70f, 24f, 20f);

            // left column
            RectTransform left = UIFactory.Rect("Left", canvas.transform);
            UIFactory.Anchor(left, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(120f, 0f), new Vector2(780f, 960f));
            UIFactory.VLayout(left, 14f);

            Text title = UIFactory.Label(left, "ZERO//DAY", 140, UiPalette.Cyan, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UIFactory.Size(title.gameObject, prefH: 170f);
            var glow = title.gameObject.AddComponent<Outline>();
            glow.effectColor = new Color(0f, 0.9f, 1f, 0.6f);
            glow.effectDistance = new Vector2(3f, -3f);
            var pulse = title.gameObject.AddComponent<UIPulse>();
            pulse.outline = glow;
            pulse.min = 0.2f;
            pulse.max = 0.8f;
            pulse.speed = 1.6f;

            Text sub = UIFactory.Label(left, "CYBERSECURITY OPERATIONS SIMULATION", 30, UiPalette.Text, TextAnchor.MiddleLeft);
            UIFactory.Size(sub.gameObject, prefH: 40f);
            Text tag = UIFactory.Label(left, "NEXUS SOC  //  ANALYST TRAINING PROGRAM", 22, UiPalette.TextDim, TextAnchor.MiddleLeft);
            UIFactory.Size(tag.gameObject, prefH: 36f);
            UIFactory.Divider(left, new Color(UiPalette.Cyan.r, UiPalette.Cyan.g, UiPalette.Cyan.b, 0.5f));
            RectTransform gap = UIFactory.Rect("Gap", left);
            UIFactory.Size(gap.gameObject, prefH: 14f);

            MenuButton(left, "NEW GAME", OnNewGame);
            continueButton = MenuButton(left, "CONTINUE", OnContinue);
            MenuButton(left, "MISSION SELECTION", ShowMissions);
            MenuButton(left, "SETTINGS", ShowSettings);
            MenuButton(left, "CREDITS", ShowCredits);
            MenuButton(left, "EXIT GAME", () => GameManager.Instance.QuitGame(), UiPalette.Red);

            warning = UIFactory.Label(canvas.transform, "", 26, UiPalette.Red, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UIFactory.Anchor(warning.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(120f, 40f), new Vector2(1500f, 50f));

            Text ver = UIFactory.Label(canvas.transform, "v0.2  //  PROTOTYPE BUILD", 20, UiPalette.TextDim, TextAnchor.MiddleRight);
            UIFactory.Anchor(ver.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-70f, 30f), new Vector2(600f, 40f));

            for (int i = 0; i < 6; i++) AddFeedLine();
        }

        static Button MenuButton(Transform parent, string label, UnityEngine.Events.UnityAction action, Color? accent = null)
        {
            Button b = UIFactory.MakeButton(parent, label, action, 30, accent);
            UIFactory.Size(b.gameObject, prefH: 72f, minH: 72f);
            return b;
        }

        public void RefreshMenu()
        {
            MissionManager mm = MissionManager.Instance;
            bool hasData = mm != null && mm.Database != null;
            warning.text = hasData ? "" : "MISSION DATA MISSING: run  ZERO-DAY > Setup Project  in the Unity Editor.";
            continueButton.interactable = hasData && SaveManager.Instance.HasSave;
        }

        void Update()
        {
            feedTimer -= Time.unscaledDeltaTime;
            if (feedTimer <= 0f)
            {
                feedTimer = 0.9f;
                AddFeedLine();
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (settingsPanel != null) { SettingsManager.Instance.Commit(); Destroy(settingsPanel); settingsPanel = null; }
                else if (missionPanel != null) { Destroy(missionPanel); }
                else if (creditsPanel != null) { Destroy(creditsPanel); }
            }
        }

        void AddFeedLine()
        {
            string stamp = System.DateTime.Now.ToString("HH:mm:ss");
            string line = "<color=#788CA5>" + stamp + "</color>  " + FeedTemplates[Random.Range(0, FeedTemplates.Length)];
            feedLines.Add(line);
            if (feedLines.Count > 15) feedLines.RemoveAt(0);
            feed.text = string.Join("\n", feedLines.ToArray());
        }

        // ------------------------------------------------------------ actions

        void OnNewGame()
        {
            if (!GameFlowManager.Instance.NewGame()) warning.text = "COULD NOT START MISSION 1: mission data missing.";
        }

        void OnContinue()
        {
            if (!GameFlowManager.Instance.Continue()) warning.text = "COULD NOT CONTINUE: no saved progress or mission data.";
        }

        void ShowSettings()
        {
            if (settingsPanel != null) return;
            settingsPanel = SettingsPanel.Show(canvas.transform, () => { settingsPanel = null; RefreshMenu(); });
        }

        void ShowCredits()
        {
            if (creditsPanel != null) return;
            Image overlay = UIFactory.Panel(canvas.transform, "CreditsOverlay", new Color(0f, 0f, 0f, 0.85f));
            creditsPanel = overlay.gameObject;
            RectTransform card = UIFactory.CenteredCard(overlay.transform, new Vector2(1200f, 780f), "CREDITS");

            Text t = UIFactory.Label(card,
                "<b>ZERO//DAY</b>\nFirst-person cybersecurity operations simulation.\n\n" +
                "Design and development:  " + DeveloperName + "\n" +
                "Engine:  Unity 2021.3 LTS  //  Language:  C#\n\n" +
                "Every company, account, device, IP address and domain in this game is fictional. " +
                "IP addresses come from reserved documentation ranges and domains use the reserved .example TLD. " +
                "The simulation never touches a real network.\n\n" +
                "Audio in this build is synthesised placeholder sound.", 26, UiPalette.Text);
            UIFactory.Size(t.gameObject, flexH: 1f);

            GameObject go = creditsPanel;
            Button close = UIFactory.MakeButton(card, "CLOSE", () => Destroy(go), 26);
            UIFactory.Size(close.gameObject, prefH: 64f);
        }

        void ShowMissions()
        {
            if (missionPanel != null) return;
            MissionManager mm = MissionManager.Instance;
            if (mm.Database == null) { warning.text = "MISSION DATA MISSING."; return; }

            Image overlay = UIFactory.Panel(canvas.transform, "MissionOverlay", new Color(0f, 0f, 0f, 0.85f));
            missionPanel = overlay.gameObject;
            RectTransform card = UIFactory.CenteredCard(overlay.transform, new Vector2(1400f, 900f), "MISSION SELECTION");

            foreach (MissionData m in mm.Database.missions)
            {
                if (m == null) continue;
                MissionData mission = m;
                bool unlocked = mm.IsUnlocked(m.missionId);
                MissionRecord rec = SaveManager.Instance.GetRecord(m.missionId);
                bool completed = rec != null && rec.completed;

                RectTransform row = UIFactory.Rect("Mission " + m.missionId, card);
                var img = row.gameObject.AddComponent<Image>();
                img.color = new Color(0.05f, 0.09f, 0.14f, 1f);
                var ol = row.gameObject.AddComponent<Outline>();
                ol.effectColor = new Color(UiPalette.Cyan.r, UiPalette.Cyan.g, UiPalette.Cyan.b, unlocked ? 0.5f : 0.15f);
                ol.effectDistance = new Vector2(2f, -2f);
                UIFactory.HLayout(row, 16f, new RectOffset(20, 20, 8, 8));
                UIFactory.Size(row.gameObject, prefH: 104f);

                string name = m.missionId.ToString("00") + "   " + m.title.ToUpperInvariant() + "\n<size=20>" + m.subtitle + "</size>";
                Text info = UIFactory.Label(row, name, 30, unlocked ? UiPalette.Text : UiPalette.TextDim, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                UIFactory.Size(info.gameObject, flexW: 1f);

                string status = !unlocked ? "LOCKED" : (completed ? "COMPLETED" : "AVAILABLE");
                Color statusColor = !unlocked ? UiPalette.TextDim : (completed ? UiPalette.Green : UiPalette.Cyan);
                Text st = UIFactory.Label(row, status, 24, statusColor, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UIFactory.Size(st.gameObject, prefW: 190f, flexW: 0f);

                string score = rec != null && rec.attempts > 0 ? "BEST " + rec.bestScore + "\n<size=20>" + rec.bestRating.Label() + "</size>" : "NO SCORE";
                Text sc = UIFactory.Label(row, score, 26, UiPalette.Text, TextAnchor.MiddleCenter);
                UIFactory.Size(sc.gameObject, prefW: 240f, flexW: 0f);

                Button play = UIFactory.MakeButton(row, completed ? "REPLAY" : "PLAY", () => GameFlowManager.Instance.StartMission(mission.missionId), 26);
                play.interactable = unlocked;
                UIFactory.Size(play.gameObject, prefW: 170f, flexW: 0f);
            }

            RectTransform gap = UIFactory.Rect("Gap", card);
            UIFactory.Size(gap.gameObject, flexH: 1f);
            GameObject go = missionPanel;
            Button close = UIFactory.MakeButton(card, "CLOSE", () => Destroy(go), 26);
            UIFactory.Size(close.gameObject, prefH: 64f);
        }
    }
}
