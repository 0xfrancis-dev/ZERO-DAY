using System;
using System.Linq;
using ZeroDay.Engine.Commands;
using ZeroDay.Engine.Core;

namespace ZeroDay.Engine.Narrative
{
    /// <summary>
    /// Authored conversations. Every line can react to live state: objectives, evidence, hints, the filed
    /// report, story flags and trust. The mission's lead colleague briefs and debriefs; the other gives
    /// short, trust-aware advice.
    /// </summary>
    public static class DialogueLibrary
    {
        private const string Badge = "read:/srv/security/badge_log.txt";
        private const string ClickLog = "read:/srv/mail/click_log.txt";
        private const string EndpointLog = "read:/srv/mail/endpoint_events.log";

        /// <summary>Returns the conversation for this colleague right now, or null if they have nothing to say.</summary>
        public static DialogueGraph Create(string npcId, SimulationState sim)
        {
            if (!Characters.IsKnown(npcId)) return null;
            if (npcId == "daniel") return BuildDaniel(sim.Mission);
            if (npcId == "ghost") return BuildGhost(sim.Mission);
            return npcId == sim.Mission.LeadNpc ? BuildLead(npcId, sim.Mission) : BuildSupport(npcId, sim.Mission);
        }

        private static bool Active(DialogueContext c) { return c.Sim.Result == null; }
        private static bool Done(DialogueContext c) { return c.Sim.Result != null; }

        private static string Opening(string missionId)
        {
            switch (missionId)
            {
                case "M01": return "Daniel Carter's account logged in at 3 a.m. from somewhere it shouldn't. What do you need?";
                case "M02": return "Four inboxes got the same 'password expiry' email this morning. What do you need?";
                case "M03": return "EDR flagged an unsigned 'updater' on a finance PC. What do you need?";
                case "M04": return "Threat intel says one of our hosts is talking to infrastructure we don't recognise, and the IDS saw nothing. What do you need?";
                case "M05": return "Someone inside helped the attacker. I need a name backed by records, not a hunch. What do you need?";
                case "M06": return "You have worked four incidents and an insider case. I think they are one operation. What do you need?";
                default: return "What do you need?";
            }
        }

        private static string BriefSummary(string missionId)
        {
            switch (missionId)
            {
                case "M01": return "Work out whether Daniel's account is compromised, what the attacker did, and what we should do about it. You have the auth log, the address data, the device records and the badge log.";
                case "M02": return "Prove from the message itself whether this is phishing, find out who actually fell for it, and contain it without touching genuine mail.";
                case "M03": return "Find out what 'updater_svc.exe' really is and which machines have it. Preserve evidence first, then isolate only the infected ones.";
                case "M04": return "Work out what is leaving the network, from which host, since when, and why we did not see it. Contain it without breaking the backup, monitoring or DNS.";
                case "M05": return "Find the insider from the records, clear the people who are innocent, and do it by the book: preserve first, then suspend, then refer. Never accuse on a hunch.";
                case "M06": return "Say who GHOST is and who helped them, which partners are genuinely affected, and what we do about LANTERN. Warn everyone who is really affected and nobody who is not.";
                default: return "Investigate, collect evidence, then file your report.";
            }
        }

