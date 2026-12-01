using System;
using System.Globalization;

namespace ZeroDay
{
    /// <summary>Simulated SOC wall clock used for event-log timestamps. Ticked by MissionManager.</summary>
    public static class SimClock
    {
        static TimeSpan start = new TimeSpan(14, 32, 0);
        static double elapsed;

        public static void Reset(TimeSpan startTime) { start = startTime; elapsed = 0; }
        public static void Tick(float deltaSeconds) { elapsed += deltaSeconds; }

        public static TimeSpan Now
        {
            get
            {
                TimeSpan t = start + TimeSpan.FromSeconds(elapsed);
                return new TimeSpan(t.Hours, t.Minutes, t.Seconds);
            }
        }

        public static string NowString { get { return Now.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture); } }
    }
}
