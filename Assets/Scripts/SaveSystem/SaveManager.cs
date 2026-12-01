using System.IO;
using System.Linq;
using UnityEngine;

namespace ZeroDay
{
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }
        public ProgressData Progress { get; private set; }

        public static string ProgressPath { get { return Path.Combine(Application.persistentDataPath, "progress.json"); } }
        public bool HasSave { get { return Progress != null && Progress.hasStarted; } }
        public int TotalScore { get { return Progress.records.Sum(r => r.bestScore); } }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            Progress = new ProgressData();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }
        void OnApplicationQuit() { Save(); }
        void OnApplicationPause(bool paused) { if (paused) Save(); }

        public void Load()
        {
            ProgressData loaded;
            Progress = JsonFile.TryRead(ProgressPath, out loaded) ? loaded : new ProgressData();
            Normalize();
            GameEvents.RaiseProgressChanged();
        }

        public void Save() { if (Progress != null) JsonFile.Write(ProgressPath, Progress); }

        void Normalize()
        {
            if (Progress.unlockedMissionIds == null) Progress.unlockedMissionIds = new System.Collections.Generic.List<int>();
            if (Progress.records == null) Progress.records = new System.Collections.Generic.List<MissionRecord>();
            if (!Progress.unlockedMissionIds.Contains(1)) Progress.unlockedMissionIds.Add(1);
        }

        public bool IsMissionUnlocked(int id) { return Progress.unlockedMissionIds.Contains(id); }

        public MissionRecord GetRecord(int id) { return Progress.records.FirstOrDefault(r => r.missionId == id); }

        public bool IsMissionCompleted(int id)
        {
            MissionRecord r = GetRecord(id);
            return r != null && r.completed;
        }

        /// <summary>Returns true if the mission was newly unlocked.</summary>
        public bool UnlockMission(int id)
        {
            if (Progress.unlockedMissionIds.Contains(id)) return false;
            Progress.unlockedMissionIds.Add(id);
            Save();
            GameEvents.RaiseProgressChanged();
            return true;
        }

        public void MarkMissionStarted(int id)
        {
            Progress.hasStarted = true;
            Progress.lastPlayedMissionId = id;
            Save();
        }

        public void RecordMissionResult(int id, int score, PerformanceRating rating, bool passed)
        {
            MissionRecord rec = GetRecord(id);
            if (rec == null)
            {
                rec = new MissionRecord { missionId = id };
                Progress.records.Add(rec);
            }
            rec.attempts++;
            if (score > rec.bestScore) { rec.bestScore = score; rec.bestRating = rating; }
            if (passed) rec.completed = true;
            Save();
            GameEvents.RaiseProgressChanged();
        }

        /// <summary>First unlocked-but-incomplete mission; if everything is complete, the last mission played.</summary>
        public int GetContinueMissionId(MissionDatabase db)
        {
            if (db != null && db.missions != null)
            {
                foreach (MissionData m in db.missions)
                    if (m != null && IsMissionUnlocked(m.missionId) && !IsMissionCompleted(m.missionId))
                        return m.missionId;
            }
            return Progress.lastPlayedMissionId;
        }

        /// <summary>Wipes mission progress (settings are kept). UI must confirm before calling this.</summary>
        public void ResetProgress()
        {
            Progress = new ProgressData();
            Normalize();
            Save();
            GameEvents.RaiseProgressChanged();
        }
    }
}