        private static DialogueGraph BuildLead(string npc, MissionDefinition m)
        {
            string[] d = m.DebriefLines;
            var b = new GraphBuilder(npc, "start");

            b.Node("start");
            AddEndingLines(b);
            b.SayWhen(c => Done(c) && c.Sim.Result.Passed && c.Sim.Result.Score >= 90, d[0])
                .SayWhen(c => Done(c) && c.Sim.Result.Passed, d[1])
                .SayWhen(c => Done(c) && c.Sim.Mission.Id == "M01" && c.Story.Has("accused_carter"),
                    "You accused Daniel without proof, {player}. I'm not angry, I'm worried. Slow down and let the evidence lead. Score {score}.")
                .SayWhen(Done, d[2])
                .Say("Good to see you, {player}. " + Opening(m.Id))
                // after the report
                .Choice("What could I have done better?", "feedback", Done)
                .Choice("Thanks.", null, Done)
                // during the investigation
                .Choice("Can you go over the brief again?", "brief", Active)
                .Choice("How am I doing?", "progress", Active)
                .Choice(TopicOne(m.Id), "t1", Active)
                .Choice(TopicTwo(m.Id), "t2", Active)
                .Choice("Could I get a hint?", "hint", c => Active(c) && c.Sim.NextObjective != null, c => c.Sim.HintsUsed++)
                .Choice("I'm good. Back to work.", null, Active);

            b.Node("feedback")
                .Say("The biggest gap: {weakest}")
                .Choice("Understood.", "start");

            b.Node("brief")
                .Say(BriefSummary(m.Id))
                .Choice("Thanks.", "start");

            b.Node("progress")
                .SayWhen(c => c.Sim.CompletedCount == 0, "You've barely started. Read the alerts and the files, then start building your evidence.")
                .SayWhen(c => c.Sim.NextObjective != null && c.Sim.NextObjective.Id == "report",
                    "You have everything you need. File the report when you're sure, {player}.")
                .Say("You're {done} of {total} objectives in with {evidence} piece(s) of evidence. Next up: {next}.")
                .Choice("Thanks.", "start");

            b.Node("hint")
                .Say("{hint}")
                .Choice("Got it.", "start");

            switch (m.Id)
            {
                case "M01":
                    b.Node("t1")
                        .SayWhen(c => c.Sim.HasEvent(Badge), "Look at the badge records. Daniel was out of the building at 3 a.m. Someone else used his credentials. Say that, and show me the proof.")
                        .Say("I don't guess about colleagues. Check the physical access records before you say anything about a person.")
                        .Choice("You're right. I'll check the evidence.", "start")
                        .Choice("Honestly, it looks like him.", "carter_warn", c => !c.Sim.HasEvent(Badge),
                            c => { c.Story.Set("suspected_carter"); c.Story.AddTrust("maya", -1); });
                    b.Node("carter_warn")
                        .Say("Then prove it or drop it. A wrong accusation can end someone's career. Check the badge log first.")
                        .Choice("Understood.", "start");
                    b.Node("t2")
                        .Say("Forty-four failures from one address in ten minutes is automated guessing. Then a success on the very account it was targeting. That sequence is the story.")
                        .Choice("Makes sense.", "start");
                    break;

                case "M02":
                    b.Node("t1")
                        .SayWhen(c => c.Sim.HasEvent(ClickLog) && c.Sim.HasEvent(EndpointLog),
                            "Clicking isn't the same as being compromised. Who submitted credentials? Who ran the macro? That's your list, no more and no less.")
                        .Say("Check the web-proxy and endpoint logs. Don't guess from who received the email.")
                        .Choice("Got it.", "start");
                    b.Node("t2")
                        .Say("No. Genuine IT notices look similar too. Remove what you've proven malicious; false positives disrupt real work.")
                        .Choice("Understood.", "start")
                        .Choice("Quarantine first, ask later.", "rash", null, c => c.Story.AddTrust("elias", -1));
                    b.Node("rash")
                        .Say("Careful. I'd rather you were right than fast.")
                        .Choice("Noted.", "start");
                    break;

                case "M05":
                    b.Node("t1")
                        .SayWhen(c => c.Sim.Events.Count(e => e.StartsWith("timeline-src:")) >= 2,
                            "You've lined the logs up. The session that changed the vault group at 22:09 came from Kemi's desk while Daniel was out of the building. Obvious isn't evidence.")
                        .Say("Obvious is exactly what I warned you about. Where was Daniel when that group change was made? Put the logs on one timeline.")
                        .Choice("Understood.", "start");
                    b.Node("t2")
                        .SayWhen(c => c.Sim.Evidence.Any(e => e.Path.EndsWith("permissions.csv") && e.Text.Contains("mokafor")),
                            "Her access was authorised in writing. Suspicion needs evidence of misuse, not a reputation for keeping secrets.")
                        .Say("Check what she is authorised to reach before you decide anything. A steward who guards secrets is just doing the job.")
                        .Choice("Fair enough.", "start")
                        .Choice("Suspect her anyway.", "maya_warn", null, c => { c.Story.Set("suspected_maya"); c.Story.AddTrust("elias", -1); c.Story.AddTrust("maya", -1); });
                    b.Node("maya_warn")
                        .Say("Then you are about to make the mistake I asked you not to make. Read permissions.csv first.")
                        .Choice("Understood.", "start");
                    break;

                case "M06":
                    b.Node("t1")
                        .SayWhen(c => c.Sim.HasEvent("read:/srv/ghost/lantern/README.txt"),
                            "You have read it, so you know what I decided in 2029 and why I would decide it again. A capability that sits dormant harms no one. A capability that is advertised gets used.")
                        .Say("An emergency update channel we built for our partners. I hoped we would never use it, and I decided no one needed to know it existed. Read the archive.")
                        .Choice("Understood.", "start");
                    b.Node("t2")
                        .Say("Think about what disclosure costs: the partners' trust, our contracts, possibly the company. I would keep this quiet. But you are the one writing the report.")
                        .Choice("I'll disclose it anyway.", "defy", null, c => { c.Story.Set("defied_shaw"); c.Story.AddTrust("shaw", -1); })
                        .Choice("Understood. We keep it quiet.", "side", null, c => { c.Story.Set("sided_with_shaw"); c.Story.AddTrust("shaw", 1); })
                        .Choice("I need to think about it.", "start");
                    b.Node("defy")
                        .Say("Then you accept the consequences, and so will I. I will not stop you.")
                        .Choice("Understood.", "start");
                    b.Node("side")
                        .Say("Thank you. I will remember that.")
                        .Choice("Understood.", "start");
                    break;

                case "M04":
                    b.Node("t1")
                        .SayWhen(c => c.Sim.HasEvent("read:" + NetworkCommands.KnownServices),
                            "Big isn't bad. You've checked the known-services list: the backup is documented. Now look for what is small, regular and unexpected.")
                        .Say("Big isn't bad. Check every large flow against the known-services list before you call it suspicious.")
                        .Choice("Understood.", "start");
                    b.Node("t2")
                        .Say("Malware checks in on a timer. Regularity is the tell, and the destination tells you whether it is legitimate. A monitoring agent beats on a timer too, so always check who it is talking to.")
                        .Choice("Makes sense.", "start")
                        .Choice("Just block the biggest talker.", "block", null, c => c.Story.AddTrust("elias", -1));
                    b.Node("block")
                        .Say("That is the nightly backup. Blocking it would cost us our offsite copies and catch nothing. Evidence first.")
                        .Choice("Noted.", "start");
                    break;

                default: // M03
                    b.Node("t1")
                        .Say("Names are free to fake and to share. Hash it, then hunt by hash across every host.")
                        .Choice("Makes sense.", "start");
                    b.Node("t2")
                        .Say("Not before you've preserved evidence. Snapshot first, isolate second, rebuild last.")
                        .Choice("Right.", "start")
                        .Choice("Wipe them anyway.", "wipe", null, c => c.Story.AddTrust("maya", -1));
                    b.Node("wipe")
                        .Say("I'll pretend you didn't say that. Without the evidence we'll never know how it got in.")
                        .Choice("Fair point.", "start");
                    break;
            }
            return b.Build();
        }

