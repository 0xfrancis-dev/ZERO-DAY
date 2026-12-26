using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using ZeroDay.Engine.Presentation;

namespace ZeroDay.Game
{
    public enum ButtonStyle { Primary, Secondary, Menu, Danger, Link, Chip }

    /// <summary>Clickable button with hover slide, accent bar and press feedback. Hit-testing is done here from the mouse position, so no EventSystem is needed.</summary>
    public sealed class UiButton : MonoBehaviour
    {
        public Action OnClick;
        public Action OnBlockedClick;           // clicked while not Interactable (used for "coming soon" buttons)
        public bool Interactable = true;
        public bool Selected;                   // keyboard focus counts as hover
        public Image Bg, Accent;
        public Text Label, Right;
        public RectTransform Clip;
        public Color Normal, Hover, Down, LabelColor, LabelHover;
        public float Slide, AccentMin, AccentMax;

        private RectTransform _rt, _labelRt;
        private float _t, _labelX;
        private bool _hover, _down, _started;

        private void Start()
        {
            _rt = (RectTransform)transform;
            _labelRt = Label != null ? Label.rectTransform : null;
            if (_labelRt != null) _labelX = _labelRt.anchoredPosition.x;
            _started = true;
        }

        public void Activate()
        {
            if (!Interactable) { if (OnBlockedClick != null) OnBlockedClick(); return; }
            AudioManager.Play(ZeroDay.Engine.Presentation.Sfx.Click, 0.7f);
            if (OnClick != null) OnClick();
        }

