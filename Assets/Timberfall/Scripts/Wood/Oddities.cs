using UnityEngine;

namespace Timberfall
{
    // Rare trees ("oddities") hidden around the valley, and the Woodbook stats that go with them.
    // A few wild trees are turned into oddities when the world is built, picked by a hash of their
    // position (so the forest layout and its random numbers stay exactly the same), and now and then a
    // regrowing tree comes back odd. Walk near one to log it in the Woodbook (J); fell and sell it for a
    // lot more than its plain cousins. One of my own additions: Extras > "Rare trees and Woodbook".
    public static class Oddities
    {
        public class Odd
        {
            public int id; public string key, name, icon, desc, hint; public WoodKind kind; public float mult; public int count, stash;
        }

        public static readonly Odd[] All =
        {
            new Odd { id = 1, key = "ghost", name = "Ghost birch", icon = "odd_ghost", kind = WoodKind.Birch, mult = 3f, count = 2,
                desc = "Bark as white as frost and leaves like pale silver. It glows faintly after dark. Marrow pays well for it, they say.",
                hint = "Something pale grows up past the ridge gate." },
            new Odd { id = 2, key = "gold", name = "Goldleaf apple", icon = "odd_gold", kind = WoodKind.Apple, mult = 6f, count = 1,
                desc = "Leaves of real gold, or near enough, and they sparkle. Nothing like plain applewood.",
                hint = "Folk say one apple tree in the meadow catches the light like a coin." },
            new Odd { id = 3, key = "twist", name = "Twistwood pine", icon = "odd_twist", kind = WoodKind.Pine, mult = 4f, count = 2,
                desc = "Its trunk spirals like a wrung-out cloth. Joiners love the grain.",
                hint = "Look for a pine that grew in a corkscrew." },
            new Odd { id = 4, key = "hollow", name = "Hollow apple", icon = "odd_hollow", kind = WoodKind.Apple, mult = 1f, count = 2, stash = 120,
                desc = "A squirrel has been saving up in here for years. Fell it and the stash is yours (120 coins and seeds).",
                hint = "Two little eyes watch from a hole in an apple trunk." },
            new Odd { id = 5, key = "lantern", name = "Lantern willow", icon = "odd_lantern", kind = WoodKind.Willow, mult = 2f, count = 2,
                desc = "Fireflies never leave it, and its curtains glow twice as bright.",
                hint = "In Mirelight Bog, one willow is never dark." },
        };

        public static Odd Get(int id) { foreach (var o in All) if (o.id == id) return o; return null; }
        public static float Mult(int id) { var o = Get(id); return o != null ? o.mult : 1f; }
        public static bool On { get { return Features.On("oddities"); } }

        static bool Habitat(Odd o, Vector3 p)
        {
            if (o.kind == WoodKind.Birch) return p.x < Terra.GATE - 3f;
            if (o.kind == WoodKind.Willow) return p.z < Terra.BOGZ - 6f;
            // meadow oddities stay out of sight of where you start, so they take a little looking for
            return p.x > Terra.GATE + 4f && p.z > Terra.BOGZ + 4f && new Vector2(p.x - Terra.PX, p.z - Terra.PZ).magnitude > 14f
                && new Vector2(p.x + 6f, p.z + 13f).magnitude > 24f;
        }

        static float Hash(Vector3 p)
        {
            float h = Mathf.Sin(p.x * 12.9898f + p.z * 78.233f) * 43758.5453f;
            return h - Mathf.Floor(h);
        }

        // Turn a few of the wild trees into oddities. Called once, after the forest is built.
        public static void Seed(Vector2 keepClear, float clearR)
        {
            if (!On) return;
            var trees = Object.FindObjectsByType<TreeRoot>(FindObjectsSortMode.None);
            System.Array.Sort(trees, (a, b) => Hash(a.transform.position).CompareTo(Hash(b.transform.position)));
            foreach (var o in All)
            {
                int placed = 0;
                foreach (var t in trees)
                {
                    if (placed >= o.count) break;
                    var p = t.transform.position;
                    if (t.odd != 0 || t.planted || t.kind != o.kind || !Habitat(o, p)) continue;
                    if (new Vector2(p.x - keepClear.x, p.z - keepClear.y).magnitude < clearR) continue;
                    Make(t, o.id);
                    placed++;
                }
            }
        }

        // A tree regrowing in the wild: once in a while it comes back as an oddity.
        public static void MaybeRegrowOdd(TreeRoot t)
        {
            if (!On || t.planted || Random.value > 0.04f) return;
            foreach (var o in All)
                if (o.kind == t.kind && Habitat(o, t.transform.position) && Random.value < 0.6f) { Make(t, o.id); return; }
        }

