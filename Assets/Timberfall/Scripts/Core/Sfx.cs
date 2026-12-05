using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    public class Sfx : MonoBehaviour
    {
        static Sfx I;
        AudioSource src;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        void Awake()
        {
            I = this;
            src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            Make("chop", 150, 60, 0.09f, 0.35f, true);
            Make("clunk", 110, 50, 0.22f, 0.5f, false);
            Make("bell", 880, 870, 1.1f, 0.25f, false);
            Make("coin", 1300, 1900, 0.12f, 0.15f, false);
            Make("buy", 660, 990, 0.25f, 0.2f, false);
            Make("jump", 300, 520, 0.12f, 0.12f, false);
        }

        void Make(string name, float f0, float f1, float len, float vol, bool square)
        {
            int rate = 44100, n = Mathf.CeilToInt(len * rate);
            var data = new float[n];
            float phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float f = f0 * Mathf.Pow(f1 / f0, t);
                phase += 2 * Mathf.PI * f / rate;
                float s = Mathf.Sin(phase);
                if (square) s = Mathf.Sign(s) * 0.6f;
                data[i] = s * vol * Mathf.Pow(1f - t, 2f);
            }
            var c = AudioClip.Create(name, n, 1, rate, false);
            c.SetData(data, 0);
            clips[name] = c;
        }

        public static void Play(string name)
        {
            if (I == null) return;
            AudioClip c;
            if (I.clips.TryGetValue(name, out c)) I.src.PlayOneShot(c);
        }
    }
}
