using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // The cozy woodshop UI kit: rounded, 9-sliced textures generated in code (no image files),
    // two open-licence fonts (Fredoka for headings, Nunito for text), and helpers for buttons,
    // cards, pills, key caps, bars and item icons. Everything in Hud draws through this.
    public static class Ui
    {
        public static Font Display, Body;
        public static readonly Color Ink = Shapes.Hex("#3B2A1C"), InkSoft = Shapes.Hex("#6B4A2E"), Cream = Shapes.Hex("#FFFAF0"),
            Parchment = Shapes.Hex("#FBF3DF"), Wood = Shapes.Hex("#7A4E2D"), WoodDark = Shapes.Hex("#4A2F1D"), WoodLight = Shapes.Hex("#A8754A"),
            Amber = Shapes.Hex("#D9772B"), AmberDark = Shapes.Hex("#7A3F12"), Leaf = Shapes.Hex("#5E9E45"), LeafDark = Shapes.Hex("#2F5A1F"),
            Gold = Shapes.Hex("#A8741A"), Line = Shapes.Hex("#E6D6B5"), Lip = Shapes.Hex("#D8C29B");

        static readonly Dictionary<string, Texture2D> texs = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, GUIStyle> styles = new Dictionary<string, GUIStyle>();
        static Color clear = new Color(0, 0, 0, 0);

        public static void Init()
        {
            if (Display != null || Body != null) return;
            Display = Resources.Load<Font>("Fonts/Fredoka-SemiBold");
            Body = Resources.Load<Font>("Fonts/Nunito-Bold");
        }

        // A rounded rectangle: face with optional border, sitting on a darker "lip" that reads as thickness.
        public static Texture2D Round(Color fill, Color border, int bw, Color lip, int lipH, int r)
        {
            string key = ColorUtility.ToHtmlStringRGBA(fill) + ColorUtility.ToHtmlStringRGBA(border) + bw + ColorUtility.ToHtmlStringRGBA(lip) + lipH + "_" + r;
            Texture2D t;
            if (texs.TryGetValue(key, out t) && t != null) return t;
            int w = (r + bw + 2) * 2 + 8, h = w + lipH;   // big enough for the 9-slice borders
            t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    float dFace = Sdf(fx, fy, 0, lipH, w, h, r);       // face: from lipH up to the top
                    float dLip = Sdf(fx, fy, 0, 0, w, h - lipH, r);     // lip: same shape, shifted down
                    Color c = clear;
                    if (lipH > 0) { float a = Mathf.Clamp01(0.5f - dLip); if (a > 0) { c = lip; c.a *= a; } }
                    float af = Mathf.Clamp01(0.5f - dFace);
                    if (af > 0)
                    {
                        Color f = bw > 0 && dFace > -bw ? border : fill;
                        if (bw > 0) f = Color.Lerp(fill, border, Mathf.Clamp01(dFace + bw + 0.5f));
                        f.a *= af;
                        c = Over(f, c);
                    }
                    px[y * w + x] = c;
                }
            t.SetPixels(px); t.Apply(false, false);
            texs[key] = t;
            return t;
        }

        static Color Over(Color top, Color under)
        {
            float a = top.a + under.a * (1 - top.a);
            if (a <= 0.0001f) return clear;
            var c = (top * top.a + under * under.a * (1 - top.a)) / a; c.a = a;
            return c;
        }

        // signed distance to a rounded box spanning [x0,x1] x [y0,y1]
        static float Sdf(float px, float py, float x0, float y0, float x1, float y1, float r)
        {
            float cx = (x0 + x1) / 2f, cy = (y0 + y1) / 2f, hx = (x1 - x0) / 2f - r, hy = (y1 - y0) / 2f - r;
            float qx = Mathf.Abs(px - cx) - hx, qy = Mathf.Abs(py - cy) - hy;
            float ox = Mathf.Max(qx, 0), oy = Mathf.Max(qy, 0);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
        }

        static GUIStyle Box(string name, Texture2D tex, int r, int bw, int lipH, RectOffset pad)
        {
            var s = new GUIStyle { name = name };
            s.normal.background = tex;
            s.border = new RectOffset(r + bw + 2, r + bw + 2, r + bw + 2, r + bw + 2 + lipH);
            s.padding = pad ?? new RectOffset(12, 12, 10, 10 + lipH);
            s.font = Body; s.fontSize = 16; s.richText = true; s.wordWrap = true;
            s.normal.textColor = Ink;
            return s;
        }

        public static GUIStyle Get(string name)
        {
            GUIStyle s;
            if (styles.TryGetValue(name, out s)) return s;
            switch (name)
            {
                case "frame": s = Box(name, Round(Wood, clear, 0, WoodDark, 8, 20), 20, 0, 8, new RectOffset(12, 12, 12, 20)); break;
                case "parchment": s = Box(name, Round(Parchment, clear, 0, clear, 0, 14), 14, 0, 0, new RectOffset(20, 20, 16, 16)); break;
                case "header": s = Box(name, Round(WoodLight, clear, 0, Shapes.Hex("#8A5A33"), 4, 14), 14, 0, 4, new RectOffset(20, 20, 12, 16)); break;
                case "hud": s = Box(name, Round(Parchment, Shapes.Hex("#8A5A33"), 4, Shapes.Hex("#5A3A24"), 4, 16), 16, 4, 4, new RectOffset(14, 14, 10, 14)); break;
                case "note": s = Box(name, Round(Cream, clear, 0, Shapes.Hex("#C9B48C"), 3, 8), 8, 0, 3, new RectOffset(18, 18, 22, 16)); break;
                case "card":
                    s = Box(name, Round(Parchment, Line, 3, Lip, 4, 14), 14, 3, 4, new RectOffset(10, 10, 10, 14));
                    s.hover.background = Round(Parchment, Amber, 3, Lip, 4, 14); s.hover.textColor = Ink;
                    s.onNormal.background = Round(Shapes.Hex("#FFF4E0"), Amber, 3, Shapes.Hex("#E3B07E"), 4, 14); s.onNormal.textColor = Ink;
                    s.onHover.background = s.onNormal.background; s.onHover.textColor = Ink;
                    break;
                case "slot": s = Box(name, Round(Parchment, Shapes.Hex("#8A5A33"), 3, Shapes.Hex("#5A3A24"), 4, 14), 14, 3, 4, new RectOffset(8, 8, 8, 12)); break;
                case "slotOn": s = Box(name, Round(Shapes.Hex("#FFF4E0"), Amber, 4, Shapes.Hex("#A85E22"), 5, 14), 14, 4, 5, new RectOffset(8, 8, 8, 12)); break;
                case "badge":
                    s = Box(name, Round(Ink, clear, 0, clear, 0, 9), 9, 0, 0, new RectOffset(6, 6, 1, 2));
                    s.normal.textColor = Cream; s.alignment = TextAnchor.MiddleCenter; s.wordWrap = false; s.fontSize = 12; s.font = Display;
                    break;
                case "detail": s = Box(name, Round(Shapes.Hex("#F3E6CC"), clear, 0, clear, 0, 14), 14, 0, 0, new RectOffset(14, 14, 14, 14)); break;
                case "pillDark":
                    s = Box(name, Round(Ink, clear, 0, clear, 0, 16), 16, 0, 0, new RectOffset(16, 16, 7, 7));
                    s.normal.textColor = Parchment; s.alignment = TextAnchor.MiddleCenter; s.wordWrap = false; s.fontSize = 15;
                    break;
                case "pillCream":
                    s = Box(name, Round(Parchment, Shapes.Hex("#8A5A33"), 3, Shapes.Hex("#5A3A24"), 3, 14), 14, 3, 3, new RectOffset(16, 16, 7, 10));
                    s.alignment = TextAnchor.MiddleCenter; s.wordWrap = false; s.fontSize = 15;
                    break;
                case "key":
                    s = Box(name, Round(Parchment, clear, 0, Shapes.Hex("#8A5A33"), 3, 6), 6, 0, 3, new RectOffset(7, 7, 2, 5));
                    s.alignment = TextAnchor.MiddleCenter; s.wordWrap = false; s.fontSize = 13; s.font = Display;
                    break;
                case "btn": s = Btn(name, Amber, AmberDark, Shapes.Hex("#E58A3E"), Cream); break;
                case "btnGreen": s = Btn(name, Leaf, LeafDark, Shapes.Hex("#6DB053"), Cream); break;
                case "btnCream": s = Btn(name, Cream, Lip, Shapes.Hex("#FFF4E0"), Ink, Line); break;
                case "tabOn":
                    s = Box(name, Round(Cream, clear, 0, Amber, 4, 12), 12, 0, 4, new RectOffset(16, 16, 8, 12));
                    s.font = Display; s.fontSize = 17; s.alignment = TextAnchor.MiddleCenter; s.wordWrap = false;
                    break;
                case "tabOff":
                    s = Box(name, Round(Shapes.Hex("#EAD9B8"), clear, 0, clear, 0, 12), 12, 0, 0, new RectOffset(16, 16, 8, 12));
                    s.hover.background = Round(Shapes.Hex("#F2E4C8"), clear, 0, clear, 0, 12); s.hover.textColor = Ink;
                    s.normal.textColor = InkSoft; s.font = Display; s.fontSize = 17; s.alignment = TextAnchor.MiddleCenter; s.wordWrap = false;
                    break;
                case "title": s = Text(Display, 96, Shapes.Hex("#5A3A24")); s.wordWrap = false; break;
                case "h1": s = Text(Display, 30, Ink); break;
                case "h2": s = Text(Display, 22, Ink); break;
                case "h3": s = Text(Display, 17, Ink); break;
                case "body": s = Text(Body, 16, Ink); break;
                case "small": s = Text(Body, 14, InkSoft); break;
                case "tiny": s = Text(Body, 12, InkSoft); break;
                case "label": s = Text(Body, 12, Shapes.Hex("#A0522D")); s.fontStyle = FontStyle.Bold; break;
                case "coins": s = Text(Display, 28, Ink); s.wordWrap = false; s.alignment = TextAnchor.MiddleLeft; break;
                case "toast": s = Text(Display, 30, Cream); s.alignment = TextAnchor.MiddleCenter; s.wordWrap = false; break;
                case "hint": s = Text(Body, 14, Cream); s.wordWrap = false; s.alignment = TextAnchor.MiddleLeft; break;
                default: s = Text(Body, 16, Ink); break;
            }
            styles[name] = s;
            return s;
        }

        static GUIStyle Text(Font f, int size, Color c)
        {
            var s = new GUIStyle { font = f, fontSize = size, wordWrap = true, richText = true };
            s.normal.textColor = c;
            return s;
        }

        static GUIStyle Btn(string name, Color fill, Color lip, Color hover, Color text, Color? border = null)
        {
            int bw = border.HasValue ? 3 : 0;
            var bc = border ?? clear;
            var s = Box(name, Round(fill, bc, bw, lip, 5, 14), 14, bw, 5, new RectOffset(16, 16, 9, 14));
            s.hover.background = Round(hover, bc, bw, lip, 5, 14);
            s.active.background = Round(fill, bc, bw, lip, 1, 14);   // pressed: the lip squashes flat
            s.normal.textColor = s.hover.textColor = s.active.textColor = text;
            s.font = Display; s.fontSize = 19; s.alignment = TextAnchor.MiddleCenter; s.wordWrap = false;
            return s;
        }

        // ---------- drawing helpers ----------
        public static bool Button(Rect r, string text, string style = "btn")
        {
            var s = Get(style);
            bool hover = r.Contains(Event.current.mousePosition) && GUI.enabled;
            if (hover && Event.current.type == EventType.Repaint) r.y -= 2;   // lifts a little under the mouse
            return GUI.Button(r, text, s);
        }

        public static void Panel(Rect r, string header = null, string sub = null)
        {
            GUI.Box(r, GUIContent.none, Get("frame"));
            var inner = new Rect(r.x + 12, r.y + 12, r.width - 24, r.height - 32);
            GUI.Box(inner, GUIContent.none, Get("parchment"));
            if (header != null)
            {
                GUI.Box(new Rect(inner.x, inner.y, inner.width, sub != null ? 78 : 58), GUIContent.none, Get("header"));
                var hs = new GUIStyle(Get("h1")); hs.normal.textColor = Cream;
                GUI.Label(new Rect(inner.x + 22, inner.y + 8, inner.width - 100, 40), header, hs);
                if (sub != null) { var ss = new GUIStyle(Get("small")); ss.normal.textColor = Shapes.Hex("#FBE7C4"); GUI.Label(new Rect(inner.x + 22, inner.y + 44, inner.width - 100, 24), sub, ss); }
            }
        }

        public static void Bar(Rect r, float k, Color fill)
        {
            GUI.DrawTexture(r, Round(Line, clear, 0, clear, 0, 6));
            if (k > 0.01f) GUI.DrawTexture(new Rect(r.x, r.y, Mathf.Max(r.height, r.width * Mathf.Clamp01(k)), r.height), Round(fill, clear, 0, clear, 0, 6));
        }

        // Segmented progress, like the mockup's order note.
        public static void Pips(Rect r, int have, int need, Color fill)
        {
            need = Mathf.Max(1, need);
            if (need > 12) { Bar(r, have / (float)need, fill); return; }
            float gap = 5f, w = (r.width - gap * (need - 1)) / need;
            for (int i = 0; i < need; i++)
                GUI.DrawTexture(new Rect(r.x + i * (w + gap), r.y, w, r.height), Round(i < have ? fill : Line, clear, 0, clear, 0, 4));
        }

        public static void Chip(Rect r, string text, Color bg, Color fg)
        {
            var s = new GUIStyle(Get("tiny")) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            s.normal.textColor = fg; s.fontStyle = FontStyle.Bold;
            GUI.DrawTexture(r, Round(bg, clear, 0, clear, 0, 9));
            GUI.Label(r, text, s);
        }

        public static float ChipWidth(string text) { return Get("tiny").CalcSize(new GUIContent(text)).x + 18; }

        public static void Tile(Rect r, Color c) { GUI.DrawTexture(r, Round(c, clear, 0, clear, 0, 12)); }

        // A chunky tilted block standing in for an item's icon until real art arrives.
        public static void Icon(Rect r, Color c, float tilt = -8f)
        {
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(tilt, r.center);
            GUI.DrawTexture(r, Round(c, clear, 0, Color.Lerp(c, Color.black, 0.35f), 4, 8));
            GUI.matrix = m;
        }

        public static void Dot(Vector2 c, float rad, Color col, Color lip)
        {
            GUI.DrawTexture(new Rect(c.x - rad, c.y - rad, rad * 2, rad * 2 + 2), Round(col, clear, 0, lip, 2, 10));
        }

        public static float Key(float x, float y, string key, string what)
        {
            var ks = Get("key"); var kc = new GUIContent(key); var sz = ks.CalcSize(kc);
            float kw = Mathf.Max(26, sz.x);
            GUI.Box(new Rect(x, y, kw, 24), kc, ks);
            var hs = Get("hint"); var wc = new GUIContent(what); var ws = hs.CalcSize(wc);
            var shadow = new GUIStyle(hs); shadow.normal.textColor = new Color(0.15f, 0.09f, 0.04f, 0.7f);
            GUI.Label(new Rect(x + kw + 7, y + 3, ws.x, 22), what, shadow);
            GUI.Label(new Rect(x + kw + 6, y + 2, ws.x, 22), what, hs);
            return kw + 6 + ws.x + 16;
        }

        public static float KeyWidth(string key, string what)
        {
            return Mathf.Max(26, Get("key").CalcSize(new GUIContent(key)).x) + 6 + Get("hint").CalcSize(new GUIContent(what)).x + 16;
        }

        public static void ShadowLabel(Rect r, string text, GUIStyle s, Color shadow)
        {
            var sh = new GUIStyle(s); sh.normal.textColor = shadow;
            GUI.Label(new Rect(r.x + 2, r.y + 3, r.width, r.height), text, sh);
            GUI.Label(r, text, s);
        }
    }
}