        // ---------- the look ----------
        public static void Make(TreeRoot t, int id)
        {
            var o = Get(id);
            if (o == null) return;
            t.odd = id;
            foreach (var s in t.GetComponentsInChildren<WoodSegment>()) { s.odd = id; s.Build(); }
            var leaves = LeafMats(id);
            if (leaves != null)
            {
                int i = 0;
                foreach (var l in t.GetComponentsInChildren<Leaf>())
                    foreach (var r in l.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = leaves[i++ % leaves.Length];
            }
            var trunk = t.trunk != null ? t.trunk.transform : t.transform;
            if (id == 3)
            {
                // twistwood: dark spiral bands up the trunk, and the needle tiers wound round further
                var band = Shapes.Mat("#4A2F1D");
                for (int k = 0; k < 7; k++)
                    Shapes.Box(trunk, new Vector3(t.trunk.W * 1.06f, 0.12f, t.trunk.W * 1.06f), band, new Vector3(0, 0.5f + k * 0.62f, 0), new Vector3(18f, k * 52f, 0), false).name = "Twist band";
                int n = 0;
                foreach (var l in t.GetComponentsInChildren<Leaf>()) { l.transform.localRotation = Quaternion.Euler(0, n * 47f, 0) * l.transform.localRotation; n++; }
            }
            else if (id == 4)
            {
                // a squirrel hole with two bright eyes, facing a random way
                var hole = new GameObject("Squirrel hole").transform; hole.SetParent(trunk, false);
                hole.localPosition = new Vector3(0, 1.15f, 0); hole.localRotation = Quaternion.Euler(0, Hash(t.transform.position + Vector3.one) * 360f, 0);
                float w = t.trunk != null ? t.trunk.W : 0.78f;
                Shapes.Box(hole, new Vector3(0.32f, 0.44f, 0.06f), Shapes.Mat("#2A1A0E"), new Vector3(0, 0, w / 2f + 0.005f));
                Shapes.Box(hole, new Vector3(0.06f, 0.06f, 0.04f), Shapes.Glow("#FFF6B0", 1.8f), new Vector3(-0.06f, 0.06f, w / 2f + 0.03f));
                Shapes.Box(hole, new Vector3(0.06f, 0.06f, 0.04f), Shapes.Glow("#FFF6B0", 1.8f), new Vector3(0.06f, 0.06f, w / 2f + 0.03f));
            }
            var mk = t.gameObject.GetComponent<OddityMarker>();
            if (mk == null) mk = t.gameObject.AddComponent<OddityMarker>();
            mk.Init(t, o);
        }

        static Material[] LeafMats(int id)
        {
            switch (id)
            {
                case 1: return new[] { Shapes.Glow("#EEF4F8", 0.35f), Shapes.Glow("#DCE8EE", 0.3f) };
                case 2: return new[] { Shapes.Glow("#F2C14E", 0.5f), Shapes.Glow("#E0A23B", 0.4f), Shapes.Glow("#FBD86A", 0.55f) };
                case 5: return new[] { Shapes.Glow("#8FF0DA", 2.4f), Shapes.Glow("#5FD9C0", 2f) };
                default: return null;
            }
        }

        // Bark and cut-face materials for oddity wood (null: use the normal one)
        public static Material Bark(int id)
        {
            switch (id)
            {
                case 1: return Shapes.Glow("#F6F7F2", 0.15f);
                case 2: return Shapes.Mat("#8A5A2B");
                case 3: return Shapes.Mat("#7A5230");
                default: return null;
            }
        }
        public static Material Ring(int id)
        {
            switch (id)
            {
                case 1: return Shapes.Mat("#FAFAF6");
                case 2: return Shapes.Glow("#F7D58A", 0.35f);
                case 3: return Shapes.Mat("#D9A86A");
                default: return null;
            }
        }

        // ---------- the Woodbook ----------
        // book[] slots: 0-3 pieces sold per wood, 4-7 best price per wood, 8+id oddities felled,
        // then two slots per newer wood: 16-17 emberwood sold and best (v0.18), 18-19 starbloom (v0.19),
        // 20-23 puffwood and frostpine (v0.21), 24-27 gloamjade and brinkgold (v0.24)
        public const int BookSize = 28;
        public static int SoldSlot(WoodKind k) { int i = (int)k; return i < 4 ? i : 16 + (i - 4) * 2; }
        public static int BestSlot(WoodKind k) { int i = (int)k; return i < 4 ? 4 + i : 17 + (i - 4) * 2; }

        public static void Found(GameState gs, Odd o)
        {
            if (gs.Has("odd_seen_" + o.key)) return;
            gs.flags.Add("odd_seen_" + o.key);
            gs.rep += 10;
            gs.Shout(o.name + "!");
            gs.Toast("Something odd about this tree... +10 rep. It's in your Woodbook (J)");
            Sfx.Play("bell");
            int seen = 0; foreach (var x in All) if (gs.Has("odd_seen_" + x.key)) seen++;
            if (seen == All.Length) { gs.rep += 50; gs.Toast("Every oddity found! +50 rep"); }
        }

        public static void Felled(GameState gs, TreeRoot t)
        {
            var o = Get(t.odd);
            if (o == null) return;
            gs.book[8 + o.id]++;
            if (o.stash > 0)
            {
                gs.coins += o.stash;
                gs.AddSeed(t.kind, 3);
                var at = t.transform.position + Vector3.up * 1.4f;
                for (int i = 0; i < 10; i++) FX.Coin(at, new Vector3(Random.Range(-2f, 2f), Random.Range(3f, 6f), Random.Range(-2f, 2f)), t.transform.position.y + 0.1f);
                Sfx.Play("coin");
                gs.Toast("A squirrel's stash! +" + o.stash + " coins and 3 seeds");
            }
        }

        public static void Sold(GameState gs, WoodPiece p, int pay)
        {
            var k = p.Kind;
            int a = SoldSlot(k), b = BestSlot(k);
            if ((int)k < 0 || b >= gs.book.Length) return;
            gs.book[a]++;
            if (pay > gs.book[b]) gs.book[b] = pay;
        }
    }
}
