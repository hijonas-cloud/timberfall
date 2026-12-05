using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // The valley map (M). A parchment map painted once from the terrain, with relief shading and
    // contour lines, and live pins on top: you, your vehicles, every tree, and the places you've found.
    // Places off the beaten track show as "?" until you've been near them.
    // One of my own additions: Pause > Extras > "Valley map" switches it off. See INVENTED.md.
    public static class MapView
    {
        const int Res = 512;
        const float Half = Terra.Size / 2f;
        static Texture2D paper;
        static GUIStyle frame;
        static TreeRoot[] trees = new TreeRoot[0];
        static float treesAt = -99f, tickT;
        static readonly Dictionary<WoodKind, Texture2D> treeDots = new Dictionary<WoodKind, Texture2D>();
        static Texture2D stumpDot, zipDot;

        public class Place
        {
            public string id, name, icon;
            public float x, z;
            public int rank;
            public bool known;   // on the map from the start
            public bool Found(GameState gs) { return known || gs.Has("seen_" + id); }
        }

        static Place[] places;
        public static Place[] Places
        {
            get
            {
                if (places == null)
                    places = new[]
                    {
                        new Place { id = "plot", name = "Your plot", icon = "cabin", x = Terra.PX, z = Terra.PZ, known = true },
                        new Place { id = "shop", name = "Fennick & Bram", icon = "shop", x = 16f, z = -6f, known = true },
                        new Place { id = "exchange", name = "Timber Exchange", icon = "coin", x = Terra.YX, z = Terra.YZ, known = true },
                        new Place { id = "ridgegate", name = "Whistlecliff gate", icon = "flag", x = Terra.GATE, z = Terra.RZ(Terra.GATE), rank = 1 },
                        new Place { id = "lookout", name = "Whistlecliff Lookout", icon = "flag", x = -108f, z = Terra.RZ(-108f) + 7f, rank = 1 },
                        new Place { id = "boggate", name = "Mirelight Bog gate", icon = "flag", x = Terra.BX, z = Terra.BOGZ, rank = 2 },
                    };
                return places;
            }
        }

        static readonly string[] AreaNames = { "Mossbottom Meadow", "Whistlecliff Ridge", "Mirelight Bog" };
        static readonly Vector2[] AreaAt = { new Vector2(-8f, 44f), new Vector2(-94f, 56f), new Vector2(32f, -100f) };

        // Called every frame by the HUD while playing: marks places as found when you get near them.
        public static void Tick(GameState gs, Vector3 pos)
        {
            tickT -= Time.deltaTime;
            if (tickT > 0) return;
            tickT = 0.5f;
            foreach (var pl in Places)
            {
                if (pl.Found(gs)) continue;
                if (new Vector2(pos.x - pl.x, pos.z - pl.z).magnitude < 22f)
                {
                    gs.flags.Add("seen_" + pl.id);
                    if (Features.On("map")) gs.Toast("Found " + pl.name + ". It's on your map (M)");
                }
            }
        }

        static Vector2 ToMap(Rect r, float x, float z)
        {
            return new Vector2(r.x + (x + Half) / Terra.Size * r.width, r.y + (Half - z) / Terra.Size * r.height);
        }

        public static void Draw(float W, float H, GameState gs, Player p)
        {
            if (paper == null) Paint();
            float h = Mathf.Min(H - 30f, 900f);
            float side = h - 146f, legend = 250f;
            float w = side + 64f + legend + 18f;
            if (w > W - 30f) { side -= w - (W - 30f); w = W - 30f; h = side + 146f; }
            var r = new Rect(W / 2 - w / 2, H / 2 - h / 2, w, h);
            Ui.Panel(r, "Hollowmere Valley", "Drawn by Marrow at the Exchange. M or Esc to close.");
            var mr = new Rect(r.x + 32, r.y + 104, side, side);
            GUI.DrawTexture(mr, paper);

            // trees: refreshed every couple of seconds while the map is open
            if (Time.unscaledTime - treesAt > 2f) { trees = Object.FindObjectsByType<TreeRoot>(FindObjectsSortMode.None); treesAt = Time.unscaledTime; }
            float px = side / Terra.Size;   // pixels per metre
            foreach (var t in trees)
            {
                if (t == null) continue;
                var pos = t.transform.position;
                var c = ToMap(mr, pos.x, pos.z);
                float s = t.felled ? 0.9f * px : (t.Grown ? 2.1f : 1.3f) * px;
                s = Mathf.Max(s, 2f);
                GUI.DrawTexture(new Rect(c.x - s, c.y - s, s * 2, s * 2), t.felled ? Stump() : TreeDot(t.kind));
                // rare trees you've found get their picture on the map
                if (t.odd != 0 && !t.felled)
                {
                    var o = Oddities.Get(t.odd);
                    if (o != null && gs.Has("odd_seen_" + o.key)) Icons.Draw(new Rect(c.x - 12, c.y - 22, 24, 24), o.icon);
                }
            }

            // the zip-line, once you've found the lookout
            if (gs.Has("seen_lookout"))
            {
                Vector2 a = ToMap(mr, -105f, Terra.RZ(-108f) + 11f), b = ToMap(mr, Terra.GATE - 9f, Terra.RZ(Terra.GATE - 9f) + 6f);
                if (zipDot == null) zipDot = Ui.Round(Shapes.Hex("#5A3A24"), new Color(0, 0, 0, 0), 0, new Color(0, 0, 0, 0), 0, 2);
                for (float k = 0; k <= 1f; k += 0.05f) { var q = Vector2.Lerp(a, b, k); GUI.DrawTexture(new Rect(q.x - 1.5f, q.y - 1.5f, 3, 3), zipDot); }
            }

            // area names, inked onto the map
            var area = new GUIStyle(Ui.Get("h3")) { alignment = TextAnchor.MiddleCenter, wordWrap = false, fontStyle = FontStyle.Italic };
            area.normal.textColor = new Color(0.35f, 0.24f, 0.14f, 0.75f);
            for (int i = 0; i < AreaNames.Length; i++)
            {
                var c = ToMap(mr, AreaAt[i].x, AreaAt[i].y);
                float aw = area.CalcSize(new GUIContent(AreaNames[i])).x + 8;
                GUI.Label(new Rect(Mathf.Clamp(c.x - aw / 2, mr.x + 6, mr.xMax - aw - 6), c.y - 14, aw, 28), AreaNames[i], area);
            }

            // places
            var lbl = new GUIStyle(Ui.Get("tiny")) { alignment = TextAnchor.MiddleCenter, wordWrap = false, fontStyle = FontStyle.Bold };
            lbl.normal.textColor = Ui.Ink;
            foreach (var pl in Places)
            {
                var c = ToMap(mr, pl.x, pl.z);
                bool found = pl.Found(gs);
                float isz = 34f;
                if (found) Icons.Draw(new Rect(c.x - isz / 2, c.y - isz + 6, isz, isz), pl.icon);
                else Ui.Dot(c, 9, Ui.Parchment, Ui.InkSoft);
                string name = found ? pl.name : "?";
                if (found && gs.Rank < pl.rank) Icons.Draw(new Rect(c.x + 8, c.y - 6, 18, 18), "lock");
                var nc = new GUIContent(name); float nw = lbl.CalcSize(nc).x + 12;
                var lr = new Rect(Mathf.Clamp(c.x - nw / 2, mr.x + 4, mr.xMax - nw - 4), c.y + 8, nw, 18);
                GUI.DrawTexture(lr, Ui.Round(new Color(1f, 0.98f, 0.94f, 0.85f), new Color(0, 0, 0, 0), 0, new Color(0, 0, 0, 0), 0, 8));
                GUI.Label(lr, nc, lbl);
            }

            // today's delivery drop-off
            var dj = Deliveries.I != null ? Deliveries.I.Current : null;
            if (dj != null)
            {
                var sp = Deliveries.I.SpotFor(dj);
                if (sp != null)
                {
                    var c = ToMap(mr, sp.pos.x, sp.pos.z);
                    float k = 1f + 0.15f * Mathf.Sin(Time.unscaledTime * 4f);
                    Icons.Draw(new Rect(c.x - 16 * k, c.y - 30 * k, 32 * k, 32 * k), "crate");
                    var nc = new GUIContent("Deliver: " + sp.name); float nw = lbl.CalcSize(nc).x + 12;
                    var lr = new Rect(Mathf.Clamp(c.x - nw / 2, mr.x + 4, mr.xMax - nw - 4), c.y + 4, nw, 18);
                    GUI.DrawTexture(lr, Ui.Round(new Color(1f, 0.93f, 0.75f, 0.95f), new Color(0, 0, 0, 0), 0, new Color(0, 0, 0, 0), 0, 8));
                    GUI.Label(lr, nc, lbl);
                }
            }

            // your vehicles
            foreach (var v in gs.Vehicles)
            {
                if (v == null) continue;
                var pos = v.transform.position;
                var c = ToMap(mr, pos.x, pos.z);
                Icons.Draw(new Rect(c.x - 15, c.y - 15, 30, 30), VehicleIcon(v));
            }

            // you, turned to the way the camera faces
            if (p != null)
            {
                var pos = p.transform.position;
                var c = ToMap(mr, pos.x, pos.z);
                Vector3 f = p.cam != null ? p.cam.transform.forward : p.transform.forward;
                float ang = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
                float pulse = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f);
                var m0 = GUI.matrix;
                GUIUtility.RotateAroundPivot(ang, c);
                float s = 34f * pulse;
                Icons.Draw(new Rect(c.x - s / 2, c.y - s / 2, s, s), "arrow");
                GUI.matrix = m0;
            }

            // compass and frame
            if (frame == null)
            {
                frame = new GUIStyle();
                frame.normal.background = Ui.Round(new Color(0, 0, 0, 0), Shapes.Hex("#5A3A24"), 3, new Color(0, 0, 0, 0), 0, 6);
                frame.border = new RectOffset(12, 12, 12, 12);
            }
            GUI.Box(mr, GUIContent.none, frame);
            var nr = new Rect(mr.xMax - 54, mr.y + 12, 42, 42);
            Ui.Dot(nr.center, 19, Ui.Parchment, Ui.InkSoft);
            var ns = new GUIStyle(Ui.Get("h2")) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(nr, "N", ns);

            Legend(new Rect(mr.xMax + 18, mr.y, legend, side), gs);
        }

        static void Legend(Rect r, GameState gs)
        {
            GUI.Box(r, GUIContent.none, Ui.Get("detail"));
            float y = r.y + 14, x = r.x + 16;
            GUI.Label(new Rect(x, y, r.width - 32, 20), "PLACES", Ui.Get("label")); y += 22;
            foreach (var pl in Places)
            {
                bool found = pl.Found(gs);
                if (found) Icons.Draw(new Rect(x, y, 24, 24), pl.icon); else Ui.Dot(new Vector2(x + 12, y + 12), 7, Ui.Parchment, Ui.InkSoft);
                string t = found ? pl.name + (gs.Rank < pl.rank ? " · " + GameState.RankName[pl.rank] : "") : "Not found yet";
                GUI.Label(new Rect(x + 32, y + 3, r.width - 60, 22), t, Ui.Get("small"));
                y += 28;
            }
            y += 8;
            GUI.Label(new Rect(x, y, r.width - 32, 20), "TREES", Ui.Get("label")); y += 22;
            foreach (WoodKind k in new[] { WoodKind.Apple, WoodKind.Pine, WoodKind.Birch, WoodKind.Willow })
            {
                GUI.DrawTexture(new Rect(x + 5, y + 5, 14, 14), TreeDot(k));
                GUI.Label(new Rect(x + 32, y + 3, r.width - 60, 22), Woods.Name(k), Ui.Get("small"));
                y += 24;
            }
            GUI.DrawTexture(new Rect(x + 8, y + 8, 8, 8), Stump());
            GUI.Label(new Rect(x + 32, y + 3, r.width - 60, 22), "Stump (Q replants)", Ui.Get("small"));
            y += 32;
            GUI.Label(new Rect(x, y, r.width - 32, 20), "YOURS", Ui.Get("label")); y += 22;
            int n = 0;
            foreach (var v in gs.Vehicles)
            {
                if (v == null || n >= 6) continue;
                Icons.Draw(new Rect(x, y, 26, 26), VehicleIcon(v));
                string vt = v.Title; if (vt.Length > 0) vt = char.ToUpperInvariant(vt[0]) + vt.Substring(1);
                GUI.Label(new Rect(x + 32, y + 4, r.width - 60, 22), vt, Ui.Get("small"));
                y += 28; n++;
            }
        }

        static string VehicleIcon(Vehicle v)
        {
            switch (v.ride)
            {
                case Vehicle.Ride.Wagon: return "wagon";
                case Vehicle.Ride.Trailer: return "trailer";
                case Vehicle.Ride.Pickup: return "truck";
                case Vehicle.Ride.Flatbed: return "flatbed";
                case Vehicle.Ride.Tractor: return "tractor";
                default: return "cart";
            }
        }

        static Texture2D TreeDot(WoodKind k)
        {
            Texture2D t;
            if (treeDots.TryGetValue(k, out t) && t != null) return t;
            string fill = k == WoodKind.Pine ? "#2E5E3A" : k == WoodKind.Birch ? "#E3E6B8" : k == WoodKind.Willow ? "#4FD1C0" : "#6DAA4A";
            string ring = k == WoodKind.Birch ? "#7E8A5A" : k == WoodKind.Willow ? "#1F6E66" : "#2A4A22";
            t = Disc(Shapes.Hex(fill), Shapes.Hex(ring));
            treeDots[k] = t;
            return t;
        }

        static Texture2D Stump() { if (stumpDot == null) stumpDot = Disc(Shapes.Hex("#B07A45"), Shapes.Hex("#5A3A24")); return stumpDot; }

        // a small soft-edged disc with a darker rim, for tree pins
        static Texture2D Disc(Color fill, Color rim)
        {
            const int n = 32;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float d = new Vector2(i + 0.5f - n / 2f, j + 0.5f - n / 2f).magnitude / (n / 2f);
                    Color c = d < 0.72f ? fill : rim;
                    c.a = Mathf.Clamp01((1f - d) * n / 2f);
                    px[j * n + i] = c;
                }
            t.SetPixels(px); t.Apply();
            return t;
        }

        // ---------- the paper map, painted once ----------
        static void Paint()
        {
            int n = Res + 2;
            float step = Terra.Size / Res;
            var hs = new float[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                    hs[j * n + i] = Terra.H(-Half + (i - 0.5f) * step, -Half + (j - 0.5f) * step);

            Palette();
            Color parch = cPaper, ink = Shapes.Hex("#6B4A2E"), edge = Shapes.Hex("#C9A877"), post = Shapes.Hex("#5A3A24");
            var rng = new System.Random(20261205);
            var px = new Color32[Res * Res];
            for (int j = 0; j < Res; j++)
                for (int i = 0; i < Res; i++)
                {
                    int k = (j + 1) * n + (i + 1);
                    float y = hs[k];
                    float hx = (hs[k + 1] - hs[k - 1]) / (2f * step), hz = (hs[k + n] - hs[k - n]) / (2f * step);
                    float x = -Half + (i + 0.5f) * step, z = -Half + (j + 0.5f) * step;
                    bool road;
                    Color c = Land(x, z, y, out road);

                    // relief: light from the north-west, a little exaggerated
                    float lit = (hx + 1.5f - hz) / Mathf.Sqrt(hx * hx + hz * hz + 1f) / 1.5f;
                    float shade = Mathf.Clamp(1f + (lit - 1f) * 1.6f, 0.72f, 1.18f);
                    shade = Mathf.Lerp(shade, 1f + (shade - 1f) * 0.5f, Wall(x, y));
                    c *= shade;

                    // contour lines every 1.5 m, a darker one every 6 m
                    if (!road && !(z < Terra.BOGZ && y < Terra.BOGY - 0.3f))
                    {
                        int b0 = Mathf.FloorToInt((y + 30f) / 1.5f), b1 = Mathf.FloorToInt((hs[k + 1] + 30f) / 1.5f), b2 = Mathf.FloorToInt((hs[k + n] + 30f) / 1.5f);
                        if (b0 != b1 || b0 != b2) c = Color.Lerp(c, ink, Mathf.Max(b0, Mathf.Max(b1, b2)) % 4 == 0 ? 0.42f : 0.2f);
                    }

                    // fences: the ridge gate line and the bog gate line, dashed
                    bool ridgeFence = Mathf.Abs(x - Terra.GATE) < 0.5f && z > -95f && z < 95f && Mathf.Abs(z - Terra.RZ(Terra.GATE)) > 3.5f;
                    bool bogFence = Mathf.Abs(z - Terra.BOGZ) < 0.5f && x > -60f && x < 90f && Mathf.Abs(x - Terra.BX) > 3.5f;
                    if ((ridgeFence && Mathf.Repeat(z, 3f) < 1.8f) || (bogFence && Mathf.Repeat(x, 3f) < 1.8f)) c = post;

                    // watercolour wash towards the paper, paper grain, and a browned edge
                    c = Color.Lerp(c, parch, 0.14f);
                    float grain = 0.965f + 0.05f * (float)rng.NextDouble();
                    c *= grain;
                    float e = Mathf.Min(Mathf.Min(i, j), Mathf.Min(Res - 1 - i, Res - 1 - j)) / (float)Res;
                    if (e < 0.05f) c = Color.Lerp(c, edge, (1f - e / 0.05f) * 0.55f);
                    c.a = 1f;
                    px[j * Res + i] = c;
                }
            paper = new Texture2D(Res, Res, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            paper.SetPixels32(px);
            paper.Apply(true, true);
        }

        static float Wall(float x, float y) { return Mathf.Clamp01((y - Terra.Ridge(x) - 1.8f) / 5f); }

        // the map's palette, parsed once
        static Color cMeadowA, cMeadowB, cDry, cRidge, cBog, cPaper, cWaterA, cWaterB, cYard, cPlot, cFence, cRoad, cRoadRim, cCauseway;
        static void Palette()
        {
            cMeadowA = Shapes.Hex("#B4C98A"); cMeadowB = Shapes.Hex("#9FBB78"); cDry = Shapes.Hex("#D6CDA0"); cRidge = Shapes.Hex("#B5C0A2");
            cBog = Shapes.Hex("#8E9C74"); cPaper = Shapes.Hex("#EAD7AE"); cWaterA = Shapes.Hex("#86B8AE"); cWaterB = Shapes.Hex("#6FA39C");
            cYard = Shapes.Hex("#D2B487"); cPlot = Shapes.Hex("#DCC891"); cFence = Shapes.Hex("#7A4E2D");
            cRoad = Shapes.Hex("#C9A06A"); cRoadRim = Shapes.Hex("#8A6440"); cCauseway = Shapes.Hex("#A9875E");
        }

        static Color Land(float x, float z, float y, out bool road)
        {
            road = false;
            Color c = Color.Lerp(cMeadowA, cMeadowB, 0.5f + 0.5f * Mathf.Sin(x * 0.05f + z * 0.04f));
            // the valley walls fade to pale dry grass as they climb
            c = Color.Lerp(c, cDry, Mathf.Clamp01((y - Terra.Ridge(x) - 2.5f) / 10f) * 0.8f);
            if (x < Terra.GATE) c = Color.Lerp(c, cRidge, Mathf.Clamp01(Terra.Ridge(x) / 6f) * 0.7f);
            if (z < Terra.BOGZ + 6f) c = Color.Lerp(c, cBog, 0.8f * Mathf.Clamp01((Terra.BOGZ + 6f - z) / 14f));
            // anything you can't walk to (the steep valley walls) fades to bare paper with just its contour lines
            c = Color.Lerp(c, cPaper, Wall(x, y) * 0.8f);
            if (z < Terra.BOGZ && y < Terra.BOGY - 0.3f) c = Color.Lerp(cWaterA, cWaterB, Mathf.Clamp01((Terra.BOGY - 0.3f - y) / 0.4f));

            // the Exchange yard and your plot
            float dy = new Vector2(x - Terra.YX, z - Terra.YZ).magnitude;
            if (dy < 20f) c = Color.Lerp(c, cYard, dy < 18f ? 0.8f : 0.4f);
            float ex = Mathf.Abs(x - Terra.PX), ez = Mathf.Abs(z - Terra.PZ);
            if (ex < Terra.PW && ez < Terra.PD)
            {
                c = Color.Lerp(c, cPlot, 0.75f);
                if (ex > Terra.PW - 0.6f || ez > Terra.PD - 0.6f) c = cFence;
            }

            // roads: the main road, the plot lane and the bog causeway
            float dr = Mathf.Abs(z - Terra.RZ(x));
            float dl = Mathf.Abs(x - Terra.LX); bool lane = z < Terra.RZ(Terra.LX) - 1f && z > Terra.PZ + Terra.PD - 1f;
            float db = Mathf.Abs(x - Terra.BX); bool cause = z < Terra.RZ(Terra.BX) - 1f;
            if (dr < 2.2f || (lane && dl < 1.7f) || (cause && db < 1.9f)) { c = cause && db < 1.9f && z < Terra.BOGZ ? cCauseway : cRoad; road = true; }
            else if (dr < 2.9f || (lane && dl < 2.3f) || (cause && db < 2.5f)) { c = cRoadRim; road = true; }
            return c;
        }
    }
}
