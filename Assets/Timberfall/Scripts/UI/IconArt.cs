using System;
using System.Collections.Generic;

namespace Timberfall
{
    // A tiny vector painter for item icons: polygons, smooth blobs, circles, strokes and gradients,
    // supersampled for smooth edges, then finished with a soft ink outline and a drop shadow, like
    // cozy game stickers. Pure C# with no UnityEngine types, so the icons can be previewed and
    // checked outside Unity too. Icons.cs turns the pixels into textures.
    public sealed class IconCanvas
    {
        public struct Col
        {
            public float r, g, b, a;
            public Col(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        }

        public static Col Hex(string h, float a = 1f)
        {
            h = h.TrimStart('#');
            int v = Convert.ToInt32(h.Substring(0, 6), 16);
            return new Col(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, a);
        }
        public static Col Mix(Col x, Col y, float t) { return new Col(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t); }
        static readonly Col White = new Col(1, 1, 1, 1), Black = new Col(0, 0, 0, 1);

        // ---------- paints (colour as a function of position, in icon units) ----------
        public abstract class Paint
        {
            public virtual void Prepare(float x0, float y0, float x1, float y1) { }
            public abstract Col At(float x, float y);
        }
        sealed class Flat : Paint { readonly Col c; public Flat(Col c) { this.c = c; } public override Col At(float x, float y) { return c; } }
        sealed class VGrad : Paint
        {
            readonly Col top, bot; float y0, y1;
            public VGrad(Col t, Col b) { top = t; bot = b; }
            public override void Prepare(float x0, float a, float x1, float b) { y0 = a; y1 = b; }
            public override Col At(float x, float y) { float t = y1 > y0 ? (y - y0) / (y1 - y0) : 0.5f; return Mix(top, bot, t < 0 ? 0 : t > 1 ? 1 : t); }
        }
        sealed class Radial : Paint
        {
            readonly Col c; float cx, cy, r;
            public Radial(Col c) { this.c = c; }
            public override void Prepare(float x0, float y0, float x1, float y1) { cx = (x0 + x1) / 2; cy = (y0 + y1) / 2; r = Math.Max(0.01f, Math.Min(x1 - x0, y1 - y0) / 2); }
            public override Col At(float x, float y)
            {
                float d = (float)Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / r;
                float k = d >= 1 ? 0 : (1 - d) * (1 - d);
                return new Col(c.r, c.g, c.b, c.a * k);
            }
        }
        public static Paint F(string hex, float a = 1f) { return new Flat(Hex(hex, a)); }
        // shaded: lighter at the top of the shape, darker at the bottom, which gives everything a bit of volume
        public static Paint S(string hex, float k = 0.22f) { var c = Hex(hex); return new VGrad(Mix(c, White, k * 0.85f), Mix(c, Black, k)); }
        public static Paint V(string top, string bot) { return new VGrad(Hex(top), Hex(bot)); }
        public static Paint Glow(string hex, float a = 1f) { return new Radial(Hex(hex, a)); }

        // ---------- canvas ----------
        public readonly int Size;
        const int SS = 3;
        readonly int M;
        readonly float k;
        float[] R, G, B, A;              // current layer (premultiplied)
        readonly float[] mR, mG, mB, mA; // main layer: gets the ink outline
        float[] bR, bG, bB, bA;          // back layer: glows and halos, no outline
        byte[] clip; bool clipping, defining;
        public float Outline = 3.0f;     // outline width in pixels at 128 px

        struct Mat { public float a, b, c, d, e, f; }
        Mat m = new Mat { a = 1, d = 1 };
        readonly Stack<Mat> stack = new Stack<Mat>();

        public IconCanvas(int size)
        {
            Size = size; M = size * SS; k = M / 100f;
            mR = new float[M * M]; mG = new float[M * M]; mB = new float[M * M]; mA = new float[M * M];
            R = mR; G = mG; B = mB; A = mA;
        }

        public void Back()
        {
            if (bR == null) { bR = new float[M * M]; bG = new float[M * M]; bB = new float[M * M]; bA = new float[M * M]; }
            R = bR; G = bG; B = bB; A = bA;
        }
        public void Front() { R = mR; G = mG; B = mB; A = mA; }

        // ---------- transforms ----------
        public void Push() { stack.Push(m); }
        public void Pop() { m = stack.Pop(); }
        void Apply(Mat l)
        {
            var o = m;
            m = new Mat
            {
                a = o.a * l.a + o.c * l.b, b = o.b * l.a + o.d * l.b,
                c = o.a * l.c + o.c * l.d, d = o.b * l.c + o.d * l.d,
                e = o.a * l.e + o.c * l.f + o.e, f = o.b * l.e + o.d * l.f + o.f,
            };
        }
        public void Translate(float x, float y) { Apply(new Mat { a = 1, d = 1, e = x, f = y }); }
        // positive degrees turn clockwise on screen (y points down)
        public void Rotate(float deg, float px = 0, float py = 0)
        {
            float r = deg * (float)Math.PI / 180f, cs = (float)Math.Cos(r), sn = (float)Math.Sin(r);
            Translate(px, py); Apply(new Mat { a = cs, b = sn, c = -sn, d = cs }); Translate(-px, -py);
        }
        public void Scale(float sx, float sy, float px = 0, float py = 0) { Translate(px, py); Apply(new Mat { a = sx, d = sy }); Translate(-px, -py); }

        // ---------- clipping: shapes drawn between BeginClip and EndClip become a stencil ----------
        public void BeginClip() { if (clip == null) clip = new byte[M * M]; else Array.Clear(clip, 0, clip.Length); defining = true; clipping = false; }
        public void EndClip() { defining = false; clipping = true; }
        public void NoClip() { clipping = false; defining = false; }

        // ---------- the one real primitive: a filled polygon ----------
        readonly List<float> xs = new List<float>();
        readonly List<int> ws = new List<int>();

        public void Fill(Paint p, List<float> pts)
        {
            int n = pts.Count / 2;
            if (n < 3) return;
            var P = new float[n * 2];
            float minx = 1e9f, miny = 1e9f, maxx = -1e9f, maxy = -1e9f;
            float ux0 = 1e9f, uy0 = 1e9f, ux1 = -1e9f, uy1 = -1e9f;
            for (int i = 0; i < n; i++)
            {
                float x = pts[i * 2], y = pts[i * 2 + 1];
                float tx = m.a * x + m.c * y + m.e, ty = m.b * x + m.d * y + m.f;
                ux0 = Math.Min(ux0, tx); uy0 = Math.Min(uy0, ty); ux1 = Math.Max(ux1, tx); uy1 = Math.Max(uy1, ty);
                tx *= k; ty *= k;
                P[i * 2] = tx; P[i * 2 + 1] = ty;
                minx = Math.Min(minx, tx); miny = Math.Min(miny, ty); maxx = Math.Max(maxx, tx); maxy = Math.Max(maxy, ty);
            }
            p.Prepare(ux0, uy0, ux1, uy1);
            int y0 = Math.Max(0, (int)Math.Floor(miny)), y1 = Math.Min(M - 1, (int)Math.Ceiling(maxy));
            for (int y = y0; y <= y1; y++)
            {
                float sy = y + 0.5f;
                xs.Clear(); ws.Clear();
                for (int i = 0; i < n; i++)
                {
                    float ax = P[i * 2], ay = P[i * 2 + 1];
                    int j = (i + 1) % n;
                    float bx = P[j * 2], by = P[j * 2 + 1];
                    if ((ay <= sy && by > sy) || (by <= sy && ay > sy))
                    {
                        float x = ax + (sy - ay) / (by - ay) * (bx - ax);
                        int w = by > ay ? 1 : -1;
                        int at = xs.Count;
                        while (at > 0 && xs[at - 1] > x) at--;
                        xs.Insert(at, x); ws.Insert(at, w);
                    }
                }
                int wind = 0;
                for (int i = 0; i < xs.Count - 1; i++)
                {
                    wind += ws[i];
                    if (wind == 0) continue;
                    int xa = Math.Max(0, (int)Math.Ceiling(xs[i] - 0.5f)), xb = Math.Min(M, (int)Math.Ceiling(xs[i + 1] - 0.5f));
                    Span(p, y, xa, xb);
                }
            }
        }

        void Span(Paint p, int y, int xa, int xb)
        {
            int row = y * M;
            float iy = (y + 0.5f) / k;
            for (int x = xa; x < xb; x++)
            {
                int i = row + x;
                if (defining) { clip[i] = 1; continue; }
                if (clipping && clip[i] == 0) continue;
                var c = p.At((x + 0.5f) / k, iy);
                float a = c.a;
                if (a <= 0) continue;
                float ia = 1 - a;
                R[i] = c.r * a + R[i] * ia; G[i] = c.g * a + G[i] * ia; B[i] = c.b * a + B[i] * ia; A[i] = a + A[i] * ia;
            }
        }

