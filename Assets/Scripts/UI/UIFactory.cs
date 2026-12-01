using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ZeroDay
{
    /// <summary>Builds every ZERO//DAY interface from code (legacy uGUI, no external assets required).</summary>
    public static class UIFactory
    {
        static Font sans;
        static Font mono;

        public static Font Sans
        {
            get
            {
                if (sans == null) sans = Resources.GetBuiltinResource<Font>("Arial.ttf");
                return sans;
            }
        }

        public static Font Mono
        {
            get
            {
                if (mono == null)
                {
                    mono = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Courier New", "Lucida Console" }, 18);
                    if (mono == null) mono = Sans;
                }
                return mono;
            }
        }

        // ------------------------------------------------------------ structure

        public static Canvas CreateCanvas(string name, int sortOrder, Transform parent = null)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindObjectOfType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static void Stretch(RectTransform rt, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        public static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                Transform c = t.GetChild(i);
                c.SetParent(null, false);
                UnityEngine.Object.Destroy(c.gameObject);
            }
        }

        // ------------------------------------------------------------ layout

        public static VerticalLayoutGroup VLayout(RectTransform rt, float spacing, RectOffset padding = null)
        {
            var g = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            g.spacing = spacing;
            g.padding = padding ?? new RectOffset();
            g.childControlWidth = true;
            g.childControlHeight = true;
            g.childForceExpandWidth = true;
            g.childForceExpandHeight = false;
            return g;
        }

        public static HorizontalLayoutGroup HLayout(RectTransform rt, float spacing, RectOffset padding = null)
        {
            var g = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            g.spacing = spacing;
            g.padding = padding ?? new RectOffset();
            g.childControlWidth = true;
            g.childControlHeight = true;
            g.childForceExpandWidth = true;
            g.childForceExpandHeight = true;
            return g;
        }

        public static LayoutElement Size(GameObject go, float minW = -1f, float minH = -1f, float prefW = -1f,
                                         float prefH = -1f, float flexW = -1f, float flexH = -1f)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            if (minW >= 0f) le.minWidth = minW;
            if (minH >= 0f) le.minHeight = minH;
            if (prefW >= 0f) le.preferredWidth = prefW;
            if (prefH >= 0f) le.preferredHeight = prefH;
            if (flexW >= 0f) le.flexibleWidth = flexW;
            if (flexH >= 0f) le.flexibleHeight = flexH;
            return le;
        }

        // ------------------------------------------------------------ widgets

        public static Image Panel(Transform parent, string name, Color color)
        {
            RectTransform rt = Rect(name, parent);
            Stretch(rt);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color,
                                 TextAnchor anchor = TextAnchor.UpperLeft, bool useMono = false,
                                 FontStyle style = FontStyle.Normal)
        {
            RectTransform rt = Rect("Text", parent);
            Stretch(rt);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = useMono ? Mono : Sans;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.raycastTarget = false;
            return t;
        }

        public static Image Divider(Transform parent, Color color)
        {
            RectTransform rt = Rect("Divider", parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            Size(rt.gameObject, prefH: 2f, minH: 2f);
            return img;
        }

        /// <summary>Bordered content card laid out vertically.</summary>
        public static RectTransform Card(Transform parent, string name, Color border, float spacing = 10f, int pad = 20)
        {
            RectTransform rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = UiPalette.Panel;
            var ol = rt.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(border.r, border.g, border.b, 0.55f);
            ol.effectDistance = new Vector2(2f, -2f);
            VLayout(rt, spacing, new RectOffset(pad, pad, pad, pad));
            return rt;
        }

        public static RectTransform CenteredCard(Transform parent, Vector2 size, string title)
        {
            RectTransform rt = Rect("Card", parent);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
            var img = rt.gameObject.AddComponent<Image>();
            img.color = UiPalette.Panel;
            var ol = rt.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0f, 0.9f, 1f, 0.7f);
            ol.effectDistance = new Vector2(2f, -2f);
            VLayout(rt, 14f, new RectOffset(32, 32, 28, 28));
            if (!string.IsNullOrEmpty(title))
            {
                Text t = Label(rt, title, 34, UiPalette.Cyan, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                Size(t.gameObject, prefH: 50f);
            }
            return rt;
        }

        public static Button MakeButton(Transform parent, string label, UnityAction onClick, int fontSize = 24, Color? accentColor = null)
        {
            Color accent = accentColor.HasValue ? accentColor.Value : UiPalette.Cyan;
            RectTransform rt = Rect(label + " Button", parent);
            var img = rt.gameObject.AddComponent<Image>();
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(2f, -2f);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = img;

            Text txt = Label(rt, label, fontSize, UiPalette.Text, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Stretch(txt.rectTransform, 10f, 4f, 10f, 4f);

            var fx = rt.gameObject.AddComponent<ButtonFx>();
            fx.Init(btn, img, outline, txt, accent);

            if (onClick != null) btn.onClick.AddListener(onClick);
            btn.onClick.AddListener(PlayClick);
            Size(rt.gameObject, prefH: 56f, minH: 40f);
            return btn;
        }

        public static void SetButtonLabel(Button b, string text)
        {
            Text t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = text;
        }

        static void PlayClick()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.ButtonClick);
        }

        public static ScrollRect ScrollView(Transform parent, string name, out RectTransform content, Color background)
        {
            RectTransform root = Rect(name, parent);
            var bg = root.gameObject.AddComponent<Image>();
            bg.color = background;
            var sr = root.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 35f;

            RectTransform viewport = Rect("Viewport", root);
            Stretch(viewport, 8f, 8f, 24f, 8f);
            viewport.gameObject.AddComponent<RectMask2D>();

            content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            VLayout(content, 8f);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform barRt = Rect("Scrollbar", root);
            barRt.anchorMin = new Vector2(1f, 0f);
            barRt.anchorMax = new Vector2(1f, 1f);
            barRt.pivot = new Vector2(1f, 1f);
            barRt.sizeDelta = new Vector2(14f, 0f);
            barRt.anchoredPosition = Vector2.zero;
            var barImg = barRt.gameObject.AddComponent<Image>();
            barImg.color = new Color(1f, 1f, 1f, 0.05f);
            var sb = barRt.gameObject.AddComponent<Scrollbar>();
            RectTransform slide = Rect("Sliding Area", barRt);
            Stretch(slide);
            RectTransform handle = Rect("Handle", slide);
            handle.anchorMin = Vector2.zero;
            handle.anchorMax = Vector2.one;
            handle.offsetMin = Vector2.zero;
            handle.offsetMax = Vector2.zero;
            var handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.color = new Color(UiPalette.Cyan.r, UiPalette.Cyan.g, UiPalette.Cyan.b, 0.55f);
            sb.handleRect = handle;
            sb.targetGraphic = handleImg;
            sb.direction = Scrollbar.Direction.BottomToTop;

            sr.viewport = viewport;
            sr.content = content;
            sr.verticalScrollbar = sb;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            return sr;
        }

        public static Slider MakeSlider(Transform parent, float min, float max, float value, UnityAction<float> onChanged)
        {
            RectTransform root = Rect("Slider", parent);
            var slider = root.gameObject.AddComponent<Slider>();

            RectTransform bg = Rect("Background", root);
            bg.anchorMin = new Vector2(0f, 0.3f);
            bg.anchorMax = new Vector2(1f, 0.7f);
            bg.offsetMin = Vector2.zero;
            bg.offsetMax = Vector2.zero;
            bg.gameObject.AddComponent<Image>().color = UiPalette.BlueGrey;

            RectTransform fillArea = Rect("Fill Area", root);
            fillArea.anchorMin = new Vector2(0f, 0.3f);
            fillArea.anchorMax = new Vector2(1f, 0.7f);
            fillArea.offsetMin = new Vector2(8f, 0f);
            fillArea.offsetMax = new Vector2(-8f, 0f);
            RectTransform fill = Rect("Fill", fillArea);
            fill.anchorMin = new Vector2(0f, 0f);
            fill.anchorMax = new Vector2(0f, 1f);
            fill.sizeDelta = new Vector2(10f, 0f);
            fill.gameObject.AddComponent<Image>().color = UiPalette.Cyan;

            RectTransform handleArea = Rect("Handle Slide Area", root);
            Stretch(handleArea, 12f, 0f, 12f, 0f);
            RectTransform handle = Rect("Handle", handleArea);
            handle.anchorMin = new Vector2(0f, 0f);
            handle.anchorMax = new Vector2(0f, 1f);
            handle.sizeDelta = new Vector2(22f, 0f);
            var handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.color = Color.white;

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = value;
            if (onChanged != null) slider.onValueChanged.AddListener(onChanged);
            Size(root.gameObject, prefH: 44f, minH: 36f);
            return slider;
        }

        /// <summary>Modal yes/no dialog placed above everything on the given canvas.</summary>
        public static GameObject ConfirmModal(Transform canvas, string title, string message, string yesLabel,
                                              string noLabel, Action onYes)
        {
            Image overlay = Panel(canvas, "ConfirmOverlay", new Color(0f, 0f, 0f, 0.82f));
            RectTransform card = CenteredCard(overlay.transform, new Vector2(900f, 400f), title);

            Text msg = Label(card, message, 26, UiPalette.Text);
            Size(msg.gameObject, flexH: 1f);

            RectTransform row = Rect("Buttons", card);
            HLayout(row, 20f);
            Size(row.gameObject, prefH: 64f);
            GameObject overlayGo = overlay.gameObject;
            MakeButton(row, noLabel, () => UnityEngine.Object.Destroy(overlayGo));
            MakeButton(row, yesLabel, () =>
            {
                UnityEngine.Object.Destroy(overlayGo);
                if (onYes != null) onYes();
            }, 24, UiPalette.Red);
            return overlayGo;
        }
    }
}
