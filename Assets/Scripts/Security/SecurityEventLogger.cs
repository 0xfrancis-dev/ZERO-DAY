using System.Collections.Generic;
using UnityEngine;

namespace ZeroDay
{
    /// <summary>Timestamped, newest-first, de-duplicated security event log.</summary>
    public class SecurityEventLogger : MonoBehaviour
    {
        public static SecurityEventLogger Instance { get; private set; }
        public const int MaxEntries = 500;

        readonly List<LogEntry> entries = new List<LogEntry>();   // index 0 = newest
        readonly HashSet<string> onceKeys = new HashSet<string>();

        public IReadOnlyList<LogEntry> Entries { get { return entries; } }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public LogEntry Log(string message, LogCategory category = LogCategory.System, LogLevel level = LogLevel.Info)
        {
            string stamp = SimClock.NowString;
            if (entries.Count > 0 && entries[0].message == message && entries[0].timestamp == stamp) return null;

            var entry = new LogEntry { timestamp = stamp, category = category, level = level, message = message };
            entries.Insert(0, entry);
            if (entries.Count > MaxEntries) entries.RemoveAt(entries.Count - 1);
            GameEvents.RaiseLogEntryAdded(entry);
            return entry;
        }

        /// <summary>Logs only the first time a key is seen this mission (prevents duplicate events).</summary>
        public LogEntry LogOnce(string key, string message, LogCategory category = LogCategory.System, LogLevel level = LogLevel.Info)
        {
            if (!onceKeys.Add(key)) return null;
            return Log(message, category, level);
        }

        public void Clear()
        {
            entries.Clear();
            onceKeys.Clear();
            GameEvents.RaiseLogCleared();
        }

        public List<LogEntry> SnapshotChronological()
        {
            var copy = new List<LogEntry>(entries);
            copy.Reverse();
            return copy;
        }
    }
}
