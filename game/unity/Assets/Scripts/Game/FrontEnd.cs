using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ZeroDay.Engine.Core;
using ZeroDay.Engine.Persistence;
using ZeroDay.Engine.Presentation;

namespace ZeroDay.Game
{
    /// <summary>
    /// The whole front end: splash, first-launch notice, loading, title menu, account screens, assignments, Training Lab, badges, settings, credits and the in-game pause menu.
    /// Everything is drawn from code with uGUI (no imported art), and the flow is decided by the engine's tested FrontEndModel.
    /// Replaces the old IMGUI StartMenu.
    /// </summary>
    public sealed partial class FrontEnd : MonoBehaviour
    {
        public FirstPersonController player;
        public TerminalUI terminalUI;
        public DialogueUI dialogueUI;

        private readonly FrontEndModel _model = new FrontEndModel();
        private Canvas _canvas;
        private RectTransform _bgRoot, _content, _overlay, _toastRoot, _modalRoot;
        private CanvasGroup _contentGroup;
        private bool _visible = true;
        private bool _inWorld;               // true while the menu is the pause menu over the running game
        private float _alpha = 1f;
        private Action _pendingChange;
        private readonly Dictionary<string, string> _titles = new Dictionary<string, string>();
        private int _difficulty;             // 0 Beginner, 1 Advanced
        private readonly List<UiButton> _menu = new List<UiButton>();
        private int _menuIndex = -1;
        private string _pendingToast; private bool _pendingToastError;

        private GameSession Session { get { return GameSession.Instance; } }

        // ---------- lifecycle ----------

        private void Start()
        {
            foreach (var id in ZeroDay.Engine.Campaign.CampaignManager.MissionOrder()) _titles[id] = MissionCatalog.Create(id).Title;
            _canvas = UiKit.MakeCanvas("FrontEndCanvas", 500, transform);
            var root = _canvas.transform;
            _bgRoot = UiKit.Node("Background", root); UiKit.Fill(_bgRoot);
            _content = UiKit.Node("Screen", root); UiKit.Fill(_content);
            _contentGroup = _content.gameObject.AddComponent<CanvasGroup>();
            _toastRoot = UiKit.Node("Toasts", root); UiKit.Fill(_toastRoot);
            _modalRoot = UiKit.Node("Modal", root); UiKit.Fill(_modalRoot);
            _overlay = UiKit.Node("Overlay", root); UiKit.Fill(_overlay);
            BuildBackground();
            BuildOverlay();
            Lock(true);
            EnterScreen();
        }

        private void Lock(bool menuOpen)
        {
            if (player != null) player.SetInputLocked(menuOpen);
            Cursor.lockState = menuOpen ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = menuOpen;
        }

        /// <summary>Opens the pause menu over the running game.</summary>
        private void ShowPause()
        {
            _visible = true; _inWorld = true;
            _canvas.enabled = true;
            UiTextField.Focused = null;
            _model.ResetTo(FrontScreen.Pause);
            Lock(true);
            AudioManager.PlayMusic(MusicTrack.Menu);
            _alpha = 0f;
            Rebuild();
        }

        /// <summary>Closes every menu and returns to the world.</summary>
        private void Hide()
        {
            _visible = false;
            _canvas.enabled = false;
            UiInput.Modal = null;
            UiTextField.Focused = null;
            Lock(false);
            SettingsStore.Save();
            if (Session != null) Session.Save();
            AudioManager.PlayMusic(Session != null && Session.InLab ? MusicTrack.Menu : MusicTrack.Investigation);
        }

        /// <summary>Back to the title screen from the pause menu.</summary>
        private void ToTitle()
        {
            _inWorld = false;
            if (Session != null) Session.Save();
            Go(() => _model.ResetTo(FrontScreen.Title));
        }

        // ---------- navigation ----------

