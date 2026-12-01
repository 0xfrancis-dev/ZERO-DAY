using UnityEngine;
using UnityEngine.UI;

namespace ZeroDay
{
    /// <summary>Base class for the full-screen terminal views (one is visible at a time, so panels never overlap).</summary>
    public abstract class TerminalView
    {
        public abstract string Id { get; }
        public RectTransform Root { get; private set; }
        protected SOCUIManager UI { get; private set; }

        public void Create(SOCUIManager owner, RectTransform parent)
        {
            UI = owner;
            Root = UIFactory.Rect(Id + " View", parent);
            UIFactory.Stretch(Root);
            Root.gameObject.AddComponent<CanvasGroup>();
            Root.gameObject.AddComponent<PanelFade>();
            Build(Root);
            Root.gameObject.SetActive(false);
        }

        protected abstract void Build(RectTransform root);
        public abstract void Refresh();

        public virtual void Show()
        {
            Root.gameObject.SetActive(true);
            Refresh();
        }

        public virtual void Hide() { Root.gameObject.SetActive(false); }

        // ---- shared helpers

        protected static string C(Color c, string text)
        {
            return "<color=#" + ColorUtility.ToHtmlStringRGB(c) + ">" + text + "</color>";
        }

        protected static Text Header(Transform parent, string text)
        {
            Text t = UIFactory.Label(parent, text, 40, UiPalette.Cyan, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UIFactory.Size(t.gameObject, prefH: 56f, minH: 56f);
            return t;
        }

        protected static Text Line(Transform parent, string text, int size = 26, Color? color = null,
                                   TextAnchor anchor = TextAnchor.UpperLeft, bool mono = false, FontStyle style = FontStyle.Normal)
        {
            return UIFactory.Label(parent, text, size, color.HasValue ? color.Value : UiPalette.Text, anchor, mono, style);
        }

        protected static Text Tile(Transform parent, string caption)
        {
            RectTransform c = UIFactory.Card(parent, caption, UiPalette.Cyan, 6f, 16);
            Text cap = UIFactory.Label(c, caption, 22, UiPalette.TextDim, TextAnchor.MiddleCenter);
            UIFactory.Size(cap.gameObject, prefH: 30f);
            Text val = UIFactory.Label(c, "--", 44, UiPalette.Text, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Size(val.gameObject, flexH: 1f);
            return val;
        }

        protected static RectTransform Spacer(Transform parent)
        {
            RectTransform rt = UIFactory.Rect("Spacer", parent);
            UIFactory.Size(rt.gameObject, flexH: 1f, flexW: 1f);
            return rt;
        }

        protected static RectTransform ButtonRow(Transform parent, float height = 64f)
        {
            RectTransform row = UIFactory.Rect("Buttons", parent);
            UIFactory.HLayout(row, 18f);
            UIFactory.Size(row.gameObject, prefH: height, minH: height);
            return row;
        }
    }
}
