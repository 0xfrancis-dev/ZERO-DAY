using System;
using System.Collections.Generic;
using System.Linq;
using ZeroDay.Engine.Core;

namespace ZeroDay.Engine.Narrative
{
    /// <summary>The five campaign endings from the design document, resolved from what the player actually did.</summary>
    public static class Endings
    {
        public const string PerfectDefence = "perfect-defence", ControlledCompromise = "controlled-compromise",
            FalseAccusation = "false-accusation", TheInsider = "the-insider", GhostWins = "ghost-wins";

        private static readonly Dictionary<string, string[]> Info = new Dictionary<string, string[]>
        {
            { PerfectDefence, new[] { "PERFECT DEFENCE", "GHOST is named, the traitor is caught, every affected partner is warned and LANTERN is brought into the open." } },
            { ControlledCompromise, new[] { "CONTROLLED COMPROMISE", "The operation is stopped, but it costs something: a secret stays buried, or the response was not clean." } },
            { FalseAccusation, new[] { "FALSE ACCUSATION", "An innocent colleague was blamed while the real culprits worked on." } },
            { TheInsider, new[] { "THE INSIDER", "The betrayal inside NEXUS is exposed, but the conspiracy behind it is never fully understood." } },
            { GhostWins, new[] { "GHOST WINS", "Critical evidence was missed. The operation succeeds." } }
        };

        public static IEnumerable<string> All { get { return Info.Keys; } }
        public static string Title(string id) { string[] i; return id != null && Info.TryGetValue(id, out i) ? i[0] : "UNKNOWN"; }
        public static string Description(string id) { string[] i; return id != null && Info.TryGetValue(id, out i) ? i[1] : ""; }

        /// <summary>
        /// Precedence: wrongly blaming an innocent beats everything; a failed finale is a loss; naming only the insider
        /// is THE INSIDER; a full, clean, honest result is PERFECT DEFENCE; anything else that passed is a controlled compromise.
        /// </summary>
        public static string Resolve(bool accusedInnocent, bool passed, bool ghostIdentified, bool insiderCaught, int score, bool disclosed, bool purged, bool wrongNotifications, bool collateral)
        {
            if (accusedInnocent) return FalseAccusation;
            if (!passed) return GhostWins;
            if (!ghostIdentified) return TheInsider;
            bool perfect = score >= 90 && disclosed && !purged && insiderCaught && !wrongNotifications && !collateral;
            return perfect ? PerfectDefence : ControlledCompromise;
        }
    }
}
