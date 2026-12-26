using System;

namespace ZeroDay.Engine.Presentation
{
    /// <summary>How one character "sounds" in the procedural speech blips.</summary>
    public sealed class VoiceProfile
    {
        public string Id; public float BasePitch, Range, Brightness, Speed, Gain;
    }

    /// <summary>
    /// Short voice-like blips played as dialogue text appears (one per letter or two), pitched per character so each person is recognisable.
    /// This is a stylised effect in the spirit of classic adventure games. It is NOT recorded or synthesised human speech:
    /// real voice acting must be recorded and dropped into Resources/Voice (see AudioManager).
    /// </summary>
    public static class SpeechSynth
    {
        public static VoiceProfile ProfileFor(string characterId)
        {
            switch ((characterId ?? "").ToLowerInvariant())
            {
                case "maya": return new VoiceProfile { Id = "maya", BasePitch = 235f, Range = 0.35f, Brightness = 0.45f, Speed = 1.0f, Gain = 0.28f };
                case "elias": return new VoiceProfile { Id = "elias", BasePitch = 150f, Range = 0.25f, Brightness = 0.7f, Speed = 1.1f, Gain = 0.3f };
                case "shaw": return new VoiceProfile { Id = "shaw", BasePitch = 190f, Range = 0.12f, Brightness = 0.25f, Speed = 0.85f, Gain = 0.26f };
                case "daniel": return new VoiceProfile { Id = "daniel", BasePitch = 125f, Range = 0.3f, Brightness = 0.4f, Speed = 0.95f, Gain = 0.3f };
                case "ghost": return new VoiceProfile { Id = "ghost", BasePitch = 70f, Range = 0.6f, Brightness = 0.95f, Speed = 1.3f, Gain = 0.22f };
                default: return new VoiceProfile { Id = "narrator", BasePitch = 170f, Range = 0.2f, Brightness = 0.3f, Speed = 1.0f, Gain = 0.22f };
            }
        }

        /// <summary>Only letters and digits make a sound; spaces and punctuation stay silent, which gives the speech its rhythm.</summary>
        public static bool IsSpoken(char c) { return char.IsLetterOrDigit(c); }

        /// <summary>One blip for one character. The pitch depends on the letter, so the same word always sounds the same.</summary>
        public static float[] Blip(VoiceProfile p, char c)
        {
            int code = char.ToLowerInvariant(c);
            float shape = ((code * 37) % 100) / 100f;                        // 0..1, fixed per letter
            float pitch = p.BasePitch * (1f + p.Range * (shape - 0.5f) * 2f);
            int len = (int)(ToneSynth.SampleRate * 0.055f / p.Speed);
            var b = new float[len];
            double phase = 0;
            for (int i = 0; i < len; i++)
            {
                double t = (double)i / len;
                double glide = pitch * (1.0 + 0.08 * (1.0 - t));             // small downward slide, like a spoken syllable
                phase += 2 * Math.PI * glide / ToneSynth.SampleRate;
                double wave = Math.Sin(phase) + p.Brightness * (Math.Sin(2 * phase) * 0.5 + Math.Sin(3 * phase) * 0.3);
                double env = Math.Min(1.0, i / 60.0) * Math.Pow(1.0 - t, 1.6);
                b[i] = (float)(wave * env * p.Gain * 0.7);
            }
            return b;
        }
    }
}
