using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using ZeroDay.Engine.Core;
using ZeroDay.Engine.Narrative;

namespace ZeroDay.Engine.Persistence
{
    /// <summary>
    /// Serialises a TerminalSession to JSON and rebuilds it. Only the DIFFERENCES from the mission's
    /// pristine file system are stored, so saves stay small. The envelope carries a format version and a
    /// SHA-256 checksum that detects corruption and casual edits. The checksum is NOT a security boundary:
    /// a local save can always be forged, which is why official progress is validated server-side.
    /// </summary>
    public static class SaveGame
    {
        public const int CurrentVersion = 1;

        // ---------- save ----------

        public static string Save(TerminalSession s)
        {
            var st = s.State;
            var payload = new Dictionary<string, object>
            {
                { "mission", st.Mission.Id },
                { "difficulty", s.Mode.ToString() },
                { "cwd", s.Cwd },
                { "env", s.Env.ToDictionary(k => k.Key, k => (object)k.Value) },
                { "history", s.History.Cast<object>().ToList() },
                { "hints", st.HintsUsed },
                { "commands", st.CommandCount },
                { "rank", st.PlayerRank },
                { "events", st.Events.OrderBy(e => e, StringComparer.Ordinal).Cast<object>().ToList() },
                { "story", StoryJson.ToJson(st.Story) },
                { "attempt", st.AttemptId },
                { "transcript", st.Transcript.Select(t => (object)new Dictionary<string, object>
                    { { "k", t.Kind }, { "t", t.Text }, { "n", t.Npc ?? "" }, { "c", t.Conversation } }).ToList() },
                { "nextConv", st.NextConversationId },
                { "objectivesDone", st.Objectives.Where(o => o.Completed).Select(o => (object)o.Id).ToList() },
                { "nextEvidenceId", st.NextEvidenceId },
                { "evidence", st.Evidence.Select(e => (object)new Dictionary<string, object>
                    { { "id", e.Id }, { "path", e.Path }, { "line", e.Line }, { "text", e.Text }, { "note", e.Note } }).ToList() },
                { "result", st.Result == null ? null : (object)new Dictionary<string, object>
                    { { "passed", st.Result.Passed }, { "score", st.Result.Score }, { "rating", st.Result.Rating },
                      { "feedback", st.Result.Feedback.Cast<object>().ToList() } } }
            };

            var dirs = new List<object>(); var files = new List<object>();
            var baseline = st.Mission.BuildFileSystem();
            var nodes = new List<FsNode>();
            Walk(s.Fs.Root, nodes);
            foreach (var n in nodes)
            {
                var b = baseline.Get(n.Path);
                if (n.IsDirectory)
                {
                    if (b == null) dirs.Add(Entry(n));
                }
                else if (b == null || b.IsDirectory || b.Content != n.Content || b.Owner != n.Owner || b.Group != n.Group || b.Mode != n.Mode)
                {
                    var e = Entry(n); e["content"] = n.Content; files.Add(e);
                }
            }
            var deleted = new List<object>();
            var baseNodes = new List<FsNode>();
            Walk(baseline.Root, baseNodes);
            foreach (var b in baseNodes)
                if (s.Fs.Get(b.Path) == null && s.Fs.Get(VirtualFileSystem.ParentPath(b.Path)) != null) deleted.Add(b.Path);
            payload["deleted"] = deleted;
            payload["dirs"] = dirs;
            payload["files"] = files;

            string payloadJson = Json.Serialize(payload);
            var envelope = new Dictionary<string, object>
            {
                { "version", CurrentVersion },
                { "checksum", Sha256Hex(payloadJson) },
                { "payload", payloadJson }
            };
            return Json.Serialize(envelope);
        }

        private static Dictionary<string, object> Entry(FsNode n)
        {
            return new Dictionary<string, object>
            {
                { "path", n.Path }, { "owner", n.Owner }, { "group", n.Group }, { "mode", n.Mode }
            };
        }

        private static void Walk(FsNode node, List<FsNode> list)
        {
            foreach (var c in node.Children.Values) { list.Add(c); if (c.IsDirectory) Walk(c, list); }
        }

        // ---------- load ----------

        /// <summary>Rebuilds a session. Never throws: returns null and sets <paramref name="error"/> on failure.</summary>
        public static TerminalSession Load(string json, out string error)
        {
            try { return LoadCore(json, out error); }
            catch (Exception ex) when (ex is FormatException || ex is InvalidCastException || ex is KeyNotFoundException
                                       || ex is InvalidOperationException || ex is ArgumentException || ex is OverflowException)
            {
                error = "Save file is damaged: " + ex.Message;
                return null;
            }
        }

        private static TerminalSession LoadCore(string json, out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(json)) { error = "Save file is empty."; return null; }
            var env = Json.Parse(json) as Dictionary<string, object>;
            if (env == null) { error = "Save file is not a valid save."; return null; }

