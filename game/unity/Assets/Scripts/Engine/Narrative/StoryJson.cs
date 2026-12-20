using System;
using System.Collections.Generic;
using System.Linq;
using ZeroDay.Engine.Persistence;

namespace ZeroDay.Engine.Narrative
{
    /// <summary>JSON shape of StoryState, shared by mission saves and the campaign profile.</summary>
    public static class StoryJson
    {
        public static Dictionary<string, object> ToJson(StoryState s)
        {
            return new Dictionary<string, object>
            {
                { "player", s.PlayerName },
                { "flags", s.Flags.OrderBy(f => f, StringComparer.Ordinal).Cast<object>().ToList() },
                { "trust", s.Trust.ToDictionary(k => k.Key, k => (object)k.Value) }
            };
        }

        public static void ReadInto(StoryState s, Dictionary<string, object> d)
        {
            s.PlayerName = (string)d["player"];
            s.Flags = new HashSet<string>(((List<object>)d["flags"]).Cast<string>(), StringComparer.Ordinal);
            s.Trust = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var kv in (Dictionary<string, object>)d["trust"]) s.Trust[kv.Key] = (int)Convert.ToInt64(kv.Value);
        }
    }
}
