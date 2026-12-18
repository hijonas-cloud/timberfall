using UnityEngine;

namespace Timberfall
{
    // The apprentice: a blocky fox. Mouse wheel zooms from first person out to third person
    // (like Roblox). Space jumps, C crouches. Click to chop where you aim; click and hold to grab.
    public class Player : MonoBehaviour
    {
        public static Player I;
        public Camera cam;
        CharacterController cc;
        Transform camT, fox, foxHead, tail, fpArm;
        Transform[] legs = new Transform[2], arms = new Transform[2];

        float yaw = 170f, pitch = 8f, zoom = 6f, zoomT = 6f, vy, bob, swing = -1f, pressT;
        bool crouch, pressing, pressGrabbed;
        WoodPiece held;
        Vector3 grabLocal, head;
        Conveyor belt, beltPrev;
        public Vehicle pulling, driving;

        // machine placement
        public bool placing;
        Machine.Kind placeKind; int placeTier, placePrice; float placeYaw;
        public int PlacePrice { get { return placing ? placePrice : 0; } }
        GameObject ghost; Vector3 ghostPos; bool ghostOK;

        // zip-line ride
        ZipLine zip; float zipT;
        public bool Zipping { get { return zip != null; } }

        float stepDist, lastLook;
        // hot scree (v0.18): what the controller's feet touched in the last move
        bool footScree, footSolid, footFirm, sliding;
        bool footIce; Vector3 iceN = Vector3.up, iceSlide;   // the Ice Run's chute (v0.21): you slide down it
        Vector3 screeN = Vector3.up, slide;
        float screeT = 9f;
        const float ScreeY = 0.69f;   // ground steeper than about 46 degrees on Cinderpeak is loose scree
        float Reach { get { return tool == TPike ? 9.6f : 4.8f; } }

        // ---------- the toolbelt: number keys 1 to 6 pick what's in your hand ----------
        public const int TAxe = 0, TSaw = 1, TPike = 2, TStrap = 3, TSeeds = 4, TLantern = 5, ToolCount = 6;
        public int tool;
        public float toolPopT;   // how long the hotbar keeps showing the tool's name after you switch
        public float pep;        // apple pep (v0.21): seconds of faster running left
        public Vector3 iceVel;   // your slide on the frozen lake (v0.21)
        readonly Transform[] tpTool = new Transform[ToolCount], fpTool = new Transform[ToolCount];
        int builtAxeTier = -1; bool builtHickory;
        static readonly Btn[] ToolKeys = { Btn.N1, Btn.N2, Btn.N3, Btn.N4, Btn.N5, Btn.N6 };

        public bool ToolOwned(int i)
        {
            if (gs == null) return i == TAxe || i == TSeeds;
            switch (i)
            {
                case TSaw: return gs.Has("bucksaw");
                case TPike: return gs.Has("pike");
                case TStrap: return gs.strapTool;
                case TLantern: return gs.Has("lantern");
                default: return true;
            }
        }

        public string ToolName(int i)
        {
            switch (i)
            {
                case TSaw: return "Bucksaw";
                case TPike: return "Pike pole";
                case TStrap: return "Strap tool";
                case TSeeds: return Woods.Name((WoodKind)SeedSel) + " seeds × " + (gs != null ? gs.seeds[SeedSel] : 0);
                case TLantern: return "Hooded lantern";
                default: return gs != null ? GameState.AxeNames[gs.axeTier] : "Axe";
            }
        }

        string ToolShop(int i)
        {
            switch (i)
            {
                case TSaw: return "a bucksaw (" + gs.Price("bucksaw") + ")";
                case TPike: return "a pike pole (" + gs.Price("pike") + ")";
                case TStrap: return "a strap tool (" + gs.Price("strap") + ")";
                case TLantern: return "a hooded lantern (" + gs.Price("lantern") + ", Rank 2)";
                default: return "";
            }
        }

        public void SelectTool(int i)
        {
            if (i < 0 || i >= ToolCount) return;
            if (!ToolOwned(i)) { var shop = ToolShop(i); gs.Toast("No " + shop.Split('(')[0].Trim().Substring(2) + " yet. Fennick sells " + shop); Sfx.Play("clunk", 0.4f); return; }
            if (i == TSeeds && tool == TSeeds) CycleSeed();
            if (i != tool) { tool = i; swing = -1f; Sfx.Play("tick", 0.7f); }
            toolPopT = 2f;
        }

        public bool LanternHeld { get { return tool == TLantern && driving == null; } }
        float SwingLen { get { return gs.Has("hickory") ? 0.42f : 0.55f; } }   // v0.22: a slower, heavier swing
        Transform hat, hatBrim, bandana;
        MeshRenderer shirtR;

        public string tip = "", info = "";
        // sharpening (v0.23): R at a grindstone, or anywhere with a pocket whetstone
        public float sharpenT, sharpenLen;
        float sharpenTick;
        Grindstone sharpenAt;
        // hauling weight (v0.23): what the cart you pull weighs, checked a few times a second
        float cargoMass, cargoCheckT;
        public float Yaw { get { return yaw; } }
        public void SetPose(Vector3 p, float y) { Teleport(p); yaw = y; }
        public bool FirstPerson { get { return zoom < 0.6f; } }
        public bool Crouching { get { return crouch; } }
        public WoodPiece Held { get { return held; } }
        const int IgnoreLayer = 2;
        static int Mask { get { return ~(1 << IgnoreLayer); } }
        GameState gs { get { return GameState.I; } }

        public static Player Create(Vector3 pos, float yaw)
        {
            var g = new GameObject("Player");
            g.layer = IgnoreLayer;
            g.transform.position = pos;
            var p = g.AddComponent<Player>();
            p.yaw = yaw;
            p.cc = g.AddComponent<CharacterController>();
            p.cc.height = 1.8f; p.cc.radius = 0.35f; p.cc.center = new Vector3(0, 0.9f, 0); p.cc.stepOffset = 0.45f; p.cc.slopeLimit = 50f;
            var cg = new GameObject("Main Camera");
            cg.tag = "MainCamera";
            p.camT = cg.transform;
            p.cam = cg.AddComponent<Camera>();
            p.cam.fieldOfView = 70f; p.cam.nearClipPlane = 0.05f; p.cam.farClipPlane = 400f;
            p.cam.clearFlags = CameraClearFlags.SolidColor;
            p.cam.backgroundColor = Shapes.Hex("#F4D6A6");
            cg.AddComponent<AudioListener>();
            p.BuildFox();
            p.BuildFirstPersonArm();
            p.BuildTools();
            return p;
        }

        void Awake() { I = this; }
        void Start() { RefreshOutfit(); }

        void BuildFox()
        {
            fox = new GameObject("Fox").transform; fox.SetParent(transform, false);
            var fur = Shapes.Mat("#D9772B"); var cream = Shapes.Mat("#F6E7CF"); var shirt = Shapes.Mat("#B5503A"); var dark = Shapes.Mat("#2A1F18");
            shirtR = Shapes.Box(fox, new Vector3(0.8f, 0.9f, 0.55f), shirt, new Vector3(0, 1f, 0)).GetComponent<MeshRenderer>();
            Shapes.Box(fox, new Vector3(0.5f, 0.55f, 0.08f), cream, new Vector3(0, 0.98f, 0.29f));
            foxHead = new GameObject("Head").transform; foxHead.SetParent(fox, false); foxHead.localPosition = new Vector3(0, 1.72f, 0);
            Shapes.Box(foxHead, new Vector3(0.7f, 0.6f, 0.6f), fur, Vector3.zero);
            Shapes.Box(foxHead, new Vector3(0.3f, 0.22f, 0.3f), cream, new Vector3(0, -0.1f, 0.42f));
            Shapes.Box(foxHead, new Vector3(0.1f, 0.08f, 0.06f), dark, new Vector3(0, -0.02f, 0.58f));
            Shapes.Box(foxHead, new Vector3(0.18f, 0.3f, 0.1f), shirt, new Vector3(-0.22f, 0.42f, 0));
            Shapes.Box(foxHead, new Vector3(0.18f, 0.3f, 0.1f), shirt, new Vector3(0.22f, 0.42f, 0));
            Shapes.Box(foxHead, new Vector3(0.08f, 0.08f, 0.04f), dark, new Vector3(-0.17f, 0.08f, 0.31f));
            Shapes.Box(foxHead, new Vector3(0.08f, 0.08f, 0.04f), dark, new Vector3(0.17f, 0.08f, 0.31f));
            for (int i = 0; i < 2; i++)
            {
                legs[i] = new GameObject("Leg").transform; legs[i].SetParent(fox, false); legs[i].localPosition = new Vector3(i == 0 ? -0.2f : 0.2f, 0.55f, 0);
                Shapes.Box(legs[i], new Vector3(0.24f, 0.55f, 0.26f), Shapes.Mat("#5A3A24"), new Vector3(0, -0.27f, 0));
                arms[i] = new GameObject("Arm").transform; arms[i].SetParent(fox, false); arms[i].localPosition = new Vector3(i == 0 ? -0.52f : 0.52f, 1.38f, 0);
                Shapes.Box(arms[i], new Vector3(0.2f, 0.62f, 0.22f), shirt, new Vector3(0, -0.28f, 0));
                Shapes.Box(arms[i], new Vector3(0.2f, 0.16f, 0.22f), fur, new Vector3(0, -0.64f, 0));
            }
            tail = Shapes.Box(fox, new Vector3(0.3f, 0.3f, 0.9f), fur, new Vector3(0, 0.85f, -0.6f)).transform;
            Compat.SetLayerRecursive(fox.gameObject, IgnoreLayer);
        }

