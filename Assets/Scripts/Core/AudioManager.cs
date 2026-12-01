using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZeroDay
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        const int SfxVoices = 6;
        AudioSource music;
        readonly List<AudioSource> sfx = new List<AudioSource>();
        readonly Dictionary<SoundId, AudioClip> clips = new Dictionary<SoundId, AudioClip>();
        int nextVoice;
        bool hasMusic;
        SoundId currentMusic;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }
        void OnEnable() { GameEvents.SettingsChanged += OnSettingsChanged; }
        void OnDisable() { GameEvents.SettingsChanged -= OnSettingsChanged; }

        void OnSettingsChanged(SettingsData s) { ApplyVolumes(); }

        public void Initialize()
        {
            if (music != null) return;

            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.playOnAwake = false;
            music.spatialBlend = 0f;

            for (int i = 0; i < SfxVoices; i++)
            {
                AudioSource src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                sfx.Add(src);
            }

            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
            {
                AudioClip real = Resources.Load<AudioClip>("Audio/" + id);
                clips[id] = real != null ? real : PlaceholderAudio.Create(id);
            }

            ApplyVolumes();
        }

        float Master { get { return SettingsManager.Instance != null ? SettingsManager.Instance.Settings.masterVolume : 1f; } }
        float MusicVol { get { return SettingsManager.Instance != null ? SettingsManager.Instance.Settings.musicVolume : 0.7f; } }
        float SfxVol { get { return SettingsManager.Instance != null ? SettingsManager.Instance.Settings.sfxVolume : 0.8f; } }

        void ApplyVolumes()
        {
            if (music != null) music.volume = Master * MusicVol;
        }

        public void Play(SoundId id, float volumeScale = 1f)
        {
            AudioClip clip;
            if (sfx.Count == 0 || !clips.TryGetValue(id, out clip)) return;
            AudioSource src = sfx[nextVoice];
            nextVoice = (nextVoice + 1) % sfx.Count;
            src.PlayOneShot(clip, Master * SfxVol * volumeScale);
        }

        public void PlayMusic(SoundId id)
        {
            AudioClip clip;
            if (music == null || !clips.TryGetValue(id, out clip)) return;
            if (hasMusic && currentMusic == id && music.isPlaying) return;
            music.clip = clip;
            music.volume = Master * MusicVol;
            music.Play();
            hasMusic = true;
            currentMusic = id;
        }

        public void StopMusic()
        {
            if (music != null) music.Stop();
            hasMusic = false;
        }
    }
}
