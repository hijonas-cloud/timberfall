using UnityEngine;

namespace Timberfall
{
    // The valley's shape: rolling meadow, a dirt road along z = RZ(x),
    // and flat pads for the Timber Exchange yard and your plot.
    public static class Terra
    {
        public const float YX = 45f;            // sell yard centre (x)
        public const float PX = -14f, PZ = -26f; // your plot centre
        public const float PW = 9f, PD = 7f;     // plot half size
        public const float GATE = -72f;          // Whistlecliff Ridge gate line (x)
        public const float Size = 240f;

        public static Collider Ground;
        public static Collider East;             // the Cinder basin's ground (v0.18), a mesh of its own

        // ---------- Cinderpeak (v0.18): the Cinder basin east of the valley wall ----------
        public const float PASS = 97f;           // Cinder Pass gate line (x); the pass opens at Rank 3
        public const float EastX = 120f, EastMaxX = 280f;   // the basin's ground runs from the valley mesh's edge to here
        public const float MinX = -120f, MaxX = EastMaxX, MinZ = -120f, MaxZ = 120f;
        public const float RoadEnd = 136f;       // the road fades out at Cinder Camp
        public const float CampX = 140f, CampZ = 13f, CampR = 15f;   // the flat pad at the road's end
        public static bool InEast(Vector3 p) { return p.x > EastX - 2f; }
        public static bool CinderOpen { get { var gs = GameState.I; return gs != null && gs.Rank >= 3; } }

        // Cinderpeak's cone, centred on its crater (see Volcano for what stands on it)
        public const float VX = 212f, VZ = -4f;
        public const float R_FOOT = 60f, R_SH = 27f, H_SH = 21f, R_RIM = 11.5f, H_RIM = 46f, R_LIP = 7.5f, R_LAKE = 4.5f, H_LAKE = 38f;
        const float UpperSlope = (H_RIM - H_SH) / (R_SH - R_RIM);
        public static float VolcanoR(float x, float z) { float dx = x - VX, dz = z - VZ; return Mathf.Sqrt(dx * dx + dz * dz); }
        // the cone's height at r metres from the crater: a walkable lower slope (16 to 40 degrees), a steep band of
        // hot scree (58 degrees) up to a flat rim walk, and a crater that drops to a lava lake
        public static float ConeR(float r)
        {
            if (r >= R_FOOT) return 0f;
            if (r >= R_SH) { float u = (R_FOOT - r) / (R_FOOT - R_SH); return H_SH * Mathf.Pow(u, 1.3f); }
            if (r >= R_RIM) return H_SH + UpperSlope * (R_SH - r);
            if (r >= R_LIP) return H_RIM;
            return H_LAKE + (H_RIM - H_LAKE) * Sm(r, R_LAKE, R_LIP - R_LAKE);
        }
        // the radius where the scree reaches height y (inverse of ConeR between the rim and the foot)
        public static float ConeRadiusAt(float y)
        {
            float lo = R_RIM, hi = R_FOOT;
            for (int i = 0; i < 40; i++) { float m = (lo + hi) * 0.5f; if (ConeR(m) > y) lo = m; else hi = m; }
            return (lo + hi) * 0.5f;
        }
        static float EastOuter(float x, float z) { return Mathf.Max(0f, x - 266f) * 2f + Mathf.Max(0f, Mathf.Abs(z) - 95f) * 0.8f; }
        public static float CampY { get { return RoadY(CampX); } }

        // Both grounds, for rays that should land on either (planting, placing).
        public static bool Raycast(Ray ray, out RaycastHit hit, float dist)
        {
            hit = default(RaycastHit);
            bool a = Ground != null && Ground.Raycast(ray, out hit, dist);
            RaycastHit h2;
            if (East != null && East.Raycast(ray, out h2, dist) && (!a || h2.distance < hit.distance)) { hit = h2; a = true; }
            return a;
        }