        void BuildFirstPersonArm()
        {
            fpArm = new GameObject("FP arm").transform; fpArm.SetParent(camT, false); fpArm.localPosition = new Vector3(0.42f, -0.42f, 0.75f);
            Shapes.Box(fpArm, new Vector3(0.2f, 0.2f, 0.6f), Shapes.Mat("#B5503A"), new Vector3(0.05f, -0.05f, -0.25f));
            Shapes.Box(fpArm, new Vector3(0.16f, 0.16f, 0.45f), Shapes.Mat("#D9772B"), new Vector3(0, 0, 0.1f));
            Shapes.Box(fpArm, new Vector3(0.18f, 0.18f, 0.18f), Shapes.Mat("#D9772B"), new Vector3(0, 0, 0.34f));
            Compat.SetLayerRecursive(fpArm.gameObject, IgnoreLayer);
        }

        // One model per tool, in the fox's right hand (third person) and in the first-person hand.
        // Models are built along +Y from the hand, with the "front" of the tool facing +Z.
        void BuildTools()
        {
            builtAxeTier = gs != null ? gs.axeTier : 0;
            builtHickory = gs != null && gs.Has("hickory");
            var tpRot = Quaternion.AngleAxis(180f, new Vector3(0, 1, 1).normalized);   // +Y forward, +Z up, in the arm's frame
            for (int i = 0; i < ToolCount; i++)
            {
                if (tpTool[i] != null) Destroy(tpTool[i].gameObject);
                if (fpTool[i] != null) Destroy(fpTool[i].gameObject);
                var tp = new GameObject("Tool " + i).transform; tp.SetParent(arms[1], false);
                tp.localPosition = new Vector3(0, -0.66f, 0.05f); tp.localRotation = tpRot;
                ToolModel(tp, i);
                var fp = new GameObject("FP tool " + i).transform; fp.SetParent(fpArm, false);
                fp.localPosition = new Vector3(0, 0, 0.34f);
                ToolModel(fp, i);
                tpTool[i] = tp; fpTool[i] = fp;
            }
            Compat.SetLayerRecursive(fox.gameObject, IgnoreLayer);
            Compat.SetLayerRecursive(fpArm.gameObject, IgnoreLayer);
        }

        void ToolModel(Transform t, int i)
        {
            var grey = Shapes.Mat("#6D7177", 0.5f, 0.45f);
            switch (i)
            {
                case TSaw:
                {
                    var w = Shapes.Mat("#B07A45");
                    Shapes.Box(t, new Vector3(0.05f, 0.55f, 0.05f), w, new Vector3(0, 0.2f, 0));
                    Shapes.Box(t, new Vector3(0.05f, 0.55f, 0.05f), w, new Vector3(0, 0.2f, 0.52f));
                    Shapes.Box(t, new Vector3(0.04f, 0.04f, 0.52f), w, new Vector3(0, 0.22f, 0.26f));
                    Shapes.Box(t, new Vector3(0.012f, 0.07f, 0.6f), Shapes.Mat("#B8BFC6", 0.5f, 0.6f), new Vector3(0, -0.04f, 0.26f));
                    Shapes.Box(t, new Vector3(0.02f, 0.02f, 0.5f), Shapes.Mat("#E8D3A8"), new Vector3(0, 0.46f, 0.26f));
                    break;
                }
                case TPike:
                    Shapes.Box(t, new Vector3(0.045f, 1.7f, 0.045f), Shapes.Mat("#CFA46C"), new Vector3(0, 0.55f, 0));
                    Shapes.Box(t, new Vector3(0.06f, 0.1f, 0.06f), grey, new Vector3(0, 1.42f, 0));
                    Shapes.Box(t, new Vector3(0.035f, 0.2f, 0.035f), Shapes.Mat("#9AA1A8", 0.5f, 0.5f), new Vector3(0, 1.56f, 0));
                    Shapes.Box(t, new Vector3(0.03f, 0.03f, 0.14f), grey, new Vector3(0, 1.4f, 0.08f));
                    Shapes.Box(t, new Vector3(0.03f, 0.1f, 0.03f), grey, new Vector3(0, 1.36f, 0.15f));
                    break;
                case TStrap:
                    Shapes.Box(t, new Vector3(0.14f, 0.1f, 0.22f), Shapes.Mat("#E8A838"), new Vector3(0, 0.08f, 0.04f));
                    Shapes.Box(t, new Vector3(0.03f, 0.03f, 0.2f), grey, new Vector3(0.06f, 0.15f, 0.1f));
                    Shapes.Box(t, new Vector3(0.18f, 0.04f, 0.18f), Shapes.Mat("#C9772F"), new Vector3(0, 0.16f, 0.2f));
                    Shapes.Box(t, new Vector3(0.14f, 0.12f, 0.04f), Shapes.Mat("#C9772F"), new Vector3(0, 0.08f, 0.3f));
                    break;
                case TSeeds:
                    Shapes.Box(t, new Vector3(0.17f, 0.17f, 0.15f), Shapes.Mat("#A9754A"), new Vector3(0, 0.1f, 0.04f));
                    Shapes.Box(t, new Vector3(0.1f, 0.05f, 0.09f), Shapes.Mat("#7A4E2D"), new Vector3(0, 0.2f, 0.04f));
                    Shapes.Box(t, new Vector3(0.025f, 0.1f, 0.025f), Shapes.Mat("#5E9E45"), new Vector3(0, 0.27f, 0.04f));
                    Shapes.Box(t, new Vector3(0.09f, 0.02f, 0.05f), Shapes.Mat("#7FBF5A"), new Vector3(0.03f, 0.32f, 0.04f), new Vector3(0, 0, 20), false);
                    break;
                case TLantern:
                    Shapes.Box(t, new Vector3(0.02f, 0.12f, 0.02f), Shapes.Mat("#3E3E44"), new Vector3(0, 0.02f, 0.06f));
                    Shapes.Box(t, new Vector3(0.16f, 0.2f, 0.16f), Shapes.Glow("#F7C66B", 2f), new Vector3(0, -0.14f, 0.06f));
                    Shapes.Box(t, new Vector3(0.21f, 0.05f, 0.21f), Shapes.Mat("#3E3E44", 0.5f, 0.3f), new Vector3(0, -0.02f, 0.06f));
                    Shapes.Box(t, new Vector3(0.19f, 0.03f, 0.19f), Shapes.Mat("#3E3E44", 0.5f, 0.3f), new Vector3(0, -0.25f, 0.06f));
                    break;
                default:
                {
                    int tier = gs != null ? gs.axeTier : 0;
                    string head = tier == 0 ? "#8C8F93" : tier == 1 ? "#6D7177" : tier == 2 ? "#AAB3BC" : tier == 3 ? "#4E6675" : "#2B2230";
                    Shapes.Box(t, new Vector3(0.05f, 0.85f, 0.05f), Shapes.Mat(gs != null && gs.Has("hickory") ? "#7A4E2D" : "#A9754A"), new Vector3(0, 0.25f, 0));
                    Shapes.Box(t, new Vector3(0.06f, 0.18f, 0.26f), Shapes.Mat(head, 0.5f, 0.5f), new Vector3(0, 0.6f, 0.1f));
                    if (tier > 0 && tier < 4) Shapes.Box(t, new Vector3(0.064f, 0.2f, 0.04f), Shapes.Mat(tier == 2 ? "#F4F8FA" : tier == 3 ? "#D9F0FA" : "#D3D8DD", 0.6f, 0.7f), new Vector3(0, 0.6f, 0.23f));
                    if (tier >= 4) Shapes.Box(t, new Vector3(0.064f, 0.22f, 0.045f), Shapes.Glow("#FF9A3C", 1.6f), new Vector3(0, 0.6f, 0.235f));
                    if (tier >= 3) Shapes.Box(t, new Vector3(0.07f, 0.05f, 0.1f), Shapes.Mat(tier == 4 ? "#E0702A" : "#C9A24A", 0.5f, 0.5f), new Vector3(0, 0.5f, 0.02f));
                    break;
                }
            }
        }

        Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        float FlatDist(Vector3 a, Vector3 b) { return Vector3.Distance(Flat(a), Flat(b)); }

