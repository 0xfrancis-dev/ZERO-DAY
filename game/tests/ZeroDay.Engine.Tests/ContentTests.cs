using System;
using System.Collections.Generic;
using System.Linq;
using ZeroDay.Engine.Campaign;
using ZeroDay.Engine.Core;
using ZeroDay.Engine.Missions;
using ZeroDay.Engine.Narrative;
using ZeroDay.Engine.Persistence;
using ZeroDay.Engine.Training;

namespace ZeroDay.Engine.Tests
{
    public static partial class Program
    {
        private static void RunContentTests()
        {
            Run("characters: Daniel and GHOST exist, talk in every mission, never change trust or story, and cannot break grading", () =>
            {
                foreach (var id in CampaignManager.MissionOrder())
                {
                    foreach (var npc in new[] { "daniel", "ghost" })
                    {
                        var s = TerminalSession.ForMission(MissionCatalog.Create(id), Difficulty.Beginner);
                        int flags = s.State.Story.Flags.Count, trust = s.State.Story.Trust.Count;
                        var g = DialogueLibrary.Create(npc, s.State);
                        Check(g != null, npc + " has dialogue in " + id);
                        var r = new DialogueRunner(g, new DialogueContext { Sim = s.State, NpcId = npc });
                        Check(r.Text.Length > 10 && !r.Text.Contains("{"), npc + " opening line is complete text in " + id + ": " + r.Text);
                        for (int i = 0; i < 4 && r.IsActive && r.ChoiceTexts.Count > 0; i++) r.Choose(0);
                        Eq(flags, s.State.Story.Flags.Count, npc + " set no story flags in " + id);
                        Eq(trust, s.State.Story.Trust.Count, npc + " changed no trust in " + id);
                    }
                }
                Eq("Daniel Carter", Characters.Get("daniel").Name, "name"); Eq("GHOST", Characters.Get("ghost").Name, "name");
                Check(!DialogueLibrary.Create("ghost", TerminalSession.ForMission(new Mission06GhostProtocol(), Difficulty.Beginner).State).Nodes.Values.Any(n => n.Variants.Any(v => v.Text.ToLowerInvariant().Contains("is the ghost") || v.Text.ToLowerInvariant().Contains("i am "))), "GHOST never reveals an identity");
            });

            Run("achievements: derived from real progress, unlock once, survive save/load, ignore garbage", () =>
            {
                var p = new CampaignProfile(); var lab = new LabProgress();
                Eq(0, Achievements.Evaluate(p, lab).Count, "a new player has none");
                var ledger = new AchievementLedger();
                Eq(0, ledger.Collect(p, lab).Count, "nothing to announce");
                p.Missions["M01"] = new MissionRecord { Id = "M01", Attempts = 1, BestScore = 100, LastScore = 100, Passed = true };
                var fresh = ledger.Collect(p, lab).Select(a => a.Id).ToList();
                Check(fresh.Contains("pass-M01") && fresh.Contains("flawless"), "M01 pass + 100 unlocks: " + string.Join(",", fresh));
                Eq(0, ledger.Collect(p, lab).Count, "announced only once");
                foreach (var id in CampaignManager.MissionOrder()) p.Missions[id] = new MissionRecord { Id = id, Attempts = 1, BestScore = 95, LastScore = 95, Passed = true };
                p.RankIndex = CareerLadder.Ranks.Count - 1;
                var all = Achievements.Evaluate(p, lab);
                Check(all.Contains("all-missions") && all.Contains("sharp") && all.Contains("top-rank") && all.Contains("promoted"), "campaign badges");
                Check(!all.Contains("lab-complete") && !all.Contains("first-lesson"), "lab badges need lab progress");
                foreach (var l in LabCurriculum.All) lab.MarkDone(l.Id);
                all = Achievements.Evaluate(p, lab);
                Check(all.Contains("lab-complete") && all.Contains("track-python") && all.Contains("track-linux") && all.Contains("track-powershell") && all.Contains("track-networking"), "lab badges");
                Check(Achievements.All.Select(a => a.Id).Distinct().Count() == Achievements.All.Count, "ids unique");
                Check(Achievements.All.All(a => a.Title.Length > 2 && a.Description.Length > 5), "all have text");
                var back = AchievementLedger.FromJson(ledger.ToJson());
                Check(back.Seen.SetEquals(ledger.Seen), "ledger round-trips");
                Eq(0, AchievementLedger.FromJson("%%%").Seen.Count, "garbage ignored");
                var forged = AchievementLedger.FromJson("{\"seen\":[\"god-mode\",\"pass-M01\"]}");
                Check(forged.Seen.Count == 1 && forged.Seen.Contains("pass-M01"), "unknown ids dropped");
                Eq(0, Achievements.Evaluate(null, lab).Count, "null profile is safe");
            });

            Run("cloud save: integrity, versioning and conflict decisions never overwrite silently", () =>
            {
                var t = new DateTime(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);
                var env = CloudSaveEnvelope.Create("{\"profile\":1}", "pc-1", t, 3);
                Check(env.IsIntact && env.UpdatedUtc == "2026-12-21T12:00:00Z", "created intact, UTC ISO-8601");
                var back = CloudSaveEnvelope.FromDictionary(env.ToDictionary());
                Check(back.IsIntact && back.Version == 3 && back.DeviceId == "pc-1", "dictionary round trip");
                back.Payload = "{\"profile\":999}"; Check(!back.IsIntact, "edited payload is detected");
                Eq(SyncDecision.NothingToDo, CloudSaveSync.Decide(null, 0, false), "no cloud, nothing local");
                Eq(SyncDecision.Upload, CloudSaveSync.Decide(null, 0, true), "first upload");
                Eq(SyncDecision.NothingToDo, CloudSaveSync.Decide(env, 3, false), "in sync");
                Eq(SyncDecision.Upload, CloudSaveSync.Decide(env, 3, true), "local newer");
                Eq(SyncDecision.Download, CloudSaveSync.Decide(env, 2, false), "cloud newer");
                Eq(SyncDecision.Conflict, CloudSaveSync.Decide(env, 2, true), "both changed = ask the player");
                Eq(SyncDecision.RemoteDamaged, CloudSaveSync.Decide(back, 3, true), "damaged cloud copy is ignored, not applied");
                Check(CloudSaveSync.Explain(SyncDecision.Conflict).Contains("nothing is overwritten"), "explained honestly");
                Check(CloudSaveEnvelope.FromDictionary(null) == null, "null safe");
            });
        }
    }
}

