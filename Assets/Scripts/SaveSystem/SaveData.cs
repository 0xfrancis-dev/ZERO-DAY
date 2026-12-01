using System;
using System.Collections.Generic;

namespace ZeroDay
{
    [Serializable]
    public class MissionRecord
    {
        public int missionId;
        public bool completed;
        public int bestScore;
        public PerformanceRating bestRating;
        public int attempts;
    }

    [Serializable]
    public class ProgressData
    {
        public int version = 1;
        public bool hasStarted;
        public int lastPlayedMissionId = 1;
        public List<int> unlockedMissionIds = new List<int> { 1 };
        public List<MissionRecord> records = new List<MissionRecord>();
    }

    [Serializable]
    public class SettingsData
    {
        public float masterVolume = 1f;
        public float musicVolume = 0.7f;
        public float sfxVolume = 0.8f;
        public float mouseSensitivity = 2f;
        public int qualityLevel = -1;       // -1 = leave at the project default
        public int resolutionWidth = 0;     // 0 = leave at the current resolution
        public int resolutionHeight = 0;
        public bool fullscreen = true;
    }
}