        // ---------- game feel: screen shake and a tiny hit-stop (the "Timber! effects" switch) ----------
        float shakeAmt, hitStopT;
        public static void Shake(float amount) { if (I != null && Features.On("juice")) I.shakeAmt = Mathf.Min(1f, Mathf.Max(I.shakeAmt, amount)); }
        public static void HitStop(float secs) { if (I == null || !Features.On("juice")) return; I.hitStopT = Mathf.Clamp(secs, 0f, 0.12f); Time.timeScale = 0.05f; }
        public static bool Stopping { get { return I != null && I.hitStopT > 0; } }
        void OnDisable() { Time.timeScale = 1f; }

        void Update()
        {
            if (hitStopT > 0) { hitStopT -= Time.unscaledDeltaTime; if (hitStopT <= 0) Time.timeScale = 1f; }
            if (gs == null) return;
            float dt = Time.deltaTime;
            if (!Hud.Playing)
            {
                tip = info = "";
                // let go of the pedals while a menu or the map is open, so the truck doesn't drive off on its own
                if (driving != null) { driving.throttle = 0; driving.steer = 0; driving.brake = false; }
                return;
            }

            var look = GameInput.Look;
            float sens = 2f * Settings.Sensitivity;
            yaw += look.x * sens;
            pitch = Mathf.Clamp(pitch - look.y * sens * (Settings.InvertY ? -1f : 1f), -70f, 75f);
            cam.fieldOfView = Settings.Fov;
            float s = GameInput.Scroll;
            if (s != 0) zoomT = Mathf.Clamp(zoomT - s * (zoomT < 2f ? 0.7f : 1.4f), 0f, 14f);

            if (GameInput.Down(Btn.Space)) Jump();
            if ((GameInput.Down(Btn.C) || GameInput.Down(Btn.Ctrl)) && driving == null) crouch = !crouch;
            if (GameInput.Down(Btn.E)) Use();
            if (GameInput.Down(Btn.F)) TogglePull();
            if (GameInput.Down(Btn.G)) Strap();
            if (GameInput.Down(Btn.T)) Tip();
            if (GameInput.Down(Btn.R) && placing) placeYaw += 90f;
            else if (GameInput.Down(Btn.R) && driving == null && zip == null) Sharpen();
            if (GameInput.Down(Btn.Q) && driving == null && !placing) PlantSeed();
            if (GameInput.Down(Btn.Z)) CycleSeed();
            if (driving == null && zip == null)
                for (int i = 0; i < ToolCount; i++) if (GameInput.Down(ToolKeys[i])) SelectTool(i);
            if (toolPopT > 0) toolPopT -= dt;
            // the old demo shortcut, now off unless you switch it on (Esc > Extras > Test shortcuts)
            // (Shift+P gives 100 rep instead, so new areas can be tried without the long climb through the ranks)
            if (GameInput.Down(Btn.P) && Features.On("shortcuts"))
            {
                if (GameInput.Held(Btn.Shift)) { gs.rep += 100; gs.Toast("Test shortcut: +100 rep (" + GameState.RankName[gs.Rank] + ")"); Sfx.Play("bell"); }
                else { gs.coins += 1000; gs.Toast("Test shortcut: +1,000 coins"); Sfx.Play("coin"); }
            }

            if (zip != null) { RideZip(dt); Prompts(); return; }

            if (look.sqrMagnitude > 0.0004f) lastLook = Time.time;
            if (driving != null)
            {
                driving.throttle = (GameInput.Held(Btn.W) || GameInput.Held(Btn.Up) ? 1 : 0) - (GameInput.Held(Btn.S) || GameInput.Held(Btn.Down) ? 1 : 0);
                driving.steer = (GameInput.Held(Btn.D) || GameInput.Held(Btn.Right) ? 1 : 0) - (GameInput.Held(Btn.A) || GameInput.Held(Btn.Left) ? 1 : 0);
                driving.brake = GameInput.Held(Btn.Space);
                if (driving.engine != null && GameInput.MouseDown(0)) driving.engine.Honk();
            }
            else Move(dt);

            if (placing) UpdatePlacing();
            else Mouse(dt);

            if (sharpenT > 0) SharpenTick(dt);
            if (swing >= 0)
            {
                swing += dt;
                float hitAt = SwingLen * 0.45f;
                if (swing > hitAt && swing - dt <= hitAt) Hit();
                if (swing >= SwingLen) swing = -1f;
            }
            Prompts();
        }

        void Move(float dt)
        {
            var rot = Quaternion.Euler(0, yaw, 0);
            Vector3 f = rot * Vector3.forward, r = rot * Vector3.right;
            float mz = (GameInput.Held(Btn.W) || GameInput.Held(Btn.Up) ? 1 : 0) - (GameInput.Held(Btn.S) || GameInput.Held(Btn.Down) ? 1 : 0);
            float mx = (GameInput.Held(Btn.D) || GameInput.Held(Btn.Right) ? 1 : 0) - (GameInput.Held(Btn.A) || GameInput.Held(Btn.Left) ? 1 : 0);
            float speed = (GameInput.Held(Btn.Shift) ? 9.5f : 5.5f) * (crouch ? 0.5f : 1f) * HaulMult(dt);
            // apple pep (v0.21): an apple from the meadow's trees makes you run about a third faster for a while
            if (pep > 0f) { pep -= dt; speed *= 1.35f; }
            if (Terra.InBog(transform.position) && !PlankMat.Near(transform.position, 2.6f)) speed *= 0.75f;   // sticky mud
            var move = (f * mz + r * mx);
            if (move.sqrMagnitude > 1) move.Normalize();
            move *= speed;
            if (move.sqrMagnitude > 0.01f) bob += dt * (crouch ? 6f : 9f); else bob = Mathf.Lerp(bob, 0, dt * 5f);
            if (cc.isGrounded && vy < 0) vy = -2f;
            vy -= 20f * dt;
            beltPrev = belt; belt = null;
            if (beltPrev != null && cc.isGrounded) move += beltPrev.Dir * beltPrev.speed;
            float h = crouch ? 1.2f : 1.8f;
            if (!Mathf.Approximately(cc.height, h)) { cc.height = h; cc.center = new Vector3(0, h / 2f, 0); }
            // hot scree: Cinderpeak's steep upper cone is loose and hot. You slide straight down it, can't steer
            // uphill and can't jump off it, so the only way up is the basalt stair.
            bool onScree = footScree && !footSolid && !footFirm;
            footScree = footSolid = footFirm = false;
            if (onScree)
            {
                var down = Vector3.ProjectOnPlane(Vector3.down, screeN).normalized;
                var dh = Flat(down); if (dh.sqrMagnitude > 0.0001f) dh.Normalize();
                float up = Vector3.Dot(move, -dh);
                if (up > 0) move += dh * up;
                slide = Vector3.MoveTowards(slide, down * 12f, dt * 45f);
                if (screeT > 0.6f) { Sfx.Play("rasp", 0.7f); if (Volcano.I != null) Volcano.I.ScreeTip(); }
                screeT = 0f;
                if (Random.value < dt * 14f) FX.Dust(transform.position + Vector3.up * 0.2f, 0.45f);
            }
            else
            {
                screeT += dt;
                slide = Vector3.MoveTowards(slide, Vector3.zero, dt * (cc.isGrounded ? 30f : 4f));
            }
            sliding = screeT < 0.25f;
            // the Ice Run (v0.21): on its glassy floor you slide downhill, faster and faster, steering a little
            bool onRun = footIce;
            footIce = false;
            if (onRun)
            {
                var down = Vector3.ProjectOnPlane(Vector3.down, iceN).normalized;
                iceSlide = Vector3.MoveTowards(iceSlide, down * 17f, dt * 9f);
                move *= 0.35f;
            }
            else iceSlide = Vector3.MoveTowards(iceSlide, Vector3.zero, dt * (cc.isGrounded ? 7f : 1.5f));
            // the frozen lake (v0.21): your feet keep going where they were going, and turning takes a while
            if (Terra.OnIce(transform.position) && cc.isGrounded) { iceVel = Vector3.Lerp(iceVel, move, dt * 1.1f); move = iceVel; }
            else iceVel = move;
            move += iceSlide;
            bool wasGrounded = cc.isGrounded;
            float fallSpeed = vy;
            cc.Move((move + slide + Vector3.up * vy) * dt);
            if (cc.isGrounded && !wasGrounded && fallSpeed < -6f) Sfx.Play("thud", 0.6f);
            if (cc.isGrounded && move.sqrMagnitude > 0.5f)
            {
                stepDist += move.magnitude * dt;
                bool run = GameInput.Held(Btn.Shift);
                if (stepDist > (run ? 1.9f : 1.5f)) { stepDist = 0; Sfx.Step(run); }
            }
            if (gs.Rank < 1 && transform.position.x < Terra.GATE + 1f)
            {
                Teleport(new Vector3(Terra.GATE + 1f, transform.position.y, transform.position.z));
                if (gs.toastT <= 0) gs.Toast("The ridge opens at Rank 1");
            }
            if (!Terra.CinderOpen && transform.position.x > Terra.PASS - 1f)
            {
                Teleport(new Vector3(Terra.PASS - 1f, transform.position.y, transform.position.z));
                if (gs.toastT <= 0) gs.Toast("Cinder Pass opens at Rank 3 (Woodwright)");
            }
            // the lava: Ashby hauls you out at the camp
            if (Volcano.I != null && Volcano.InLava(transform.position, 0.5f)) { slide = Vector3.zero; Volcano.I.Burned(this); return; }
            // the north (v0.21): the Puffcap gap opens at Rank 1, the Frostpine line at Rank 3
            if (!Terra.PuffOpen && transform.position.z > Terra.PUFFZ - 1f && transform.position.x < Terra.EastX)
            {
                Teleport(new Vector3(transform.position.x, transform.position.y, Terra.PUFFZ - 1f));
                if (gs.toastT <= 0) gs.Toast("Puffcap Woods opens at Rank 1 (Journeyman)");
            }
            if (!Terra.FrostOpen && transform.position.z > Terra.FROSTZ - 1f && transform.position.x < Terra.EastX)
            {
                Teleport(new Vector3(transform.position.x, transform.position.y, Terra.FROSTZ - 1f));
                if (gs.toastT <= 0) gs.Toast("Frostpine Heights opens at Rank 3 (Woodwright)");
            }
            if (!GateArm.BogOpen && transform.position.z < Terra.BOGZ + 1f && transform.position.x < Terra.PASS)
            {
                Teleport(new Vector3(transform.position.x, transform.position.y, Terra.BOGZ + 1f));
                if (gs.toastT <= 0) gs.Toast(gs.Rank < 2 ? "Mirelight Bog opens to Lantern-bearers (Rank 2)" : "You'll need a hooded lantern from Fennick's");
            }
            if (transform.position.y < -20f) Teleport(Terra.At(-6, -12) + Vector3.up);
        }

