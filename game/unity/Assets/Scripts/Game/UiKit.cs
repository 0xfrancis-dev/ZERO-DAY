using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace ZeroDay.Game
{
    /// <summary>Colours of the ZERO//DAY look: near-black blue, cyan accent, amber headings, red for GHOST and danger.</summary>
    public static class Theme
    {
        public static readonly Color Bg0 = new Color(0.020f, 0.031f, 0.051f, 1f);
        public static readonly Color Bg1 = new Color(0.039f, 0.063f, 0.094f, 1f);
        public static readonly Color Panel = new Color(0.047f, 0.075f, 0.114f, 0.94f);
        public static readonly Color PanelLight = new Color(0.075f, 0.110f, 0.160f, 0.96f);
        public static readonly Color Line = new Color(0.12f, 0.17f, 0.23f, 1f);
        public static readonly Color Text = new Color(0.90f, 0.93f, 0.96f, 1f);
        public static readonly Color Dim = new Color(0.54f, 0.61f, 0.69f, 1f);
        public static readonly Color Accent = new Color(0.133f, 0.827f, 0.933f, 1f);
        public static readonly Color AccentDark = new Color(0.05f, 0.33f, 0.38f, 1f);
        public static readonly Color Amber = new Color(0.984f, 0.749f, 0.141f, 1f);
        public static readonly Color Danger = new Color(0.973f, 0.443f, 0.443f, 1f);
        public static readonly Color Good = new Color(0.290f, 0.871f, 0.502f, 1f);
        public static readonly Color Ghost = new Color(0.882f, 0.114f, 0.282f, 1f);

        public static Color A(Color c, float alpha) { return new Color(c.r, c.g, c.b, alpha); }
    }

    public enum Corner { TopLeft, TopRight, BottomLeft, BottomRight, Center, Stretch }

    /// <summary>Small helpers that build uGUI objects from code, so the project needs no prefabs, sprites or imported art.</summary>
    public static class UiKit
    {
        public static Canvas MakeCanvas(string name, int order, Transform parent)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var sc = go.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920f, 1080f);
            sc.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Positions a rect from a screen corner: x and y are offsets INWARD from that corner (for Center: x right, y up from the middle).</summary>
        public static void Place(RectTransform rt, Corner corner, float x, float y, float w, float h)
        {
            switch (corner)
            {
                case Corner.TopLeft: Set(rt, 0, 1, 0, 1, 0, 1, x, -y, w, h); break;
                case Corner.TopRight: Set(rt, 1, 1, 1, 1, 1, 1, -x, -y, w, h); break;
                case Corner.BottomLeft: Set(rt, 0, 0, 0, 0, 0, 0, x, y, w, h); break;
                case Corner.BottomRight: Set(rt, 1, 0, 1, 0, 1, 0, -x, y, w, h); break;
                default: Set(rt, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, x, y, w, h); break;
            }
        }

        private static void Set(RectTransform rt, float amx, float amy, float aMx, float aMy, float px, float py, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(amx, amy); rt.anchorMax = new Vector2(aMx, aMy); rt.pivot = new Vector2(px, py);
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
        }

        public static void Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        public static Image Box(Transform parent, string name, Color color, Corner corner, float x, float y, float w, float h)
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color; img.raycastTarget = false;
            if (corner == Corner.Stretch) Fill(rt); else Place(rt, corner, x, y, w, h);
            return img;
        }

        public static RawImage Picture(Transform parent, string name, Texture tex, Color tint, Corner corner, float x, float y, float w, float h)
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<RawImage>();
            img.texture = tex; img.color = tint; img.raycastTarget = false;
            if (corner == Corner.Stretch) Fill(rt); else Place(rt, corner, x, y, w, h);
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color, TextAnchor anchor, Corner corner, float x, float y, float w, float h,
            Font font = null, FontStyle style = FontStyle.Normal)
        {
            var rt = Node("Text", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.text = text; t.fontSize = size; t.color = color; t.alignment = anchor; t.raycastTarget = false;
            t.font = font != null ? font : UiFonts.Sans; t.fontStyle = style; t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            if (corner == Corner.Stretch) Fill(rt); else Place(rt, corner, x, y, w, h);
            return t;
        }

        /// <summary>A thin 1-pixel-style outline made from four boxes (no sprites needed).</summary>
        public static void Border(Transform parent, Color color, float thickness)
        {
            Box(parent, "BorderT", color, Corner.TopLeft, 0, 0, 0, thickness).rectTransform.anchorMax = new Vector2(1, 1);
            var b = Box(parent, "BorderB", color, Corner.BottomLeft, 0, 0, 0, thickness); b.rectTransform.anchorMax = new Vector2(1, 0);
            var l = Box(parent, "BorderL", color, Corner.TopLeft, 0, 0, thickness, 0); l.rectTransform.anchorMin = new Vector2(0, 0); l.rectTransform.anchorMax = new Vector2(0, 1);
            var r = Box(parent, "BorderR", color, Corner.TopRight, 0, 0, thickness, 0); r.rectTransform.anchorMin = new Vector2(1, 0); r.rectTransform.anchorMax = new Vector2(1, 1);
        }

        /// <summary>Four small L-shaped corner marks, the tactical-HUD look.</summary>
        public static void Brackets(Transform parent, Color color, float arm, float thickness)
        {
            foreach (Corner c in new[] { Corner.TopLeft, Corner.TopRight, Corner.BottomLeft, Corner.BottomRight })
            {
                Box(parent, "BracketH", color, c, 0, 0, arm, thickness);
                Box(parent, "BracketV", color, c, 0, 0, thickness, arm);
            }
        }

        // ---------- generated textures (cached) ----------

        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        public static Texture2D VerticalGradient(Color top, Color bottom)
        {
            string key = "vg" + top + bottom;
            Texture2D t;
            if (Cache.TryGetValue(key, out t) && t != null) return t;
            t = new Texture2D(1, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++) t.SetPixel(0, y, Color.Lerp(bottom, top, y / 63f));
            t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear; t.Apply();
            Cache[key] = t; return t;
        }

        /// <summary>Transparent in the middle, <paramref name="edge"/> colour at the corners (a vignette).</summary>
        public static Texture2D Vignette(Color edge, float inner)
        {
            string key = "vig" + edge + inner;
            Texture2D t;
            if (Cache.TryGetValue(key, out t) && t != null) return t;
            const int n = 128;
            t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x / (n - 1f) - 0.5f) * 2f, dy = (y / (n - 1f) - 0.5f) * 2f;
                    float d = Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - inner) / (1.4142f - inner));
                    t.SetPixel(x, y, new Color(edge.r, edge.g, edge.b, edge.a * d * d));
                }
            t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear; t.Apply();
            Cache[key] = t; return t;
        }

        /// <summary>A tileable blueprint grid: faint lines every 32 px with brighter ones every 128 px.</summary>
        public static Texture2D Grid()
        {
            Texture2D t;
            if (Cache.TryGetValue("grid", out t) && t != null) return t;
            const int n = 128;
            t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float a = 0f;
                    if (x % 32 == 0 || y % 32 == 0) a = 0.05f;
                    if (x == 0 || y == 0) a = 0.12f;
                    t.SetPixel(x, y, new Color(0.35f, 0.75f, 0.9f, a));
                }
            t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Bilinear; t.Apply();
            Cache["grid"] = t; return t;
        }

        /// <summary>Horizontal scan lines (every 4th pixel row slightly dark), tiled over the screen.</summary>
        public static Texture2D Scanlines()
        {
            Texture2D t;
            if (Cache.TryGetValue("scan", out t) && t != null) return t;
            t = new Texture2D(1, 4, TextureFormat.RGBA32, false);
            for (int y = 0; y < 4; y++) t.SetPixel(0, y, new Color(0f, 0f, 0f, y == 0 ? 0.22f : 0f));
            t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Point; t.Apply();
            Cache["scan"] = t; return t;
        }

        /// <summary>A soft round glow used for light blooms behind the logo.</summary>
        public static Texture2D Glow()
        {
            Texture2D t;
            if (Cache.TryGetValue("glow", out t) && t != null) return t;
            const int n = 96;
            t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x / (n - 1f) - 0.5f) * 2f, dy = (y / (n - 1f) - 0.5f) * 2f;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, d * d * d));
                }
            t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear; t.Apply();
            Cache["glow"] = t; return t;
        }
    }

    /// <summary>One shared read of the mouse and text input per frame, plus "modal" blocking so a dialog stops the screen behind it.</summary>
    public static class UiInput
    {
        public static Vector2 Pointer;
        public static bool Pressed, Released, Held;
        public static float Scroll;
        public static Transform Modal;
        public static event Action<char> Typed;

        private static int _frame = -1;
        private static Keyboard _kb;

        public static void Poll()
        {
            if (_frame == Time.frameCount) return;
            _frame = Time.frameCount;
            var m = Mouse.current;
            if (m != null)
            {
                Pointer = m.position.ReadValue();
                Pressed = m.leftButton.wasPressedThisFrame; Released = m.leftButton.wasReleasedThisFrame; Held = m.leftButton.isPressed;
                Scroll = m.scroll.ReadValue().y;
            }
            else { Pressed = Released = Held = false; Scroll = 0f; }
            var kb = Keyboard.current;
            if (kb != _kb)
            {
                if (_kb != null) _kb.onTextInput -= OnChar;
                _kb = kb;
                if (kb != null) kb.onTextInput += OnChar;
            }
        }

        private static void OnChar(char c) { if (Typed != null) Typed(c); }

        public static bool Allowed(Transform t) { return Modal == null || t.IsChildOf(Modal); }

        public static bool Over(RectTransform rt, RectTransform clip)
        {
            if (!UiInput.Allowed(rt)) return false;
            if (!RectTransformUtility.RectangleContainsScreenPoint(rt, Pointer, null)) return false;
            return clip == null || RectTransformUtility.RectangleContainsScreenPoint(clip, Pointer, null);
        }
    }
}
