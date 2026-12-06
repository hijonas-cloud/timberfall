using UnityEngine;

namespace Timberfall
{
    // A standing tree. Angular square trunks with flat, tilted leaf slabs (never round balls).
    // Felled trees leave a stump and regrow from a sapling after a while.
    public class TreeRoot : MonoBehaviour
    {
        public WoodKind kind;
        public WoodSegment trunk;
        public bool felled;
        public bool planted;   // grown from a seed the player planted (saved separately)
        public float grow = 1f;
        public int odd;        // an oddity (rare tree), see Oddities; 0 for an ordinary tree
        float shake;

        public bool Grown { get { return grow >= 1f; } }

        public static TreeRoot Make(Transform parent, float x, float z, WoodKind kind)
        {
            var g = new GameObject(Woods.Name(kind) + " tree");
            g.transform.SetParent(parent, false);
            g.transform.position = Terra.At(x, z) - Vector3.up * 0.15f;
            g.transform.eulerAngles = new Vector3(0, Random.Range(0f, 360f), 0);
            var t = g.AddComponent<TreeRoot>();
            t.kind = kind;
            int leafV = Random.Range(0, 5);
            if (kind == WoodKind.Apple)
            {
                t.trunk = WoodSegment.Create(g.transform, Vector3.zero, Quaternion.identity, 3.6f, 0.78f, kind, false, 0);
                LeafSlabs(t.trunk.transform, 4.3f, 2.2f, 2, kind, leafV);
                int n = Random.Range(3, 5); float r0 = Random.Range(0f, 360f);
                for (int i = 0; i < n; i++)
                {
                    float at = Random.Range(2.3f, 3.3f), L = Random.Range(1.8f, 2.5f);
                    var rot = Quaternion.Euler(0, r0 + i * 360f / n + Random.Range(-15f, 15f), 0) * Quaternion.Euler(0, 0, -Random.Range(35f, 55f));
                    var b = WoodSegment.Create(t.trunk.transform, new Vector3(0, at, 0), rot, L, 0.38f, kind, true, 0);
                    LeafSlabs(b.transform, L + 0.25f, Random.Range(1.5f, 1.9f), 2, kind, leafV);
                }
            }
            else if (kind == WoodKind.Willow)
            {
                // glowcap willow: a short, thick, leaning trunk with long glowing curtains hanging from its crown
                t.trunk = WoodSegment.Create(g.transform, Vector3.zero, Quaternion.Euler(Random.Range(-6f, 6f), 0, Random.Range(-6f, 6f)), 4.2f, 0.9f, kind, false, 0);
                float r0 = Random.Range(0f, 360f);
                for (int i = 0; i < 4; i++)
                {
                    var rot = Quaternion.Euler(0, r0 + i * 90f + Random.Range(-15f, 15f), 0) * Quaternion.Euler(0, 0, -Random.Range(55f, 70f));
                    float L = Random.Range(1.8f, 2.4f);
                    var b = WoodSegment.Create(t.trunk.transform, new Vector3(0, Random.Range(3.2f, 3.9f), 0), rot, L, 0.36f, kind, true, 0);
                    var lg = new GameObject("Curtain"); lg.AddComponent<Leaf>();
                    lg.transform.SetParent(b.transform, false);
                    lg.transform.localPosition = new Vector3(0, L, 0);
                    // curtains hang straight down in world space whatever the branch angle
                    lg.transform.rotation = Quaternion.identity;
                    for (int k = 0; k < 3; k++)
                        Shapes.Box(lg.transform, new Vector3(Random.Range(0.9f, 1.4f), Random.Range(2.2f, 3.2f), 0.18f), Woods.Leaf(kind, k + i),
                            new Vector3(Random.Range(-0.5f, 0.5f), -1.3f, Random.Range(-0.5f, 0.5f)), new Vector3(0, Random.Range(0f, 180f), 0), false);
                }
                LeafSlabs(t.trunk.transform, 4.5f, 2.6f, 2, kind, leafV);
            }
            else if (kind == WoodKind.Ember)
            {
                // emberwood: a squat charcoal trunk split by glowing cracks, branching like a candelabra into a
                // smouldering crown. The two on Cinderpeak's rim ("heartfire") grow half as big again.
                bool big = Terra.VolcanoR(x, z) < Terra.R_RIM + 1f;
                float k = big ? 1.35f : 1f;
                t.trunk = WoodSegment.Create(g.transform, Vector3.zero, Quaternion.Euler(Random.Range(-5f, 5f), 0, Random.Range(-5f, 5f)), 4.4f * k, 0.84f * k, kind, false, 0);
                int n = big ? 4 : 3; float r0 = Random.Range(0f, 360f);
                for (int i = 0; i < n; i++)
                {
                    float at = Random.Range(2.5f, 3.5f) * k, L = Random.Range(1.4f, 2f) * k;
                    var rot = Quaternion.Euler(0, r0 + i * 360f / n + Random.Range(-12f, 12f), 0) * Quaternion.Euler(0, 0, -Random.Range(32f, 48f));
                    var b = WoodSegment.Create(t.trunk.transform, new Vector3(0, at, 0), rot, L, 0.34f * k, kind, true, 0);
                    LeafSlabs(b.transform, L + 0.15f, Random.Range(1.2f, 1.6f) * k, 3, kind, leafV + i);
                }
                LeafSlabs(t.trunk.transform, 4.6f * k, 1.9f * k, 3, kind, leafV);
            }
            else if (kind == WoodKind.Star)
            {
                // starbloom (v0.19): a tall, straight silver trunk and a wide crown of night-blue leaves, starred
                // with little glowing blossoms. There is only one, in Starfall Hollow.
                t.trunk = WoodSegment.Create(g.transform, Vector3.zero, Quaternion.identity, 6.8f, 0.95f, kind, false, 0);
                float r0 = Random.Range(0f, 360f);
                for (int i = 0; i < 5; i++)
                {
                    float at = Random.Range(4.2f, 5.8f), L = Random.Range(2.2f, 3f);
                    var rot = Quaternion.Euler(0, r0 + i * 72f + Random.Range(-10f, 10f), 0) * Quaternion.Euler(0, 0, -Random.Range(38f, 55f));
                    var b = WoodSegment.Create(t.trunk.transform, new Vector3(0, at, 0), rot, L, 0.36f, kind, true, 0);
                    Blossoms(LeafSlabs(b.transform, L + 0.2f, Random.Range(1.6f, 2.1f), 3, kind, leafV + i), 1.8f, 7);
                }
                Blossoms(LeafSlabs(t.trunk.transform, 7.1f, 2.6f, 3, kind, leafV), 2.6f, 10);
            }
            else if (kind == WoodKind.Birch)
            {
                t.trunk = WoodSegment.Create(g.transform, Vector3.zero, Quaternion.identity, 6.4f, 0.6f, kind, false, 0);
                LeafSlabs(t.trunk.transform, 6.8f, 1.9f, 3, kind, leafV);
                float r0 = Random.Range(0f, 360f);
                for (int i = 0; i < 2; i++)
                {
                    float at = Random.Range(3.6f, 5f), L = Random.Range(1.4f, 2f);
                    var rot = Quaternion.Euler(0, r0 + i * 180f, 0) * Quaternion.Euler(0, 0, -Random.Range(35f, 50f));
                    var b = WoodSegment.Create(t.trunk.transform, new Vector3(0, at, 0), rot, L, 0.28f, kind, true, 0);
                    LeafSlabs(b.transform, L + 0.2f, 1.3f, 2, kind, leafV);
                }
            }
            else
            {
                t.trunk = WoodSegment.Create(g.transform, Vector3.zero, Quaternion.identity, 6f, 0.82f, kind, false, 0);
                float[,] tiers = { { 4.4f, 1.9f }, { 3.5f, 2.9f }, { 2.6f, 3.9f }, { 1.6f, 4.9f }, { 0.8f, 5.7f } };
                for (int i = 0; i < 5; i++)
                {
                    var lg = new GameObject("Needles"); lg.AddComponent<Leaf>();
                    lg.transform.SetParent(t.trunk.transform, false);
                    lg.transform.localPosition = new Vector3(0, tiers[i, 1], 0);
                    Shapes.Box(lg.transform, new Vector3(tiers[i, 0], 0.55f, tiers[i, 0]), Woods.Leaf(kind, i), Vector3.zero,
                        new Vector3(Random.Range(-3f, 3f), i * 34f, Random.Range(-3f, 3f)), false);
                }
            }
            t.rest = t.trunk.transform.localRotation;
            return t;
        }

