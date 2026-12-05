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

        static void Add(Vector3 at, Vector3 size, Material m, Vector3 v, float life, int kind, float floor)
        {
            if (I == null) return;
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
                b.life -= dt;
                if (b.kind == 1)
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
