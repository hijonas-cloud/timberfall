using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // Title menu, HUD, pause menu and Fennick's shop, in the cozy woodshop style (see Ui.cs and the
    // mockup). Drawn with Unity's immediate-mode GUI, so there are no prefabs or canvases to set up.
    public class Hud : MonoBehaviour
    {
        public static Hud I;
        public static bool Playing { get { return I != null && I.started && !I.shop && !I.help && !I.map && !I.book && !I.ledger; } }
        public static bool Started { get { return I != null && I.started; } }

        bool started, shop, help, map, book, ledger;
        Vector2 scroll, ctlScroll, extraScroll;
        int menuTab, shopTab, pick = -1;
        static readonly string[] MenuTabs = { "Play", "Settings", "Controls", "Credits" };
        static readonly string[] ShopTabs = { "Tools", "Machines", "Hauling", "Style" };

        void Awake() { I = this; AudioListener.volume = Settings.Volume; }

        public void OpenShop()
        {
            // still carrying a machine you haven't placed? put it back on the shelf first, so its coins aren't lost
            if (Player.I != null && Player.I.placing) Player.I.CancelPlacing();
            shop = true; scroll = Vector2.zero; pick = -1; Sfx.Play("coin", 0.5f);
        }
        void CloseShop() { shop = false; }

        void Update()
        {
            if (GameInput.Down(Btn.Esc))
            {
                if (shop) CloseShop();
                else if (help) help = false;
                else if (map) { map = false; Sfx.Play("paper", 0.6f); }
                else if (book) { book = false; Sfx.Play("paper", 0.6f); }
                else if (ledger) { ledger = false; Sfx.Play("paper", 0.6f); }
                else if (Player.I != null && Player.I.placing) Player.I.CancelPlacing();
                else if (started) help = !help;
            }
            if (started && !shop && GameInput.Down(Btn.H)) help = !help;
            if (started && !shop && !help && GameInput.Down(Btn.M))
            {
                if (Features.On("map")) { map = !map; if (map) ledger = false; Sfx.Play("paper", 0.6f); }
                else if (GameState.I != null) GameState.I.Toast("The map is switched off (Pause > Extras)");
            }
            if (map && !Features.On("map")) map = false;
            if (started && !shop && !help && GameInput.Down(Btn.J))
            {
                if (Features.On("oddities")) { book = !book; map = false; ledger = false; Sfx.Play("paper", 0.6f); }
                else if (GameState.I != null) GameState.I.Toast("The Woodbook is switched off (Pause > Extras)");
            }
            if (book && map) book = false;
            if (started && !shop && !help && GameInput.Down(Btn.L))
            {
                if (Features.On("ledger")) { ledger = !ledger; map = false; book = false; Sfx.Play("paper", 0.6f); }
                else if (GameState.I != null) GameState.I.Toast("The goals ledger is switched off (Pause > Extras)");
            }
            if (ledger && !Features.On("ledger")) ledger = false;
            if (started && GameState.I != null && Player.I != null) MapView.Tick(GameState.I, Player.I.transform.position);
            if (started && GameState.I != null) Ledger.Tick(GameState.I);
            // v0.21: arrival cards, the first-day guide and the sale pops
            if (started && GameState.I != null && Player.I != null) Areas.Tick(GameState.I, Player.I.transform.position);
            if (started && GameState.I != null) Guide.Tick(GameState.I);
            if (GameState.I != null)
                for (int i = GameState.I.pops.Count - 1; i >= 0; i--) { GameState.I.pops[i].t -= Time.deltaTime; if (GameState.I.pops[i].t <= 0f) GameState.I.pops.RemoveAt(i); }
            bool lockIt = Playing;
            Cursor.lockState = lockIt ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockIt;
        }

        void OnGUI()
        {
            Ui.Init();
            float sc = Mathf.Clamp(Screen.height / 900f, 0.7f, 1.8f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(sc, sc, 1));
            float W = Screen.width / sc, H = Screen.height / sc;
            var gs = GameState.I;
            if (gs == null) return;

            if (!started) { TitleMenu(W, H); return; }
            DrawHud(W, H, gs);
            if (shop || help || map || book || ledger) GUI.DrawTexture(new Rect(0, 0, W, H), Ui.Round(new Color(0.16f, 0.1f, 0.04f, 0.45f), new Color(0, 0, 0, 0), 0, new Color(0, 0, 0, 0), 0, 2));
            if (map && !help) MapView.Draw(W, H, gs, Player.I);
            if (book && !help) WoodbookView.Draw(W, H, gs);
            if (ledger && !help) LedgerView.Draw(W, H, gs);
            if (shop) ShopCard(W, H, gs);
            if (help) PauseCard(W, H);
        }

        // ---------- title menu ----------
        void TitleMenu(float W, float H)
        {
            // soft wash so the live valley behind reads as a backdrop
            GUI.DrawTexture(new Rect(0, 0, W, H), Ui.Round(new Color(0.96f, 0.84f, 0.65f, 0.35f), new Color(0, 0, 0, 0), 0, new Color(0, 0, 0, 0), 0, 2));
            float x = Mathf.Max(40, W * 0.08f), y = Mathf.Max(30, H * 0.1f);
            Ui.ShadowLabel(new Rect(x, y, 700, 110), "Timberfall", Ui.Get("title"), Ui.Parchment);
            var sub = new GUIStyle(Ui.Get("h2")); sub.normal.textColor = Ui.InkSoft;
            GUI.Label(new Rect(x + 4, y + 104, 600, 30), "A cozy lumber tycoon in Hollowmere valley", sub);

            var r = new Rect(x, y + 150, 540, Mathf.Min(H - y - 180, 520));
            Ui.Panel(r);
            var inner = new Rect(r.x + 32, r.y + 28, r.width - 64, r.height - 60);
            float tw = (inner.width - 8 * 3) / 4f;
            for (int i = 0; i < MenuTabs.Length; i++)
                if (GUI.Button(new Rect(inner.x + i * (tw + 8), inner.y, tw, 40), MenuTabs[i], Ui.Get(menuTab == i ? "tabOn" : "tabOff"))) { menuTab = i; Sfx.Play("jump", 0.4f); }
            GUILayout.BeginArea(new Rect(inner.x, inner.y + 56, inner.width, inner.height - 56));
            if (menuTab == 0) PlayTab(inner.width);
            else if (menuTab == 1) SettingsRows(inner.width);
            else if (menuTab == 2) ControlLines();
            else Credits();
            GUILayout.EndArea();
            var ver = new GUIStyle(Ui.Get("hint")) { alignment = TextAnchor.MiddleRight };
            Ui.ShadowLabel(new Rect(W - 520, H - 34, 500, 24), "v" + GameState.Version + " · built from blocks, art comes later", ver, new Color(0.2f, 0.12f, 0.05f, 0.6f));
        }

        void PlayTab(float w)
        {
            if (SaveSystem.HasSave)
            {
                if (Ui.Button(GUILayoutUtility.GetRect(w, 64), "Continue"))
                {
                    started = true;
                    if (SaveSystem.Load()) GameState.I.Toast("Welcome back");
                }
                GUILayout.Space(12);
                if (Ui.Button(GUILayoutUtility.GetRect(w, 56), "New game", "btnGreen"))
                {
                    SaveSystem.Delete();
                    started = true;
                    GameState.I.Toast("Chop a tree, load the cart, haul it east");
                }
            }
            else if (Ui.Button(GUILayoutUtility.GetRect(w, 64), "Start a new game"))
            {
                started = true;
                GameState.I.Toast("Chop a tree, load the cart, haul it east");
            }
            GUILayout.Space(14);
            GUILayout.Label("Your first season as an apprentice woodcutter. Chop, haul and sell at the Timber Exchange, build up your plot, and earn the reputation to open the ridge and the bog.", Ui.Get("small"));
            GUILayout.FlexibleSpace();
            if (Ui.Button(GUILayoutUtility.GetRect(160, 44, GUILayout.Width(160)), "Quit", "btnCream")) Application.Quit();
        }

        void Credits()
        {
            GUILayout.Label("Timberfall demo", Ui.Get("h2"));
            GUILayout.Space(6);
            GUILayout.Label("Game design and direction: you.", Ui.Get("body"));
            GUILayout.Label("Code, world and sounds: built with Claude, version by version.", Ui.Get("body"));
            GUILayout.Space(6);
            GUILayout.Label("The valley, trees, machines and every sound are generated from code at runtime. Fonts: Fredoka and Nunito (SIL Open Font License).", Ui.Get("small"));
            GUILayout.Space(6);
            GUILayout.Label("Thanks to Fennick, Bram, Marrow and Auntie Plume for their patience.", Ui.Get("small"));
        }

        static readonly string[,] Controls =
        {
            { "Mouse", "look" }, { "W A S D", "walk" }, { "Shift", "run" }, { "Space", "jump" }, { "C", "crouch" },
            { "Wheel", "zoom between first and third person" }, { "1 to 6", "pick a tool: axe, bucksaw, pike, strap, seeds, lantern" },
            { "Click", "use the tool in your hand (chop, saw, hook, strap, plant)" }, { "Hold click", "grab loose wood (crouch to steady it)" },
            { "E", "use: shop, workbench recipe, drive Clementine or the wagon, zip-line" }, { "Space", "while driving: brake (handbrake slides the back)" }, { "Click", "while driving a truck: horn" }, { "F", "pull the cart, hitch the trailer" }, { "G", "strap the load" },
            { "T", "tip the load onto the sell conveyor" }, { "R", "sharpen your axe (at a grindstone) or turn something you're placing" }, { "Q / Z", "plant a seed / pick the seed type (or press 5 twice)" },
            { "M", "valley map" }, { "J", "Woodbook: woods and rare trees you've found" }, { "L", "goals ledger: long goals with bronze, silver and gold medals" }, { "Esc", "pause (Extras: switch my additions on or off)" }, { "P", "+1,000 coins (Shift+P: +100 rep), only with Extras > Test shortcuts on" }, { "Esc > Dev", "dev tools: jump to any rank, coins, axes, max everything, go anywhere" },
        };

        void ControlLines()
        {
            ctlScroll = GUILayout.BeginScrollView(ctlScroll);
            var ks = Ui.Get("key");
            for (int i = 0; i < Controls.GetLength(0); i++)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(Controls[i, 0], ks, GUILayout.Width(96), GUILayout.Height(24));
                GUILayout.Space(10);
                GUILayout.Label(Controls[i, 1], Ui.Get("small"));
                GUILayout.EndHorizontal();
                GUILayout.Space(2);
            }
            GUILayout.EndScrollView();
        }

        // Extras: my own additions (INVENTED.md), each with an on/off switch
        void ExtrasRows(float w)
        {
            GUILayout.Label("Things I added on my own. Switch any of them off here, any time. INVENTED.md in the project folder lists them all.", Ui.Get("small"));
            GUILayout.Space(8);
            extraScroll = GUILayout.BeginScrollView(extraScroll);
            foreach (var f in Features.All)
            {
                bool on = Features.On(f.id);
                GUILayout.BeginHorizontal();
                if (Ui.Button(GUILayoutUtility.GetRect(84, 40, GUILayout.Width(84)), on ? "On" : "Off", on ? "btnGreen" : "btnCream")) { Features.Set(f.id, !on); Sfx.Play("tick"); }
                GUILayout.Space(12);
                GUILayout.BeginVertical();
                GUILayout.Label(f.name + "  <size=12><color=#A0522D>" + f.ver + "</color></size>", Ui.Get("h3"));
                GUILayout.Label(f.desc, Ui.Get("small"));
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
                GUILayout.Space(10);
            }
            GUILayout.EndScrollView();
        }

        void Slider(string label, ref float v, float min, float max, string shown)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, Ui.Get("h3"), GUILayout.Width(170));
            v = GUILayout.HorizontalSlider(v, min, max, GUILayout.Width(200));
            GUILayout.Space(10);
            GUILayout.Label(shown, Ui.Get("body"), GUILayout.Width(60));
            GUILayout.EndHorizontal();
            GUILayout.Space(12);
        }

        void SettingsRows(float w)
        {
            float s = Settings.Sensitivity; Slider("Mouse sensitivity", ref s, 0.2f, 3f, s.ToString("0.0")); Settings.Sensitivity = s;
            float f = Settings.Fov; Slider("Field of view", ref f, 55f, 100f, Mathf.Round(f).ToString("0")); Settings.Fov = Mathf.Round(f);
            float v = Settings.Volume; Slider("Volume", ref v, 0f, 1f, Mathf.RoundToInt(v * 100) + "%"); Settings.Volume = v;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Invert mouse Y", Ui.Get("h3"), GUILayout.Width(170));
            if (Ui.Button(GUILayoutUtility.GetRect(110, 40, GUILayout.Width(110)), Settings.InvertY ? "On" : "Off", Settings.InvertY ? "btnGreen" : "btnCream")) Settings.InvertY = !Settings.InvertY;
            GUILayout.EndHorizontal();
        }

        // ---------- pause ----------
        int pauseTab;
        void PauseCard(float W, float H)
        {
            float h = Mathf.Min(H - 40, 600);
            var r = new Rect(W / 2 - 330, H / 2 - h / 2, 660, h);
            Ui.Panel(r, "Paused", "Take a breather. The valley will wait.");
            var inner = new Rect(r.x + 36, r.y + 112, r.width - 72, r.height - 150);
            string[] tabs = { "Settings", "Controls", "Extras", "Dev" };
            for (int i = 0; i < tabs.Length; i++)
                if (GUI.Button(new Rect(inner.x + i * 148, inner.y, 140, 38), tabs[i], Ui.Get(pauseTab == i ? "tabOn" : "tabOff"))) pauseTab = i;
            GUILayout.BeginArea(new Rect(inner.x, inner.y + 52, inner.width, inner.height - 120));
            if (pauseTab == 0) SettingsRows(inner.width); else if (pauseTab == 1) ControlLines(); else if (pauseTab == 2) ExtrasRows(inner.width);
            else if (DevTools.Draw(inner.width)) help = false;   // v0.25: dev tools for testing (DevTools.cs)
            GUILayout.EndArea();
            float by = r.yMax - 92, bx = inner.x;
            if (Ui.Button(new Rect(bx, by, 190, 52), "Back to work")) help = false;
            if (Ui.Button(new Rect(bx + 202, by, 130, 52), "Save", "btnGreen")) SaveSystem.Save();
            if (Ui.Button(new Rect(bx + 344, by, 130, 52), "Main menu", "btnCream"))
            {
                SaveSystem.Save();
                UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            }
            if (Ui.Button(new Rect(bx + 486, by, 102, 52), "Quit", "btnCream")) { SaveSystem.Save(); Application.Quit(); }
        }

        // ---------- shop ----------
        struct Meta { public int tab; public string tile, icon; public Meta(int t, string a, string b) { tab = t; tile = a; icon = b; } }
        static Meta MetaFor(string id)
        {
            switch (id)
            {
                case "pouch": return new Meta(0, "#DCEBCF", "#5E9E45");
                case "cap": return new Meta(3, "#DCEBCF", "#5E8C6A");
                case "bucksaw": return new Meta(0, "#F1DCC0", "#B07A45");
                case "iron": return new Meta(0, "#E6DCCB", "#8C979B");
                case "steel": return new Meta(0, "#CFE3C0", "#6E7B80");
                case "ridge": return new Meta(0, "#D6E4EC", "#4E6675");
                case "ember": return new Meta(0, "#F6DCC8", "#E0702A");
                case "pike": return new Meta(0, "#F1DCC0", "#5A3A24");
                case "charm": return new Meta(0, "#DCEBCF", "#C9A13B");
                case "hickory": return new Meta(0, "#F1DCC0", "#C99B62");
                case "whetstone": return new Meta(0, "#E2E5E8", "#8C979B");
                case "harness": return new Meta(2, "#F1DCC0", "#8A5A33");
                case "lantern": return new Meta(0, "#DBE4EF", "#F2C14E");
                case "flannel": return new Meta(3, "#DBE4EF", "#3E6B8C");
                case "strap": return new Meta(2, "#F6DFC6", "#D9772B");
                case "wagon": return new Meta(2, "#F6DFC6", "#B5503A");
                case "trailer": return new Meta(2, "#DCEBCF", "#5E8C6A");
                case "clementine": return new Meta(2, "#FBE3CC", "#E0702A");
                case "tractor": return new Meta(2, "#DCEBCF", "#4F8F3A");
                case "flatbed": return new Meta(2, "#D6EAE8", "#3F8F8A");
                case "windbreak": return new Meta(2, "#F1DCC0", "#A8754A");
                case "mat": return new Meta(2, "#E3DCCB", "#8A6A48");
                case "mill": return new Meta(1, "#F1DCC0", "#7A4E2D");
                case "bench": return new Meta(1, "#F1DCC0", "#B07A45");
                case "conveyor": return new Meta(1, "#E2E5E8", "#9AA3A8");
            }
            if (id.StartsWith("den"))
            {
                int t = 0; int.TryParse(id.Substring(3), out t);
                return new Meta(1, "#E6E1D6", Machine.Tiers[Mathf.Clamp(t, 0, Machine.Tiers.Length - 1)].color);
            }
            return new Meta(0, "#EAD9B8", "#8A5A33");
        }

        void ShopCard(float W, float H, GameState gs)
        {
            float h = Mathf.Min(H - 40, 640), w = Mathf.Min(W - 40, 960);
            var r = new Rect(W / 2 - w / 2, H / 2 - h / 2, w, h);
            Ui.Panel(r, "Fennick & Bram", "\"Tools from me, machines from Bram. Mind the sawdust.\"");
            // coins on the header
            var coinR = new Rect(r.xMax - 250, r.y + 30, 160, 44);
            GUI.Box(coinR, GUIContent.none, Ui.Get("pillCream"));
            Icons.Draw(new Rect(coinR.x + 8, coinR.y + 6, 30, 30), "coin");
            var cs = new GUIStyle(Ui.Get("h2")) { alignment = TextAnchor.MiddleLeft, wordWrap = false };
            GUI.Label(new Rect(coinR.x + 44, coinR.y + 4, 110, 34), gs.coins.ToString("N0"), cs);
            if (Ui.Button(new Rect(r.xMax - 76, r.y + 28, 48, 48), "X", "btnCream")) CloseShop();

            float top = r.y + 104;
            for (int i = 0; i < ShopTabs.Length; i++)
                if (GUI.Button(new Rect(r.x + 32 + i * 136, top, 128, 40), ShopTabs[i], Ui.Get(shopTab == i ? "tabOn" : "tabOff"))) { shopTab = i; pick = -1; scroll = Vector2.zero; Sfx.Play("jump", 0.4f); }

            var list = new List<GameState.Item>();
            foreach (var it in gs.Items) if (MetaFor(it.id).tab == shopTab) list.Add(it);
            if (pick < 0 || pick >= list.Count) pick = list.Count > 0 ? 0 : -1;

            float detailW = 270;
            var gridR = new Rect(r.x + 32, top + 54, r.width - 64 - detailW - 18, r.yMax - top - 54 - 40);
            int cols = 3; float gap = 14, cw = (gridR.width - 18 - gap * (cols - 1)) / cols, ch = 168;
            int rows = Mathf.CeilToInt(list.Count / (float)cols);
            scroll = GUI.BeginScrollView(gridR, scroll, new Rect(0, 0, gridR.width - 18, rows * (ch + gap)));
            for (int i = 0; i < list.Count; i++)
            {
                var it = list[i]; var m = MetaFor(it.id);
                var cr = new Rect((i % cols) * (cw + gap), (i / cols) * (ch + gap), cw, ch);
                if (GUI.Toggle(cr, pick == i, GUIContent.none, Ui.Get("card")) && pick != i) { pick = i; Sfx.Play("jump", 0.3f); }
                Ui.Tile(new Rect(cr.x + 10, cr.y + 10, cr.width - 20, 72), Shapes.Hex(m.tile));
                Icons.Draw(new Rect(cr.x + cr.width / 2 - 34, cr.y + 12, 68, 68), Icons.ForItem(it.id), 1f, gs.Rank < it.rank);
                GUI.Label(new Rect(cr.x + 12, cr.y + 88, cr.width - 24, 44), it.name, Ui.Get("h3"));
                var ps = new GUIStyle(Ui.Get("h3")); ps.normal.textColor = Ui.Gold; ps.wordWrap = false;
                GUI.Label(new Rect(cr.x + 12, cr.y + 134, 90, 24), it.price.ToString("N0"), ps);
                StatusChip(gs, it, cr.xMax - 12, cr.y + 136);
            }
            GUI.EndScrollView();

            // detail pane
            var dr = new Rect(r.xMax - 32 - detailW, top + 54, detailW, gridR.height);
            GUI.Box(dr, GUIContent.none, Ui.Get("detail"));
            if (pick >= 0)
            {
                var it = list[pick]; var m = MetaFor(it.id);
                Ui.Tile(new Rect(dr.x + 14, dr.y + 14, dr.width - 28, 110), Shapes.Hex(m.tile));
                Icons.Draw(new Rect(dr.center.x - 52, dr.y + 12, 104, 104), Icons.ForItem(it.id));
                GUI.Label(new Rect(dr.x + 16, dr.y + 136, dr.width - 32, 56), it.name, Ui.Get("h2"));
                GUI.Label(new Rect(dr.x + 16, dr.y + 190, dr.width - 32, 140), it.desc, Ui.Get("small"));
                string st = gs.Status(it);
                var br = new Rect(dr.x + 14, dr.yMax - 74, dr.width - 28, 58);
                GUI.enabled = st == "";
                if (Ui.Button(br, st == "" ? "Buy · " + it.price.ToString("N0") : st))
                {
                    bool bought = gs.Do(Cmd.Buy(it.id));
                    if (bought && gs.lastPlaceTier >= 0) { shop = false; Player.I.StartPlacing(gs.lastPlaceKind, gs.lastPlaceTier, it.price); }
                }
                GUI.enabled = true;
            }
            else GUI.Label(new Rect(dr.x + 16, dr.y + 16, dr.width - 32, 60), "Nothing here yet.", Ui.Get("small"));
        }

        void StatusChip(GameState gs, GameState.Item it, float right, float y)
        {
            string st = gs.Status(it);
            string text; Color bg, fg;
            if (st == "Owned") { text = "Owned"; bg = Shapes.Hex("#E2EFD6"); fg = Ui.LeafDark; }
            else if (st == "") { text = "Buy"; bg = Shapes.Hex("#FDE3C4"); fg = Ui.AmberDark; }
            else if (st == "Save up") { text = "Save up"; bg = Shapes.Hex("#F3E6CC"); fg = Ui.InkSoft; }
            else if (st.StartsWith("Needs 3 emberglass")) { text = "Shards " + gs.Shards + "/3"; bg = Shapes.Hex("#F6DCC8"); fg = Shapes.Hex("#8A3A14"); }
            else { text = st.Replace("Needs ", ""); bg = Shapes.Hex("#E8E2D6"); fg = Shapes.Hex("#5A4A3A"); }
            float w = Ui.ChipWidth(text);
            Ui.Chip(new Rect(right - w, y, w, 22), text, bg, fg);
        }

        // ---------- hotbar ----------
        static readonly string[] SlotKeys = { "1", "2", "3", "4", "5", "6" };

        string ToolIcon(int i, GameState gs, Player p)
        {
            switch (i)
            {
                case Player.TSaw: return "bucksaw";
                case Player.TPike: return "pike";
                case Player.TStrap: return "strap";
                case Player.TSeeds: return Icons.ForSeed((WoodKind)p.SeedSel);
                case Player.TLantern: return "lantern";
                default: return "axe" + Mathf.Clamp(gs.axeTier, 0, 4);
            }
        }

        void Hotbar(float W, float H, GameState gs, Player p)
        {
            int n = Player.ToolCount;
            float sw = 74, gap = 10, total = n * sw + (n - 1) * gap, sx = W / 2 - total / 2, sy = H - 134;
            for (int i = 0; i < n; i++)
            {
                bool own = p.ToolOwned(i), on = p.tool == i;
                var sr = new Rect(sx + i * (sw + gap), sy - (on ? 8 : 0), sw, sw);
                GUI.Box(sr, GUIContent.none, Ui.Get(on ? "slotOn" : "slot"));
                Icons.Draw(new Rect(sr.x + 8, sr.y + 6, sw - 16, sw - 16), ToolIcon(i, gs, p), 1f, !own);
                GUI.Box(new Rect(sr.x - 7, sr.y - 9, 26, 26), SlotKeys[i], Ui.Get("key"));
                if (!own) Icons.Draw(new Rect(sr.xMax - 26, sr.yMax - 30, 22, 22), "lock");
                // the axe's edge (v0.23): green when sharp, amber, then red as it dulls. R sharpens it at a grindstone.
                if (i == Player.TAxe && !gs.NeverDulls)
                {
                    float e = gs.Edge;
                    var ec = e > 0.6f ? new Color(0.42f, 0.69f, 0.33f) : e > 0.3f ? new Color(0.95f, 0.69f, 0.25f) : new Color(0.85f, 0.33f, 0.24f);
                    Ui.Bar(new Rect(sr.x + 8, sr.yMax - 10, sw - 16, 6), e, ec);
                }
                if (i == Player.TSeeds)
                {
                    var bc = new GUIContent("×" + gs.seeds[p.SeedSel]); float bw = Mathf.Max(24, Ui.Get("badge").CalcSize(bc).x);
                    GUI.Box(new Rect(sr.xMax - bw + 4, sr.yMax - 24, bw, 20), bc, Ui.Get("badge"));
                }
            }
            // the name of what's in your hand, for a moment after switching
            if (p.toolPopT > 0)
            {
                var col = GUI.color; GUI.color = new Color(1, 1, 1, Mathf.Clamp01(p.toolPopT * 2f));
                var nc = new GUIContent(p.ToolName(p.tool)); var ns = Ui.Get("pillDark").CalcSize(nc);
                GUI.Box(new Rect(W / 2 - ns.x / 2, sy - 56, ns.x, 34), nc, Ui.Get("pillDark"));
                GUI.color = col;
            }
        }

        // ---------- truck dashboard ----------
        static Texture2D needle;
        void Dashboard(float W, float H, Engine e)
        {
            var r = new Rect(W / 2 - 180, H - 160, 360, 112);
            GUI.Box(r, GUIContent.none, Ui.Get("hud"));
            var dial = new Rect(r.x + 12, r.y + 8, 96, 96);
            Icons.Draw(dial, "gauge");
            float k = Mathf.Clamp01(e.Kmh / 60f);
            if (needle == null) needle = Ui.Round(Shapes.Hex("#C0392B"), new Color(0, 0, 0, 0), 0, new Color(0, 0, 0, 0), 0, 2);
            var m0 = GUI.matrix;
            GUIUtility.RotateAroundPivot(135f + 270f * k, dial.center);
            GUI.DrawTexture(new Rect(dial.center.x - 4, dial.center.y - 2.5f, 38, 5), needle);
            GUI.matrix = m0;
            var big = new GUIStyle(Ui.Get("coins")) { fontSize = 40 };
            GUI.Label(new Rect(r.x + 122, r.y + 10, 110, 50), e.Kmh.ToString(), big);
            GUI.Label(new Rect(r.x + 124, r.y + 58, 110, 20), "km/h", Ui.Get("small"));
            GUI.Label(new Rect(r.x + 236, r.y + 14, 110, 20), "GEAR", Ui.Get("label"));
            var gs2 = new GUIStyle(Ui.Get("key")) { fontSize = 26 };
            GUI.Box(new Rect(r.x + 236, r.y + 36, 46, 44), e.GearName, gs2);
            GUI.Label(new Rect(r.x + 292, r.y + 14, 60, 20), "REVS", Ui.Get("label"));
            Ui.Bar(new Rect(r.x + 292, r.y + 44, 52, 12), e.rpm, e.rpm > 0.85f ? Shapes.Hex("#C0392B") : Ui.Amber);
            GUI.Label(new Rect(r.x + 124, r.y + 80, 230, 22), e.running ? (e.title == "Clementine" ? "Clementine is purring" : "Engine running") : e.Cranking ? "Starting up..." : "Engine off", Ui.Get("tiny"));
        }

        // ---------- HUD ----------
        // Sale pops (v0.21): each sale's price rises from low in the middle of the screen, big and gold, with what
        // was sold under it. Prize and dense wood glow; a quick run of sales counts up ("haul x4").
        static GUIStyle popBig, popEdge;
        void Pops(float W, float H, GameState gs)
        {
            if (gs.pops.Count == 0) return;
            if (popBig == null)
            {
                popBig = new GUIStyle(Ui.Get("title")) { alignment = TextAnchor.MiddleCenter, fontSize = 44 };
                popBig.normal.textColor = Shapes.Hex("#FFD66B");
                popEdge = new GUIStyle(popBig); popEdge.normal.textColor = Shapes.Hex("#5A2E10");
            }
            for (int i = 0; i < gs.pops.Count; i++)
            {
                var pp = gs.pops[i];
                float age = 1.8f - pp.t;
                float a = Mathf.Clamp01(pp.t * 2.5f) * Mathf.Clamp01(age * 8f);
                float pop = 1f + 0.35f * Mathf.Clamp01(1f - age * 5f);
                float y = H * 0.66f - age * 46f - (gs.pops.Count - 1 - i) * 10f;
                float x = W / 2 + (i % 2 == 0 ? -1f : 1f) * Mathf.Min(i, 2) * 40f;
                var col = GUI.color; GUI.color = new Color(1, 1, 1, a);
                var m0 = GUI.matrix;
                GUIUtility.ScaleAroundPivot(new Vector2(pop, pop), new Vector2(x, y + 25));
                var r = new Rect(x - 160, y, 320, 50);
                for (int k = 0; k < 6; k++) { float an = k * Mathf.PI / 3f; GUI.Label(new Rect(r.x + Mathf.Cos(an) * 3f, r.y + Mathf.Sin(an) * 3f + 1f, r.width, r.height), pp.text, popEdge); }
                GUI.Label(r, pp.text, popBig);
                GUI.matrix = m0;
                string sub = pp.sub + (pp.run >= 3 ? "  ·  haul x" + pp.run : "");
                var sc = new GUIContent(sub); var ss = Ui.Get(pp.prize ? "pillCream" : "pillDark").CalcSize(sc);
                GUI.Box(new Rect(x - ss.x / 2, y + 50, ss.x, 32), sc, Ui.Get(pp.prize ? "pillCream" : "pillDark"));
                GUI.color = col;
            }
        }

        static GUIStyle shoutFill, shoutEdge;
        void Shout(float W, float H, GameState gs)
        {
            if (shoutFill == null)
            {
                shoutFill = new GUIStyle(Ui.Get("title")) { alignment = TextAnchor.MiddleCenter, fontSize = 78 };
                shoutFill.normal.textColor = Shapes.Hex("#FFE3A3");
                shoutEdge = new GUIStyle(shoutFill); shoutEdge.normal.textColor = Shapes.Hex("#5A2E10");
            }
            float age = 1.3f - gs.shoutT;
            float pop = age < 0.16f ? Mathf.Lerp(0.3f, 1.18f, age / 0.16f) : Mathf.Lerp(1.18f, 1f, Mathf.Clamp01((age - 0.16f) / 0.14f));
            var col = GUI.color; GUI.color = new Color(1, 1, 1, Mathf.Clamp01(gs.shoutT * 2.5f));
            var m0 = GUI.matrix;
            var pivot = new Vector2(W / 2, H * 0.32f);
            GUIUtility.ScaleAroundPivot(new Vector2(pop, pop), pivot);
            GUIUtility.RotateAroundPivot(-5f + Mathf.Sin(age * 10f) * 3f * Mathf.Clamp01(1f - age * 1.5f), pivot);
            var r = new Rect(pivot.x - 400, pivot.y - 60, 800, 120);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                GUI.Label(new Rect(r.x + Mathf.Cos(a) * 4f, r.y + Mathf.Sin(a) * 4f + 2f, r.width, r.height), gs.shout, shoutEdge);
            }
            GUI.Label(new Rect(r.x, r.y + 7f, r.width, r.height), gs.shout, shoutEdge);
            GUI.Label(r, gs.shout, shoutFill);
            GUI.matrix = m0; GUI.color = col;
        }

        // the goals ledger's goal you're working on: the pinned one, or the one you're closest to
        void GoalCard(Rect gr, GameState gs)
        {
            int step; var t = Ledger.Current(gs, out step);
            if (t == null || step < 0) return;
            var s = t.steps[step];
            GUI.Box(gr, GUIContent.none, Ui.Get("hud"));
            if (Ledger.StampT > 0)
            {
                // a warm glow for a moment after a medal
                var col = GUI.color; GUI.color = new Color(1, 1, 1, Mathf.Clamp01(Ledger.StampT) * (0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 9f)));
                GUI.Box(gr, GUIContent.none, Ui.Get("slotOn"));
                GUI.color = col;
            }
            Icons.Draw(new Rect(gr.x + 10, gr.y + 14, 42, 42), t.icon);
            float tx = gr.x + 60, tw = gr.width - 72;
            var ls = new GUIStyle(Ui.Get("label")) { wordWrap = false, clipping = TextClipping.Clip };
            GUI.Label(new Rect(tx, gr.y + 8, tw - 56, 18), (gs.ledgerPin == t.id ? "PINNED · " : "GOAL · ") + t.name.ToUpperInvariant(), ls);
            Ui.Dot(new Vector2(gr.xMax - 44, gr.y + 17), 7, Shapes.Hex(Ledger.MedalHex[step]), Shapes.Hex(Ledger.MedalEdge[step]));
            GUI.Box(new Rect(gr.xMax - 32, gr.y + 6, 24, 24), "L", Ui.Get("key"));
            LedgerView.Fit(new Rect(tx, gr.y + 26, tw, 22), s.text, Ui.Get("small"), Ui.Get("tiny"));
            int have = Ledger.Have(gs, s);
            string num = s.need > 1 ? Mathf.Min(have, s.need).ToString("N0") + " / " + s.need.ToString("N0") : "not yet";
            var ns = new GUIStyle(Ui.Get("tiny")) { alignment = TextAnchor.MiddleRight, wordWrap = false };
            float nw = ns.CalcSize(new GUIContent(num)).x + 8;
            Ui.Bar(new Rect(tx, gr.y + 52, tw - nw, 10), Ledger.Frac(gs, s), Shapes.Hex(Ledger.MedalHex[step]));
            GUI.Label(new Rect(tx + tw - nw, gr.y + 46, nw, 20), num, ns);
        }

        void DrawHud(float W, float H, GameState gs)
        {
            var p = Player.I;
            // coins
            var coinR = new Rect(20, 18, 200, 54);
            GUI.Box(coinR, GUIContent.none, Ui.Get("hud"));
            Icons.Draw(new Rect(coinR.x + 10, coinR.y + 7, 38, 38), "coin");
            GUI.Label(new Rect(coinR.x + 56, coinR.y + 6, 140, 38), gs.coins.ToString("N0"), Ui.Get("coins"));
            // rank
            int rk = gs.Rank;
            bool more = rk + 1 < GameState.RankRep.Length;
            float k = more ? (gs.rep - GameState.RankRep[rk]) / (float)(GameState.RankRep[rk + 1] - GameState.RankRep[rk]) : 1f;
            var rankR = new Rect(20, 80, 300, more ? 84 : 66);
            GUI.Box(rankR, GUIContent.none, Ui.Get("hud"));
            GUI.Label(new Rect(rankR.x + 14, rankR.y + 8, 180, 24), GameState.RankName[rk], Ui.Get("h3"));
            var rs = new GUIStyle(Ui.Get("tiny")) { alignment = TextAnchor.MiddleRight, wordWrap = false };
            GUI.Label(new Rect(rankR.x + 150, rankR.y + 10, 136, 20), more ? gs.rep + " / " + GameState.RankRep[rk + 1] + " rep" : gs.rep + " rep", rs);
            Ui.Bar(new Rect(rankR.x + 14, rankR.y + 38, rankR.width - 28, 12), k, Ui.Leaf);
            if (more)
            {
                // what the next rank opens, so there's always something to aim for
                var ns = new GUIStyle(Ui.Get("tiny")) { wordWrap = false, clipping = TextClipping.Clip };
                GUI.Label(new Rect(rankR.x + 14, rankR.y + 56, rankR.width - 28, 20), "Next: " + GameState.RankName[rk + 1] + ", " + GameState.RankPerk[rk + 1], ns);
            }
            if (Features.On("ledger")) GoalCard(new Rect(20, rankR.yMax + 10, 300, 72), gs);
            Guide.Draw(new Rect(20, rankR.yMax + (Features.On("ledger") ? 92 : 10), 320, 0), gs);

            // clock
            string clock = DayNight.I != null ? DayNight.I.Clock : "";
            var cc = new GUIContent(clock); var csz = Ui.Get("pillDark").CalcSize(cc);
            GUI.Box(new Rect(W - 20 - csz.x, 18, csz.x, 36), cc, Ui.Get("pillDark"));

            // pinned order note
            var o = gs.Current;
            var nr = new Rect(W - 300, 68, 280, 128);
            var m0 = GUI.matrix; GUIUtility.RotateAroundPivot(1.2f, nr.center);
            GUI.Box(nr, GUIContent.none, Ui.Get("note"));
            Ui.Dot(new Vector2(nr.center.x, nr.y + 4), 9, Shapes.Hex("#C0392B"), Shapes.Hex("#7A1F15"));
            if (o != null)
            {
                GUI.Label(new Rect(nr.x + 16, nr.y + 16, nr.width - 32, 18), o.who, Ui.Get("label"));
                GUI.Label(new Rect(nr.x + 16, nr.y + 34, nr.width - 32, 48), o.title, Ui.Get("h3"));
                Ui.Pips(new Rect(nr.x + 16, nr.y + 82, nr.width - 32, 12), gs.orderCount, o.need, Ui.Leaf);
                GUI.Label(new Rect(nr.x + 16, nr.y + 98, nr.width - 32, 22), gs.orderCount + " of " + o.need + " · " + o.desc, Ui.Get("tiny"));
            }
            else
            {
                GUI.Label(new Rect(nr.x + 16, nr.y + 16, nr.width - 32, 18), "ALL DEMO ORDERS DONE", Ui.Get("label"));
                GUI.Label(new Rect(nr.x + 16, nr.y + 36, nr.width - 32, 80), "Thanks for playing! Keep chopping, crafting and filling commissions.", Ui.Get("small"));
            }
            GUI.matrix = m0;

            // commissions note
            var cr = new Rect(W - 300, 210, 280, 30 + gs.commissions.Count * 24 + 10);
            GUI.Box(cr, GUIContent.none, Ui.Get("note"));
            GUI.Label(new Rect(cr.x + 16, cr.y + 12, cr.width - 32, 18), "COMMISSIONS · crafted goods", Ui.Get("label"));
            for (int i = 0; i < gs.commissions.Count; i++)
            {
                var c = gs.commissions[i];
                GUI.Label(new Rect(cr.x + 16, cr.y + 32 + i * 24, cr.width - 90, 22), c.Text, Ui.Get("tiny"));
                var gsS = new GUIStyle(Ui.Get("tiny")) { alignment = TextAnchor.MiddleRight }; gsS.normal.textColor = Ui.Gold; gsS.fontStyle = FontStyle.Bold;
                GUI.Label(new Rect(cr.xMax - 86, cr.y + 32 + i * 24, 70, 22), "+" + c.coins, gsS);
            }

            // delivery note
            var dj = Deliveries.I != null ? Deliveries.I.Current : null;
            if (dj != null)
            {
                var sp = Deliveries.I.SpotFor(dj);
                var dr = new Rect(W - 300, cr.yMax + 12, 280, 96);
                GUI.Box(dr, GUIContent.none, Ui.Get("note"));
                Icons.Draw(new Rect(dr.xMax - 50, dr.y + 8, 40, 40), "crate");
                GUI.Label(new Rect(dr.x + 16, dr.y + 12, dr.width - 70, 18), "DELIVERY · " + dj.who.ToUpperInvariant(), Ui.Get("label"));
                GUI.Label(new Rect(dr.x + 16, dr.y + 30, dr.width - 70, 40), dj.need + " " + dj.what, Ui.Get("tiny"));
                string far = sp != null && p != null ? " · " + Mathf.RoundToInt(Vector3.Distance(p.transform.position, sp.pos)) + " m" : "";
                Ui.Pips(new Rect(dr.x + 16, dr.y + 64, dr.width - 32, 8), Deliveries.I.count, dj.need, Ui.Amber);
                GUI.Label(new Rect(dr.x + 16, dr.y + 74, dr.width - 32, 20), "to " + (sp != null ? sp.name : "?") + far + " · pays " + dj.pay, Ui.Get("tiny"));
            }

            // wind and market banner
            string banner = "";
            if (RoadEvents.I != null && RoadEvents.I.rushT > 0)
            {
                int left = Mathf.CeilToInt(RoadEvents.I.rushT);
                banner = "Market rush: " + Woods.Name(RoadEvents.I.rushKind).ToLowerInvariant() + " pays extra · " + left / 60 + ":" + (left % 60).ToString("00");
            }
            if (Wind.I != null && p != null && Terra.OnRidge(p.transform.position))
            {
                string wd = Wind.I.Gusting ? "Gust from the " + Wind.I.DirName + "!" : Wind.I.warn > 0 ? "Wind rising from the " + Wind.I.DirName + "..." : "Wind: light";
                if (Wind.Sheltered(p.transform.position)) wd += " (sheltered)";
                banner = banner == "" ? wd : wd + "   ·   " + banner;
            }
            if (p != null && p.pep > 0f) banner = (banner == "" ? "" : banner + "   ·   ") + "Apple pep: " + Mathf.CeilToInt(p.pep) + " s";
            if (banner != "")
            {
                var bc = new GUIContent(banner); var bs = Ui.Get("pillCream").CalcSize(bc);
                GUI.Box(new Rect(W / 2 - bs.x / 2, 18, bs.x, 38), bc, Ui.Get("pillCream"));
            }

            // crosshair: a small dot with a soft ring
            float cx = W / 2, cy = H / 2;
            Ui.Dot(new Vector2(cx, cy - 1), 4, Ui.Cream, new Color(0.2f, 0.12f, 0.05f, 0.6f));

            if (p != null && Playing)
            {
                if (!string.IsNullOrEmpty(p.tip)) { var c = new GUIContent(p.tip); var sz = Ui.Get("pillDark").CalcSize(c); GUI.Box(new Rect(cx - sz.x / 2, cy + 28, sz.x, 34), c, Ui.Get("pillDark")); }
                if (!string.IsNullOrEmpty(p.info)) { var c = new GUIContent(p.info); var sz = Ui.Get("pillCream").CalcSize(c); GUI.Box(new Rect(cx - sz.x / 2, cy + 70, sz.x, 36), c, Ui.Get("pillCream")); }
            }

            // toast
            if (gs.toastT > 0)
            {
                var col = GUI.color; GUI.color = new Color(1, 1, 1, Mathf.Clamp01(gs.toastT * 3f));
                float rise = (1.8f - Mathf.Min(1.8f, gs.toastT)) * 6f;
                Ui.ShadowLabel(new Rect(0, H * 0.2f - rise, W, 50), gs.toast, Ui.Get("toast"), new Color(0.45f, 0.24f, 0.08f, 0.9f));
                GUI.color = col;
            }

            // shout: a big word that pops in, wobbles and fades ("Timber!")
            if (gs.shoutT > 0 && !string.IsNullOrEmpty(gs.shout)) Shout(W, H, gs);
            Areas.Draw(W, H);
            Pops(W, H, gs);

            // hotbar: the toolbelt, numbered 1 to 6; while driving a truck, its dashboard instead
            if (p != null && p.driving != null && p.driving.engine != null) Dashboard(W, H, p.driving.engine);
            else if (p != null) Hotbar(W, H, gs, p);

            // key hints
            string[,] keys = p != null && p.driving != null && p.driving.engine != null
                ? new string[,] { { "W S", "Drive" }, { "A D", "Steer" }, { "Space", "Brake" }, { "Click", "Horn" }, { "G", "Strap" }, { "T", "Tip" }, { "E", "Hop out" } }
                : Features.On("map") ? new string[,] { { "1-6", "Tools" }, { "E", "Use" }, { "F", "Pull cart" }, { "G", "Strap" }, { "T", "Tip load" }, { "M", "Map" }, { "Esc", "Pause" } }
                : new string[,] { { "1-6", "Tools" }, { "E", "Use" }, { "F", "Pull cart" }, { "G", "Strap" }, { "T", "Tip load" }, { "Esc", "Pause" } };
            float kwTotal = 0; for (int i = 0; i < keys.GetLength(0); i++) kwTotal += Ui.KeyWidth(keys[i, 0], keys[i, 1]);
            float kx = W / 2 - kwTotal / 2;
            for (int i = 0; i < keys.GetLength(0); i++) kx += Ui.Key(kx, H - 40, keys[i, 0], keys[i, 1]);
        }
    }
}
