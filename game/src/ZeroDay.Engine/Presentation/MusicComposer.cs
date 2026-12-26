using System;

namespace ZeroDay.Engine.Presentation
{
    public enum MusicTrack { Menu, Investigation, Tension }

    /// <summary>
    /// Composes the game's background music from maths: synth pads, bass, plucks and a little percussion, with a simple reverb.
    /// This is original, procedurally generated music, not a recorded score. Studio-recorded music can replace it by dropping files into
    /// Resources/Audio (see AudioManager). Deterministic (fixed seeds) and seamless: the end of each loop flows into its start.
    /// </summary>
    public static class MusicComposer
    {
        public const int SampleRate = ToneSynth.SampleRate;
        private const double ReverbTailSeconds = 3.0;

        private sealed class Style
        {
            public double Bpm; public int Bars; public int[][] Chords; public int RootMidi;
            public bool Pulse, Kick, Hats, Arp; public float PadGain, BassGain, ArpGain, Master;
        }

        public static double DurationSeconds(MusicTrack t) { var s = StyleOf(t); return s.Bars * 4 * 60.0 / s.Bpm; }

        public static float[] Generate(MusicTrack track)
        {
            var st = StyleOf(track);
            double beat = 60.0 / st.Bpm;
            int bodyLen = (int)(st.Bars * 4 * beat * SampleRate);
            int tail = (int)(ReverbTailSeconds * SampleRate);
            var buf = new float[bodyLen + tail];
            var rnd = new Random(1000 + (int)track);

            for (int bar = 0; bar < st.Bars; bar++)
            {
                int[] chord = st.Chords[bar % st.Chords.Length];
                double barStart = bar * 4 * beat;

                // pad: the whole chord for the whole bar, slow attack and release
                foreach (int semi in chord)
                {
                    double f = Midi(st.RootMidi + semi);
                    Pad(buf, barStart, 4 * beat + 0.8, f * 0.997, st.PadGain);
                    Pad(buf, barStart, 4 * beat + 0.8, f * 1.003, st.PadGain);
                }

                // bass: chord root an octave and a half down
                double bassF = Midi(st.RootMidi + chord[0] - 24);
                if (st.Pulse)
                    for (int e = 0; e < 8; e++) Pluck(buf, barStart + e * beat * 0.5, beat * 0.45, bassF, st.BassGain * (e % 2 == 0 ? 1f : 0.7f), 2);
                else
                    Pluck(buf, barStart, beat * 3.6, bassF, st.BassGain, 2);

                // arpeggio: walks the chord tones
                if (st.Arp)
                    for (int n = 0; n < 8; n++)
                    {
                        int semi = chord[(n * 2 + bar) % chord.Length] + (n % 3 == 2 ? 12 : 0) + 12;
                        Pluck(buf, barStart + n * beat * 0.5, beat * 1.2, Midi(st.RootMidi + semi), st.ArpGain, 3);
                    }

                if (st.Kick)
                    for (int k = 0; k < 4; k++) Kick(buf, barStart + k * beat, 0.5f);
                if (st.Hats)
                    for (int h = 0; h < 8; h++) Hat(buf, barStart + h * beat * 0.5 + beat * 0.25, h % 2 == 0 ? 0.08f : 0.05f, rnd);
            }

            Reverb(buf);

            // wrap the tail onto the start so the loop has no seam
            var loop = new float[bodyLen];
            Array.Copy(buf, loop, bodyLen);
            for (int i = 0; i < tail; i++) loop[i % bodyLen] += buf[bodyLen + i];

            Finish(loop, st.Master);
            return loop;
        }

        private static Style StyleOf(MusicTrack t)
        {
            switch (t)
            {
                case MusicTrack.Menu:
                    // A minor, slow and wide: Am - F - C - G
                    return new Style { Bpm = 60, Bars = 8, RootMidi = 57, Chords = new[] { new[] { 0, 3, 7 }, new[] { -4, 0, 3 }, new[] { 3, 7, 10 }, new[] { -2, 2, 5 } },
                        PadGain = 0.11f, BassGain = 0.22f, ArpGain = 0.07f, Arp = true, Master = 0.8f };
                case MusicTrack.Investigation:
                    // D minor, steady and uneasy: Dm - Bb - Gm - A
                    return new Style { Bpm = 75, Bars = 10, RootMidi = 50, Chords = new[] { new[] { 0, 3, 7 }, new[] { -4, 0, 3 }, new[] { -7, -3, 0 }, new[] { -5, -1, 2 } },
                        PadGain = 0.09f, BassGain = 0.2f, ArpGain = 0.05f, Arp = true, Hats = true, Master = 0.75f };
                default:
                    // E phrygian pulse for the high-pressure moments: Em - F - Em - Dm
                    return new Style { Bpm = 96, Bars = 12, RootMidi = 52, Chords = new[] { new[] { 0, 3, 7 }, new[] { 1, 5, 8 }, new[] { 0, 3, 7 }, new[] { -2, 1, 5 } },
                        PadGain = 0.08f, BassGain = 0.26f, ArpGain = 0.05f, Pulse = true, Kick = true, Hats = true, Arp = true, Master = 0.8f };
            }
        }

