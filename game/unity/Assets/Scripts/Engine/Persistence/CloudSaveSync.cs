using System;
using System.Collections.Generic;
using ZeroDay.Engine.Core;

namespace ZeroDay.Engine.Persistence
{
    /// <summary>The metadata that travels with a cloud save. The payload is the checksummed career profile JSON, treated as opaque by the server.</summary>
    public sealed class CloudSaveEnvelope
    {
        public int Version;            // increments on every accepted upload; assigned by the SERVER
        public string DeviceId = "";
        public string UpdatedUtc = ""; // ISO-8601 UTC
        public string Checksum = "";   // SHA-256 of Payload
        public string Payload = "";

        public static string ChecksumOf(string payload) { return TextUtil.Sha256Hex(payload ?? ""); }
        public bool IsIntact { get { return Payload != null && Checksum == ChecksumOf(Payload); } }

        public static CloudSaveEnvelope Create(string payload, string deviceId, DateTime utcNow, int version)
        {
            return new CloudSaveEnvelope { Version = version, DeviceId = deviceId ?? "", UpdatedUtc = utcNow.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'"), Checksum = ChecksumOf(payload), Payload = payload };
        }

        public Dictionary<string, object> ToDictionary()
        {
            return new Dictionary<string, object> { { "version", (long)Version }, { "device_id", DeviceId }, { "updated_at", UpdatedUtc }, { "checksum", Checksum }, { "payload", Payload } };
        }

        public static CloudSaveEnvelope FromDictionary(Dictionary<string, object> d)
        {
            if (d == null) return null;
            Func<string, string> s = k => d.ContainsKey(k) ? Convert.ToString(d[k]) : "";
            long v = 0; if (d.ContainsKey("version")) long.TryParse(Convert.ToString(d["version"]), out v);
            return new CloudSaveEnvelope { Version = (int)v, DeviceId = s("device_id"), UpdatedUtc = s("updated_at"), Checksum = s("checksum"), Payload = s("payload") };
        }
    }

    public enum SyncDecision { NothingToDo, Upload, Download, Conflict, RemoteDamaged }

    /// <summary>
    /// Decides what to do when local and cloud saves may differ. The server owns the version number; the client only compares.
    /// It never silently overwrites either side: when both changed since the last common version, the player must choose.
    /// </summary>
    public static class CloudSaveSync
    {
        /// <param name="localBaseVersion">The cloud version this device last downloaded or uploaded (0 = never synced).</param>
        /// <param name="localChanged">True when this device has progress that the cloud has not seen.</param>
        public static SyncDecision Decide(CloudSaveEnvelope remote, int localBaseVersion, bool localChanged)
        {
            if (remote == null) return localChanged ? SyncDecision.Upload : SyncDecision.NothingToDo;
            if (!remote.IsIntact) return SyncDecision.RemoteDamaged;
            bool remoteChanged = remote.Version > localBaseVersion;
            if (remoteChanged && localChanged) return SyncDecision.Conflict;
            if (remoteChanged) return SyncDecision.Download;
            return localChanged ? SyncDecision.Upload : SyncDecision.NothingToDo;
        }

        public static string Explain(SyncDecision d)
        {
            switch (d)
            {
                case SyncDecision.NothingToDo: return "Cloud save is up to date.";
                case SyncDecision.Upload: return "Your progress is newer than the cloud copy and will be uploaded.";
                case SyncDecision.Download: return "A newer cloud save from another device is available.";
                case SyncDecision.Conflict: return "This device and the cloud both changed. Choose which one to keep; nothing is overwritten until you do.";
                default: return "The cloud copy failed its integrity check and was ignored. Your local save is untouched.";
            }
        }
    }
}
