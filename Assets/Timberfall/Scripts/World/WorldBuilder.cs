using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // Builds Mossbottom Meadow from code: ground, road, trees, your plot, Fennick & Bram's shop,
    // the Timber Exchange (roller conveyor + Tally Mill), the Whistlecliff gate, the handcart and you.
    public static class WorldBuilder
    {
        public static void Build(Transform root)
        {
            Random.InitState(20261205);
            var sys = new GameObject("Systems");
            sys.transform.SetParent(root, false);
            var gs = sys.AddComponent<GameState>();
            sys.AddComponent<FX>();
            sys.AddComponent<Sfx>();
            sys.AddComponent<Hud>();
            sys.AddComponent<Wind>();
            sys.AddComponent<RoadEvents>();
            sys.AddComponent<DayNight>();

            Lighting(root);
            Terra.Build(root);
            Sky(root);
            Plot(root);
            Gate(root);
            Shop(root, gs);
            Yard(root, gs);
            Trees(root);
            RidgeTop(root);
            Bog(root);

            Shapes.Post(root, "TIMBER EXCHANGE >>", Terra.At(-2, Terra.RZ(-2) - 3.8f), 0, 2.8f);
            Shapes.Post(root, "YOUR PLOT v", Terra.At(Terra.LX - 3.4f, Terra.RZ(Terra.LX) - 3.8f), 0, 2.4f);

            // the handcart, with a starter load of three pine logs
            var cart = Vehicle.Create(false, Terra.At(-2.5f, -9f) + Vector3.up * 0.2f, -30f);
            gs.cart = cart;
            for (int i = 0; i < 3; i++)
            {
                float z = i == 0 ? -0.42f : i == 1 ? 0.42f : 0f, y = i == 2 ? 0.7f : 0f;
                var rot = cart.transform.rotation * Quaternion.Euler(0, 0, -90f);
                var log = WoodSegment.Create(null, cart.transform.TransformPoint(-1.55f, 1.55f + y, z), rot, 3.1f, 0.7f, WoodKind.Pine, false, 0);
                log.transform.SetParent(null, true);
                log.gameObject.AddComponent<WoodPiece>().Init();
            }

            // Clementine, the old pickup, broken down beside the plot lane until Bram fixes her up
            float tx = Terra.LX + 4.4f, tz = Terra.RZ(Terra.LX) - 9f;
            foreach (var t in Object.FindObjectsByType<TreeRoot>(FindObjectsSortMode.None))
                if (new Vector2(t.transform.position.x - tx, t.transform.position.z - tz).magnitude < 4f) Object.Destroy(t.gameObject);
            gs.truck = Engine.Create(Engine.Model.Pickup, Terra.At(tx, tz) + Vector3.up * 0.4f, -90f);
            gs.truck.engine.SetBroken(true);

            // delivery drop-offs and the neighbours' buildings (clears a few trees, uses no random numbers)
            Deliveries.Build(root);

            // the bluff of Hollin's Dig (v0.24) stands where a few ridge birches did (uses no random numbers)
            Secrets.ClearValleyTrees();

            // a few rare trees, picked without touching the random numbers the forest was built from
            Oddities.Seed(new Vector2(tx, tz), 4f);

            // Cinderpeak and the Cinder basin, east through Cinder Pass (v0.18). Its own random numbers, so
            // everything above comes out exactly as before.
            var keep = Random.state;
            Random.InitState(20261218);
            Volcano.Build(root);
            // Starfall Hollow, the secret glade on the north hill (v0.19), likewise with its own random numbers
            Random.InitState(20261219);
            Hollow.Build(root);
            // the north (v0.21): Puffcap Woods and Frostpine Heights up the Northway, likewise
            Random.InitState(20261221);
            North.Build(root);
            // two places you probably shouldn't be (v0.24): Hollin's Dig on the ridge and the Brink up the north wall
            Random.InitState(20261224);
            Secrets.Build(root);
            Random.state = keep;

            Player.Create(Terra.At(-6f, -13f) + Vector3.up * 0.3f, 15f);

            // Biscuit, asleep on a blanket just outside the plot gate
            Dog.Create(Terra.At(Terra.PX + 3.5f, Terra.PZ + Terra.PD + 2.5f));

            Edges(root);
        }

        // The edge of the world. The west end of the main road used to run straight off the map, and you could
        // walk up the valley walls and fall off the edge. Now a rockslide closes the west end of the road and
        // invisible walls stand at the very edge, which since v0.18 takes in the Cinder basin to the east (the
        // east end of the road goes through Cinder Pass to Cinder Camp). Uses no random numbers.
        static void Edges(Transform root)
        {
            var e = new GameObject("World edge").transform; e.SetParent(root, false);
            // since v0.21 the world is an L: the valley and the north on the west side, the Cinder basin to the east
            float w = Terra.MaxX - Terra.MinX, cx = (Terra.MinX + Terra.MaxX) * 0.5f;
            float wz = Terra.NorthMaxZ - Terra.MinZ, wzc = (Terra.NorthMaxZ + Terra.MinZ) * 0.5f;
            float ez = Terra.EastMaxZ - Terra.MinZ, ezc = (Terra.EastMaxZ + Terra.MinZ) * 0.5f;
            float nx0 = Terra.MinX, nx1 = Terra.EastX, ncx = (nx0 + nx1) * 0.5f;
            float nz = Terra.NorthMaxZ - Terra.NorthZ, nzc = (Terra.NorthMaxZ + Terra.NorthZ) * 0.5f;
            EdgeWall(e, new Vector3(Terra.MinX - 1f, 50f, wzc), new Vector3(2f, 200f, wz + 4f));                       // west, the whole way up
            EdgeWall(e, new Vector3(cx, 50f, Terra.MinZ - 1f), new Vector3(w + 4f, 200f, 2f));                         // south
            EdgeWall(e, new Vector3(Terra.MaxX + 1f, 50f, ezc), new Vector3(2f, 200f, ez + 4f));                       // the basin's east
            EdgeWall(e, new Vector3((Terra.EastX + Terra.MaxX) * 0.5f, 50f, Terra.EastMaxZ + 1f), new Vector3(Terra.MaxX - Terra.EastX + 4f, 200f, 2f));   // the basin's north
            EdgeWall(e, new Vector3(nx1 + 1f, 50f, nzc), new Vector3(2f, 200f, nz + 4f));                             // the north's east
            EdgeWall(e, new Vector3(ncx, 50f, Terra.NorthMaxZ + 1f), new Vector3(nx1 - nx0 + 4f, 200f, 2f));          // the north's far end
            Rockslide(e, -116.5f, "ROAD CLOSED\nrockslide · turn back");
        }

        static void EdgeWall(Transform parent, Vector3 centre, Vector3 size)
        {
            var w = new GameObject("Edge wall"); w.transform.SetParent(parent, false);
            w.transform.position = centre;
            var c = w.AddComponent<BoxCollider>(); c.size = size;
        }

        static float Hash(float a, float b) { float v = Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.5453f; return v - Mathf.Floor(v); }

        static void Rockslide(Transform parent, float x, string sign)
        {
            var r = new GameObject("Rockslide").transform; r.SetParent(parent, false);
            float rz = Terra.RZ(x);
            var greys = new[] { Shapes.Mat("#8C8F93"), Shapes.Mat("#73777C"), Shapes.Mat("#A3A096") };
            int k = 0;
            for (int row = 0; row < 3; row++)
                for (float z = -7f; z <= 7f; z += 1.75f, k++)
                {
                    float s = 1.4f + 1.6f * Hash(x + row, z), ox = (row - 1) * 1.6f + (Hash(z, x) - 0.5f) * 0.8f;
                    var at = Terra.At(x + ox, rz + z + (Hash(row, z) - 0.5f) * 0.6f);
                    float lift = row == 1 ? 0.75f : 0.35f;
                    Shapes.Box(r, new Vector3(s, s * 0.8f, s * 1.1f), greys[k % 3], at + Vector3.up * s * lift,
                        new Vector3(Hash(k, 1) * 40f - 20f, Hash(k, 2) * 90f, Hash(k, 3) * 40f - 20f), true);
                }
            float sx = x + (x < 0 ? 4.5f : -4.5f);
            Shapes.Post(r, sign, Terra.At(sx, rz - 3.6f), 90f, 3f);
        }

        static void Lighting(Transform root)
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(root, false);
            sun.type = LightType.Directional;
            sun.color = Shapes.Hex("#FFD39A");
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sun.transform.rotation = Quaternion.Euler(48f, -35f, 0);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Shapes.Hex("#FBE7B5") * 0.85f;
            RenderSettings.ambientEquatorColor = Shapes.Hex("#E8D3A8") * 0.7f;
            RenderSettings.ambientGroundColor = Shapes.Hex("#6E8F5E") * 0.6f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Shapes.Hex("#F4D6A6");
            RenderSettings.fogStartDistance = 40f;
            RenderSettings.fogEndDistance = 170f;
            QualitySettings.shadowDistance = 90f;
        }

        static void Sky(Transform root)
        {
            var sky = new GameObject("Sky and hills").transform; sky.SetParent(root, false);
            var cloud = Shapes.Mat("#FFF8EC");
            for (int i = 0; i < 16; i++)
            {
                var c = new GameObject("Cloud").transform; c.SetParent(sky, false);
                c.position = new Vector3(Random.Range(-120f, 120f), Random.Range(38f, 50f), Random.Range(-120f, 120f));
                for (int k = 0; k < 3; k++)
                    Shapes.Box(c, new Vector3(Random.Range(6f, 14f), 1.6f, Random.Range(5f, 9f)), cloud, new Vector3(Random.Range(-5f, 5f), 0, Random.Range(-3f, 3f)));
            }
            for (int i = 0; i < 26; i++)
            {
                float a = i / 26f * Mathf.PI * 2f, r = 128f + Random.Range(0f, 12f), s = Random.Range(22f, 34f);
                float turn = Random.Range(0f, 90f);   // (drawn in the same order as ever, so the forest doesn't move)
                if (Mathf.Cos(a) * r > 95f) continue;   // the Cinder basin lies east now: no backdrop hills there
                if (Mathf.Sin(a) * r > 95f) continue;   // and the north (v0.21) lies north
                if (new Vector2(Mathf.Cos(a) * r - Terra.HX, Mathf.Sin(a) * r - Terra.HZ).magnitude < 55f) continue;   // nor poking into Starfall Hollow
                var h = Shapes.Box(sky, Vector3.one * s, Shapes.Mat(i % 2 == 0 ? "#B7BFA0" : "#9FB088"), new Vector3(Mathf.Cos(a) * r, 2f, Mathf.Sin(a) * r));
                h.transform.rotation = Quaternion.Euler(0, turn, 0) * Quaternion.Euler(45f, 0, 45f);
            }
        }

        static void Plot(Transform root)
        {
            var plot = new GameObject("Your plot").transform; plot.SetParent(root, false);
            plot.position = new Vector3(Terra.PX, Terra.PlotY, Terra.PZ);
            var bark = Shapes.Mat("#7A4E2D");
            float W = Terra.PW, D = Terra.PD;
            for (float x = -W; x <= W + 0.01f; x += 1.5f)
                foreach (var z in new[] { -D, D })
                {
                    if (z > 0 && Mathf.Abs(x) < 2.5f) continue;
                    Shapes.Box(plot, new Vector3(0.16f, 0.9f, 0.16f), bark, new Vector3(x, 0.45f, z), Vector3.zero, true);
                }
            for (float z = -D; z <= D + 0.01f; z += 1.5f)
                foreach (var x in new[] { -W, W })
                    Shapes.Box(plot, new Vector3(0.16f, 0.9f, 0.16f), bark, new Vector3(x, 0.45f, z), Vector3.zero, true);
            Shapes.Box(plot, new Vector3(W * 2, 0.1f, 0.08f), bark, new Vector3(0, 0.7f, -D));
            Shapes.Box(plot, new Vector3(W - 2.5f, 0.1f, 0.08f), bark, new Vector3(-(W + 2.5f) / 2f, 0.7f, D));
            Shapes.Box(plot, new Vector3(W - 2.5f, 0.1f, 0.08f), bark, new Vector3((W + 2.5f) / 2f, 0.7f, D));
            foreach (var x in new[] { -W, W }) Shapes.Box(plot, new Vector3(0.08f, 0.1f, D * 2), bark, new Vector3(x, 0.7f, 0));
            Shapes.Box(plot, new Vector3(0.16f, 1.6f, 0.16f), bark, new Vector3(-4f, 0.8f, D + 0.3f));
            Shapes.Sign(plot, "YOUR PLOT\nplace machines here", new Vector3(-4f, 1.7f, D + 0.45f), 180f, 2.8f, 0.9f);
            Grindstone.Build(plot, new Vector3(-W + 1.1f, 0, D - 1.1f), 0f);   // v0.23: a grindstone of your own
        }

        static void Gate(Transform root)
        {
            var g = new GameObject("Whistlecliff gate").transform; g.SetParent(root, false);
            var bark = Shapes.Mat("#7A4E2D");
            float gx = Terra.GATE, rz = Terra.RZ(gx);
            for (float z = -95f; z <= 95f; z += 3f)
            {
                if (Mathf.Abs(z - rz) < 3.5f) continue;
                Shapes.Box(g, new Vector3(0.25f, 1.4f, 0.25f), bark, Terra.At(gx, z) + Vector3.up * 0.7f);
                Shapes.Box(g, new Vector3(0.1f, 0.12f, 3f), bark, Terra.At(gx, z + 1.5f) + Vector3.up * 1.1f);
            }
            var arm = new GameObject("Barrier").transform; arm.SetParent(g, false);
            arm.position = Terra.At(gx, rz - 3.2f) + Vector3.up * 1.1f;
            for (int k = 0; k < 6; k++)
                Shapes.Box(arm, new Vector3(0.18f, 0.18f, 1f), Shapes.Mat(k % 2 == 0 ? "#C0392B" : "#FFF8EC"), new Vector3(0, 0, 0.5f + k));
            arm.gameObject.AddComponent<GateArm>();
            Shapes.Post(g, "WHISTLECLIFF RIDGE\nopens at Rank 1", Terra.At(gx + 2f, rz - 5f), 90f, 3.2f);
        }

        static Transform Fox(Transform parent, string shirt)
        {
            var f = new GameObject("Fennick").transform; f.SetParent(parent, false);
            var fur = Shapes.Mat("#D9772B"); var cream = Shapes.Mat("#F6E7CF"); var s = Shapes.Mat(shirt); var dark = Shapes.Mat("#2A1F18");
            Shapes.Box(f, new Vector3(0.8f, 0.9f, 0.55f), s, new Vector3(0, 1f, 0));
            Shapes.Box(f, new Vector3(0.5f, 0.55f, 0.08f), cream, new Vector3(0, 0.98f, 0.29f));
            Shapes.Box(f, new Vector3(0.7f, 0.6f, 0.6f), fur, new Vector3(0, 1.72f, 0));
            Shapes.Box(f, new Vector3(0.3f, 0.22f, 0.3f), cream, new Vector3(0, 1.62f, 0.42f));
            Shapes.Box(f, new Vector3(0.18f, 0.3f, 0.1f), Shapes.Mat("#B5503A"), new Vector3(-0.22f, 2.14f, 0));
            Shapes.Box(f, new Vector3(0.18f, 0.3f, 0.1f), Shapes.Mat("#B5503A"), new Vector3(0.22f, 2.14f, 0));
            Shapes.Box(f, new Vector3(0.08f, 0.08f, 0.04f), dark, new Vector3(-0.17f, 1.8f, 0.31f));
            Shapes.Box(f, new Vector3(0.08f, 0.08f, 0.04f), dark, new Vector3(0.17f, 1.8f, 0.31f));
            Shapes.Box(f, new Vector3(0.24f, 0.55f, 0.26f), Shapes.Mat("#5A3A24"), new Vector3(-0.2f, 0.28f, 0));
            Shapes.Box(f, new Vector3(0.24f, 0.55f, 0.26f), Shapes.Mat("#5A3A24"), new Vector3(0.2f, 0.28f, 0));
            Shapes.Box(f, new Vector3(0.3f, 0.3f, 0.9f), fur, new Vector3(0, 0.85f, -0.6f));
            f.gameObject.AddComponent<Bobber>();
            return f;
        }

        static Transform Beaver(Transform parent)
        {
            var b = new GameObject("Marrow").transform; b.SetParent(parent, false);
            var brn = Shapes.Mat("#7A5232"); var bel = Shapes.Mat("#D8B58A");
            Shapes.Box(b, new Vector3(0.9f, 1f, 0.7f), brn, new Vector3(0, 0.85f, 0));
            Shapes.Box(b, new Vector3(0.6f, 0.6f, 0.1f), bel, new Vector3(0, 0.8f, 0.36f));
            Shapes.Box(b, new Vector3(0.75f, 0.62f, 0.62f), brn, new Vector3(0, 1.65f, 0));
            Shapes.Box(b, new Vector3(0.36f, 0.24f, 0.24f), bel, new Vector3(0, 1.55f, 0.38f));
            Shapes.Box(b, new Vector3(0.16f, 0.14f, 0.06f), Shapes.Mat("#FFF8EC"), new Vector3(0, 1.4f, 0.5f));
            Shapes.Box(b, new Vector3(0.16f, 0.16f, 0.1f), brn, new Vector3(-0.26f, 2.02f, 0));
            Shapes.Box(b, new Vector3(0.16f, 0.16f, 0.1f), brn, new Vector3(0.26f, 2.02f, 0));
            Shapes.Box(b, new Vector3(0.25f, 0.45f, 0.25f), brn, new Vector3(-0.22f, 0.22f, 0));
            Shapes.Box(b, new Vector3(0.25f, 0.45f, 0.25f), brn, new Vector3(0.22f, 0.22f, 0));
            Shapes.Box(b, new Vector3(0.5f, 0.1f, 1f), Shapes.Mat("#4A3426"), new Vector3(0, 0.25f, -0.75f));
            b.gameObject.AddComponent<Bobber>();
            return b;
        }

        public static void Roof(Transform parent, float w, float d, float y, Material m)
        {
            float half = d / 2f, h = d * 0.32f, len = Mathf.Sqrt(half * half + h * h) + 0.25f, a = Mathf.Atan2(h, half) * Mathf.Rad2Deg;
            Shapes.Box(parent, new Vector3(w + 0.5f, 0.22f, len), m, new Vector3(0, y + h / 2f, half / 2f), new Vector3(a, 0, 0), false);
            Shapes.Box(parent, new Vector3(w + 0.5f, 0.22f, len), m, new Vector3(0, y + h / 2f, -half / 2f), new Vector3(-a, 0, 0), false);
            Shapes.Box(parent, new Vector3(w - 0.1f, h * 0.9f, d * 0.5f), Shapes.Mat("#C99B62"), new Vector3(0, y + h * 0.45f, 0));
        }

        static void Shop(Transform root, GameState gs)
        {
            var s = new GameObject("Fennick & Bram's shop").transform; s.SetParent(root, false);
            s.position = Terra.At(16f, -6f);
            s.eulerAngles = new Vector3(0, 23f, 0);
            Shapes.Box(s, new Vector3(6f, 3.4f, 4.5f), Shapes.Mat("#9C6B3E"), new Vector3(0, 1.7f, 0), Vector3.zero, true);
            Roof(s, 6f, 4.5f, 3.4f, Shapes.Mat("#B5503A"));
            Shapes.Box(s, new Vector3(1.4f, 2.2f, 0.1f), Shapes.Mat("#5A3A24"), new Vector3(1.6f, 1.1f, -2.28f));
            Shapes.Box(s, new Vector3(2.4f, 1.1f, 0.9f), Shapes.Mat("#C99B62"), new Vector3(-1f, 0.55f, -3.6f), Vector3.zero, true);
            Shapes.Sign(s, "FENNICK & BRAM\nTOOLS · MACHINES", new Vector3(0, 2.85f, -2.35f), 0, 4.4f, 1f);
            Shapes.Box(s, new Vector3(0.35f, 0.4f, 0.35f), Shapes.Mat("#F7C66B"), new Vector3(-1.4f, 2.6f, -2.4f));
            var saw = Shapes.Cyl(s, 1.1f, 0.08f, Shapes.Mat("#C9CDC8", 0.4f, 0.5f), new Vector3(3.4f, 1.4f, -1.2f), new Vector3(90, 0, 0));
            saw.AddComponent<Spinner>().speed = new Vector3(0, 400f, 0);
            var f = Fox(s, "#6A8F4E");
            f.localPosition = new Vector3(-1f, 0, -2.9f);
            f.localEulerAngles = new Vector3(0, 180f, 0);
            gs.shopPoint = s.TransformPoint(-1f, 0, -4.7f);
            CommissionBoard.Build(s, new Vector3(-4.6f, 0, -3.2f), -20f);
            Grindstone.Build(s, new Vector3(3.3f, 0, -3.6f), 90f);   // v0.23: sharpen your axe here (R)
        }

        static void Yard(Transform root, GameState gs)
        {
            var y = new GameObject("Timber Exchange").transform; y.SetParent(root, false);
            y.position = Terra.At(Terra.YX, Terra.YZ);
            y.eulerAngles = new Vector3(0, -Mathf.Atan(Terra.RoadSlope(Terra.YX)) * Mathf.Rad2Deg, 0);
            const float CL = 10f, CW = 2.4f, CZ0 = 3.8f;
            var belt = Conveyor.Build(y, new Vector3(0, 0, CZ0), CL, CW, 1.05f, 0.85f);
            TallyMill.Build(y, new Vector3(0, 0, CZ0 + CL + 2.3f), belt, CW);
            gs.dockPoint = belt.transform.position;
            gs.beltDir = belt.Dir;

            var office = new GameObject("Office").transform; office.SetParent(y, false);
            office.localPosition = new Vector3(-8f, 0, 9f); office.localEulerAngles = new Vector3(0, 15f, 0);
            Shapes.Box(office, new Vector3(6f, 3.2f, 4f), Shapes.Mat("#9C6B3E"), new Vector3(0, 1.6f, 0), Vector3.zero, true);
            Roof(office, 6f, 4f, 3.2f, Shapes.Mat("#E0A23B"));
            Shapes.Sign(office, "TIMBER EXCHANGE", new Vector3(0, 2.6f, -2.1f), 0, 5f, 0.8f);
            Shapes.Box(office, new Vector3(2.4f, 1f, 0.1f), Shapes.Mat("#3B2E24"), new Vector3(-1f, 1.6f, -2.03f));

            var pine = Shapes.Mat("#6B4A2E");
            foreach (var p in new[] { new Vector2(7f, 8f), new Vector2(7f, 11.5f) })
                for (int k = 0; k < 5; k++)
                    Shapes.Box(y, new Vector3(0.66f, 0.66f, 3.2f), pine, new Vector3(p.x + (k % 3 - 1) * 0.74f, 0.33f + (k / 3) * 0.64f, p.y), Vector3.zero, true);
            var bark = Shapes.Mat("#7A4E2D");
            for (int k = -5; k <= 5; k++) Shapes.Box(y, new Vector3(0.18f, 1f, 0.18f), bark, new Vector3(k * 1.8f, 0.5f, 21f));
            Shapes.Box(y, new Vector3(18f, 0.14f, 0.1f), bark, new Vector3(0, 0.75f, 21f));

            var m = Beaver(y);
            m.localPosition = new Vector3(2.6f, 0, 4.4f);
            m.localEulerAngles = new Vector3(0, -120f, 0);
            Shapes.Box(y, new Vector3(0.18f, 2.2f, 0.18f), bark, new Vector3(-2.3f, 1.1f, CZ0 + 0.2f));
            Shapes.Sign(y, "SELL HERE\npush wood onto\nthe rollers", new Vector3(-2.3f, 2.2f, CZ0), 0, 1.9f, 1.3f);
        }

        static void Trees(Transform root)
        {
            var parent = new GameObject("Forest").transform; parent.SetParent(root, false);
            var avoid = new List<Vector3>
            {
                new Vector3(-6, -12, 7), new Vector3(-2, -8, 5), new Vector3(Terra.PX, Terra.PZ, 14), new Vector3(16, -6, 10),
                new Vector3(Terra.YX, Terra.YZ, 26), new Vector3(22, Terra.RZ(22), 7),
            };
            var placed = new List<Vector2>();
            int count = 0;
            for (int n = 0; count < 75 && n < 3000; n++)
            {
                float x = Random.Range(-75f, 75f), z = Random.Range(-75f, 75f);
                if (Mathf.Abs(z - Terra.RZ(x)) < 9f || Mathf.Abs(x - Terra.GATE) < 4f) continue;
                if (Mathf.Abs(x - Terra.LX) < 5f && z < Terra.RZ(Terra.LX) && z > Terra.PZ) continue;
                if (Mathf.Abs(x - Terra.BX) < 6f && z < Terra.RZ(Terra.BX)) continue;
                if (Mathf.Abs(z - Terra.BOGZ) < 4f) continue;
                bool bad = false;
                foreach (var a in avoid) if (new Vector2(x - a.x, z - a.y).magnitude < a.z) { bad = true; break; }
                if (!bad) foreach (var p in placed) if ((p - new Vector2(x, z)).magnitude < 4.5f) { bad = true; break; }
                if (bad) continue;
                var kind = z < Terra.BOGZ - 3f ? WoodKind.Willow : x < Terra.GATE - 3f ? WoodKind.Birch : Random.value < 0.6f ? WoodKind.Apple : WoodKind.Pine;
                TreeRoot.Make(parent, x, z, kind);
                placed.Add(new Vector2(x, z));
                count++;
            }
            // extra windbirch beyond the gate, and a few trees right by the start
            for (int i = 0; i < 12; i++)
            {
                float x = Random.Range(-95f, -78f), z = Random.Range(-40f, 50f);
                if (Mathf.Abs(z - Terra.RZ(x)) < 8f) continue;
                TreeRoot.Make(parent, x, z, WoodKind.Birch);
            }
            // windbirch up on the ridge plateau
            for (int i = 0; i < 14; i++)
            {
                float x = Random.Range(-116f, -100f), z = Random.Range(-30f, 40f);
                if (Mathf.Abs(z - Terra.RZ(x)) < 7f || Mathf.Abs(x + 108f) < 5f && Mathf.Abs(z - Terra.RZ(-108f) - 6f) < 6f) continue;
                TreeRoot.Make(parent, x, z, WoodKind.Birch);
            }
            TreeRoot.Make(parent, -1f, -4f, WoodKind.Apple);
            TreeRoot.Make(parent, 4f, -3f, WoodKind.Apple);
            TreeRoot.Make(parent, 5f, -11f, WoodKind.Pine);
            TreeRoot.Make(parent, -13f, -7f, WoodKind.Pine);
        }

        // Whistlecliff lookout on the ridge plateau: a hut, a windsock and the zip-line back down.
        static void RidgeTop(Transform root)
        {
            var r = new GameObject("Whistlecliff lookout").transform; r.SetParent(root, false);
            float lx = -108f, lz = Terra.RZ(lx) + 7f;
            r.position = Terra.At(lx, lz);
            Shapes.Box(r, new Vector3(3.6f, 2.6f, 3f), Shapes.Mat("#8E9A9E"), new Vector3(0, 1.3f, 0), Vector3.zero, true);
            Roof(r, 3.6f, 3f, 2.6f, Shapes.Mat("#4F6D7A"));
            Shapes.Box(r, new Vector3(1f, 1.9f, 0.1f), Shapes.Mat("#5A3A24"), new Vector3(0.8f, 0.95f, -1.52f));
            Shapes.Sign(r, "WHISTLECLIFF\nLOOKOUT", new Vector3(-0.6f, 2.1f, -1.58f), 0, 2.2f, 0.7f);
            // windsock
            Shapes.Box(r, new Vector3(0.12f, 4.2f, 0.12f), Shapes.Mat("#5A3A24"), new Vector3(2.6f, 2.1f, 0.6f));
            var sock = new GameObject("Windsock").transform; sock.SetParent(r, false); sock.localPosition = new Vector3(2.6f, 4.1f, 0.6f);
            for (int i = 0; i < 4; i++)
                Shapes.Box(sock, new Vector3(0.36f - i * 0.05f, 0.36f - i * 0.05f, 0.35f), Shapes.Mat(i % 2 == 0 ? "#E0663A" : "#FFF8EC"), new Vector3(0, -0.1f, 0.2f + i * 0.36f));
            sock.gameObject.AddComponent<Windsock>();
            Shapes.Post(r, "RIDGE ROAD\nback to the meadow >>", Terra.At(lx + 4f, Terra.RZ(lx + 4f) - 3.8f), 0, 3.2f);
            // the zip-line runs from beside the lookout down towards the gate
            ZipLine.Build(root, new Vector2(lx + 3f, lz + 4f), new Vector2(Terra.GATE - 9f, Terra.RZ(Terra.GATE - 9f) + 6f));
        }

        // Mirelight Bog: low marsh south of the valley behind its own gate, with ponds, mist posts and glowcap willow.
        static void Bog(Transform root)
        {
            var b = new GameObject("Mirelight Bog").transform; b.SetParent(root, false);
            var bark = Shapes.Mat("#5A4330");
            float gz = Terra.BOGZ;
            for (float x = -60f; x <= 90f; x += 3f)
            {
                if (Mathf.Abs(x - Terra.BX) < 3.5f) continue;
                Shapes.Box(b, new Vector3(0.25f, 1.4f, 0.25f), bark, Terra.At(x, gz) + Vector3.up * 0.7f);
                Shapes.Box(b, new Vector3(3f, 0.12f, 0.1f), bark, Terra.At(x + 1.5f, gz) + Vector3.up * 1.1f);
            }
            var arm = new GameObject("Bog barrier").transform; arm.SetParent(b, false);
            arm.position = Terra.At(Terra.BX - 3.2f, gz) + Vector3.up * 1.1f;
            arm.eulerAngles = new Vector3(0, 90f, 0);
            for (int k = 0; k < 6; k++)
                Shapes.Box(arm, new Vector3(0.18f, 0.18f, 1f), Shapes.Mat(k % 2 == 0 ? "#2E6E66" : "#FFF8EC"), new Vector3(0, 0, 0.5f + k));
            arm.gameObject.AddComponent<GateArm>().bog = true;
            Shapes.Post(b, "MIRELIGHT BOG\nLantern-bearers only (Rank 2)", Terra.At(Terra.BX - 4.5f, gz + 3f), 180f, 3.6f);
            Shapes.Post(root, "MIRELIGHT BOG v", Terra.At(Terra.BX + 3.6f, Terra.RZ(Terra.BX) - 4.2f), 0, 2.6f);
            // ponds in the low spots, and glowing lantern posts along the causeway
            var water = Shapes.Glow("#2B6F6A", 0.25f);
            int ponds = 0;
            for (int n = 0; n < 400 && ponds < 12; n++)
            {
                float x = Random.Range(-45f, 75f), z = Random.Range(-108f, -72f);
                if (Mathf.Abs(x - Terra.BX) < 7f || Terra.H(x, z) > Terra.BOGY - 0.3f) continue;
                Shapes.Box(b, new Vector3(Random.Range(5f, 9f), 0.04f, Random.Range(4f, 8f)), water, new Vector3(x, Terra.BOGY - 0.35f, z), new Vector3(0, Random.Range(0f, 90f), 0), false);
                ponds++;
            }
            for (float z = gz - 6f; z > -112f; z -= 12f)
            {
                var p = Terra.At(Terra.BX + 3f, z);
                Shapes.Box(b, new Vector3(0.16f, 2f, 0.16f), bark, p + Vector3.up * 1f);
                Shapes.Box(b, new Vector3(0.3f, 0.3f, 0.3f), Shapes.Glow("#7FE3D0", 1.6f), p + Vector3.up * 2.1f);
            }
            // a thick stand of glowcap willow deeper in
            for (int i = 0; i < 26; i++)
            {
                float x = Random.Range(-45f, 80f), z = Random.Range(-110f, -70f);
                if (Mathf.Abs(x - Terra.BX) < 7f) continue;
                TreeRoot.Make(b, x, z, WoodKind.Willow);
            }
        }
    }

}