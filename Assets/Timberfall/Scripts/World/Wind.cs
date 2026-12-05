using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // Gusts on Whistlecliff Ridge. A warning, then a few seconds of wind that rolls loose logs,
    // rocks unstrapped loads and sways the windbirch. Windbreak panels shelter everything near them.
    public class Wind : MonoBehaviour
    {
        public static Wind I;
        public static readonly List<Windbreak> breaks = new List<Windbreak>();

        public float warn, gust, gustLen = 1f;
        public Vector3 dir = Vector3.right;
        float next = 25f;

        void Awake() { I = this; }

        public bool Gusting { get { return gust > 0; } }
        public float Strength { get { return gust > 0 ? Mathf.Sin(Mathf.PI * (1f - gust / gustLen)) : 0f; } }
        public string DirName
        {
            get
            {
                float a = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg; // where it blows from
                string[] n = { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" };
                int i = Mathf.RoundToInt(((a + 360f) % 360f) / 45f) % 8;
                return n[i];
            }
        }

        static bool PlayerOnRidge { get { return Player.I != null && Terra.OnRidge(Player.I.transform.position); } }

        void Update()
        {
            if (!Hud.Started) return;
            float dt = Time.deltaTime;
            if (gust > 0)
            {
                gust -= dt;
                if (PlayerOnRidge && Random.value < dt * 14f)
                {
                    var p = Player.I.transform.position - dir * 8f + new Vector3(Random.Range(-8f, 8f), Random.Range(0.5f, 4f), Random.Range(-8f, 8f));
                    FX.Puff(p, "#FFFFFF");
                }
            }
            else if (warn > 0)
            {
                warn -= dt;
                if (warn <= 0)
                {
                    gustLen = gust = Random.Range(3.5f, 5.5f);
                    foreach (var t in FindObjectsByType<TreeRoot>(FindObjectsSortMode.None))
                        if (Terra.OnRidge(t.transform.position) && !t.felled) t.Shake();
                    if (PlayerOnRidge) Sfx.Play("whoosh");
                }
            }
            else
            {
                next -= dt;
                if (next <= 0)
                {
                    next = Random.Range(30f, 55f);
                    warn = 3f;
                    float a = Random.Range(0f, Mathf.PI * 2f);
                    dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    if (PlayerOnRidge && GameState.I != null) GameState.I.Toast("Wind's picking up from the " + DirName + "! Strap your load");
                }
            }
        }

        public static bool Sheltered(Vector3 p)
        {
            foreach (var b in breaks)
            {
                if (b == null) continue;
                var d = b.transform.position - p; d.y = 0;
                if (d.magnitude < 7f) return true;
            }
            return false;
        }

        void FixedUpdate()
        {
            if (gust <= 0 || GameState.I == null) return;
            float k = Strength;
            var gs = GameState.I;
            foreach (var p in gs.pieces)
            {
                if (p == null || p.busy || p.strappedTo != null || p.rb == null || p.rb.isKinematic) continue;
                var pos = p.transform.position;
                if (!Terra.OnRidge(pos) || Sheltered(pos)) continue;
                bool held = Player.I != null && Player.I.Held == p;
                float accel = Mathf.Lerp(6f, 1.5f, Mathf.Clamp01(p.rb.mass / 200f)) * k * (held ? 0.35f : 1f);
                p.rb.AddForce(dir * accel, ForceMode.Acceleration);
                p.rb.AddTorque(Vector3.Cross(Vector3.up, dir) * accel * 0.6f, ForceMode.Acceleration);
            }
            foreach (var v in new[] { gs.cart, gs.wagon, gs.trailer })
            {
                if (v == null || !Terra.OnRidge(v.transform.position) || Sheltered(v.transform.position)) continue;
                int loose = v.strapped ? 0 : v.Cargo().Count;
                v.rb.AddForce(dir * (0.8f + loose * 0.25f) * k, ForceMode.Acceleration);
                v.rb.AddTorque(v.transform.forward * (loose * 0.35f) * k * Mathf.Sin(Time.time * 6f), ForceMode.Acceleration);
            }
        }
    }
}
