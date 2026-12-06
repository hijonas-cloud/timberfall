using UnityEngine;

namespace Timberfall
{
    // Biscuit, a scruffy ginger dog asleep on a blanket by your plot. Say hello (look at Biscuit, press E)
    // and Biscuit follows you everywhere: trots behind, sits when you stop, naps when you're busy, rides in
    // the back of your truck, barks at falling trees, and now and then catches the scent of a rare tree
    // you haven't found yet and runs off to show you. One of my own additions: Extras > "Biscuit the dog".
    public class Dog : MonoBehaviour
    {
        public static Dog I;
        public bool Friend { get { return GameState.I != null && GameState.I.Has("biscuit"); } }

        enum Mode { Sleep, Follow, Ride, Sniff }
        Mode mode = Mode.Sleep;
        Transform body, head, tail, earL, earR, blanket;
        readonly Transform[] legs = new Transform[4];
        Vector3 home;
        float yaw, speed, stillT, step, happyT, barkT, sniffT = 35f, sniffFor, lookT;
        Vector3 lastPlayer;
        Vehicle riding;
        TreeRoot sniffAt;
        bool sniffVines;   // sniffing at the vines over Starfall Hollow's crack (v0.19)
        bool hotTold;

        public static Dog Create(Vector3 at)
        {
            var g = new GameObject("Biscuit");
            var d = g.AddComponent<Dog>();
            I = d;
            d.home = at;
            g.transform.position = at;
            d.yaw = 200f;
            d.Build();
            // the blanket stays where Biscuit was found
            d.blanket = new GameObject("Biscuit's blanket").transform;
            d.blanket.position = at + Vector3.up * 0.02f;
            d.blanket.rotation = Quaternion.Euler(0, 20f, 0);
            Shapes.Box(d.blanket, new Vector3(1.3f, 0.05f, 1f), Shapes.Mat("#B5503A"), Vector3.zero);
            for (int i = -1; i <= 1; i++) Shapes.Box(d.blanket, new Vector3(1.31f, 0.055f, 0.1f), Shapes.Mat("#F3E1C0"), new Vector3(0, 0, i * 0.3f));
            return d;
        }

        void Build()
        {
            Material fur = Shapes.Mat("#D9923B"), cream = Shapes.Mat("#F3E1C0"), dark = Shapes.Mat("#5A3A24"), ink = Shapes.Mat("#2A1A0E");
            body = new GameObject("Body").transform; body.SetParent(transform, false);
            Shapes.Box(body, new Vector3(0.42f, 0.36f, 0.78f), fur, new Vector3(0, 0.5f, 0));
            Shapes.Box(body, new Vector3(0.3f, 0.06f, 0.6f), cream, new Vector3(0, 0.31f, 0.02f));
            Shapes.Box(body, new Vector3(0.44f, 0.1f, 0.1f), Shapes.Mat("#3E6B8C"), new Vector3(0, 0.66f, 0.34f));   // collar
            Shapes.Box(body, new Vector3(0.07f, 0.09f, 0.03f), Shapes.Mat("#F2C14E", 0.6f, 0.5f), new Vector3(0, 0.57f, 0.4f));   // tag
            head = new GameObject("Head").transform; head.SetParent(body, false); head.localPosition = new Vector3(0, 0.78f, 0.42f);
            Shapes.Box(head, new Vector3(0.36f, 0.33f, 0.34f), fur, Vector3.zero);
            Shapes.Box(head, new Vector3(0.2f, 0.16f, 0.2f), cream, new Vector3(0, -0.07f, 0.24f));
            Shapes.Box(head, new Vector3(0.08f, 0.06f, 0.05f), ink, new Vector3(0, -0.02f, 0.34f));
            Shapes.Box(head, new Vector3(0.05f, 0.05f, 0.03f), ink, new Vector3(-0.09f, 0.06f, 0.17f));
            Shapes.Box(head, new Vector3(0.05f, 0.05f, 0.03f), ink, new Vector3(0.09f, 0.06f, 0.17f));
            earL = Ear(head, -0.19f, dark); earR = Ear(head, 0.19f, dark);
            for (int i = 0; i < 4; i++)
            {
                var l = new GameObject("Leg").transform; l.SetParent(body, false);
                l.localPosition = new Vector3(i % 2 == 0 ? -0.13f : 0.13f, 0.36f, i < 2 ? 0.26f : -0.26f);
                Shapes.Box(l, new Vector3(0.11f, 0.34f, 0.11f), fur, new Vector3(0, -0.17f, 0));
                Shapes.Box(l, new Vector3(0.12f, 0.06f, 0.14f), cream, new Vector3(0, -0.33f, 0.02f));
                legs[i] = l;
            }
            tail = new GameObject("Tail").transform; tail.SetParent(body, false); tail.localPosition = new Vector3(0, 0.62f, -0.38f);
            Shapes.Box(tail, new Vector3(0.08f, 0.08f, 0.32f), fur, new Vector3(0, 0, -0.16f));
            Shapes.Box(tail, new Vector3(0.09f, 0.09f, 0.08f), cream, new Vector3(0, 0, -0.33f));
        }