        private static double Midi(int note) { return 440.0 * Math.Pow(2.0, (note - 69) / 12.0); }

        private static void Pad(float[] buf, double startSec, double lenSec, double freq, float gain)
        {
            int start = (int)(startSec * SampleRate), len = (int)(lenSec * SampleRate);
            double attack = 1.2, release = 0.9;
            for (int i = 0; i < len && start + i < buf.Length; i++)
            {
                double t = (double)i / SampleRate, env = Math.Min(1.0, t / attack) * Math.Min(1.0, (lenSec - t) / release);
                if (env <= 0) continue;
                double ph = 2 * Math.PI * freq * t;
                double v = Math.Sin(ph) + 0.35 * Math.Sin(2 * ph) + 0.18 * Math.Sin(3 * ph + 0.5) + 0.07 * Math.Sin(5 * ph);
                buf[start + i] += (float)(v * env * gain * 0.5);
            }
        }

        private static void Pluck(float[] buf, double startSec, double lenSec, double freq, float gain, int harmonics)
        {
            int start = (int)(startSec * SampleRate), len = (int)(lenSec * SampleRate);
            for (int i = 0; i < len && start + i < buf.Length; i++)
            {
                double t = (double)i / SampleRate, env = Math.Min(1.0, i / 90.0) * Math.Exp(-t * (3.0 / Math.Max(0.1, lenSec)) * 2.2);
                double ph = 2 * Math.PI * freq * t, v = Math.Sin(ph);
                for (int h = 2; h <= harmonics; h++) v += Math.Sin(h * ph) / (h * h) * 1.5;
                buf[start + i] += (float)(v * env * gain * 0.6);
            }
        }

        private static void Kick(float[] buf, double startSec, float gain)
        {
            int start = (int)(startSec * SampleRate), len = (int)(0.28 * SampleRate);
            double phase = 0;
            for (int i = 0; i < len && start + i < buf.Length; i++)
            {
                double t = (double)i / SampleRate, f = 45 + 90 * Math.Exp(-t * 28);
                phase += 2 * Math.PI * f / SampleRate;
                buf[start + i] += (float)(Math.Sin(phase) * Math.Exp(-t * 11) * gain);
            }
        }

        private static void Hat(float[] buf, double startSec, float gain, Random rnd)
        {
            int start = (int)(startSec * SampleRate), len = (int)(0.05 * SampleRate);
            double prev = 0;
            for (int i = 0; i < len && start + i < buf.Length; i++)
            {
                double n = rnd.NextDouble() * 2 - 1, hp = n - prev; prev = n;     // crude high-pass: differenced noise
                buf[start + i] += (float)(hp * Math.Exp(-(double)i / (SampleRate * 0.012)) * gain);
            }
        }

        /// <summary>A few feedback echoes at unrelated delays: cheap, but enough to make the pads sound spacious.</summary>
        private static void Reverb(float[] buf)
        {
            int[] delays = { (int)(0.0297 * SampleRate), (int)(0.0371 * SampleRate), (int)(0.0411 * SampleRate), (int)(0.0437 * SampleRate) };
            float[] feedback = { 0.78f, 0.76f, 0.74f, 0.72f };
            var wet = new float[buf.Length];
            for (int c = 0; c < delays.Length; c++)
            {
                var comb = new float[buf.Length];
                int d = delays[c];
                for (int i = 0; i < buf.Length; i++)
                {
                    float x = buf[i] + (i >= d ? comb[i - d] * feedback[c] : 0f);
                    comb[i] = x;
                    wet[i] += x * 0.12f;
                }
            }
            for (int i = 0; i < buf.Length; i++) buf[i] = buf[i] * 0.75f + wet[i];
        }

        private static void Finish(float[] b, float master)
        {
            float peak = 0.0001f;
            for (int i = 0; i < b.Length; i++) peak = Math.Max(peak, Math.Abs(b[i]));
            float k = master / peak;
            for (int i = 0; i < b.Length; i++) b[i] = (float)Math.Tanh(b[i] * k * 1.1) * 0.95f;
        }
    }
}