        void Teleport(Vector3 p) { cc.enabled = false; transform.position = p; cc.enabled = true; }

        // For the dev tools (Pause > Dev): let go of whatever you hold or pull, then jump there.
        public void TeleportTo(Vector3 p)
        {
            if (driving != null) return;
            Drop();
            if (pulling != null) { pulling.puller = null; pulling = null; }
            zip = null; vy = 0; iceVel = Vector3.zero; slide = Vector3.zero; iceSlide = Vector3.zero;
            Teleport(p);
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.point.y < transform.position.y + 0.5f)
            {
                // what's under your feet: loose scree is only Cinderpeak's own steep ground (the cone and its crater,
                // not the basin's walls or the pass, which are just too steep to walk up, like the valley's)
                bool cone = Terra.East != null && hit.collider == Terra.East && Terra.VolcanoR(hit.point.x, hit.point.z) < Terra.R_FOOT;
                if (cone) { if (hit.normal.y < ScreeY) { footScree = true; screeN = hit.normal; } else footFirm = true; }
                else if (hit.normal.y > 0.6f) footSolid = true;
            }
            if (hit.normal.y > 0.5f)
            {
                var c = hit.collider.GetComponent<Conveyor>();
                if (c != null) belt = c;
                // a bounce cap (v0.21): boing!
                var bt = hit.collider.GetComponent<BounceTop>();
                if (bt != null && bt.owner != null && vy <= 0.5f) { vy = bt.owner.power; bt.owner.Launch(this); }
                var ice = hit.collider.GetComponent<IceFloor>();
                if (ice != null && !ice.flat) { footIce = true; iceN = hit.normal; }
            }
            var r = hit.rigidbody;
            if (r != null && !r.isKinematic && r.mass < 60f && hit.moveDirection.y > -0.3f)
                r.AddForceAtPosition(hit.moveDirection * 2f, hit.point, ForceMode.Impulse);
        }

        void Jump()
        {
            if (driving != null || !cc.isGrounded || sliding) return;
            vy = crouch ? 5.5f : 7f;
            Sfx.Play("jump");
        }

        // ---------- aiming, chopping, grabbing ----------
        bool Aim(out RaycastHit hit)
        {
            var ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
            if (Physics.Raycast(ray, out hit, zoom + Reach + 1.2f, Mask, QueryTriggerInteraction.Ignore))
                return Vector3.Distance(hit.point, head) < Reach;
            return false;
        }

        WoodPiece PieceAt(RaycastHit h)
        {
            var r = h.collider.attachedRigidbody;
            if (r == null) return null;
            var p = r.GetComponent<WoodPiece>();
            return p != null && !p.busy ? p : null;
        }

        WoodSegment CuttableAt(RaycastHit h)
        {
            var s = h.collider.GetComponent<WoodSegment>();
            if (s == null) return null;
            var t = s.GetComponentInParent<TreeRoot>();
            if (t != null && !t.Grown) return null;
            return s;
        }

        void Mouse(float dt)
        {
            RaycastHit h;
            if (GameInput.MouseDown(1) && held == null) TryGrab();
            if (GameInput.MouseUp(1) && held != null) Drop();
            if (GameInput.MouseDown(0) && driving == null)
            {
                if (held != null) { Drop(); return; }
                switch (tool)
                {
                    case TPike: TryGrab(); if (held != null) gs.Toast("Hooked! Click again to let go"); return;   // the pike hooks on a click
                    case TStrap: if (NearVehicle() != null) Strap(); else gs.Toast("Stand by a cart or wagon to strap its load"); return;
                    case TSeeds: PlantSeed(); return;
                    case TLantern: gs.Toast(DayNight.I != null && DayNight.I.Night ? "You hold the lantern up high" : "The lantern shines brightest at night"); return;
                }
                if (Aim(out h) && PieceAt(h) != null) { pressing = true; pressT = 0; pressGrabbed = false; }
                else Chop();
            }
            if (pressing && GameInput.MouseHeld(0))
            {
                pressT += dt;
                if (pressT > 0.22f && !pressGrabbed) { TryGrab(); pressGrabbed = true; if (held != null) gs.Toast("Got it! Let go to drop"); }
            }
            if (pressing && GameInput.MouseUp(0))
            {
                pressing = false;
                if (pressGrabbed) { if (held != null) Drop(); }
                else Chop();
            }
        }

        // ---------- weight (v0.23) ----------
        // 0 for a light log, 1 for the biggest trunks. Dragging a heavy one slows you right down.
        public static float Heaviness(float mass) { return Mathf.InverseLerp(15f, 160f, mass); }
        public static string WeightWord(float mass)
        {
            float k = Heaviness(mass);
            return k < 0.12f ? "light" : k < 0.4f ? "hefty" : k < 0.75f ? "heavy" : "very heavy";
        }

        // How much your load slows you: a held log by its weight, a pulled cart by what's on it.
        // The hauling harness halves the slowdown.
        float HaulMult(float dt)
        {
            float slow = 0f;
            if (held != null && held.rb != null) slow = 0.6f * Heaviness(held.rb.mass);
            if (pulling != null)
            {
                cargoCheckT -= dt;
                if (cargoCheckT <= 0f)
                {
                    cargoCheckT = 0.4f; cargoMass = 0f;
                    foreach (var c in pulling.Cargo()) if (c != null && c.rb != null) cargoMass += c.rb.mass;
                }
                slow = 0.12f + 0.5f * Mathf.InverseLerp(0f, 400f, cargoMass);
            }
            if (gs != null && gs.Has("harness")) slow *= 0.5f;
            return 1f - slow;
        }

        // ---------- sharpening (v0.23) ----------
        void Sharpen()
        {
            if (sharpenT > 0 || held != null || placing) return;
            if (gs.NeverDulls) { gs.Toast("The Emberglass edge never dulls"); return; }
            var g = Grindstone.Near(transform.position, 2.6f);
            if (g == null && !gs.Has("whetstone"))
            {
                gs.Toast("Sharpen at a grindstone (Fennick's yard or your plot), or buy a pocket whetstone");
                return;
            }
            if (gs.dull < 0.02f) { gs.Toast("Your axe is already sharp"); return; }
            if (tool != TAxe) SelectTool(TAxe);
            swing = -1f;
            sharpenAt = g;
            sharpenLen = sharpenT = g != null ? 1.2f : 2.6f;
            sharpenTick = 0f;
            gs.Toast(g != null ? "Sharpening on the grindstone..." : "Working the whetstone along the edge...");
        }