        static Transform Ear(Transform head, float x, Material m)
        {
            var e = new GameObject("Ear").transform; e.SetParent(head, false); e.localPosition = new Vector3(x, 0.14f, -0.02f);
            Shapes.Box(e, new Vector3(0.07f, 0.24f, 0.15f), m, new Vector3(0, -0.11f, 0));
            return e;
        }

        // ---------- talking to Biscuit ----------
        public bool LookedAt(Transform cam, float maxDist = 4.5f)
        {
            if (!Features.On("dog") || mode == Mode.Ride) return false;
            var to = transform.position + Vector3.up * 0.5f - cam.position;
            return Player.I != null && Vector3.Distance(transform.position, Player.I.transform.position) < maxDist && Vector3.Angle(cam.forward, to) < 14f;
        }

        static readonly string[] Pets = { "Good dog, Biscuit!", "Biscuit leans on your leg", "Biscuit rolls over for a belly rub", "Biscuit's tail is a blur", "Biscuit sneezes happily" };
        public void Interact()
        {
            var gs = GameState.I;
            if (!Friend)
            {
                gs.flags.Add("biscuit");
                mode = Mode.Follow;
                gs.Toast("Biscuit wakes up, wags, and decides you're the best. Biscuit is coming with you");
                Bark(); happyT = 4f;
                return;
            }
            happyT = 3f;
            gs.Toast(Pets[Random.Range(0, Pets.Length)]);
            for (int i = 0; i < 4; i++) FX.Puff(transform.position + Vector3.up * (0.9f + i * 0.15f) + Random.insideUnitSphere * 0.2f, "#F4A6B8");
            Sfx.Play("woof", 0.35f);
        }

        public void Bark()
        {
            if (!Features.On("dog") || barkT > 0) return;
            barkT = 1.2f;
            float d = Player.I != null ? Vector3.Distance(Player.I.transform.position, transform.position) : 10f;
            Sfx.Play("woof", Mathf.Clamp01(1.1f - d / 50f) * 0.8f);
        }