        // ---------- Starfall Hollow (v0.19): a secret glade in an old star crater on the north hill ----------
        public const float HX = 48f, HZ = 96f;   // the hollow's middle
        public const float HR = 12f;              // its flat, mossy floor
        public const float HRingIn = 12.3f, HRingOut = 17.5f;   // the ring of mossy crags round it (see Hollow)
        public static float HollowR(float x, float z) { float dx = x - HX, dz = z - HZ; return Mathf.Sqrt(dx * dx + dz * dz); }
        // the way in faces down the hill, towards the middle of the valley (radians, from the hollow's middle)
        public static float HollowAxis { get { return Mathf.Atan2(-HZ, -HX); } }
        // the floor sits level with the hill just outside the crack, so the crack runs in flat
        static float hollowY = float.NaN;
        public static float HollowY
        {
            get
            {
                if (float.IsNaN(hollowY)) { float a = HollowAxis, r = HRingOut + 0.7f; hollowY = Base(HX + Mathf.Cos(a) * r, HZ + Mathf.Sin(a) * r) + 0.15f; }
                return hollowY;
            }
        }

        public const float LX = -14f;            // the plot lane runs north-south at this x
        public const float RidgeTop = -105f;     // the ridge plateau starts west of here
        public const float BOGZ = -62f;          // Mirelight Bog gate line (z); the bog lies south of it
        public const float BX = 28f;             // the bog road runs south at this x
        public const float BOGY = -1.2f;         // bog floor height
        public static bool InBog(Vector3 p) { return p.z < BOGZ && p.x < 100f; }   // (the Cinder basin's south end is not bog)
        public static bool OnBogRoad(float x, float z) { return Mathf.Abs(x - BX) < 2.4f && z < RZ(BX) - 3f; }
        static float BogBase(float x, float z) { return BOGY + 0.45f * Mathf.Sin(x * 0.13f) * Mathf.Cos(z * 0.11f) + 0.3f * Mathf.Sin(x * 0.31f + z * 0.23f); }

        // Main road centre line. West of the gate it winds as it climbs the ridge.
        public static float RZ(float x)
        {
            float z = 10f + 6f * Mathf.Sin(x * 0.045f);
            float d = GATE - 2f - x;
            if (d > 0) z += 8f * Mathf.Sin(d * 0.09f) * Sm(d, 0f, 12f);
            return z;
        }
        public static float YZ { get { return RZ(YX); } }
        public static float RoadSlope(float x) { return RZ(x + 0.5f) - RZ(x - 0.5f); }

        // Extra height of Whistlecliff Ridge: the land climbs about 6 m west of the gate.
        public static float Ridge(float x) { return 6f * Sm(GATE - 3f - x, 0f, 34f); }
        public static bool OnRidge(Vector3 p) { return p.x < GATE; }
        public static bool OnLane(float x, float z) { return Mathf.Abs(x - LX) < 2f && z < RZ(LX) - 2f && z > PZ + PD - 1f; }

        static float Base(float x, float z)
        {
            float outer = Mathf.Max(0f, Mathf.Sqrt(x * x + z * z) - 65f) * 0.35f;
            // west of the gate the valley wall gives way to the open ridge plateau, walled only at its far edges
            float wf = Sm(GATE - x, 0f, 20f);
            float ridgeOuter = Mathf.Max(0f, Mathf.Abs(z - 10f) - 55f) * 0.35f + Mathf.Max(0f, -114f - x) * 2f;
            outer = Mathf.Lerp(outer, ridgeOuter, wf);
            // east of the valley wall the land falls away into the Cinder basin (v0.18)
            float ef = Sm(x - 116f, 0f, 16f);
            if (ef > 0f) outer = Mathf.Lerp(outer, EastOuter(x, z), ef);
            float bump = 0.9f * Mathf.Sin(x * 0.07f) * Mathf.Cos(z * 0.06f) + 0.5f * Mathf.Sin(x * 0.17f + z * 0.11f);
            float y;
            if (x < 150f) y = bump + outer;
            else
            {
                // Cinderpeak: a clean cone (no bumps on it, so its stair of columns sits true)
                float r = VolcanoR(x, z);
                y = bump * (1f - Sm(R_FOOT - r, 0f, 10f)) + outer + ConeR(r);
            }
            // south of the bog gate the land sinks into low, lumpy marsh, walled only at the far edges
            float bf = Sm(BOGZ - z, 0f, 16f) * (1f - ef);
            if (bf > 0f)
            {
                float bogOuter = Mathf.Max(0f, Mathf.Abs(x - BX) - 52f) * 0.35f + Mathf.Max(0f, -114f - z) * 2f;
                y = Mathf.Lerp(y, BogBase(x, z) + bogOuter, bf);
            }
            return y;
        }
        static float RoadY(float x) { return 0.35f + 0.5f * Mathf.Sin(x * 0.03f); }
        static float Sm(float d, float a, float w) { float t = Mathf.Clamp01((d - a) / w); return t * t * (3f - 2f * t); }
        public static float PlotY { get { return Base(PX, PZ); } }

