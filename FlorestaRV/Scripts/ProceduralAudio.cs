using UnityEngine;

namespace FlorestaRV
{
    public static class ProceduralAudio
    {
        public const int SampleRate = 44100;

        static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Saw(float phaseCycles)
        {
            return 2f * (phaseCycles - Mathf.Floor(phaseCycles + 0.5f));
        }

        public static AudioClip Sweep(string name, float f0, float f1, float duration, float amp)
        {
            int n = Mathf.CeilToInt(SampleRate * duration);
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float f = Mathf.Lerp(f0, f1, t);
                phase += 2f * Mathf.PI * f / SampleRate;
                float env = Mathf.Min(1f, i / (SampleRate * 0.005f)) * (1f - t) * (1f - t);
                data[i] = Mathf.Sin(phase) * amp * env;
            }
            return Make(name, data);
        }

        public static AudioClip Notes(string name, float[] freqs, float noteDuration, float amp)
        {
            int perNote = Mathf.CeilToInt(SampleRate * noteDuration);
            int tail = perNote * 2;
            int n = perNote * freqs.Length + tail;
            var data = new float[n];
            for (int k = 0; k < freqs.Length; k++)
            {
                int start = k * perNote;
                int len = perNote + tail;
                for (int i = 0; i < len && start + i < n; i++)
                {
                    float t = (float)i / len;
                    float env = Mathf.Min(1f, i / (SampleRate * 0.004f)) * Mathf.Pow(1f - t, 3f);
                    float s = Mathf.Sin(2f * Mathf.PI * freqs[k] * i / SampleRate);
                    s += 0.3f * Mathf.Sin(4f * Mathf.PI * freqs[k] * i / SampleRate);
                    data[start + i] += s * amp * env;
                }
            }
            return Make(name, data);
        }

        public static AudioClip Noise(string name, float duration, float amp)
        {
            int n = Mathf.CeilToInt(SampleRate * duration);
            var data = new float[n];
            var rng = new System.Random(7);
            float prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                prev = Mathf.Lerp(prev, white, 0.25f);
                data[i] = prev * amp * (1f - t) * (1f - t);
            }
            return Make(name, data);
        }

        public static AudioClip Teleport()
        {
            return Sweep("teleporte", 1100f, 280f, 0.28f, 0.22f);
        }

        public static AudioClip Scream(float duration)
        {
            int n = Mathf.CeilToInt(SampleRate * duration);
            var data = new float[n];
            var rng = new System.Random(11);
            float p1 = 0f, p2 = 0f, p3 = 0f, noise = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float wobble = Mathf.Sin(2f * Mathf.PI * 7f * t) * 70f + Mathf.Sin(2f * Mathf.PI * 13f * t) * 35f;
                float f1 = Mathf.Lerp(1150f, 650f, u) + wobble;
                p1 += f1 / SampleRate;
                p2 += f1 * 1.47f / SampleRate;
                p3 += f1 * 0.51f / SampleRate;
                noise = Mathf.Lerp(noise, (float)(rng.NextDouble() * 2.0 - 1.0), 0.5f);
                float s = 0.45f * Saw(p1) + 0.3f * Saw(p2) + 0.25f * Saw(p3) + 0.4f * noise;
                float env = Mathf.Min(1f, t / 0.01f) * (u < 0.65f ? 1f : 1f - (u - 0.65f) / 0.35f);
                s *= 2.8f;
                s = s / (1f + Mathf.Abs(s)); // distorção
                data[i] = s * 0.95f * env;
            }
            return Make("grito", data);
        }

        public static AudioClip Heartbeat()
        {
            int n = Mathf.CeilToInt(SampleRate * 1.6f);
            var data = new float[n];
            float[] beats = { 0f, 0.28f, 0.8f, 1.08f };
            foreach (float b in beats)
            {
                int start = Mathf.FloorToInt(b * SampleRate);
                int len = Mathf.FloorToInt(0.25f * SampleRate);
                for (int i = 0; i < len && start + i < n; i++)
                {
                    float t = (float)i / SampleRate;
                    float f = Mathf.Lerp(60f, 35f, t / 0.25f);
                    data[start + i] += Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 16f) * 0.9f;
                }
            }
            return Make("coracao", data);
        }

        public static AudioClip Whisper(float duration, int seed)
        {
            int n = Mathf.CeilToInt(SampleRate * duration);
            var data = new float[n];
            var rng = new System.Random(seed);
            float lp1 = 0f, lp2 = 0f;
            float r1 = 3f + seed % 3, r2 = 5.3f + seed % 2;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp1 = Mathf.Lerp(lp1, white, 0.55f);
                lp2 = Mathf.Lerp(lp2, white, 0.06f);
                float band = lp1 - lp2; // filtro "passa-banda" simples
                float syllables = Mathf.Abs(Mathf.Sin(2f * Mathf.PI * r1 * t)) * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * r2 * t));
                float fade = Mathf.Sin(Mathf.PI * u);
                data[i] = band * syllables * fade * 0.6f;
            }
            return Make("sussurro" + seed, data);
        }

        public static AudioClip Drone(float duration)
        {
            int n = Mathf.CeilToInt(SampleRate * duration);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float lfo = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * (1f / duration) * t);
                float s = 0.35f * Mathf.Sin(2f * Mathf.PI * 55f * t)
                        + 0.22f * Mathf.Sin(2f * Mathf.PI * 82.5f * t)
                        + 0.12f * Mathf.Sin(2f * Mathf.PI * 110.25f * t)
                        + 0.10f * Mathf.Sin(2f * Mathf.PI * 41.25f * t);
                data[i] = s * lfo * 0.5f;
            }
            return Make("drone", data);
        }
    }
}
