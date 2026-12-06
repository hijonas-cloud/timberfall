using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // Starfall Hollow (v0.19): a secret glade on the north hill, in the crater a falling star left long ago.
    // A ring of mossy crags hides it, and the only way in is a narrow crack behind a curtain of vines: you fit,
    // nothing on wheels does. Inside are the valley's only starbloom tree, a pond, fireflies and the Five
    // Lanterns, a shrine where you lay one log of each wood in a stone basin. Light all five and the starbloom
    // wakes (it can be cut, and it grows back) and your planted saplings grow twice as fast. Nothing points the
    // way in except clues: the crag you can see from the meadow, Biscuit's nose, fireflies and a chime by the
    // vines, an odd flat ring on the map and a rumour in the Woodbook. Built after the valley with its own
    // random numbers, so the forest stays exactly as it was.
    public class Hollow : MonoBehaviour
    {
        public static Hollow I;

        // ---------- the layout ----------
        public const float PassHalf = 0.8f;   // the crack is 1.6 m wide (a handcart is 1.8 m)
        public const float PassH = 2.5f;      // and 2.5 m high
        public const float JambW = 2.6f, CrackIn = 11.6f, CrackOut = 18.2f;   // its walls, from just inside the ring to just outside
        public const int Segs = 23;           // crags round the ring
        public const float GapDeg = 18f;      // half the angle, at the crags' middles, left for the crack

        public class Seg { public float th, len, top, bottom; }
        static List<Seg> segs;
        static float jambTop;
        public static List<Seg> Segments { get { if (segs == null) Layout(); return segs; } }
        public static float JambTop { get { if (segs == null) Layout(); return jambTop; } }
        public static float RingMid { get { return (Terra.HRingIn + Terra.HRingOut) * 0.5f; } }
        public static float RingDepth { get { return Terra.HRingOut - Terra.HRingIn; } }

        public static float Axis { get { return Terra.HollowAxis; } }
        public static float Y0 { get { return Terra.HollowY; } }
        public static Vector3 Polar(float th, float r, float y) { return new Vector3(Terra.HX + Mathf.Cos(th) * r, y, Terra.HZ + Mathf.Sin(th) * r); }
        // a point in the crack's own frame: 'along' out from the hollow's middle, 'side' across the crack
        public static Vector3 Crack(float along, float side, float y)
        {
            float ca = Mathf.Cos(Axis), sa = Mathf.Sin(Axis);
            return new Vector3(Terra.HX + ca * along + sa * side, y, Terra.HZ + sa * along - ca * side);
        }
        // a yaw (degrees) that turns a block's local z to point out along the crack
        public static float CrackYaw { get { return Mathf.Atan2(Mathf.Cos(Axis), Mathf.Sin(Axis)) * Mathf.Rad2Deg; } }
        static float Hash(float a, float b) { float v = Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.5453f; return v - Mathf.Floor(v); }

        // The crags: tall enough everywhere that no one climbs in, at least 9 m over the floor and 4.5 m over the
        // hill just outside (the hill rises behind the hollow, so the back crags stand tallest).
        static void Layout()
        {
            segs = new List<Seg>();
            float y0 = Y0, gap = GapDeg * Mathf.Deg2Rad;
            float d = (Mathf.PI * 2f - 2f * gap) / (Segs - 1);
            float len = 2f * Terra.HRingOut * Mathf.Tan(d * 0.5f) * 1.18f + 0.3f;
            for (int k = 0; k < Segs; k++)
            {
                float th = Axis + gap + d * k;
                float outside = -99f, under = 99f;
                for (int i = -2; i <= 2; i++)
                {
                    float a = th + i * d * 0.3f;
                    for (float r = Terra.HRingOut + 0.3f; r <= Terra.HRingOut + 4.6f; r += 1.05f)
                    { var p = Polar(a, r, 0); outside = Mathf.Max(outside, Terra.H(p.x, p.z)); }
                    for (float r = Terra.HRingIn - 0.4f; r <= Terra.HRingOut + 0.6f; r += 1.1f)
                    { var p = Polar(a, r, 0); under = Mathf.Min(under, Terra.H(p.x, p.z)); }
                }
                float top = Mathf.Max(y0 + 9f, outside + 4.5f) + Hash(k, 3.3f) * 1.4f;
                segs.Add(new Seg { th = th, len = len, top = top, bottom = Mathf.Min(y0, under) - 1.6f });
            }
            jambTop = Mathf.Max(segs[0].top, segs[Segs - 1].top);
        }

        // ---------- places ----------
        public static Vector3 Mouth { get { var p = Crack(CrackOut + 1.2f, 0, 0); p.y = Terra.H(p.x, p.z); return p; } }
        public static Vector3 SniffSpot { get { var p = Crack(CrackOut + 2.6f, 0.9f, 0); p.y = Terra.H(p.x, p.z); return p; } }
        public static Vector3 TreeAt { get { var p = Polar(Axis + Mathf.PI * 0.5f, 2.4f, 0); p.y = Y0; return p; } }
        public static Vector3 ShrineAt { get { var p = Polar(Axis + Mathf.PI, 8.4f, 0); p.y = Y0; return p; } }
        public static Vector3 BasinAt { get { return ShrineAt + Quaternion.Euler(0, CrackYaw, 0) * new Vector3(0, 0.55f, 0.75f); } }
        static Vector3 PondAt { get { var p = Polar(Axis - Mathf.PI * 0.5f, 6.8f, 0); p.y = Y0; return p; } }
        public static bool InHollow(Vector3 p) { return Terra.HollowR(p.x, p.z) < Terra.HRingIn - 0.4f && Mathf.Abs(p.y - Y0) < 6f; }
        public static bool Near(Vector3 p, float extra) { return Terra.HollowR(p.x, p.z) < Terra.HRingOut + extra; }

        // ---------- the Five Lanterns ----------
        public static readonly WoodKind[] LanternKinds = { WoodKind.Apple, WoodKind.Pine, WoodKind.Birch, WoodKind.Willow, WoodKind.Ember };
        static readonly string[] LanternHex = { "#FFB35C", "#FFD27A", "#FFF3CF", "#7FE3D0", "#FF6A2A" };
        public static string LitFlag(int i) { return "star_lit_" + i; }
        public static int Lit(GameState gs) { int n = 0; if (gs != null) for (int i = 0; i < 5; i++) if (gs.Has(LitFlag(i))) n++; return n; }
        public static bool Bloomed(GameState gs) { return gs != null && gs.Has("star_bloom"); }

        // ---------- building it ----------
        Renderer[] glass = new Renderer[5];
        Material[] litMat = new Material[5];
        Material unlit;
        Light starlight;

        public static void Build(Transform root)
        {
            var g = new GameObject("Starfall Hollow");
            g.transform.SetParent(root, false);
            var h = g.AddComponent<Hollow>();
            I = h;
            Ring(g.transform);
            BuildCrack(g.transform);
            Vines(g.transform);
            h.Glade(g.transform);
            h.Shrine(g.transform);
            Fireflies(g.transform);
        }

        static void Ring(Transform parent)
        {
            var r = new GameObject("Crags").transform; r.SetParent(parent, false);
            var rock = new[] { Shapes.Mat("#7D8079"), Shapes.Mat("#6E726B"), Shapes.Mat("#878A80") };
            var moss = new[] { Shapes.Mat("#5E8C4A"), Shapes.Mat("#6FA055"), Shapes.Mat("#4F7A40") };
            float rm = RingMid, depth = RingDepth;
            int k = 0;
            foreach (var s in Segments)
            {
                float yaw = Mathf.Atan2(Mathf.Cos(s.th), Mathf.Sin(s.th)) * Mathf.Rad2Deg;
                float h = s.top - s.bottom;
                Shapes.Box(r, new Vector3(s.len, h, depth), rock[k % 3], Polar(s.th, rm, s.bottom + h * 0.5f), new Vector3(0, yaw, 0), true).name = "Crag";
                // a mossy top, a little ragged, and now and then a boulder so the skyline isn't flat
                Shapes.Box(r, new Vector3(s.len * 0.94f, 0.4f, depth * 0.92f), moss[k % 3], Polar(s.th, rm, s.top + 0.12f), new Vector3(Hash(k, 1f) * 6f - 3f, yaw + Hash(k, 2f) * 10f - 5f, Hash(k, 4f) * 6f - 3f), false);
                if (Hash(k, 5f) < 0.55f)
                {
                    float bs = 1.6f + Hash(k, 6f) * 1.8f;
                    Shapes.Box(r, new Vector3(bs, bs * 0.8f, bs), rock[(k + 1) % 3], Polar(s.th + (Hash(k, 7f) - 0.5f) * 0.08f, rm + (Hash(k, 8f) - 0.5f) * 1.6f, s.top + bs * 0.25f),
                        new Vector3(Hash(k, 9f) * 24f, Hash(k, 10f) * 90f, Hash(k, 11f) * 24f), false);
                }
                k++;
            }
        }

        // The crack: two rock walls with a roof between them, 1.6 m apart.
        static void BuildCrack(Transform parent)
        {
            var c = new GameObject("The crack").transform; c.SetParent(parent, false);
            var rock = Shapes.Mat("#73766F");
            float y0 = Y0, mid = (CrackIn + CrackOut) * 0.5f, len = CrackOut - CrackIn, bottom = y0 - 1.8f;
            var rot = new Vector3(0, CrackYaw, 0);
            foreach (float side in new[] { -1f, 1f })
            {
                float h = JambTop - bottom;
                Shapes.Box(c, new Vector3(JambW, h, len), rock, Crack(mid, side * (PassHalf + JambW * 0.5f), bottom + h * 0.5f), rot, true).name = "Crack wall";
            }
            float lh = JambTop - (y0 + PassH);
            Shapes.Box(c, new Vector3(PassHalf * 2f + 0.8f, lh, len), rock, Crack(mid, 0, y0 + PassH + lh * 0.5f), rot, true).name = "Crack roof";
            Shapes.Box(c, new Vector3(PassHalf * 2f + JambW * 2f - 0.2f, 0.4f, len * 0.92f), Shapes.Mat("#5E8C4A"), Crack(mid, 0, JambTop + 0.12f), rot, false);
            // glowing mushrooms in the dark of the crack
            var glow = Shapes.Glow("#9FD8FF", 1.6f);
            var stem = Shapes.Mat("#DCD6C8");
            for (int i = 0; i < 5; i++)
            {
                float a = CrackIn + 1f + i * 1.15f, side = (i % 2 == 0 ? -1f : 1f) * (PassHalf - 0.07f);
                var p = Crack(a, side, 0); p.y = Terra.H(p.x, p.z) + 0.3f + (i % 3) * 0.35f;
                Shapes.Box(c, new Vector3(0.16f, 0.05f, 0.16f), glow, p, rot, false);
                Shapes.Box(c, new Vector3(0.04f, 0.14f, 0.04f), stem, p - Vector3.up * 0.08f, rot, false);
            }
        }

        // Vines: a curtain over the crack, thick enough that it looks like more vines on the rock, and plenty more
        // hanging down the crags either side so the curtain doesn't stand out.
        static void Vines(Transform parent)
        {
            var v = new GameObject("Vines").transform; v.SetParent(parent, false);
            var greens = new[] { Shapes.Mat("#4F7A3A"), Shapes.Mat("#5E8C45"), Shapes.Mat("#3F6A34"), Shapes.Mat("#6B9A4E") };
            float y0 = Y0;
            var rot = new Vector3(0, CrackYaw, 0);
            var cur = new GameObject("Vine curtain").transform; cur.SetParent(v, false);
            int n = 0;
            for (float s = -PassHalf - 0.35f; s <= PassHalf + 0.36f; s += 0.16f)
            {
                float top = y0 + PassH + 0.7f, len = PassH + 0.55f - Hash(n, 1f) * 0.45f;
                Shapes.Box(cur, new Vector3(0.2f, len, 0.05f), greens[n % 4], Crack(CrackOut + 0.06f + Hash(n, 2f) * 0.12f, s, top - len * 0.5f), rot, false);
                n++;
            }
            cur.gameObject.AddComponent<VineSway>();
            // on the crack's walls and roof, from the top
            for (int i = 0; i < 34; i++)
            {
                float s = (Hash(i, 3f) - 0.5f) * 2f * (PassHalf + JambW - 0.1f);
                float len = 2f + Hash(i, 4f) * (JambTop - y0 - 2.5f);
                if (Mathf.Abs(s) < PassHalf + 0.3f) len = Mathf.Min(len, JambTop - y0 - PassH - 0.4f);
                Shapes.Box(v, new Vector3(0.2f + Hash(i, 5f) * 0.15f, len, 0.05f), greens[i % 4], Crack(CrackOut + 0.05f + Hash(i, 6f) * 0.08f, s, JambTop - len * 0.5f), rot, false);
            }
            // down the crags near the crack
            foreach (var sg in Segments)
            {
                float off = Mathf.DeltaAngle(sg.th * Mathf.Rad2Deg, Axis * Mathf.Rad2Deg);
                if (Mathf.Abs(off) > 75f) continue;
                float yaw = Mathf.Atan2(Mathf.Cos(sg.th), Mathf.Sin(sg.th)) * Mathf.Rad2Deg;
                int m = Mathf.Abs(off) < 40f ? 10 : 4;
                for (int j = 0; j < m; j++)
                {
                    float u = (Hash(j, sg.th * 7f) - 0.5f) * sg.len * 0.9f;
                    float len = 1.5f + Hash(j, sg.th * 11f) * (sg.top - y0 - 2f) * 0.8f;
                    float rr = Terra.HRingOut + 0.05f;   // the crag's flat outer face
                    var at = Polar(sg.th, rr, sg.top - len * 0.5f) + Quaternion.Euler(0, yaw, 0) * new Vector3(u, 0, 0);
                    Shapes.Box(v, new Vector3(0.2f + Hash(j, sg.th * 3f) * 0.15f, len, 0.05f), greens[(j + 1) % 4], at, new Vector3(0, yaw, 0), false);
                }
            }
            // a few little star flowers at the foot of the curtain, if you look closely
            var star = Shapes.Glow("#DCE6FF", 1.8f);
            for (int i = 0; i < 5; i++)
            {
                var p = Crack(CrackOut + 0.5f + Hash(i, 8f) * 1.4f, (Hash(i, 9f) - 0.5f) * 2.6f, 0); p.y = Terra.H(p.x, p.z) + 0.12f;
                Shapes.Box(v, new Vector3(0.14f, 0.04f, 0.14f), star, p, new Vector3(0, i * 37f, 0), false);
                Shapes.Box(v, new Vector3(0.03f, 0.12f, 0.03f), greens[2], p - Vector3.up * 0.07f, Vector3.zero, false);
            }
        }

        // The glade: the starbloom, a pond, a log bench, moss, ferns and glowing flowers, and a light for the night.
        void Glade(Transform parent)
        {
            var g = new GameObject("The glade").transform; g.SetParent(parent, false);
            float y0 = Y0;
            var tp = TreeAt;
            TreeRoot.Make(g, tp.x, tp.z, WoodKind.Star);
            // the pond: still, dark water that shines a little, ringed with stones
            var pc = PondAt;
            var prot = Quaternion.Euler(0, CrackYaw + 20f, 0);
            Shapes.Box(g, new Vector3(4.4f, 0.05f, 3.2f), Shapes.Glow("#2E4F7A", 0.35f), pc + Vector3.up * 0.03f, new Vector3(0, CrackYaw + 20f, 0), false);
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                Shapes.Box(g, new Vector3(0.6f, 0.28f, 0.5f), Shapes.Mat(i % 2 == 0 ? "#8A8D84" : "#767970"), pc + prot * new Vector3(Mathf.Cos(a) * 2.45f, 0.1f, Mathf.Sin(a) * 1.85f), new Vector3(0, i * 37f, 0), false);
            }
            // a mossy log to sit on
            var bench = Polar(Axis - 0.55f, 9f, y0);
            Shapes.Box(g, new Vector3(2.6f, 0.5f, 0.5f), Shapes.Mat("#6B4A2E"), bench + Vector3.up * 0.25f, new Vector3(0, CrackYaw + 70f, 0), true);
            Shapes.Box(g, new Vector3(2.2f, 0.12f, 0.42f), Shapes.Mat("#5E8C4A"), bench + Vector3.up * 0.52f, new Vector3(0, CrackYaw + 70f, 0), false);
            // ferns, moss tufts and glowing flowers
            var fern = new[] { Shapes.Mat("#3F7A3A"), Shapes.Mat("#4F8F45") };
            var bloom = new[] { Shapes.Glow("#DCE6FF", 1.6f), Shapes.Glow("#FFF1B8", 1.5f), Shapes.Glow("#BFD4FF", 1.7f) };
            var stem = Shapes.Mat("#3F6A34");
            for (int i = 0; i < 60; i++)
            {
                float a = Hash(i, 13f) * Mathf.PI * 2f, r = 1.2f + Mathf.Sqrt(Hash(i, 14f)) * 10.2f;
                var p = Polar(a, r, y0);
                if (Flat(p, ShrineAt) < 3.6f || Flat(p, pc) < 2.9f || Flat(p, tp) < 1.3f || Flat(p, bench) < 1.6f) continue;
                if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, Axis * Mathf.Rad2Deg)) < 12f && r > 8f) continue;   // keep the way from the crack clear
                if (i % 3 == 0)
                {
                    for (int f = 0; f < 3; f++)
                        Shapes.Box(g, new Vector3(0.12f, 0.03f, 0.7f), fern[f % 2], p + Vector3.up * 0.2f, new Vector3(-30f, Hash(i, f) * 360f, 0), false);
                }
                else
                {
                    float h = 0.2f + Hash(i, 15f) * 0.3f;
                    Shapes.Box(g, new Vector3(0.03f, h, 0.03f), stem, p + Vector3.up * h * 0.5f);
                    Shapes.Box(g, new Vector3(0.13f, 0.05f, 0.13f), bloom[i % 3], p + Vector3.up * h, new Vector3(0, i * 23f, 0), false);
                }
            }
            // a soft blue light over the glade, at dusk (and always, once the starbloom wakes)
            var lg = new GameObject("Starlight");
            lg.transform.SetParent(g, false);
            lg.transform.position = Polar(0, 0, y0 + 9f);
            starlight = lg.AddComponent<Light>();
            starlight.type = LightType.Point; starlight.range = 22f; starlight.color = Shapes.Hex("#AFC4FF"); starlight.intensity = 0f; starlight.shadows = LightShadows.None;
        }

        // The Five Lanterns: a stone platform with the fallen star itself, a basin and five lanterns.
        void Shrine(Transform parent)
        {
            var s = new GameObject("The Five Lanterns").transform; s.SetParent(parent, false);
            s.position = ShrineAt; s.eulerAngles = new Vector3(0, CrackYaw, 0);
            var stone = Shapes.Mat("#9A9C90"); var dark = Shapes.Mat("#5E615A"); var metal = Shapes.Mat("#3E3E44", 0.5f, 0.3f);
            Shapes.Box(s, new Vector3(5.4f, 0.3f, 5.4f), stone, new Vector3(0, 0.15f, -0.4f), Vector3.zero, true);
            Shapes.Box(s, new Vector3(5.7f, 0.1f, 5.7f), Shapes.Mat("#557F3F"), new Vector3(0, 0.03f, -0.4f), Vector3.zero, false);
            // the fallen star: a dark, glassy stone flecked with light
            var rock = new GameObject("Fallen star").transform; rock.SetParent(s, false);
            rock.localPosition = new Vector3(0, 0.3f, -2.35f); rock.localEulerAngles = new Vector3(0, 24f, 0);
            Shapes.Box(rock, new Vector3(1.3f, 1.4f, 1.1f), Shapes.Mat("#2C2F45", 0.3f, 0.6f), new Vector3(0, 0.62f, 0), new Vector3(0, 0, 6f), true);
            Shapes.Box(rock, new Vector3(0.85f, 0.8f, 0.8f), Shapes.Mat("#3A3D58", 0.3f, 0.6f), new Vector3(0.3f, 1.25f, 0.05f), new Vector3(30f, 12f, 24f), false);
            var fleck = Shapes.Glow("#CFE0FF", 2.2f);
            for (int i = 0; i < 9; i++)
                Shapes.Box(rock, Vector3.one * 0.07f, fleck, new Vector3(Hash(i, 1f) * 1.1f - 0.55f, 0.15f + Hash(i, 2f) * 1.2f, 0.57f), Vector3.zero, false);
            // the basin
            var basin = new Vector3(0, 0.3f, 0.75f);
            Shapes.Box(s, new Vector3(2.2f, 0.16f, 2.2f), dark, basin + Vector3.up * 0.08f, new Vector3(0, 45f, 0), true);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Shapes.Box(s, new Vector3(0.55f, 0.3f, 0.55f), stone, basin + new Vector3(Mathf.Cos(a) * 1.2f, 0.15f, Mathf.Sin(a) * 1.2f), new Vector3(0, i * 45f + 22f, 0), true);
            }
            // five lanterns in an arc round the back, applewood on the left to emberwood on the right, each with a
            // little round of its own wood at its foot
            unlit = Shapes.Mat("#3A3F4A", 0.2f, 0.6f);
            for (int i = 0; i < 5; i++)
            {
                float a = (90f - i * 45f) * Mathf.Deg2Rad;
                var lp = basin + new Vector3(Mathf.Sin(a) * 2.3f, 0, -Mathf.Cos(a) * 2.3f);
                Shapes.Box(s, new Vector3(0.16f, 1.6f, 0.16f), Shapes.Mat("#6B4A2E"), lp + Vector3.up * 0.8f, Vector3.zero, true);
                Shapes.Box(s, new Vector3(0.46f, 0.07f, 0.46f), metal, lp + Vector3.up * 2.02f);
                Shapes.Box(s, new Vector3(0.42f, 0.06f, 0.42f), metal, lp + Vector3.up * 1.6f);
                glass[i] = Shapes.Box(s, new Vector3(0.32f, 0.34f, 0.32f), unlit, lp + Vector3.up * 1.8f).GetComponent<Renderer>();
                litMat[i] = Shapes.Glow(LanternHex[i], 2.2f);
                Shapes.Box(s, new Vector3(0.36f, 0.36f, 0.08f), Woods.Ring(LanternKinds[i], 0), lp + new Vector3(0, 0.3f, 0.14f));
            }
            Shapes.Post(s, "THE FIVE LANTERNS\none log of each wood\nin the stone basin", s.TransformPoint(-3.1f, 0, 2.1f), CrackYaw + 180f, 3.1f);
        }

        // Fireflies over the glade, and a few that drift out through the vines: a clue for anyone passing at dusk.
        static void Fireflies(Transform parent)
        {
            var f = new GameObject("Fireflies").transform; f.SetParent(parent, false);
            var m = Shapes.Glow("#E8F59A", 2.4f);
            for (int i = 0; i < 18; i++)
            {
                var p = Polar(Hash(i, 21f) * Mathf.PI * 2f, 1.5f + Hash(i, 22f) * 8.5f, Y0 + 0.6f + Hash(i, 23f) * 2.6f);
                Shapes.Box(f, Vector3.one * 0.09f, m, p).AddComponent<Firefly>().seed = i * 1.7f;
            }
            for (int i = 0; i < 4; i++)
            {
                var p = Crack(CrackOut + 1.4f + Hash(i, 24f) * 2f, (Hash(i, 25f) - 0.5f) * 3f, 0); p.y = Terra.H(p.x, p.z) + 0.9f + Hash(i, 26f) * 1.3f;
                Shapes.Box(f, Vector3.one * 0.09f, m, p).AddComponent<Firefly>().seed = 40f + i * 2.3f;
            }
        }

        // ---------- while you play ----------
        float checkT, chimeT = 3f;
        WoodPiece warned;

        void Awake() { I = this; }

        void Update()
        {
            var p = Player.I;
            var gs = GameState.I;
            if (p == null || gs == null) return;
            // the lanterns show what's lit (after loading a save too)
            for (int i = 0; i < 5; i++)
            {
                var want = gs.Has(LitFlag(i)) ? litMat[i] : unlit;
                if (glass[i] != null && glass[i].sharedMaterial != want) glass[i].sharedMaterial = want;
            }
            float dark = DayNight.I != null ? 1f - DayNight.I.Daylight : 0f;
            if (starlight != null) starlight.intensity = Mathf.MoveTowards(starlight.intensity, (Bloomed(gs) ? 0.7f : 0f) + dark * 1.2f, Time.deltaTime);
            if (!Hud.Started) return;
            var pp = p.transform.position;

            // until you've found the way in, a faint chime now and then by the vines
            if (!gs.Has("seen_starfall"))
            {
                chimeT -= Time.deltaTime;
                if (chimeT <= 0f) { chimeT = 9f + Random.value * 5f; if (Vector3.Distance(pp, Mouth) < 16f) Sfx.Play("chime", 0.35f); }
            }

            checkT -= Time.deltaTime;
            if (checkT > 0) return;
            checkT = 0.25f;
            if (!gs.Has("seen_starfall") && InHollow(pp)) Discover(gs);
            if (InHollow(pp)) Offerings(gs, p);
        }

        void Discover(GameState gs)
        {
            gs.flags.Add("seen_starfall");
            if (!gs.Has("seen_starbloom")) gs.flags.Add("seen_starbloom");
            gs.rep += 40;
            gs.Shout("Starfall Hollow!");
            gs.Toast("A secret! A star fell here long ago, and a starbloom grew where it landed. +40 rep. It's on your map (M) and in your Woodbook (J)");
            gs.toastT = 6.5f;
            Sfx.Play("chime");
            for (int i = 0; i < 14; i++) FX.Sparkle(TreeAt + new Vector3(0, 2.5f + i * 0.35f, 0));
        }

        // Anything lying in the basin: a log of a wood whose lantern is still dark lights it.
        void Offerings(GameState gs, Player p)
        {
            var at = BasinAt;
            WoodPiece hit = null;
            foreach (var w in gs.pieces)
            {
                if (w == null || w.busy || w.plank || w.good || w.strappedTo != null) continue;
                var c = w.rb != null ? w.rb.worldCenterOfMass : w.transform.position;
                if (new Vector2(c.x - at.x, c.z - at.z).magnitude > 1.5f || Mathf.Abs(c.y - at.y) > 1.6f) continue;
                hit = w; break;
            }
            if (hit == null) { warned = null; return; }
            var k = hit.Kind;
            int i = System.Array.IndexOf(LanternKinds, k);
            string name = Woods.Name(k).ToLowerInvariant();
            if (i < 0)
            {
                if (warned != hit) { warned = hit; gs.Toast("The basin stays dark. It wants the valley's five woods: applewood, pine, windbirch, glowcap willow and emberwood"); }
                return;
            }
            if (gs.Has(LitFlag(i))) { if (warned != hit) { warned = hit; gs.Toast("The " + name + " lantern is already lit"); } return; }
            if (hit.Value() < 8) { if (warned != hit) { warned = hit; gs.Toast("Too small. The basin wants a proper log of " + name); } return; }
            if (p.Held == hit) p.Drop();
            var c2 = hit.rb != null ? hit.rb.worldCenterOfMass : hit.transform.position;
            for (int j = 0; j < 10; j++) FX.Sparkle(c2 + Vector3.up * 0.3f);
            if (glass[i] != null) for (int j = 0; j < 6; j++) FX.Sparkle(glass[i].transform.position);
            Destroy(hit.gameObject);
            gs.flags.Add(LitFlag(i));
            gs.rep += 20;
            Sfx.Play("chime");
            int n = Lit(gs);
            if (n < 5) { gs.Shout("Lantern lit!"); gs.Toast("The " + name + " lantern lights up. " + n + " of 5. +20 rep"); return; }
            gs.flags.Add("star_bloom");
            gs.rep += 150;
            gs.Shout("The starbloom wakes!");
            gs.Toast("All five lanterns lit! +150 rep. Starfall's blessing: saplings you plant grow twice as fast. And the starbloom can be cut now. It grows back");
            gs.toastT = 7f;
            Sfx.Play("bell");
            Player.Shake(0.2f);
            for (int j = 0; j < 24; j++) FX.Sparkle(TreeAt + new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(2f, 8f), Random.Range(-2.5f, 2.5f)));
        }

        // ---------- E at the shrine ----------
        bool AtShrine(Player p) { return InHollow(p.transform.position) && Flat(p.transform.position, ShrineAt) < 3.8f; }

        public bool TryUse(Player p)
        {
            if (!AtShrine(p)) return false;
            var gs = GameState.I;
            var lit = new List<string>(); var unlitNames = new List<string>();
            for (int i = 0; i < 5; i++) (gs.Has(LitFlag(i)) ? lit : unlitNames).Add(Woods.Name(LanternKinds[i]).ToLowerInvariant());
            string s = "THE FIVE LANTERNS: lay one log of each wood in the stone basin.";
            if (lit.Count > 0) s += " Lit: " + string.Join(", ", lit.ToArray()) + ".";
            s += unlitNames.Count > 0 ? " Still dark: " + string.Join(", ", unlitNames.ToArray()) + "." : " All five are lit and the starbloom is awake.";
            gs.Toast(s);
            gs.toastT = 6f;
            Sfx.Play("paper", 0.6f);
            return true;
        }

        public bool Prompt(Player p, out string tip, out string info)
        {
            tip = info = "";
            if (!AtShrine(p)) return false;
            tip = "Press E to read the shrine";
            info = "The Five Lanterns · " + Lit(GameState.I) + " of 5 lit";
            return true;
        }

        static float Flat(Vector3 a, Vector3 b) { return new Vector2(a.x - b.x, a.z - b.z).magnitude; }
    }

    // Vines part as you push through them, and swing back.
    public class VineSway : MonoBehaviour
    {
        Transform[] strips;
        Vector3[] rest;
        void Start()
        {
            int n = transform.childCount;
            strips = new Transform[n]; rest = new Vector3[n];
            for (int i = 0; i < n; i++) { strips[i] = transform.GetChild(i); rest[i] = strips[i].localPosition; }
        }
        void Update()
        {
            var p = Player.I;
            if (p == null || strips == null) return;
            var pp = p.transform.position;
            float dt = Time.deltaTime;
            for (int i = 0; i < strips.Length; i++)
            {
                var s = strips[i];
                if (s == null) continue;
                var home = transform.TransformPoint(rest[i]);
                var d = new Vector3(home.x - pp.x, 0, home.z - pp.z);
                float near = Mathf.Clamp01(1.4f - d.magnitude);
                var want = rest[i];
                if (near > 0f)
                {
                    // pushed aside, across the curtain, away from you
                    var across = s.right; across.y = 0;
                    float side = Vector3.Dot(d, across) >= 0f ? 1f : -1f;
                    want = rest[i] + transform.InverseTransformDirection(across.normalized * side * near * 0.55f);
                }
                s.localPosition = Vector3.Lerp(s.localPosition, want, dt * 8f);
            }
        }
    }

    // A firefly: drifts in lazy loops round where it started and blinks, brighter at dusk and night.
    public class Firefly : MonoBehaviour
    {
        public float seed;
        Vector3 home;
        void Start() { home = transform.position; }
        void Update()
        {
            float t = Time.time * 0.45f + seed;
            transform.position = home + new Vector3(Mathf.Sin(t * 1.3f) * 1.2f, Mathf.Sin(t * 0.9f + seed) * 0.5f, Mathf.Cos(t * 1.1f) * 1.2f);
            float dark = DayNight.I != null ? 1f - DayNight.I.Daylight : 0.5f;
            float blink = Mathf.Clamp01(Mathf.Sin(Time.time * 2.3f + seed * 3f) * 2f + 0.6f);
            transform.localScale = Vector3.one * 0.09f * (0.3f + 0.9f * dark) * (0.3f + 0.7f * blink);
        }
    }
}
