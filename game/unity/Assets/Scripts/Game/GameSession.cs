using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using ZeroDay.Engine.Campaign;
using ZeroDay.Engine.Core;
using ZeroDay.Engine.Persistence;
using ZeroDay.Engine.Training;
using ZeroDay.Engine.Presentation;
using ZeroDay.Engine.Server;

namespace ZeroDay.Game
{
    /// <summary>
    /// Owns the career profile and the active investigation, and (optionally) the connection to the server.
    ///
    /// OFFLINE: everything is local and promotions are provisional.
    /// ONLINE:  the client never decides official progress. Each attempt is opened on the server; when you file your report the
    ///          game uploads a transcript of what you did, the server replays it, and the server's profile replaces the local one.
    ///          Promotions are requested from the server and use the certificates it holds.
    /// </summary>
    public partial class GameSession : MonoBehaviour
    {
        public const string Slot = "autosave";
        private const string LegacyPrefToken = "zd.token", PrefUrl = "zd.url", PrefPending = "zd.pendingAttempt";
        public static GameSession Instance { get; private set; }

        public TerminalViewModel Terminal { get; private set; }
        public CampaignManager Campaign { get; private set; }
        public OfflineQualifications Qualifications { get; private set; }
        public Difficulty CurrentDifficulty { get; private set; }

        public BackendClient Backend { get; } = new BackendClient();
        public bool Online { get { return !string.IsNullOrEmpty(Backend.Token); } }
        public bool Busy { get; private set; }
        public string AccountName { get; private set; } = "";

        private FileSaveStore _store;
        private TokenVault _vault;
        private const string AchievementSlot = "achievements";
        private AchievementLedger _badges = new AchievementLedger();
        private const string LabSlot = "lab-progress";

        /// <summary>Practice record of finished Training Lab lessons. Local only; it never affects pay, rank or certificates.</summary>
        public LabProgress Lab { get; private set; } = new LabProgress();
        /// <summary>True while a Training Lab lesson (not a campaign mission) is running.</summary>
        public bool InLab { get; private set; }
        private int _serverAttemptId;      // the server's id for the attempt being played
        private bool _submitting;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _store = new FileSaveStore(Path.Combine(Application.persistentDataPath, "saves"));
            Qualifications = new OfflineQualifications { GrantAllForDevelopment = SettingsStore.DevCertificates };

            string error = null;
            CampaignProfile profile = null;
            try { profile = CampaignSave.LoadFromStore(_store, out error); }
            catch (IOException e) { error = e.Message; }
            if (error != null) Debug.LogWarning("Career profile could not be read, starting a new one: " + error);
            Campaign = new CampaignManager(profile ?? new CampaignProfile(), Qualifications);
            Campaign.PromotionRequested += OnPromotionRequested;

            try { if (_store.Exists(AchievementSlot)) _badges = AchievementLedger.FromJson(_store.Read(AchievementSlot)); }
            catch (IOException e) { Debug.LogWarning("Badges could not be read: " + e.Message); }
            if (AudioManager.Instance == null) gameObject.AddComponent<AudioManager>();
            if (FindObjectOfType<HudOverlay>() == null) gameObject.AddComponent<HudOverlay>();
            try { if (_store.Exists(LabSlot)) Lab = LabProgress.FromJson(_store.Read(LabSlot)); }
            catch (IOException e) { Debug.LogWarning("Lab progress could not be read: " + e.Message); }
            Backend.BaseUrl = PlayerPrefs.GetString(PrefUrl, "");
            // The token lives in an encrypted file tied to this machine, never in PlayerPrefs. Any token left by an older build is deleted.
            _vault = new TokenVault(Path.Combine(Application.persistentDataPath, "secure", "account.bin"), SystemInfo.deviceUniqueIdentifier + "|zeroday-ghost-protocol");
            PlayerPrefs.DeleteKey(LegacyPrefToken);
            Backend.Token = _vault.Load() ?? "";
            _serverAttemptId = PlayerPrefs.GetInt(PrefPending, 0);
            if (Online) StartCoroutine(RefreshAccount());
        }

        public bool DevCertificates
        {
            get { return Qualifications.GrantAllForDevelopment; }
            set { Qualifications.GrantAllForDevelopment = value; SettingsStore.DevCertificates = value; }
        }

        public bool HasSave
        {
            get
            {
                try { return _store.Exists(Slot) || _store.Exists(Slot + ".bak"); }
                catch (IOException) { return false; }
            }
        }