        /// <summary>Runs a model change with a short fade out and in.</summary>
        private void Go(Action change)
        {
            if (SettingsStore.ReduceMotion) { change(); Rebuild(); return; }
            _pendingChange = change;
        }

        private void Push(FrontScreen s) { Go(() => _model.Push(s)); }

        private void BackOne()
        {
            if (!_model.CanGoBack) return;
            AudioManager.Play(Sfx.Click, 0.5f);
            Go(() => _model.Back());
        }

        private void Rebuild()
        {
            UiTextField.Focused = null;
            UiInput.Modal = null;
            _menu.Clear(); _menuIndex = -1;
            for (int i = _content.childCount - 1; i >= 0; i--)
            {
                var child = _content.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            for (int i = _modalRoot.childCount - 1; i >= 0; i--) { var m = _modalRoot.GetChild(i).gameObject; m.SetActive(false); Destroy(m); }
            _alpha = SettingsStore.ReduceMotion ? 1f : 0f;
            _contentGroup.alpha = _alpha;
            EnterScreen();
        }

        private void EnterScreen()
        {
            SetBackgroundDim(_inWorld);
            switch (_model.Current)
            {
                case FrontScreen.Splash: BuildSplash(_content); break;
                case FrontScreen.Notice: BuildNotice(_content); break;
                case FrontScreen.Loading: BuildLoading(_content); break;
                case FrontScreen.Entry: BuildEntry(_content); break;
                case FrontScreen.Title: BuildLobby(_content); break;
                case FrontScreen.Pause: BuildTitle(_content, true); break;
                case FrontScreen.Login: BuildLogin(_content); break;
                case FrontScreen.Register: BuildRegister(_content); break;
                case FrontScreen.Account: BuildAccount(_content); break;
                case FrontScreen.MissionSelect: BuildMissions(_content); break;
                case FrontScreen.Lab: BuildLab(_content); break;
                case FrontScreen.Badges: BuildBadges(_content); break;
                case FrontScreen.Settings: BuildSettings(_content); break;
                case FrontScreen.Credits: BuildCredits(_content); break;
            }
            if (_pendingToast != null) { Toast(_pendingToast, _pendingToastError); _pendingToast = null; }
        }

        // ---------- per-frame ----------

        private void Update()
        {
            var kb = Keyboard.current;
            UiInput.Poll();

            if (!_visible)
            {
                // in the world: Esc opens the pause menu unless the terminal or a conversation was just closed with it
                if (kb != null && kb.escapeKey.wasPressedThisFrame)
                {
                    if (terminalUI != null && (terminalUI.IsOpen || TerminalUI.ClosedFrame == Time.frameCount)) return;
                    if (dialogueUI != null && (dialogueUI.IsOpen || DialogueUI.ClosedFrame == Time.frameCount)) return;
                    ShowPause();
                }
                return;
            }

            // screen fade: out while a change is pending, in afterwards
            if (_pendingChange != null)
            {
                _alpha -= Time.unscaledDeltaTime / 0.12f;
                if (_alpha <= 0f) { var change = _pendingChange; _pendingChange = null; change(); Rebuild(); }
            }
            else if (_alpha < 1f) _alpha = Mathf.Clamp01(_alpha + Time.unscaledDeltaTime / 0.2f);
            _contentGroup.alpha = _alpha;

            AnimateBackground();
            UpdateToasts();
            UpdateBoot();

            if (kb == null || _pendingChange != null) return;
            if (kb.escapeKey.wasPressedThisFrame) OnEscape();
            if (_menu.Count > 0 && UiInput.Modal == null) MenuKeys(kb);
        }

        private void OnEscape()
        {
            if (UiInput.Modal != null) { CloseModal(); return; }
            if (_model.InBoot) return;
            if (_model.CanGoBack) { BackOne(); return; }
            // at a root screen
            var s = Session;
            if (_model.Current == FrontScreen.Pause || (_model.Current == FrontScreen.Title && s != null && s.HasActiveSession)) { Hide(); _inWorld = true; }
        }

        private void MenuKeys(Keyboard kb)
        {
            int dir = 0;
            if (kb.downArrowKey.wasPressedThisFrame) dir = 1;
            if (kb.upArrowKey.wasPressedThisFrame) dir = -1;
            if (dir != 0)
            {
                if (_menuIndex >= 0 && _menuIndex < _menu.Count) _menu[_menuIndex].Selected = false;
                _menuIndex = _menuIndex < 0 ? (dir > 0 ? 0 : _menu.Count - 1) : (_menuIndex + dir + _menu.Count) % _menu.Count;
                _menu[_menuIndex].Selected = true;
                AudioManager.Play(Sfx.Click, 0.2f);
            }
            if ((kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) && _menuIndex >= 0 && _menuIndex < _menu.Count)
                _menu[_menuIndex].Activate();
        }

        // ---------- toasts and modal ----------

        private sealed class ToastItem { public RectTransform Rt; public CanvasGroup Group; public float Until; }
        private readonly List<ToastItem> _toasts = new List<ToastItem>();

        /// <summary>A short message at the top of the screen.</summary>
        public void Toast(string text, bool error = false)
        {
            var rt = UiKit.Node("Toast", _toastRoot);
            UiKit.Place(rt, Corner.TopLeft, 0, 0, 0, 0);
            rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(900f, 72f);
            rt.anchoredPosition = new Vector2(0f, -28f - _toasts.Count * 80f);
            var bg = rt.gameObject.AddComponent<Image>(); bg.color = Theme.A(Theme.Panel, 0.97f); bg.raycastTarget = false;
            UiKit.Box(rt, "Stripe", error ? Theme.Danger : Theme.Accent, Corner.TopLeft, 0, 0, 6, 72);
            var label = UiKit.Label(rt, text, 22, Theme.Text, TextAnchor.MiddleLeft, Corner.Stretch, 0, 0, 0, 0);
            label.rectTransform.offsetMin = new Vector2(26f, 0f); label.rectTransform.offsetMax = new Vector2(-20f, 0f);
            var g = rt.gameObject.AddComponent<CanvasGroup>();
            _toasts.Add(new ToastItem { Rt = rt, Group = g, Until = Time.unscaledTime + 4.2f });
            AudioManager.Play(error ? Sfx.Error : Sfx.Ok, 0.35f);
        }

        private void UpdateToasts()
        {
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                var t = _toasts[i];
                float left = t.Until - Time.unscaledTime;
                t.Group.alpha = Mathf.Clamp01(left / 0.4f);
                if (left <= 0f) { Destroy(t.Rt.gameObject); _toasts.RemoveAt(i); }
            }
        }

        