        // ---------- moving about ----------
        void Update()
        {
            bool on = Features.On("dog");
            if (body.gameObject.activeSelf != on) body.gameObject.SetActive(on);
            if (blanket != null && blanket.gameObject.activeSelf != on) blanket.gameObject.SetActive(on);
            if (!on) return;
            float dt = Time.deltaTime;
            if (barkT > 0) barkT -= dt;
            if (happyT > 0) happyT -= dt;
            var p = Player.I;
            var gs = GameState.I;
            if (p == null || gs == null) return;
            if (mode == Mode.Sleep && Friend) mode = Mode.Follow;   // after loading a save

            // riding in the back of an engine vehicle
            var dv = p.driving;
            if (mode != Mode.Sleep && dv != null && dv.engine != null && dv.bedHalf != Vector3.zero)
            {
                if (mode != Mode.Ride || riding != dv)
                {
                    mode = Mode.Ride; riding = dv;
                    transform.SetParent(dv.transform, false);
                    transform.localPosition = new Vector3(dv.bedCenter.x + dv.bedHalf.x - 0.4f, dv.bedCenter.y - dv.bedHalf.y + 0.05f, -dv.bedHalf.z * 0.45f);
                    transform.localRotation = Quaternion.Euler(0, 90f, 0);
                    Sfx.Play("jump", 0.3f);
                }
                Pose(0f, 1f, 0f);
                float wind = Mathf.Clamp01(Mathf.Abs(dv.engine.Speed) / 12f);
                // ears stream back in the wind
                earL.localEulerAngles = new Vector3(55f * wind + Mathf.Sin(Time.time * 23f) * 14f * wind, 0, -20f);
                earR.localEulerAngles = new Vector3(55f * wind + Mathf.Sin(Time.time * 21f + 1f) * 14f * wind, 0, 20f);
                Wag(dt, 1.2f);
                return;
            }
            if (mode == Mode.Ride)
            {
                // hop out beside you
                transform.SetParent(null, true);
                var side = p.transform.position + (p.cam != null ? Vector3.ProjectOnPlane(p.cam.transform.right, Vector3.up).normalized : Vector3.right) * 1.4f;
                transform.position = Terra.At(side.x, side.z);
                mode = Mode.Follow; riding = null;
            }

            if (mode == Mode.Sleep)
            {
                transform.position = Terra.At(home.x, home.z);
                Pose(0f, 0f, 1f);
                tail.localEulerAngles = new Vector3(-15f, 35f, 0);
                if (Random.value < dt * 0.25f) FX.Puff(head.position + Vector3.up * 0.3f, "#FFF8EC");   // little z's
                return;
            }

            // where to go: a step behind you and to the side, or off to a rare tree it's caught the scent of
            var pp = p.transform.position;
            bool playerMoving = (pp - lastPlayer).sqrMagnitude > 0.0004f;
            lastPlayer = pp;
            stillT = playerMoving ? 0f : stillT + dt;
            Vector3 target;
            UpdateSniff(dt, gs, pp);
            // Cinderpeak's cone is too hot for paws: Biscuit waits by the fire at Cinder Camp (v0.18)
            bool hot = Volcano.I != null && Volcano.OnCone(pp) && mode != Mode.Sniff;
            if (hot && !hotTold) { hotTold = true; gs.Toast("Biscuit sits down by the fire at Cinder Camp. Too hot for paws"); }
            if (!hot && Terra.VolcanoR(pp.x, pp.z) > Terra.R_FOOT + 12f) hotTold = false;
            if (hot) target = Volcano.DogSpot;
            else if (mode == Mode.Sniff && sniffVines) target = Hollow.SniffSpot;
            else if (mode == Mode.Sniff && sniffAt != null)
            {
                var tp = sniffAt.transform.position;
                var back = pp - tp; back.y = 0;
                target = tp + (back.sqrMagnitude > 0.01f ? back.normalized : Vector3.forward) * 5f;
            }
            else
            {
                var cf = p.cam != null ? p.cam.transform.forward : Vector3.forward;
                var f = Quaternion.Euler(0, Mathf.Atan2(cf.x, cf.z) * Mathf.Rad2Deg, 0);
                target = pp + f * new Vector3(1.1f, 0, -1.8f);
            }
            var me = transform.position;
            var to = target - me; to.y = 0;
            float dist = to.magnitude;
            if (Vector3.Distance(me, hot ? target : pp) > 45f && mode != Mode.Sniff)
            {
                // you zipped or drove off: catch up out of sight
                var c = hot ? target : pp + new Vector3(1.5f, 0, -1.5f);
                transform.position = Terra.At(c.x, c.z);
                return;
            }
            float want = dist < 0.5f ? 0f : Mathf.Min(dist * 2.2f, dist > 8f ? 10.5f : 6.5f);
            speed = Mathf.MoveTowards(speed, want, dt * 18f);
            if (dist > 0.05f && speed > 0.05f)
            {
                var dir = to / dist;
                me += dir * Mathf.Min(speed * dt, dist);
                yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, dt * 420f);
            }
            else
            {
                // stopped: face you (or the tree)
                var look = (mode == Mode.Sniff && sniffAt != null ? sniffAt.transform.position : mode == Mode.Sniff && sniffVines ? Hollow.Mouth : pp) - me;
                if (look.sqrMagnitude > 0.01f) yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, dt * 200f);
            }
            me.y = Terra.H(me.x, me.z);
            transform.position = me;
            transform.rotation = Quaternion.Euler(0, yaw, 0);

