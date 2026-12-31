using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ZeroDay.Engine.Presentation;

namespace ZeroDay.Game
{
    public sealed partial class FrontEnd
    {
        // ---------- animated background (always behind the screens) ----------

        private RawImage _grid, _glowA, _glowB;
        private RectTransform _beamA, _beamB;
        private readonly List<RectTransform> _nodes = new List<RectTransform>();
        private readonly List<Image> _nodeImages = new List<Image>();
        private readonly List<float> _nodeSpeed = new List<float>();
        private Text _logoMain, _logoCyan, _logoRed;
        private float _glitchUntil, _nextGlitch = 3f;

        private void BuildBackground()
        {
            var gradient = UiKit.Picture(_bgRoot, "Gradient", UiKit.VerticalGradient(new Color(0.03f, 0.07f, 0.11f, 1f), Theme.Bg0), Color.white, Corner.Stretch, 0, 0, 0, 0);
            _gradientImage = gradient;
            _grid = UiKit.Picture(_bgRoot, "Grid", UiKit.Grid(), Color.white, Corner.Stretch, 0, 0, 0, 0);
            _grid.uvRect = new Rect(0f, 0f, 15f, 8.4375f);
            _glowA = UiKit.Picture(_bgRoot, "GlowCyan", UiKit.Glow(), Theme.A(Theme.Accent, 0.22f), Corner.Center, -300, 120, 1500, 1500);
            _glowB = UiKit.Picture(_bgRoot, "GlowRed", UiKit.Glow(), Theme.A(Theme.Ghost, 0.12f), Corner.Center, 500, -200, 1300, 1300);
            _beamA = UiKit.Box(_bgRoot, "BeamA", Theme.A(Theme.Accent, 0.035f), Corner.Center, -400, 0, 260, 2600).rectTransform;
            _beamB = UiKit.Box(_bgRoot, "BeamB", Theme.A(Theme.Accent, 0.025f), Corner.Center, 300, 0, 120, 2600).rectTransform;
            _beamA.localRotation = Quaternion.Euler(0f, 0f, -24f); _beamB.localRotation = Quaternion.Euler(0f, 0f, -24f);
            for (int i = 0; i < 40; i++)
            {
                float s = 3f + UnityEngine.Random.value * 4f;
                var img = UiKit.Box(_bgRoot, "Node", Theme.A(Theme.Accent, 0.35f), Corner.TopLeft, UnityEngine.Random.value * 1920f, UnityEngine.Random.value * 1080f, s, s);
                _nodes.Add(img.rectTransform); _nodeImages.Add(img); _nodeSpeed.Add(8f + UnityEngine.Random.value * 22f);
            }
        }

        private RawImage _gradientImage;

        private void BuildOverlay()
        {
            UiKit.Picture(_overlay, "Vignette", UiKit.Vignette(new Color(0f, 0f, 0f, 0.85f), 0.45f), Color.white, Corner.Stretch, 0, 0, 0, 0);
            var scan = UiKit.Picture(_overlay, "Scanlines", UiKit.Scanlines(), new Color(1f, 1f, 1f, 0.55f), Corner.Stretch, 0, 0, 0, 0);
            scan.uvRect = new Rect(0f, 0f, 1f, 270f);
        }

        /// <summary>The pause menu dims the live game behind it; the title screen is fully opaque.</summary>
        private void SetBackgroundDim(bool overWorld)
        {
            if (_gradientImage != null) _gradientImage.color = overWorld ? new Color(1f, 1f, 1f, 0.86f) : Color.white;
        }