        public static float H(float x, float z)
        {
            float y = Base(x, z);
            float d = Mathf.Abs(z - RZ(x));
            if (d < 7f)
            {
                float s = Sm(d, 3f, 4f), road = RoadY(x) * (1 - s) + y * s;
                // the road runs through Cinder Pass and fades out at Cinder Camp
                float w = 1f - Sm(x - RoadEnd, 0f, 10f);
                y = w >= 1f ? road : Mathf.Lerp(y, road, w);
            }
            if (x > 118f)
            {
                float dc = Mathf.Sqrt((x - CampX) * (x - CampX) + (z - CampZ) * (z - CampZ));
                if (dc < CampR + 8f) { float s = Sm(dc, CampR, 8f); y = CampY * (1 - s) + y * s; }
            }
            float dy = Mathf.Sqrt((x - YX) * (x - YX) + (z - YZ) * (z - YZ));
            if (dy < 26f) { float s = Sm(dy, 20f, 6f); y = RoadY(YX) * (1 - s) + y * s; }
            float dp = Mathf.Max(Mathf.Abs(x - PX) - PW, Mathf.Abs(z - PZ) - PD);
            if (dp < 5f) { float s = Sm(dp, 0f, 5f); y = PlotY * (1 - s) + y * s; }
            // the plot lane: a flat dirt track from the road down to the plot gate
            float lz0 = RZ(LX), lz1 = PZ + PD;
            if (z < lz0 && z > lz1 - 2f)
            {
                float dl = Mathf.Abs(x - LX);
                if (dl < 6f)
                {
                    float k = Mathf.Clamp01(Mathf.InverseLerp(lz0, lz1, z));
                    float ly = Mathf.Lerp(RoadY(LX), PlotY, k);
                    float s = Sm(dl, 2f, 4f);
                    y = ly * (1 - s) + y * s;
                }
            }
            // the bog road: a raised causeway south from the main road, dipping to the marsh past the gate
            float bz0 = RZ(BX);
            if (z < bz0)
            {
                float dl = Mathf.Abs(x - BX);
                if (dl < 6.4f)
                {
                    float ly = Mathf.Lerp(RoadY(BX), BOGY + 0.1f, Sm(-48f - z, 0f, 20f));
                    float s = Sm(dl, 2.2f, 4f);
                    y = ly * (1 - s) + y * s;
                }
            }
            // Starfall Hollow's floor: flat, and sunk into the slope (the crags hide the edges)
            float dh = HollowR(x, z);
            if (dh < HR + 6f) { float s = Sm(dh, HR, 6f); y = HollowY * (1 - s) + y * s; }
            return y + Ridge(x);
        }

        public static Vector3 At(float x, float z) { return new Vector3(x, H(x, z), z); }

        static Color GroundColor(float x, float z, float y)
        {
            var c = BaseColor(x, z, y);
            float n = Random.Range(0.93f, 1.03f);
            c.r *= n; c.g *= n; c.b *= n; c.a = 1;
            return c;
        }

