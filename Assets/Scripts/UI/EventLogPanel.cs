using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace ZeroDay
{
    /// <summary>Persistent right-hand security event log: newest first, scrollable, colour coded.</summary>
    public class EventLogPanel
    {
        const int MaxShown = 80;
        Text body;
        Text count;
        ScrollRect scroll;

        public RectTransform Build(RectTransform parent)
        {
            RectTransform card = UIFactory.Card(parent, "Event Log", UiPalette.Cyan, 8f, 16);

            RectTransform head = UIFactory.Rect("Head", card);
            UIFactory.HLayout(head, 8f);
            UIFactory.Size(head.gameObject, prefH: 44f);
            Text title = UIFactory.Label(head, "SECURITY EVENT LOG", 26, UiPalette.Cyan, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UIFactory.Size(title.gameObject, flexW: 1f);
            count = UIFactory.Label(head, "0", 22, UiPalette.TextDim, TextAnchor.MiddleRight);
            UIFactory.Size(count.gameObject, prefW: 80f, flexW: 0f);

            UIFactory.Divider(card, new Color(1f, 1f, 1f, 0.1f));

            RectTransform content;
            scroll = UIFactory.ScrollView(card, "Scroll", out content, new Color(0f, 0f, 0f, 0.25f));
            UIFactory.Size(scroll.gameObject, flexH: 1f);
            body = UIFactory.Label(content, "", 20, UiPalette.Text, TextAnchor.UpperLeft, true);
            Refresh();
            return card;
        }

        public void Refresh()
        {
            if (body == null) return;
            SecurityEventLogger log = SecurityEventLogger.Instance;
            if (log == null || log.Entries.Count == 0)
            {
                body.text = "<color=#" + ColorUtility.ToHtmlStringRGB(UiPalette.TextDim) + ">NO EVENTS RECORDED</color>";
                count.text = "0";
                return;
            }

            var sb = new StringBuilder();
            int n = Mathf.Min(MaxShown, log.Entries.Count);
            for (int i = 0; i < n; i++)
            {
                LogEntry e = log.Entries[i];
                sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(UiPalette.For(e.level))).Append('>')
                  .Append(e.Formatted).Append("</color>\n\n");
            }
            body.text = sb.ToString();
            count.text = log.Entries.Count.ToString();
            scroll.verticalNormalizedPosition = 1f;   // newest entry is at the top
        }
    }
}