        // A tree standing exactly at pos (on a ledge or a column, not just on the ground).
        public static TreeRoot MakeAt(Transform parent, Vector3 pos, WoodKind kind)
        {
            var t = Make(parent, pos.x, pos.z, kind);
            t.transform.position = pos;
            return t;
        }

        static Transform LeafSlabs(Transform seg, float y, float sz, int n, WoodKind kind, int v)
        {
            var lg = new GameObject("Leaves"); lg.AddComponent<Leaf>();
            lg.transform.SetParent(seg, false);
            lg.transform.localPosition = new Vector3(0, y, 0);
            lg.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            for (int k = 0; k < n; k++)
            {
                var size = new Vector3(sz * Random.Range(1.1f, 1.5f), sz * 0.32f, sz * Random.Range(0.9f, 1.25f));
                var p = k == 0 ? Vector3.zero : new Vector3(Random.Range(-0.45f, 0.45f) * sz, Random.Range(-0.15f, 0.35f) * sz, Random.Range(-0.45f, 0.45f) * sz);
                Shapes.Box(lg.transform, size, Woods.Leaf(kind, v + k), p, new Vector3(Random.Range(-16f, 16f), Random.Range(0f, 180f), Random.Range(-16f, 16f)), false);
            }
            return lg.transform;
        }