        // The ground's colour without the speckle (the valley adds its speckle from the world's random numbers,
        // the Cinder basin from a hash, so building the basin never shifts the forest).
        static Color BaseColor(float x, float z, float y)
        {
            Color grassA = Shapes.Hex("#9CC764"), grassB = Shapes.Hex("#77A852"), dirt = Shapes.Hex("#B8905E"), road = Shapes.Hex("#9C6E40"), plot = Shapes.Hex("#C7B57A");
            Color c = Color.Lerp(grassA, grassB, 0.5f + 0.5f * Mathf.Sin(x * 0.08f + z * 0.06f));
            // through Cinder Pass the grass gives way to ash
            float ashK = Sm(x - 96f, 0f, 30f);
            if (ashK > 0f) c = Color.Lerp(c, Shapes.Hex("#958A7D"), ashK * 0.8f);
            float dr = Mathf.Abs(z - RZ(x));
            if (x < RoadEnd + 6f)
            {
                if (dr < 4.5f) c = Color.Lerp(c, dirt, dr < 3.2f ? 0.7f : 0.3f);
                if (dr < 2.6f) { c = road; if (Mathf.Abs(dr - 1.2f) < 0.25f) c *= 0.8f; }
            }
            float dy = Mathf.Sqrt((x - YX) * (x - YX) + (z - YZ) * (z - YZ));
            if (dy < 20f) c = Color.Lerp(c, dirt, 0.45f);
            if (Mathf.Abs(x - PX) < PW && Mathf.Abs(z - PZ) < PD) c = Color.Lerp(c, plot, 0.35f);
            if (z < RZ(LX) - 2f && z > PZ + PD - 1f) { float dl = Mathf.Abs(x - LX); if (dl < 2.6f) c = Color.Lerp(c, road, dl < 1.8f ? 0.85f : 0.4f); }
            if (z < BOGZ + 6f && x < 132f)
            {
                float k = Mathf.Clamp01((BOGZ + 6f - z) / 14f) * (1f - Sm(x - 116f, 0f, 16f));
                c = Color.Lerp(c, Shapes.Hex(y < BOGY - 0.25f ? "#3E5A48" : "#5E6B45"), 0.75f * k);
            }
            if (z < RZ(BX) - 2.5f && Mathf.Abs(x - BX) < 2.6f) c = Color.Lerp(c, Shapes.Hex(z < BOGZ ? "#5A4330" : "#9C6E40"), Mathf.Abs(x - BX) < 1.9f ? 0.9f : 0.45f);
            if (x < GATE) c = Color.Lerp(c, Shapes.Hex("#A9B8A0"), 0.45f * Mathf.Clamp01(Ridge(x) / 6f) * (dr < 2.6f ? 0.3f : 1f));
            if (y > 8f) c = Color.Lerp(c, Shapes.Hex(ashK > 0.5f ? "#A39B90" : "#B7BFA0"), 0.6f);
            if (x > 118f) c = Cinders(x, z, y, c);
            // Starfall Hollow: deep moss on the floor
            float dh = HollowR(x, z);
            if (dh < HRingIn) c = Color.Lerp(c, Shapes.Hex(dh < HR - 1.5f ? "#5F8F45" : "#557F3F"), 0.85f);
            return c;
        }

        // Cinderpeak's colours: dark ash up the cone, black scree, a burnt rim, glowing lava.
        static Color Cinders(float x, float z, float y, Color c)
        {
            float dc = Mathf.Sqrt((x - CampX) * (x - CampX) + (z - CampZ) * (z - CampZ));
            if (dc < CampR) c = Color.Lerp(c, Shapes.Hex("#A68F72"), 0.55f * (1f - Sm(dc, CampR - 4f, 4f)));
            float walls = Mathf.Clamp01((EastOuter(x, z) - 1.5f) / 6f);
            if (walls > 0f) c = Color.Lerp(c, Shapes.Hex("#8C8178"), walls * 0.8f);
            float r = VolcanoR(x, z);
            if (r < R_FOOT + 6f)
            {
                float k = Mathf.Clamp01((R_FOOT + 6f - r) / 14f);
                c = Color.Lerp(c, Shapes.Hex("#6A5E57"), 0.8f * k);
                if (r < R_SH + 1f) c = Color.Lerp(Shapes.Hex("#4A3F3A"), Shapes.Hex("#5A4239"), 0.5f + 0.5f * Mathf.Sin(Mathf.Atan2(z - VZ, x - VX) * 23f));
                if (r < R_RIM + 0.6f) c = Shapes.Hex("#3D3431");
                if (r < R_LIP) c = Color.Lerp(Shapes.Hex("#2C2321"), Shapes.Hex("#B8461C"), Mathf.Clamp01((R_LAKE + 1.2f - r) / 1.2f));
            }
            float lava = Volcano.LavaAt(x, z);
            if (lava > 0f) c = Color.Lerp(c, Shapes.Hex(lava > 0.75f ? "#C24A1C" : "#3A2A24"), Mathf.Clamp01(lava * 1.6f));
            return c;
        }

