using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ZeroDay
{
    /// <summary>Hover glow, scale and sound for generated buttons. Works with unscaled time so it runs while paused.</summary>
    public class ButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        static readonly Color NormalColor = new Color32(24, 36, 56, 255);
        static readonly Color HoverColor = new Color32(14, 70, 92, 255);
        static readonly Color DisabledColor = new Color32(18, 26, 40, 255);

        Button button;
        Image background;
        Outline outline;
        Text label;
        Color accent;
        bool hover;
        float scale = 1f;

        public void Init(Button b, Image bg, Outline ol, Text text, Color accentColor)
        {
            button = b; background = bg; outline = ol; label = text; accent = accentColor;
            background.color = NormalColor;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button == null || !button.interactable) return;
            hover = true;
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.ButtonHover, 0.6f);
        }

        public void OnPointerExit(PointerEventData eventData) { hover = false; }

        void OnDisable()
        {
            hover = false;
            scale = 1f;
            transform.localScale = Vector3.one;
        }

        void Update()
        {
            if (button == null) return;
            float k = Time.unscaledDeltaTime * 14f;
            bool on = button.interactable;

            Color target = !on ? DisabledColor : (hover ? HoverColor : NormalColor);
            background.color = Color.Lerp(background.color, target, k);
            label.color = Color.Lerp(label.color, !on ? UiPalette.TextDim : (hover ? Color.white : UiPalette.Text), k);

            Color edge = on ? new Color(accent.r, accent.g, accent.b, hover ? 1f : 0.55f) : new Color(0.3f, 0.4f, 0.5f, 0.4f);
            outline.effectColor = Color.Lerp(outline.effectColor, edge, k);

            scale = Mathf.Lerp(scale, (hover && on) ? 1.03f : 1f, k);
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