            long version = Int(env, "version");
            if (version != CurrentVersion) { error = "Unsupported save version " + version + " (this build reads version " + CurrentVersion + ")."; return null; }
            string payloadJson = Str(env, "payload");
            if (!string.Equals(Sha256Hex(payloadJson), Str(env, "checksum"), StringComparison.OrdinalIgnoreCase))
            { error = "Save file failed its integrity check (corrupted or modified)."; return null; }

            var p = (Dictionary<string, object>)Json.Parse(payloadJson);
            var mission = MissionCatalog.Create(Str(p, "mission"));
            if (mission == null) { error = "Save refers to an unknown mission '" + Str(p, "mission") + "'."; return null; }
            Difficulty mode;
            if (!Enum.TryParse(Str(p, "difficulty"), out mode)) { error = "Save has an invalid difficulty."; return null; }

            var session = TerminalSession.ForMission(mission, mode);
            var st = session.State;

            foreach (var d in List(p, "dirs").Cast<Dictionary<string, object>>())
                session.Fs.MakeDir(Str(d, "path"), Str(d, "owner"), Str(d, "group"), (int)Int(d, "mode"));
            foreach (var f in List(p, "files").Cast<Dictionary<string, object>>())
                session.Fs.WriteFile(Str(f, "path"), Str(f, "content"), Str(f, "owner"), Str(f, "group"), (int)Int(f, "mode"));

            if (p.ContainsKey("deleted"))
                foreach (var path in List(p, "deleted").Cast<string>()) session.Fs.Remove(path);

            string cwd = Str(p, "cwd");
            var cwdNode = session.Fs.Get(cwd);
            session.Cwd = cwdNode != null && cwdNode.IsDirectory ? cwd : session.User.Home;

            foreach (var kv in (Dictionary<string, object>)p["env"]) session.Env[kv.Key] = (string)kv.Value;
            session.History.AddRange(List(p, "history").Cast<string>());
            st.HintsUsed = (int)Int(p, "hints");
            st.CommandCount = (int)Int(p, "commands");
            st.PlayerRank = Str(p, "rank");
            foreach (var e in List(p, "events").Cast<string>()) st.RecordEvent(e);
            var done = new HashSet<string>(List(p, "objectivesDone").Cast<string>());
            foreach (var o in st.Objectives) o.Completed = done.Contains(o.Id);
            foreach (var e in List(p, "evidence").Cast<Dictionary<string, object>>())
                st.Evidence.Add(new EvidenceItem { Id = Str(e, "id"), Path = Str(e, "path"), Line = (int)Int(e, "line"), Text = Str(e, "text"), Note = Str(e, "note") });
            st.NextEvidenceId = (int)Int(p, "nextEvidenceId");

            if (p.ContainsKey("story")) StoryJson.ReadInto(st.Story, (Dictionary<string, object>)p["story"]);
            if (p.ContainsKey("attempt")) st.AttemptId = (int)Convert.ToInt64(p["attempt"]);
            if (p.ContainsKey("transcript"))
                foreach (var t in ((List<object>)p["transcript"]).Cast<Dictionary<string, object>>())
                    st.Transcript.Add(new TranscriptEntry { Kind = Str(t, "k"), Text = Str(t, "t"), Npc = Str(t, "n") == "" ? null : Str(t, "n"), Conversation = (int)Convert.ToInt64(t["c"]) });
            if (p.ContainsKey("nextConv")) st.NextConversationId = (int)Convert.ToInt64(p["nextConv"]);

            var r = p["result"] as Dictionary<string, object>;
            if (r != null)
                st.Result = new MissionResult
                {
                    Passed = (bool)r["passed"], Score = (int)Int(r, "score"), Rating = Str(r, "rating"),
                    Feedback = List(r, "feedback").Cast<string>().ToList()
                };
            return session;
        }

        // ---------- store helpers ----------

        public static void SaveToStore(ISaveStore store, string slot, TerminalSession s) { store.Write(slot, Save(s)); }

        /// <summary>Loads the slot, falling back to its automatic backup if the main file is damaged.</summary>
        public static TerminalSession LoadFromStore(ISaveStore store, string slot, out string error)
        {
            error = null;
            string firstError = null;
            foreach (var name in new[] { slot, slot + ".bak" })
            {
                if (!store.Exists(name)) continue;
                string err;
                var s = Load(store.Read(name), out err);
                if (s != null) { error = null; return s; }
                if (firstError == null) firstError = err;
            }
            error = firstError ?? "No save found in slot '" + slot + "'.";
            return null;
        }

        // ---------- helpers ----------

        private static string Sha256Hex(string text)
        {
            using (var sha = SHA256.Create())
                return string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(text ?? "")).Select(b => b.ToString("x2")));
        }

        private static string Str(Dictionary<string, object> d, string key) { return (string)d[key]; }
        private static long Int(Dictionary<string, object> d, string key) { return Convert.ToInt64(d[key]); }
        private static List<object> List(Dictionary<string, object> d, string key) { return (List<object>)d[key]; }
    }
}
