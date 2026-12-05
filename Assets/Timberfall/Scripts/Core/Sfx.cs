using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // Every sound is generated in code: no audio files to import.
    // One-shots for actions, plus two ambient loops (meadow birds and ridge wind) that fade with where you are.
    public class Sfx : MonoBehaviour
    {
        static Sfx I;
        AudioSource src, steps, birds, wind;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        const int Rate = 44100;

        void Awake()
        {
            I = this;
            src = Source(false);
            steps = Source(false);
            Make("chop", 150, 60, 0.09f, 0.35f, true);
            Make("clunk", 110, 50, 0.22f, 0.5f, false);
            Make("bell", 880, 870, 1.1f, 0.25f, false);
            Make("coin", 1300, 1900, 0.12f, 0.15f, false);
            Make("buy", 660, 990, 0.25f, 0.2f, false);
            Make("jump", 300, 520, 0.12f, 0.12f, false);
            Noise("step", 0.07f, 0.22f, 0.15f, 3f);
            Make("tick", 1100, 800, 0.05f, 0.12f, false);
            Noise("rasp", 0.22f, 0.3f, 0.55f, 0.8f);
            Noise("whoosh", 1.8f, 0.35f, 0.04f, 0.6f);
            Noise("thud", 0.25f, 0.5f, 0.08f, 2.2f);
            Noise("paper", 0.28f, 0.2f, 0.7f, 0.9f);
            Store("engine", EngineLoop());
            Store("crank", Crank());
            Store("horn", Horn());
            birds = Source(true); birds.clip = Birds(); birds.volume = 0; birds.Play();
            wind = Source(true); wind.clip = WindLoop(); wind.volume = 0; wind.Play();
        }

        AudioSource Source(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false; s.spatialBlend = 0f; s.loop = loop;
            return s;
        }

        void Make(string name, float f0, float f1, float len, float vol, bool square)
        {
            int n = Mathf.CeilToInt(len * Rate);
            var data = new float[n];
            float phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float f = f0 * Mathf.Pow(f1 / f0, t);
                phase += 2 * Mathf.PI * f / Rate;
                float s = Mathf.Sin(phase);
                if (square) s = Mathf.Sign(s) * 0.6f;
                data[i] = s * vol * Mathf.Pow(1f - t, 2f);
            }
            Store(name, data);
        }

        // Low-passed noise with an attack/decay shape. smooth is the filter amount (smaller = duller).
        void Noise(string name, float len, float vol, float smooth, float decay)
        {
            int n = Mathf.CeilToInt(len * Rate);
            var data = new float[n];
            float y = 0;
            var rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                y += ((float)rng.NextDouble() * 2f - 1f - y) * smooth;
                float env = decay > 1f ? Mathf.Pow(1f - t, decay) : Mathf.Sin(Mathf.PI * t);
                data[i] = y * vol * 3f * env;
            }
            Store(name, data);
        }

        void Store(string name, float[] data)
        {
            var c = AudioClip.Create(name, data.Length, 1, Rate, false);
            c.SetData(data, 0);
            clips[name] = c;
        }

        // A putt-putt engine note that loops seamlessly: 30 cycles of 75 Hz with 15 cylinder pulses.
        // Vehicles play it on their own AudioSource and bend the pitch with the revs.
        static float[] EngineLoop()
        {
            int n = Mathf.RoundToInt(0.4f * Rate);
            var data = new float[n];
            var rng = new System.Random(5);
            var amp = new float[15];
            for (int k = 0; k < amp.Length; k++) amp[k] = 0.75f + 0.25f * (float)rng.NextDouble();
            float peak = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float s = 0f;
                for (int h = 1; h <= 7; h++) s += Mathf.Sin(2 * Mathf.PI * h * 75f * t + h * 0.7f) / h * (h % 2 == 1 ? 1f : 0.55f);
                float ph = 37.5f * t;
                int pulse = Mathf.FloorToInt(ph) % amp.Length;
                float env = 0.45f + 0.55f * amp[pulse] * Mathf.Pow(0.5f - 0.5f * Mathf.Cos(2 * Mathf.PI * ph), 3f);
                data[i] = s * env;
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }
            for (int i = 0; i < n; i++) data[i] *= 0.5f / peak;
            return data;
        }

        // The starter motor grinding three times, then the engine catching.
        static float[] Crank()
        {
            int n = Mathf.RoundToInt(0.95f * Rate);
            var data = new float[n];
            var rng = new System.Random(9);
            float y = 0f, phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                y += ((float)rng.NextDouble() * 2f - 1f - y) * 0.2f;
                float s = 0f;
                if (t < 0.62f)
                {
                    float burst = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * (t / 0.62f) * 3f)), 0.6f);
                    phase += 2 * Mathf.PI * 32f / Rate;
                    s = (Mathf.Sign(Mathf.Sin(phase)) * 0.5f + y * 1.4f) * burst * 0.45f;
                }
                else
                {
                    float u = (t - 0.62f) / 0.33f;
                    phase += 2 * Mathf.PI * Mathf.Lerp(55f, 85f, u) / Rate;
                    s = (Mathf.Sin(phase) + 0.5f * Mathf.Sin(phase * 2f) + 0.3f * Mathf.Sin(phase * 3f) + y * 0.6f) * 0.4f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 1.3f));
                }
                data[i] = s;
            }
            return data;
        }

        // A friendly two-note "meep meep".
        static float[] Horn()
        {
            int n = Mathf.RoundToInt(0.42f * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                bool on = t < 0.17f || (t > 0.23f && t < 0.4f);
                if (!on) continue;
                float local = t < 0.2f ? t : t - 0.23f;
                float env = Mathf.Clamp01(local / 0.01f) * Mathf.Clamp01((0.17f - local) / 0.03f);
                float s = (float)System.Math.Tanh(3f * Mathf.Sin(2 * Mathf.PI * 392f * t)) + 0.8f * (float)System.Math.Tanh(3f * Mathf.Sin(2 * Mathf.PI * 494f * t));
                data[i] = s * 0.16f * env;
            }
            return data;
        }

        static AudioClip Birds()
        {
            float len = 9f; int n = Mathf.CeilToInt(len * Rate);
            var data = new float[n];
            var rng = new System.Random(7);
            for (int k = 0; k < 14; k++)
            {
                int start = rng.Next(0, n - Rate);
                float f0 = 2200f + (float)rng.NextDouble() * 1800f;
                int notes = rng.Next(2, 5);
                for (int m = 0; m < notes; m++)
                {
                    int s0 = start + m * (int)(Rate * 0.13f);
                    int len2 = (int)(Rate * 0.09f);
                    float phase = 0, f = f0 * (1f + 0.15f * m);
                    for (int i = 0; i < len2 && s0 + i < n; i++)
                    {
                        float t = (float)i / len2;
                        phase += 2 * Mathf.PI * f * (1f + 0.25f * Mathf.Sin(t * 9f)) / Rate;
                        data[s0 + i] += Mathf.Sin(phase) * Mathf.Sin(Mathf.PI * t) * 0.06f;
                    }
                }
            }
            var c = AudioClip.Create("birds", n, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        static AudioClip WindLoop()
        {
            float len = 6f; int n = Mathf.CeilToInt(len * Rate);
            var data = new float[n];
            var rng = new System.Random(11);
            float y = 0;
            for (int i = 0; i < n; i++)
            {
                y += ((float)rng.NextDouble() * 2f - 1f - y) * 0.03f;
                float t = (float)i / n;
                float swell = 0.6f + 0.4f * Mathf.Sin(t * Mathf.PI * 2f * 3f);   // whole cycles, so the loop is seamless
                data[i] = y * 0.9f * swell;
            }
            // cross-fade the ends so the noise loops without a click
            int fade = Rate / 10;
            for (int i = 0; i < fade; i++) { float a = (float)i / fade; data[i] = data[i] * a + data[n - fade + i] * (1f - a); }
            var c = AudioClip.Create("wind", n - fade, 1, Rate, false);
            var trimmed = new float[n - fade];
            System.Array.Copy(data, trimmed, n - fade);
            c.SetData(trimmed, 0);
            return c;
        }

        void Update()
        {
            var p = Player.I;
            bool ridge = p != null && Terra.OnRidge(p.transform.position);
            bool playing = Hud.Started;
            float gust = Wind.I != null ? (Wind.I.Gusting ? Wind.I.Strength : Wind.I.warn > 0 ? 0.25f : 0f) : 0f;
            float birdsT = playing ? (ridge ? 0.15f : 0.55f) : 0.3f;
            float windT = playing ? (ridge ? 0.25f + gust * 0.75f : 0.06f) : 0.05f;
            birds.volume = Mathf.MoveTowards(birds.volume, birdsT, Time.unscaledDeltaTime * 0.4f);
            wind.volume = Mathf.MoveTowards(wind.volume, windT, Time.unscaledDeltaTime * 0.8f);
        }

        public static void Play(string name) { Play(name, 1f); }

        public static AudioClip Clip(string name)
        {
            AudioClip c;
            return I != null && I.clips.TryGetValue(name, out c) ? c : null;
        }

        public static void Play(string name, float vol)
        {
            if (I == null) return;
            AudioClip c;
            if (I.clips.TryGetValue(name, out c)) I.src.PlayOneShot(c, vol);
        }

        public static void Step(bool run)
        {
            if (I == null) return;
            AudioClip c;
            if (!I.clips.TryGetValue("step", out c)) return;
            I.steps.pitch = Random.Range(0.85f, 1.15f) * (run ? 1.1f : 1f);
            I.steps.PlayOneShot(c, run ? 0.8f : 0.55f);
        }
    }
}
