using UnityEngine;

namespace ZeroDay.Game
{
    /// <summary>Player preferences (PlayerPrefs). Accessibility defaults: head bob OFF, no camera shake anywhere.</summary>
    public static class SettingsStore
    {
        public static float MouseSensitivity
        {
            get { return PlayerPrefs.GetFloat("zd.sensitivity", 1f); }
            set { PlayerPrefs.SetFloat("zd.sensitivity", Mathf.Clamp(value, 0.1f, 4f)); }
        }

        public static bool InvertY
        {
            get { return PlayerPrefs.GetInt("zd.invertY", 0) == 1; }
            set { PlayerPrefs.SetInt("zd.invertY", value ? 1 : 0); }
        }

        public static bool HeadBob
        {
            get { return PlayerPrefs.GetInt("zd.headBob", 0) == 1; }
            set { PlayerPrefs.SetInt("zd.headBob", value ? 1 : 0); }
        }

        /// <summary>0..1, scales every sound. Default 0.6.</summary>
        public static float MasterVolume
        {
            get { return PlayerPrefs.GetFloat("zd.volume", 0.6f); }
            set { PlayerPrefs.SetFloat("zd.volume", Mathf.Clamp(value, 0f, 1f)); }
        }

        /// <summary>0..1, scales the background music on top of the master volume. Default 0.7.</summary>
        public static float MusicVolume
        {
            get { return PlayerPrefs.GetFloat("zd.musicVolume", 0.7f); }
            set { PlayerPrefs.SetFloat("zd.musicVolume", Mathf.Clamp(value, 0f, 1f)); }
        }

        /// <summary>0..1, scales the character speech blips on top of the master volume. Default 0.8.</summary>
        public static float VoiceVolume
        {
            get { return PlayerPrefs.GetFloat("zd.voiceVolume", 0.8f); }
            set { PlayerPrefs.SetFloat("zd.voiceVolume", Mathf.Clamp(value, 0f, 1f)); }
        }

        /// <summary>True once the player has read the first-launch notice (fictional simulation, no host access, certificates are not accreditation).</summary>
        public static bool NoticeAccepted
        {
            get { return PlayerPrefs.GetInt("zd.noticeAccepted", 0) == 1; }
            set { PlayerPrefs.SetInt("zd.noticeAccepted", value ? 1 : 0); }
        }

        /// <summary>Stops colleague idle animation and screen flicker (accessibility).</summary>
        public static bool ReduceMotion
        {
            get { return PlayerPrefs.GetInt("zd.reduceMotion", 0) == 1; }
            set { PlayerPrefs.SetInt("zd.reduceMotion", value ? 1 : 0); }
        }

        public static int TerminalFontSize
        {
            get { return PlayerPrefs.GetInt("zd.termFont", 18); }
            set { PlayerPrefs.SetInt("zd.termFont", Mathf.Clamp(value, 12, 32)); }
        }

        /// <summary>DEVELOPMENT ONLY: pretend every Academy certificate is held (the backend that verifies them does not exist yet).</summary>
        public static bool DevCertificates
        {
            get { return PlayerPrefs.GetInt("zd.devCerts", 0) == 1; }
            set { PlayerPrefs.SetInt("zd.devCerts", value ? 1 : 0); }
        }

        public static void Save() { PlayerPrefs.Save(); }
    }
}
