using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // Wood chips, smoke puffs and flying coins. Simple blocks, no particle system setup needed.
    public class FX : MonoBehaviour
    {
        static FX I;
        class Bit { public Transform t; public Vector3 v; public float life, max, floor; public int kind; public Vector3 s0; }
        readonly List<Bit> bits = new List<Bit>();

        void Awake() { I = this; }

        const int MaxBits = 260;   // a busy moment never piles up more than this; the oldest go first

        static void Add(Vector3 at, Vector3 size, Material m, Vector3 v, float life, int kind, float floor)
        {
            if (I == null || m == null) return;
            if (float.IsNaN(at.x) || float.IsNaN(at.y) || float.IsNaN(at.z)) return;
            while (I.bits.Count >= MaxBits)
            {
                var old = I.bits[0];
                if (old.t != null) Destroy(old.t.gameObject);
                I.bits.RemoveAt(0);
            }
            var g = Shapes.Box(I.transform, size, m, at);
            g.transform.rotation = Random.rotation;
            I.bits.Add(new Bit { t = g.transform, v = v, life = life, max = life, kind = kind, floor = floor, s0 = size });
        }

        public static void Chips(Vector3 at, Material m, int n = 8, float spread = 5f)
        {
            for (int i = 0; i < n; i++)
                Add(at, new Vector3(0.12f, 0.08f, 0.12f), m,
                    new Vector3(Random.Range(-spread, spread) * 0.5f, Random.Range(2f, 5f), Random.Range(-spread, spread) * 0.5f), 1f, 0, -999f);
        }

        public static void Puff(Vector3 at, string hex)
        {
            Add(at, Vector3.one * 0.5f, Shapes.Mat(hex), new Vector3(Random.Range(-0.2f, 0.2f), 1.2f, Random.Range(-0.2f, 0.2f)), 1.6f, 1, -999f);
        }

        // Leaves that drift down, swaying and spinning, and settle on the ground.
        public static void Leaves(Vector3 at, Material m, int n, float spread)
        {
            for (int i = 0; i < n; i++)
                Add(at + new Vector3(Random.Range(-spread, spread), Random.Range(-0.6f, 0.6f), Random.Range(-spread, spread)), new Vector3(0.22f, 0.03f, 0.16f), m,
                    new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0f, 1.2f), Random.Range(-0.8f, 0.8f)), Random.Range(2.4f, 3.6f), 3, -999f);
        }

        // A low, spreading cloud of dust, for a tree hitting the ground.
        public static void Dust(Vector3 at, float size)
        {
            Add(at, Vector3.one * size, Shapes.Mat("#D8C6A0"), new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(0.3f, 0.9f), Random.Range(-1.4f, 1.4f)), Random.Range(1.2f, 1.8f), 1, -999f);
        }

        // A big, slow, dark puff that grows as it rises (volcano smoke, a log burning up).
        public static void Smoke(Vector3 at, float size, string hex)
        {
            Add(at, Vector3.one * size, Shapes.Mat(hex), new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(2.2f, 3.2f), Random.Range(-0.5f, 0.5f)), Random.Range(3.5f, 4.5f), 1, -999f);
        }

        // A glowing spark that floats up, wobbling, and winks out.
        public static void Ember(Vector3 at)
        {
            Add(at + new Vector3(Random.Range(-0.4f, 0.4f), 0, Random.Range(-0.4f, 0.4f)), Vector3.one * Random.Range(0.07f, 0.13f), Shapes.Glow(Random.value < 0.5f ? "#FF8A3D" : "#FFC46B", 2.4f),
                new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(1.6f, 3.2f), Random.Range(-0.4f, 0.4f)), Random.Range(1.4f, 2.4f), 4, -999f);
        }

        // A pale twinkle that floats up and winks out (Starfall Hollow).
        public static void Sparkle(Vector3 at)
        {
            Add(at + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.2f, 0.2f), Random.Range(-0.5f, 0.5f)), Vector3.one * Random.Range(0.06f, 0.12f), Shapes.Glow(Random.value < 0.6f ? "#E6EEFF" : "#FFF1B8", 2.4f),
                new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.8f, 2f), Random.Range(-0.5f, 0.5f)), Random.Range(1.2f, 2.2f), 4, -999f);
        }

        // A snowflake that drifts down, swaying, and settles (Frostpine Heights, v0.21).
        public static void Snow(Vector3 at)
        {
            Add(at, Vector3.one * Random.Range(0.06f, 0.11f), Shapes.Mat("#FFFFFF"), new Vector3(Random.Range(-0.4f, 0.4f), -0.5f, Random.Range(-0.4f, 0.4f)), Random.Range(4f, 6f), 3, -999f);
        }

        public static void Coin(Vector3 at, Vector3 v, float floorY)
        {
            Add(at, new Vector3(0.28f, 0.05f, 0.28f), Shapes.Mat("#F2C14E", 0.6f, 0.5f), v, 2.4f, 2, floorY);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                if (b.t == null) { bits.RemoveAt(i); continue; }
                b.life -= dt;
                if (b.kind == 3)
                {
                    // a leaf: drifts down slowly, swaying and spinning, then rests on the ground and shrinks away
                    if (b.floor < 0f)
                    {
                        b.v = Vector3.MoveTowards(b.v, new Vector3(0, -1.1f, 0), dt * 2.5f);
                        var sway = new Vector3(Mathf.Sin(b.life * 3.1f + b.s0.x * 40f), 0, Mathf.Cos(b.life * 2.3f)) * 0.8f;
                        b.t.position += (b.v + sway) * dt;
                        b.t.Rotate(90f * dt, 160f * dt, 40f * dt);
                        float gy = Terra.H(b.t.position.x, b.t.position.z) + 0.03f;
                        if (b.t.position.y < gy) { var p = b.t.position; p.y = gy; b.t.position = p; b.floor = 1f; b.t.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0); }
                    }
                    b.t.localScale = b.s0 * Mathf.Clamp01(b.life / 0.6f);
                }
                else if (b.kind == 4)
                {
                    // an ember: drifts up and sideways, flickering smaller
                    b.t.position += (b.v + new Vector3(Mathf.Sin(b.life * 5f + b.s0.x * 90f), 0, Mathf.Cos(b.life * 4f)) * 0.35f) * dt;
                    b.t.localScale = b.s0 * Mathf.Clamp01(b.life / b.max * 1.4f) * (0.8f + 0.2f * Mathf.Sin(b.life * 30f));
                }
                else if (b.kind == 1)
                {
                    b.t.position += b.v * dt;
                    float k = 1f + (1f - b.life / b.max) * 1.5f;
                    float shrink = Mathf.Clamp01(b.life / 0.6f);
                    b.t.localScale = b.s0 * k * shrink;
                }
                else
                {
                    b.v.y -= 14f * dt;
                    b.t.position += b.v * dt;
                    if (b.t.position.y < b.floor) { var p = b.t.position; p.y = b.floor; b.t.position = p; b.v = Vector3.zero; }
                    else b.t.Rotate(400f * dt, 0, 0);
                }
                if (b.life <= 0f) { Destroy(b.t.gameObject); bits.RemoveAt(i); }
            }
        }
    }

    // Tiny generated sound blips, so the demo has feedback without audio files.

}