        private void AnimateBackground()
        {
            if (SettingsStore.ReduceMotion) return;
            float t = Time.unscaledTime;
            _grid.uvRect = new Rect(t * 0.012f, t * 0.006f, 15f, 8.4375f);
            _glowA.rectTransform.anchoredPosition = new Vector2(-300f + Mathf.Sin(t * 0.15f) * 90f, 120f + Mathf.Cos(t * 0.11f) * 60f);
            _glowB.rectTransform.anchoredPosition = new Vector2(500f + Mathf.Cos(t * 0.13f) * 80f, -200f + Mathf.Sin(t * 0.09f) * 70f);
            _beamA.anchoredPosition = new Vector2(-400f + Mathf.Sin(t * 0.07f) * 500f, 0f);
            _beamB.anchoredPosition = new Vector2(300f + Mathf.Sin(t * 0.05f + 2f) * 600f, 0f);
            for (int i = 0; i < _nodes.Count; i++)
            {
                var p = _nodes[i].anchoredPosition;
                p.y += _nodeSpeed[i] * Time.unscaledDeltaTime;               // anchored from the top-left, so +y moves them up
                if (p.y > 0f) p.y = -1080f;
                _nodes[i].anchoredPosition = p;
                float pulse = 0.2f + 0.25f * (0.5f + 0.5f * Mathf.Sin(t * 1.3f + i));
                _nodeImages[i].color = Theme.A(Theme.Accent, pulse);
            }
            // occasional logo glitch: the cyan and red copies jump apart for a moment
            if (_logoMain != null)
            {
                if (t >= _nextGlitch) { _glitchUntil = t + 0.16f; _nextGlitch = t + 4f + UnityEngine.Random.value * 5f; }
                float j = t < _glitchUntil ? 7f : 2f;
                float jx = t < _glitchUntil ? (UnityEngine.Random.value - 0.5f) * 10f : 0f;
                _logoCyan.rectTransform.anchoredPosition = new Vector2(_logoBaseX - j + jx, _logoCyan.rectTransform.anchoredPosition.y);
                _logoRed.rectTransform.anchoredPosition = new Vector2(_logoBaseX + j - jx, _logoRed.rectTransform.anchoredPosition.y);
            }
        }

        private float _logoBaseX;

        /// <summary>The ZERO//DAY logotype with offset cyan and red copies behind it for a chromatic-aberration look.</summary>
        private void BuildLogo(Transform parent, float x, float y, int size, float width)
        {
            string plain = "ZERO//DAY";
            string main = "ZERO<color=" + Hex(Theme.Accent) + ">//</color>DAY";
            _logoBaseX = x;
            _logoRed = Txt(parent, plain, size, Theme.A(Theme.Ghost, 0.55f), TextAnchor.UpperLeft, Corner.TopLeft, x + 2, y, width, size * 1.2f, true, true);
            _logoCyan = Txt(parent, plain, size, Theme.A(Theme.Accent, 0.55f), TextAnchor.UpperLeft, Corner.TopLeft, x - 2, y, width, size * 1.2f, true, true);
            _logoMain = Txt(parent, main, size, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, x, y, width, size * 1.2f, true, true);
        }

        // ---------- boot flow: splash -> notice -> loading -> title ----------

        private float _splashT;
        private CanvasGroup[] _splashCards;
        private const int SplashCards = 2;

        private void BuildSplash(Transform parent)
        {
            _splashT = 0f;
            UiKit.Box(parent, "Black", Color.black, Corner.Stretch, 0, 0, 0, 0);
            _splashCards = new CanvasGroup[SplashCards];

            var c0 = UiKit.Node("Card0", parent); UiKit.Fill(c0); _splashCards[0] = c0.gameObject.AddComponent<CanvasGroup>();
            UiKit.Picture(c0, "Glow", UiKit.Glow(), Theme.A(Theme.Accent, 0.25f), Corner.Center, 0, 20, 900, 900);
            Txt(c0, "ZERO<color=" + Hex(Theme.Accent) + ">//</color>DAY", 150, Theme.Text, TextAnchor.MiddleCenter, Corner.Center, 0, 40, 1400, 190, true, true);
            Txt(c0, "A C A D E M Y", 34, Theme.Amber, TextAnchor.MiddleCenter, Corner.Center, 0, -70, 1000, 50, true, true);
            UiKit.Box(c0, "Line", Theme.A(Theme.Accent, 0.8f), Corner.Center, 0, -115, 420, 3);

            var c1 = UiKit.Node("Card1", parent); UiKit.Fill(c1); _splashCards[1] = c1.gameObject.AddComponent<CanvasGroup>();
            Txt(c1, "FICTIONAL TRAINING SIMULATION", 48, Theme.Amber, TextAnchor.MiddleCenter, Corner.Center, 0, 70, 1500, 70, true, true);
            Txt(c1, "Every person, company and event in this game is fictional.\nEvery exercise runs in a closed simulation on your own device and never touches your computer or any real system.", 26,
                Theme.Dim, TextAnchor.MiddleCenter, Corner.Center, 0, -30, 1100, 120);
            Txt(c1, "PRESS ANY KEY TO SKIP", 16, Theme.A(Theme.Dim, 0.6f), TextAnchor.LowerCenter, Corner.BottomLeft, 0, 40, 1920, 30, true);
            _splashCards[0].alpha = 0f; _splashCards[1].alpha = 0f;
        }

