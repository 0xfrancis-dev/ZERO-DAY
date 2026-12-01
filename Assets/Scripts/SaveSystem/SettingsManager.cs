using System.IO;
using System.Linq;
using UnityEngine;

namespace ZeroDay
{
    public class SettingsManager : MonoBehaviour
    {
        public static SettingsManager Instance { get; private set; }
        public SettingsData Settings { get; private set; }

        bool dirty;
        static string SettingsPath { get { return Path.Combine(Application.persistentDataPath, "settings.json"); } }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            Settings = new SettingsData();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }
        void OnApplicationQuit() { Commit(); }
        void OnApplicationPause(bool paused) { if (paused) Commit(); }

        public void Load()
        {
            SettingsData loaded;
            Settings = JsonFile.TryRead(SettingsPath, out loaded) ? loaded : new SettingsData();
            Sanitize();
            ApplyAll();
        }

        /// <summary>Writes settings to disk if anything changed. Call when a settings screen closes.</summary>
        public void Commit()
        {
            if (!dirty) return;
            JsonFile.Write(SettingsPath, Settings);
            dirty = false;
        }

        void Sanitize()
        {
            Settings.masterVolume = Mathf.Clamp01(Settings.masterVolume);
            Settings.musicVolume = Mathf.Clamp01(Settings.musicVolume);
            Settings.sfxVolume = Mathf.Clamp01(Settings.sfxVolume);
            Settings.mouseSensitivity = Mathf.Clamp(Settings.mouseSensitivity, 0.1f, 10f);
            if (Settings.qualityLevel >= QualitySettings.names.Length) Settings.qualityLevel = -1;
        }

        void ApplyAll()
        {
            if (Settings.qualityLevel >= 0) QualitySettings.SetQualityLevel(Settings.qualityLevel, true);
            if (Settings.resolutionWidth > 0 && Settings.resolutionHeight > 0)
                Screen.SetResolution(Settings.resolutionWidth, Settings.resolutionHeight, Settings.fullscreen);
            GameEvents.RaiseSettingsChanged(Settings);
        }

        void Changed()
        {
            dirty = true;
            GameEvents.RaiseSettingsChanged(Settings);
        }

        public void SetMasterVolume(float v) { Settings.masterVolume = Mathf.Clamp01(v); Changed(); }
        public void SetMusicVolume(float v) { Settings.musicVolume = Mathf.Clamp01(v); Changed(); }
        public void SetSfxVolume(float v) { Settings.sfxVolume = Mathf.Clamp01(v); Changed(); }
        public void SetMouseSensitivity(float v) { Settings.mouseSensitivity = Mathf.Clamp(v, 0.1f, 10f); Changed(); }

        public void SetQuality(int level)
        {
            Settings.qualityLevel = Mathf.Clamp(level, 0, QualitySettings.names.Length - 1);
            QualitySettings.SetQualityLevel(Settings.qualityLevel, true);
            Changed();
        }

        public void SetResolution(int width, int height, bool fullscreen)
        {
            Settings.resolutionWidth = width;
            Settings.resolutionHeight = height;
            Settings.fullscreen = fullscreen;
            Screen.SetResolution(width, height, fullscreen);
            Changed();
        }

        /// <summary>Distinct width x height pairs the display supports (refresh rates collapsed).</summary>
        public Vector2Int[] GetResolutions()
        {
            return Screen.resolutions
                .Select(r => new Vector2Int(r.width, r.height))
                .Distinct()
                .ToArray();
        }

        public void ResetToDefaults()
        {
            Settings = new SettingsData();
            ApplyAll();
            dirty = true;
            Commit();
        }
    }
}