        void SharpenTick(float dt)
        {
            sharpenT -= dt;
            sharpenTick -= dt;
            if (sharpenAt != null) sharpenAt.Spin();
            if (sharpenTick <= 0f)
            {
                sharpenTick = 0.3f;
                Sfx.Play("rasp", 0.55f);
                var at = sharpenAt != null ? sharpenAt.transform.position + Vector3.up * 0.9f : transform.position + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 0.6f + Vector3.up * 1.1f;
                FX.Sparkle(at);
            }
            if (sharpenT <= 0f)
            {
                sharpenT = 0f;
                gs.dull = 0f;
                sharpenAt = null;
                Sfx.Play("tick", 0.9f);
                gs.Toast("Razor sharp again");
            }
        }

        void Chop()
        {
            if (swing >= 0 || held != null || driving != null || placing || sharpenT > 0) return;
            swing = 0;
        }

        // how hard the tool in hand bites into this wood
        float PowerOn(WoodSegment seg)
        {
            float power = gs.AxePower * (tool == TSaw ? 2.2f : gs.EdgeMult);
            if (seg.kind == WoodKind.Willow && gs.axeTier < 2) power *= 0.15f;
            if (seg.kind == WoodKind.Frost && gs.axeTier < 2) power *= 0.15f;
            if (seg.kind == WoodKind.Ember && gs.axeTier < 3) power *= 0.15f;
            if (seg.kind == WoodKind.Jade && gs.axeTier < 2) power *= 0.15f;
            if (seg.kind == WoodKind.Brink && gs.axeTier < 3) power *= 0.15f;
            return power;
        }

        void Hit()
        {
            RaycastHit h;
            if (!Aim(out h)) return;
            var seg = CuttableAt(h);
            if (seg == null) return;
            var tree = seg.GetComponentInParent<TreeRoot>();
            // the bucksaw is for logs on the ground: much faster than the axe there, useless on standing trees
            if (tool == TSaw && tree != null) { if (gs.toastT <= 0) gs.Toast("The bucksaw is for logs on the ground. Press 1 for the axe"); return; }
            float power = PowerOn(seg);
            if (gs.toastT <= 0)
            {
                if (seg.kind == WoodKind.Willow && gs.axeTier < 2) gs.Toast("Glowcap willow barely notices. It needs a steel axe");
                if (seg.kind == WoodKind.Frost && gs.axeTier < 2) gs.Toast("Frostpine is frozen hard. It needs a steel axe");
                if (seg.kind == WoodKind.Ember && gs.axeTier < 3) gs.Toast("Emberwood barely scorches. It needs the Ridgeforged axe");
                if (seg.kind == WoodKind.Jade && gs.axeTier < 2) gs.Toast("Gloamjade is hard as stone. It needs a steel axe");
                if (seg.kind == WoodKind.Brink && gs.axeTier < 3) gs.Toast("Brinkgold is wind-hardened to iron. It needs the Ridgeforged axe");
            }
            // the starbloom (v0.19) sleeps until the Five Lanterns are lit: the axe just rings off it
            if (seg.kind == WoodKind.Star && tree != null && !Hollow.Bloomed(gs))
            {
                Sfx.Play("clunk", 0.5f);
                FX.Sparkle(h.point);
                if (gs.toastT <= 0) gs.Toast("The axe rings off bark as hard as glass. The shrine's lanterns might wake it");
                return;
            }
            // v0.23: the deeper the notch, the deeper the thunk (and the more chips fly)
            float cy; var pre = seg.CutNear(h.point, out cy);
            float depth = Mathf.Clamp01((pre != null ? pre.depth : 0f) + seg.PerHit(power));
            seg.Hit(h.point, power, transform.position);
            FX.Chips(h.point, Woods.Ring(seg.kind, seg.bonus), 6 + Mathf.RoundToInt(depth * 8f), 4f + depth * 3f);
            if (tool == TSaw) Sfx.Play("rasp");
            else
            {
                Sfx.Play("chop", 0.7f);
                Sfx.Play(depth < 0.4f ? "thunk0" : depth < 0.75f ? "thunk1" : "thunk2", 0.9f);
                gs.Wear();
            }
            if (tree != null)
            {
                tree.Shake();
                // a few leaves shaken loose from the crown
                if (Features.On("juice") && tree.trunk != null && !tree.felled)
                    FX.Leaves(tree.trunk.transform.TransformPoint(0, tree.trunk.L, 0), Woods.Leaf(tree.kind, Random.Range(0, 5)), 3, 1.6f);
            }
            Shake(tool == TSaw ? 0.05f : 0.15f);   // v0.22: a heavier thunk to match the slower swing
        }

        void TryGrab()
        {
            RaycastHit h;
            if (!Aim(out h)) return;
            var p = PieceAt(h);
            if (p == null) return;
            if (p.strappedTo != null) { gs.Toast("Unstrap the load first (G)"); return; }
            held = p;
            grabLocal = p.transform.InverseTransformPoint(h.point);
            Compat.SetLayerRecursive(p.gameObject, IgnoreLayer);
            foreach (var c in p.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, cc, true);
            Compat.SetDamping(p.rb, 0.5f, 1.5f);
        }

        public void Drop()
        {
            if (held == null) return;
            var p = held;
            held = null;
            if (p == null) return;
            Compat.SetLayerRecursive(p.gameObject, 0);
            foreach (var c in p.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, cc, false);
            Compat.SetDamping(p.rb, 0.05f, 0.2f);
        }

        void FixedUpdate()
        {
            if (held == null) return;
            if (held.busy || !held.gameObject.activeInHierarchy) { held = null; return; }
            var rb = held.rb;
            var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            var target = head + fwd * 2.6f + Vector3.up * (-0.3f - Mathf.Sin(pitch * Mathf.Deg2Rad) * 2.2f);
            var gp = held.transform.TransformPoint(grabLocal);
            var pv = rb.GetPointVelocity(gp);
            float m = rb.mass;
            rb.AddForceAtPosition(((target - gp) * 60f - pv * (crouch ? 14f : 8f)) * m, gp);
            // v0.23: heavy logs are only half lifted, so their far end drags along the ground
            rb.AddForce(-Physics.gravity * m * Mathf.Lerp(0.85f, 0.5f, Heaviness(m)));
            if (crouch) rb.angularVelocity *= 0.9f;
            if ((target - gp).magnitude > 6f) Drop();
        }

        // ---------- carts, wagon, shop ----------
        Vehicle NearVehicle()
        {
            if (driving != null) return driving;
            if (pulling != null) return pulling;
            Vehicle best = null; float bd = 999;
            foreach (var v in gs.Vehicles)
            {
                float d = FlatDist(v.transform.position, transform.position);
                if (d < v.hx + 3f && d < bd) { best = v; bd = d; }
            }
            return best;
        }

        // The nearest thing you can drive: the ox wagon, Clementine, the flatbed or the tractor.
        Vehicle NearDrivable()
        {
            Vehicle best = null; float bd = 999;
            foreach (var v in gs.Vehicles)
            {
                if (!v.Drivable) continue;
                float d = FlatDist(v.transform.position, transform.position);
                if (d < v.hx + 2.4f && d < bd) { best = v; bd = d; }
            }
            return best;
        }

        void EnterVehicle(Vehicle v)
        {
            if (v.engine != null && !v.engine.working) { gs.Toast("Clementine won't start. Bram can fix her up (" + gs.Price("clementine") + " at Fennick's)"); Sfx.Play("clunk", 0.5f); return; }
            if (pulling != null) { pulling.puller = null; pulling = null; }
            Drop();
            driving = v; v.driver = this;
            cc.enabled = false; crouch = false;
            if (v.engine != null)
            {
                v.engine.StartUp();
                if (zoomT > 1.5f) zoomT = Mathf.Max(zoomT, 9f);
                gs.Toast("W/S drive, A/D steer, Space brakes, click honks, E hops out");
            }
            else gs.Toast("Driving: W/S go, A/D steer, E hop off");
        }

        void Use()
        {
            if (zip != null) return;
            if (driving != null) { ExitWagon(); return; }
            if (FlatDist(transform.position, gs.shopPoint) < 3.2f) { Hud.I.OpenShop(); return; }
            if (NearBench()) { gs.Do(Cmd.Recipe(gs.workbench)); return; }
            if (ZipLine.I != null && FlatDist(transform.position, ZipLine.I.boardPoint) < 3f) { StartZip(); return; }
            if (Volcano.I != null && Volcano.I.TryUse(this)) return;
            if (Hollow.I != null && Hollow.I.TryUse(this)) return;
            if (Dog.I != null && Dog.I.LookedAt(camT)) { Dog.I.Interact(); return; }
            var dv = NearDrivable();
            if (dv != null) EnterVehicle(dv);
        }