        private bool AnyInput()
        {
            var kb = Keyboard.current;
            return UiInput.Pressed || (kb != null && kb.anyKey.wasPressedThisFrame);
        }

        private void UpdateBoot()
        {
            switch (_model.Current)
            {
                case FrontScreen.Splash:
                    if (_splashCards == null || _splashCards[0] == null) return;
                    _splashT += Time.unscaledDeltaTime;
                    if (AnyInput() && _splashT > 0.25f) _splashT = (Mathf.Floor(_splashT / SplashTimeline.Duration) + 1f) * SplashTimeline.Duration;
                    for (int i = 0; i < SplashCards; i++) _splashCards[i].alpha = SplashTimeline.Alpha(_splashT - i * SplashTimeline.Duration);
                    if (_splashT >= SplashCards * SplashTimeline.Duration && _pendingChange == null)
                    {
                        _splashCards = null;
                        Go(() => _model.Advance(SettingsStore.NoticeAccepted));
                    }
                    break;
                case FrontScreen.Loading:
                    UpdateLoading();
                    break;
            }
        }

        // ---------- first-launch notice ----------

        private void BuildNotice(Transform parent)
        {
            var card = Card(parent, Corner.Center, 0, 0, 1180, 760);
            Txt(card, "BEFORE YOU PLAY", 56, Theme.Accent, TextAnchor.UpperLeft, Corner.TopLeft, 60, 40, 1000, 70, true, true);
            string[] points =
            {
                "<b>It is fiction.</b> NEXUS Security, its people and every incident are invented for the story.",
                "<b>It is a closed simulation.</b> Terminal exercises run inside the game. Nothing you type runs on your computer, and you must never use what you learn against real systems you do not own or have permission to test.",
                "<b>Your account is optional.</b> You can play offline as a guest. Offline promotions stay provisional until a server confirms them.",
                "<b>Certificates are course records.</b> Academy certificates on the ZERO//DAY website show you finished a course. They are not government-recognised or accredited qualifications.",
                "<b>Your sign-in stays private.</b> Your sign-in token is encrypted on this device and never stored as plain text."
            };
            float y = 140f;
            foreach (var p in points)
            {
                UiKit.Box(card, "Dot", Theme.Accent, Corner.TopLeft, 60, y + 11, 10, 10);
                var t = Txt(card, p, 24, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 90, y, 1020, 110);
                y += p.Length > 150 ? 124f : 90f;
            }
            Ui.Button(card, "I UNDERSTAND  -  CONTINUE", Corner.BottomRight, 60, 40, 460, 70, ButtonStyle.Primary, () =>
            {
                SettingsStore.NoticeAccepted = true;
                Go(() => _model.Advance(true));
            });
        }

        // ---------- loading ----------

        private LoadingPlan _plan;
        private bool _loadStarted, _loadDone, _awaitKey;
        private string _loadLabel = "Starting";
        private float _stepFraction, _shownProgress, _tipTimer;
        private int _tipIndex;
        private Image _barFill, _barHead;
        private Text _loadText, _percentText, _tipText, _pressKey;