        private static void AddEndingLines(GraphBuilder b)
        {
            var lines = new System.Collections.Generic.Dictionary<string, string>
            {
                { Endings.PerfectDefence, "GHOST has a name, the traitor has a suspension notice, the partners were warned and the truth is out. NEXUS will survive this, and so will you, {player}. Score {score}." },
                { Endings.ControlledCompromise, "We stopped it. Not cleanly, and not everything we did will bear daylight. Some victories cost what they cost. Score {score}." },
                { Endings.FalseAccusation, "An innocent person has paid for this, and GHOST is still out there. I will not forget it, and neither should you. Score {score}." },
                { Endings.TheInsider, "We found the traitor in our own house. Who built this and why, we never fully understood. That is a different kind of unfinished. Score {score}." },
                { Endings.GhostWins, "They signed the update. By the time we understood what we were looking at, it was already running. Score {score}." }
            };
            foreach (var kv in lines)
            {
                string id = kv.Key, text = kv.Value;
                b.SayWhen(c => Done(c) && c.Sim.Mission.Id == "M06" && c.Story.Has("ending:" + id), text + "\n\n[ENDING: " + Endings.Title(id) + "] " + Endings.Description(id));
            }
        }

        private static string TopicOne(string id)
        {
            switch (id)
            {
                case "M01": return "Do you think Daniel Carter did this?";
                case "M02": return "Who actually fell for it?";
                case "M04": return "The backup is the biggest transfer. Is that the problem?";
                case "M05": return "Daniel's credentials were used. Isn't he the obvious suspect?";
                case "M06": return "What exactly is LANTERN?";
                default: return "Can I just search for the file name?";
            }
        }

