using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZeroDay.Engine.Presentation;

namespace ZeroDay.Game
{
    /// <summary>
    /// All game audio. Sound effects, the three music loops and the character speech blips are generated from maths (see ToneSynth,
    /// MusicComposer, SpeechSynth), so the game ships no audio files. Recorded audio can replace any of it without code changes:
    ///   Assets/Resources/Audio/sfx_click, sfx_ok, sfx_error, sfx_achievement, sfx_door, sfx_hum, sfx_ghostglitch
    ///   Assets/Resources/Audio/music_menu, music_investigation, music_tension
    ///   Assets/Resources/Voice/&lt;npcId&gt;/&lt;dialogueNodeId&gt;   (for example Voice/maya/start)
    /// A clip found there is used instead of the generated one.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private AudioSource _sfx, _ambient, _musicA, _musicB, _voice;
        private readonly Dictionary<Sfx, AudioClip> _clips = new Dictionary<Sfx, AudioClip>();
        private readonly Dictionary<MusicTrack, AudioClip> _music = new Dictionary<MusicTrack, AudioClip>();
        private int _wanted = -1;          // MusicTrack as int, or -1 for silence
        private bool _aActive = true;      // which music source carries the current track
        private float _fadeA, _fadeB;      // 0..1 per source
        private AudioClip _voiceClip;

        /// <summary>True once every sound and music loop has been generated (the loading screen waits for this).</summary>
        public bool Ready { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            _sfx = Make(false);
            _ambient = Make(true);
            _musicA = Make(true);
            _musicB = Make(true);
            _voice = Make(false);
            _ambient.clip = ClipFor(Sfx.Hum);
            ApplyVolume();
            _ambient.Play();
        }

        private AudioSource Make(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = loop;
            return s;
        }

        // ---------- generation ----------

        private static string OverrideName(Sfx k) { return "Audio/sfx_" + k.ToString().ToLowerInvariant(); }
        private static string OverrideName(MusicTrack t) { return "Audio/music_" + t.ToString().ToLowerInvariant(); }

        private AudioClip ClipFor(Sfx kind)
        {
            AudioClip clip;
            if (_clips.TryGetValue(kind, out clip)) return clip;
            clip = Resources.Load<AudioClip>(OverrideName(kind));
            if (clip == null)
            {
                float[] data = ToneSynth.Generate(kind);
                clip = AudioClip.Create("zd_" + kind, data.Length, 1, ToneSynth.SampleRate, false);
                clip.SetData(data, 0);
            }
            _clips[kind] = clip;
            return clip;
        }

        private AudioClip MusicClip(MusicTrack t)
        {
            AudioClip clip;
            if (_music.TryGetValue(t, out clip)) return clip;
            clip = Resources.Load<AudioClip>(OverrideName(t));
            if (clip == null)
            {
                float[] data = MusicComposer.Generate(t);
                clip = AudioClip.Create("zd_music_" + t, data.Length, 1, MusicComposer.SampleRate, false);
                clip.SetData(data, 0);
            }
            _music[t] = clip;
            return clip;
        }

        /// <summary>
        /// Generates every sound effect and music loop, yielding between pieces so the loading screen keeps animating.
        /// <paramref name="report"/> receives (label, fraction 0..1 of this whole job) after each piece.
        /// </summary>
        public IEnumerator Prepare(Action<string, float> report)
        {
            var sfx = (Sfx[])Enum.GetValues(typeof(Sfx));
            var tracks = (MusicTrack[])Enum.GetValues(typeof(MusicTrack));
            int total = sfx.Length + tracks.Length * 3, done = 0;
            foreach (var k in sfx)
            {
                ClipFor(k); done++;
                report("Preparing sound effects", (float)done / total);
                yield return null;
            }
            foreach (var t in tracks)
            {
                report("Composing music: " + t, (float)done / total);
                yield return null;                       // let the label draw before the heavy part
                MusicClip(t); done += 3;
                report("Composing music: " + t, (float)done / total);
                yield return null;
            }
            Ready = true;
        }

        // ---------- playback ----------