namespace ZeroDay.Engine.Tests
{
    public static partial class Program
    {
        private static void RunAudioTests()
        {
            Run("audio: every sound is valid, bounded, non-silent, deterministic, and the hum loops cleanly", () =>
            {
                foreach (ZeroDay.Engine.Presentation.Sfx k in Enum.GetValues(typeof(ZeroDay.Engine.Presentation.Sfx)))
                {
                    var a = ZeroDay.Engine.Presentation.ToneSynth.Generate(k);
                    Check(a.Length > 100 && a.Length < ZeroDay.Engine.Presentation.ToneSynth.SampleRate * 3, k + " sensible length: " + a.Length);
                    Check(a.All(s => !float.IsNaN(s) && s >= -1f && s <= 1f), k + " samples within -1..1");
                    Check(a.Max(s => Math.Abs(s)) > 0.05f, k + " is audible");
                    Check(a.SequenceEqual(ZeroDay.Engine.Presentation.ToneSynth.Generate(k)), k + " is deterministic");
                }
                var hum = ZeroDay.Engine.Presentation.ToneSynth.Generate(ZeroDay.Engine.Presentation.Sfx.Hum);
                Check(Math.Abs(hum[0] - hum[hum.Length - 1]) < 0.08f, "hum start and end meet (no loop click)");
                Check(hum.Max(s => Math.Abs(s)) < 0.3f, "hum is quiet background");
            });
        }
    }
}
