using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // Two places you probably shouldn't be (v0.24), each hiding a rare wood that grows nowhere else.
    //
    // HOLLIN'S DIG, on Whistlecliff Ridge (Rank 1 to get there, a steel axe to cut what's inside).
    //   An old mine in the bluff north of the lookout, boarded up long ago with a KEEP OUT sign. The boards
    //   leave a low gap you can crouch through (C). Inside, a timbered incline climbs into the dark, turns west,
    //   then north to a shaft where the floor has fallen away: a 3 m drop-off, 4.5 m deep, with one old plank
    //   left across it. Walk the plank or jump. Beyond it is the Gloam, a grotto lit by a shaft of daylight
    //   through a hole in its roof, where gloamjade grows. Fall in the shaft and you land in the sump: you can't
    //   climb back up, but a low passage leads east and out through a crack in the bluff's east face.
    //   Carrying a heavy log back over that plank is the real test.
    //
    // THE BRINK, on top of the north wall above Frostpine Heights (Rank 3, the Ridgeforged axe).
    //   Up past the top of the Ice Run, a broken line of ledges juts out of the north wall and climbs east to a
    //   crag at the very top edge of the world, where wind-twisted brinkgold grows. A cairn at the foot of the
    //   wall says turn back. Three of the ledges are rotten: stand on one too long and it gives way under you
    //   (it's back about 15 seconds later). From the plateau you can just see gold over the crag's edge.
    //   Fell the brinkgold from the north side and it drops off the crag to the plateau below.
    //
    // Nothing on the map or in the Woodbook mentions either place until you've been there. Both are built
    // after the rest of the world with their own random numbers, so the forest and everything else you know
    // stays where it was (a few trees standing where the bluff and the ledges now are are cleared).
    public class Secrets : MonoBehaviour
    {
        public static Secrets I;

        // ---------- Hollin's Dig: a grid of 1 m cells over the bluff's footprint ----------
        public const float MX0 = -114f, MZ0 = 32f;   // the bluff's south-west corner
        public const int MW = 16, MD = 34;           // cells across (x) and deep (z)
        const char Rock = '#', Tunnel = '.', Shaft = 'p', Low = 'c', Grotto = 'g', Sky = 'o';
        static char[,] cell;
        static float[,] floorY;
        static float mineF = float.NaN, mineS, mineTop;
        public static float MineF { get { if (float.IsNaN(mineF)) MineLayout(); return mineF; } }   // the main floor
        public static float MineS { get { if (float.IsNaN(mineF)) MineLayout(); return mineS; } }   // the sump at the shaft's bottom
        static float MineTop { get { if (float.IsNaN(mineF)) MineLayout(); return mineTop; } }

        static float CellMaxH(int i, int j)
        {
            float m = -99f;
            for (int a = 0; a <= 2; a++) for (int b = 0; b <= 2; b++) m = Mathf.Max(m, Terra.H(MX0 + i + a * 0.5f, MZ0 + j + b * 0.5f));
            return m;
        }

        static void Fill(int i0, int i1, int j0, int j1, char c)
        {
            for (int i = i0; i <= i1; i++) for (int j = j0; j <= j1; j++) cell[i, j] = c;
        }

        // The plan, in cells (i east from x -114, j north from z 32):
        //   the mouth on the south face, an incline north up to the main floor, a passage west, a passage north,
        //   the shaft (three cells deep), a short passage and the grotto with its sky hole; and the low way out
        //   from the sump east to the bluff's east face.
        static void MineLayout()
        {
            cell = new char[MW, MD];
            floorY = new float[MW, MD];
            Fill(0, MW - 1, 0, MD - 1, Rock);
            Fill(9, 10, 0, 12, Tunnel);      // the incline, from the mouth (j 0) up to the main floor (j 12)
            Fill(4, 10, 12, 13, Tunnel);     // west
            Fill(4, 5, 14, 17, Tunnel);      // north
            Fill(4, 5, 18, 20, Shaft);       // the drop
            Fill(4, 5, 21, 23, Tunnel);      // on to the grotto
            Fill(1, 12, 24, 32, Grotto);
            Fill(5, 7, 27, 29, Sky);
            Fill(6, MW - 1, 19, 19, Low);    // the low way out of the sump

            float tmax = -99f, sump = -99f;
            for (int i = 0; i < MW; i++)
                for (int j = 0; j < MD; j++)
                {
                    float h = CellMaxH(i, j);
                    tmax = Mathf.Max(tmax, h);
                    if (cell[i, j] == Shaft || cell[i, j] == Low) sump = Mathf.Max(sump, h);
                }
            mineS = sump + 0.4f;
            mineF = Mathf.Max(tmax + 0.6f, mineS + 4.5f);
            mineTop = mineF + 9.5f;
            for (int i = 0; i < MW; i++)
                for (int j = 0; j < MD; j++)
                {
                    char c = cell[i, j];
                    float f = mineF;
                    if (c == Shaft || c == Low) f = mineS;
                    else if (c == Tunnel && i >= 9 && j < 12) f = mineF - 0.4f * (12 - j);   // 0.4 m steps, under the step height
                    floorY[i, j] = f;
                }
        }

        static float CeilOf(char c, float floor) { return c == Grotto ? MineF + 8.5f : c == Sky ? float.PositiveInfinity : c == Shaft ? MineF + 3.2f : floor + (c == Low ? 2.1f : 2.6f); }

        public static Vector3 Cell(float i, float j, float y) { return new Vector3(MX0 + i, y, MZ0 + j); }
        public static Vector3 MouthAt { get { return Cell(10f, 0f, MineF - 4.8f); } }
        public static Vector3 JadeAt { get { return Cell(6.5f, 28.5f, MineF); } }
        public static Vector3 Jade2At { get { return Cell(9.8f, 30.2f, MineF); } }
        public static bool InGloam(Vector3 p)
        {
            float i = p.x - MX0, j = p.z - MZ0;
            return i > 1f && i < 13f && j > 24f && j < 33f && p.y > MineF - 1f && p.y < MineF + 7f;
        }
        public static bool NearMine(Vector3 p, float extra)
        {
            return p.x > MX0 - extra && p.x < MX0 + MW + extra && p.z > MZ0 - 4f - extra && p.z < MZ0 + MD + extra;
        }

        // ---------- the Brink: ledges up the north wall, and the crag at the top ----------
        public const float CX0 = 71f, CX1 = 81f, CZ0 = 333.5f, CZ1 = 339.9f;
        public class Ledge { public float x, z, top; public bool rotten; }
        static List<Ledge> ledges;
        static float cragTop = float.NaN;
        public static float CragTop { get { if (float.IsNaN(cragTop)) BrinkLayout(); return cragTop; } }
        public static List<Ledge> Ledges { get { if (ledges == null) BrinkLayout(); return ledges; } }

        // the wall's z where the ground stands at height h (the wall only rises northwards up here)
        static float WallZ(float x, float h)
        {
            float lo = 318f, hi = 339.5f;
            for (int k = 0; k < 40; k++) { float m = (lo + hi) * 0.5f; if (Terra.H(x, m) > h) hi = m; else lo = m; }
            return (lo + hi) * 0.5f;
        }

        // Ledges climb 0.8 m at a time (an easy jump is 1.2 m up), mostly 1.75 m apart, with two longer hops.
        // Each one is set into the wall where the ground is half a metre below its top, so the slope rises behind it.
        static void BrinkLayout()
        {
            float t = -99f, foot = 99f;
            for (float x = CX0; x <= CX1; x += 1f)
                for (float z = CZ0; z <= CZ1; z += 0.5f) { t = Mathf.Max(t, Terra.H(x, z)); foot = Mathf.Min(foot, Terra.H(x, z)); }
            cragTop = t + 1.2f;
            ledges = new List<Ledge>();
            float lx = 44f, h = Terra.H(44f, 331f) + 1.0f;
            for (int k = 0; k < 30; k++)
            {
                ledges.Add(new Ledge { x = lx, z = WallZ(lx, h - 0.5f), top = h, rotten = k == 4 || k == 8 || k == 11 });
                if (h >= cragTop - 0.85f || lx > CX0 - 3.6f) break;
                lx += k == 5 || k == 9 ? 2.9f : 1.75f;
                h += 0.8f;
            }
        }

        public static Vector3 CairnAt { get { var p = Terra.At(42.5f, 329.5f); return p; } }
        public static Vector3 BrinkTree1 { get { return new Vector3(74.5f, CragTop, 337.6f); } }
        public static Vector3 BrinkTree2 { get { return new Vector3(78.6f, CragTop, 336.2f); } }
        public static bool OnBrink(Vector3 p) { return p.x > CX0 && p.x < CX1 && p.z > CZ0 && p.z < CZ1 + 0.5f && p.y > CragTop - 0.6f && p.y < CragTop + 4f; }
        public static bool NearBrink(Vector3 p, float extra) { return p.x > 40f - extra && p.x < CX1 + extra && p.z > 328f - extra; }

        // Anywhere you can't plant: the bluff, the mine and its spill of rocks, the ledges and the crag.
        public static bool Near(Vector3 p, float extra) { return NearMine(p, extra) || NearBrink(p, extra); }

        // ---------- building ----------
        // Called before the rare trees are picked, so none of them is lost: clears the trees that stood where the
        // bluff and its rock spill now are. Uses no random numbers.
        public static void ClearValleyTrees()
        {
            foreach (var t in Object.FindObjectsByType<TreeRoot>(FindObjectsSortMode.None))
            {
                var p = t.transform.position;
                if (!NearMine(p, 3.5f) && !(p.x > MX0 + MW - 1f && p.x < MX0 + MW + 4f && p.z > MZ0 - 8f && p.z < MZ0 + 2f)) continue;
                t.gameObject.SetActive(false);   // so the rare-tree picker, which runs this frame, doesn't see it
                Object.Destroy(t.gameObject);
            }
        }

        Light gloamLight;
        Material crack;

        public static void Build(Transform root)
        {
            var g = new GameObject("Secrets");
            g.transform.SetParent(root, false);
            var s = g.AddComponent<Secrets>();
            I = s;
            s.BuildMine(g.transform);
            s.BuildBrink(g.transform);
        }

        static float Hash(float a, float b) { float v = Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.5453f; return v - Mathf.Floor(v); }

        static GameObject Block(Transform p, Material m, float x0, float x1, float y0, float y1, float z0, float z1)
        {
            return Shapes.Box(p, new Vector3(x1 - x0, y1 - y0, z1 - z0), m, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), Vector3.zero, true);
        }

        void BuildMine(Transform parent)
        {
            var m = new GameObject("Hollin's Dig").transform; m.SetParent(parent, false);
            float F = MineF, S = MineS, top = MineTop;
            float bottom = 99f;
            for (int i = 0; i < MW; i++) for (int j = 0; j < MD; j++) bottom = Mathf.Min(bottom, Terra.H(MX0 + i + 0.5f, MZ0 + j + 0.5f));
            bottom -= 1.5f;
            var rock = new[] { Shapes.Mat("#7C7A72"), Shapes.Mat("#86847A"), Shapes.Mat("#727069") };
            var inner = Shapes.Mat("#4A4741");
            var floor = Shapes.Mat("#5A4F42");
            var moss = Shapes.Mat("#6F8E55");

            // the bluff, row by row: each run of like cells along a row becomes one column of rock, or a floor and a
            // roof with the gap between them. Solid rock gets a ragged top so the skyline isn't flat.
            for (int j = 0; j < MD; j++)
            {
                int i = 0;
                while (i < MW)
                {
                    char c = cell[i, j]; float f = floorY[i, j];
                    int e = i;
                    while (e + 1 < MW && cell[e + 1, j] == c && Mathf.Approximately(floorY[e + 1, j], f)) e++;
                    float x0 = MX0 + i, x1 = MX0 + e + 1, z0 = MZ0 + j, z1 = MZ0 + j + 1;
                    if (c == Rock)
                    {
                        float rag = top + (Hash(i, j) - 0.5f) * 1.4f;
                        Block(m, rock[(i + j) % 3], x0, x1, bottom, rag, z0, z1).name = "Bluff";
                        if (Hash(j, i) < 0.35f) Shapes.Box(m, new Vector3(x1 - x0, 0.3f, 1f), moss, new Vector3((x0 + x1) * 0.5f, rag + 0.1f, (z0 + z1) * 0.5f));
                    }
                    else
                    {
                        Block(m, c == Grotto || c == Sky ? Shapes.Mat("#4E5A44") : floor, x0, x1, bottom, f, z0, z1).name = "Mine floor";
                        float ceil = CeilOf(c, f);
                        if (!float.IsInfinity(ceil)) Block(m, inner, x0, x1, ceil, top + (Hash(i, j) - 0.5f) * 1.4f, z0, z1).name = "Mine roof";
                    }
                    i = e + 1;
                }
            }
            MineDressing(m, F, S);
            MineOutside(m, F);
            Gloam(m, F);
        }

        // Timber frames up the incline, rails, a tipped ore cart, the old plank over the drop and a broken one.
        void MineDressing(Transform m, float F, float S)
        {
            var timber = Shapes.Mat("#5E4630"); var iron = Shapes.Mat("#4B4A4C", 0.5f, 0.3f);
            for (int j = 2; j <= 11; j += 3)
            {
                float f = floorY[9, j];
                var p = Cell(9f, j + 0.5f, f);
                Shapes.Box(m, new Vector3(0.18f, 2.5f, 0.18f), timber, p + new Vector3(0.12f, 1.25f, 0));
                Shapes.Box(m, new Vector3(0.18f, 2.5f, 0.18f), timber, p + new Vector3(1.88f, 1.25f, 0));
                Shapes.Box(m, new Vector3(2f, 0.18f, 0.2f), timber, p + new Vector3(1f, 2.5f, 0));
            }
            // rails up the incline: one tie per step
            for (int j = 1; j < 12; j++)
            {
                float f = floorY[9, j];
                Shapes.Box(m, new Vector3(1.2f, 0.06f, 0.16f), timber, Cell(10f, j + 0.5f, f + 0.03f));
            }
            // the ore cart, tipped on its side at the top of the incline
            var cart = Cell(7.2f, 12.8f, F);
            Shapes.Box(m, new Vector3(1.2f, 0.8f, 0.9f), iron, cart + new Vector3(0, 0.45f, 0), new Vector3(0, 20f, 72f), false);
            Shapes.Box(m, new Vector3(0.36f, 0.36f, 0.08f), iron, cart + new Vector3(0.6f, 0.2f, 0.55f), new Vector3(0, 20f, 0), false);
            // a few jade glints along the way, so a peek through the boards shows something green in the dark
            var glint = Shapes.Glow("#57D69A", 1.4f);
            var glints = new[] { new Vector3(9.05f, 4.5f, 0.5f), new Vector3(10.95f, 8.2f, 0.4f), new Vector3(6.5f, 12.05f, 0.7f), new Vector3(4.05f, 16f, 1.1f), new Vector3(5.95f, 22f, 0.6f) };
            foreach (var gp in glints)
            {
                int ci = Mathf.Clamp((int)gp.x, 0, MW - 1), cj = Mathf.Clamp((int)gp.y, 0, MD - 1);
                Shapes.Box(m, new Vector3(0.12f, 0.22f, 0.12f), glint, Cell(gp.x, gp.y, floorY[ci, cj] + gp.z), new Vector3(0, gp.y * 30f, 18f), false);
            }
            // the plank over the drop: 0.45 m wide, from the passage's lip to the far side
            Shapes.Box(m, new Vector3(0.45f, 0.16f, 3.6f), timber, Cell(4.35f, 19.5f, F - 0.08f), new Vector3(0, 0, 1.5f), true).name = "Old plank";
            // and the one that went: hanging by a rope from the far side, the rest at the bottom
            Shapes.Box(m, new Vector3(0.4f, 0.12f, 2.2f), timber, Cell(5.4f, 20.2f, F - 1.1f), new Vector3(62f, 0, 0), false);
            Shapes.Box(m, new Vector3(0.4f, 0.1f, 1.6f), timber, Cell(4.9f, 18.7f, S + 0.06f), new Vector3(0, 35f, 0), false);
            // a dead lantern on a nail by the drop
            Shapes.Box(m, new Vector3(0.22f, 0.3f, 0.22f), Shapes.Mat("#3E3E44", 0.4f, 0.4f), Cell(4.12f, 17.6f, F + 1.7f));
        }

        // The south face: the boards over the mouth with their gap, the warning sign, a lip of rock and two boulders
        // down to the ground; and the crack where the low way comes out on the east face.
        void MineOutside(Transform m, float F)
        {
            float f0 = floorY[9, 0];
            var plank = new[] { Shapes.Mat("#7A5A3A"), Shapes.Mat("#6B4E33"), Shapes.Mat("#86643F") };
            float z = MZ0 - 0.06f, xa = MX0 + 9f, xb = MX0 + 11f;
            // three planks right across the top half
            for (int k = 0; k < 3; k++)
                Shapes.Box(m, new Vector3(2.3f, 0.28f, 0.07f), plank[k % 3], new Vector3((xa + xb) * 0.5f, f0 + 1.7f + k * 0.34f, z), new Vector3(0, 0, (k - 1) * 3f), true);
            // and four only across the left half, so there's a gap 1 m wide and 1.5 m high: crouch (C) to get through
            for (int k = 0; k < 4; k++)
                Shapes.Box(m, new Vector3(1.1f, 0.26f, 0.07f), plank[(k + 1) % 3], new Vector3(xa + 0.5f, f0 + 0.2f + k * 0.34f, z), new Vector3(0, 0, (k % 2 == 0 ? 2f : -2f)), true);
            Shapes.Sign(m, "KEEP OUT\nshaft unsafe", new Vector3((xa + xb) * 0.5f, f0 + 2.08f, z - 0.08f), 0, 1.7f, 0.56f, "#D9C49A", "#7A1E12");
            // the lip in front of the mouth, then two boulders stepping down to the ground
            float g = Terra.H((xa + xb) * 0.5f, MZ0 - 1.5f);
            Block(m, Shapes.Mat("#7C7A72"), xa - 1f, xb + 1f, g - 1f, f0, MZ0 - 2.4f, MZ0).name = "Mouth lip";
            var bould = Shapes.Mat("#86847A");
            float bx = xb + 1.6f, bz = MZ0 - 2.8f, bt = f0 - 0.75f;
            for (int k = 0; k < 3 && bt > Terra.H(bx, bz) + 0.3f; k++)
            {
                float gh = Terra.H(bx, bz) - 0.6f;
                Shapes.Box(m, new Vector3(1.6f, bt - gh, 1.5f), bould, new Vector3(bx, (bt + gh) * 0.5f, bz), new Vector3(0, 12f + k * 23f, 0), true).name = "Boulder";
                bx += 1.5f; bz -= 0.9f; bt -= 0.75f;
            }
            // the warning, where the path up to the ridge's north end passes below
            Shapes.Post(m, "DANGER\nHollin's Dig: closed\nKEEP OUT", Terra.At(MX0 + 13.5f, MZ0 - 5f), 200f, 2.6f);
            // the crack in the east face where the low way comes out (one-way: it's well above the ground)
            var crackAt = Cell(MW + 0.05f, 19.5f, MineS + 1f);
            Shapes.Box(m, new Vector3(0.05f, 2f, 0.06f), Shapes.Mat("#3E4A33"), crackAt + new Vector3(0, 0, -0.48f));
            Shapes.Box(m, new Vector3(0.05f, 1.6f, 0.06f), Shapes.Mat("#4F7A3A"), crackAt + new Vector3(0, 0.1f, 0.45f));
        }

        // The Gloam: a grotto under a hole in the bluff's top. Moss, ferns and jade crystals, a soft green light
        // that's always on, motes drifting in the daylight from the hole, and two gloamjade trees.
        void Gloam(Transform m, float F)
        {
            var g = new GameObject("The Gloam").transform; g.SetParent(m, false);
            TreeRoot.MakeAt(g, JadeAt, WoodKind.Jade);
            var small = TreeRoot.MakeAt(g, Jade2At, WoodKind.Jade);
            small.transform.localScale = Vector3.one * 0.85f;
            // dust and spores drifting in the daylight that falls through the sky hole
            var mote = Shapes.Glow("#F2F6E0", 1.6f);
            for (int k = 0; k < 10; k++)
                Shapes.Box(g, Vector3.one * 0.07f, mote, Cell(5.3f + Hash(k, 11f) * 2.4f, 27.3f + Hash(k, 12f) * 2.4f, F + 1.5f + Hash(k, 13f) * 5f)).AddComponent<Firefly>().seed = k * 1.9f;
            var crystal = new[] { Shapes.Glow("#57D69A", 1.6f), Shapes.Glow("#2FB27A", 1.3f), Shapes.Glow("#9AF0C4", 1.8f) };
            var fern = Shapes.Mat("#3F7A3A");
            for (int k = 0; k < 26; k++)
            {
                float i = 1.4f + Hash(k, 1f) * 11.2f, j = 24.4f + Hash(k, 2f) * 8.2f;
                var p = Cell(i, j, F);
                if (Flat(p, JadeAt) < 1.6f || Flat(p, Jade2At) < 1.4f || (i > 3.5f && i < 6.5f && j < 26.5f)) continue;
                bool wall = i < 2.2f || i > 12.2f || j > 31.8f;
                if (k % 3 == 0 || wall)
                {
                    float h = 0.4f + Hash(k, 3f) * 0.9f;
                    Shapes.Box(g, new Vector3(0.22f, h, 0.22f), crystal[k % 3], p + Vector3.up * h * 0.45f, new Vector3(Hash(k, 4f) * 30f - 15f, Hash(k, 5f) * 90f, Hash(k, 6f) * 30f - 15f), false);
                }
                else
                    for (int f = 0; f < 3; f++)
                        Shapes.Box(g, new Vector3(0.12f, 0.03f, 0.7f), fern, p + Vector3.up * 0.2f, new Vector3(-30f, Hash(k, f) * 360f, 0), false);
            }
            // vines down the sky hole's sides
            var vine = Shapes.Mat("#4F7A3A");
            for (int k = 0; k < 10; k++)
            {
                float len = 2f + Hash(k, 7f) * 4f;
                bool xside = k % 2 == 0;
                var p = xside ? Cell(k % 4 < 2 ? 5.04f : 7.96f, 27.2f + Hash(k, 8f) * 2.6f, MineTop - len * 0.5f) : Cell(5.2f + Hash(k, 8f) * 2.6f, k % 4 < 2 ? 27.04f : 29.96f, MineTop - len * 0.5f);
                Shapes.Box(g, new Vector3(xside ? 0.05f : 0.2f, len, xside ? 0.2f : 0.05f), vine, p);
            }
            var lg = new GameObject("Gloamlight");
            lg.transform.SetParent(g, false);
            lg.transform.position = Cell(7f, 28.5f, F + 5f);
            gloamLight = lg.AddComponent<Light>();
            gloamLight.type = LightType.Point; gloamLight.range = 13f; gloamLight.color = Shapes.Hex("#7FE8B0"); gloamLight.intensity = 1.1f; gloamLight.shadows = LightShadows.None;
        }

        void BuildBrink(Transform parent)
        {
            var b = new GameObject("The Brink").transform; b.SetParent(parent, false);
            // clear the frostpines that stood on the wall's foot here (North built them a moment ago)
            foreach (var t in Object.FindObjectsByType<TreeRoot>(FindObjectsSortMode.None))
            {
                var p = t.transform.position;
                if (p.x > 40f && p.x < CX1 + 4f && p.z > 328f) { t.gameObject.SetActive(false); Object.Destroy(t.gameObject); }
            }
            var stone = new[] { Shapes.Mat("#8C8F93"), Shapes.Mat("#7E8186"), Shapes.Mat("#969AA0") };
            var snow = Shapes.Mat("#F4F8FA");
            crack = Shapes.Mat("#2F3034");
            int n = 0;
            foreach (var l in Ledges)
            {
                float front = l.z - 1.0f, back = l.z + 0.6f;
                float gy = Terra.H(l.x, front) - 0.4f;
                var at = new Vector3(l.x, (l.top + gy) * 0.5f, (front + back) * 0.5f);
                var go = Shapes.Box(b, new Vector3(1.3f, l.top - gy, back - front), l.rotten ? Shapes.Mat("#A3A29A") : stone[n % 3], at, new Vector3(0, (Hash(n, 1f) - 0.5f) * 8f, 0), true);
                go.name = l.rotten ? "Rotten ledge" : "Ledge";
                if (l.rotten)
                {
                    // dark cracks across its top, if you look
                    Shapes.Box(go.transform, new Vector3(0.9f, 0.02f, 0.03f), crack, new Vector3(0.05f, 0.5f, -0.1f), new Vector3(0, 30f, 0), false);
                    Shapes.Box(go.transform, new Vector3(0.6f, 0.02f, 0.03f), crack, new Vector3(-0.1f, 0.5f, 0.15f), new Vector3(0, -40f, 0), false);
                    var cr = go.AddComponent<Crumble>();
                    cr.top = l.top;
                }
                else
                    Shapes.Box(b, new Vector3(1.1f, 0.12f, 0.9f), snow, new Vector3(l.x, l.top + 0.05f, front + 0.55f), new Vector3(0, (Hash(n, 1f) - 0.5f) * 8f, 0), false);
                n++;
            }
            // the crag: a sheer block of dark rock at the top of the wall, snow on its top
            float T = CragTop, low = 99f;
            for (float x = CX0; x <= CX1; x += 1f) low = Mathf.Min(low, Terra.H(x, CZ0));
            Block(b, Shapes.Mat("#5E6168"), CX0, CX1, low - 1f, T, CZ0, CZ1).name = "The Brink";
            Shapes.Box(b, new Vector3(CX1 - CX0 - 0.4f, 0.14f, CZ1 - CZ0 - 0.3f), snow, new Vector3((CX0 + CX1) * 0.5f, T + 0.05f, (CZ0 + CZ1) * 0.5f));
            Shapes.Box(b, new Vector3(1.6f, 1.1f, 1.3f), stone[1], new Vector3(CX1 - 1.4f, T + 0.5f, CZ1 - 1.2f), new Vector3(8f, 30f, 4f), true);
            TreeRoot.MakeAt(b, BrinkTree1, WoodKind.Brink);
            TreeRoot.MakeAt(b, BrinkTree2, WoodKind.Brink);
            // someone got here before you: a stump with a rusted axe head still in it
            var st = new Vector3(CX0 + 1.6f, T, CZ0 + 1.4f);
            Shapes.Box(b, new Vector3(0.7f, 0.5f, 0.7f), Shapes.Mat("#3E3530"), st + Vector3.up * 0.25f, new Vector3(0, 20f, 0), true);
            Shapes.Box(b, new Vector3(0.06f, 0.26f, 0.34f), Shapes.Mat("#7A4A2A", 0.4f, 0.2f), st + new Vector3(0, 0.58f, 0), new Vector3(0, 20f, 70f), false);
            // the cairn at the foot of the wall
            var c = CairnAt;
            for (int k = 0; k < 4; k++)
                Shapes.Box(b, new Vector3(1.1f - k * 0.2f, 0.4f, 1f - k * 0.2f), stone[k % 3], c + new Vector3(0, 0.2f + k * 0.38f, 0), new Vector3(0, k * 33f, 0), k == 0);
            Shapes.Post(b, "TURN BACK\nthe north wall\nkeeps what falls", c + new Vector3(1.6f, 0, -0.6f), 180f, 2.6f);
        }

        // ---------- while you play ----------
        float checkT;

        void Awake() { I = this; }

        void Update()
        {
            var p = Player.I; var gs = GameState.I;
            if (p == null || gs == null || !Hud.Started) return;
            if (gloamLight != null) gloamLight.intensity = 0.9f + 0.15f * Mathf.Sin(Time.time * 0.7f);
            checkT -= Time.deltaTime;
            if (checkT > 0f) return;
            checkT = 0.25f;
            var pp = p.transform.position;
            if (!gs.Has("seen_gloam") && InGloam(pp))
                Discover(gs, "seen_gloam", "The Gloam!", "You shouldn't be down here... but gloamjade grows in the light from the roof. +30 rep. It's on your map (M) and in your Woodbook (J)", JadeAt);
            if (!gs.Has("seen_brink") && OnBrink(pp))
                Discover(gs, "seen_brink", "The Brink!", "The top of the world, and brinkgold growing on it. +30 rep. It's on your map (M) and in your Woodbook (J)", BrinkTree1);
        }

        void Discover(GameState gs, string flag, string shout, string toast, Vector3 tree)
        {
            gs.flags.Add(flag);
            gs.rep += 30;
            gs.Shout(shout);
            gs.Toast(toast);
            gs.toastT = 6.5f;
            Sfx.Play("chime");
            for (int i = 0; i < 12; i++) FX.Sparkle(tree + new Vector3(0, 2f + i * 0.35f, 0));
        }

        static float Flat(Vector3 a, Vector3 b) { return new Vector2(a.x - b.x, a.z - b.z).magnitude; }
    }

    // A rotten ledge on the north wall: stand on it and it creaks, shakes, then drops away. It's back a while later.
    public class Crumble : MonoBehaviour
    {
        public float top;
        float onT, goneT, fallT = -1f;
        Vector3 home;
        Collider col;
        Renderer[] rends;
        const float Warn = 0.6f, Give = 1.3f, Back = 15f;

        void Start() { home = transform.position; col = GetComponent<Collider>(); rends = GetComponentsInChildren<Renderer>(); }

        bool Standing(Vector3 p)
        {
            var lp = transform.InverseTransformPoint(p);   // the box is 1 x 1 x 1 in its own space
            return Mathf.Abs(lp.x) < 0.6f && Mathf.Abs(lp.z) < 0.6f && p.y > top - 0.15f && p.y < top + 0.45f;
        }

        void Update()
        {
            var pl = Player.I;
            if (pl == null) return;
            var pp = pl.transform.position;
            if (fallT >= 0f)
            {
                // falling away, then gone, then back once you're clear of it
                fallT += Time.deltaTime;
                if (fallT < 1.2f) transform.position = home + Vector3.down * (fallT * fallT * 6f);
                else if (rends[0].enabled) foreach (var r in rends) r.enabled = false;
                goneT += Time.deltaTime;
                if (goneT > Back && Vector3.Distance(pp, home) > 3f)
                {
                    transform.position = home; fallT = -1f; goneT = 0f; onT = 0f;
                    col.enabled = true; foreach (var r in rends) r.enabled = true;
                    FX.Dust(home + Vector3.up * 0.5f, 0.5f);
                }
                return;
            }
            if (Standing(pp)) onT += Time.deltaTime; else onT = Mathf.Max(0f, onT - Time.deltaTime * 2f);
            if (onT > Warn)
            {
                if (onT - Time.deltaTime <= Warn) { Sfx.Play("creak", 0.6f); if (GameState.I != null && GameState.I.toastT <= 0f) GameState.I.Toast("The ledge groans under you..."); }
                transform.position = home + new Vector3(Mathf.Sin(Time.time * 70f), 0, Mathf.Cos(Time.time * 63f)) * 0.03f;
            }
            if (onT > Give)
            {
                fallT = 0f; goneT = 0f;
                col.enabled = false;
                Sfx.Play("crash", 0.7f);
                Player.Shake(0.15f);
                for (int i = 0; i < 4; i++) FX.Dust(home + Random.insideUnitSphere * 0.6f, 0.6f);
            }
        }
    }
}
