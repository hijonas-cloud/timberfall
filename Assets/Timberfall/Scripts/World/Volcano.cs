using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // Cinderpeak (v0.18): a smoking volcano in the Cinder basin, east of the valley through Cinder Pass (Rank 3).
    // Emberwood, the most valuable wood in the game, grows only on its ledges and rim. The steep upper cone is
    // hot scree you slide straight off, so the only way up is the Cinder Stair: 33 basalt columns spiralling
    // round the cone, with three ledges to rest on (and fell trees from), a hop across a lava flow, and the rim.
    // Felled logs tumble down the scree to the foot of the cone, where you load them up, unless they roll into
    // the lava. Each ledge flag you reach drops a rope to the bottom of the stair, so a fall only costs you a
    // walk back to the rope. Three emberglass shards are hidden up there for the Emberglass axe, and Ashby the
    // badger keeps a forge at Cinder Camp where the road ends. Built after the forest and without touching the
    // world's random numbers, so the valley you know stays exactly as it was.
    public class Volcano : MonoBehaviour
    {
        public static Volcano I;

        // ---------- the layout, worked out from the cone's shape ----------
        public class Step
        {
            public int kind;              // 0 column, 1 column standing in lava, 2 ledge
            public float th, r, y, half;  // columns: angle (radians), radius, top height, half width
            public float th0, th1, rin, rout;   // ledges: the arc they span
            public float Mid { get { return (th0 + th1) * 0.5f; } }
            public float RMid { get { return (rin + rout) * 0.5f; } }
        }
        public class Stream
        {
            public float ang, r0, r1, w0, w1;   // a lava flow straight down the cone at angle ang (radians)
            public float Half(float r) { return Mathf.Lerp(w0, w1, Mathf.InverseLerp(r0, r1, r)); }
        }
        public const float PoolR = 3.2f;   // the lava pool at the foot of each flow

        static List<Step> path;
        static Stream[] streams;
        static float rimTh;
        public static List<Step> Path { get { if (path == null) Layout(); return path; } }
        public static Stream[] Streams { get { if (streams == null) Layout(); return streams; } }
        public static float RimTh { get { if (path == null) Layout(); return rimTh; } }
        public static List<Step> Ledges { get { var l = new List<Step>(); foreach (var s in Path) if (s.kind == 2) l.Add(s); return l; } }

        public static Vector3 Polar(float th, float r, float y) { return new Vector3(Terra.VX + Mathf.Cos(th) * r, y, Terra.VZ + Mathf.Sin(th) * r); }
        public static Vector3 OnCone(float th, float r) { var p = Polar(th, r, 0); p.y = Terra.H(p.x, p.z); return p; }
        static float Deg(float d) { return d * Mathf.Deg2Rad; }

        // The Cinder Stair, step by step: each column's top sits 0.3 m clear of the scree on its uphill side,
        // so the stair hugs the cone as it climbs. Rises stay under 0.85 m and gaps under 2.3 m (an easy jump
        // is 1.2 m up or 3.8 m across), getting a little longer and smaller the higher you go.
        static void Layout()
        {
            var spec = new List<float[]>();   // kind, rise, gap, half width (or ledge depth), ledge arc length
            spec.Add(new[] { 0f, 0.6f, 0f, 1.2f, 0f });
            for (int i = 0; i < 3; i++) spec.Add(new[] { 0f, 0.7f, 1.0f + 0.1f * i, 1.2f, 0f });
            for (int i = 0; i < 4; i++) spec.Add(new[] { 0f, 0.75f, 1.4f + 0.05f * i, 1.1f, 0f });
            spec.Add(new[] { 2f, 0.7f, 1.4f, 6f, 12f });
            for (int i = 0; i < 4; i++) spec.Add(new[] { 0f, 0.75f, 1.6f, 1.0f, 0f });
            for (int i = 0; i < 4; i++) spec.Add(new[] { 0f, 0.8f, 1.8f, 1.0f, 0f });
            spec.Add(new[] { 2f, 0.6f, 1.6f, 6f, 14f });
            for (int i = 0; i < 3; i++) spec.Add(new[] { 0f, 0.7f, 1.8f, 0.95f, 0f });
            for (int i = 0; i < 3; i++) spec.Add(new[] { 1f, 0f, 2.2f, 0.9f, 0f });
            for (int i = 0; i < 3; i++) spec.Add(new[] { 0f, 0.8f, 1.8f, 0.95f, 0f });
            spec.Add(new[] { 2f, 0.6f, 1.8f, 5.5f, 12f });
            for (int i = 0; i < 8; i++) spec.Add(new[] { 0f, 0.8f, 2.0f, 0.85f, 0f });
            spec.Add(new[] { 3f, 0.8f, 2.0f, 0f, 0f });

            path = new List<Step>();
            float th = Deg(178f), y = 20.5f, prevHalf = 0f, prevR = 27.3f;
            foreach (var sp in spec)
            {
                int kind = (int)sp[0];
                float yn = y + sp[1], gap = sp[2], a = sp[3];
                if (kind <= 1)
                {
                    float r = Terra.ConeRadiusAt(yn - 0.3f) + a;
                    th += (prevHalf + gap + a) / ((r + prevR) * 0.5f);
                    path.Add(new Step { kind = kind, th = th, r = r, y = yn, half = a });
                    prevHalf = a; prevR = r; y = yn;
                }
                else if (kind == 2)
                {
                    float rin = Terra.ConeRadiusAt(yn + 0.8f), rout = rin + a, rm = (rin + rout) * 0.5f;
                    th += (prevHalf + gap) / ((prevR + rm) * 0.5f);
                    float th0 = th;
                    th += sp[4] / rm;
                    path.Add(new Step { kind = 2, th0 = th0, th1 = th, rin = rin, rout = rout, y = yn, th = (th0 + th) * 0.5f, r = rm });
                    prevHalf = 0f; prevR = rm; y = yn;
                }
                else rimTh = th;   // the rim flag stands right where the last column meets the rim
            }
            // the flow you hop across comes over the rim right where the stair's three lava columns stand
            float aTh = 0f; int lava = 0;
            foreach (var s in path) if (s.kind == 1 && lava++ == 1) aTh = s.th;
            streams = new[]
            {
                new Stream { ang = aTh, r0 = 7f, r1 = 63f, w0 = 1.1f, w1 = 1.9f },
                new Stream { ang = Deg(112f), r0 = 34f, r1 = 63f, w0 = 1.0f, w1 = 1.8f },
                new Stream { ang = Deg(300f), r0 = 34f, r1 = 63f, w0 = 1.0f, w1 = 1.8f },
            };
        }

        // How much lava is at (x, z): 1 inside a flow, a pool or the crater lake, 0.5 on a flow's crusted edge, else 0.
        public static float LavaAt(float x, float z)
        {
            float dx = x - Terra.VX, dz = z - Terra.VZ;
            if (dx * dx + dz * dz > 72f * 72f) return 0f;
            if (dx * dx + dz * dz < Terra.R_LAKE * Terra.R_LAKE) return 1f;
            float best = 0f;
            foreach (var s in Streams)
            {
                float ca = Mathf.Cos(s.ang), sa = Mathf.Sin(s.ang);
                float along = dx * ca + dz * sa, across = Mathf.Abs(-dx * sa + dz * ca);
                if (along >= s.r0 && along <= s.r1)
                {
                    float hw = s.Half(along);
                    if (across < hw) return 1f;
                    if (across < hw + 0.5f) best = 0.5f;
                }
                float px = dx - (s.r1 + 1.5f) * ca, pz = dz - (s.r1 + 1.5f) * sa, dp = Mathf.Sqrt(px * px + pz * pz);
                if (dp < PoolR) return 1f;
                if (dp < PoolR + 0.5f) best = 0.5f;
            }
            return best;
        }

        // Is p (feet, or a log's middle) down in the lava, within 'above' metres of its surface?
        public static bool InLava(Vector3 p, float above)
        {
            if (p.x < 140f) return false;
            return LavaAt(p.x, p.z) >= 1f && p.y < Terra.H(p.x, p.z) + above;
        }

        // On the cone itself: too hot for a dog's paws.
        public static bool OnCone(Vector3 p) { return p.x > 145f && Terra.VolcanoR(p.x, p.z) < Terra.R_FOOT + 3f; }

        // ---------- places ----------
        public static Vector3 CampSpawn { get { return Terra.At(Terra.CampX - 3f, Terra.CampZ + 1f) + Vector3.up * 0.3f; } }
        public static Vector3 DogSpot { get { return Terra.At(Terra.CampX - 3.5f, Terra.CampZ + 4f); } }
        static Vector3 HutAt { get { return Terra.At(Terra.CampX - 6f, Terra.CampZ + 10f); } }
        const float HutYaw = 8f;
        public static Vector3 AshbyAt { get { return HutAt + Quaternion.Euler(0, HutYaw, 0) * new Vector3(-1.9f, 0, -3.6f); } }
        public static Vector3 RopeAt { get { return OnCone(Deg(173.5f), 29.6f); } }
        public static Vector3 StairFoot { get { return OnCone(Deg(176f), 33f); } }
        public static Vector3 RimAt { get { return Polar(RimTh, 9.6f, Terra.H_RIM); } }

        // the four flags: one near the start of each ledge, and one where the stair meets the rim
        public static Vector3 FlagAt(int i)
        {
            var l = Ledges;
            if (i < l.Count) { var s = l[i]; return Polar(s.th0 + 1.6f / s.RMid, s.rin + 1.4f, s.y); }
            return Polar(RimTh, 9.2f, Terra.H_RIM);
        }
        // where the rope from the stair foot drops you: just past the flag
        static Vector3 StandAt(int i)
        {
            var l = Ledges;
            if (i < l.Count) { var s = l[i]; return Polar(s.th0 + 2.6f / s.RMid, s.rin + 1.6f, s.y + 0.15f); }
            return Polar(RimTh - 2.2f / 9.6f, 9.6f, Terra.H_RIM + 0.15f);
        }
        public static readonly string[] FlagNames = { "Ledge 1", "Ledge 2", "Ledge 3", "the rim" };

        // the three emberglass shards: on the far side of the rim, on a pillar off Ledge 3, and in a lava flow
        public static Vector3 ShardAt(int i)
        {
            var l = Ledges;
            if (i == 0) return Polar(RimTh + Mathf.PI, 9.6f, Terra.H_RIM + 0.9f);
            if (i == 1) { var s = l[2]; return Polar(Mathf.Lerp(s.th0, s.th1, 0.36f), s.rout + 2.5f, s.y - 0.4f + 0.9f); }
            var b = Streams[1]; var p = Polar(b.ang, 52f, 0); p.y = Terra.H(p.x, p.z) + 1.0f + 0.9f; return p;
        }

        // ---------- building it ----------
        static Material basaltA, basaltB, cap, capHot, crust, lavaMat, ash;
        Transform[] flagT = new Transform[4];
        Transform[] shardT = new Transform[3];
        readonly List<Vector3> emberTrees = new List<Vector3>();
        Color lavaBase;

        public static void Build(Transform root)
        {
            var g = new GameObject("Cinderpeak");
            g.transform.SetParent(root, false);
            var v = g.AddComponent<Volcano>();
            I = v;
            basaltA = Shapes.Mat("#2F2A28"); basaltB = Shapes.Mat("#3A3431");
            cap = Shapes.Mat("#9A8A7C"); capHot = Shapes.Mat("#B98466"); crust = Shapes.Mat("#2A211E"); ash = Shapes.Mat("#6E635B");
            lavaMat = Shapes.Glow("#FF6A1F", 1.7f);
            v.lavaBase = Shapes.Hex("#FF6A1F");

            Terra.BuildEast(root);
            Pass(root);
            Camp(g.transform);
            Lava(g.transform);
            Stair(g.transform, v);
            v.Trees(g.transform);
            v.Shards(g.transform);
            Scatter(g.transform);
            Plume(g.transform);
        }

        // Cinder Pass: a fence across the valley's east end, with a charcoal-and-orange barrier on the road.
        static void Pass(Transform root)
        {
            var p = new GameObject("Cinder Pass gate").transform; p.SetParent(root, false);
            var post = Shapes.Mat("#4A3A30");
            float gx = Terra.PASS, rz = Terra.RZ(gx);
            for (float z = -95f; z <= 95f; z += 3f)
            {
                if (Mathf.Abs(z - rz) < 3.5f) continue;
                Shapes.Box(p, new Vector3(0.25f, 1.4f, 0.25f), post, Terra.At(gx, z) + Vector3.up * 0.7f);
                Shapes.Box(p, new Vector3(0.1f, 0.12f, 3f), post, Terra.At(gx, z + 1.5f) + Vector3.up * 1.1f);
            }
            var arm = new GameObject("Cinder barrier").transform; arm.SetParent(p, false);
            arm.position = Terra.At(gx, rz - 3.2f) + Vector3.up * 1.1f;
            for (int k = 0; k < 6; k++)
                Shapes.Box(arm, new Vector3(0.18f, 0.18f, 1f), Shapes.Mat(k % 2 == 0 ? "#E0702A" : "#2B2523"), new Vector3(0, 0, 0.5f + k));
            arm.gameObject.AddComponent<GateArm>().cinder = true;
            Shapes.Post(p, "CINDER PASS\nCinderpeak beyond · Rank 3", Terra.At(gx - 2f, rz - 5f), 90f, 3.4f);
        }

        // Cinder Camp, where the road ends: Ashby's forge hut, the anvil, a fire pit and signposts.
        static void Camp(Transform parent)
        {
            var c = new GameObject("Cinder Camp").transform; c.SetParent(parent, false);
            var hut = new GameObject("Ashby's forge").transform; hut.SetParent(c, false);
            hut.position = HutAt; hut.eulerAngles = new Vector3(0, HutYaw, 0);
            var stone = Shapes.Mat("#6B635C");
            Shapes.Box(hut, new Vector3(5.2f, 3f, 4.4f), stone, new Vector3(0, 1.5f, 0), Vector3.zero, true);
            WorldBuilder.Roof(hut, 5.2f, 4.4f, 3f, Shapes.Mat("#3A3230"));
            Shapes.Box(hut, new Vector3(1.6f, 2.2f, 0.1f), Shapes.Mat("#2A211E"), new Vector3(-1.2f, 1.1f, -2.22f));
            Shapes.Box(hut, new Vector3(0.9f, 4.6f, 0.9f), Shapes.Mat("#544C46"), new Vector3(1.8f, 2.9f, 1.2f), Vector3.zero, true);
            Shapes.Sign(hut, "ASHBY'S FORGE", new Vector3(0.6f, 2.55f, -2.27f), 0, 3.2f, 0.7f);
            // the forge: a stone hearth of glowing coals, and the anvil
            Shapes.Box(hut, new Vector3(1.6f, 0.9f, 1.2f), Shapes.Mat("#544C46"), new Vector3(1.4f, 0.45f, -3f), Vector3.zero, true);
            Shapes.Box(hut, new Vector3(1.3f, 0.12f, 0.9f), Shapes.Glow("#FF7A2E", 1.8f), new Vector3(1.4f, 0.93f, -3f));
            Shapes.Box(hut, new Vector3(0.5f, 0.55f, 0.4f), Shapes.Mat("#3A3A3E", 0.5f, 0.4f), new Vector3(-0.6f, 0.28f, -3.4f), Vector3.zero, true);
            Shapes.Box(hut, new Vector3(0.95f, 0.22f, 0.42f), Shapes.Mat("#4A4A50", 0.6f, 0.5f), new Vector3(-0.6f, 0.66f, -3.4f));
            var ashby = Badger(hut);
            ashby.localPosition = new Vector3(-1.9f, 0, -3.6f); ashby.localEulerAngles = new Vector3(0, 160f, 0);
            // a fire pit with logs round it, where you come to if the lava gets you
            var pit = Terra.At(Terra.CampX + 1.5f, Terra.CampZ + 5.5f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Shapes.Box(c, new Vector3(0.5f, 0.35f, 0.5f), Shapes.Mat("#5E5650"), pit + new Vector3(Mathf.Cos(a), 0.15f, Mathf.Sin(a)) * 1f, new Vector3(0, i * 30f, 0), false);
            }
            Shapes.Box(c, new Vector3(0.9f, 0.15f, 0.9f), Shapes.Glow("#FF8A3D", 1.6f), pit + Vector3.up * 0.1f, new Vector3(0, 45f, 0), false);
            for (int i = 0; i < 3; i++)
                Shapes.Box(c, new Vector3(2.2f, 0.45f, 0.45f), Shapes.Mat("#6B4A2E"), pit + new Vector3(Mathf.Cos(i * 2.1f + 0.4f), 0, Mathf.Sin(i * 2.1f + 0.4f)) * 3f + Vector3.up * 0.22f, new Vector3(0, -(i * 2.1f + 0.4f) * Mathf.Rad2Deg + 90f, 0), true);
            Shapes.Post(c, "CINDER CAMP\nAshby's forge", Terra.At(Terra.CampX - 12f, Terra.RZ(Terra.CampX - 12f) - 4f), 0, 3f);
            Shapes.Post(c, "CINDERPEAK >>\nthe Cinder Stair, up the slope", Terra.At(Terra.CampX + 11f, Terra.CampZ - 2f), 270f, 3.8f);
        }

        static Transform Badger(Transform parent)
        {
            var b = new GameObject("Ashby").transform; b.SetParent(parent, false);
            Material grey = Shapes.Mat("#7E7F84"), white = Shapes.Mat("#F2EFE8"), black = Shapes.Mat("#1F1E22"), apron = Shapes.Mat("#6B4A2E");
            Shapes.Box(b, new Vector3(0.95f, 1f, 0.7f), grey, new Vector3(0, 0.95f, 0));
            Shapes.Box(b, new Vector3(0.7f, 0.85f, 0.08f), apron, new Vector3(0, 0.85f, 0.37f));
            Shapes.Box(b, new Vector3(0.8f, 0.62f, 0.66f), grey, new Vector3(0, 1.78f, 0));
            Shapes.Box(b, new Vector3(0.2f, 0.64f, 0.68f), white, new Vector3(0, 1.79f, 0.01f));
            Shapes.Box(b, new Vector3(0.18f, 0.2f, 0.69f), black, new Vector3(-0.22f, 1.8f, 0.01f));
            Shapes.Box(b, new Vector3(0.18f, 0.2f, 0.69f), black, new Vector3(0.22f, 1.8f, 0.01f));
            Shapes.Box(b, new Vector3(0.28f, 0.22f, 0.3f), white, new Vector3(0, 1.66f, 0.45f));
            Shapes.Box(b, new Vector3(0.1f, 0.08f, 0.06f), black, new Vector3(0, 1.72f, 0.61f));
            Shapes.Box(b, new Vector3(0.08f, 0.08f, 0.04f), Shapes.Mat("#FFF8EC"), new Vector3(-0.2f, 1.86f, 0.35f));
            Shapes.Box(b, new Vector3(0.08f, 0.08f, 0.04f), Shapes.Mat("#FFF8EC"), new Vector3(0.2f, 1.86f, 0.35f));
            Shapes.Box(b, new Vector3(0.16f, 0.14f, 0.1f), grey, new Vector3(-0.3f, 2.12f, 0));
            Shapes.Box(b, new Vector3(0.16f, 0.14f, 0.1f), grey, new Vector3(0.3f, 2.12f, 0));
            Shapes.Box(b, new Vector3(0.28f, 0.5f, 0.3f), black, new Vector3(-0.24f, 0.25f, 0));
            Shapes.Box(b, new Vector3(0.28f, 0.5f, 0.3f), black, new Vector3(0.24f, 0.25f, 0));
            // a smith's hammer in one paw
            Shapes.Box(b, new Vector3(0.22f, 0.6f, 0.22f), grey, new Vector3(0.58f, 1.05f, 0.1f), new Vector3(-20f, 0, 0), false);
            Shapes.Box(b, new Vector3(0.07f, 0.55f, 0.07f), Shapes.Mat("#8C6239"), new Vector3(0.6f, 0.95f, 0.38f), new Vector3(70f, 0, 0), false);
            Shapes.Box(b, new Vector3(0.22f, 0.16f, 0.14f), Shapes.Mat("#4A4A50", 0.6f, 0.5f), new Vector3(0.6f, 0.86f, 0.64f));
            b.gameObject.AddComponent<Bobber>();
            return b;
        }

        // The lava: the crater lake, three glowing flows down the cone with crusted edges, and a pool at the foot of each.
        static void Lava(Transform parent)
        {
            var l = new GameObject("Lava").transform; l.SetParent(parent, false);
            var lake = Polar(0, 0, Terra.H_LAKE + 0.08f);
            for (int i = 0; i < 4; i++) Shapes.Box(l, new Vector3(9.6f, 0.2f, 9.6f), lavaMat, lake, new Vector3(0, i * 22.5f, 0), false);
            foreach (var s in Streams)
            {
                for (float r = s.r0; r < s.r1; r += 2f)
                {
                    float r2 = Mathf.Min(s.r1, r + 2f);
                    var a = OnCone(s.ang, r) + Vector3.up * 0.06f; var b = OnCone(s.ang, r2) + Vector3.up * 0.06f;
                    var d = b - a;
                    if (d.sqrMagnitude < 0.01f) continue;
                    float w = s.Half((r + r2) * 0.5f) * 2f;
                    var rot = Quaternion.LookRotation(d.normalized, Vector3.up);
                    var mid = (a + b) * 0.5f;
                    var seg = Shapes.Box(l, new Vector3(w, 0.18f, d.magnitude + 0.25f), lavaMat, mid);
                    seg.transform.rotation = rot;
                    foreach (float side in new[] { -1f, 1f })
                    {
                        var e = Shapes.Box(l, new Vector3(0.4f, 0.3f, d.magnitude + 0.25f), crust, mid + rot * new Vector3(side * (w * 0.5f + 0.1f), 0.04f, 0));
                        e.transform.rotation = rot;
                    }
                }
                var pc = OnCone(s.ang, s.r1 + 1.5f) + Vector3.up * 0.06f;
                for (int i = 0; i < 3; i++) Shapes.Box(l, new Vector3(PoolR * 1.8f, 0.16f, PoolR * 1.8f), lavaMat, pc, new Vector3(0, i * 30f, 0), false);
                // where a flank flow starts: a glowing split in the slope with a ring of black rock
                if (s.r0 > 20f)
                {
                    var vent = OnCone(s.ang, s.r0);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = s.ang + (i - 2) * 0.09f;
                        var rp = OnCone(a, s.r0 - 1.2f + Mathf.Abs(i - 2) * 0.5f);
                        Shapes.Box(l, new Vector3(1.1f, 0.9f, 1.1f), crust, rp + Vector3.up * 0.3f, new Vector3(10f * i, i * 40f, 8f), true);
                    }
                    Shapes.Box(l, new Vector3(1.4f, 0.25f, 1.4f), lavaMat, vent + Vector3.up * 0.1f, new Vector3(0, s.ang * Mathf.Rad2Deg, 0), false);
                }
            }
        }

        // The Cinder Stair: columns, ledges, flags and the rope post at the bottom.
        static void Stair(Transform parent, Volcano v)
        {
            var st = new GameObject("Cinder Stair").transform; st.SetParent(parent, false);
            int n = 0;
            foreach (var s in Path)
            {
                if (s.kind <= 1) Column(st, s.th, s.r, s.y, s.half, s.kind == 1 ? capHot : cap, n++);
                else Ledge(st, s);
            }
            // the outcrop pillar off Ledge 3 that holds a shard
            var l3 = Ledges[2];
            Column(st, Mathf.Lerp(l3.th0, l3.th1, 0.36f), l3.rout + 2.5f, l3.y - 0.4f, 0.6f, capHot, 1);
            // the lone pillar in the north-west lava flow that holds another
            var b = Streams[1];
            var pb = OnCone(b.ang, 52f);
            Column(st, b.ang, 52f, pb.y + 1.0f, 0.6f, capHot, 0);
            // flags
            for (int i = 0; i < 4; i++)
            {
                var f = new GameObject("Flag: " + FlagNames[i]).transform; f.SetParent(st, false);
                f.position = FlagAt(i);
                Shapes.Box(f, new Vector3(0.1f, 2.6f, 0.1f), Shapes.Mat("#5A3A24"), new Vector3(0, 1.3f, 0));
                var cloth = new GameObject("Cloth").transform; cloth.SetParent(f, false); cloth.localPosition = new Vector3(0, 2.25f, 0);
                Shapes.Box(cloth, new Vector3(0.05f, 0.55f, 0.95f), Shapes.Mat("#E0702A"), new Vector3(0, 0, 0.5f));
                Shapes.Box(cloth, new Vector3(0.06f, 0.12f, 0.95f), Shapes.Mat("#FFF8EC"), new Vector3(0, 0, 0.5f));
                cloth.gameObject.AddComponent<Windsock>();
                v.flagT[i] = cloth;
            }
            // the rope post at the stair foot
            var rp = RopeAt;
            var post = new GameObject("Rope post").transform; post.SetParent(st, false); post.position = rp;
            post.eulerAngles = new Vector3(0, -173.5f + 90f, 0);
            Shapes.Box(post, new Vector3(0.32f, 2.8f, 0.32f), Shapes.Mat("#6B4A2E"), new Vector3(0, 1.2f, 0), Vector3.zero, true);
            for (int i = 0; i < 5; i++) Shapes.Box(post, new Vector3(0.44f, 0.09f, 0.44f), Shapes.Mat("#C9A66B"), new Vector3(0, 0.9f + i * 0.11f, 0), new Vector3(0, i * 18f, 0), false);
            Shapes.Post(st, "CINDER STAIR\nE at the rope post: climb to\nthe highest ledge you've reached", StairFoot, 90f + 4f, 4.4f);
        }

        static void Column(Transform parent, float th, float r, float top, float half, Material capMat, int n)
        {
            float low = Terra.ConeR(r + half * 1.45f);
            float h = top - low + 1.4f;
            var c = Polar(th, r, top - h * 0.5f);
            float yaw = Mathf.Atan2(Mathf.Cos(th), Mathf.Sin(th)) * Mathf.Rad2Deg;
            Shapes.Box(parent, new Vector3(half * 2f, h, half * 2f), n % 2 == 0 ? basaltA : basaltB, c, new Vector3(0, yaw, 0), true).name = "Basalt column";
            Shapes.Box(parent, new Vector3(half * 2f + 0.06f, 0.14f, half * 2f + 0.06f), capMat, Polar(th, r, top - 0.06f), new Vector3(0, yaw, 0), false);
        }

        static void Ledge(Transform parent, Step s)
        {
            float arc = s.th1 - s.th0;
            int n = Mathf.Max(3, Mathf.CeilToInt(arc * s.rout / 3.6f));
            float depth = s.rout - s.rin;
            float h = s.y - Terra.ConeR(s.rout + 0.8f) + 1.6f;
            for (int k = 0; k < n; k++)
            {
                float th = s.th0 + arc * (k + 0.5f) / n;
                float w = arc / n * s.rout + 0.35f;
                float yaw = Mathf.Atan2(Mathf.Cos(th), Mathf.Sin(th)) * Mathf.Rad2Deg;
                Shapes.Box(parent, new Vector3(w, h, depth), k % 2 == 0 ? basaltA : basaltB, Polar(th, s.RMid, s.y - h * 0.5f), new Vector3(0, yaw, 0), true).name = "Ledge";
                Shapes.Box(parent, new Vector3(w + 0.04f, 0.12f, depth + 0.04f), ash, Polar(th, s.RMid, s.y - 0.05f), new Vector3(0, yaw, 0), false);
            }
        }

        // Emberwood: two on Ledge 1, three on Ledges 2 and 3, and two big heartfire trees on the rim.
        void Trees(Transform parent)
        {
            var t = new GameObject("Emberwood").transform; t.SetParent(parent, false);
            var l = Ledges;
            var at = new List<Vector3>();
            at.Add(Polar(Mathf.Lerp(l[0].th0, l[0].th1, 0.35f), l[0].rout - 2f, l[0].y - 0.1f));
            at.Add(Polar(Mathf.Lerp(l[0].th0, l[0].th1, 0.72f), l[0].rout - 2f, l[0].y - 0.1f));
            foreach (int i in new[] { 1, 2 })
                foreach (float k in new[] { 0.22f, 0.5f, 0.78f })
                    at.Add(Polar(Mathf.Lerp(l[i].th0, l[i].th1, k), l[i].rout - 2f, l[i].y - 0.1f));
            at.Add(Polar(Deg(5f), 9.6f, Terra.H_RIM - 0.1f));
            at.Add(Polar(Deg(150f), 9.6f, Terra.H_RIM - 0.1f));
            foreach (var p in at) { TreeRoot.MakeAt(t, p, WoodKind.Ember); emberTrees.Add(p); }
        }

        void Shards(Transform parent)
        {
            var glow = Shapes.Glow("#FF5A2A", 2.2f); var glow2 = Shapes.Glow("#FFB86B", 2f);
            for (int i = 0; i < 3; i++)
            {
                var s = new GameObject("Emberglass shard " + (i + 1)).transform; s.SetParent(parent, false);
                s.position = ShardAt(i);
                Shapes.Box(s, new Vector3(0.22f, 0.7f, 0.22f), glow, Vector3.zero, new Vector3(0, 0, 8f), false);
                Shapes.Box(s, new Vector3(0.16f, 0.45f, 0.16f), glow2, new Vector3(0.16f, -0.1f, 0.05f), new Vector3(0, 30f, -28f), false);
                Shapes.Box(s, new Vector3(0.14f, 0.38f, 0.14f), glow, new Vector3(-0.15f, -0.12f, -0.04f), new Vector3(0, 60f, 30f), false);
                s.gameObject.AddComponent<Spinner>().speed = new Vector3(0, 70f, 0);
                shardT[i] = s;
            }
        }

        static float Hash(float a, float b) { float v = Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.5453f; return v - Mathf.Floor(v); }

        // Boulders and burnt-out snags across the basin, kept off the road, the camp and the cone.
        static void Scatter(Transform parent)
        {
            var s = new GameObject("Basin rocks").transform; s.SetParent(parent, false);
            var rock = new[] { Shapes.Mat("#4A4440"), Shapes.Mat("#5C5450"), Shapes.Mat("#3B3532") };
            var snag = Shapes.Mat("#2B2523");
            int made = 0;
            for (int k = 0; k < 400 && made < 46; k++)
            {
                float x = 124f + Hash(k, 1.3f) * 150f, z = -100f + Hash(k, 7.1f) * 200f;
                if (x < Terra.RoadEnd + 14f && Mathf.Abs(z - Terra.RZ(x)) < 9f) continue;
                if (new Vector2(x - Terra.CampX, z - Terra.CampZ).magnitude < Terra.CampR + 4f) continue;
                if (Terra.VolcanoR(x, z) < Terra.R_FOOT + 4f || LavaAt(x, z) > 0f) continue;
                var p = Terra.At(x, z);
                if (made % 3 == 2)
                {
                    float h = 2.2f + Hash(k, 3f) * 2.6f;
                    Shapes.Box(s, new Vector3(0.45f, h, 0.45f), snag, p + Vector3.up * (h * 0.5f - 0.2f), new Vector3(Hash(k, 4f) * 14f - 7f, Hash(k, 5f) * 90f, Hash(k, 6f) * 14f - 7f), true);
                    Shapes.Box(s, new Vector3(0.22f, 1.2f, 0.22f), snag, p + Vector3.up * (h * 0.7f), new Vector3(0, Hash(k, 8f) * 360f, 50f), false);
                }
                else
                {
                    float sz = 0.9f + Hash(k, 2f) * 1.9f;
                    Shapes.Box(s, new Vector3(sz, sz * 0.7f, sz * 1.15f), rock[made % 3], p + Vector3.up * sz * 0.2f, new Vector3(Hash(k, 9f) * 30f - 15f, Hash(k, 10f) * 90f, Hash(k, 11f) * 30f - 15f), true);
                }
                made++;
            }
        }

        // A slow column of smoke over the crater, chunky like the clouds, that you can see from the pass.
        static void Plume(Transform parent)
        {
            var p = new GameObject("Plume").transform; p.SetParent(parent, false);
            p.position = Polar(0, 0, Terra.H_RIM + 6f);
            var dark = new[] { Shapes.Mat("#5A5250"), Shapes.Mat("#6E6663"), Shapes.Mat("#857C78") };
            for (int i = 0; i < 7; i++)
                Shapes.Box(p, Vector3.one * (5f + i * 1.6f), dark[i % 3], new Vector3(Mathf.Sin(i * 1.7f) * (1f + i * 0.9f), i * 5.5f, Mathf.Cos(i * 1.3f) * (1f + i * 0.7f)), new Vector3(45f, i * 23f, 45f), false);
            p.gameObject.AddComponent<Spinner>().speed = new Vector3(0, 4f, 0);
        }

        // ---------- while you play ----------
        float fxT, emberT, checkT, hintT, screeTipT;
        int hint;

        void Awake() { I = this; }

        static float Sm(float d, float a, float w) { float t = Mathf.Clamp01((d - a) / w); return t * t * (3f - 2f * t); }

        void Update()
        {
            var p = Player.I;
            var gs = GameState.I;
            if (p == null || gs == null) return;
            var pp = p.transform.position;
            // the haze thins as you head east, so Cinderpeak looms up as you come through the pass
            float k = Sm(pp.x, 40f, 80f);
            RenderSettings.fogEndDistance = Mathf.Lerp(170f, 300f, k);
            RenderSettings.fogStartDistance = Mathf.Lerp(40f, 70f, k);
            // the lava breathes
            if (lavaMat != null && lavaMat.HasProperty("_EmissionColor"))
                lavaMat.SetColor("_EmissionColor", lavaBase * (1.55f + 0.3f * Mathf.Sin(Time.time * 1.3f)));
            if (!Hud.Started) return;
            float dist = new Vector2(pp.x - Terra.VX, pp.z - Terra.VZ).magnitude;
            Effects(dist);

            checkT -= Time.deltaTime;
            if (checkT > 0) return;
            checkT = 0.2f;
            if (pp.x > Terra.EastX + 1f && !gs.Has("seen_cinder"))
            {
                gs.flags.Add("seen_cinder");
                gs.Shout("Cinderpeak!");
                gs.Toast("The Cinder basin. Ashby's camp is where the road ends. It's on your map (M)");
                Sfx.Play("bell");
            }
            if (!gs.Has("seen_ember"))
                foreach (var t in emberTrees)
                    if (Vector3.Distance(t, pp) < 30f) { gs.flags.Add("seen_ember"); gs.Toast("Emberwood! Worth 8 times plain wood. It's in your Woodbook (J)"); Sfx.Play("bell"); break; }
            for (int i = 0; i < 4; i++)
            {
                var f = FlagAt(i);
                if (gs.Has("cflag_" + (i + 1)) || Mathf.Abs(pp.y - f.y) > 2.5f || new Vector2(pp.x - f.x, pp.z - f.z).magnitude > 2.8f) continue;
                gs.flags.Add("cflag_" + (i + 1));
                gs.Shout(i < 3 ? "Ledge " + (i + 1) + "!" : "The rim!");
                gs.Toast("A rope drops from here to the rope post at the bottom of the stair. E there brings you back up");
                gs.rep += 5 + i * 5;
                Sfx.Play("bell");
                FX.Puff(f + Vector3.up * 2.4f, "#FFD6A0");
            }
            for (int i = 0; i < 3; i++)
            {
                bool have = gs.Has("shard_" + (i + 1));
                if (shardT[i] != null && shardT[i].gameObject.activeSelf == have) shardT[i].gameObject.SetActive(!have);
                if (have || Vector3.Distance(pp + Vector3.up * 0.9f, ShardAt(i)) > 1.5f) continue;
                gs.flags.Add("shard_" + (i + 1));
                int n = gs.Shards;
                gs.Shout("Emberglass!");
                gs.Toast(n < 3 ? "Emberglass shard " + n + " of 3. Ashby can forge an axe from three" : "All three emberglass shards! Fennick can order your Emberglass axe (Rank 4)");
                gs.rep += 15;
                Sfx.Play("buy");
                for (int j = 0; j < 8; j++) FX.Ember(ShardAt(i));
            }
        }

        void Effects(float dist)
        {
            if (dist > 230f) return;
            fxT -= Time.deltaTime; emberT -= Time.deltaTime;
            if (fxT <= 0f)
            {
                fxT = 0.35f;
                var at = Polar(Mathf.Sin(Time.time * 3.1f) * 3f, Mathf.Abs(Mathf.Sin(Time.time * 1.7f)) * 3.5f, Terra.H_LAKE + 1f);
                FX.Smoke(at, 2.2f, Time.time % 2f < 1f ? "#5A5250" : "#6E6663");
            }
            if (emberT <= 0f && dist < 160f)
            {
                emberT = 0.09f;
                float u = Mathf.Repeat(Time.time * 7.31f, 1f);
                Vector3 at;
                if (u < 0.4f) at = Polar(u * 40f, Mathf.Repeat(u * 31f, 1f) * Terra.R_LAKE, Terra.H_LAKE + 0.3f);
                else
                {
                    var s = Streams[(int)(u * 30f) % Streams.Length];
                    at = OnCone(s.ang, Mathf.Lerp(s.r0, s.r1, Mathf.Repeat(u * 17.3f, 1f))) + Vector3.up * 0.3f;
                }
                FX.Ember(at);
            }
        }

        // ---------- things the player does here ----------
        // E near the rope post or Ashby. Returns true if it handled the press.
        public bool TryUse(Player p)
        {
            var gs = GameState.I;
            var pp = p.transform.position;
            if (Flat(pp, RopeAt) < 3f)
            {
                int best = -1;
                for (int i = 0; i < 4; i++) if (gs.Has("cflag_" + (i + 1))) best = i;
                if (best < 0) { gs.Toast("No ropes yet. Climb the columns: each ledge flag you reach drops a rope to here"); Sfx.Play("clunk", 0.4f); return true; }
                p.Drop();
                var to = StandAt(best);
                p.SetPose(to, Mathf.Atan2(Terra.VX - to.x, Terra.VZ - to.z) * Mathf.Rad2Deg + 90f);
                gs.Toast("Up the rope to " + FlagNames[best]);
                Sfx.Play("whoosh");
                return true;
            }
            if (Flat(pp, AshbyAt) < 3.4f) { Talk(gs); return true; }
            return false;
        }

        public bool Prompt(Player p, out string tip, out string info)
        {
            tip = info = "";
            var gs = GameState.I;
            var pp = p.transform.position;
            if (Flat(pp, RopeAt) < 3f)
            {
                int best = -1;
                for (int i = 0; i < 4; i++) if (gs.Has("cflag_" + (i + 1))) best = i;
                tip = best >= 0 ? "Press E to climb the rope to " + FlagNames[best] : "Press E at the rope post";
                info = "The Cinder Stair · ropes reached " + (best + 1) + " of 4";
                return true;
            }
            if (Flat(pp, AshbyAt) < 3.4f) { tip = "Press E to talk to Ashby"; info = "Ashby, the smith at Cinder Camp"; return true; }
            return false;
        }

        void Talk(GameState gs)
        {
            var lines = new List<string>();
            if (gs.axeTier < 3) lines.Add("Ashby: Emberwood laughs at soft axes. Get Bram's Ridgeforged axe before you go up.");
            if (gs.Shards < 3) lines.Add("Ashby: Three emberglass shards up there. One across the rim, one on a pillar off the third ledge, one in a lava flow. Mind your paws.");
            lines.Add("Ashby: Chop from the uphill side and the tree falls off the ledge. It'll tumble down the scree to the foot. Just not into the lava.");
            lines.Add("Ashby: Fall off the stair? Walk back to the rope post. Every flag you've touched has a rope down to it.");
            lines.Add("Ashby: Bring me three emberwood logs for the forge some day and I'll make it worth your while.");
            if (gs.axeTier >= 4) lines.Add("Ashby: That Emberglass axe suits you. Don't drop it in the lake.");
            gs.Toast(lines[hint++ % lines.Count]);
            gs.toastT = 4.5f;
            Sfx.Play("paper", 0.6f);
        }

        // The lava got you: Ashby hauls you out at the camp.
        public void Burned(Player p)
        {
            var gs = GameState.I;
            p.Drop();
            FX.Smoke(p.transform.position + Vector3.up, 1.4f, "#5A5250");
            for (int i = 0; i < 6; i++) FX.Ember(p.transform.position + Vector3.up * 0.5f);
            p.SetPose(CampSpawn, 90f);
            Sfx.Play("sizzle");
            Player.Shake(0.5f);
            gs.Shout("Ouch!");
            gs.Toast("Ashby hauled you out of the lava. Singed, but fine");
        }

        // A log that rolled into the lava burns up.
        public static void Burn(WoodPiece w)
        {
            var c = w.rb != null ? w.rb.worldCenterOfMass : w.transform.position;
            for (int i = 0; i < 4; i++) FX.Smoke(c + Vector3.up * 0.4f * i, 1.2f, "#5A5250");
            for (int i = 0; i < 8; i++) FX.Ember(c);
            var p = Player.I;
            if (p != null && Vector3.Distance(p.transform.position, c) < 70f)
            {
                Sfx.Play("sizzle", 0.8f);
                if (GameState.I != null) GameState.I.Toast(w.Label() + " rolled into the lava and burned up");
            }
            Destroy(w.gameObject);
        }

        // You slid on the hot scree: a one-time tip.
        public void ScreeTip()
        {
            if (Time.time < screeTipT) return;
            screeTipT = Time.time + 25f;
            if (GameState.I != null) GameState.I.Toast("Hot scree! Too loose to climb. Take the basalt columns of the Cinder Stair");
        }

        static float Flat(Vector3 a, Vector3 b) { return new Vector2(a.x - b.x, a.z - b.z).magnitude; }
    }
}
