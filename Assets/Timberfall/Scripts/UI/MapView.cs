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
        // the paper covers the whole world, valley and Cinder basin (v0.18); until you've been through
        // Cinder Pass the map only shows the valley part of it
        // since v0.21 it also covers the north; until you've been up the Northway it shows only up to the valley's edge
        const int ResX = 680, ResZ = 782;
        const float FullW = Terra.MaxX - Terra.MinX, FullH = Terra.MaxZ - Terra.MinZ;
        static float viewMaxX = Terra.MinX + 240f, viewMaxZ = Terra.EastMaxZ;
        static float ViewW { get { return viewMaxX - Terra.MinX; } }
        static float ViewH { get { return viewMaxZ - Terra.MinZ; } }
        static bool InView(float x, float z) { return x <= viewMaxX && z <= viewMaxZ; }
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
            public bool secret;  // not even a "?" until you've found it (Starfall Hollow marks itself found)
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
                        new Place { id = "cindergate", name = "Cinder Pass", icon = "flag", x = Terra.PASS, z = Terra.RZ(Terra.PASS), rank = 3 },
                        new Place { id = "cindercamp", name = "Cinder Camp", icon = "cabin", x = Terra.CampX - 6f, z = Terra.CampZ + 10f, rank = 3 },
                        new Place { id = "cinderstair", name = "Cinder Stair", icon = "flag", x = Volcano.RopeAt.x, z = Volcano.RopeAt.z, rank = 3 },
                        new Place { id = "cinderrim", name = "Cinderpeak rim", icon = "shard", x = Volcano.RimAt.x, z = Volcano.RimAt.z, rank = 3 },
                        new Place { id = "starfall", name = "Starfall Hollow", icon = "tree_star", x = Terra.HX, z = Terra.HZ, secret = true },
                        new Place { id = "gloam", name = "Hollin's Dig", icon = "tree_jade", x = Secrets.JadeAt.x, z = Secrets.JadeAt.z, secret = true },
                        new Place { id = "brink", name = "The Brink", icon = "tree_brink", x = (Secrets.CX0 + Secrets.CX1) * 0.5f, z = Secrets.CZ1 - 2f, secret = true },
                        new Place { id = "puffgate", name = "Puffcap gap", icon = "flag", x = Terra.NX(Terra.PUFFZ), z = Terra.PUFFZ, rank = 1 },
                        new Place { id = "frostgate", name = "Frostpine gate", icon = "flag", x = Terra.NX(Terra.FROSTZ), z = Terra.FROSTZ, rank = 3 },
                        new Place { id = "catchpen", name = "Catch pen and lodge", icon = "cabin", x = Terra.PenAt.x + 6f, z = Terra.PenAt.y, rank = 3 },
                        new Place { id = "icerun", name = "Top of the Ice Run", icon = "flag", x = Terra.RunTop.x, z = Terra.RunTop.y, rank = 3 },
                        new Place { id = "lake", name = "Frozen lake", icon = "flag", x = Terra.LKX, z = Terra.LKZ, rank = 3 },
                    };
                return places;
            }
        }

        static readonly string[] AreaNames = { "Mossbottom Meadow", "Whistlecliff Ridge", "Mirelight Bog", "Cinderpeak", "Puffcap Woods", "Frostpine Heights" };
        static readonly Vector2[] AreaAt = { new Vector2(-8f, 44f), new Vector2(-94f, 56f), new Vector2(32f, -100f), new Vector2(212f, 74f), new Vector2(20f, 196f), new Vector2(10f, 286f) };

        // Called every frame by the HUD while playing: marks places as found when you get near them.
        public static void Tick(GameState gs, Vector3 pos)
        {
            tickT -= Time.deltaTime;
            if (tickT > 0) return;
            tickT = 0.5f;
            foreach (var pl in Places)
            {
                if (pl.Found(gs) || pl.secret) continue;
                if (new Vector2(pos.x - pl.x, pos.z - pl.z).magnitude < (pl.id == "cinderrim" ? 6f : 22f) && (pl.id != "cinderrim" || pos.y > Terra.H_RIM - 2f))
                {
                    gs.flags.Add("seen_" + pl.id);
                    if (Features.On("map")) gs.Toast("Found " + pl.name + ". It's on your map (M)");
                }
            }
        }

        static Vector2 ToMap(Rect r, float x, float z)
        {
            return new Vector2(r.x + (x - Terra.MinX) / ViewW * r.width, r.y + (viewMaxZ - z) / ViewH * r.height);
        }

        public static void Draw(float W, float H, GameState gs, Player p)
        {
            if (paper == null) Paint();
            viewMaxX = gs.Has("seen_cinder") ? Terra.MaxX : Terra.MinX + 240f;
            viewMaxZ = gs.Has("area_puff") ? Terra.MaxZ : Terra.EastMaxZ;
            float aspect = ViewW / ViewH;
            float h = Mathf.Min(H - 30f, 900f);
            float side = h - 146f, legend = 250f;
            float mw = side * aspect;
            float w = mw + 64f + legend + 18f;
            if (w > W - 30f) { mw -= w - (W - 30f); side = mw / aspect; w = W - 30f; h = side + 146f; }
            var r = new Rect(W / 2 - w / 2, H / 2 - h / 2, w, h);
            Ui.Panel(r, "Hollowmere Valley", "Drawn by Marrow at the Exchange" + (viewMaxX > 130f ? ", with Ashby's notes on the Cinder basin" : "") + ". M or Esc to close.");
            var mr = new Rect(r.x + 32, r.y + 104, mw, side);
            GUI.DrawTextureWithTexCoords(mr, paper, new Rect(0, 0, ViewW / FullW, ViewH / FullH));

            // trees: refreshed every couple of seconds while the map is open
            if (Time.unscaledTime - treesAt > 2f) { trees = Object.FindObjectsByType<TreeRoot>(FindObjectsSortMode.None); treesAt = Time.unscaledTime; }
            float px = side / ViewH;   // pixels per metre
            foreach (var t in trees)
            {
                if (t == null) continue;
                var pos = t.transform.position;
                if (!InView(pos.x, pos.z)) continue;
                if (t.kind == WoodKind.Star && !gs.Has("seen_starbloom")) continue;   // the secret stays secret
                if (t.kind == WoodKind.Jade && !gs.Has("seen_gloam") || t.kind == WoodKind.Brink && !gs.Has("seen_brink")) continue;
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

            // the Cinder Stair, dotted up the cone, once you've found it
            // the Ice Run, once you've found its top (v0.21)
            if (gs.Has("seen_icerun") && InView(0f, Terra.RunTop.y))
            {
                if (zipDot == null) zipDot = Ui.Round(Shapes.Hex("#5A3A24"), new Color(0, 0, 0, 0), 0, new Color(0, 0, 0, 0), 0, 2);
                for (float k = 0; k <= 1f; k += 0.04f)
                {
                    var q = Vector2.Lerp(ToMap(mr, Terra.RunTop.x, Terra.RunTop.y), ToMap(mr, Terra.RunBot.x, Terra.RunBot.y), k);
                    GUI.DrawTexture(new Rect(q.x - 2f, q.y - 2f, 4, 4), zipDot);
                }
            }

            if (gs.Has("seen_cinderstair") && InView(Terra.VX, Terra.VZ))
            {
                if (zipDot == null) zipDot = Ui.Round(Shapes.Hex("#5A3A24"), new Color(0, 0, 0, 0), 0, new Color(0, 0, 0, 0), 0, 2);
                foreach (var st in Volcano.Path)
                {
                    var q = ToMap(mr, Volcano.Polar(st.th, st.r, 0).x, Volcano.Polar(st.th, st.r, 0).z);
                    float d = st.kind == 2 ? 5f : 3f;
                    GUI.DrawTexture(new Rect(q.x - d / 2, q.y - d / 2, d, d), zipDot);
                }
            }

            // area names, inked onto the map
            var area = new GUIStyle(Ui.Get("h3")) { alignment = TextAnchor.MiddleCenter, wordWrap = false, fontStyle = FontStyle.Italic };
            area.normal.textColor = new Color(0.35f, 0.24f, 0.14f, 0.75f);
            for (int i = 0; i < AreaNames.Length; i++)
            {
                if (!InView(AreaAt[i].x, AreaAt[i].y)) continue;
                if (i == 4 && !gs.Has("area_puff") || i == 5 && !gs.Has("area_frost")) continue;
                var c = ToMap(mr, AreaAt[i].x, AreaAt[i].y);
                float aw = area.CalcSize(new GUIContent(AreaNames[i])).x + 8;
                GUI.Label(new Rect(Mathf.Clamp(c.x - aw / 2, mr.x + 6, mr.xMax - aw - 6), c.y - 14, aw, 28), AreaNames[i], area);
            }

            // places
            var lbl = new GUIStyle(Ui.Get("tiny")) { alignment = TextAnchor.MiddleCenter, wordWrap = false, fontStyle = FontStyle.Bold };
            lbl.normal.textColor = Ui.Ink;
            foreach (var pl in Places)
            {
                if (!InView(pl.x, pl.z) || pl.secret && !pl.Found(gs)) continue;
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
                if (sp != null && InView(sp.pos.x, sp.pos.z))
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
                if (!InView(pos.x, pos.z)) continue;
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
            var shown = new List<Place>();
            foreach (var pl in Places) if (InView(pl.x, pl.z) && (!pl.secret || pl.Found(gs))) shown.Add(pl);
            var kinds = new List<WoodKind> { WoodKind.Apple, WoodKind.Pine, WoodKind.Birch, WoodKind.Willow };
            if (gs.Has("seen_ember")) kinds.Add(WoodKind.Ember);
            if (gs.Has("seen_starbloom")) kinds.Add(WoodKind.Star);
            if (gs.Has("area_puff")) kinds.Add(WoodKind.Puff);
            if (gs.Has("area_frost")) kinds.Add(WoodKind.Frost);
            if (gs.Has("seen_gloam")) kinds.Add(WoodKind.Jade);
            if (gs.Has("seen_brink")) kinds.Add(WoodKind.Brink);
            int nv = 0; foreach (var v in gs.Vehicles) if (v != null) nv++;
            nv = Mathf.Min(nv, 6);
            // squeeze the rows a little if it all wouldn't fit
            float need = 14 + 22 + shown.Count * 28 + 8 + 22 + kinds.Count * 24 + 32 + 22 + nv * 28;
            float k = Mathf.Clamp(r.height / need, 0.72f, 1f);
            float y = r.y + 14, x = r.x + 16;
            GUI.Label(new Rect(x, y, r.width - 32, 20), "PLACES", Ui.Get("label")); y += 22;
            foreach (var pl in shown)
            {
                bool found = pl.Found(gs);
                if (found) Icons.Draw(new Rect(x, y, 24, 24), pl.icon); else Ui.Dot(new Vector2(x + 12, y + 12), 7, Ui.Parchment, Ui.InkSoft);
                string t = found ? pl.name + (gs.Rank < pl.rank ? " · " + GameState.RankName[pl.rank] : "") : "Not found yet";
                GUI.Label(new Rect(x + 32, y + 3, r.width - 60, 22), t, Ui.Get("small"));
                y += 28 * k;
            }
            y += 8;
            GUI.Label(new Rect(x, y, r.width - 32, 20), "TREES", Ui.Get("label")); y += 22;
            foreach (var kind in kinds)
            {
                GUI.DrawTexture(new Rect(x + 5, y + 5, 14, 14), TreeDot(kind));
                GUI.Label(new Rect(x + 32, y + 3, r.width - 60, 22), Woods.Name(kind), Ui.Get("small"));
                y += 24 * k;
            }
            GUI.DrawTexture(new Rect(x + 8, y + 8, 8, 8), Stump());
            GUI.Label(new Rect(x + 32, y + 3, r.width - 60, 22), "Stump (Q replants)", Ui.Get("small"));
            y += 32 * k;
            GUI.Label(new Rect(x, y, r.width - 32, 20), "YOURS", Ui.Get("label")); y += 22;
            int n = 0;
            foreach (var v in gs.Vehicles)
            {
                if (v == null || n >= 6 || y + 26 > r.yMax) continue;
                Icons.Draw(new Rect(x, y, 26, 26), VehicleIcon(v));
                string vt = v.Title; if (vt.Length > 0) vt = char.ToUpperInvariant(vt[0]) + vt.Substring(1);
                GUI.Label(new Rect(x + 32, y + 4, r.width - 60, 22), vt, Ui.Get("small"));
                y += 28 * k; n++;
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
            string fill = k == WoodKind.Pine ? "#2E5E3A" : k == WoodKind.Birch ? "#E3E6B8" : k == WoodKind.Willow ? "#4FD1C0" : k == WoodKind.Ember ? "#F07A35" : k == WoodKind.Star ? "#C9D6FF" : k == WoodKind.Puff ? "#B79AD6" : k == WoodKind.Frost ? "#3F6E6A" : k == WoodKind.Jade ? "#2FB27A" : k == WoodKind.Brink ? "#F2C24A" : "#6DAA4A";
            string ring = k == WoodKind.Birch ? "#7E8A5A" : k == WoodKind.Willow ? "#1F6E66" : k == WoodKind.Ember ? "#2B2523" : k == WoodKind.Star ? "#2E3A6B" : k == WoodKind.Puff ? "#5B4A7A" : k == WoodKind.Frost ? "#F4F8FA" : k == WoodKind.Jade ? "#E4F3EA" : k == WoodKind.Brink ? "#3E3530" : "#2A4A22";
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
            int nx = ResX + 2, nz = ResZ + 2;
            float step = FullW / ResX;   // the same in z: 400 x 460 m on 680 x 782 pixels
            var hs = new float[nx * nz];
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                    hs[j * nx + i] = Terra.H(Terra.MinX + (i - 0.5f) * step, Terra.MinZ + (j - 0.5f) * step);

            Palette();
            Color parch = cPaper, ink = Shapes.Hex("#6B4A2E"), edge = Shapes.Hex("#C9A877"), post = Shapes.Hex("#5A3A24");
            var rng = new System.Random(20261205);
            var px = new Color32[ResX * ResZ];
            for (int j = 0; j < ResZ; j++)
                for (int i = 0; i < ResX; i++)
                {
                    int k = (j + 1) * nx + (i + 1);
                    float y = hs[k];
                    float hx = (hs[k + 1] - hs[k - 1]) / (2f * step), hz = (hs[k + nx] - hs[k - nx]) / (2f * step);
                    float x = Terra.MinX + (i + 0.5f) * step, z = Terra.MinZ + (j + 0.5f) * step;
                    bool road = false;
                    bool outside = x > Terra.EastX && z > Terra.EastMaxZ;   // the corner north of the basin: no land there
                    Color c = outside ? cPaper : x > 118f ? LandEast(x, z, y, out road) : Land(x, z, y, out road);
                    if (outside) { c.a = 1f; px[j * ResX + i] = Color.Lerp(c, edge, 0.25f); continue; }

                    // relief: light from the north-west, a little exaggerated
                    float lit = (hx + 1.5f - hz) / Mathf.Sqrt(hx * hx + hz * hz + 1f) / 1.5f;
                    float shade = Mathf.Clamp(1f + (lit - 1f) * 1.6f, 0.72f, 1.18f);
                    shade = Mathf.Lerp(shade, 1f + (shade - 1f) * 0.5f, Wall(x, z, y));
                    c *= shade;

                    // contour lines every 1.5 m, a darker one every 6 m (every 3 m and 12 m on Cinderpeak)
                    float ci = x > 125f ? 3f : 1.5f;
                    if (!road && !(z < Terra.BOGZ && y < Terra.BOGY - 0.3f && x < 100f) && Volcano.LavaAt(x, z) <= 0f)
                    {
                        int b0 = Mathf.FloorToInt((y + 30f) / ci), b1 = Mathf.FloorToInt((hs[k + 1] + 30f) / ci), b2 = Mathf.FloorToInt((hs[k + nx] + 30f) / ci);
                        if (b0 != b1 || b0 != b2) c = Color.Lerp(c, ink, Mathf.Max(b0, Mathf.Max(b1, b2)) % 4 == 0 ? 0.42f : 0.2f);
                    }

                    // fences: the ridge gate line, the bog gate line and Cinder Pass, dashed
                    bool ridgeFence = Mathf.Abs(x - Terra.GATE) < 0.5f && z > -95f && z < 95f && Mathf.Abs(z - Terra.RZ(Terra.GATE)) > 3.5f;
                    bool bogFence = Mathf.Abs(z - Terra.BOGZ) < 0.5f && x > -60f && x < 90f && Mathf.Abs(x - Terra.BX) > 3.5f;
                    bool passFence = Mathf.Abs(x - Terra.PASS) < 0.5f && z > -95f && z < 95f && Mathf.Abs(z - Terra.RZ(Terra.PASS)) > 3.5f;
                    // and the north's two gates (v0.21)
                    bool puffFence = Mathf.Abs(z - Terra.PUFFZ) < 0.5f && Mathf.Abs(x - Terra.NX(Terra.PUFFZ)) < 15f && Mathf.Abs(x - Terra.NX(Terra.PUFFZ)) > 3.5f;
                    bool frostFence = Mathf.Abs(z - Terra.FROSTZ) < 0.5f && x > -104f && x < 86f && Mathf.Abs(x - Terra.NX(Terra.FROSTZ)) > 3.5f;
                    if (((ridgeFence || passFence) && Mathf.Repeat(z, 3f) < 1.8f) || ((bogFence || puffFence || frostFence) && Mathf.Repeat(x, 3f) < 1.8f)) c = post;

                    // watercolour wash towards the paper, paper grain, and a browned edge
                    c = Color.Lerp(c, parch, 0.14f);
                    float grain = 0.965f + 0.05f * (float)rng.NextDouble();
                    c *= grain;
                    float e = Mathf.Min(Mathf.Min(i, j), Mathf.Min(ResX - 1 - i, ResZ - 1 - j)) / (float)ResZ;
                    if (e < 0.05f) c = Color.Lerp(c, edge, (1f - e / 0.05f) * 0.55f);
                    c.a = 1f;
                    px[j * ResX + i] = c;
                }
            paper = new Texture2D(ResX, ResZ, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            paper.SetPixels32(px);
            paper.Apply(true, true);
        }

        // The Cinder basin and Cinderpeak, inked in ash and lava.
        static Color LandEast(float x, float z, float y, out bool road)
        {
            Color c = x < 132f ? Land(x, z, y, out road) : Color.Lerp(cAshA, cAshB, 0.5f + 0.5f * Mathf.Sin(x * 0.05f + z * 0.04f));
            road = false;
            float k = Mathf.Clamp01((x - 116f) / 16f);
            if (x < 132f) c = Color.Lerp(c, Color.Lerp(cAshA, cAshB, 0.5f), k * 0.8f);
            float r = Terra.VolcanoR(x, z);
            if (r < Terra.R_FOOT + 4f) c = Color.Lerp(c, cAshDark, Mathf.Clamp01((Terra.R_FOOT + 4f - r) / 16f) * 0.7f);
            if (r < Terra.R_SH) c = cScree;
            if (r < Terra.R_RIM + 0.5f && r > Terra.R_LIP - 0.3f) c = cRim;
            if (r < Terra.R_LIP - 0.3f) c = cCrater;
            // the basin's rocky walls fade to bare paper with their contours, like the valley's
            float walls = Mathf.Clamp01((Mathf.Max(0f, x - 266f) * 2f + Mathf.Max(0f, Mathf.Abs(z) - 95f) * 0.8f - 1.5f) / 5f);
            c = Color.Lerp(c, cPaper, walls * 0.8f);
            float lava = Volcano.LavaAt(x, z);
            if (lava > 0f) c = lava >= 1f ? cLava : cLavaRim;
            float dc = new Vector2(x - Terra.CampX, z - Terra.CampZ).magnitude;
            if (dc < Terra.CampR - 2f) c = Color.Lerp(c, cYard, 0.6f);
            float dr = Mathf.Abs(z - Terra.RZ(x));
            if (x < Terra.RoadEnd + 4f && x > 118f)
            {
                if (dr < 2.2f) { c = cRoad; road = true; }
                else if (dr < 2.9f) { c = cRoadRim; road = true; }
            }
            return c;
        }

        static float Wall(float x, float z, float y)
        {
            // the north (v0.21) sits higher than the valley, so its walls are only its far edges
            if (z > 126f) return Mathf.Clamp01((Mathf.Max(0f, -106f - x) + Mathf.Max(0f, x - 86f) + Mathf.Max(0f, z - 333f)) * 1.2f / 5f);
            return Mathf.Clamp01((y - Terra.Ridge(x) - 1.8f) / 5f);
        }

        // the map's palette, parsed once
        static Color cMeadowA, cMeadowB, cDry, cRidge, cBog, cPaper, cWaterA, cWaterB, cYard, cPlot, cFence, cRoad, cRoadRim, cCauseway;
        static Color cAshA, cAshB, cAshDark, cScree, cRim, cCrater, cLava, cLavaRim;
        static Color cPuffA, cPuffB, cSnow, cIce, cIceRim;
        static void Palette()
        {
            cMeadowA = Shapes.Hex("#B4C98A"); cMeadowB = Shapes.Hex("#9FBB78"); cDry = Shapes.Hex("#D6CDA0"); cRidge = Shapes.Hex("#B5C0A2");
            cBog = Shapes.Hex("#8E9C74"); cPaper = Shapes.Hex("#EAD7AE"); cWaterA = Shapes.Hex("#86B8AE"); cWaterB = Shapes.Hex("#6FA39C");
            cYard = Shapes.Hex("#D2B487"); cPlot = Shapes.Hex("#DCC891"); cFence = Shapes.Hex("#7A4E2D");
            cRoad = Shapes.Hex("#C9A06A"); cRoadRim = Shapes.Hex("#8A6440"); cCauseway = Shapes.Hex("#A9875E");
            cAshA = Shapes.Hex("#CFC3B0"); cAshB = Shapes.Hex("#BDB09C"); cAshDark = Shapes.Hex("#8E8072"); cScree = Shapes.Hex("#6E625A");
            cRim = Shapes.Hex("#4E4440"); cCrater = Shapes.Hex("#3A302C"); cLava = Shapes.Hex("#E8692C"); cLavaRim = Shapes.Hex("#8E3E1E");
            cPuffA = Shapes.Hex("#B3B98E"); cPuffB = Shapes.Hex("#B8A8CF"); cSnow = Shapes.Hex("#F3F1EA"); cIce = Shapes.Hex("#BFDDEA"); cIceRim = Shapes.Hex("#7FA9BF");
        }

        static Color Land(float x, float z, float y, out bool road)
        {
            road = false;
            Color c = Color.Lerp(cMeadowA, cMeadowB, 0.5f + 0.5f * Mathf.Sin(x * 0.05f + z * 0.04f));
            // the valley walls fade to pale dry grass as they climb
            if (z < 126f) c = Color.Lerp(c, cDry, Mathf.Clamp01((y - Terra.Ridge(x) - 2.5f) / 10f) * 0.8f);
            if (x < Terra.GATE) c = Color.Lerp(c, cRidge, Mathf.Clamp01(Terra.Ridge(x) / 6f) * 0.7f);
            if (z < Terra.BOGZ + 6f) c = Color.Lerp(c, cBog, 0.8f * Mathf.Clamp01((Terra.BOGZ + 6f - z) / 14f));
            // anything you can't walk to (the steep valley walls) fades to bare paper with just its contour lines
            c = Color.Lerp(c, cPaper, Wall(x, z, y) * 0.8f);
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
            if (z > Terra.NorthRoadStart) c = LandNorth(x, z, y, c, ref road);
            return c;
        }

        // The north (v0.21): Puffcap Woods' moss and spore patches, Frostpine Heights' snow, the Northway,
        // the Ice Run, the catch pen and the frozen lake.
        static Color LandNorth(float x, float z, float y, Color c, ref bool road)
        {
            if (z > 118f)
            {
                float pk = Mathf.Clamp01((z - 122f) / 12f) * (1f - Mathf.Clamp01((z - 232f) / 10f));
                c = Color.Lerp(c, Color.Lerp(cPuffA, cPuffB, 0.5f + 0.5f * Mathf.Sin(x * 0.07f + z * 0.05f)), pk * 0.85f);
                float fs = Mathf.Clamp01((z - 232f) / 16f);
                c = Color.Lerp(c, cSnow, fs * 0.85f);
                c = Color.Lerp(c, cPaper, Mathf.Clamp01((Mathf.Max(0f, -106f - x) + Mathf.Max(0f, x - 86f) + Mathf.Max(0f, z - 333f)) / 5f) * 0.8f);
            }
            if (z > 236f)
            {
                float t, side; Terra.RunCoords(x, z, out t, out side);
                if (t > -0.02f && t < 1.02f && Mathf.Abs(side) < 2.6f) { c = Mathf.Abs(side) < 2f ? cIce : cIceRim; road = true; }
                if (Mathf.Abs(x - Terra.PenAt.x) < Terra.PenW && Mathf.Abs(z - Terra.PenAt.y) < Terra.PenD) c = Color.Lerp(c, cYard, 0.5f);
                float dl = new Vector2(x - Terra.LKX, z - Terra.LKZ).magnitude;
                if (dl < Terra.LKR) { c = Color.Lerp(cIce, cWaterA, 0.3f); road = true; }
            }
            if (z < Terra.NorthRoadEnd)
            {
                float dn = Mathf.Abs(x - Terra.NX(z));
                if (dn < 2.2f) { c = cRoad; road = true; }
                else if (dn < 2.9f) { c = cRoadRim; road = true; }
            }
            return c;
        }
    }
}
