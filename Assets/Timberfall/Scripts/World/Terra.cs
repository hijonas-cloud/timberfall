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

        public static float RZ(float x) { return 10f + 6f * Mathf.Sin(x * 0.045f); }
        public static float YZ { get { return RZ(YX); } }
        public static float RoadSlope(float x) { return 0.27f * Mathf.Cos(x * 0.045f); }

        static float Base(float x, float z)
        {
            return 0.9f * Mathf.Sin(x * 0.07f) * Mathf.Cos(z * 0.06f) + 0.5f * Mathf.Sin(x * 0.17f + z * 0.11f)
                 + Mathf.Max(0f, Mathf.Sqrt(x * x + z * z) - 65f) * 0.35f;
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
            return y;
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