            // body language
            float sit = speed < 0.3f && stillT > 2.5f ? 1f : 0f;
            float lie = speed < 0.3f && stillT > 30f && mode != Mode.Sniff ? 1f : 0f;
            Pose(Mathf.Clamp01(speed / 3f), sit * (1f - lie), lie);
            Wag(dt, mode == Mode.Sniff ? 2.2f : happyT > 0 ? 2.5f : speed > 0.5f ? 1.2f : lie > 0 ? 0.2f : 0.8f);
            if (lie > 0 && Random.value < dt * 0.2f) FX.Puff(head.position + Vector3.up * 0.3f, "#FFF8EC");
        }

        void UpdateSniff(float dt, GameState gs, Vector3 pp)
        {
            if (mode == Mode.Sniff)
            {
                sniffFor += dt;
                bool found = sniffVines ? gs.Has("seen_starfall") : sniffAt == null || sniffAt.felled || IsFound(gs, sniffAt);
                if (found || sniffFor > 45f || Vector3.Distance(pp, transform.position) > 60f)
                {
                    if (found && (sniffVines || sniffAt != null && !sniffAt.felled)) happyT = 3f;
                    mode = Mode.Follow; sniffAt = null; sniffVines = false; sniffT = Random.Range(40f, 70f);
                    return;
                }
                if (speed < 0.3f) { lookT -= dt; if (lookT <= 0) { lookT = 1.8f; Bark(); } }
                return;
            }
            sniffT -= dt;
            if (sniffT > 0) return;
            sniffT = 12f;
            // something smells odd behind the vines on the north hill (Starfall Hollow, v0.19)
            if (Hollow.I != null && !gs.Has("seen_starfall") && Vector3.Distance(Hollow.SniffSpot, pp) < 45f)
            {
                mode = Mode.Sniff; sniffAt = null; sniffVines = true; sniffFor = 0f; lookT = 0f;
                Bark();
                gs.Toast("Biscuit has caught a scent and runs off. Follow!");
                return;
            }
            if (!Features.On("oddities")) return;
            TreeRoot best = null; float bd = 48f;
            foreach (var t in Object.FindObjectsByType<OddityMarker>(FindObjectsSortMode.None))
            {
                var tr = t.GetComponent<TreeRoot>();
                if (tr == null || tr.felled || !tr.Grown || IsFound(gs, tr)) continue;
                float d = Vector3.Distance(tr.transform.position, pp);
                if (d < bd) { bd = d; best = tr; }
            }
            if (best == null) return;
            mode = Mode.Sniff; sniffAt = best; sniffFor = 0f; lookT = 0f;
            Bark();
            gs.Toast("Biscuit has caught a scent and runs off. Follow!");
        }

        static bool IsFound(GameState gs, TreeRoot t)
        {
            var o = Oddities.Get(t.odd);
            return o == null || gs.Has("odd_seen_" + o.key);
        }

        // run: 0 to 1 how fast the legs go; sit and lie: 0 to 1 blends into those poses
        void Pose(float run, float sit, float lie)
        {
            step += Time.deltaTime * (4f + run * 10f) * (run > 0.02f ? 1f : 0f);
            float swing = Mathf.Sin(step) * 38f * run;
            for (int i = 0; i < 4; i++)
            {
                bool rear = i >= 2;
                float a = (i == 0 || i == 3) ? swing : -swing;
                if (rear) a = Mathf.Lerp(a, -75f, sit);
                a = Mathf.Lerp(a, rear ? 85f : -85f, lie);   // a sploot: paws out front, back legs stretched behind
                legs[i].localEulerAngles = new Vector3(a, 0, 0);
            }
            float bob = Mathf.Abs(Mathf.Sin(step)) * 0.05f * run;
            body.localPosition = new Vector3(0, bob - 0.12f * sit - 0.27f * lie, 0);
            body.localEulerAngles = new Vector3(-22f * sit, 0, 0);
            head.localEulerAngles = new Vector3(lie * 18f + Mathf.Sin(Time.time * 1.3f) * 4f * (1f - lie), Mathf.Sin(Time.time * 0.7f) * 12f * (1f - run), happyT > 0 ? Mathf.Sin(Time.time * 3f) * 10f : 0f);
            float flop = Mathf.Sin(step * 2f) * 16f * run;
            earL.localEulerAngles = new Vector3(flop, 0, -12f - lie * 20f);
            earR.localEulerAngles = new Vector3(-flop, 0, 12f + lie * 20f);
        }

        void Wag(float dt, float k)
        {
            tail.localEulerAngles = new Vector3(28f + 12f * Mathf.Min(1f, k), Mathf.Sin(Time.time * (6f + 10f * k)) * 32f * Mathf.Min(1.4f, k), 0);
        }
    }
}
