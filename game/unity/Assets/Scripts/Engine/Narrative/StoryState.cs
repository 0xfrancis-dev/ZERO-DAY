using System;
using System.Collections.Generic;

namespace ZeroDay.Engine.Narrative
{
    /// <summary>Persistent narrative memory: who the player is, what they did, and how colleagues feel about it.</summary>
    public sealed class StoryState
    {
        public const int MinTrust = -5, MaxTrust = 5;

        public string PlayerName = "Trainee";
        public HashSet<string> Flags = new HashSet<string>(StringComparer.Ordinal);
        public Dictionary<string, int> Trust = new Dictionary<string, int>(StringComparer.Ordinal);

        public bool Has(string flag) { return Flags.Contains(flag); }
        public void Set(string flag) { Flags.Add(flag); }

        public int GetTrust(string character) { int v; return Trust.TryGetValue(character, out v) ? v : 0; }

        public int AddTrust(string character, int delta)
        {
            int v = Math.Max(MinTrust, Math.Min(MaxTrust, GetTrust(character) + delta));
            Trust[character] = v;
            return v;
        }

        public StoryState Clone() { var c = new StoryState(); c.CopyFrom(this); return c; }

        public void CopyFrom(StoryState o)
        {
            PlayerName = o.PlayerName;
            Flags = new HashSet<string>(o.Flags, StringComparer.Ordinal);
            Trust = new Dictionary<string, int>(o.Trust, StringComparer.Ordinal);
        }

        public static string FormatTrust(int v) { return v > 0 ? "+" + v : v.ToString(); }
    }

    public sealed class Character
    {
        public string Id, Name, Title;
    }

    public static class Characters
    {
        private static readonly Dictionary<string, Character> Known = new Dictionary<string, Character>(StringComparer.Ordinal)
        {
            { "maya", new Character { Id = "maya", Name = "Maya Okafor", Title = "Senior Security Analyst" } },
            { "elias", new Character { Id = "elias", Name = "Elias Reed", Title = "Incident Response Lead" } },
            { "shaw", new Character { Id = "shaw", Name = "Director Evelyn Shaw", Title = "NEXUS Director" } },
            { "daniel", new Character { Id = "daniel", Name = "Daniel Carter", Title = "Systems Administrator" } },
            { "ghost", new Character { Id = "ghost", Name = "GHOST", Title = "Unknown" } }
        };

        public static bool IsKnown(string id) { return id != null && Known.ContainsKey(id); }

        public static Character Get(string id)
        {
            Character c;
            return id != null && Known.TryGetValue(id, out c) ? c : new Character { Id = id ?? "?", Name = id ?? "Unknown", Title = "" };
        }
    }
}