        void ExitWagon()
        {
            var v = driving;
            if (v.engine != null) v.engine.Shutdown();
            v.driver = null; v.throttle = 0; v.steer = 0; v.brake = false;
            driving = null;
            var p = v.transform.TransformPoint(v.engine != null ? v.seatLocal.x : 0, 0, v.hz + 1.8f);
            transform.position = Terra.At(p.x, p.z) + Vector3.up * 0.2f;
            cc.enabled = true;
            gs.Toast(v.engine != null ? "Hopped out of " + (v.ride == Vehicle.Ride.Pickup ? "Clementine" : "the " + v.Title) : "Hopped off the wagon");
        }

        void TogglePull()
        {
            if (driving != null) return;
            if (pulling != null) { pulling.puller = null; gs.Toast("Let go of the " + pulling.Title); pulling = null; return; }
            var tr = gs.trailer;
            if (tr != null && FlatDist(tr.transform.position, transform.position) < 4.5f)
            {
                if (tr.towedBy != null) { tr.Unhitch(); gs.Toast("Trailer unhitched. F again to hitch or pull it"); return; }
                foreach (var tow in new[] { gs.wagon, gs.truck, gs.tractor, gs.flatbed })
                {
                    if (tow == null || (tow.engine != null && !tow.engine.working)) continue;
                    if (FlatDist(tow.transform.TransformPoint(-tow.hx, 0, 0), tr.transform.position) < 6f) { tr.Hitch(tow); gs.Toast("Trailer hitched to the " + tow.Title); return; }
                }
                pulling = tr; pulling.puller = this; gs.Toast("Pulling the log trailer by hand. Heavy!"); return;
            }
            if (gs.cart != null && FlatDist(gs.cart.transform.position, transform.position) < 4.5f) { pulling = gs.cart; pulling.puller = this; gs.Toast("Pulling the handcart"); }
        }

        // Hat and outfit from the shop. Called on start, after buying, and after loading.
        public void RefreshOutfit()
        {
            if (gs == null || foxHead == null) return;
            if (gs.Has("cap") && hat == null)
            {
                hat = new GameObject("Cap").transform; hat.SetParent(foxHead, false); hat.localPosition = new Vector3(0, 0.36f, 0);
                var cloth = Shapes.Mat("#5E8C6A");
                Shapes.Box(hat, new Vector3(0.66f, 0.18f, 0.6f), cloth, Vector3.zero);
                Shapes.Box(hat, new Vector3(0.2f, 0.06f, 0.2f), Shapes.Mat("#C9A13B"), new Vector3(0.18f, 0.1f, -0.1f));
                hatBrim = new GameObject("Brim").transform; hatBrim.SetParent(hat, false); hatBrim.localPosition = new Vector3(0, -0.07f, 0.3f);
                Shapes.Box(hatBrim, new Vector3(0.6f, 0.05f, 0.34f), cloth, new Vector3(0, 0, 0.15f));
            }
            if (gs.Has("flannel"))
            {
                var m = Shapes.Mat("#3E6B8C");
                if (shirtR != null) shirtR.sharedMaterial = m;
                if (bandana == null)
                {
                    bandana = new GameObject("Bandana").transform; bandana.SetParent(fox, false); bandana.localPosition = new Vector3(0, 1.42f, -0.05f);
                    Shapes.Box(bandana, new Vector3(0.72f, 0.14f, 0.62f), Shapes.Mat("#C0392B"), Vector3.zero);
                    Shapes.Box(bandana, new Vector3(0.18f, 0.32f, 0.04f), Shapes.Mat("#C0392B"), new Vector3(0.12f, -0.1f, -0.33f));
                }
            }
        }

        void Strap()
        {
            var v = NearVehicle();
            if (v == null) return;
            if (!gs.strapTool) { gs.Toast("Buy a strap tool at Fennick's (" + gs.Price("strap") + ")"); return; }
            gs.Do(Cmd.Strap(v));
        }

        void Tip()
        {
            var v = NearVehicle();
            if (v == null) return;
            if (FlatDist(v.transform.position, gs.dockPoint) > 8f) { gs.Toast("Park beside the sell conveyor to tip your load"); return; }
            v.Tip(gs.dockPoint, gs.beltDir);
        }

        void StartZip()
        {
            if (pulling != null) { pulling.puller = null; pulling = null; }
            zip = ZipLine.I; zipT = 0;
            cc.enabled = false;
            crouch = false;
            gs.Toast("Wheee! Hold on");
            Sfx.Play("jump");
        }

        void RideZip(float dt)
        {
            float speed = Mathf.Lerp(5f, 16f, Mathf.Clamp01(zipT * 4f));
            zipT += dt * speed / Mathf.Max(1f, zip.Length);
            var p = Vector3.Lerp(zip.top, zip.bottom, Mathf.Min(1f, zipT)) - Vector3.up * 1.9f;
            transform.position = p;
            bob += dt * 2f;
            if (zipT >= 1f)
            {
                var land = zip.landPoint;
                zip = null;
                Teleport(land + Vector3.up * 0.3f);
                vy = 0;
                gs.Toast("Landed on the ridge road");
                Sfx.Play("clunk");
            }
        }

        bool NearBench()
        {
            return gs.workbench != null && FlatDist(gs.workbench.transform.position, transform.position) < 3.2f;
        }

        // ---------- seeds ----------
        public int SeedSel { get; private set; }

        void CycleSeed()
        {
            int n = gs.seeds.Length;
            for (int i = 1; i <= n; i++)
            {
                int k = (SeedSel + i) % n;
                if (gs.seeds[k] > 0 || i == n) { SeedSel = k; break; }
            }
            gs.Toast("Seed: " + Woods.Name((WoodKind)SeedSel) + " (" + gs.seeds[SeedSel] + ")");
        }

        bool PlantSpot(out Vector3 at, out string why)
        {
            at = Vector3.zero; why = "";
            var ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
            RaycastHit h;
            if (!Terra.Raycast(ray, out h, 30f) || FlatDist(h.point, transform.position) > 6f) { why = "Aim at the ground nearby"; return false; }
            at = h.point;
            if (Terra.InEast(at)) { why = "Nothing you plant grows in the ash out here"; return false; }
            if (Hollow.Near(at, 1f)) { why = "The hollow keeps its own garden. Plant somewhere else"; return false; }
            if (Secrets.Near(at, 1f)) { why = "Nothing would take root here. Plant somewhere else"; return false; }
            var stump = TreeRoot.StumpNear(at, 1.6f);
            if (stump != null) { at = stump.transform.position; return true; }
            if (Mathf.Abs(at.z - Terra.RZ(at.x)) < 3.2f || Terra.OnLane(at.x, at.z)) { why = "Not on the road"; return false; }
            if (Mathf.Abs(at.x - Terra.YX) < 12f && Mathf.Abs(at.z - Terra.YZ) < 12f) { why = "Not in the sell yard"; return false; }
            if (FlatDist(at, gs.shopPoint) < 6f) { why = "Too close to the shop"; return false; }
            if (TreeRoot.Near(at, 3f)) { why = "Too close to another tree"; return false; }
            foreach (var m in new[] { gs.densifier, gs.mill, gs.workbench })
                if (m != null && FlatDist(m.transform.position, at) < 3f) { why = "Too close to a machine"; return false; }
            return true;
        }

        static bool InPlot(Vector3 p) { return Mathf.Abs(p.x - Terra.PX) < Terra.PW - 0.5f && Mathf.Abs(p.z - Terra.PZ) < Terra.PD - 0.5f; }

        void PlantSeed()
        {
            var k = (WoodKind)SeedSel;
            if (gs.seeds[SeedSel] <= 0)
            {
                int any = -1; for (int i = 0; i < gs.seeds.Length; i++) if (gs.seeds[i] > 0) { any = i; break; }
                if (any < 0) { gs.Toast("No seeds. Fell a tree to collect one"); return; }
                SeedSel = any; k = (WoodKind)any;
            }
            Vector3 at; string why;
            if (!PlantSpot(out at, out why)) { gs.Toast(why); return; }
            gs.seeds[SeedSel]--;
            var stump = TreeRoot.StumpNear(at, 0.3f);
            bool plot = InPlot(at);
            Transform parent = stump != null ? stump.transform.parent : null;
            if (stump != null) Destroy(stump.gameObject);
            TreeRoot.Plant(parent, at, k, 0.12f, plot || stump == null);
            gs.Count(Ledger.Planted);
            FX.Puff(at + Vector3.up * 0.3f, "#8DBE6A");
            Sfx.Play("coin");
            if (plot) gs.Toast("Planted in your grove. It's yours to harvest");
            else { int r = stump != null ? 2 : 1; gs.rep += r; gs.Toast("Replanted the wild " + Woods.Name(k).ToLowerInvariant() + "! +" + r + " rep"); }
        }