        public bool HasActiveSession { get { return Terminal != null; } }

        // ---------- starting and continuing ----------

        /// <summary>Starts an attempt. Offline it happens immediately; online it asks the server first (locked missions are refused there).</summary>
        public void NewGame(string missionId, Difficulty difficulty, Action<bool, string> done)
        {
            if (!Online)
            {
                string error;
                bool ok = StartLocal(missionId, difficulty, out error);
                done(ok, error);
                return;
            }
            StartCoroutine(NewGameOnline(missionId, difficulty, done));
        }

        /// <summary>Starts a Training Lab lesson. Always local and offline-safe: it is a sandbox, not a campaign attempt, and nothing is sent to the server.</summary>
        public bool StartLab(string lessonId, Difficulty difficulty, out string error)
        {
            error = null;
            var session = LabSessions.Start(lessonId, difficulty);
            if (session == null) { error = "Unknown lesson."; return false; }
            Save();                                   // keep the current campaign autosave safe before swapping the terminal
            _serverAttemptId = 0; PlayerPrefs.DeleteKey(PrefPending);
            InLab = true;
            CurrentDifficulty = difficulty;
            var vm = new TerminalViewModel(session);
            vm.AddSystemLine("TRAINING LAB (simulation): " + LabCurriculum.Find(lessonId).Title);
            vm.AddSystemLine("Nothing here affects your career, and nothing runs on your computer. Type 'objectives' or 'hint'.");
            Attach(vm);
            return true;
        }

        private bool StartLocal(string missionId, Difficulty difficulty, out string error)
        {
            var session = Campaign.StartMission(missionId, difficulty, out error);
            if (session == null) return false;
            InLab = false;
            CurrentDifficulty = difficulty;
            Attach(new TerminalViewModel(session));
            Save();
            return true;
        }

        private IEnumerator NewGameOnline(string missionId, Difficulty difficulty, Action<bool, string> done)
        {
            Busy = true;
            BackendResponse r = null;
            yield return Backend.Send("POST", ApiRoutes.StartAttempt, new Dictionary<string, object> { { "mission_id", missionId }, { "difficulty", difficulty.ToString() } }, x => r = x);
            Busy = false;
            if (!r.Ok && r.Status == 404)
            {
                // The server's game service is switched off (its default). Never pretend progress is official: play as local practice.
                Campaign.RemotePromotion = false;
                _serverAttemptId = 0; PlayerPrefs.DeleteKey(PrefPending);
                string practiceError;
                bool started = StartLocal(missionId, difficulty, out practiceError);
                if (started && Terminal != null)
                {
                    Terminal.AddSystemLine("The NEXUS server's game service is not enabled yet, so this attempt is PRACTICE ONLY.");
                    Terminal.AddSystemLine("Nothing is recorded on your account, and any promotion stays provisional.");
                }
                done(started, practiceError);
                yield break;
            }
            if (!r.Ok) { done(false, r.Error); yield break; }

            string err;
            var profile = CampaignSave.Load(Convert.ToString(r.Body["profile"]), out err);
            if (profile == null) { done(false, "The server sent a profile this game cannot read: " + err); yield break; }
            Campaign.ReplaceProfile(profile);            // the server's copy is the truth
            _serverAttemptId = (int)Convert.ToInt64(r.Body["attempt_id"]);
            PlayerPrefs.SetInt(PrefPending, _serverAttemptId);

            string localError;
            bool ok = StartLocal(missionId, difficulty, out localError);
            done(ok, localError);
        }

        public bool Continue(out string error)
        {
            var session = SaveGame.LoadFromStore(_store, Slot, out error);
            if (session == null) return false;
            InLab = false;
            CurrentDifficulty = session.Mode;
            Campaign.Attach(session);
            var vm = new TerminalViewModel(session);
            vm.AddSystemLine("");
            vm.AddSystemLine("Session restored from autosave.");
            Attach(vm);
            Save();
            TrySubmit();      // a report filed just before the game closed may still need uploading
            return true;
        }

        public void ResetCampaign()
        {
            if (Terminal != null) Terminal.CommandExecuted -= OnCommand;
            Terminal = null;
            foreach (var slot in new[] { Slot, Slot + ".bak", CampaignSave.Slot, CampaignSave.Slot + ".bak" })
            {
                try { _store.Delete(slot); } catch (IOException e) { Debug.LogWarning("Could not delete " + slot + ": " + e.Message); }
            }
            Campaign.ReplaceProfile(new CampaignProfile());
            _serverAttemptId = 0; PlayerPrefs.DeleteKey(PrefPending);
        }