        static float Hash2(float x, float z) { float v = Mathf.Sin(x * 12.9898f + z * 78.233f) * 43758.5453f; return v - Mathf.Floor(v); }

        public static GameObject Build(Transform parent)
        {
            int seg = 120;
            float step = Size / seg, half = Size / 2f;
            int n = seg + 1;
            var verts = new Vector3[n * n];
            var uvs = new Vector2[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float x = -half + i * step, z = -half + j * step;
                    verts[j * n + i] = new Vector3(x, H(x, z), z);
                    uvs[j * n + i] = new Vector2((float)i / seg, (float)j / seg);
                }
            var tris = new int[seg * seg * 6];
            int t = 0;
            for (int j = 0; j < seg; j++)
                for (int i = 0; i < seg; i++)
                {
                    int a = j * n + i;
                    tris[t++] = a; tris[t++] = a + n; tris[t++] = a + 1;
                    tris[t++] = a + 1; tris[t++] = a + n; tris[t++] = a + n + 1;
                }
            var mesh = new Mesh();
            mesh.name = "Valley";
            mesh.vertices = verts; mesh.uv = uvs; mesh.triangles = tris;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();

            int res = 512;
            var tex = new Texture2D(res, res, TextureFormat.RGB24, true);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color[res * res];
            for (int j = 0; j < res; j++)
                for (int i = 0; i < res; i++)
                {
                    float x = -half + (i + 0.5f) * Size / res, z = -half + (j + 0.5f) * Size / res;
                    px[j * res + i] = GroundColor(x, z, H(x, z));
                }
            tex.SetPixels(px); tex.Apply(true);

            var g = new GameObject("Valley Ground");
            g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = Shapes.Textured(tex);
            var mc = g.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            Ground = mc;
            return g;
        }

        // The Cinder basin's ground (v0.18): x 120 to 280, at 1 m so Cinderpeak's cone, rim and crater
        // come out crisp. Its west edge sits exactly on the valley mesh's 2 m edge, so there is no crack.
        // Uses no random numbers.
        public static GameObject BuildEast(Transform parent)
        {
            int nx = Mathf.RoundToInt(EastMaxX - EastX) + 1, nz = Mathf.RoundToInt(MaxZ - MinZ) + 1;
            var verts = new Vector3[nx * nz];
            var uvs = new Vector2[nx * nz];
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    float x = EastX + i, z = MinZ + j;
                    float y = i == 0 && (j & 1) == 1 ? 0.5f * (H(x, z - 1f) + H(x, z + 1f)) : H(x, z);
                    verts[j * nx + i] = new Vector3(x, y, z);
                    uvs[j * nx + i] = new Vector2((float)i / (nx - 1), (float)j / (nz - 1));
                }
            var tris = new int[(nx - 1) * (nz - 1) * 6];
            int t = 0;
            for (int j = 0; j < nz - 1; j++)
                for (int i = 0; i < nx - 1; i++)
                {
                    int a = j * nx + i;
                    tris[t++] = a; tris[t++] = a + nx; tris[t++] = a + 1;
                    tris[t++] = a + 1; tris[t++] = a + nx; tris[t++] = a + nx + 1;
                }
            var mesh = new Mesh();
            mesh.name = "Cinder basin";
            mesh.vertices = verts; mesh.uv = uvs; mesh.triangles = tris;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();

            int rx = 320, rz = 480;
            var tex = new Texture2D(rx, rz, TextureFormat.RGB24, true);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color[rx * rz];
            float sx = (EastMaxX - EastX) / rx, sz = (MaxZ - MinZ) / rz;
            for (int j = 0; j < rz; j++)
                for (int i = 0; i < rx; i++)
                {
                    float x = EastX + (i + 0.5f) * sx, z = MinZ + (j + 0.5f) * sz;
                    var c = BaseColor(x, z, H(x, z));
                    float n = 0.93f + 0.1f * Hash2(x, z);
                    c.r *= n; c.g *= n; c.b *= n; c.a = 1;
                    px[j * rx + i] = c;
                }
            tex.SetPixels(px); tex.Apply(true);

            var g = new GameObject("Cinder basin ground");
            g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = Shapes.Textured(tex);
            var mc = g.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            East = mc;
            return g;
        }
    }
}