        // ---------- machine placement ----------
        public void StartPlacing(Machine.Kind k, int tier, int price)
        {
            placing = true; placeKind = k; placeTier = tier; placePrice = price; placeYaw = 0;
            Drop();
            if (ghost == null) ghost = Shapes.Box(null, new Vector3(2.4f, 1.4f, 2.2f), Shapes.Mat("#6FD16F"), Vector3.zero);
            ghost.transform.localScale = k == Machine.Kind.Mat ? new Vector3(3.4f / 2.4f, 0.2f / 1.4f, 4f / 2.2f) : k == Machine.Kind.Windbreak ? new Vector3(4f / 2.4f, 2.2f / 1.4f, 0.3f / 2.2f)
                : k == Machine.Kind.Conveyor ? new Vector3(1.4f / 2.4f, 1.5f / 1.4f, 4f / 2.2f) : Vector3.one;
            ghost.SetActive(true);
            gs.Toast("Click on your plot to place it. R turns it");
        }

        public void CancelPlacing()
        {
            if (!placing) return;
            placing = false; ghost.SetActive(false);
            gs.coins += placePrice;
            gs.Toast("Placement cancelled, coins refunded");
        }

        void UpdatePlacing()
        {
            var ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
            RaycastHit h;
            ghostOK = false;
            if (Terra.Ground != null && Terra.Ground.Raycast(ray, out h, 40f) && Vector3.Distance(h.point, head) < 14f)
            {
                var p = h.point; ghostPos = p;
                bool brk = placeKind == Machine.Kind.Windbreak;
                ghostOK = brk
                    ? Mathf.Abs(p.z - Terra.RZ(p.x)) > 3f && !Terra.OnLane(p.x, p.z) && FlatDist(p, transform.position) > 1.5f && FlatDist(p, new Vector3(Terra.YX, 0, Terra.YZ)) > 22f
                    : Mathf.Abs(p.x - Terra.PX) < Terra.PW - 1.6f && Mathf.Abs(p.z - Terra.PZ) < Terra.PD - 1.6f && FlatDist(p, transform.position) > 1.8f;
                bool conv = placeKind == Machine.Kind.Conveyor;
                bool mat = placeKind == Machine.Kind.Mat;
                if (mat) ghostOK = p.z < Terra.BOGZ + 4f && FlatDist(p, transform.position) > 1.5f && FlatDist(p, transform.position) < 14f;
                if (conv) ghostOK = Mathf.Abs(p.x - Terra.PX) < Terra.PW - 0.8f && Mathf.Abs(p.z - Terra.PZ) < Terra.PD - 0.8f && FlatDist(p, transform.position) > 1.2f;
                if (!conv && !brk && !mat)
                {
                    if (gs.densifier != null && FlatDist(gs.densifier.transform.position, p) < 3.4f) ghostOK = false;
                    if (gs.mill != null && FlatDist(gs.mill.transform.position, p) < 3.4f) ghostOK = false;
                    if (gs.workbench != null && FlatDist(gs.workbench.transform.position, p) < 3.4f) ghostOK = false;
                    if (TreeRoot.Near(p, 2.2f)) ghostOK = false;
                }
                if (brk && gs.Rank < 1 && p.x < Terra.GATE + 1f) ghostOK = false;
                ghost.SetActive(true);
                ghost.transform.position = p + Vector3.up * (brk ? 1.1f : conv ? 0.75f : mat ? 0.1f : 0.7f);
                ghost.transform.rotation = Quaternion.Euler(0, yaw + placeYaw, 0);
                ghost.GetComponent<MeshRenderer>().sharedMaterial = Shapes.Mat(ghostOK ? "#6FD16F" : "#E05A4A");
            }
            else ghost.SetActive(false);
            if (GameInput.MouseDown(0))
            {
                if (!ghostOK) { gs.Toast(placeKind == Machine.Kind.Mat ? "Lay plank mats on the bog mud" : placeKind == Machine.Kind.Windbreak ? "Not on the road or in the sell yard" : "Place it inside your plot fence"); return; }
                if (placeKind == Machine.Kind.Windbreak) Windbreak.Create(ghostPos, yaw + placeYaw);
                else if (placeKind == Machine.Kind.Conveyor) Conveyor.PlaceSection(ghostPos, yaw + placeYaw);
                else if (placeKind == Machine.Kind.Mat) PlankMat.Create(ghostPos, yaw + placeYaw);
                else Machine.Create(placeKind, placeTier, ghostPos, yaw + placeYaw);
                placing = false; ghost.SetActive(false);
                gs.Toast(placeKind == Machine.Kind.Conveyor ? "Conveyor placed. It rolls wood the way you faced it" : placeKind == Machine.Kind.Windbreak ? "Windbreak up. Loads near it are sheltered" : placeKind == Machine.Kind.Workbench ? "Placed! Drop planks on the bench" : "Placed! Drop wood into the hopper");
                Sfx.Play("clunk");
            }
            if (GameInput.MouseDown(1)) CancelPlacing();
        }

        // ---------- prompts under the crosshair ----------
        void Prompts()
        {
            tip = ""; info = "";
            if (placing) { tip = "Click to place · R turns it · right click cancels"; info = Machine.NameFor(placeKind, placeTier) + (placeKind == Machine.Kind.Mat ? " · on the bog mud" : placeKind == Machine.Kind.Windbreak ? " · anywhere off the road" : " · must sit inside your plot fence"); return; }
            if (zip != null) { tip = "Riding the zip-line"; info = ""; return; }
            if (held != null)
            {
                bool nearMachine = (gs.densifier != null && FlatDist(gs.densifier.transform.position, held.transform.position) < 3f) || (gs.mill != null && FlatDist(gs.mill.transform.position, held.transform.position) < 3f);
                bool nearBench = gs.workbench != null && FlatDist(gs.workbench.transform.position, held.transform.position) < 3f;
                tip = nearBench ? (held.plank ? "Drop the planks onto the bench" : "The bench only takes planks")
                    : nearMachine ? "Lift it over the hopper to feed the machine" : "Let go to drop · drop onto a cart, the conveyor or a hopper";
                info = held.Label() + " · " + WeightWord(held.rb != null ? held.rb.mass : 0f);   // v0.24: no price until you sell it
                return;
            }
            var pv = driving != null ? driving : pulling;
            if (pv != null && FlatDist(pv.transform.position, gs.dockPoint) < 8f && pv.Cargo().Count > 0)
            { tip = "Press T to tip the load onto the conveyor"; info = pv.Cargo().Count + " pieces"; return; }
            if (driving != null)
            {
                var c = driving.Cargo();
                tip = driving.engine != null ? (driving.engine.Cranking ? "Starting up..." : "W/S drive · A/D steer · Space brake · click horn · E hop out") : "W/S go · A/D steer · E hop off · G strap";
                info = c.Count > 0 ? c.Count + " in the " + (driving.engine != null ? "back" : "wagon") : driving.engine != null ? "Nothing in the back yet" : "Empty wagon";
                return;
            }
            RaycastHit h;
            if (Aim(out h))
            {
                var seg = CuttableAt(h);
                var p = PieceAt(h);
                if (seg != null && (tool == TPike || tool == TStrap || tool == TSeeds || tool == TLantern || (tool == TSaw && seg.GetComponentInParent<TreeRoot>() != null)))
                {
                    tip = tool == TPike && p != null ? "Click to hook it" : tool == TSaw ? "The bucksaw is for logs on the ground · 1 for the axe" : "Press 1 for the axe to chop";
                    info = p != null ? p.Label() : Woods.Name(seg.kind) + (seg.branch ? " branch" : " trunk");
                    return;
                }
                if (seg != null)
                {
                    float y; var cut = seg.CutNear(h.point, out y);
                    tip = (cut != null ? "Click to cut deeper" : "Click to start a new cut here") + (p != null ? " · hold to grab" : "");
                    string what = p != null ? p.Label() : Woods.Name(seg.kind) + (seg.branch ? " branch" : " trunk");
                    // v0.22: chopping is slow, so say how many swings are left (v0.24: but not what the wood is worth)
                    int left = seg.SwingsLeft(cut != null ? cut.depth : 0f, PowerOn(seg));
                    string swings = left == 1 ? "1 more swing" : left + " more swings";
                    info = what + (cut != null ? " · cut " + Mathf.Min(99, Mathf.RoundToInt(cut.depth * 100)) + "% · " + swings : " · " + swings);
                    return;
                }
                if (p != null) { tip = "Click and hold to grab"; info = p.Label() + " · " + WeightWord(p.rb != null ? p.rb.mass : 0f); return; }
            }
            if (sharpenT > 0) { tip = "Sharpening..."; info = "Edge " + Mathf.RoundToInt(100f * Mathf.Lerp(gs.Edge, 1f, 1f - sharpenT / Mathf.Max(0.01f, sharpenLen))) + "%"; return; }
            if (FlatDist(transform.position, gs.shopPoint) < 3.2f) { tip = "Press E to shop"; info = "Fennick & Bram: tools and machines"; return; }
            if (Grindstone.Near(transform.position, 2.6f) != null) { tip = gs.NeverDulls ? "The Emberglass edge never dulls" : "Press R to sharpen your axe"; info = "Grindstone · your edge is at " + Mathf.RoundToInt(gs.Edge * 100f) + "%"; return; }
            if (NearBench()) { tip = "Drop planks on the bench · E changes the recipe"; info = gs.workbench.BenchStatus; return; }
            if (ZipLine.I != null && FlatDist(transform.position, ZipLine.I.boardPoint) < 3f) { tip = "Press E to ride the zip-line down"; info = "Whistlecliff lookout"; return; }
            if (Volcano.I != null && Volcano.I.Prompt(this, out tip, out info)) return;
            if (Hollow.I != null && Hollow.I.Prompt(this, out tip, out info)) return;
            if (Dog.I != null && Dog.I.LookedAt(camT)) { tip = Dog.I.Friend ? "Press E to pet Biscuit" : "Press E to say hello"; info = Dog.I.Friend ? "Biscuit, your dog" : "A sleepy ginger dog on a blanket"; return; }
            if (tool == TSeeds) { tip = "Click to plant a seed · press 5 again for another kind"; info = ToolName(TSeeds); return; }
            if (tool == TStrap && NearVehicle() == null) { tip = "Stand by a cart or wagon and click to strap the load"; return; }
            if (pulling != null)
            {
                var c = pulling.Cargo();
                tip = "F to let go · G to " + (pulling.strapped ? "unstrap" : "strap") + " the load";
                info = c.Count > 0 ? c.Count + " on the cart · road east to the sell yard" : "Empty cart · drop wood on it";
                return;
            }
            var nv = NearVehicle();
            if (nv != null && nv.engine != null) { tip = nv.engine.working ? "Press E to drive " + (nv.ride == Vehicle.Ride.Pickup ? "Clementine" : "the " + nv.Title) : "Clementine won't start · Fennick & Bram can fix her (" + gs.Price("clementine") + ")"; return; }
            if (nv != null) tip = nv.isWagon ? "Press E to drive the ox wagon"
                : nv.isTrailer ? (nv.towedBy != null ? "Press F to unhitch the trailer" : "Press F to hitch it (back it up to the wagon) or pull it")
                : "Press F to pull the handcart";
        }

