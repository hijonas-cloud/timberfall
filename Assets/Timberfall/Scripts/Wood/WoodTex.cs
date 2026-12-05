using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // Wood surfaces painted in code, once: lengthwise grain for bare (debarked) wood, and growth rings
    // for cut ends. Both are greyscale, so the material's colour decides the wood, and one texture
    // serves every kind of tree.
    public static class WoodTex
    {
        static Texture2D grain, rings;
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        public static Texture2D Grain { get { if (grain == null) grain = MakeGrain(); return grain; } }
        public static Texture2D Rings { get { if (rings == null) rings = MakeRings(); return rings; } }

        // A textured material in colour c, cached by key. glow > 0 makes it softly glow (glowcap willow).
        public static Material Mat(string key, Texture2D tex, Color c, float smooth, float glow)
        {
            Material m;
            if (mats.TryGetValue(key, out m) && m != null) return m;
            m = Shapes.Textured(tex);
            m.name = "TF wood " + key;
            Shapes.Tint(m, c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (glow > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * glow);
            }
            mats[key] = m;
            return m;
        }

        // Grain runs along the texture's height, which on a log's four sides is along its length.
        static Texture2D MakeGrain()
        {
            const int w = 32, h = 64;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "TF grain", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            var rng = new System.Random(31);
            const int n = 8;
            var sx = new float[n]; var sw = new float[n]; var sd = new float[n];
            for (int i = 0; i < n; i++)
            {
                sx[i] = (float)rng.NextDouble() * w;
                sw[i] = 0.7f + (float)rng.NextDouble() * 1.6f;
                sd[i] = 0.05f + (float)rng.NextDouble() * 0.11f;
            }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = 1f;
                    for (int i = 0; i < n; i++)
                    {
                        // each streak wanders gently and wraps round the edges so the sides tile
                        float cx = sx[i] + Mathf.Sin(y * 0.098f + i * 1.7f) * 1.4f;
                        float dx = Mathf.Abs(x - cx) % w; dx = Mathf.Min(dx, w - dx);
                        v -= sd[i] * Mathf.Clamp01(1f - dx / sw[i]);
                    }
                    v -= 0.035f * (float)rng.NextDouble();
                    byte b = (byte)Mathf.RoundToInt(Mathf.Clamp01(v) * 255f);
                    px[y * w + x] = new Color32(b, b, b, 255);
                }
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }

        // Rings round a dark pith, slightly wobbly, with the outer wood a touch darker and two drying cracks.
        static Texture2D MakeRings()
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "TF rings", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            var rng = new System.Random(32);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                    float a = Mathf.Atan2(dy, dx);
                    float wob = Mathf.Sin(a * 3f + 0.6f) * 0.014f + Mathf.Sin(a * 7f + 2f) * 0.006f;
                    float ring = 0.5f + 0.5f * Mathf.Cos((r + wob) * Mathf.PI * 2f * 6.5f);
                    float v = 1f - 0.13f * ring * ring * ring;
                    v -= 0.22f * Mathf.Clamp01(1f - r / 0.07f);
                    v -= 0.07f * Mathf.Clamp01((r - 0.8f) / 0.25f);
                    float crack = Mathf.Min(Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 35f)), Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 200f)));
                    if (r > 0.12f && r < 0.62f && crack < 2.2f) v -= 0.16f * (1f - crack / 2.2f);
                    v -= 0.03f * (float)rng.NextDouble();
                    byte b = (byte)Mathf.RoundToInt(Mathf.Clamp01(v) * 255f);
                    px[y * n + x] = new Color32(b, b, b, 255);
                }
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }
    }
}
