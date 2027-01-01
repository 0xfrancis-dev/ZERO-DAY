using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ZeroDay.Engine.Core;
using ZeroDay.Engine.Persistence;

namespace ZeroDay.Game
{
    /// <summary>
    /// Cloud save of the in-progress mission autosave. DISABLED until the owner approves a cloud-save route (GameConfig.CloudSaveApproved).
    /// Rank, pay, scores and certificates are NEVER uploaded or restored from here: those come only from Laravel. A downloaded save is
    /// validated by the engine before it replaces anything, and a conflict is never resolved without asking the player.
    /// </summary>
    public partial class GameSession
    {
        private const string PrefCloudBase = "zd.cloudBase", PrefCloudSum = "zd.cloudSum";
        private CloudSaveEnvelope _conflictRemote;

        public bool HasCloudConflict { get { return _conflictRemote != null; } }

        public void SyncCloud(Action<string> done)
        {
            if (!GameConfig.CloudSaveApproved) { done("Cloud save is not available yet: the platform has not published a cloud-save API. Your progress is saved on this PC."); return; }
            if (!Online) { done("Sign in to use cloud save."); return; }
            if (Busy) { done("Please wait..."); return; }
            StartCoroutine(SyncRoutine(done));
        }

        private string LocalPayload()
        {
            try { return _store.Exists(Slot) ? _store.Read(Slot) : null; }
            catch (IOException) { return null; }
        }

        private IEnumerator SyncRoutine(Action<string> done)
        {
            Busy = true;
            BackendResponse r = null;
            yield return Backend.Send("GET", GameConfig.CloudSavePath, null, x => r = x);
            CloudSaveEnvelope remote = null;
            if (r.Ok) { object o; if (r.Body.TryGetValue("save", out o)) remote = CloudSaveEnvelope.FromDictionary(o as Dictionary<string, object>); }
            else if (r.Status != 404) { Busy = false; done("Cloud save is unavailable: " + r.Error); yield break; }

            string local = LocalPayload();
            bool changed = local != null && CloudSaveEnvelope.ChecksumOf(local) != PlayerPrefs.GetString(PrefCloudSum, "");
            int baseVersion = PlayerPrefs.GetInt(PrefCloudBase, 0);
            var decision = CloudSaveSync.Decide(remote, baseVersion, changed);

            if (decision == SyncDecision.Upload) { yield return Upload(local, baseVersion, done); yield break; }
            if (decision == SyncDecision.Download) { ApplyRemote(remote, done); Busy = false; yield break; }
            if (decision == SyncDecision.Conflict) { _conflictRemote = remote; Busy = false; done(CloudSaveSync.Explain(decision)); yield break; }
            Busy = false;
            done(CloudSaveSync.Explain(decision));
        }

        private IEnumerator Upload(string local, int baseVersion, Action<string> done)
        {
            var env = CloudSaveEnvelope.Create(local, SystemInfo.deviceUniqueIdentifier, DateTime.UtcNow, baseVersion);
            var body = env.ToDictionary();
            body["base_version"] = (long)baseVersion;
            BackendResponse r = null;
            yield return Backend.Send("PUT", GameConfig.CloudSavePath, body, x => r = x);
            Busy = false;
            if (r.Ok)
            {
                object o; var saved = r.Body.TryGetValue("save", out o) ? CloudSaveEnvelope.FromDictionary(o as Dictionary<string, object>) : null;
                PlayerPrefs.SetInt(PrefCloudBase, saved != null ? saved.Version : baseVersion + 1);
                PlayerPrefs.SetString(PrefCloudSum, env.Checksum);
                done("Cloud save uploaded.");
            }
            else if (r.Status == 409) { done("The cloud save changed on another device. Press sync again to review the difference."); }
            else done("Upload failed: " + r.Error + " Your local save is untouched.");
        }

        private void ApplyRemote(CloudSaveEnvelope remote, Action<string> done)
        {
            string err;
            var check = SaveGame.Load(remote.Payload, out err);       // the engine rejects damaged, edited or unknown saves
            if (check == null) { done("The cloud save could not be used (" + err + "). Your local save is untouched."); return; }
            try { _store.Write(Slot, remote.Payload); }
            catch (IOException e) { done("Could not write the downloaded save: " + e.Message); return; }
            PlayerPrefs.SetInt(PrefCloudBase, remote.Version);
            PlayerPrefs.SetString(PrefCloudSum, remote.Checksum);
            done("Cloud save downloaded. Use 'Continue last autosave' to resume it.");
        }

        public void ResolveCloudConflict(bool keepLocal, Action<string> done)
        {
            var remote = _conflictRemote;
            if (remote == null) { done("There is nothing to resolve."); return; }
            _conflictRemote = null;
            if (keepLocal)
            {
                string local = LocalPayload();
                if (local == null) { done("There is no local save to keep."); return; }
                PlayerPrefs.SetInt(PrefCloudBase, remote.Version);      // accept the server version number, then upload over it deliberately
                Busy = true;
                StartCoroutine(Upload(local, remote.Version, done));
            }
            else ApplyRemote(remote, done);
        }
    }
}
