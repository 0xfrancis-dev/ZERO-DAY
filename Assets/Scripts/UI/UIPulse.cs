using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ZeroDay
{
    /// <summary>Gently pulses the alpha of a graphic and/or outline (title glow, alert highlight).</summary>
    public class UIPulse : MonoBehaviour
    {
        public Graphic target;
        public Outline outline;
        public float speed = 2f;
        public float min = 0.35f;
        public float max = 1f;

        void Update()
        {
            float a = Mathf.Lerp(min, max, (Mathf.Sin(Time.unscaledTime * speed) + 1f) * 0.5f);
            if (target != null) { Color c = target.color; c.a = a; target.color = c; }
            if (outline != null) { Color c = outline.effectColor; c.a = a; outline.effectColor = c; }
        }
    }
}
