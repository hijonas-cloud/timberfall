using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // Wood surfaces painted in code, once: lengthwise grain for bare (debarked) wood, and growth rings
    // for cut ends. Both are greyscale, so the material's colour decides the wood, and one texture
    // serves every kind of tree.
    public static class WoodTex
    {
        static Texture2D grain, rings, emberBark, emberGlow, starBark, starGlow;
        static Material emberMat, starMat;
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

        // Emberwood bark (v0.18): charcoal-black, split by cracks that glow orange from the heat inside.
        // The cracks are also the material's emission map, so only they light up.
        public static Material EmberBark
        {
            get
            {
                if (emberMat != null) return emberMat;
                MakeEmber();
                var m = Shapes.Textured(emberBark);
                m.name = "TF wood ember bark";
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.08f);
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.08f);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", emberGlow);
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.white * 1.7f);
                emberMat = m;
                return m;
            }
        }

        static void MakeEmber()
        {
            const int w = 32, h = 64;
            emberBark = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "TF ember bark", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            emberGlow = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "TF ember glow", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var bark = new Color32[w * h]; var glow = new Color32[w * h];
            var rng = new System.Random(33);
            // three cracks wander up the bark, each with a couple of short side splits
            const int n = 3;
            var cx = new float[n]; var ph = new float[n];
            for (int i = 0; i < n; i++) { cx[i] = (i + 0.3f + 0.4f * (float)rng.NextDouble()) * w / n; ph[i] = (float)rng.NextDouble() * 6.28f; }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float heat = 0f;
                    for (int i = 0; i < n; i++)
                    {
                        float c = cx[i] + Mathf.Sin(y * 0.21f + ph[i]) * 2.2f + Mathf.Sin(y * 0.53f + ph[i] * 2f) * 0.9f;
                        float dx = Mathf.Abs(x - c) % w; dx = Mathf.Min(dx, w - dx);
                        heat = Mathf.Max(heat, Mathf.Clamp01(1.3f - dx / 0.9f));
                        // a side split every so often, angling up and away
                        float sy = Mathf.Repeat(y + ph[i] * 5f, 21f);
                        if (sy < 7f) { float sx = c + sy * 0.8f; float d2 = Mathf.Abs(x - sx) % w; d2 = Mathf.Min(d2, w - d2); heat = Mathf.Max(heat, Mathf.Clamp01(1f - d2 / 0.7f) * (1f - sy / 7f)); }
                    }
                    float v = 0.13f + 0.05f * (float)rng.NextDouble() + 0.03f * Mathf.Sin(y * 0.9f + x * 0.4f);
                    var b = Color.Lerp(new Color(v * 1.08f, v * 0.94f, v * 0.9f), Color.Lerp(new Color(1f, 0.42f, 0.12f), new Color(1f, 0.85f, 0.45f), heat * heat), heat);
                    var g = Color.Lerp(Color.black, Color.Lerp(new Color(1f, 0.35f, 0.08f), new Color(1f, 0.75f, 0.35f), heat), heat);
                    bark[y * w + x] = b; glow[y * w + x] = g;
                }
            emberBark.SetPixels32(bark); emberBark.Apply(true);
            emberGlow.SetPixels32(glow); emberGlow.Apply(true);
        }

        // Starbloom bark (v0.19): smooth and silvery, with dark dashes like birch and tiny specks of light that
        // glow, as if a little of the fallen star got into the wood. The specks are the emission map.
        public static Material StarBark
        {
            get
            {
                if (starMat != null) return starMat;
                MakeStar();
                var m = Shapes.Textured(starBark);
                m.name = "TF wood star bark";
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.35f);
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.35f);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", starGlow);
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.white * 1.5f);
                starMat = m;
                return m;
            }
        }

        static void MakeStar()
        {
            const int w = 32, h = 64;
            starBark = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "TF star bark", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            starGlow = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "TF star glow", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var bark = new Color32[w * h]; var glow = new Color32[w * h];
            var rng = new System.Random(34);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = 0.8f + 0.06f * (float)rng.NextDouble() + 0.03f * Mathf.Sin(x * 0.7f + y * 0.11f);
                    bark[y * w + x] = new Color(v * 0.9f, v * 0.93f, v);
                    glow[y * w + x] = Color.black;
                }
            // dark dashes across the trunk
            for (int i = 0; i < 22; i++)
            {
                int y0 = rng.Next(h), x0 = rng.Next(w), len = 3 + rng.Next(7);
                for (int k = 0; k < len; k++) { int x = (x0 + k) % w; bark[y0 * w + x] = new Color(0.36f, 0.38f, 0.46f); }
            }
            // specks of starlight
            for (int i = 0; i < 26; i++)
            {
                int y0 = rng.Next(h), x0 = rng.Next(w);
                var c = rng.NextDouble() < 0.5 ? new Color(0.85f, 0.9f, 1f) : new Color(1f, 0.95f, 0.75f);
                bark[y0 * w + x0] = c; glow[y0 * w + x0] = c;
            }
            starBark.SetPixels32(bark); starBark.Apply(true);
            starGlow.SetPixels32(glow); starGlow.Apply(true);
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
