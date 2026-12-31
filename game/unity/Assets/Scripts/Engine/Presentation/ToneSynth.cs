using System;

namespace ZeroDay.Engine.Presentation
{
    public enum Sfx { Click, Ok, Error, Achievement, Door, Hum, GhostGlitch }

    /// <summary>
    /// Generates every game sound as raw mono samples (-1..1) from maths, so the game ships no audio files and stays small.
    /// Deterministic (fixed noise seed) so it can be unit-tested.
    /// </summary>
    public static class ToneSynth
    {
        public const int SampleRate = 22050;

        public static float[] Generate(Sfx kind)
        {
            switch (kind)
            {
                case Sfx.Click: return Click();
                case Sfx.Ok: return Notes(new[] { 660f, 880f }, 0.09f, 0.35f);
                case Sfx.Error: return Buzz();
                case Sfx.Achievement: return Notes(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.12f, 0.4f);
                case Sfx.Door: return Whoosh();
                case Sfx.Hum: return Hum();
                case Sfx.GhostGlitch: return Glitch();
                default: return new float[1];
            }
        }

        private static float[] Buf(float seconds) { return new float[(int)(SampleRate * seconds)]; }

        private static float[] Click()
        {
            var b = Buf(0.04f); var rnd = new Random(7);
            for (int i = 0; i < b.Length; i++) { float env = (float)Math.Exp(-i / (SampleRate * 0.006)); b[i] = ((float)rnd.NextDouble() * 2f - 1f) * env * 0.35f; }
            return b;
        }

        private static float[] Notes(float[] freqs, float noteLen, float gain)
        {
            var b = Buf(noteLen * freqs.Length + 0.15f);
            for (int n = 0; n < freqs.Length; n++)
            {
                int start = (int)(n * noteLen * SampleRate), len = Math.Min(b.Length - start, (int)((noteLen + 0.15f) * SampleRate));
                for (int i = 0; i < len; i++)
                {
                    double t = (double)i / SampleRate; float env = (float)(Math.Min(1.0, i / 120.0) * Math.Exp(-t * 14.0));
                    b[start + i] += (float)Math.Sin(2 * Math.PI * freqs[n] * t) * env * gain;
                }
            }
            return Limit(b);
        }

        private static float[] Buzz()
        {
            var b = Buf(0.22f);
            for (int i = 0; i < b.Length; i++)
            {
                double t = (double)i / SampleRate; float env = (float)(Math.Min(1.0, i / 80.0) * Math.Max(0.0, 1.0 - t / 0.22));
                float saw = (float)((t * 110.0) % 1.0) * 2f - 1f;
                b[i] = saw * env * 0.25f;
            }
            return b;
        }

        private static float[] Whoosh()
        {
            var b = Buf(0.45f); var rnd = new Random(11); float lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                double t = (double)i / b.Length; float env = (float)Math.Sin(Math.PI * t);
                float n = (float)rnd.NextDouble() * 2f - 1f; lp += (n - lp) * (float)(0.04 + 0.2 * t);
                b[i] = lp * env * 0.5f;
            }
            return Limit(b);
        }

        /// <summary>Two seconds of low mains hum. Frequencies are whole numbers of cycles per buffer, so the loop has no click.</summary>
        private static float[] Hum()
        {
            var b = Buf(2f);
            for (int i = 0; i < b.Length; i++)
            {
                double t = (double)i / b.Length;
                b[i] = (float)(Math.Sin(2 * Math.PI * 100 * t) * 0.10 + Math.Sin(2 * Math.PI * 200 * t) * 0.04 + Math.Sin(2 * Math.PI * 50 * t) * 0.08);
            }
            return b;
        }

        private static float[] Glitch()
        {
            var b = Buf(0.3f); var rnd = new Random(23);
            for (int i = 0; i < b.Length; i++)
            {
                double t = (double)i / SampleRate; float env = (float)Math.Max(0.0, 1.0 - t / 0.3);
                bool gate = ((int)(t * 40)) % 2 == 0;
                b[i] = gate ? ((float)rnd.NextDouble() * 2f - 1f) * env * 0.25f : (float)Math.Sin(2 * Math.PI * 330 * t) * env * 0.15f;
            }
            return b;
        }

        private static float[] Limit(float[] b)
        {
            float peak = 0f; foreach (var s in b) peak = Math.Max(peak, Math.Abs(s));
            if (peak > 0.95f) for (int i = 0; i < b.Length; i++) b[i] *= 0.95f / peak;
            return b;
        }
    }
}