        /// <summary>A confirmation box over the current screen. Everything behind it stops responding until it is closed.</summary>
        private void Confirm(string title, string body, string confirmLabel, Action onConfirm, bool danger)
        {
            CloseModal();
            var dim = UiKit.Box(_modalRoot, "Dim", new Color(0f, 0f, 0f, 0.7f), Corner.Stretch, 0, 0, 0, 0);
            var card = Card(dim.transform, Corner.Center, 0, 0, 760f, 380f, false);
            UiInput.Modal = card;
            Txt(card, title, 44, danger ? Theme.Danger : Theme.Accent, TextAnchor.UpperLeft, Corner.TopLeft, 40, 32, 680, 60, true, true);
            Txt(card, body, 22, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 40, 110, 680, 140);
            Ui.Button(card, "CANCEL", Corner.BottomLeft, 40, 36, 300, 64, ButtonStyle.Secondary, CloseModal);
            Ui.Button(card, confirmLabel, Corner.BottomRight, 40, 36, 340, 64, danger ? ButtonStyle.Danger : ButtonStyle.Primary, () => { CloseModal(); onConfirm(); });
        }

        private void CloseModal()
        {
            UiInput.Modal = null;
            for (int i = _modalRoot.childCount - 1; i >= 0; i--) { var m = _modalRoot.GetChild(i).gameObject; m.SetActive(false); Destroy(m); }
        }