        // the starbloom's blossoms: little glowing stars dotted over its leaves
        static void Blossoms(Transform leaves, float sz, int n)
        {
            var white = Shapes.Glow("#F4F7FF", 1.8f); var gold = Shapes.Glow("#FFF1B8", 1.8f);
            for (int i = 0; i < n; i++)
            {
                var p = new Vector3(Random.Range(-0.6f, 0.6f) * sz, Random.Range(0.1f, 0.3f) * sz, Random.Range(-0.55f, 0.55f) * sz);
                Shapes.Box(leaves, Vector3.one * Random.Range(0.16f, 0.24f), i % 3 == 0 ? gold : white, p, new Vector3(0, Random.Range(0f, 90f), 45f), false);
            }
        }

        public void Shake() { if (!felled) shake = 0.3f; }

        // Nearly cut through: the trunk groans and leans a few degrees away from the chopper.
        Quaternion lean = Quaternion.identity;
        Quaternion rest = Quaternion.identity;   // the trunk's own tilt (glowcap willows lean); shakes and creaks build on it
        public void Creak(Vector3 away)
        {
            var local = transform.InverseTransformDirection(away); local.y = 0;
            if (local.sqrMagnitude < 0.01f) local = Vector3.right;
            lean = Quaternion.AngleAxis(3f, Vector3.Cross(Vector3.up, local.normalized));
            shake = 0.45f;
            if (trunk != null) trunk.transform.localRotation = lean * rest;
        }

        public void Felled()
        {
            if (felled) return;
            felled = true;
            // the stump stays exactly where it is: the cut-off top is resting on it at this moment, and
            // snapping the stump straight (or wobbling it) pushed into the falling log
            shake = 0f;
            var gs = GameState.I;
            if (gs != null) gs.Count(Ledger.Felled);
            if (gs != null && odd != 0) Oddities.Felled(gs, this);
            if (gs != null && kind == WoodKind.Ember)
                gs.Toast("Emberwood drops no seeds. It only grows on Cinderpeak, and slowly");
            else if (gs != null && kind == WoodKind.Star)
                gs.Toast("Starbloom drops no seeds. It grows back in the hollow, in its own time");
            else if (gs != null)
            {
                int got = gs.AddSeed(kind, gs.Has("charm") ? 2 : 1);
                if (got > 0) gs.Toast("Picked up " + (got > 1 ? got + " " : "a ") + Woods.Name(kind).ToLowerInvariant() + " seed" + (got > 1 ? "s" : "") + " · Q plants");
                else gs.Toast(gs.Has("pouch") ? "Seed pouch is full" : "Your pockets hold 3 seeds. A seed pouch holds 20");
            }
            // wild trees come back slowly on their own; replanting by hand is faster and earns rep
            Invoke("Regrow", 90f);
        }

        public static bool Near(Vector3 p, float r)
        {
            foreach (var t in Object.FindObjectsByType<TreeRoot>(FindObjectsSortMode.None))
            {
                var a = t.transform.position; a.y = 0; var b = p; b.y = 0;
                if (Vector3.Distance(a, b) < r) return true;
            }
            return false;
        }

        // A felled stump within r metres, or null.
        public static TreeRoot StumpNear(Vector3 p, float r)
        {
            foreach (var t in Object.FindObjectsByType<TreeRoot>(FindObjectsSortMode.None))
            {
                if (!t.felled) continue;
                var a = t.transform.position; a.y = 0; var b = p; b.y = 0;
                if (Vector3.Distance(a, b) < r) return t;
            }
            return null;
        }

        public static TreeRoot Plant(Transform parent, Vector3 at, WoodKind kind, float grow, bool planted)
        {
            var t = Make(parent, at.x, at.z, kind);
            t.grow = grow; t.planted = planted;
            t.transform.localScale = Vector3.one * grow;
            return t;
        }

        public void ReplaceWithSapling(float g)
        {
            var p = transform.position;
            var t = MakeAt(transform.parent, p, kind);   // keep the height too: emberwood stands on ledges
            t.grow = g; t.planted = planted;
            t.transform.localScale = Vector3.one * g;
            Destroy(gameObject);
        }

        void Regrow()
        {
            var p = transform.position;
            var t = MakeAt(transform.parent, p, kind);
            t.grow = 0.15f; t.planted = planted;
            t.transform.localScale = Vector3.one * t.grow;
            Oddities.MaybeRegrowOdd(t);
            Destroy(gameObject);
        }

        void Update()
        {
            if (grow < 1f)
            {
                // about three minutes from seed to a tree worth felling; emberwood takes about seven, the starbloom
                // about twelve. Starfall's blessing (v0.19) makes the saplings you plant grow twice as fast.
                float rate = kind == WoodKind.Ember ? 0.002f : kind == WoodKind.Star ? 0.0012f : 0.0045f;
                if (planted && GameState.I != null && Hollow.Bloomed(GameState.I)) rate *= 2f;
                grow = Mathf.Min(1f, grow + Time.deltaTime * rate);
                transform.localScale = Vector3.one * grow;
            }
            if (shake > 0 && trunk != null && !felled)
            {
                shake -= Time.deltaTime;
                trunk.transform.localRotation = lean * rest * Quaternion.Euler(0, 0, Mathf.Sin(shake * 60f) * shake * 3.5f);
                if (shake <= 0) trunk.transform.localRotation = lean * rest;
            }
        }
    }
}
