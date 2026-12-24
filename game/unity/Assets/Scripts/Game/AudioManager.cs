using System.Collections.Generic;
using UnityEngine;
using ZeroDay.Engine.Presentation;

namespace ZeroDay.Game
{
    /// <summary>Plays the procedurally generated sounds (see ToneSynth). No audio files are imported, so the project stays tiny.</summary>
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private AudioSource _sfx, _ambient;
        private readonly Dictionary<Sfx, AudioClip> _clips = new Dictionary<Sfx, AudioClip>();

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            _ambient = gameObject.AddComponent<AudioSource>();
            _ambient.playOnAwake = false;
            _ambient.loop = true;
            _ambient.clip = ClipFor(Sfx.Hum);
            ApplyVolume();
            _ambient.Play();
        }

        private AudioClip ClipFor(Sfx kind)
        {
            AudioClip clip;
            if (_clips.TryGetValue(kind, out clip)) return clip;
            float[] data = ToneSynth.Generate(kind);
            clip = AudioClip.Create("zd_" + kind, data.Length, 1, ToneSynth.SampleRate, false);
            clip.SetData(data, 0);
            _clips[kind] = clip;
            return clip;
        }

        public static void Play(Sfx kind, float volume = 1f)
        {
            if (Instance == null) return;
            Instance._sfx.PlayOneShot(Instance.ClipFor(kind), Mathf.Clamp01(volume) * SettingsStore.MasterVolume);
        }

        public static void RefreshVolume() { if (Instance != null) Instance.ApplyVolume(); }

        private void ApplyVolume() { _ambient.volume = 0.3f * SettingsStore.MasterVolume; }
    }
}
