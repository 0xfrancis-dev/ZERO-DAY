using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace ZeroDay
{
    /// <summary>A world-space canvas on a monitor that shows live SOC data (refreshes twice a second).</summary>
    public class WorldMonitor : MonoBehaviour
    {
        public enum Kind { Dashboard, Log, Network, Terminal, Sign }

        Kind kind;
        Text title;
        Text body;
        string staticText;
        float timer;
        float blink;

        /// <summary>
        /// Creates the display. The anchor's forward (+Z) must point AWAY from the viewer (UI reads correctly looking along +Z).
        /// </summary>
        public static WorldMonitor Create(Transform anchor, Vector2 sizeMeters, Kind kind, string heading, string staticText = null)
        {
            const float pxWidth = 1000f;
            float pxHeight = pxWidth * sizeMeters.y / sizeMeters.x;

            var go = new GameObject("MonitorCanvas", typeof(Canvas));
            go.transform.SetParent(anchor, false);
            go.transform.localPosition = new Vector3(0f, 0f, -0.004f);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(pxWidth, pxHeight);
            rt.localScale = Vector3.one * (sizeMeters.x / pxWidth);

            Image bg = UIFactory.Panel(rt, "Glass", new Color(0.01f, 0.04f, 0.07f, 1f));
            var ol = bg.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0f, 0.9f, 1f, 0.5f);
            ol.effectDistance = new Vector2(4f, -4f);

            var m = go.AddComponent<WorldMonitor>();
            m.kind = kind;
            m.staticText = staticText;

            if (kind == Kind.Sign)
            {
                m.body = UIFactory.Label(rt, staticText, 44, UiPalette.Cyan, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UIFactory.Stretch(m.body.rectTransform, 20f, 20f, 20f, 20f);
                return m;
            }

            m.title = UIFactory.Label(rt, heading, Mathf.RoundToInt(pxHeight * 0.085f), UiPalette.Cyan, TextAnchor.UpperLeft, false, FontStyle.Bold);
            UIFactory.Stretch(m.title.rectTransform, 24f, 14f, 24f, pxHeight - 90f);
            m.body = UIFactory.Label(rt, "", Mathf.RoundToInt(pxHeight * 0.07f), UiPalette.Text, TextAnchor.UpperLeft, true);
            UIFactory.Stretch(m.body.rectTransform, 24f, 100f, 24f, 16f);
            m.Refresh();
            return m;
        }

        void Update()
        {
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = 0.5f;
            blink += 1f;
            Refresh();
        }

        static string C(Color c, string text) { return "<color=#" + ColorUtility.ToHtmlStringRGB(c) + ">" + text + "</color>"; }

        void Refresh()
        {
            if (body == null || kind == Kind.Sign) return;
            MissionManager mm = MissionManager.Instance;
            DashboardState d = mm != null ? mm.Dashboard : null;
            var sb = new StringBuilder();

            switch (kind)
            {
                case Kind.Dashboard:
                    if (d == null) { sb.Append("OFFLINE"); break; }
                    sb.AppendLine("SYSTEM STATUS: " + C(UiPalette.For(d.SystemStatus), d.SystemStatus.Upper()));
                    sb.AppendLine("THREAT LEVEL:  " + C(UiPalette.For(d.ThreatLevel), d.ThreatLevel.Upper()));
                    sb.AppendLine("ACTIVE ALERTS: " + C(d.ActiveAlerts > 0 ? UiPalette.Red : UiPalette.Green, d.ActiveAlerts.ToString("00")));
                    sb.AppendLine("NETWORK:       " + C(UiPalette.For(d.NetworkStatus), d.NetworkStatus.Upper()));
                    sb.AppendLine();
                    sb.Append(C(UiPalette.TextDim, d.CurrentMissionTitle));
                    break;

                case Kind.Log:
                    SecurityEventLogger log = SecurityEventLogger.Instance;
                    if (log == null || log.Entries.Count == 0) { sb.Append(C(UiPalette.TextDim, "NO EVENTS")); break; }
                    int n = Mathf.Min(7, log.Entries.Count);
                    for (int i = 0; i < n; i++)
                    {
                        LogEntry e = log.Entries[i];
                        sb.AppendLine(C(UiPalette.For(e.level), "[" + e.timestamp + "] " + e.message));
                    }
                    break;

                case Kind.Network:
                    NetworkStatus ns = d != null ? d.NetworkStatus : NetworkStatus.Monitored;
                    Color nc = UiPalette.For(ns);
                    string state = ns == NetworkStatus.Monitored ? "OK" : ns.Upper();
                    string[] nodes = { "GATEWAY", "AUTH SERVER", "MAIL RELAY", "FILE SERVER", "DB CLUSTER" };
                    for (int i = 0; i < nodes.Length; i++)
                    {
                        bool hot = ns != NetworkStatus.Monitored && (i == 1 || i == 3);
                        sb.AppendLine(nodes[i].PadRight(14) + C(hot ? nc : UiPalette.Green, hot ? state : "OK"));
                    }
                    break;

                case Kind.Terminal:
                    sb.AppendLine(C(UiPalette.Cyan, "NEXUS SECURE TERMINAL"));
                    string line = "STANDING BY";
                    if (mm != null)
                    {
                        switch (mm.Phase)
                        {
                            case MissionPhase.Briefing: line = "NEW ASSIGNMENT WAITING"; break;
                            case MissionPhase.AlertActive: line = "ALERT ACTIVE: INVESTIGATE"; break;
                            case MissionPhase.Investigating:
                            case MissionPhase.Analysed: line = "INVESTIGATION IN PROGRESS"; break;
                            case MissionPhase.Reported: line = "INCIDENT CLOSED"; break;
                        }
                    }
                    sb.AppendLine(line);
                    sb.AppendLine();
                    sb.Append("> PRESS [E] TO ACCESS" + (((int)blink % 2 == 0) ? "_" : " "));
                    break;
            }
            body.text = sb.ToString();
        }
    }
}
