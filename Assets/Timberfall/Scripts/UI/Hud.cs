using UnityEngine;

namespace Timberfall
{
    // On-screen HUD, start card, help card and shop, drawn with Unity's immediate-mode GUI
    // so the demo needs no prefabs or canvases. Swap for UI Toolkit when the art pass comes.
    public class Hud : MonoBehaviour
    {
        public static Hud I;
        public static bool Playing { get { return I != null && I.started && !I.shop && !I.help; } }
        public static bool Started { get { return I != null && I.started; } }

        bool started, shop, help;
        Vector2 scroll;
        GUIStyle panel, title, h2, body, small, big, toastS, pill, tipS, slot, button, card;
        Texture2D texCream, texDark, texAmber, texBar, texGreen, texWhite, texAmberDim;
        Color ink = new Color32(59, 46, 36, 255);

        void Awake() { I = this; AudioListener.volume = Settings.Volume; }

        public void OpenShop() { shop = true; scroll = Vector2.zero; }
        void CloseShop() { shop = false; }

        void Update()
        {
            if (GameInput.Down(Btn.Esc))
            {
                if (shop) CloseShop();
                else if (Player.I != null && Player.I.placing) Player.I.CancelPlacing();
                else if (started) help = !help;
            }
            if (started && !shop && GameInput.Down(Btn.H)) help = !help;
            bool lockIt = Playing;
            Cursor.lockState = lockIt ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockIt;
        }