        private void Update()
        {
            if (!_started) return;
            UiInput.Poll();
            bool inside = UiInput.Over(_rt, Clip);
            if (inside && !_hover && Interactable) AudioManager.Play(ZeroDay.Engine.Presentation.Sfx.Click, 0.12f);
            _hover = inside;
            if (inside && UiInput.Pressed) _down = true;
            if (UiInput.Released)
            {
                bool fire = _down && inside;
                _down = false;
                if (fire) Activate();
            }
            float target = (_hover || Selected) && Interactable ? 1f : 0f;
            _t = Mathf.Lerp(_t, target, Mathf.Clamp01(Time.unscaledDeltaTime * 14f));
            if (Bg != null) Bg.color = _down && Interactable ? Down : Color.Lerp(Normal, Hover, _t);
            if (Accent != null) { var s = Accent.rectTransform.sizeDelta; Accent.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(AccentMin, AccentMax, _t), s.y); }
            if (Label != null)
            {
                Label.color = Interactable ? Color.Lerp(LabelColor, LabelHover, _t) : Theme.A(Theme.Dim, 0.6f);
                if (_labelRt != null && !SettingsStore.ReduceMotion) _labelRt.anchoredPosition = new Vector2(_labelX + Slide * _t, _labelRt.anchoredPosition.y);
            }
        }
    }

    /// <summary>On/off switch with a label.</summary>
    public sealed class UiToggle : MonoBehaviour
    {
        public Action<bool> OnChanged;
        public Image Box, Check;
        public bool IsOn;
        private RectTransform _rt;

        private void Start() { _rt = (RectTransform)transform; Refresh(); }
        public void Set(bool on) { IsOn = on; Refresh(); }
        private void Refresh() { if (Check != null) Check.color = IsOn ? Theme.Accent : Theme.A(Theme.Accent, 0f); }

        private void Update()
        {
            if (_rt == null) return;
            UiInput.Poll();
            bool inside = UiInput.Over(_rt, null);
            if (Box != null) Box.color = inside ? Theme.PanelLight : Theme.Panel;
            if (inside && UiInput.Pressed)
            {
                IsOn = !IsOn; Refresh();
                AudioManager.Play(ZeroDay.Engine.Presentation.Sfx.Click, 0.6f);
                if (OnChanged != null) OnChanged(IsOn);
            }
        }
    }

    /// <summary>Horizontal slider. Drag anywhere on the track.</summary>
    public sealed class UiSlider : MonoBehaviour
    {
        public Action<float> OnChanged;
        public RectTransform Track;
        public Image Fill, Handle;
        public Text ValueText;
        public float Min, Max = 1f, Value;
        public Func<float, string> Format;
        private bool _drag;

        public void Set(float v) { Value = Mathf.Clamp(v, Min, Max); Refresh(); }

        private void Refresh()
        {
            float n = Max > Min ? (Value - Min) / (Max - Min) : 0f;
            float w = Track.rect.width;
            Fill.rectTransform.sizeDelta = new Vector2(w * n, Fill.rectTransform.sizeDelta.y);
            Handle.rectTransform.anchoredPosition = new Vector2(w * n, Handle.rectTransform.anchoredPosition.y);
            if (ValueText != null) ValueText.text = Format != null ? Format(Value) : Value.ToString("0.0");
        }

        private void Start() { Refresh(); }

        private void Update()
        {
            UiInput.Poll();
            var hit = (RectTransform)transform;
            if (UiInput.Pressed && UiInput.Over(hit, null)) _drag = true;
            if (!UiInput.Held) _drag = false;
            Refresh();
            if (!_drag) return;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Track, UiInput.Pointer, null, out local)) return;
            float n = Mathf.Clamp01((local.x - Track.rect.x) / Mathf.Max(1f, Track.rect.width));
            float v = Min + n * (Max - Min);
            if (Mathf.Abs(v - Value) > 0.0001f)
            {
                Value = v; Refresh();
                if (OnChanged != null) OnChanged(Value);
            }
        }
    }

    /// <summary>Single-line text box. Type, Backspace, Ctrl+V paste, Enter to submit, Tab for the next box. Optional password masking.</summary>
    public sealed class UiTextField : MonoBehaviour
    {
        public static UiTextField Focused;
        public Action<string> OnChanged;
        public Action OnSubmit;
        public UiTextField NextField;
        public Image Bg, Underline;
        public Text Display, Placeholder;
        public RectTransform Clip;
        public string Value = "";
        public int MaxLength = 200;
        public bool Masked;
        public bool Invalid;

        private RectTransform _rt;
        private float _backspaceHold, _nextRepeat;

        private void OnEnable() { UiInput.Typed += OnChar; }
        private void OnDisable() { UiInput.Typed -= OnChar; if (Focused == this) Focused = null; }
        private void Start() { _rt = (RectTransform)transform; Refresh(); }

        public void Focus() { Focused = this; }

        public void SetValue(string v) { Value = v ?? ""; Refresh(); }

        private void OnChar(char c)
        {
            if (Focused != this) return;
            if (c < ' ' || c == (char)127) return;               // backspace, enter, tab and other control characters are handled in Update
            if (Value.Length >= MaxLength) return;
            Value += c; Changed();
        }

        private void Changed() { Refresh(); if (OnChanged != null) OnChanged(Value); }

        private void Refresh()
        {
            if (Display == null) return;
            Display.text = Masked ? new string('\u2022', Value.Length) : Value;
            if (Placeholder != null) Placeholder.gameObject.SetActive(Value.Length == 0);
        }

        private void Update()
        {
            if (_rt == null) return;
            UiInput.Poll();
            bool inside = UiInput.Over(_rt, null);
            if (UiInput.Pressed) { if (inside) Focused = this; else if (Focused == this) Focused = null; }
            bool focused = Focused == this;

            Color line = Invalid ? Theme.Danger : (focused ? Theme.Accent : (inside ? Theme.Dim : Theme.Line));
            if (Underline != null) Underline.color = line;
            if (Bg != null) Bg.color = focused ? Theme.PanelLight : Theme.Panel;

            // keep the end of the text visible, and show a blinking caret as a trailing bar
            if (Display != null && Clip != null)
            {
                string shown = (Masked ? new string('\u2022', Value.Length) : Value) + (focused && ((int)(Time.unscaledTime * 2f) % 2 == 0) ? "|" : " ");
                Display.text = shown;
                float over = Display.preferredWidth - Clip.rect.width;
                Display.rectTransform.anchoredPosition = new Vector2(over > 0f ? -over : 0f, Display.rectTransform.anchoredPosition.y);
            }

            if (!focused) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.backspaceKey.wasPressedThisFrame) { Backspace(); _backspaceHold = 0f; _nextRepeat = 0.4f; }
            else if (kb.backspaceKey.isPressed)
            {
                _backspaceHold += Time.unscaledDeltaTime;
                if (_backspaceHold >= _nextRepeat) { Backspace(); _nextRepeat = _backspaceHold + 0.04f; }
            }
            bool ctrl = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;
            if (ctrl && kb.vKey.wasPressedThisFrame)
            {
                string clip = GUIUtility.systemCopyBuffer ?? "";
                foreach (char c in clip) { if (c >= ' ' && c != (char)127 && Value.Length < MaxLength) Value += c; }
                Changed();
            }
            if (kb.tabKey.wasPressedThisFrame && NextField != null) NextField.Focus();
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) { if (OnSubmit != null) OnSubmit(); }
        }

        private void Backspace() { if (Value.Length > 0) { Value = Value.Substring(0, Value.Length - 1); Changed(); } }
    }

    /// <summary>Vertical scroll area with mouse-wheel support and a thin scroll bar. Put children in <see cref="Content"/> and call SetContentHeight.</summary>
    public sealed class UiScroll : MonoBehaviour
    {
        public RectTransform Viewport, Content;
        public Image Bar;
        private float _offset, _contentHeight;

        public float ContentHeight { get { return _contentHeight; } }

        public void SetContentHeight(float h)
        {
            _contentHeight = h;
            Content.sizeDelta = new Vector2(Content.sizeDelta.x, h);
            Apply();
        }

        public void ScrollTo(float y) { _offset = y; Apply(); }

        private float MaxOffset() { return Mathf.Max(0f, _contentHeight - Viewport.rect.height); }

        private void Apply()
        {
            _offset = Mathf.Clamp(_offset, 0f, MaxOffset());
            Content.anchoredPosition = new Vector2(0f, _offset);
            if (Bar != null)
            {
                float vh = Viewport.rect.height, max = MaxOffset();
                Bar.gameObject.SetActive(max > 1f);
                if (max > 1f)
                {
                    float barH = Mathf.Max(40f, vh * vh / _contentHeight);
                    float y = (vh - barH) * (_offset / max);
                    Bar.rectTransform.sizeDelta = new Vector2(Bar.rectTransform.sizeDelta.x, barH);
                    Bar.rectTransform.anchoredPosition = new Vector2(Bar.rectTransform.anchoredPosition.x, -y);
                }
            }
        }

        private void Update()
        {
            UiInput.Poll();
            if (UiInput.Scroll != 0f && UiInput.Over(Viewport, null))
            {
                _offset -= Mathf.Clamp(UiInput.Scroll * 0.5f, -100f, 100f);
                Apply();
            }
        }
    }

    /// <summary>Factory methods that assemble the widgets above from plain uGUI parts.</summary>
    public static class Ui
    {
        public static UiButton Button(Transform parent, string text, Corner corner, float x, float y, float w, float h, ButtonStyle style, Action onClick, RectTransform clip = null)
        {
            var rt = UiKit.Node("Button_" + text, parent);
            UiKit.Place(rt, corner, x, y, w, h);
            var b = rt.gameObject.AddComponent<UiButton>();
            b.OnClick = onClick; b.Clip = clip;
            var bg = rt.gameObject.AddComponent<Image>(); bg.raycastTarget = false; b.Bg = bg;

            int size = 22; TextAnchor anchor = TextAnchor.MiddleCenter; FontStyle fs = FontStyle.Bold; Font font = UiFonts.Display;
            float labelX = 0f;
            switch (style)
            {
                case ButtonStyle.Primary:
                    b.Normal = Theme.Accent; b.Hover = new Color(0.45f, 0.92f, 1f, 1f); b.Down = new Color(0.08f, 0.6f, 0.7f, 1f);
                    b.LabelColor = Theme.Bg0; b.LabelHover = Theme.Bg0; size = 24; break;
                case ButtonStyle.Danger:
                    b.Normal = Theme.A(Theme.Danger, 0.12f); b.Hover = Theme.A(Theme.Danger, 0.35f); b.Down = Theme.A(Theme.Danger, 0.5f);
                    b.LabelColor = Theme.Danger; b.LabelHover = Color.white; break;
                case ButtonStyle.Link:
                    b.Normal = Theme.A(Theme.Accent, 0f); b.Hover = Theme.A(Theme.Accent, 0.08f); b.Down = Theme.A(Theme.Accent, 0.16f);
                    b.LabelColor = Theme.Accent; b.LabelHover = Color.white; size = 18; fs = FontStyle.Normal; font = UiFonts.Sans; break;
                case ButtonStyle.Chip:
                    b.Normal = Theme.PanelLight; b.Hover = Theme.AccentDark; b.Down = Theme.Accent;
                    b.LabelColor = Theme.Dim; b.LabelHover = Color.white; size = 18; break;
                case ButtonStyle.Menu:
                    b.Normal = Theme.A(Theme.Panel, 0.55f); b.Hover = Theme.A(Theme.Accent, 0.16f); b.Down = Theme.A(Theme.Accent, 0.3f);
                    b.LabelColor = Theme.Text; b.LabelHover = Color.white; size = 28; anchor = TextAnchor.MiddleLeft; labelX = 30f; b.Slide = 14f; break;
                default:
                    b.Normal = Theme.PanelLight; b.Hover = Theme.AccentDark; b.Down = Theme.Accent;
                    b.LabelColor = Theme.Text; b.LabelHover = Color.white; break;
            }
            if (style == ButtonStyle.Menu || style == ButtonStyle.Secondary || style == ButtonStyle.Danger)
            {
                var acc = UiKit.Box(rt, "Accent", style == ButtonStyle.Danger ? Theme.Danger : Theme.Accent, Corner.TopLeft, 0, 0, 4f, h);
                b.Accent = acc; b.AccentMin = style == ButtonStyle.Menu ? 4f : 3f; b.AccentMax = style == ButtonStyle.Menu ? 10f : 6f;
            }
            var label = UiKit.Label(rt, text, size, b.LabelColor, anchor, Corner.Stretch, 0, 0, 0, 0, font, fs);
            label.rectTransform.offsetMin = new Vector2(labelX, 0f);
            b.Label = label;
            return b;
        }

        public static void SetEnabled(UiButton b, bool enabled) { b.Interactable = enabled; }

        public static UiToggle Toggle(Transform parent, string text, Corner corner, float x, float y, float w, bool value, Action<bool> onChanged)
        {
            var rt = UiKit.Node("Toggle_" + text, parent);
            UiKit.Place(rt, corner, x, y, w, 44f);
            var t = rt.gameObject.AddComponent<UiToggle>();
            t.Box = UiKit.Box(rt, "Box", Theme.Panel, Corner.TopLeft, 0, 6, 32, 32);
            UiKit.Border(t.Box.transform, Theme.Line, 2f);
            t.Check = UiKit.Box(t.Box.transform, "Check", Theme.Accent, Corner.Center, 0, 0, 16, 16);
            var label = UiKit.Label(rt, text, 22, Theme.Text, TextAnchor.MiddleLeft, Corner.Stretch, 0, 0, 0, 0);
            label.rectTransform.offsetMin = new Vector2(46f, 0f);
            t.IsOn = value; t.OnChanged = onChanged;
            return t;
        }

        public static UiSlider Slider(Transform parent, Corner corner, float x, float y, float w, float min, float max, float value, Func<float, string> format, Action<float> onChanged)
        {
            var rt = UiKit.Node("Slider", parent);
            UiKit.Place(rt, corner, x, y, w, 40f);
            var s = rt.gameObject.AddComponent<UiSlider>();
            var trackBg = UiKit.Box(rt, "TrackBg", Theme.Line, Corner.TopLeft, 0, 17, w - 110f, 6f);
            s.Track = trackBg.rectTransform;
            s.Fill = UiKit.Box(trackBg.transform, "Fill", Theme.Accent, Corner.TopLeft, 0, 0, 0, 6f);
            s.Handle = UiKit.Box(trackBg.transform, "Handle", Color.white, Corner.TopLeft, 0, -9, 14, 24);
            s.Handle.rectTransform.pivot = new Vector2(0.5f, 1f);
            s.ValueText = UiKit.Label(rt, "", 20, Theme.Dim, TextAnchor.MiddleRight, Corner.TopRight, 0, 0, 90, 40);
            s.Min = min; s.Max = max; s.Value = Mathf.Clamp(value, min, max); s.Format = format; s.OnChanged = onChanged;
            return s;
        }

        public static UiTextField TextField(Transform parent, string placeholder, Corner corner, float x, float y, float w, bool masked, int maxLength)
        {
            var rt = UiKit.Node("Field_" + placeholder, parent);
            UiKit.Place(rt, corner, x, y, w, 58f);
            var f = rt.gameObject.AddComponent<UiTextField>();
            f.Bg = rt.gameObject.AddComponent<Image>(); f.Bg.raycastTarget = false; f.Bg.color = Theme.Panel;
            f.Underline = UiKit.Box(rt, "Underline", Theme.Line, Corner.BottomLeft, 0, 0, w, 3f);
            var clip = UiKit.Node("Clip", rt);
            UiKit.Place(clip, Corner.TopLeft, 16f, 0f, w - 32f, 58f);
            clip.gameObject.AddComponent<RectMask2D>();
            f.Clip = clip;
            f.Display = UiKit.Label(clip, "", 24, Theme.Text, TextAnchor.MiddleLeft, Corner.TopLeft, 0, 0, 2000f, 58f);
            f.Display.horizontalOverflow = HorizontalWrapMode.Overflow;
            f.Placeholder = UiKit.Label(rt, placeholder, 24, Theme.A(Theme.Dim, 0.7f), TextAnchor.MiddleLeft, Corner.Stretch, 0, 0, 0, 0);
            f.Placeholder.rectTransform.offsetMin = new Vector2(16f, 0f);
            f.Masked = masked; f.MaxLength = maxLength;
            return f;
        }

        public static UiScroll Scroll(Transform parent, Corner corner, float x, float y, float w, float h)
        {
            var vp = UiKit.Node("Viewport", parent);
            UiKit.Place(vp, corner, x, y, w, h);
            vp.gameObject.AddComponent<RectMask2D>();
            var content = UiKit.Node("Content", vp);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero; content.sizeDelta = new Vector2(0, h);
            var sc = vp.gameObject.AddComponent<UiScroll>();
            sc.Viewport = vp; sc.Content = content;
            sc.Bar = UiKit.Box(vp, "Bar", Theme.A(Theme.Accent, 0.5f), Corner.TopRight, 0, 0, 5, 60);
            return sc;
        }
    }
}
