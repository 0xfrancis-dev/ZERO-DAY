using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ZeroDay
{
    /// <summary>Smooth fade-in whenever a panel is activated (panel transitions).</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class PanelFade : MonoBehaviour
    {
        public float duration = 0.2f;
        CanvasGroup group;
        float t;

        void OnEnable()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            t = 0f;
            group.alpha = 0f;
        }

        void Update()
        {
            if (t >= duration) return;
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.Clamp01(t / duration);
        }
    }
}