        static Texture2D Tex(Color c)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c); t.Apply();
            return t;
        }

        void Styles()
        {
            if (panel != null) return;
            texCream = Tex(new Color32(251, 245, 233, 236));
            texDark = Tex(new Color32(59, 46, 36, 220));
            texAmber = Tex(new Color32(201, 119, 47, 255));
            texAmberDim = Tex(new Color32(205, 191, 166, 255));
            texBar = Tex(new Color32(230, 217, 190, 255));
            texGreen = Tex(new Color32(94, 158, 69, 255));
            texWhite = Tex(Color.white);
            panel = new GUIStyle(GUI.skin.box) { padding = new RectOffset(18, 18, 14, 14) };
            panel.normal.background = texCream;
            card = new GUIStyle(panel) { padding = new RectOffset(14, 14, 10, 10) };
            body = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true, richText = true };
            body.normal.textColor = ink;
            small = new GUIStyle(body) { fontSize = 13 };
            small.normal.textColor = new Color32(92, 74, 59, 255);
            title = new GUIStyle(body) { fontSize = 40, fontStyle = FontStyle.Bold, wordWrap = false };
            h2 = new GUIStyle(body) { fontSize = 24, fontStyle = FontStyle.Bold };
            big = new GUIStyle(body) { fontSize = 22, fontStyle = FontStyle.Bold, wordWrap = false };
            toastS = new GUIStyle(body) { fontSize = 32, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            toastS.normal.textColor = new Color32(255, 248, 232, 255);
            pill = new GUIStyle(GUI.skin.box) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(14, 14, 6, 6), wordWrap = false };
            pill.normal.background = texDark; pill.normal.textColor = new Color32(255, 248, 232, 255);
            tipS = new GUIStyle(pill) { fontStyle = FontStyle.Bold };
            tipS.normal.background = texCream; tipS.normal.textColor = ink;
            slot = new GUIStyle(GUI.skin.box) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            slot.normal.background = texCream; slot.normal.textColor = ink;
            button = new GUIStyle(GUI.skin.button) { fontSize = 16, fontStyle = FontStyle.Bold, padding = new RectOffset(14, 14, 8, 8) };
            button.normal.background = texAmber; button.hover.background = texAmber; button.active.background = texDark;
            button.normal.textColor = button.hover.textColor = button.active.textColor = Color.white;
        }

        void OnGUI()
        {
            Styles();
            float sc = Mathf.Clamp(Screen.height / 900f, 0.7f, 1.8f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(sc, sc, 1));
            float W = Screen.width / sc, H = Screen.height / sc;
            var gs = GameState.I;
            if (gs == null) return;

            if (!started) { StartCard(W, H); return; }
            DrawHud(W, H, gs);
            if (shop) ShopCard(W, H, gs);
            if (help) HelpCard(W, H);
        }

        void StartCard(float W, float H)
        {
            var r = new Rect(W / 2 - 290, H / 2 - 270, 580, 540);
            GUI.Box(r, GUIContent.none, panel);
            GUILayout.BeginArea(new Rect(r.x + 24, r.y + 18, r.width - 48, r.height - 36));
            GUILayout.Label("Timberfall", title);
            GUILayout.Label("Playable demo: your first afternoon in Hollowmere valley.", body);
            GUILayout.Space(8);
            GUILayout.Label("• <b>Mouse</b> to look, <b>W A S D</b> to walk, <b>Shift</b> run, <b>Space</b> jump, <b>C</b> crouch", body);
            GUILayout.Label("• <b>Mouse wheel</b> zooms from first person out to third person", body);
            GUILayout.Label("• <b>Click</b> a trunk to chop where you aim. <b>Click and hold</b> loose wood to carry it", body);
            GUILayout.Label("• Load the <b>handcart</b> (<b>F</b> to pull it) and follow the road east to the <b>Timber Exchange</b>. Push wood onto the roller conveyor, or press <b>T</b> beside it to tip the whole load", body);
            GUILayout.Label("• Press <b>E</b> at Fennick's counter to shop. Place a <b>Densifier</b> or <b>Rattlebox Mill</b> on your plot and drop wood in its hopper", body);
            GUILayout.Space(12);
            GUILayout.BeginHorizontal();
            if (SaveSystem.HasSave)
            {
                if (GUILayout.Button("Continue", button, GUILayout.Height(46), GUILayout.Width(170)))
                {
                    started = true;
                    if (SaveSystem.Load()) GameState.I.Toast("Welcome back");
                }
                GUILayout.Space(10);
                if (GUILayout.Button("New game", button, GUILayout.Height(46), GUILayout.Width(170)))
                {
                    SaveSystem.Delete();
                    started = true;
                    GameState.I.Toast("Chop a tree, load the cart, haul it east");
                }
            }
            else if (GUILayout.Button("Click to start", button, GUILayout.Height(46), GUILayout.Width(200)))
            {
                started = true;
                GameState.I.Toast("Chop a tree, load the cart, haul it east");
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(8);
            GUILayout.Label("Built from simple shapes to show how the game plays, not final art. Demo shortcut: P adds 1,000 coins. H or Esc shows help.", small);
            GUILayout.EndArea();
        }

        void HelpCard(float W, float H)
        {
            float hh = Mathf.Min(H - 20f, 740f);
            var r = new Rect(W / 2 - 300, H / 2 - hh / 2f, 600, hh);
            GUI.Box(r, GUIContent.none, panel);
            GUILayout.BeginArea(new Rect(r.x + 24, r.y + 18, r.width - 48, r.height - 36));
            GUILayout.Label("How to play", h2);
            string[] lines =
            {
                "<b>Look</b> mouse · <b>Move</b> W A S D · <b>Run</b> Shift · <b>Jump</b> Space · <b>Crouch</b> C",
                "<b>Zoom</b> mouse wheel: all the way in is first person, out is third person",
                "<b>Chop</b> click where you aim. Same spot cuts deeper, a new height starts a new cut",
                "<b>Grab</b> click and hold loose wood, or hold right click. Crouch to steady it",
                "<b>Handcart</b> F to pull · <b>Ox wagon</b> E to drive · <b>Strap</b> G · <b>Tip load</b> T by the conveyor",
                "<b>Shop</b> E at Fennick's counter · <b>Place machine</b> click on your plot, R turns it",
                "<b>Machines</b> drop wood into the hopper. Densifiers add value, the mill makes planks",
                "<b>Workbench</b> drop planks on it to craft goods · E beside it changes the recipe",
                "<b>Commissions</b> sell a matching crafted good for bonus coins and rep (board by Fennick's)",
                "<b>Seeds</b> felling drops a seed · Q plants where you aim · Z picks the seed type",
                "<b>Ridge</b> gusts roll loose logs: strap loads, stand windbreaks · zip-line at the lookout (E)",
                "<b>Demo shortcut</b> P adds 1,000 coins",
            };
            foreach (var l in lines) GUILayout.Label("• " + l, body);
            GUILayout.Space(8);
            GUILayout.Label("Settings", h2);
            GUILayout.BeginHorizontal(); GUILayout.Label("Mouse sensitivity", body, GUILayout.Width(170)); Settings.Sensitivity = GUILayout.HorizontalSlider(Settings.Sensitivity, 0.2f, 3f, GUILayout.Width(260)); GUILayout.Label(Settings.Sensitivity.ToString("0.0"), body); GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(); GUILayout.Label("Field of view", body, GUILayout.Width(170)); Settings.Fov = Mathf.Round(GUILayout.HorizontalSlider(Settings.Fov, 55f, 100f, GUILayout.Width(260))); GUILayout.Label(Settings.Fov.ToString("0"), body); GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(); GUILayout.Label("Volume", body, GUILayout.Width(170)); Settings.Volume = GUILayout.HorizontalSlider(Settings.Volume, 0f, 1f, GUILayout.Width(260)); GUILayout.Label(Mathf.RoundToInt(Settings.Volume * 100) + "%", body); GUILayout.EndHorizontal();
            Settings.InvertY = GUILayout.Toggle(Settings.InvertY, " Invert mouse Y");
            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Back to work", button, GUILayout.Height(44), GUILayout.Width(180))) help = false;
            GUILayout.Space(10);
            if (GUILayout.Button("Save now", button, GUILayout.Height(44), GUILayout.Width(150))) SaveSystem.Save();
            GUILayout.EndHorizontal();
            GUILayout.Label("The game also saves every minute and when you quit.", small);
            GUILayout.EndArea();
        }

        void ShopCard(float W, float H, GameState gs)
        {
            var r = new Rect(W / 2 - 320, H / 2 - 300, 640, 600);
            GUI.Box(r, GUIContent.none, panel);
            GUILayout.BeginArea(new Rect(r.x + 20, r.y + 16, r.width - 40, r.height - 32));
            GUILayout.BeginHorizontal();
            GUILayout.Label("Fennick & Bram's counter", h2);
            GUILayout.FlexibleSpace();
            GUILayout.Label("Coins " + gs.coins.ToString("N0"), big);
            GUILayout.EndHorizontal();
            GUILayout.Label("Tools from Fennick, machines from Bram. Machines go on your plot.", small);
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(460));
            foreach (var it in gs.Items)
            {
                string st = gs.Status(it);
                GUILayout.BeginHorizontal(card);
                GUILayout.BeginVertical();
                GUILayout.Label("<b>" + it.name + "</b>  ·  " + it.price.ToString("N0") + " coins", body);
                GUILayout.Label(it.desc, small);
                GUILayout.EndVertical();
                GUI.enabled = st == "";
                if (GUILayout.Button(st == "" ? "Buy" : st, button, GUILayout.Width(150), GUILayout.Height(44)))
                {
                    Machine.Kind k; int tier;
                    if (gs.Buy(it, out k, out tier) && tier >= 0)
                    {
                        shop = false;
                        Player.I.StartPlacing(k, tier, it.price);
                    }
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                GUILayout.Space(4);
            }
            GUILayout.EndScrollView();
            GUILayout.Space(6);
            if (GUILayout.Button("Back to work", button, GUILayout.Height(40), GUILayout.Width(170))) CloseShop();
            GUILayout.EndArea();
        }

        void Bar(Rect r, float k, Texture2D fill)
        {
            GUI.DrawTexture(r, texBar);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(k), r.height), fill);
        }

        void DrawHud(float W, float H, GameState gs)
        {
            // coins and rank
            GUI.Box(new Rect(16, 16, 260, 92), GUIContent.none, card);
            GUI.Label(new Rect(30, 22, 240, 30), "Coins  " + gs.coins.ToString("N0"), big);
            int rk = gs.Rank;
            bool more = rk + 1 < GameState.RankRep.Length;
            GUI.Label(new Rect(30, 54, 240, 22), GameState.RankName[rk] + (more ? "  ·  " + gs.rep + " / " + GameState.RankRep[rk + 1] + " rep" : "  ·  " + gs.rep + " rep"), small);
            float k = more ? (gs.rep - GameState.RankRep[rk]) / (float)(GameState.RankRep[rk + 1] - GameState.RankRep[rk]) : 1f;
            Bar(new Rect(30, 80, 230, 8), k, texGreen);

            // clock and order
            int mins = Mathf.FloorToInt(gs.clockMinutes) % (24 * 60);
            int hh = mins / 60, mm = mins % 60;
            string clock = "Autumn · Day 1 · " + ((hh + 11) % 12 + 1) + ":" + mm.ToString("00") + (hh < 12 ? " AM" : " PM");
            GUI.Box(new Rect(W - 286, 16, 270, 34), clock, tipS);
            string banner = "";
            if (RoadEvents.I != null && RoadEvents.I.rushT > 0)
            {
                int left = Mathf.CeilToInt(RoadEvents.I.rushT);
                banner = "Market rush: " + Woods.Name(RoadEvents.I.rushKind).ToLowerInvariant() + " +" + Mathf.RoundToInt(RoadEvents.RushBonus * 100) + "% · " + left / 60 + ":" + (left % 60).ToString("00");
            }
            var pl = Player.I;
            if (Wind.I != null && pl != null && Terra.OnRidge(pl.transform.position))
            {
                string w = Wind.I.Gusting ? "GUST from the " + Wind.I.DirName + "!" : Wind.I.warn > 0 ? "Wind rising from the " + Wind.I.DirName + "…" : "Wind: light";
                if (Wind.Sheltered(pl.transform.position)) w += " (sheltered)";
                banner = banner == "" ? w : w + "\n" + banner;
            }
            if (banner != "")
            {
                var bc = new GUIContent(banner); var bs = tipS.CalcSize(bc);
                GUI.Box(new Rect(W / 2 - bs.x / 2, 16, bs.x, bs.y), bc, tipS);
            }
            var o = gs.Current;
            GUI.Box(new Rect(W - 296, 58, 280, 116), GUIContent.none, card);
            GUILayout.BeginArea(new Rect(W - 282, 64, 252, 104));
            if (o != null)
            {
                GUILayout.Label("<b>" + o.who + "</b>", small);
                GUILayout.Label("<b>" + o.title + "</b>", body);
                GUILayout.Label(gs.orderCount + " / " + o.need + " " + o.desc, small);
                GUILayout.Space(2);
                Bar(GUILayoutUtility.GetRect(240, 8), gs.orderCount / (float)o.need, texAmber);
            }
            else
            {
                GUILayout.Label("<b>ALL DEMO ORDERS DONE</b>", small);
                GUILayout.Label("<b>Thanks for playing!</b>", body);
                GUILayout.Label("The full game opens the ridge, the bog and beyond.", small);
            }
            GUILayout.EndArea();

            // commission board summary
            GUI.Box(new Rect(W - 296, 182, 280, 100), GUIContent.none, card);
            GUILayout.BeginArea(new Rect(W - 282, 188, 252, 90));
            GUILayout.Label("<b>COMMISSIONS</b>  (crafted goods)", small);
            foreach (var c in gs.commissions) GUILayout.Label("• " + c.Text + "  <b>+" + c.coins + "</b>", small);
            GUILayout.EndArea();

            // crosshair
            float cx = W / 2, cy = H / 2;
            GUI.DrawTexture(new Rect(cx - 7, cy - 1.5f, 14, 3), texWhite);
            GUI.DrawTexture(new Rect(cx - 1.5f, cy - 7, 3, 14), texWhite);

            var p = Player.I;
            if (p != null && Playing)
            {
                if (!string.IsNullOrEmpty(p.tip)) { var c = new GUIContent(p.tip); var sz = pill.CalcSize(c); GUI.Box(new Rect(cx - sz.x / 2, cy + 26, sz.x, sz.y), c, pill); }
                if (!string.IsNullOrEmpty(p.info)) { var c = new GUIContent(p.info); var sz = tipS.CalcSize(c); GUI.Box(new Rect(cx - sz.x / 2, cy + 64, sz.x, sz.y), c, tipS); }
            }

            // toast
            if (gs.toastT > 0)
            {
                var col = GUI.color; GUI.color = new Color(1, 1, 1, Mathf.Clamp01(gs.toastT * 3f));
                var sh = new GUIStyle(toastS); sh.normal.textColor = new Color32(138, 75, 31, 255);
                GUI.Label(new Rect(0, H * 0.2f + 2, W, 50), gs.toast, sh);
                GUI.Label(new Rect(0, H * 0.2f, W, 50), gs.toast, toastS);
                GUI.color = col;
            }

            // tools strip and key hints
            string[,] slots =
            {
                { "Axe", GameState.AxeNames[gs.axeTier] },
                { "Strap", gs.strapTool ? "Owned" : "Not owned" },
                { "Densifier", gs.densifier != null ? Machine.Tiers[gs.densifier.tier].mk : "None" },
                { "Mill", gs.mill != null ? "Rattlebox" : "None" },
                { "Seeds", p == null ? "" : Woods.Name((WoodKind)p.SeedSel) + " × " + gs.seeds[p.SeedSel] },
                { "View", p == null ? "" : (p.FirstPerson ? "1st person" : "3rd person") + (p.Crouching ? " · crouch" : "") },
            };
            int n = slots.GetLength(0);
            float sw = 112, gap = 8, total = n * sw + (n - 1) * gap, sx = W / 2 - total / 2;
            for (int i = 0; i < n; i++)
                GUI.Box(new Rect(sx + i * (sw + gap), H - 96, sw, 50), slots[i, 0] + "\n" + slots[i, 1], slot);
            var keys = new GUIContent("Wheel zoom · Space jump · C crouch · E use · F pull cart · G strap · T tip load · Q plant · Z seed · H help");
            var ks = tipS.CalcSize(keys);
            GUI.Box(new Rect(W / 2 - ks.x / 2, H - 38, ks.x, ks.y), keys, tipS);
        }
    }
}
