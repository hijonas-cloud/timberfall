using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // An apple shaken loose from an apple tree's crown when you chop it (v0.21). It drops, bounces and rolls.
    // Walk over it to eat it: 20 seconds of "apple pep", running about a third faster. Apples go soft and
    // vanish after two minutes, and only a few dozen lie about at once.
    public class Apple : MonoBehaviour
    {
        static readonly List<Apple> all = new List<Apple>();
        float life = 120f, armT = 0.6f;

        public static void Drop(Vector3 at)
        {
            if (all.Count >= 30 && all[0] != null) Destroy(all[0].gameObject);
            var g = new GameObject("Apple");
            g.transform.position = at;
            g.transform.rotation = Random.rotation;
            Shapes.Box(g.transform, new Vector3(0.3f, 0.28f, 0.3f), Shapes.Mat(Random.value < 0.25f ? "#E0A23B" : "#D64B3A"), Vector3.zero);
            Shapes.Box(g.transform, new Vector3(0.04f, 0.12f, 0.04f), Shapes.Mat("#5A3A24"), new Vector3(0, 0.18f, 0));
            Shapes.Box(g.transform, new Vector3(0.12f, 0.03f, 0.07f), Shapes.Mat("#6DAA4A"), new Vector3(0.06f, 0.2f, 0), new Vector3(0, 0, 20f), false);
            var col = g.AddComponent<SphereCollider>(); col.radius = 0.16f;
            var rb = g.AddComponent<Rigidbody>();
            rb.mass = 0.2f;
            Compat.SetDamping(rb, 0.1f, 0.6f);
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            Compat.SetVel(rb, new Vector3(Random.Range(-1f, 1f), 0.5f, Random.Range(-1f, 1f)));
            all.Add(g.AddComponent<Apple>());
        }

        void Update()
        {
            life -= Time.deltaTime;
            armT -= Time.deltaTime;
            if (life <= 0f || transform.position.y < -20f) { Destroy(gameObject); return; }
            var p = Player.I;
            if (p == null || armT > 0f || p.driving != null) return;
            var d = p.transform.position + Vector3.up * 0.6f - transform.position;
            if (d.magnitude < 1.4f)
            {
                bool fresh = p.pep <= 0f;
                p.pep = 20f;
                Sfx.Play("crunch", 0.8f);
                FX.Chips(transform.position, Shapes.Mat("#F3E3B5"), 6, 3f);
                if (GameState.I != null && fresh) GameState.I.Toast("Apple pep! You run faster for 20 seconds");
                Destroy(gameObject);
            }
        }

        void OnDestroy() { all.Remove(this); }
    }
}