        private void Attach(TerminalViewModel vm)
        {
            if (Terminal != null) Terminal.CommandExecuted -= OnCommand;
            Terminal = vm;
            Terminal.CommandExecuted += OnCommand;
        }

        /// <summary>Unofficial local badges, derived from real progress. The platform records official achievements.</summary>
        private void CheckBadges()
        {
            var fresh = _badges.Collect(Campaign.Profile, Lab);
            if (fresh.Count == 0) return;
            foreach (var a in fresh) HudOverlay.Toast("Badge unlocked", a.Title);
            AudioManager.Play(ZeroDay.Engine.Presentation.Sfx.Achievement);
            try { _store.Write(AchievementSlot, _badges.ToJson()); }
            catch (IOException e) { Debug.LogWarning("Badges could not be saved: " + e.Message); }
        }

        public IEnumerable<KeyValuePair<AchievementDef, bool>> BadgeList()
        {
            var earned = Achievements.Evaluate(Campaign.Profile, Lab);
            foreach (var a in Achievements.All) yield return new KeyValuePair<AchievementDef, bool>(a, earned.Contains(a.Id));
        }

        private void OnCommand()
        {
            if (Terminal != null)
                AudioManager.Play(Terminal.Session.LastExitCode == 0 ? ZeroDay.Engine.Presentation.Sfx.Ok : ZeroDay.Engine.Presentation.Sfx.Error, 0.5f);
            if (InLab)
            {
                if (Terminal != null && LabSessions.IsComplete(Terminal.Session) && Terminal.Session.State.Mission is LabMission)
                {
                    var lesson = ((LabMission)Terminal.Session.State.Mission).Lesson;
                    if (!Lab.IsDone(lesson.Id))
                    {
                        Lab.MarkDone(lesson.Id);
                        SaveLab();
                        var next = Lab.Next();
                        Terminal.AddSystemLine("");
                        Terminal.AddSystemLine("LESSON COMPLETE: " + lesson.Title + "  (" + Lab.Count + "/" + Lab.Total + " lessons)");
                        Terminal.AddSystemLine(next != null ? "Next up: " + next.Title + ". Press Esc and pick it from the menu." : "You have finished the whole Training Lab. Outstanding.");
                    }
                }
                CheckBadges();
                return;
            }
            Save(); TrySubmit();
            CheckBadges();
        }

        private void SaveLab()
        {
            try { _store.Write(LabSlot, Lab.ToJson()); }
            catch (IOException e) { Debug.LogWarning("Lab progress could not be saved: " + e.Message); }
            catch (UnauthorizedAccessException e) { Debug.LogWarning("Lab progress could not be saved: " + e.Message); }
        }

        public void Save()
        {
            try
            {
                if (Terminal != null && !InLab) SaveGame.SaveToStore(_store, Slot, Terminal.Session);
                CampaignSave.SaveToStore(_store, Campaign.Profile);
            }
            catch (IOException e) { Debug.LogWarning("Autosave failed: " + e.Message); }
            catch (UnauthorizedAccessException e) { Debug.LogWarning("Autosave failed: " + e.Message); }
        }

        // ---------- online: submitting the attempt ----------

        private void TrySubmit()
        {
            if (!Online || _submitting || _serverAttemptId == 0 || Terminal == null) return;
            if (Terminal.Session.State.Result == null) return;
            StartCoroutine(SubmitRoutine());
        }

