using System;
using System.Collections.Generic;
using ZeroDay.Engine.Core;
using ZeroDay.Engine.Missions;

namespace ZeroDay.Engine.Persistence
{
    /// <summary>Maps mission ids to factories so a save file can rebuild its mission.</summary>
    public static class MissionCatalog
    {
        private static readonly Dictionary<string, Func<MissionDefinition>> Factories =
            new Dictionary<string, Func<MissionDefinition>>(StringComparer.Ordinal)
            {
                { "M01", () => new Mission01UnknownLogin() },
                { "M02", () => new Mission02PerfectEmail() },
                { "M03", () => new Mission03SilentExecution() },
                { "M04", () => new Mission04BlindSpot() },
                { "M05", () => new Mission05Insider() },
                { "M06", () => new Mission06GhostProtocol() }
            };

        public static void Register(string id, Func<MissionDefinition> factory) { Factories[id] = factory; }

        public static MissionDefinition Create(string id)
        {
            Func<MissionDefinition> f;
            return Factories.TryGetValue(id ?? "", out f) ? f() : null;
        }

        public static IEnumerable<string> Ids { get { return Factories.Keys; } }
    }
}