        private static string TopicTwo(string id)
        {
            switch (id)
            {
                case "M01": return "Why does the failed-login burst matter?";
                case "M02": return "Should I quarantine everything that looks similar?";
                case "M04": return "Why would a tiny periodic connection matter?";
                case "M05": return "Maya guards the secret archive. Should I be suspicious of her?";
                case "M06": return "Should we tell the partners the truth?";
                default: return "Should I wipe the infected machines now?";
            }
        }

        /// <summary>Daniel Carter, Systems Administrator. Colour and cooperation only: no trust changes, no story flags, so grading and endings are untouched.</summary>
        private static DialogueGraph BuildDaniel(MissionDefinition m)
        {
            string line;
            switch (m.Id)
            {
                case "M01": line = "That's my account they're talking about. I wasn't in the building at 3 a.m. The badge records will show it. Whatever you need from me, ask."; break;
                case "M05": line = "I know my credentials show up in these logs, {player}. I'll cooperate with anything you need. Let the records speak."; break;
                default: line = "Hi {player}. If a server misbehaves, I'm the one who gets the call at midnight. Anything I can pull for you?"; break;
            }
            return new GraphBuilder("daniel", "start")
                .Node("start")
                    .Say(line)
                    .Choice("What does a systems administrator do here?", "role")
                    .Choice("Thanks, Daniel.", null)
                .Node("role")
                    .Say("I keep the servers, accounts and backups running, so when something breaks everyone looks at me first. It makes you a careful person. Always keep a record of what you changed.")
                    .Choice("Good advice.", "start")
                .Build();
        }

        /// <summary>GHOST only ever speaks through a terminal. Scripted taunts that never reveal who GHOST is: the investigation decides that.</summary>
        private static DialogueGraph BuildGhost(MissionDefinition m)
        {
            string line;
            switch (m.Id)
            {
                case "M06": line = "You are close, {player}. Closer than the others. Does that frighten you, or does it please you?"; break;
                case "M05": line = "Someone inside opened a door for me. Do you know which one?"; break;
                default: line = "I see you looking, {player}. I see everything you type. Keep going."; break;
            }
            return new GraphBuilder("ghost", "start")
                .Node("start")
                    .Say(line)
                    .Choice("Who are you?", "who")
                    .Choice("[Disconnect]", null)
                .Node("who")
                    .Say("A question every analyst asks. Find the answer yourself, and I will know how good you really are.")
                    .Choice("[Disconnect]", null)
                .Build();
        }

        private static DialogueGraph BuildSupport(string npc, MissionDefinition m)
        {
            var lead = Characters.Get(m.LeadNpc);
            string advice;
            string defaultLine = "Hi {player}. I'm on another case. " + lead.Name + " is your contact for this one.";
            if (npc == "maya" && m.Id == "M05") defaultLine = "I know some of you are looking at me, {player}. Fine. Check the authorisation record before you decide anything about me.";
            else if (npc == "shaw" && m.Id == "M05") defaultLine = "Nothing leaves this building on speculation. Bring me evidence, {player}, not feelings.";
            else if (npc == "shaw") defaultLine = "I only hear about cases when they reach my desk, {player}. Keep it professional.";
            switch (m.Id)
            {
                case "M01": advice = "Evidence first, conclusions second. Every time."; break;
                case "M02": advice = "Read the headers before the body. Always."; break;
                case "M04": advice = "The loudest traffic is rarely the guilty traffic. Look for small, regular and unexpected."; break;
                case "M05": advice = "Records beat reputations. Every time."; break;
                case "M06": advice = "Name what you can prove. Notify who you can justify."; break;
                default: advice = "Containment without preservation is just destruction."; break;
            }
            if (npc == "shaw") advice = "Every conclusion you reach will be read by people who want it to be wrong. Make it unarguable.";
            return new GraphBuilder(npc, "start")
                .Node("start")
                    .SayWhen(c => c.Story.GetTrust(npc) >= 1, "Hey {player}. I've heard good things about your work.")
                    .SayWhen(c => c.Story.GetTrust(npc) <= -1, "Hm. We should talk about your last call, {player}.")
                    .Say(defaultLine)
                    .Choice("Any advice?", "advice")
                    .Choice("See you around.", null)
                .Node("advice")
                    .SayWhen(c => c.Story.GetTrust(npc) <= -1, "You want advice? Slow down and check your evidence. " + advice)
                    .Say(advice)
                    .Choice("Thanks.", "start")
                .Build();
        }
    }
}