        private IEnumerator SubmitRoutine()
        {
            _submitting = true;
            var state = Terminal.Session.State;
            var transcript = state.Transcript.Select(t => (object)new Dictionary<string, object>
                { { "k", t.Kind }, { "t", t.Text }, { "n", t.Npc ?? "" }, { "c", t.Conversation } }).ToList();
            Terminal.AddSystemLine("");
            Terminal.AddSystemLine("SERVER: uploading your report for verification...");

            BackendResponse r = null;
            yield return Backend.Send("POST", ApiRoutes.SubmitAttempt(_serverAttemptId), new Dictionary<string, object> { { "transcript", transcript } }, x => r = x);

            if (r.Ok)
            {
                string err;
                var profile = CampaignSave.Load(Convert.ToString(r.Body["profile"]), out err);
                if (profile != null)
                {
                    Campaign.ReplaceProfile(profile);
                    var result = (Dictionary<string, object>)r.Body["result"];
                    Terminal.AddSystemLine("SERVER VERIFIED: score " + Convert.ToString(result["score"]) + "/100, " + ((bool)result["passed"] ? "passed" : "not passed") + ". Your record is now official.");
                }
                else Terminal.AddSystemLine("SERVER: verified, but the profile it sent could not be read: " + err);
                _serverAttemptId = 0; PlayerPrefs.DeleteKey(PrefPending);
            }
            else if (r.Status == 422)
            {
                Terminal.AddSystemLine("SERVER REJECTED this attempt: " + r.Error);
                _serverAttemptId = 0; PlayerPrefs.DeleteKey(PrefPending);
            }
            else Terminal.AddSystemLine("SERVER: " + r.Error + " Your result is saved and will be uploaded the next time you run a command.");

            Save();
            _submitting = false;
        }

        // ---------- online: promotion ----------

        private void OnPromotionRequested() { StartCoroutine(PromoteRoutine()); }

        private IEnumerator PromoteRoutine()
        {
            BackendResponse r = null;
            yield return Backend.Send("POST", ApiRoutes.Promote, new Dictionary<string, object>(), x => r = x);
            if (r.Ok)
            {
                string err;
                var profile = CampaignSave.Load(Convert.ToString(r.Body["profile"]), out err);
                if (profile != null) Campaign.ReplaceProfile(profile);
                if (Terminal != null) Terminal.AddSystemLine("SERVER: " + Convert.ToString(r.Body["message"]));
                Save();
            }
            else if (Terminal != null) Terminal.AddSystemLine("SERVER: " + r.Error);
        }

        // ---------- account ----------

        public void Login(string url, string email, string password, Action<bool, string> done)
        {
            StartCoroutine(LoginRoutine(url, email, password, done));
        }

        private IEnumerator LoginRoutine(string url, string email, string password, Action<bool, string> done)
        {
            Busy = true;
            Backend.BaseUrl = url; Backend.Token = "";
            BackendResponse r = null;
            yield return Backend.Send("POST", ApiRoutes.Login, new Dictionary<string, object> { { "email", email }, { "password", password }, { "device_name", "pc-game" } }, x => r = x);
            if (!r.Ok) { Busy = false; done(false, r.Error); yield break; }

            Backend.Token = Convert.ToString(r.Body["token"]);
            PlayerPrefs.SetString(PrefUrl, url);
            if (!_vault.Save(Backend.Token)) Debug.LogWarning("Could not store the sign-in token securely; you will need to sign in again next time.");
            yield return RefreshAccount();
            Busy = false;
            done(true, "");
        }

        /// <summary>Loads who we are and which certificates the server holds, and switches the campaign to server-authoritative rules.</summary>
        private IEnumerator RefreshAccount()
        {
            BackendResponse me = null;
            yield return Backend.Send("GET", ApiRoutes.Me, null, x => me = x);
            if (!me.Ok)
            {
                if (me.Status == 401) { Backend.Token = ""; _vault.Clear(); }
                yield break;
            }
            var user = (Dictionary<string, object>)me.Body["user"];
            AccountName = Convert.ToString(user["name"]);
            var certs = ((List<object>)me.Body["certificates"]).Select(Convert.ToString).ToList();
            Campaign.Qualifications = new ServerQualifications(certs);
            Campaign.RemotePromotion = true;

            BackendResponse career = null;
            yield return Backend.Send("GET", ApiRoutes.Career, null, x => career = x);
            if (!career.Ok && career.Status == 404) Campaign.RemotePromotion = false;   // game service off: keep local, provisional rules
            if (career.Ok)
            {
                string err;
                var profile = CampaignSave.Load(Convert.ToString(career.Body["profile"]), out err);
                if (profile != null) { Campaign.ReplaceProfile(profile); Save(); }
            }
        }

        public void Logout()
        {
            if (Online) StartCoroutine(Backend.Send("POST", ApiRoutes.Logout, new Dictionary<string, object>(), x => { }));
            Backend.Token = "";
            AccountName = "";
            _vault.Clear();
            Campaign.Qualifications = Qualifications;
            Campaign.RemotePromotion = false;
        }

        private void OnApplicationPause(bool paused) { if (paused) Save(); }
        private void OnApplicationQuit() { Save(); SettingsStore.Save(); }
    }
}
