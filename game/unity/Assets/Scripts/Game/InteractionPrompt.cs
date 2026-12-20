using UnityEngine;
using UnityEngine.UI;

namespace ZeroDay.Game
{
    public class InteractionPrompt : MonoBehaviour
    {
        public Text label;

        private void Awake()
        {
            if (label == null) label = GetComponent<Text>();
            label.font = UiFonts.Sans;
            label.fontSize = 28;
            Hide();
        }

        public void Show(string text)
        {
            if (label.text != text) label.text = text;
            if (!label.enabled) label.enabled = true;
        }

        public void Hide() { if (label != null && label.enabled) label.enabled = false; }
    }
}
