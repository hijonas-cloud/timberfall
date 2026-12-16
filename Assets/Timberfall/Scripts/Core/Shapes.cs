using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // Chunky low-poly building blocks: coloured boxes, cylinders and wooden signs.
    // Materials are copied from Unity's default cube material, so they work in
    // both the Built-in renderer and URP without any shader names.
    public static class Shapes
    {
        static Material baseMat;
        static Font font;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        public static Color Hex(string h)
        {
            Color c;
#if TF_HARNESS
            // the offline map preview runs without the Unity engine, so it reads "#RRGGBB" itself
            int v = System.Convert.ToInt32(h.Substring(1, 6), 16);
            c = new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);
#else
            ColorUtility.TryParseHtmlString(h, out c);
#endif
            return c;
        }

        static Material Base()
        {
            if (baseMat == null) Prims();
            return baseMat;
        }

        // Unity's built-in cube and cylinder meshes and default material, fetched once. Blocks are then
        // plain mesh objects: making a primitive and throwing its collider away every time was slow, and
        // doing it while Unity was still reporting a collision (a tree hitting the ground) could crash it.
        static Mesh cubeMesh, cylMesh;
        static void Prims()
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cubeMesh = g.GetComponent<MeshFilter>().sharedMesh;
            baseMat = g.GetComponent<MeshRenderer>().sharedMaterial;
            Object.DestroyImmediate(g);
            g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cylMesh = g.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(g);
        }

        static GameObject MeshObject(string name, bool cylinder, Material mat)
        {
            if (cubeMesh == null || cylMesh == null || baseMat == null) Prims();
            var g = new GameObject(name);
            g.AddComponent<MeshFilter>().sharedMesh = cylinder ? cylMesh : cubeMesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }

        public static Material Mat(string hex, float metal = 0f, float smooth = 0.12f)
        {
            string key = hex + "|" + metal + "|" + smooth;
            Material m;
            if (cache.TryGetValue(key, out m) && m != null) return m;
            m = new Material(Base());
            m.name = "TF " + hex;
            Tint(m, Hex(hex));
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            cache[key] = m;
            return m;
        }

        // A material that glows (emission), for glowcap willow and lanterns. Works in Built-in and URP.
        public static Material Glow(string hex, float strength = 1.4f)
        {
            string key = "glow|" + hex + "|" + strength;
            Material m;
            if (cache.TryGetValue(key, out m) && m != null) return m;
            m = new Material(Base());
            m.name = "TF glow " + hex;
            var c = Hex(hex);
            Tint(m, c);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * strength);
            cache[key] = m;
            return m;
        }

        public static void Tint(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        public static Material Textured(Texture2D t)
        {
            var m = new Material(Base());
            Tint(m, Color.white);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", t);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.05f);
            return m;
        }

        public static GameObject Box(Transform parent, Vector3 size, Material mat, Vector3 pos)
        {
            return Box(parent, size, mat, pos, Vector3.zero, false);
        }

        public static GameObject Box(Transform parent, Vector3 size, Material mat, Vector3 pos, Vector3 euler, bool collider)
        {
            var g = MeshObject("Block", false, mat);
            if (collider) { var bc = g.AddComponent<BoxCollider>(); bc.center = Vector3.zero; bc.size = Vector3.one; }
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localEulerAngles = euler;
            g.transform.localScale = size;
            return g;
        }

        public static GameObject Cyl(Transform parent, float radius, float height, Material mat, Vector3 pos, Vector3 euler)
        {
            var g = MeshObject("Cylinder", true, mat);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localEulerAngles = euler;
            g.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            return g;
        }

        static Font GetFont()
        {
            if (font == null)
            {
                try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
                if (font == null) { try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
            }
            return font;
        }

        static Material textMat;
        // A depth-tested material for 3D text (see Resources/TimberfallText3D.shader).
        static Material TextMat(Font f)
        {
            if (textMat != null) return textMat;
            var sh = Shader.Find("Timberfall/Text3D");
            if (sh == null) return f.material;   // fall back to Unity's default if the shader is missing
            textMat = new Material(sh) { name = "TF sign text" };
            textMat.mainTexture = f.material.mainTexture;
            Font.textureRebuilt += rebuilt => { if (rebuilt == f && textMat != null) textMat.mainTexture = f.material.mainTexture; };
            return textMat;
        }

        // Text that reads from the -Z side of its parent.
        public static TextMesh Text(Transform parent, string s, Vector3 pos, float lineHeight, Color c, float yRot)
        {
            var g = new GameObject("Text");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localEulerAngles = new Vector3(0, yRot, 0);
            var t = g.AddComponent<TextMesh>();
            var f = GetFont();
            if (f != null) { t.font = f; g.GetComponent<MeshRenderer>().sharedMaterial = TextMat(f); }
            t.text = s;
            t.fontSize = 64;
            t.characterSize = lineHeight / 6.4f;
            t.anchor = TextAnchor.MiddleCenter;
            t.alignment = TextAlignment.Center;
            t.fontStyle = FontStyle.Bold;
            t.color = c;
            return t;
        }

        // A plank sign with text on both faces.
        public static GameObject Sign(Transform parent, string text, Vector3 pos, float yRot, float w, float h, string bg = "#E8C79A", string fg = "#5A3A24")
        {
            var root = new GameObject("Sign");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localEulerAngles = new Vector3(0, yRot, 0);
            Box(root.transform, new Vector3(w, h, 0.12f), Mat(bg), Vector3.zero);
            var rows = text.Split('\n');
            int lines = rows.Length, longest = 1;
            foreach (var r in rows) longest = Mathf.Max(longest, r.Length);
            float lh = Mathf.Min(h / (lines + 0.6f), w / (longest * 0.62f + 0.6f));
            Text(root.transform, text, new Vector3(0, 0, -0.075f), lh, Hex(fg), 0);
            Text(root.transform, text, new Vector3(0, 0, 0.075f), lh, Hex(fg), 180);
            return root;
        }

        public static GameObject Post(Transform parent, string text, Vector3 worldPos, float yRot, float w)
        {
            var g = new GameObject("Signpost");
            g.transform.SetParent(parent, false);
            g.transform.position = worldPos;
            g.transform.eulerAngles = new Vector3(0, yRot, 0);
            Box(g.transform, new Vector3(0.2f, 2.4f, 0.2f), Mat("#7A4E2D"), new Vector3(0, 1.2f, 0));
            int lines = text.Split('\n').Length;
            Sign(g.transform, text, new Vector3(0, 2.1f, -0.16f), 0, w, 0.45f + 0.35f * lines);
            return g;
        }
    }
}