        // ---------- shared builders ----------

        private static string Hex(Color c)
        {
            return "#" + Mathf.RoundToInt(c.r * 255f).ToString("X2") + Mathf.RoundToInt(c.g * 255f).ToString("X2") + Mathf.RoundToInt(c.b * 255f).ToString("X2");
        }

        private static Text Txt(Transform p, string s, int size, Color c, TextAnchor a, Corner corner, float x, float y, float w, float h, bool display = false, bool bold = false)
        {
            return UiKit.Label(p, s, size, c, a, corner, x, y, w, h, display ? UiFonts.Display : UiFonts.Sans, bold ? FontStyle.Bold : FontStyle.Normal);
        }

        /// <summary>A dark panel with a hairline border, a cyan top edge and optional corner brackets.</summary>
        private static RectTransform Card(Transform parent, Corner corner, float x, float y, float w, float h, bool brackets = true)
        {
            var bg = UiKit.Box(parent, "Card", Theme.Panel, corner, x, y, w, h);
            UiKit.Border(bg.transform, Theme.Line, 2f);
            UiKit.Box(bg.transform, "TopEdge", Theme.Accent, Corner.TopLeft, 0, 0, w, 3f);
            if (brackets) UiKit.Brackets(bg.transform, Theme.A(Theme.Accent, 0.8f), 18f, 3f);
            return bg.rectTransform;
        }

        /// <summary>Header (breadcrumb, big title, subtitle) and a Back button. Returns the body area below the header.</summary>
        private RectTransform Frame(Transform parent, string title, string subtitle)
        {
            Txt(parent, "ZERO//DAY  /  " + title, 18, Theme.A(Theme.Accent, 0.9f), TextAnchor.UpperLeft, Corner.TopLeft, 120, 64, 900, 26, true, true);
            Txt(parent, title, 72, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 120, 90, 1400, 90, true, true);
            UiKit.Box(parent, "Underline", Theme.Accent, Corner.TopLeft, 124, 184, 120, 5);
            if (!string.IsNullOrEmpty(subtitle)) Txt(parent, subtitle, 22, Theme.Dim, TextAnchor.UpperLeft, Corner.TopLeft, 270, 168, 1400, 30);
            Ui.Button(parent, "<  BACK", Corner.BottomLeft, 120, 64, 220, 56, ButtonStyle.Secondary, BackOne);
            Txt(parent, "ESC  BACK", 16, Theme.A(Theme.Dim, 0.8f), TextAnchor.MiddleLeft, Corner.BottomLeft, 360, 64, 300, 56, true);
            var body = UiKit.Node("Body", parent);
            UiKit.Place(body, Corner.TopLeft, 120, 220, 1680, 700);
            return body;
        }

        private void BuildDifficultyChips(Transform parent, Corner corner, float x, float y)
        {
            Txt(parent, "DIFFICULTY", 16, Theme.Dim, TextAnchor.MiddleLeft, corner, x, y, 120, 44, true, true);
            UiButton a = null, b = null;
            Action refresh = () =>
            {
                a.Normal = _difficulty == 0 ? Theme.AccentDark : Theme.PanelLight; b.Normal = _difficulty == 1 ? Theme.AccentDark : Theme.PanelLight;
                a.LabelColor = _difficulty == 0 ? Color.white : Theme.Dim; b.LabelColor = _difficulty == 1 ? Color.white : Theme.Dim;
            };
            a = Ui.Button(parent, "BEGINNER (GUIDED)", corner, x + 130, y, 250, 44, ButtonStyle.Chip, () => { _difficulty = 0; refresh(); });
            b = Ui.Button(parent, "ADVANCED", corner, x + 390, y, 170, 44, ButtonStyle.Chip, () => { _difficulty = 1; refresh(); });
            refresh();
        }
    }
}