        public static void Play(Sfx kind, float volume = 1f)
        {
            if (Instance == null) return;
            Instance._sfx.PlayOneShot(Instance.ClipFor(kind), Mathf.Clamp01(volume) * SettingsStore.MasterVolume);
        }

        /// <summary>Crossfades to a music loop. Does nothing if that loop is already playing.</summary>
        public static void PlayMusic(MusicTrack track)
        {
            if (Instance == null) return;
            Instance.StartTrack((int)track);
        }

        public static void StopMusic() { if (Instance != null) Instance.StartTrack(-1); }

        private void StartTrack(int track)
        {
            if (track == _wanted) return;
            _wanted = track;
            if (track < 0) return;
            _aActive = !_aActive;                        // the new track goes on the idle source and fades in
            var src = _aActive ? _musicA : _musicB;
            src.clip = MusicClip((MusicTrack)track);
            if (_aActive) _fadeA = 0f; else _fadeB = 0f;
            src.Play();
        }

        /// <summary>Plays a character's line as speech blips, or a recorded clip if one exists in Resources/Voice. Cancels the previous line.</summary>
        public static void Speak(string npcId, string nodeId, string text)
        {
            if (Instance == null) return;
            Instance.SpeakInternal(npcId ?? "", nodeId ?? "", text ?? "");
        }

        public static void StopSpeech() { if (Instance != null) Instance._voice.Stop(); }

        private void SpeakInternal(string npcId, string nodeId, string text)
        {
            _voice.Stop();
            AudioClip recorded = Resources.Load<AudioClip>("Voice/" + npcId + "/" + nodeId);
            AudioClip clip = recorded;
            if (clip == null)
            {
                var profile = SpeechSynth.ProfileFor(npcId);
                var samples = new List<float>(ToneSynth.SampleRate * 3);
                int spoken = 0;
                for (int i = 0; i < text.Length && i < 160; i++)
                {
                    char c = text[i];
                    if (!SpeechSynth.IsSpoken(c))
                    {
                        AppendSilence(samples, 0.045f);
                        continue;
                    }
                    if (spoken++ % 2 != 0) continue;     // one blip per two letters keeps it speech-like rather than a buzz
                    samples.AddRange(SpeechSynth.Blip(profile, c));
                    AppendSilence(samples, 0.028f / profile.Speed);
                }
                if (samples.Count == 0) return;
                clip = AudioClip.Create("zd_voice", samples.Count, 1, ToneSynth.SampleRate, false);
                clip.SetData(samples.ToArray(), 0);
            }
            if (_voiceClip != null) Destroy(_voiceClip);
            _voiceClip = recorded == null ? clip : null;     // only destroy clips we created ourselves
            _voice.clip = clip;
            _voice.volume = SettingsStore.MasterVolume * SettingsStore.VoiceVolume;
            _voice.Play();
        }

        private static void AppendSilence(List<float> list, float seconds)
        {
            int n = (int)(seconds * ToneSynth.SampleRate);
            for (int i = 0; i < n; i++) list.Add(0f);
        }

        public static void RefreshVolume() { if (Instance != null) Instance.ApplyVolume(); }

        private void ApplyVolume()
        {
            _ambient.volume = 0.3f * SettingsStore.MasterVolume;
            _voice.volume = SettingsStore.MasterVolume * SettingsStore.VoiceVolume;
        }

        private void Update()
        {
            // crossfade: the active source rises to full, the other falls to silence (about 1.5 s)
            float step = Time.unscaledDeltaTime / 1.5f;
            float target = _wanted < 0 ? 0f : 1f;
            _fadeA = Mathf.Lerp(_fadeA, _aActive ? target : 0f, Mathf.Clamp01(step * 4f));
            _fadeB = Mathf.Lerp(_fadeB, _aActive ? 0f : target, Mathf.Clamp01(step * 4f));
            float level = 0.55f * SettingsStore.MasterVolume * SettingsStore.MusicVolume;
            _musicA.volume = _fadeA * level;
            _musicB.volume = _fadeB * level;
            if (!_aActive && _fadeA < 0.002f) _musicA.Stop();      // the faded-out source stops playing
            if (_aActive && _fadeB < 0.002f) _musicB.Stop();
        }
    }
}