        // ---------- camera and body animation ----------
        bool CamCast(Vector3 from, Vector3 dir, float dist, out RaycastHit hit)
        {
            hit = default(RaycastHit);
            if (driving == null) return Physics.SphereCast(from, 0.25f, dir, out hit, dist, Mask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; bool ok = false;
            foreach (var h in Physics.SphereCastAll(from, 0.25f, dir, dist, Mask, QueryTriggerInteraction.Ignore))
            {
                var r = h.collider.attachedRigidbody;
                if (r == driving.rb || h.collider.transform.IsChildOf(driving.transform)) continue;
                if (r != null && r.GetComponent<WoodPiece>() != null) continue;
                if (driving.towedBy == null && gs.trailer != null && gs.trailer.towedBy == driving && r == gs.trailer.rb) continue;
                if (h.distance < best) { best = h.distance; hit = h; ok = true; }
            }
            return ok;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (driving != null) transform.position = driving.SeatPoint;
            float eye = driving != null ? (driving.engine != null ? 1.45f : 0.95f) : crouch ? 1.15f : 1.65f;
            zoom = Mathf.Lerp(zoom, zoomT, Mathf.Min(1f, dt * 10f));
            bool fp = FirstPerson;
            head = transform.position + Vector3.up * (eye + (fp ? Mathf.Sin(bob) * 0.04f : 0f));
            if (driving != null && driving.engine != null && Time.time - lastLook > 1.2f && Mathf.Abs(driving.engine.Speed) > 2f)
            {
                var f = driving.transform.right; f.y = 0;
                float heading = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg + (driving.engine.Speed < 0 ? 180f : 0f);
                yaw = Mathf.LerpAngle(yaw, heading, dt * 1.6f);
            }
            var rot = Quaternion.Euler(pitch, yaw, 0);
            if (fp) camT.position = head;
            else
            {
                var desired = head - rot * Vector3.forward * zoom + rot * Vector3.right * Mathf.Min(1f, zoom * 0.12f);
                var d = desired - head;
                RaycastHit h;
                if (CamCast(head, d.normalized, d.magnitude, out h))
                    desired = head + d.normalized * Mathf.Max(0.3f, h.distance - 0.1f);
                float gy = Terra.H(desired.x, desired.z) + 0.4f;
                if (desired.y < gy) desired.y = gy;
                camT.position = desired;
            }
            camT.rotation = rot;
            if (shakeAmt > 0.002f)
            {
                float st = Time.unscaledTime * 38f;
                camT.position += rot * new Vector3(Mathf.PerlinNoise(st, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, st) - 0.5f, 0) * shakeAmt * 0.35f;
                camT.rotation = rot * Quaternion.Euler((Mathf.PerlinNoise(st, 5.1f) - 0.5f) * shakeAmt * 5f, (Mathf.PerlinNoise(9.2f, st) - 0.5f) * shakeAmt * 3f, (Mathf.PerlinNoise(3.3f, st * 0.7f) - 0.5f) * shakeAmt * 4f);
                shakeAmt = Mathf.MoveTowards(shakeAmt, 0f, Time.unscaledDeltaTime * 1.8f);
            }

            if (gs != null && (gs.axeTier != builtAxeTier || gs.Has("hickory") != builtHickory)) BuildTools();
            for (int i = 0; i < ToolCount; i++)
            {
                bool on = i == tool && zip == null;
                if (tpTool[i] != null && tpTool[i].gameObject.activeSelf != on) tpTool[i].gameObject.SetActive(on);
                if (fpTool[i] != null && fpTool[i].gameObject.activeSelf != on) fpTool[i].gameObject.SetActive(on);
            }
            foreach (var r in fox.GetComponentsInChildren<Renderer>()) r.enabled = !fp;
            fpArm.gameObject.SetActive(fp && driving == null);
            fox.rotation = Quaternion.Euler(0, yaw, 0);
            fox.localScale = driving != null && driving.engine != null ? Vector3.one * 0.85f : new Vector3(1, crouch && driving == null ? 0.72f : 1f, 1);
            float walk = driving != null ? 0 : Mathf.Sin(bob) * 35f;
            legs[0].localEulerAngles = new Vector3(driving != null ? -80f : walk, 0, 0);
            legs[1].localEulerAngles = new Vector3(driving != null ? -80f : -walk, 0, 0);
            arms[0].localEulerAngles = new Vector3(pulling != null ? -60f : -walk * 0.7f, 0, 0);
            float armR, fpRot = 0;
            if (swing >= 0)
            {
                float k = swing / SwingLen;
                armR = k < 0.45f ? -160f * k / 0.45f : -160f + 100f * (k - 0.45f) / 0.55f;
                fpRot = k < 0.45f ? -70f * k / 0.45f : -70f + 110f * (k - 0.45f) / 0.55f;
            }
            else armR = held != null ? -80f : tool == TLantern ? -100f : tool == TPike ? -35f : walk * 0.7f;
            arms[1].localEulerAngles = new Vector3(armR, 0, 0);
            if (zip != null) { arms[0].localEulerAngles = new Vector3(-175f, 0, 0); arms[1].localEulerAngles = new Vector3(-175f, 0, 0); }
            fpArm.localEulerAngles = new Vector3(fpRot, 0, 0);
            fpArm.localPosition = new Vector3(0.42f, -0.42f + Mathf.Sin(bob * 2f) * 0.012f, 0.75f);
            tail.localEulerAngles = new Vector3(0, Mathf.Sin(Time.time * 3f) * 17f, 0);
            float run = (cc != null && cc.enabled) ? new Vector2(cc.velocity.x, cc.velocity.z).magnitude : 0f;
            if (hatBrim != null) hatBrim.localEulerAngles = new Vector3(Mathf.Sin(Time.time * 14f) * Mathf.Min(25f, run * 2.6f) - Mathf.Min(15f, run * 1.5f), 0, 0);
            if (bandana != null) bandana.localEulerAngles = new Vector3(0, 0, Mathf.Sin(Time.time * 11f) * Mathf.Min(12f, run * 1.4f));
        }
    }
}
