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

        public const float LX = -14f;            // the plot lane runs north-south at this x
        public const float RidgeTop = -105f;     // the ridge plateau starts west of here
        public const float BOGZ = -62f;          // Mirelight Bog gate line (z); the bog lies south of it
        public const float BX = 28f;             // the bog road runs south at this x
        public const float BOGY = -1.2f;         // bog floor height
        public static bool InBog(Vector3 p) { return p.z < BOGZ; }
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
            float y = 0.9f * Mathf.Sin(x * 0.07f) * Mathf.Cos(z * 0.06f) + 0.5f * Mathf.Sin(x * 0.17f + z * 0.11f) + outer;
            // south of the bog gate the land sinks into low, lumpy marsh, walled only at the far edges
            float bf = Sm(BOGZ - z, 0f, 16f);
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
            if (d < 7f) { float s = Sm(d, 3f, 4f); y = RoadY(x) * (1 - s) + y * s; }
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
            return y + Ridge(x);
        }

        public static Vector3 At(float x, float z) { return new Vector3(x, H(x, z), z); }

        static Color GroundColor(float x, float z, float y)
        {
            Color grassA = Shapes.Hex("#9CC764"), grassB = Shapes.Hex("#77A852"), dirt = Shapes.Hex("#B8905E"), road = Shapes.Hex("#9C6E40"), plot = Shapes.Hex("#C7B57A");
            Color c = Color.Lerp(grassA, grassB, 0.5f + 0.5f * Mathf.Sin(x * 0.08f + z * 0.06f));
            float dr = Mathf.Abs(z - RZ(x));
            if (dr < 4.5f) c = Color.Lerp(c, dirt, dr < 3.2f ? 0.7f : 0.3f);
            if (dr < 2.6f) { c = road; if (Mathf.Abs(dr - 1.2f) < 0.25f) c *= 0.8f; }
            float dy = Mathf.Sqrt((x - YX) * (x - YX) + (z - YZ) * (z - YZ));
            if (dy < 20f) c = Color.Lerp(c, dirt, 0.45f);
            if (Mathf.Abs(x - PX) < PW && Mathf.Abs(z - PZ) < PD) c = Color.Lerp(c, plot, 0.35f);
            if (z < RZ(LX) - 2f && z > PZ + PD - 1f) { float dl = Mathf.Abs(x - LX); if (dl < 2.6f) c = Color.Lerp(c, road, dl < 1.8f ? 0.85f : 0.4f); }
            if (z < BOGZ + 6f)
            {
                float k = Mathf.Clamp01((BOGZ + 6f - z) / 14f);
                c = Color.Lerp(c, Shapes.Hex(y < BOGY - 0.25f ? "#3E5A48" : "#5E6B45"), 0.75f * k);
            }
            if (z < RZ(BX) - 2.5f && Mathf.Abs(x - BX) < 2.6f) c = Color.Lerp(c, Shapes.Hex(z < BOGZ ? "#5A4330" : "#9C6E40"), Mathf.Abs(x - BX) < 1.9f ? 0.9f : 0.45f);
            if (x < GATE) c = Color.Lerp(c, Shapes.Hex("#A9B8A0"), 0.45f * Mathf.Clamp01(Ridge(x) / 6f) * (dr < 2.6f ? 0.3f : 1f));
            if (y > 8f) c = Color.Lerp(c, Shapes.Hex("#B7BFA0"), 0.6f);
            float n = Random.Range(0.93f, 1.03f);
            c.r *= n; c.g *= n; c.b *= n; c.a = 1;
            return c;
        }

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
    }
}