        // ---------- shapes (all in icon units: 0..100, y down) ----------
        static List<float> L(params float[] v) { return new List<float>(v); }
        public void Poly(Paint p, params float[] xy) { Fill(p, L(xy)); }
        public void Rect(Paint p, float x, float y, float w, float h) { Poly(p, x, y, x + w, y, x + w, y + h, x, y + h); }
        public void Ell(Paint p, float cx, float cy, float rx, float ry, int n = 56)
        {
            var pts = new List<float>(n * 2);
            for (int i = 0; i < n; i++) { double a = i * Math.PI * 2 / n; pts.Add(cx + rx * (float)Math.Cos(a)); pts.Add(cy + ry * (float)Math.Sin(a)); }
            Fill(p, pts);
        }
        public void Circ(Paint p, float cx, float cy, float r) { Ell(p, cx, cy, r, r); }
        public void RRect(Paint p, float x, float y, float w, float h, float r)
        {
            r = Math.Min(r, Math.Min(w, h) / 2);
            var pts = new List<float>();
            Corner(pts, x + w - r, y + r, r, -90, 0);
            Corner(pts, x + w - r, y + h - r, r, 0, 90);
            Corner(pts, x + r, y + h - r, r, 90, 180);
            Corner(pts, x + r, y + r, r, 180, 270);
            Fill(p, pts);
        }
        static void Corner(List<float> pts, float cx, float cy, float r, float a0, float a1)
        {
            const int n = 8;
            for (int i = 0; i <= n; i++) { double a = (a0 + (a1 - a0) * i / n) * Math.PI / 180; pts.Add(cx + r * (float)Math.Cos(a)); pts.Add(cy + r * (float)Math.Sin(a)); }
        }
        // a straight stroke with round ends
        public void Line(Paint p, float x0, float y0, float x1, float y1, float w)
        {
            float th = (float)Math.Atan2(y1 - y0, x1 - x0) * 180f / (float)Math.PI, r = w / 2;
            var pts = new List<float>();
            ArcPts(pts, x1, y1, r, th - 90, th + 90, 10);
            ArcPts(pts, x0, y0, r, th + 90, th + 270, 10);
            Fill(p, pts);
        }
        static void ArcPts(List<float> pts, float cx, float cy, float r, float a0, float a1, int n)
        {
            for (int i = 0; i <= n; i++) { double a = (a0 + (a1 - a0) * i / n) * Math.PI / 180; pts.Add(cx + r * (float)Math.Cos(a)); pts.Add(cy + r * (float)Math.Sin(a)); }
        }
        // a thick curved band (degrees, 0 = right, 90 = down)
        public void Arc(Paint p, float cx, float cy, float r, float a0, float a1, float w)
        {
            int n = Math.Max(8, (int)(Math.Abs(a1 - a0) / 6));
            var pts = new List<float>();
            ArcPts(pts, cx, cy, r + w / 2, a0, a1, n);
            var inner = new List<float>();
            ArcPts(inner, cx, cy, r - w / 2, a0, a1, n);
            for (int i = inner.Count / 2 - 1; i >= 0; i--) { pts.Add(inner[i * 2]); pts.Add(inner[i * 2 + 1]); }
            Fill(p, pts);
        }
        // a full ring
        public void Ring(Paint p, float cx, float cy, float r, float w) { Arc(p, cx, cy, r, 0, 180, w); Arc(p, cx, cy, r, 180, 360, w); }
        // a smooth closed shape through the given points (Catmull-Rom)
        public void Blob(Paint p, params float[] xy)
        {
            int n = xy.Length / 2;
            var pts = new List<float>(n * 20);
            for (int i = 0; i < n; i++)
            {
                int i0 = (i - 1 + n) % n, i2 = (i + 1) % n, i3 = (i + 2) % n;
                for (int s = 0; s < 10; s++)
                {
                    float t = s / 10f, t2 = t * t, t3 = t2 * t;
                    for (int c = 0; c < 2; c++)
                    {
                        float p0 = xy[i0 * 2 + c], p1 = xy[i * 2 + c], p2 = xy[i2 * 2 + c], p3 = xy[i3 * 2 + c];
                        pts.Add(0.5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3));
                    }
                }
            }
            Fill(p, pts);
        }
        // an open smooth stroke through the points
        public void Curve(Paint p, float w, params float[] xy)
        {
            int n = xy.Length / 2;
            var mid = new List<float>();
            for (int i = 0; i < n - 1; i++)
            {
                int i0 = Math.Max(0, i - 1), i2 = i + 1, i3 = Math.Min(n - 1, i + 2);
                for (int s = 0; s < 8; s++)
                {
                    float t = s / 8f, t2 = t * t, t3 = t2 * t;
                    for (int c = 0; c < 2; c++)
                    {
                        float p0 = xy[i0 * 2 + c], p1 = xy[i * 2 + c], p2 = xy[i2 * 2 + c], p3 = xy[i3 * 2 + c];
                        mid.Add(0.5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3));
                    }
                }
            }
            mid.Add(xy[(n - 1) * 2]); mid.Add(xy[(n - 1) * 2 + 1]);
            for (int i = 0; i < mid.Count / 2 - 1; i++) Line(p, mid[i * 2], mid[i * 2 + 1], mid[i * 2 + 2], mid[i * 2 + 3], w);
        }
        // a four-point sparkle
        public void Star(Paint p, float cx, float cy, float r)
        {
            var pts = new List<float>();
            for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4 - Math.PI / 2; float rr = i % 2 == 0 ? r : r * 0.3f; pts.Add(cx + rr * (float)Math.Cos(a)); pts.Add(cy + rr * (float)Math.Sin(a)); }
            Fill(p, pts);
        }

        // ---------- finishing: downsample, ink outline, drop shadow ----------
        // Returns straight-alpha RGBA bytes, top row first.
        public byte[] Finish(bool outline = true)
        {
            int N = Size, n = N * N;
            var fr = new float[n]; var fg = new float[n]; var fb = new float[n]; var fa = new float[n];
            Down(mR, mG, mB, mA, fr, fg, fb, fa);
            float[] br = null, bg = null, bb = null, ba = null;
            if (bR != null) { br = new float[n]; bg = new float[n]; bb = new float[n]; ba = new float[n]; Down(bR, bG, bB, bA, br, bg, bb, ba); }
            var ol = new float[n];
            float ro = outline ? Outline * N / 128f : 0f;
            if (outline)
            {
                int ri = (int)Math.Ceiling(ro + 1);
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float best = 0;
                        for (int dy = -ri; dy <= ri; dy++)
                        {
                            int yy = y + dy; if (yy < 0 || yy >= N) continue;
                            for (int dx = -ri; dx <= ri; dx++)
                            {
                                int xx = x + dx; if (xx < 0 || xx >= N) continue;
                                float a = fa[yy * N + xx]; if (a <= best) continue;
                                float d = (float)Math.Sqrt(dx * dx + dy * dy), w = ro + 0.5f - d;
                                if (w <= 0) continue;
                                a *= w > 1 ? 1 : w;
                                if (a > best) best = a;
                            }
                        }
                        ol[y * N + x] = best;
                    }
            }
            else Array.Copy(fa, ol, n);
            var ink = Hex("#4A2F1D"); var shadow = Hex("#2A1A0E");
            int sh = (int)Math.Round(N * 4f / 128f);
            var outp = new byte[n * 4];
            for (int i = 0; i < n; i++)
            {
                int y = i / N, x = i % N;
                float sa = y - sh >= 0 ? ol[(y - sh) * N + x] * 0.28f : 0f;
                // shadow, then back layer, then outline, then the icon itself (premultiplied "over")
                float r = shadow.r * sa, g = shadow.g * sa, b = shadow.b * sa, a = sa;
                if (ba != null) { float t = 1 - ba[i]; r = br[i] + r * t; g = bg[i] + g * t; b = bb[i] + b * t; a = ba[i] + a * t; }
                if (outline) { float oa = ol[i], t = 1 - oa; r = ink.r * oa + r * t; g = ink.g * oa + g * t; b = ink.b * oa + b * t; a = oa + a * t; }
                { float t = 1 - fa[i]; r = fr[i] + r * t; g = fg[i] + g * t; b = fb[i] + b * t; a = fa[i] + a * t; }
                if (a > 0.0001f) { r /= a; g /= a; b /= a; }
                outp[i * 4] = B8(r); outp[i * 4 + 1] = B8(g); outp[i * 4 + 2] = B8(b); outp[i * 4 + 3] = B8(a);
            }
            return outp;
        }

        static byte B8(float v) { v = v < 0 ? 0 : v > 1 ? 1 : v; return (byte)(v * 255f + 0.5f); }

        void Down(float[] r, float[] g, float[] b, float[] a, float[] or, float[] og, float[] ob, float[] oa)
        {
            int N = Size; float inv = 1f / (SS * SS);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float sr = 0, sg = 0, sb = 0, sa = 0;
                    for (int j = 0; j < SS; j++)
                    {
                        int row = (y * SS + j) * M + x * SS;
                        for (int i = 0; i < SS; i++) { sr += r[row + i]; sg += g[row + i]; sb += b[row + i]; sa += a[row + i]; }
                    }
                    int o = y * N + x;
                    or[o] = sr * inv; og[o] = sg * inv; ob[o] = sb * inv; oa[o] = sa * inv;
                }
        }
    }

    // The pictures themselves: every shop item and tool, drawn in a chunky, warm, hand-made style.
    public static class IconArt
    {
        // keep in step with Machine.Tiers colours
        static readonly string[] DenColors = { "#8C6B4A", "#5E8C6A", "#4A4F57", "#7FB3D5", "#C9A13B" };

        public static readonly string[] All =
        {
            "axe0", "axe1", "axe2", "axe3", "axe4", "bucksaw", "pike", "strap", "pouch", "seed_apple", "seed_pine", "seed_birch", "seed_willow",
            "lantern", "cap", "flannel", "charm", "hickory", "whetstone", "harness", "mill", "bench", "den0", "den1", "den2", "den3", "den4",
            "windbreak", "conveyor", "mat", "wagon", "trailer", "truck", "flatbed", "tractor", "coin", "lock", "gauge",
            "arrow", "cabin", "shop", "flag", "cart",
            "tree_apple", "tree_pine", "tree_birch", "tree_willow", "tree_ember", "shard", "tree_star", "tree_puff", "tree_frost", "tree_jade", "tree_brink",
            "odd_ghost", "odd_gold", "odd_twist", "odd_hollow", "odd_lantern", "book",
        };

        public static bool Has(string id)
        {
            foreach (var a in All) if (a == id) return true;
            return false;
        }

        static IconCanvas.Paint F(string h, float a = 1f) { return IconCanvas.F(h, a); }
        static IconCanvas.Paint S(string h, float k = 0.22f) { return IconCanvas.S(h, k); }

        public static byte[] Paint(string id, int size)
        {
            var c = new IconCanvas(size);
            bool outline = true;
            switch (id)
            {
                case "axe0": Axe(c, 0, false); break;
                case "axe1": Axe(c, 1, false); break;
                case "axe2": Axe(c, 2, false); break;
                case "axe3": Axe(c, 3, false); break;
                case "axe4": Axe(c, 4, false); break;
                case "hickory": Hickory(c); break;
                case "whetstone": Whetstone(c); break;
                case "harness": Harness(c); break;
                case "bucksaw": Bucksaw(c); break;
                case "pike": Pike(c); break;
                case "strap": Strap(c); break;
                case "pouch": Pouch(c); break;
                case "seed_apple": SeedApple(c); break;
                case "seed_pine": SeedPine(c); break;
                case "seed_birch": SeedBirch(c); break;
                case "seed_willow": SeedWillow(c); break;
                case "lantern": Lantern(c); break;
                case "cap": Cap(c); break;
                case "flannel": Flannel(c); break;
                case "charm": Charm(c); break;
                case "mill": Mill(c); break;
                case "bench": Bench(c); break;
                case "windbreak": Windbreak(c); break;
                case "conveyor": Conveyor(c); break;
                case "mat": Mat(c); break;
                case "wagon": Wagon(c); break;
                case "trailer": Trailer(c); break;
                case "truck": Truck(c, "#E0702A", "#B8521F", false); break;
                case "flatbed": Truck(c, "#3F8F8A", "#2E6E6A", true); break;
                case "tractor": Tractor(c); break;
                case "coin": Coin(c); break;
                case "lock": Lock(c); break;
                case "gauge": Gauge(c); break;
                case "arrow": Arrow(c); break;
                case "cabin": Cabin(c); break;
                case "shop": Shop(c); break;
                case "flag": Flag(c); break;
                case "cart": Cart(c); break;
                case "tree_apple": TreeIcon(c, 0, "#7A4E2D", "#5E9E45", "#4F8F3A"); break;
                case "tree_pine": TreeIcon(c, 1, "#6B4A2E", "#3D7A49", "#2F6B3E"); break;
                case "tree_birch": TreeIcon(c, 2, "#ECE7DA", "#D9D46A", "#C4CF6A"); break;
                case "tree_willow": TreeIcon(c, 3, "#3F4A44", "#4FD1B8", "#3AA894"); break;
                case "tree_ember":
                    c.Back(); c.Circ(IconCanvas.Glow("#FF8A3D", 0.75f), 50, 40, 44); c.Front();
                    EmberTree(c);
                    break;
                case "shard":
                    c.Back(); c.Circ(IconCanvas.Glow("#FF7A3D", 0.85f), 50, 50, 42); c.Front();
                    Shard(c);
                    break;
                case "tree_star":
                    c.Back(); c.Circ(IconCanvas.Glow("#BFD0FF", 0.85f), 50, 40, 44); c.Front();
                    StarTree(c);
                    break;
                case "tree_puff": PuffTree(c); break;
                case "tree_frost": FrostTree(c); break;
                case "tree_jade":
                    c.Back(); c.Circ(IconCanvas.Glow("#57D69A", 0.8f), 50, 40, 44); c.Front();
                    TreeIcon(c, 3, "#AEB8AA", "#2FB27A", "#57D69A");
                    break;
                case "tree_brink":
                    c.Back(); c.Circ(IconCanvas.Glow("#FFD66B", 0.8f), 50, 40, 44); c.Front();
                    TreeIcon(c, 1, "#3E3530", "#F2C24A", "#E0A92E");
                    break;
                case "odd_ghost":
                    c.Back(); c.Circ(IconCanvas.Glow("#EAF6FF", 0.9f), 50, 44, 44); c.Front();
                    TreeIcon(c, 2, "#FAFAF4", "#EEF4F8", "#DCE8EE");
                    c.Star(F("#FFFFFF"), 76, 22, 6); c.Star(F("#FFFFFF"), 24, 30, 4);
                    break;
                case "odd_gold":
                    c.Back(); c.Circ(IconCanvas.Glow("#FFE08A", 0.8f), 50, 40, 42); c.Front();
                    TreeIcon(c, 0, "#8A5A2B", "#F2C14E", "#E0A23B");
                    c.Star(F("#FFFFFF"), 70, 20, 7); c.Star(F("#FFF6D0"), 30, 28, 5); c.Star(F("#FFFFFF"), 62, 46, 4);
                    break;
                case "odd_twist": TreeIcon(c, 4, "#7A5230", "#3D7A49", "#2F6B3E"); break;
                case "odd_hollow": TreeIcon(c, 5, "#7A4E2D", "#6FA845", "#5E9E45"); break;
                case "odd_lantern":
                    c.Back(); c.Circ(IconCanvas.Glow("#9FF5E0", 1f), 50, 46, 46); c.Front();
                    TreeIcon(c, 3, "#3F4A44", "#8FF0DA", "#5FD9C0");
                    c.Circ(F("#FFF6B0"), 20, 34, 3); c.Circ(F("#FFF6B0"), 82, 28, 3.5f); c.Circ(F("#FFF6B0"), 76, 64, 2.5f); c.Circ(F("#FFF6B0"), 26, 70, 2.5f);
                    break;
                case "book": Book(c); break;
                default:
                    if (id.StartsWith("den")) { int t; int.TryParse(id.Substring(3), out t); Densifier(c, Math.Max(0, Math.Min(4, t))); }
                    else Crate(c);
                    break;
            }
            return c.Finish(outline);
        }

        // ---------- tools ----------
        static void Axe(IconCanvas c, int tier, bool hickory)
        {
            string wood = hickory ? "#9C6B3C" : "#D2A86E";
            c.Push(); c.Scale(0.86f, 0.86f, 50, 54); c.Translate(-6, 2);
            c.Line(S(wood, 0.25f), 22, 88, 63, 24, 10);
            c.Line(F("#FFFFFF", 0.35f), 24.5f, 82, 58, 31, 2.2f);
            // leather grip near the bottom
            for (int i = 0; i < 3; i++)
            {
                float t = 0.08f + i * 0.07f, x = 22 + (63 - 22) * t, y = 88 + (24 - 88) * t;
                c.Line(F("#6B3F22"), x - 5.2f, y - 3.2f, x + 5.2f, y + 3.4f, 3.4f);
            }
            c.Push(); c.Translate(63, 24); c.Rotate(33f);
            if (tier == 0)
            {
                // a chipped flint wedge lashed on with twine: small and scrappy on purpose
                c.Poly(S("#8C8F93", 0.28f), -6, -12, 8, -15, 20, -16, 28, -10, 31, -2, 29, 8, 22, 15, 10, 14, -4, 12, -8, 0);
                c.Poly(F("#6D7075"), 20, -16, 28, -10, 23, -5, 16, -10);
                c.Poly(F("#6D7075"), 22, 15, 29, 8, 24, 5, 17, 9);
                c.Poly(F("#B9BCC0"), 8, -15, 16, -10, 11, -3, 3, -8);
                for (int i = 0; i < 3; i++) c.Line(F("#C8A76A"), -9, -5 + i * 5, 9, -8 + i * 5, 2.8f);
                c.Line(F("#E8D3A8", 0.8f), -8, -6, 8, -9, 0.9f);
            }
            else if (tier >= 3)
            {
                // tier 3, the Ridgeforged axe: blue-black steel, an ice-pale edge and the ridge's peaks engraved on the cheek
                // tier 4, the Emberglass axe: a black glass head with a glowing orange edge and cracks
                bool ember = tier == 4;
                c.Scale(ember ? 1.2f : 1.16f, ember ? 1.2f : 1.16f);
                string body = ember ? "#2B2230" : "#4E6675", edge = ember ? "#FF9A3C" : "#D9F0FA", poll = ember ? "#1C1620" : "#3A4E5A";
                c.RRect(S(poll), -15, -8, 8, 16, 2.5f);
                c.Poly(S(body, 0.3f), 6, -10, 18, -13, 28, -22, 31, -23.5f, 35, -11, 36.5f, 0, 35, 11, 30.5f, 22.5f, 26.5f, 20.5f, 17, 11, 6, 10);
                c.Poly(F(edge), 28, -22, 31, -23.5f, 35, -11, 36.5f, 0, 35, 11, 30.5f, 22.5f, 27.6f, 20, 31.5f, 9, 32.5f, 0, 31.5f, -9);
                if (ember)
                {
                    c.Poly(F("#FFD27A", 0.9f), 31, -16, 33.5f, -8, 34.2f, 0, 33.5f, 8, 31, 15, 32.2f, 6, 32.6f, 0, 32.2f, -6);
                    c.Line(F("#FF7A2A", 0.9f), 10, -6, 17, -2, 1.4f); c.Line(F("#FF7A2A", 0.9f), 17, -2, 22, -7, 1.2f);
                    c.Line(F("#FF7A2A", 0.8f), 12, 6, 19, 4, 1.2f);
                }
                else
                {
                    c.Line(F("#9FC3D4"), 9, 4, 13, -2, 1.4f); c.Line(F("#9FC3D4"), 13, -2, 16, 2, 1.4f);
                    c.Line(F("#9FC3D4"), 16, 2, 20, -5, 1.4f); c.Line(F("#9FC3D4"), 20, -5, 24, 3, 1.4f);
                }
                c.RRect(S(body, 0.34f), -9, -11, 18, 22, 3.5f);
                c.Line(F("#FFFFFF", 0.4f), -6, -8, 4, -8, 1.6f);
                c.RRect(S(ember ? "#E0702A" : "#C9A24A"), -7.5f, 11, 15, 5, 2);
            }
            else
            {
                bool steel = tier == 2;
                if (steel) c.Scale(1.12f, 1.12f);
                string body = steel ? "#AAB3BC" : "#737880", edge = steel ? "#F4F8FA" : "#D3D8DD", poll = steel ? "#8B949D" : "#5D6167";
                c.RRect(S(poll), -15, -8, 8, 16, 2.5f);
                c.Poly(S(body, 0.26f), 6, -10, 18, -12, 28, -20, 31, -21.5f, 34.5f, -10, 35.5f, 0, 34.5f, 10, 30.5f, 20.5f, 26.5f, 19, 17, 11, 6, 10);
                c.Poly(F(edge), 28, -20, 31, -21.5f, 34.5f, -10, 35.5f, 0, 34.5f, 10, 30.5f, 20.5f, 27.6f, 18.4f, 31, 9, 32, 0, 31, -9);
                c.RRect(S(body, 0.3f), -9, -11, 18, 22, 3.5f);
                c.Line(F("#FFFFFF", 0.45f), -6, -8, 4, -8, 1.6f);
                if (steel) c.RRect(S("#C9A24A"), -7.5f, 11, 15, 5, 2);
                else { c.Circ(S("#B0B4B8"), 0, -4.5f, 2); c.Circ(S("#B0B4B8"), 0, 4.5f, 2); }
            }
            c.Pop();
            c.Pop();
        }

        static void Hickory(IconCanvas c)
        {
            // a dark hickory handle with a curved "fawn's foot" end and a speed swoosh
            c.Blob(S("#9C6B3C", 0.25f), 66, 16, 74, 22, 40, 70, 30, 86, 20, 92, 14, 86, 22, 76, 30, 66);
            c.BeginClip(); c.Blob(F("#000000"), 66, 16, 74, 22, 40, 70, 30, 86, 20, 92, 14, 86, 22, 76, 30, 66); c.EndClip();
            for (int i = 0; i < 4; i++) c.Line(F("#6E4426", 0.6f), 30 + i * 4, 92, 80 + i * 4, 12, 1.1f);
            c.Line(F("#FFFFFF", 0.35f), 64, 21, 30, 71, 2.0f);
            c.NoClip();
            for (int i = 0; i < 3; i++) c.Line(F("#5A3A24"), 19 + i * 3.5f, 74 + i * 3, 31 + i * 3.5f, 82 + i * 3, 3.2f);
            c.Arc(F("#FFFFFF", 0.95f), 66, 52, 22, -80, -10, 3.4f);
            c.Arc(F("#FFFFFF", 0.95f), 66, 52, 30, -70, -20, 3.0f);
        }

        static void Whetstone(IconCanvas c)
        {
            // a grey sharpening stone lying on a scrap of leather, with a glint of a fresh edge
            c.Blob(S("#8A5A33", 0.25f), 14, 70, 30, 58, 70, 54, 88, 64, 78, 80, 26, 84);
            c.Poly(S("#8C979B", 0.22f), 20, 64, 70, 30, 82, 44, 32, 78);
            c.Poly(F("#B7C0C4"), 22, 63, 70, 31, 74, 36, 26, 68);
            c.Line(F("#FFFFFF", 0.5f), 30, 62, 66, 37, 1.6f);
            c.Line(F("#FFFFFF", 0.95f), 70, 14, 70, 24, 2.4f);
            c.Line(F("#FFFFFF", 0.95f), 65, 19, 75, 19, 2.4f);
            c.Line(F("#FFF1B8", 0.95f), 84, 26, 84, 32, 2.0f);
            c.Line(F("#FFF1B8", 0.95f), 81, 29, 87, 29, 2.0f);
        }

        static void Harness(IconCanvas c)
        {
            // two crossed leather shoulder straps with a brass buckle and a hook for the log chain
            c.Line(S("#8A5A33", 0.25f), 22, 18, 74, 80, 11);
            c.Line(S("#7A4E2D", 0.25f), 78, 18, 26, 80, 11);
            c.Line(F("#E8D3A8", 0.7f), 24, 22, 70, 77, 1.2f);
            c.Line(F("#E8D3A8", 0.7f), 76, 22, 30, 77, 1.2f);
            c.RRect(S("#C9A13B", 0.25f), 40, 39, 20, 16, 3);
            c.RRect(S("#7A4E2D"), 45, 43, 10, 8, 2);
            c.Arc(S("#6D7177"), 50, 86, 7, 180, 360, 3.4f);
            c.Line(S("#6D7177"), 50, 58, 50, 80, 3.0f);
        }

        static void Bucksaw(IconCanvas c)
        {
            c.Line(S("#B07A45"), 28, 20, 23, 78, 7);
            c.Line(S("#B07A45"), 72, 20, 77, 78, 7);
            c.Line(S("#9C6B3E"), 26, 50, 74, 50, 5);
            c.Line(F("#E8D3A8"), 28, 20, 72, 20, 2.6f);
            c.Line(F("#D2B887"), 28, 23, 72, 17, 2.0f);
            c.Line(S("#8C5A33"), 49, 12, 53, 34, 3.6f);
            c.RRect(S("#C2C9D0", 0.18f), 14, 70, 72, 8, 1.5f);
            for (int i = 0; i < 17; i++) c.Poly(F("#8A9198"), 15 + i * 4.1f, 77.5f, 17 + i * 4.1f, 83.5f, 19 + i * 4.1f, 77.5f);
            c.Line(F("#FFFFFF", 0.6f), 18, 72.5f, 80, 72.5f, 1.3f);
            c.Circ(S("#6D7177"), 23.5f, 74, 2.4f); c.Circ(S("#6D7177"), 76.5f, 74, 2.4f);
        }

        static void Pike(IconCanvas c)
        {
            c.Line(S("#CFA46C", 0.25f), 16, 90, 72, 22, 6.5f);
            c.Line(F("#FFFFFF", 0.35f), 19, 84, 68, 25, 1.6f);
            c.Push(); c.Translate(72, 22); c.Rotate(39.5f);
            c.Arc(S("#5D6167"), 9, -1, 7.5f, 180, 430, 3.6f);
            c.Poly(S("#5D6167"), 14.5f, 3.5f, 9, 7.8f, 12, 1.8f);
            c.RRect(S("#6D7177"), -4.5f, -2, 9, 12, 2);
            c.Poly(S("#9AA1A8"), -3.6f, -1, 0, -20, 3.6f, -1);
            c.Line(F("#FFFFFF", 0.5f), -1, -4, -0.2f, -15, 1.0f);
            c.Pop();
        }

        static void Strap(IconCanvas c)
        {
            // an orange strap coiled into a loop, a yellow ratchet and a hook
            c.Arc(S("#C9772F"), 44, 50, 26, 120, 420, 9);
            c.Arc(F("#A85E22"), 44, 50, 26, 120, 420, 1.5f);
            c.Line(S("#C9772F"), 31, 72.5f, 58, 84, 9);
            c.Push(); c.Rotate(-18, 66, 74);
            c.RRect(S("#E8A838", 0.25f), 54, 64, 26, 18, 4);
            c.RRect(F("#7A4E1A"), 57, 70, 20, 6, 2);
            c.Line(S("#8C939A"), 78, 66, 92, 58, 4);
            c.Circ(S("#9AA1A8"), 67, 73, 4.2f);
            c.Line(F("#FFFFFF", 0.5f), 57, 66.5f, 77, 66.5f, 1.4f);
            c.Pop();
            c.Arc(S("#6D7177"), 24, 26, 7, 30, 300, 3.4f);
            c.Line(S("#6D7177"), 29, 31, 38, 30, 3.4f);
        }

        static void Pouch(IconCanvas c)
        {
            c.Blob(S("#B07A45", 0.25f), 30, 50, 24, 68, 32, 86, 50, 90, 68, 86, 76, 68, 70, 50, 60, 44, 40, 44);
            c.Blob(S("#B07A45", 0.2f), 33, 36, 38, 24, 50, 28, 62, 24, 67, 36, 58, 42, 42, 42);
            c.RRect(S("#7A4E2D"), 37, 38, 26, 8, 4);
            c.Curve(F("#E8D3A8"), 2.2f, 40, 42, 32, 50, 30, 58);
            c.Circ(F("#E8D3A8"), 30, 59, 2.8f);
            // a leaf patch and stitches
            c.Blob(S("#6DB053"), 50, 56, 60, 62, 58, 74, 50, 78, 42, 72, 42, 62);
            c.Line(F("#2F5A1F", 0.8f), 50, 59, 50, 76, 1.2f);
            for (int i = 0; i < 6; i++) c.Line(F("#F3E2C2", 0.7f), 33 + i * 7, 83 + (i == 0 || i == 5 ? -2 : 0), 36 + i * 7, 83.5f + (i == 0 || i == 5 ? -2 : 0), 1.2f);
            // seeds peeking out
            c.Ell(S("#8A5A33"), 44, 26, 4, 5);
            c.Ell(S("#6B4A2E"), 55, 25, 4, 5);
            c.Curve(F("#5E9E45"), 2.4f, 50, 26, 50, 16, 52, 10);
            c.Blob(S("#7FBF5A"), 52, 12, 62, 6, 66, 10, 58, 15);
        }

        static void Sprout(IconCanvas c, float x, float y)
        {
            c.Curve(F("#4F8F3A"), 3.2f, x, y, x - 1, y - 10, x + 1, y - 18);
            c.Blob(S("#7FBF5A"), x + 1, y - 17, x - 10, y - 26, x - 19, y - 23, x - 11, y - 15);
            c.Blob(S("#6DB053"), x + 1, y - 17, x + 9, y - 30, x + 19, y - 30, x + 12, y - 19);
            c.Line(F("#2F5A1F", 0.7f), x - 1, y - 18, x - 12, y - 22, 1.0f);
            c.Line(F("#2F5A1F", 0.7f), x + 2, y - 19, x + 13, y - 27, 1.0f);
        }

        static void SeedApple(IconCanvas c)
        {
            c.Blob(S("#8A5A33", 0.28f), 34, 70, 40, 54, 54, 44, 68, 46, 72, 60, 62, 74, 46, 80);
            c.Line(F("#FFFFFF", 0.4f), 44, 56, 54, 50, 2.4f);
            Sprout(c, 60, 46);
        }

        static void SeedPine(IconCanvas c)
        {
            // a pine cone with rows of scales and a little sprout
            c.Push(); c.Rotate(-20, 50, 60);
            c.Ell(S("#8A5A33"), 50, 62, 17, 26);
            for (int row = 0; row < 5; row++)
            {
                float y = 44 + row * 8.5f, w = row == 0 || row == 4 ? 2 : 3;
                for (int i = 0; i < w; i++)
                {
                    float x = 50 + (i - (w - 1) / 2f) * 10;
                    c.Poly(S("#A0703F"), x - 5, y, x, y + 7, x + 5, y);
                    c.Line(F("#5A3A24", 0.8f), x - 5, y, x + 5, y, 1.0f);
                }
            }
            c.RRect(S("#6B4A2E"), 47, 30, 6, 8, 2);
            c.Pop();
            Sprout(c, 45, 34);
        }

        static void SeedBirch(IconCanvas c)
        {
            // two winged birch seeds
            c.Scale(1.3f, 1.3f, 50, 56);
            for (int s = 0; s < 2; s++)
            {
                c.Push(); c.Rotate(s == 0 ? -25 : 20, 50, 55); c.Translate(s == 0 ? -10 : 12, s == 0 ? 0 : 6);
                c.Ell(S("#E8E08A", 0.2f), 40, 55, 11, 6);
                c.Ell(S("#E8E08A", 0.2f), 62, 55, 11, 6);
                c.Ell(S("#9C7A3C"), 51, 55, 5.5f, 9);
                c.Line(F("#B8A64A", 0.8f), 32, 55, 46, 55, 1); c.Line(F("#B8A64A", 0.8f), 56, 55, 70, 55, 1);
                c.Pop();
            }
            c.Star(F("#FFFFFF", 0.95f), 76, 26, 6);
        }

        static void SeedWillow(IconCanvas c)
        {
            c.Back(); c.Circ(IconCanvas.Glow("#7FF3E0", 0.9f), 50, 56, 40); c.Front();
            c.Blob(S("#4FD1B8", 0.25f), 38, 68, 42, 52, 52, 42, 64, 46, 68, 60, 60, 74, 46, 78);
            c.Ell(S("#9FF0FF", 0.15f), 54, 42, 13, 6);
            c.Line(F("#FFFFFF", 0.6f), 45, 55, 52, 49, 2.2f);
            c.Star(F("#FFFFFF"), 74, 30, 6); c.Star(F("#E6FFFA"), 26, 40, 4);
        }

        static void Lantern(IconCanvas c)
        {
            c.Back(); c.Circ(IconCanvas.Glow("#FFC060", 0.75f), 50, 60, 44); c.Front();
            c.Ring(S("#4A4A4F"), 50, 15, 6.5f, 3.2f);
            c.Poly(S("#56565C"), 25, 44, 50, 22, 75, 44);
            c.RRect(S("#45454A"), 25, 41, 50, 6, 2);
            c.RRect(IconCanvas.V("#FFF4C2", "#FFB347"), 35, 46, 30, 34, 4);
            c.Blob(F("#FFFFFF", 0.95f), 50, 54, 55, 64, 50, 72, 45, 64);
            c.Line(S("#4A4A4F"), 34, 46, 34, 81, 4); c.Line(S("#4A4A4F"), 66, 46, 66, 81, 4);
            c.Line(F("#4A4A4F"), 35, 63, 65, 63, 1.8f);
            c.RRect(S("#3E3E44"), 28, 80, 44, 7, 2.5f);
            c.Line(F("#FFFFFF", 0.4f), 30, 42.5f, 50, 25, 1.4f);
        }

        // ---------- style ----------
        static void Cap(IconCanvas c)
        {
            c.Blob(S("#5E8C6A", 0.25f), 18, 64, 22, 42, 36, 28, 56, 26, 72, 34, 80, 50, 80, 64);
            c.Blob(S("#4C765A", 0.25f), 62, 60, 82, 56, 96, 62, 90, 71, 68, 70);
            c.RRect(S("#4C765A"), 18, 60, 64, 7, 3);
            c.Push(); c.Rotate(-10, 38, 44);
            c.RRect(S("#D4AC45"), 30, 38, 16, 13, 2);
            for (int i = 0; i < 4; i++) c.Line(F("#FFF3CC", 0.8f), 32 + i * 4, 40, 33 + i * 4, 40, 1.1f);
            c.Pop();
            c.Circ(S("#4C765A"), 52, 27, 3.6f);
            c.Line(F("#FFFFFF", 0.35f), 30, 40, 44, 31, 2.4f);
            c.Line(F("#3E6449", 0.7f), 52, 28, 50, 60, 1.2f);
        }

        static void Flannel(IconCanvas c)
        {
            float[] shirt = { 30, 20, 42, 16, 50, 24, 58, 16, 70, 20, 90, 36, 81, 51, 72, 45, 72, 88, 28, 88, 28, 45, 19, 51, 10, 36 };
            c.Poly(S("#3E6B8C", 0.2f), shirt);
            c.BeginClip(); c.Poly(F("#000000"), shirt); c.EndClip();
            for (int i = 0; i < 6; i++) c.Rect(F("#24476A", 0.55f), 14 + i * 14, 10, 5, 90);
            for (int i = 0; i < 5; i++) c.Rect(F("#24476A", 0.55f), 0, 30 + i * 14, 100, 5);
            for (int i = 0; i < 6; i++) c.Rect(F("#C0392B", 0.45f), 20.5f + i * 14, 10, 1.3f, 90);
            c.NoClip();
            c.Line(F("#2A4A63"), 50, 34, 50, 88, 1.2f);
            for (int i = 0; i < 4; i++) c.Circ(S("#F3E6CC"), 53, 42 + i * 11, 1.9f);
            c.Poly(S("#C0392B"), 34, 18, 66, 18, 50, 40);
            c.BeginClip(); c.Poly(F("#000000"), 34, 18, 66, 18, 50, 40); c.EndClip();
            c.Circ(F("#FFFFFF", 0.85f), 44, 22, 1.4f); c.Circ(F("#FFFFFF", 0.85f), 55, 23, 1.4f); c.Circ(F("#FFFFFF", 0.85f), 50, 30, 1.4f);
            c.NoClip();
            c.Line(F("#FFFFFF", 0.3f), 15, 37, 27, 25, 2);
        }

        static void Charm(IconCanvas c)
        {
            c.Arc(F("#C8A76A"), 50, 22, 9, 150, 390, 2.6f);
            c.Line(F("#C8A76A"), 50, 31, 50, 40, 2.4f);
            c.Blob(S("#7FBF5A", 0.25f), 50, 40, 63, 52, 65, 68, 57, 81, 43, 81, 35, 68, 37, 52);
            c.Line(F("#3F7A2E", 0.75f), 50, 44, 50, 78, 1.4f);
            c.Line(F("#FFFFFF", 0.45f), 42, 54, 44, 68, 2.6f);
            c.RRect(S("#C9A13B"), 44, 37, 12, 6, 2);
            c.Blob(S("#6DB053"), 44, 40, 34, 34, 28, 38, 36, 43);
            c.Star(F("#FFF3B0"), 74, 42, 7); c.Star(F("#FFF3B0"), 27, 62, 4.5f); c.Star(F("#FFFFFF"), 70, 76, 3.8f);
        }

        // ---------- machines ----------
        static void Mill(IconCanvas c)
        {
            c.Circ(S("#CDD2D6", 0.18f), 56, 40, 19);
            for (int i = 0; i < 14; i++)
            {
                double a = i * Math.PI * 2 / 14; float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a);
                c.Poly(F("#9AA0A6"), 56 + ca * 18, 40 + sa * 18, 56 + (float)Math.Cos(a + 0.22) * 23, 40 + (float)Math.Sin(a + 0.22) * 23, 56 + (float)Math.Cos(a + 0.3) * 18, 40 + (float)Math.Sin(a + 0.3) * 18);
            }
            c.Circ(S("#6D7177"), 56, 40, 4.5f);
            c.Line(F("#FFFFFF", 0.5f), 44, 32, 52, 26, 1.8f);
            c.RRect(S("#9C6B3E", 0.22f), 14, 44, 70, 40, 5);
            c.RRect(S("#B5824F", 0.18f), 20, 50, 58, 28, 3);
            for (int i = 0; i < 3; i++) c.Line(F("#8C5A33", 0.6f), 22, 57 + i * 8, 76, 57 + i * 8, 1.1f);
            c.Poly(S("#7A4E2D"), 10, 28, 34, 28, 30, 44, 16, 44);
            c.RRect(S("#5A3A24"), 8, 25, 28, 5, 2);
            c.Poly(S("#6B4A2E"), 80, 68, 94, 72, 94, 82, 80, 80);
            c.RRect(S("#E8C79A"), 82, 62, 16, 5, 1.5f);
            c.Rect(F("#5A3A24"), 18, 84, 8, 5); c.Rect(F("#5A3A24"), 72, 84, 8, 5);
        }

        static void Bench(IconCanvas c)
        {
            c.Line(S("#7A4E2D"), 20, 52, 20, 86, 6);
            c.Line(S("#7A4E2D"), 84, 52, 84, 82, 6);
            c.Line(S("#7A4E2D"), 34, 60, 34, 92, 6.5f);
            c.Line(S("#8C5A33"), 22, 76, 82, 72, 3.5f);
            c.Poly(S("#C99B62", 0.15f), 10, 46, 70, 38, 92, 48, 32, 58);
            c.Poly(S("#9C6B3E"), 10, 46, 32, 58, 32, 65, 10, 53);
            c.Poly(S("#8C5A33"), 32, 58, 92, 48, 92, 55, 32, 65);
            for (int i = 0; i < 3; i++) c.Line(F("#B08155", 0.7f), 16 + i * 6, 47 + i * 3, 74 + i * 6, 39 + i * 3, 1.0f);
            // vise and a mallet
            c.RRect(S("#6D7177"), 12, 48, 9, 12, 2);
            c.Line(S("#9AA1A8"), 8, 60, 20, 63, 2.4f);
            c.Push(); c.Rotate(-14, 62, 34);
            c.Line(S("#B07A45"), 50, 40, 74, 34, 3.4f);
            c.RRect(S("#8C5A33"), 68, 24, 12, 18, 3);
            c.Pop();
            c.RRect(S("#E8C79A"), 34, 42, 22, 5, 1.5f);
        }

        static void Densifier(IconCanvas c, int tier)
        {
            string col = DenColors[tier];
            c.RRect(S("#3E4045"), 14, 80, 68, 8, 3);
            c.Line(S("#5D6167"), 28, 46, 28, 16, 5); c.Line(S("#5D6167"), 68, 46, 68, 16, 5);
            c.RRect(S("#6D7177"), 22, 11, 52, 9, 3);
            c.Line(S("#B0B4B8"), 48, 18, 48, 38, 6.5f);
            for (int i = 0; i < 5; i++) c.Line(F("#6D7177", 0.85f), 45, 21 + i * 3.8f, 51, 19.5f + i * 3.8f, 1.0f);
            c.RRect(S("#8C939A"), 34, 36, 28, 6, 2);
            c.RRect(S(col, 0.24f), 18, 44, 60, 38, 5);
            c.Line(F("#FFFFFF", 0.3f), 22, 48, 74, 48, 1.6f);
            c.Circ(S("#F6EBD4", 0.1f), 36, 62, 7);
            c.Line(F("#C0392B"), 36, 62, 40, 57, 1.5f);
            c.Circ(F("#3B2A1C"), 36, 62, 1.4f);
            // the crank wheel
            c.Ring(S("#4A4F57"), 82, 50, 10, 3.6f);
            c.Line(F("#4A4F57"), 72.5f, 50, 91.5f, 50, 2.2f); c.Line(F("#4A4F57"), 82, 40.5f, 82, 59.5f, 2.2f);
            c.Circ(S("#9AA1A8"), 82, 50, 3);
            c.Line(S("#B5503A"), 82, 40, 90, 34, 2.8f);
            // one gold star per tier
            for (int i = 0; i <= tier; i++) c.Star(F("#F2C14E"), 50 + (i - tier / 2f) * 9, 72, 4.2f);
        }

        static void Windbreak(IconCanvas c)
        {
            string[] cols = { "#B88757", "#A8784A", "#BE9060", "#AE7E50" };
            for (int i = 0; i < 4; i++)
            {
                float x = 32 + i * 13;
                c.Poly(S(cols[i], 0.2f), x, 28, x + 5.5f, 20, x + 11, 28, x + 11, 86, x, 86);
                c.Line(F("#7A4E2D", 0.5f), x + 3, 34, x + 3, 80, 0.9f);
            }
            c.RRect(S("#8C5A33"), 28, 36, 60, 7, 2); c.RRect(S("#8C5A33"), 28, 68, 60, 7, 2);
            for (int i = 0; i < 4; i++) { c.Circ(F("#4A4F57"), 37.5f + i * 13, 39.5f, 1.2f); c.Circ(F("#4A4F57"), 37.5f + i * 13, 71.5f, 1.2f); }
            c.Arc(F("#FFFFFF"), 6, 44, 14, -70, 20, 3.2f);
            c.Arc(F("#FFFFFF"), 0, 62, 16, -60, 25, 3.2f);
            c.Arc(F("#FFFFFF"), 8, 78, 10, -60, 20, 2.8f);
        }

        static void Conveyor(IconCanvas c)
        {
            c.Line(S("#5D6167"), 20, 62, 14, 88, 4.5f); c.Line(S("#5D6167"), 80, 62, 86, 88, 4.5f);
            c.Line(S("#5D6167"), 16, 80, 84, 80, 2.5f);
            for (int i = 0; i < 9; i++) c.Circ(S("#D3D8DD", 0.2f), 13 + i * 9.3f, 54, 4.6f);
            c.RRect(S("#7D8187"), 6, 54, 88, 11, 3);
            c.Line(F("#FFFFFF", 0.45f), 10, 57, 90, 57, 1.4f);
            for (int i = 0; i < 3; i++) c.Poly(F("#F2C14E"), 30 + i * 18, 58, 34 + i * 18, 60, 30 + i * 18, 62);
            c.RRect(S("#8A5A33", 0.25f), 18, 28, 48, 20, 9);
            c.Ell(S("#E8C79A", 0.1f), 66, 38, 6, 10);
            c.Ell(F("#C99B62"), 66, 38, 3.6f, 6.2f); c.Ell(F("#E8C79A"), 66, 38, 1.6f, 2.8f);
            c.Line(F("#6B4A2E", 0.7f), 24, 34, 58, 34, 1.1f);
        }

        static void Mat(IconCanvas c)
        {
            c.Blob(F("#6B4A2E"), 4, 68, 20, 52, 50, 50, 84, 52, 98, 68, 80, 86, 48, 90, 18, 86);
            c.Ell(F("#5A3A24"), 20, 80, 8, 4); c.Ell(F("#5A3A24"), 82, 82, 7, 3.5f);
            string[] cols = { "#C99B62", "#B5824F", "#CFA46C", "#B98A55", "#C99B62" };
            for (int i = 0; i < 5; i++)
            {
                float x = 16 + i * 14;
                c.Poly(S(cols[i], 0.18f), x, 34, x + 12, 33, x + 15, 80, x + 3, 81);
            }
            c.Poly(S("#8C5A33"), 13, 44, 88, 42, 88, 48, 13, 50);
            c.Poly(S("#8C5A33"), 15, 66, 91, 64, 91, 70, 15, 72);
            for (int i = 0; i < 5; i++) { c.Circ(F("#4A4F57"), 22 + i * 14.5f, 46, 1.1f); c.Circ(F("#4A4F57"), 23.5f + i * 14.5f, 68, 1.1f); }
        }

        // ---------- vehicles ----------
        static void Wheel(IconCanvas c, float x, float y, float r, string tire, string hub, bool spokes)
        {
            c.Circ(S(tire, 0.25f), x, y, r);
            if (spokes)
            {
                for (int i = 0; i < 4; i++) { double a = i * Math.PI / 4; c.Line(F("#B07A45"), x - (float)Math.Cos(a) * r * 0.75f, y - (float)Math.Sin(a) * r * 0.75f, x + (float)Math.Cos(a) * r * 0.75f, y + (float)Math.Sin(a) * r * 0.75f, 2.2f); }
                c.Circ(S(hub), x, y, r * 0.3f);
            }
            else { c.Circ(S(hub, 0.15f), x, y, r * 0.5f); c.Circ(F("#8C8F93"), x, y, r * 0.16f); }
        }

        static void Wagon(IconCanvas c)
        {
            // the ox, then the wagon in front of it
            c.RRect(S("#8A5A3C"), 70, 38, 24, 24, 6);
            c.Line(S("#8A5A3C"), 74, 60, 74, 74, 5); c.Line(S("#8A5A3C"), 90, 60, 90, 74, 5);
            c.RRect(S("#8A5A3C"), 78, 26, 18, 18, 5);
            c.RRect(S("#E9D9BC", 0.12f), 86, 34, 12, 10, 4);
            c.Circ(F("#3B2A1C"), 89, 38, 1.1f); c.Circ(F("#3B2A1C"), 94, 38, 1.1f);
            c.Circ(F("#3B2A1C"), 83, 31, 1.5f);
            c.Curve(F("#E9D9BC"), 3, 80, 27, 76, 20, 78, 14);
            c.Curve(F("#E9D9BC"), 3, 93, 27, 97, 20, 95, 14);
            c.Line(S("#5A3A24"), 60, 62, 78, 56, 3);
            Wheel(c, 22, 72, 14, "#4A3426", "#9AA0A6", true);
            Wheel(c, 54, 72, 14, "#4A3426", "#9AA0A6", true);
            c.RRect(S("#B5503A", 0.2f), 6, 44, 62, 22, 3);
            c.Line(F("#8E3B2A"), 9, 52, 65, 52, 1.2f); c.Line(F("#8E3B2A"), 9, 59, 65, 59, 1.2f);
            c.RRect(S("#7A4E2D"), 4, 40, 66, 6, 2);
            c.Line(F("#FFFFFF", 0.35f), 8, 42, 66, 42, 1.4f);
        }

        static void Trailer(IconCanvas c)
        {
            c.Line(S("#4A4F57"), 70, 66, 92, 68, 4);
            c.Ring(S("#4A4F57"), 94, 68, 3.5f, 2.2f);
            for (int i = 0; i < 3; i++) c.Line(S("#7A4E2D"), 14 + i * 26, 56, 14 + i * 26, 32, 3.2f);
            c.RRect(S("#8A5A33", 0.25f), 10, 44, 60, 13, 6.5f); c.Ell(S("#E8C79A", 0.1f), 68, 50.5f, 4, 6.5f);
            c.RRect(S("#7A5232", 0.25f), 8, 31, 60, 13, 6.5f); c.Ell(S("#E8C79A", 0.1f), 66, 37.5f, 4, 6.5f);
            c.Ell(F("#C99B62"), 68, 50.5f, 2, 3.4f); c.Ell(F("#C99B62"), 66, 37.5f, 2, 3.4f);
            c.RRect(S("#5E8C6A", 0.2f), 6, 56, 68, 12, 3);
            c.Line(F("#FFFFFF", 0.35f), 9, 58.5f, 71, 58.5f, 1.3f);
            Wheel(c, 38, 76, 12, "#3A3330", "#F3E6CC", false);
            c.Arc(S("#4C765A"), 38, 76, 15, 190, 350, 4);
        }

        // An old rounded pickup (or the bigger flatbed), facing right.
        static void Truck(IconCanvas c, string body, string dark, bool flatbed)
        {
            c.Circ(F("#FFFFFF", 0.8f), 5, 60, 3.2f); c.Circ(F("#FFFFFF", 0.6f), 3, 53, 2.2f);
            if (flatbed)
            {
                c.RRect(S("#7A4E2D"), 6, 54, 42, 6, 2);
                for (int i = 0; i < 3; i++) c.Line(S("#7A4E2D"), 10 + i * 17, 54, 10 + i * 17, 38, 3);
                c.RRect(S("#8A5A33", 0.25f), 8, 42, 40, 11, 5.5f); c.Ell(S("#E8C79A", 0.1f), 46, 47.5f, 3.4f, 5.5f);
            }
            else
            {
                c.RRect(S(body, 0.2f), 8, 48, 40, 18, 3);
                c.Line(F(dark), 12, 56, 44, 56, 1.4f);
                c.RRect(S("#8A5A33", 0.25f), 12, 38, 30, 10, 5); c.Ell(S("#E8C79A", 0.1f), 41, 43, 3.2f, 5);
            }
            c.RRect(S("#5D6167"), 44, 64, 26, 4, 1.5f);
            // cab
            c.Blob(S(body, 0.22f), 44, 66, 44, 34, 48, 24, 62, 24, 68, 38, 70, 66);
            c.Poly(IconCanvas.V("#E3F4FB", "#9FCFE3"), 49, 30, 59.5f, 29.5f, 64, 41, 49, 41);
            c.Line(F("#FFFFFF", 0.7f), 51, 33, 54, 31, 1.4f);
            c.Line(F(dark), 46, 46, 68, 46, 1.2f);
            c.RRect(F(dark), 59, 49, 5, 2, 1);
            // hood, grille, bumper and lamp
            c.Blob(S(body, 0.22f), 66, 66, 66, 40, 82, 41, 92, 49, 95, 62, 92, 66);
            c.RRect(S("#C9CDD0"), 90, 56, 7, 10, 2);
            c.RRect(S("#C9CDD0"), 4, 62, 8, 5, 2);
            c.Circ(S("#FFF2B0", 0.1f), 88.5f, 47, 3.6f);
            c.Line(F("#FFFFFF", 0.4f), 68, 43, 82, 43.5f, 1.8f);
            // fenders and wheels
            Wheel(c, 28, 72, 11.5f, "#2E2A28", "#F3E6CC", false);
            Wheel(c, 78, 72, 11.5f, "#2E2A28", "#F3E6CC", false);
            c.Arc(S(dark), 78, 72, 14.5f, 180, 360, 5);
            c.Arc(S(dark), 28, 72, 14.5f, 180, 360, 5);
        }

        static void Tractor(IconCanvas c)
        {
            c.Line(S("#45484C"), 64, 40, 64, 18, 4);
            c.Circ(F("#FFFFFF", 0.7f), 66, 12, 3); c.Circ(F("#FFFFFF", 0.5f), 72, 7, 2.2f);
            c.RRect(S("#4F8F3A", 0.22f), 50, 40, 38, 22, 4);
            c.Blob(S("#4F8F3A", 0.22f), 14, 62, 14, 30, 20, 22, 44, 22, 50, 30, 52, 62);
            c.Poly(IconCanvas.V("#E3F4FB", "#9FCFE3"), 20, 28, 44, 28, 46, 44, 20, 44);
            c.RRect(S("#3F7A2E"), 10, 18, 46, 6, 2);
            c.Blob(F("#6B4A2E", 0.9f), 14, 64, 30, 58, 60, 60, 88, 58, 90, 66, 14, 68);
            Wheel(c, 30, 70, 20, "#2E2A28", "#E0A23B", false);
            Wheel(c, 78, 76, 12, "#2E2A28", "#E0A23B", false);
            c.Ell(F("#6B4A2E", 0.9f), 24, 82, 8, 4); c.Ell(F("#6B4A2E", 0.9f), 86, 84, 5, 3);
        }

        // ---------- odds and ends ----------
        static void Coin(IconCanvas c)
        {
            c.Circ(S("#F2C14E", 0.25f), 50, 50, 40);
            c.Ring(F("#C9952E"), 50, 50, 33, 3);
            c.Blob(F("#FBE29A"), 50, 28, 62, 40, 62, 58, 50, 72, 38, 58, 38, 40);
            c.Line(F("#C9952E"), 50, 34, 50, 70, 2.2f);
            c.Line(F("#C9952E"), 50, 46, 57, 40, 1.6f); c.Line(F("#C9952E"), 50, 54, 43, 48, 1.6f);
            c.Arc(F("#FFFFFF", 0.6f), 50, 50, 28, 200, 250, 3);
        }

        static void Lock(IconCanvas c)
        {
            c.Arc(S("#9AA1A8"), 50, 42, 13, 180, 360, 6);
            c.Line(S("#9AA1A8"), 37, 42, 37, 50, 6); c.Line(S("#9AA1A8"), 63, 42, 63, 50, 6);
            c.RRect(S("#C9A13B", 0.25f), 28, 48, 44, 34, 6);
            c.Circ(F("#5A3A24"), 50, 61, 4.5f); c.Line(F("#5A3A24"), 50, 63, 50, 72, 3.5f);
        }

        // A speedometer face: the needle is drawn on top by the HUD. 0 at 135 degrees, full at 405.
        static void Gauge(IconCanvas c)
        {
            c.Circ(S("#5A3A24", 0.2f), 50, 50, 46);
            c.Circ(IconCanvas.V("#FFFAF0", "#F1E2C4"), 50, 50, 40);
            c.Arc(F("#5E9E45"), 50, 50, 33, 135, 315, 5);
            c.Arc(F("#E0A23B"), 50, 50, 33, 315, 360, 5);
            c.Arc(F("#C0392B"), 50, 50, 33, 360, 405, 5);
            for (int i = 0; i <= 12; i++)
            {
                double a = (135 + i * 22.5) * Math.PI / 180; float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a);
                float r0 = i % 2 == 0 ? 22 : 25;
                c.Line(F("#3B2A1C"), 50 + ca * r0, 50 + sa * r0, 50 + ca * 28, 50 + sa * 28, i % 2 == 0 ? 2.4f : 1.4f);
            }
            c.Circ(S("#3B2A1C"), 50, 50, 5);
        }

        // ---------- map markers ----------
        // you, pointing up: the map turns it to the way you're facing
        static void Arrow(IconCanvas c)
        {
            c.Poly(S("#E0702A", 0.2f), 50, 10, 82, 84, 50, 68, 18, 84);
            c.Poly(F("#FFFFFF", 0.4f), 50, 18, 50, 64, 26, 78);
        }

        static void Cabin(IconCanvas c)
        {
            c.Rect(S("#B07A45"), 22, 46, 56, 38);
            for (int i = 0; i < 4; i++) c.Line(F("#7A4E2D"), 22, 53 + i * 8, 78, 53 + i * 8, 1.8f);
            c.Rect(S("#7A4E2D"), 64, 22, 8, 18);
            c.Poly(S("#5E8C6A", 0.25f), 12, 52, 50, 18, 88, 52);
            c.Rect(S("#5A3A24"), 44, 62, 13, 22);
            c.Rect(F("#F7C66B"), 27, 58, 11, 10);
            c.Line(F("#7A4E2D"), 32.5f, 58, 32.5f, 68, 1.4f);
        }

        static void Shop(IconCanvas c)
        {
            c.Circ(S("#C9CDC8", 0.15f), 76, 30, 13);
            for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6; c.Circ(F("#9AA1A8"), 76 + (float)Math.Cos(a) * 13, 30 + (float)Math.Sin(a) * 13, 2.2f); }
            c.Circ(F("#7A8288"), 76, 30, 3);
            c.Rect(S("#9C6B3E"), 18, 40, 60, 44);
            c.Poly(S("#7A4E2D"), 12, 42, 48, 18, 84, 42);
            for (int i = 0; i < 6; i++)
            {
                float x0 = 14 + i * 11.4f;
                c.Rect(F(i % 2 == 0 ? "#C0392B" : "#FFF8EC"), x0, 42, 11.4f, 12);
                c.Ell(F(i % 2 == 0 ? "#C0392B" : "#FFF8EC"), x0 + 5.7f, 54, 5.7f, 4);
            }
            c.Rect(S("#5A3A24"), 26, 62, 14, 22);
            c.Rect(F("#F7C66B"), 48, 62, 22, 12);
            c.Line(F("#9C6B3E"), 59, 62, 59, 74, 1.6f);
        }

        static void Flag(IconCanvas c)
        {
            c.Ell(F("#2A1A0E", 0.22f), 36, 86, 14, 4);
            c.Line(S("#5A3A24"), 36, 12, 36, 86, 5);
            c.Blob(S("#E0663A"), 38, 16, 60, 18, 80, 26, 62, 34, 40, 40);
            c.Circ(S("#F2C14E"), 36, 12, 4.5f);
        }

        static void Cart(IconCanvas c)
        {
            c.Line(S("#7A4E2D"), 62, 54, 92, 38, 4);
            c.RRect(S("#9C6B3E"), 14, 26, 46, 13, 6);
            c.Ell(S("#E8C79A"), 60, 32.5f, 5, 6.5f);
            c.Circ(F("#B07A45"), 60, 32.5f, 2);
            c.RRect(S("#B07A45"), 10, 40, 58, 22, 3);
            c.Line(F("#8A5A33"), 10, 48, 68, 48, 1.6f);
            Wheel(c, 38, 66, 15, "#4A3426", "#C9A13B", true);
        }

        // ---------- trees for the Woodbook ----------
        // shape: 0 round apple crown, 1 pine, 2 tall birch, 3 droopy willow, 4 twisted pine, 5 apple with a squirrel hole
        static void TreeIcon(IconCanvas c, int shape, string trunk, string crown, string crown2)
        {
            if (shape == 1 || shape == 4)
            {
                c.Rect(S(trunk), 45, 62, 10, 26);
                for (int i = 0; i < 4; i++)
                {
                    float y = 20 + i * 14, w = 16 + i * 8, tw = shape == 4 ? (i % 2 == 0 ? 6 : -6) : 0;
                    c.Poly(S(i % 2 == 0 ? crown : crown2, 0.18f), 50 + tw, y - 8, 50 + w + tw * 0.5f, y + 16, 50 - w + tw * 0.5f, y + 16);
                }
                if (shape == 4)
                    for (int i = 0; i < 3; i++) c.Line(F("#4A2F1D"), 45, 66 + i * 8, 55, 62 + i * 8, 2.4f);
                return;
            }
            if (shape == 2)
            {
                c.Rect(S(trunk, 0.12f), 45, 34, 10, 54);
                for (int i = 0; i < 4; i++) c.Rect(F("#3B2A1C"), i % 2 == 0 ? 45 : 50, 44 + i * 11, 5, 2.5f);
                c.Ell(S(crown, 0.18f), 50, 30, 20, 26);
                c.Ell(S(crown2, 0.15f), 44, 40, 11, 12);
                return;
            }
            if (shape == 3)
            {
                c.Poly(S(trunk), 44, 88, 56, 88, 58, 44, 46, 44);
                c.Ell(S(crown, 0.15f), 50, 32, 30, 16);
                for (int i = 0; i < 6; i++)
                {
                    float x = 24 + i * 10.4f;
                    c.RRect(S(i % 2 == 0 ? crown : crown2, 0.15f), x - 4, 34, 8, 30 + (i % 3) * 8, 4);
                }
                return;
            }
            c.Poly(S(trunk), 43, 88, 57, 88, 55, 52, 45, 52);
            c.Line(S(trunk), 50, 58, 64, 46, 5);
            c.Blob(S(crown, 0.18f), 18, 44, 24, 24, 42, 14, 62, 16, 80, 28, 84, 46, 70, 58, 50, 56, 30, 60);
            c.Ell(S(crown2, 0.12f), 36, 40, 10, 8); c.Ell(S(crown2, 0.12f), 64, 34, 9, 7);
            if (shape == 5)
            {
                c.Ell(F("#2A1A0E"), 50, 72, 5.5f, 7.5f);
                c.Circ(F("#FFF6B0"), 48, 70, 1.4f); c.Circ(F("#FFF6B0"), 52.5f, 70, 1.4f);
            }
        }

        // puffwood (v0.21): a giant mushroom, a fat pale stalk under a wide spotted lilac cap
        static void PuffTree(IconCanvas c)
        {
            c.Poly(S("#F1E8D6", 0.12f), 40, 90, 60, 90, 58, 44, 42, 44);
            c.Ell(S("#E9E0F6", 0.15f), 32, 62, 6, 2.5f);
            c.Ell(S("#6B5A8E", 0.1f), 50, 44, 34, 7);
            c.Ell(S("#A98FCF", 0.18f), 50, 36, 38, 15);
            c.Ell(S("#B79AD6", 0.15f), 50, 26, 22, 10);
            c.Circ(F("#F6F0FF"), 34, 34, 4); c.Circ(F("#F6F0FF"), 62, 30, 4.5f); c.Circ(F("#F6F0FF"), 50, 22, 3.5f); c.Circ(F("#F6F0FF"), 74, 38, 3); c.Circ(F("#F6F0FF"), 24, 40, 2.5f);
        }

        // frostpine (v0.21): a tall dark pine, every tier of needles capped with snow
        static void FrostTree(IconCanvas c)
        {
            c.Rect(S("#5B5A63"), 45, 70, 10, 20);
            for (int i = 0; i < 4; i++)
            {
                float y = 14 + i * 14, w = 14 + i * 8;
                c.Poly(S(i % 2 == 0 ? "#3F6E6A" : "#4E817C", 0.18f), 50, y - 8, 50 + w, y + 16, 50 - w, y + 16);
                c.Poly(F("#F4F8FA"), 50, y - 8, 50 + w * 0.5f, y + 4, 50 - w * 0.5f, y + 4);
            }
            c.Circ(F("#FFFFFF"), 22, 22, 2); c.Circ(F("#FFFFFF"), 80, 30, 2.2f); c.Circ(F("#FFFFFF"), 76, 70, 1.8f); c.Circ(F("#FFFFFF"), 18, 60, 1.6f);
        }

        // emberwood: a squat charcoal trunk with glowing cracks, branching like a candelabra into smouldering crowns
        static void EmberTree(IconCanvas c)
        {
            c.Line(S("#2B2523"), 50, 58, 28, 36, 6); c.Line(S("#2B2523"), 50, 58, 72, 34, 6); c.Line(S("#2B2523"), 50, 56, 50, 28, 6);
            c.Poly(S("#2B2523"), 41, 88, 59, 88, 56, 50, 44, 50);
            c.Line(F("#FF8A3D"), 47, 85, 50, 71, 2.4f); c.Line(F("#FFC46B"), 50, 71, 47, 58, 2f); c.Line(F("#FF8A3D"), 54, 82, 55, 66, 1.8f);
            c.Ell(S("#E0441F", 0.15f), 28, 32, 14, 9); c.Ell(S("#E0441F", 0.15f), 72, 30, 14, 9);
            c.Ell(S("#FF7A2E", 0.15f), 50, 22, 16, 10);
            c.Ell(F("#3A302C"), 36, 36, 5, 2.6f); c.Ell(F("#3A302C"), 61, 24, 5, 2.6f); c.Ell(F("#3A302C"), 79, 33, 4, 2.2f);
            c.Circ(F("#FFD27A"), 24, 29, 2.2f); c.Circ(F("#FFD27A"), 70, 26, 2f); c.Circ(F("#FFD27A"), 46, 18, 2.4f);
        }

        // the starbloom: a pale silver trunk under a night-blue crown starred with light
        static void StarTree(IconCanvas c)
        {
            c.Line(S("#DCE3EE", 0.15f), 50, 58, 31, 42, 4.5f); c.Line(S("#DCE3EE", 0.15f), 50, 54, 69, 40, 4.5f);
            c.Poly(S("#DCE3EE", 0.15f), 44, 88, 56, 88, 53.5f, 34, 46.5f, 34);
            c.Line(F("#5C6178"), 47, 74, 51, 74, 1.4f); c.Line(F("#5C6178"), 50, 62, 54, 62, 1.4f); c.Line(F("#5C6178"), 46, 50, 49, 50, 1.4f);
            c.Ell(S("#2E3A6B", 0.18f), 50, 28, 33, 18);
            c.Ell(S("#3B4C8A", 0.14f), 30, 38, 13, 9); c.Ell(S("#3B4C8A", 0.14f), 70, 36, 13, 9);
            c.Star(F("#FFFFFF"), 57, 19, 4.6f); c.Star(F("#FFF1B8"), 37, 25, 4f); c.Star(F("#FFFFFF"), 71, 33, 3.6f);
            c.Star(F("#FFF1B8"), 27, 38, 3.2f); c.Star(F("#FFFFFF"), 48, 33, 3f); c.Star(F("#FFFFFF"), 64, 41, 2.6f);
        }

        // an emberglass shard: three glowing crystals
        static void Shard(IconCanvas c)
        {
            c.Ell(F("#2A1A0E", 0.22f), 50, 88, 24, 4);
            c.Poly(S("#E0441F"), 28, 42, 37, 60, 31, 86, 22, 62);
            c.Poly(S("#FF8A3D"), 73, 38, 81, 58, 73, 86, 65, 60);
            c.Poly(S("#FF5A2A", 0.25f), 50, 10, 63, 46, 50, 88, 37, 46);
            c.Poly(F("#FFC46B", 0.9f), 50, 10, 56, 46, 50, 80);
            c.Star(F("#FFFFFF"), 62, 24, 5);
        }

        static void Book(IconCanvas c)
        {
            c.RRect(S("#5E8C6A", 0.25f), 20, 16, 60, 70, 6);
            c.Rect(F("#4F7A5A"), 20, 16, 9, 70);
            c.RRect(F("#FBF3DF"), 76, 20, 6, 62, 2);
            c.Blob(S("#F2C14E", 0.2f), 50, 34, 60, 44, 54, 58, 46, 58, 40, 44);
            c.Line(F("#C9952E"), 50, 38, 50, 64, 2);
        }

        static void Crate(IconCanvas c)
        {
            c.RRect(S("#B5824F"), 18, 26, 64, 58, 4);
            c.Line(F("#8C5A33"), 20, 30, 80, 80, 4); c.Line(F("#8C5A33"), 18, 44, 82, 44, 2); c.Line(F("#8C5A33"), 18, 66, 82, 66, 2);
        }
    }
}
