using UnityEngine;

namespace ZeroDay
{
    /// <summary>Single source of truth for the ZERO//DAY colour language.</summary>
    public static class UiPalette
    {
        public static readonly Color Black = new Color32(4, 7, 12, 255);
        public static readonly Color Navy = new Color32(8, 14, 26, 255);
        public static readonly Color Panel = new Color32(13, 22, 38, 255);
        public static readonly Color BlueGrey = new Color32(34, 48, 70, 255);
        public static readonly Color Cyan = new Color32(0, 229, 255, 255);
        public static readonly Color ElectricBlue = new Color32(41, 121, 255, 255);
        public static readonly Color Green = new Color32(0, 230, 118, 255);
        public static readonly Color Yellow = new Color32(255, 214, 0, 255);
        public static readonly Color Red = new Color32(255, 61, 87, 255);
        public static readonly Color Text = new Color32(220, 232, 245, 255);
        public static readonly Color TextDim = new Color32(120, 140, 165, 255);

        public static Color For(ThreatLevel t)
        {
            switch (t)
            {
                case ThreatLevel.Low: return Green;
                case ThreatLevel.Elevated: return Yellow;
                default: return Red;
            }
        }

        public static Color For(Severity s)
        {
            switch (s)
            {
                case Severity.Low: return Green;
                case Severity.Medium: return Yellow;
                default: return Red;
            }
        }

        public static Color For(SystemStatus s)
        {
            switch (s)
            {
                case SystemStatus.Online: return Green;
                case SystemStatus.Degraded: return Yellow;
                default: return Red;
            }
        }

        public static Color For(NetworkStatus n)
        {
            switch (n)
            {
                case NetworkStatus.Monitored: return Green;
                case NetworkStatus.Restricted: return Cyan;
                case NetworkStatus.Degraded: return Yellow;
                default: return Red;
            }
        }

        public static Color For(LogLevel l)
        {
            switch (l)
            {
                case LogLevel.Success: return Green;
                case LogLevel.Warning: return Yellow;
                case LogLevel.Critical: return Red;
                default: return Text;
            }
        }
    }
}
