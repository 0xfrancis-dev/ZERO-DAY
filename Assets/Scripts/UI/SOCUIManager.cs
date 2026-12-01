using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ZeroDay
{
    /// <summary>
    /// Owns the SOC HUD, the full-screen terminal (chrome + views + event log), toasts and the pause menu.
    /// Exactly one terminal view is active at a time, so panels can never overlap.
    /// </summary>
    public class SOCUIManager : MonoBehaviour
    {
        public static SOCUIManager Instance { get; private set; }

        const float LogWidth = 520f;

        PlayerController player;
        PlayerInteraction interaction;
        Canvas canvas;
        RectTransform terminalRoot;
        RectTransform contentArea;
        RectTransform logPanelRoot;
        Text clockText;
        Button logButton;
        EventLogPanel logPanel;
        bool logVisible = true;

        readonly Dictionary<string, TerminalView> views = new Dictionary<string, TerminalView>();
        TerminalView current;

        Text promptText;
        Image crosshair;
        RectTransform toastRoot;
        Text toastText;
        float toastTimer;

        GameObject pauseRoot;
        GameObject settingsGo;

        public Transform CanvasTransform { get { return canvas.transform; } }
        public bool IsTerminalOpen { get { return terminalRoot != null && terminalRoot.gameObject.activeSelf; } }
        public bool IsPaused { get { return pauseRoot != null && pauseRoot.activeSelf; } }

        // ------------------------------------------------------------ setup

        public void Initialize(PlayerController playerController, PlayerInteraction playerInteraction)
        {
            Instance = this;
            player = playerController;
            interaction = playerInteraction;

            UIFactory.EnsureEventSystem();
            canvas = UIFactory.CreateCanvas("SOC UI", 10, transform);

            BuildCrosshairAndPrompt();
            BuildTerminal();
            BuildToast();
            BuildPauseMenu();

            interaction.PromptChanged += SetPrompt;
            GameEvents.AlertRaised += OnAlertRaised;
            GameEvents.MissionCompleted += OnMissionCompleted;
            GameEvents.LogEntryAdded += OnLogChanged;
            GameEvents.LogCleared += OnLogCleared;
            GameEvents.DashboardChanged += OnStateChanged;
            GameEvents.PhaseChanged += OnPhaseChanged;
            GameEvents.EvidenceReviewed += OnEvidenceChanged;
            GameEvents.EvidenceFlagged += OnEvidenceFlagged;
            GameEvents.AnalysisCompleted += OnAnalysisChanged;

            terminalRoot.gameObject.SetActive(false);
            pauseRoot.SetActive(false);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (interaction != null) interaction.PromptChanged -= SetPrompt;
            GameEvents.AlertRaised -= OnAlertRaised;
            GameEvents.MissionCompleted -= OnMissionCompleted;
            GameEvents.LogEntryAdded -= OnLogChanged;
            GameEvents.LogCleared -= OnLogCleared;
            GameEvents.DashboardChanged -= OnStateChanged;
            GameEvents.PhaseChanged -= OnPhaseChanged;
            GameEvents.EvidenceReviewed -= OnEvidenceChanged;
            GameEvents.EvidenceFlagged -= OnEvidenceFlagged;
            GameEvents.AnalysisCompleted -= OnAnalysisChanged;
        }

        void BuildCrosshairAndPrompt()
        {
            RectTransform dot = UIFactory.Rect("Crosshair", canvas.transform);
            UIFactory.Anchor(dot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f));
            crosshair = dot.gameObject.AddComponent<Image>();
            crosshair.color = new Color(UiPalette.Cyan.r, UiPalette.Cyan.g, UiPalette.Cyan.b, 0.8f);
            crosshair.raycastTarget = false;

            promptText = UIFactory.Label(canvas.transform, "", 32, UiPalette.Cyan, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Anchor(promptText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1000f, 60f));
            var ol = promptText.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0f, 0f, 0f, 0.9f);
            ol.effectDistance = new Vector2(2f, -2f);
        }

        void BuildToast()
        {
            toastRoot = UIFactory.Rect("Toast", canvas.transform);
            UIFactory.Anchor(toastRoot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1000f, 70f));
            var img = toastRoot.gameObject.AddComponent<Image>();
            img.color = new Color(0.02f, 0.06f, 0.1f, 0.95f);
            img.raycastTarget = false;
            var ol = toastRoot.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(UiPalette.Cyan.r, UiPalette.Cyan.g, UiPalette.Cyan.b, 0.7f);
            ol.effectDistance = new Vector2(2f, -2f);
            toastText = UIFactory.Label(toastRoot, "", 26, UiPalette.Text, TextAnchor.MiddleCenter);
            UIFactory.Stretch(toastText.rectTransform, 16f, 6f, 16f, 6f);
            toastRoot.gameObject.SetActive(false);
        }

        void BuildTerminal()
        {
            terminalRoot = UIFactory.Rect("Terminal", canvas.transform);
            UIFactory.Stretch(terminalRoot);
            var bg = terminalRoot.gameObject.AddComponent<Image>();
            bg.color = new Color(0.025f, 0.04f, 0.07f, 0.98f);

            // top bar
            RectTransform bar = UIFactory.Rect("Top Bar", terminalRoot);
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.sizeDelta = new Vector2(0f, 80f);
            bar.anchoredPosition = Vector2.zero;
            bar.gameObject.AddComponent<Image>().color = UiPalette.Panel;

            Text title = UIFactory.Label(bar, "NEXUS // SECURITY OPERATIONS CENTER", 34, UiPalette.Cyan, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UIFactory.Stretch(title.rectTransform, 28f, 0f, 980f, 0f);

            RectTransform right = UIFactory.Rect("Bar Right", bar);
            UIFactory.Anchor(right, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(920f, 56f));
            HorizontalLayoutGroup h = UIFactory.HLayout(right, 14f);
            h.childForceExpandWidth = false;
            clockText = UIFactory.Label(right, "00:00:00", 32, UiPalette.Text, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UIFactory.Size(clockText.gameObject, prefW: 190f, flexW: 0f);
            logButton = UIFactory.MakeButton(right, "EVENT LOG [L]", ToggleLog, 22);
            UIFactory.Size(logButton.gameObject, prefW: 260f, flexW: 0f);
            Button close = UIFactory.MakeButton(right, "CLOSE TERMINAL [ESC]", CloseTerminal, 22, UiPalette.Yellow);
            UIFactory.Size(close.gameObject, prefW: 390f, flexW: 0f);

            // content + log
            contentArea = UIFactory.Rect("Content", terminalRoot);
            contentArea.anchorMin = Vector2.zero;
            contentArea.anchorMax = Vector2.one;

            logPanelRoot = UIFactory.Rect("Log Dock", terminalRoot);
            logPanelRoot.anchorMin = new Vector2(1f, 0f);
            logPanelRoot.anchorMax = new Vector2(1f, 1f);
            logPanelRoot.offsetMin = new Vector2(-24f - LogWidth, 24f);
            logPanelRoot.offsetMax = new Vector2(-24f, -96f);
            logPanel = new EventLogPanel();
            RectTransform logCard = logPanel.Build(logPanelRoot);
            UIFactory.Stretch(logCard);
            ApplyLogLayout();

            // views
            AddView(new BriefingView());
            AddView(new DashboardView());
            AddView(new InvestigationView());
            AddView(new EvidenceView());
            AddView(new AnalysisView());
            AddView(new DecisionView());
            AddView(new CompletionView());
            AddView(new ReportView());
        }

        void AddView(TerminalView v)
        {
            v.Create(this, contentArea);
            views[v.Id] = v;
        }

        void BuildPauseMenu()
        {
            Image overlay = UIFactory.Panel(canvas.transform, "Pause", new Color(0f, 0f, 0f, 0.82f));
            pauseRoot = overlay.gameObject;
            RectTransform card = UIFactory.CenteredCard(overlay.transform, new Vector2(760f, 560f), "PAUSED");
            UIFactory.MakeButton(card, "RESUME", Resume, 28);
            UIFactory.MakeButton(card, "SETTINGS", OpenSettings, 28);
            UIFactory.MakeButton(card, "RETURN TO MAIN MENU", () =>
            {
                UIFactory.ConfirmModal(canvas.transform, "RETURN TO MAIN MENU",
                    "Leave this mission? Progress on the current incident will be lost. Completed missions stay saved.",
                    "LEAVE", "STAY", () => { Time.timeScale = 1f; GameFlowManager.Instance.ReturnToMenu(); });
            }, 28, UiPalette.Red);
        }

        // ------------------------------------------------------------ per-frame

        void Update()
        {
            if (IsTerminalOpen)
            {
                clockText.text = SimClock.NowString;
                if (Input.GetKeyDown(KeyCode.L) && !IsPaused) ToggleLog();
            }

            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                if (toastTimer <= 0f) toastRoot.gameObject.SetActive(false);
            }
        }

        // ------------------------------------------------------------ terminal control

        public void OpenTerminal()
        {
            if (IsTerminalOpen || IsPaused) return;
            terminalRoot.gameObject.SetActive(true);
            player.SetInputEnabled(false);
            SetHud(false);
            logPanel.Refresh();
            Navigate(current != null ? current.Id : DefaultViewId());
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.PanelOpen);
        }

        public void CloseTerminal()
        {
            if (!IsTerminalOpen) return;
            terminalRoot.gameObject.SetActive(false);
            if (!IsPaused) player.SetInputEnabled(true);
            SetHud(true);
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.PanelClose);
        }

        /// <summary>Called by the scene controller after the mission starts: opens the terminal on the briefing.</summary>
        public void ShowBriefing()
        {
            if (current != null) current.Hide();
            current = null;
            terminalRoot.gameObject.SetActive(false);
            OpenTerminal();
            Navigate("briefing");
        }

        string DefaultViewId()
        {
            MissionManager mm = MissionManager.Instance;
            switch (mm.Phase)
            {
                case MissionPhase.None:
                case MissionPhase.Briefing: return "briefing";
                case MissionPhase.Reported: return "completion";
                default: return "dashboard";
            }
        }

        public void Navigate(string viewId)
        {
            TerminalView next;
            if (!views.TryGetValue(viewId, out next)) return;
            if (current != null && current != next) current.Hide();
            current = next;
            current.Show();
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.TerminalBlip, 0.8f);
        }

        public void RefreshCurrent()
        {
            if (current != null && current.Root.gameObject.activeInHierarchy) current.Refresh();
        }

        public void ToggleLog()
        {
            logVisible = !logVisible;
            ApplyLogLayout();
            if (AudioManager.Instance != null) AudioManager.Instance.Play(logVisible ? SoundId.PanelOpen : SoundId.PanelClose, 0.7f);
        }

        void ApplyLogLayout()
        {
            logPanelRoot.gameObject.SetActive(logVisible);
            float right = logVisible ? 24f + LogWidth + 16f : 24f;
            contentArea.offsetMin = new Vector2(24f, 24f);
            contentArea.offsetMax = new Vector2(-right, -96f);
            if (logButton != null) UIFactory.SetButtonLabel(logButton, logVisible ? "HIDE LOG [L]" : "EVENT LOG [L]");
        }

        void SetHud(bool visible)
        {
            crosshair.gameObject.SetActive(visible);
            promptText.gameObject.SetActive(visible);
        }

        // ------------------------------------------------------------ pause / escape

        public void HandleEscape()
        {
            if (settingsGo != null) { CloseSettings(); return; }
            if (IsPaused) { Resume(); return; }
            if (IsTerminalOpen) { CloseTerminal(); return; }
            Pause();
        }

        void Pause()
        {
            pauseRoot.SetActive(true);
            pauseRoot.transform.SetAsLastSibling();
            Time.timeScale = 0f;
            player.SetInputEnabled(false);
            SetHud(false);
        }

        void Resume()
        {
            pauseRoot.SetActive(false);
            Time.timeScale = 1f;
            if (!IsTerminalOpen) { player.SetInputEnabled(true); SetHud(true); }
        }

        void OpenSettings()
        {
            if (settingsGo != null) return;
            settingsGo = SettingsPanel.Show(canvas.transform, () => settingsGo = null);
        }

        void CloseSettings()
        {
            SettingsManager.Instance.Commit();
            Destroy(settingsGo);
            settingsGo = null;
        }

        // ------------------------------------------------------------ HUD

        void SetPrompt(string prompt)
        {
            promptText.text = prompt ?? "";
        }

        public void Toast(string message, float seconds = 3.5f)
        {
            toastText.text = message;
            toastRoot.gameObject.SetActive(true);
            toastRoot.SetAsLastSibling();
            toastTimer = seconds;
        }

        // ------------------------------------------------------------ event reactions

        void OnAlertRaised(MissionData m)
        {
            Toast("NEW SECURITY ALERT: " + m.alertTitle.ToUpperInvariant(), 4f);
            if (IsTerminalOpen) Navigate("dashboard");
        }

        void OnMissionCompleted(MissionResult r)
        {
            if (r.unlockedMissionId > 0) Toast("MISSION " + r.unlockedMissionId.ToString("00") + " UNLOCKED", 4f);
            if (IsTerminalOpen) Navigate("completion");
        }

        void OnLogChanged(LogEntry e) { if (logPanel != null) logPanel.Refresh(); }
        void OnLogCleared() { if (logPanel != null) logPanel.Refresh(); }
        void OnStateChanged(DashboardState d) { RefreshCurrent(); }
        void OnPhaseChanged(MissionPhase p) { RefreshCurrent(); }
        void OnEvidenceChanged(EvidenceData e) { RefreshCurrent(); }
        void OnEvidenceFlagged(EvidenceData e, EvidenceFlag f) { RefreshCurrent(); }
        void OnAnalysisChanged(ThreatAnalysisResult r) { RefreshCurrent(); }
    }
}
