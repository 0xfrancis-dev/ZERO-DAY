using UnityEngine;

namespace ZeroDay
{
    /// <summary>
    /// Generates simple synthesized stand-in sounds so the game has audio feedback with no asset files.
    /// To replace any sound, drop an AudioClip named exactly like the SoundId into Assets/Resources/Audio/.
    /// </summary>
    public static class PlaceholderAudio
    {
        const int Rate = 44100;

        struct Note
        {
            public float freq, dur;
            public Note(float f, float d) { freq = f; dur = d; }
        }

        public static AudioClip Create(SoundId id)
        {
            switch (id)
            {
                case SoundId.ButtonClick: return Notes(id, 0.45f, new Note(1200f, 0.05f));
                case SoundId.ButtonHover: return Notes(id, 0.2f, new Note(800f, 0.03f));
                case SoundId.PanelOpen: return Notes(id, 0.35f, new Note(500f, 0.05f), new Note(750f, 0.07f));
                case SoundId.PanelClose: return Notes(id, 0.35f, new Note(750f, 0.05f), new Note(500f, 0.07f));
                case SoundId.TerminalBlip: return Notes(id, 0.25f, new Note(1500f, 0.025f));
                case SoundId.AlertNotification: return Notes(id, 0.5f, new Note(880f, 0.12f), new Note(0f, 0.05f), new Note(880f, 0.12f));
                case SoundId.SecurityWarning: return Notes(id, 0.5f, new Note(220f, 0.25f), new Note(180f, 0.35f));
                case SoundId.MissionComplete: return Notes(id, 0.5f, new Note(523f, 0.12f), new Note(659f, 0.12f), new Note(784f, 0.25f));
                case SoundId.MissionFailed: return Notes(id, 0.5f, new Note(330f, 0.15f), new Note(262f, 0.15f), new Note(196f, 0.35f));
                case SoundId.MenuAmbience: return Drone(id, 0.18f, 55f, 82.5f, 110.25f);
                default: return Drone(id, 0.16f, 49.5f, 73.5f, 98.25f);   // SocAmbience
            }
        }

        static AudioClip Notes(SoundId id, float volume, params Note[] notes)
        {
            int total = 0;
            foreach (Note n in notes) total += (int)(Rate * n.dur);

            var data = new float[total];
            int pos = 0;
            foreach (Note n in notes)
            {
                int len = (int)(Rate * n.dur);
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)Rate;
                    float env = 1f - i / (float)len;
                    env *= env;
                    float attack = Mathf.Min(1f, i / (Rate * 0.004f));
                    float s = n.freq <= 0f ? 0f : Mathf.Sin(2f * Mathf.PI * n.freq * t);
                    data[pos + i] = s * env * attack * volume;
                }
                pos += len;
            }

            AudioClip clip = AudioClip.Create(id.ToString(), total, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // 4-second loop. Every frequency * 4 is an integer, and the 0.5 Hz modulation completes whole cycles,
        // so the loop point is seamless.
        static AudioClip Drone(SoundId id, float volume, params float[] freqs)
        {
            int total = Rate * 4;
            var data = new float[total];
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)Rate;
                float s = 0f;
                foreach (float f in freqs) s += Mathf.Sin(2f * Mathf.PI * f * t);
                s /= freqs.Length;
                float lfo = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 0.5f * t);
                data[i] = s * lfo * volume;
            }

            AudioClip clip = AudioClip.Create(id.ToString(), total, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