        private void BuildLoading(Transform parent)
        {
            _loadStarted = false; _loadDone = false; _awaitKey = false; _shownProgress = 0f;
            UiKit.Box(parent, "Dim", new Color(0f, 0f, 0f, 0.55f), Corner.Stretch, 0, 0, 0, 0);
            BuildLogo(parent, 120, 200, 140, 1200);
            Txt(parent, "G H O S T   P R O T O C O L", 36, Theme.Amber, TextAnchor.UpperLeft, Corner.TopLeft, 126, 350, 1200, 50, true, true);

            _loadText = Txt(parent, "", 20, Theme.Dim, TextAnchor.LowerLeft, Corner.BottomLeft, 120, 196, 1200, 30, true, true);
            _percentText = Txt(parent, "0%", 20, Theme.Text, TextAnchor.LowerRight, Corner.BottomRight, 120, 196, 300, 30, true, true);
            UiKit.Box(parent, "BarTrack", Theme.A(Theme.Line, 0.9f), Corner.BottomLeft, 120, 180, 1680, 6);
            _barFill = UiKit.Box(parent, "BarFill", Theme.Accent, Corner.BottomLeft, 120, 180, 0, 6);
            _barHead = UiKit.Box(parent, "BarHead", Color.white, Corner.BottomLeft, 120, 177, 14, 12);
            _tipText = Txt(parent, "", 24, Theme.Text, TextAnchor.UpperLeft, Corner.BottomLeft, 120, 90, 1400, 70);
            Txt(parent, "TIP", 14, Theme.Amber, TextAnchor.LowerLeft, Corner.BottomLeft, 120, 150, 200, 24, true, true);
            _pressKey = Txt(parent, "PRESS ANY KEY TO CONTINUE", 30, Theme.Accent, TextAnchor.MiddleRight, Corner.BottomRight, 120, 90, 700, 50, true, true);
            _pressKey.gameObject.SetActive(false);
            _tipIndex = (int)(Time.unscaledTime * 7f);
            _tipText.text = LoadingTips.Tip(_tipIndex);
            _tipTimer = 0f;
        }

        private void UpdateLoading()
        {
            if (_loadText == null) return;
            if (!_loadStarted)
            {
                _loadStarted = true;
                StartCoroutine(LoadRoutine());
            }
            _tipTimer += Time.unscaledDeltaTime;
            if (_tipTimer > 5f) { _tipTimer = 0f; _tipIndex++; _tipText.text = LoadingTips.Tip(_tipIndex); }

            float target = _plan != null ? _plan.Progress(_stepFraction) : 0f;
            _shownProgress = Mathf.Max(_shownProgress, Mathf.Lerp(_shownProgress, target, Mathf.Clamp01(Time.unscaledDeltaTime * 8f)));
            if (_loadDone) _shownProgress = Mathf.Min(1f, _shownProgress + Time.unscaledDeltaTime * 2f);
            float w = 1680f * Mathf.Clamp01(_shownProgress);
            _barFill.rectTransform.sizeDelta = new Vector2(w, 6f);
            _barHead.rectTransform.anchoredPosition = new Vector2(120f + w - 7f, 177f);
            _percentText.text = Mathf.RoundToInt(_shownProgress * 100f) + "%";
            _loadText.text = _loadDone && _shownProgress >= 1f ? "READY" : _loadLabel.ToUpperInvariant();

            if (_loadDone && _shownProgress >= 0.999f)
            {
                _pressKey.gameObject.SetActive(true);
                _pressKey.color = Theme.A(Theme.Accent, 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4f));
                if (!_awaitKey) { _awaitKey = true; return; }           // skip the frame that finished loading so a stray key does not skip the screen
                if (AnyInput() && _pendingChange == null)
                {
                    AudioManager.Play(Sfx.Ok, 0.6f);
                    bool signedIn = Session.Online;
                    Go(() => { _model.Advance(true, signedIn); AudioManager.PlayMusic(MusicTrack.Menu); });
                }
            }
        }

        private IEnumerator LoadRoutine()
        {
            _plan = new LoadingPlan();
            _plan.Add("Starting NEXUS systems", 0.4f);
            _plan.Add("Audio", 3f);
            _plan.Add("Assignments and career", 0.6f);

            _loadLabel = "Starting NEXUS systems"; _stepFraction = 0f;
            yield return null;
            _plan.CompleteStep(); _stepFraction = 0f;

            var audio = AudioManager.Instance;
            if (audio != null && !audio.Ready)
                yield return StartCoroutine(audio.Prepare((label, f) => { _loadLabel = label; _stepFraction = f; }));
            _plan.CompleteStep(); _stepFraction = 0f;

            _loadLabel = "Reading your career";
            foreach (var id in ZeroDay.Engine.Campaign.CampaignManager.MissionOrder()) { var m = ZeroDay.Engine.Persistence.MissionCatalog.Create(id); if (m != null) _titles[id] = m.Title; }
            yield return null;
            _plan.CompleteStep();
            _loadDone = true;
        }
    }
}
