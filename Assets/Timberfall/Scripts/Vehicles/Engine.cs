using UnityEngine;

namespace Timberfall
{
    // Engine vehicles: Clementine the old pickup, the Bramble flatbed and the mud tractor.
    // A real engine feel without Unity's WheelColliders: each wheel is a raycast spring (soft and
    // bouncy, so trucks wobble like the carts do), tyres grip sideways up to a friction limit, the
    // driven wheels push through a gearbox that shifts by itself, and the engine note follows the revs.
    // The Vehicle on the same object still handles cargo, straps, tipping and saving.
    public class Engine : MonoBehaviour
    {
        public enum Model { Pickup, Flatbed, Tractor }
        public Model model;
        public Vehicle v;
        public bool working = true;   // Clementine starts broken down until Bram fixes her
        public bool running;
        public int gear = 1;          // -1 is reverse
        public float rpm;             // 0 idle .. 1 redline
        public string title;

        float[] gearTop, gearForce;
        float revTop, revForce, k, c, rest, mu, maxSteer, brakeAccel, antiRoll;
        bool mudProof;
        Vector3[] attach; float[] radius, baseRadius, springLen; bool[] front, driven;
        Transform[] pivot, spinner;

        float steerAng, shiftT, puffT, crankT = -1f, flipT, steamT;
        float[] comp;
        Material lampOn, lampOff, brakeOn, brakeOff;
        bool braking;
        AudioSource hum;
        Light headLight;
        MeshRenderer[] lamps, brakes;
        GameObject brokenSign;
        Vector3 exhaust;
        readonly RaycastHit[] hits = new RaycastHit[12];

        public float Speed { get { return Vector3.Dot(Compat.GetVel(v.rb), transform.right); } }
        public int Kmh { get { return Mathf.RoundToInt(Mathf.Abs(Speed) * 3.6f); } }
        public string GearName { get { return gear < 0 ? "R" : gear.ToString(); } }
        public bool Cranking { get { return crankT >= 0; } }

        // ---------- building ----------
        public static Vehicle Create(Model m, Vector3 pos, float yaw)
        {
            string name = m == Model.Pickup ? "Clementine" : m == Model.Flatbed ? "Bramble flatbed" : "Mud tractor";
            var g = new GameObject(name);
            g.transform.position = pos;
            g.transform.eulerAngles = new Vector3(0, yaw, 0);
            var v = g.AddComponent<Vehicle>();
            NetId.Assign(g);
            v.ride = m == Model.Pickup ? Vehicle.Ride.Pickup : m == Model.Flatbed ? Vehicle.Ride.Flatbed : Vehicle.Ride.Tractor;
            v.rb = g.AddComponent<Rigidbody>();
            v.rb.interpolation = RigidbodyInterpolation.Interpolate;
            v.rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var e = g.AddComponent<Engine>();
            e.v = v; v.engine = e; e.model = m;
            e.title = m == Model.Pickup ? "Clementine" : m == Model.Flatbed ? "Bramble flatbed" : "mud tractor";
            if (m == Model.Pickup) e.BuildPickup();
            else if (m == Model.Flatbed) e.BuildFlatbed();
            else e.BuildTractor();
            v.rb.centerOfMass = new Vector3(m == Model.Tractor ? 0.2f : 0.15f, 0.5f, 0);
            Compat.SetDamping(v.rb, 0.02f, 0.8f);
            e.BuildStraps();
            e.hum = g.AddComponent<AudioSource>();
            e.hum.clip = Sfx.Clip("engine"); e.hum.loop = true; e.hum.playOnAwake = false;
            e.hum.spatialBlend = 0.55f; e.hum.minDistance = 6f; e.hum.maxDistance = 70f; e.hum.rolloffMode = AudioRolloffMode.Linear;
            e.hum.volume = 0f;
            return v;
        }

        GameObject Part(Vector3 size, string hex, Vector3 pos, bool solid = false, float metal = 0f)
        {
            var b = Shapes.Box(transform, size, Shapes.Mat(hex, metal, metal > 0 ? 0.5f : 0.12f), pos, Vector3.zero, solid);
            if (solid) v.Colliders.Add(b.GetComponent<Collider>());
            return b;
        }

        void Chassis(Vector3 size, Vector3 pos)
        {
            var b = Part(size, "#3E4045", pos, true);
            b.GetComponent<Collider>().sharedMaterial = Compat.Skid();   // if it ever scrapes the ground, it slides
        }

        GameObject Lamp(Vector3 pos, float r)
        {
            var l = Shapes.Cyl(transform, r, 0.1f, Shapes.Mat("#FFF2B0"), pos, new Vector3(0, 0, 90));
            return l;
        }

        void Wheels(Vector3[] at, float[] r, bool[] isFront, bool[] isDriven, string tire, string hub, float restLen)
        {
            int n = at.Length;
            attach = at; radius = r; baseRadius = (float[])r.Clone(); front = isFront; driven = isDriven; rest = restLen;
            springLen = new float[n]; pivot = new Transform[n]; spinner = new Transform[n];
            for (int i = 0; i < n; i++)
            {
                springLen[i] = rest;
                var p = new GameObject("Wheel").transform; p.SetParent(transform, false);
                p.localPosition = at[i] - Vector3.up * rest;
                var s = new GameObject("Spin").transform; s.SetParent(p, false);
                Shapes.Cyl(s, r[i], r[i] * 0.62f, Shapes.Mat(tire), Vector3.zero, new Vector3(90, 0, 0));
                Shapes.Cyl(s, r[i] * 0.5f, r[i] * 0.66f, Shapes.Mat(hub), Vector3.zero, new Vector3(90, 0, 0));
                Shapes.Box(s, new Vector3(r[i] * 0.85f, r[i] * 0.16f, r[i] * 0.7f), Shapes.Mat(hub), Vector3.zero);
                pivot[i] = p; spinner[i] = s;
            }
        }

        void BuildPickup()
        {
            const string body = "#E0702A", dark = "#B8521F", chrome = "#C9CDD0", inside = "#5A3A24";
            v.rb.mass = 950f;
            v.hx = 2.3f; v.hz = 1.0f; v.top = 0.95f;
            v.bedCenter = new Vector3(-1.3f, 1.65f, 0); v.bedHalf = new Vector3(1.05f, 0.75f, 0.95f);
            v.seatLocal = new Vector3(0.05f, 0.58f, 0.42f);
            Chassis(new Vector3(4.3f, 0.25f, 1.6f), new Vector3(0, 0.62f, 0));
            // the bed
            Part(new Vector3(1.95f, 0.12f, 1.8f), "#9C6B3E", new Vector3(-1.3f, 0.92f, 0), true);
            Part(new Vector3(1.95f, 0.5f, 0.1f), body, new Vector3(-1.3f, 1.2f, 0.9f), true);
            Part(new Vector3(1.95f, 0.5f, 0.1f), body, new Vector3(-1.3f, 1.2f, -0.9f), true);
            Part(new Vector3(0.1f, 0.5f, 1.8f), body, new Vector3(-2.25f, 1.2f, 0), true);
            Part(new Vector3(1.95f, 0.06f, 0.14f), dark, new Vector3(-1.3f, 1.47f, 0.9f));
            Part(new Vector3(1.95f, 0.06f, 0.14f), dark, new Vector3(-1.3f, 1.47f, -0.9f));
            // the cab: open windows, so you can see out in first person
            Part(new Vector3(0.1f, 1.0f, 1.9f), body, new Vector3(-0.33f, 1.45f, 0), true);
            Part(new Vector3(1.25f, 0.75f, 0.1f), body, new Vector3(0.28f, 1.15f, 0.92f), true);
            Part(new Vector3(1.25f, 0.75f, 0.1f), body, new Vector3(0.28f, 1.15f, -0.92f), true);
            Part(new Vector3(1.3f, 0.12f, 1.95f), body, new Vector3(0.25f, 2.72f, 0));
            Part(new Vector3(1.2f, 0.05f, 1.85f), "#F3E6CC", new Vector3(0.25f, 2.65f, 0));
            foreach (var z in new[] { 0.9f, -0.9f })
            {
                Part(new Vector3(0.1f, 1.2f, 0.1f), body, new Vector3(0.86f, 2.1f, z));
                Part(new Vector3(0.12f, 1.2f, 0.12f), body, new Vector3(-0.32f, 2.1f, z));
            }
            Part(new Vector3(0.08f, 0.12f, 1.85f), body, new Vector3(0.88f, 1.58f, 0));
            Part(new Vector3(0.3f, 0.28f, 1.7f), inside, new Vector3(0.75f, 1.52f, 0));
            Shapes.Cyl(transform, 0.17f, 0.04f, Shapes.Mat("#2E2A28"), new Vector3(0.55f, 1.78f, 0.42f), new Vector3(0, 0, 60));
            Part(new Vector3(0.5f, 0.16f, 1.6f), "#7A4E2D", new Vector3(0.02f, 0.98f, 0));
            Part(new Vector3(0.12f, 0.55f, 1.6f), "#7A4E2D", new Vector3(-0.22f, 1.3f, 0));
            // hood, grille, bumpers and fenders
            Part(new Vector3(1.4f, 0.62f, 1.6f), body, new Vector3(1.6f, 1.15f, 0), true);
            Part(new Vector3(0.3f, 0.5f, 1.45f), body, new Vector3(2.35f, 1.08f, 0));
            Part(new Vector3(1.3f, 0.04f, 0.06f), dark, new Vector3(1.6f, 1.47f, 0));
            Part(new Vector3(0.06f, 0.42f, 0.8f), chrome, new Vector3(2.52f, 1.05f, 0), false, 0.6f);
            for (int i = 0; i < 4; i++) Part(new Vector3(0.07f, 0.04f, 0.74f), "#5D6167", new Vector3(2.53f, 0.9f + i * 0.1f, 0));
            Part(new Vector3(0.14f, 0.16f, 1.95f), chrome, new Vector3(2.58f, 0.78f, 0), true, 0.6f);
            Part(new Vector3(0.14f, 0.16f, 1.9f), chrome, new Vector3(-2.33f, 0.76f, 0), false, 0.6f);
            foreach (var z in new[] { 1f, -1f })
            {
                Part(new Vector3(1.05f, 0.14f, 0.36f), dark, new Vector3(1.45f, 1.03f, z * 0.93f));
                Part(new Vector3(0.75f, 0.12f, 0.34f), dark, new Vector3(1.45f, 1.14f, z * 0.93f));
                Part(new Vector3(1.0f, 0.14f, 0.3f), dark, new Vector3(-1.35f, 1.03f, z * 1.0f));
                Part(new Vector3(1.2f, 0.06f, 0.22f), "#5D6167", new Vector3(0.3f, 0.7f, z * 0.98f));
            }
            lamps = new[] { Lamp(new Vector3(2.32f, 1.43f, 0.6f), 0.14f).GetComponent<MeshRenderer>(), Lamp(new Vector3(2.32f, 1.43f, -0.6f), 0.14f).GetComponent<MeshRenderer>() };
            brakes = new[] { Part(new Vector3(0.06f, 0.14f, 0.2f), "#8E2A20", new Vector3(-2.31f, 1.22f, 0.72f)).GetComponent<MeshRenderer>(), Part(new Vector3(0.06f, 0.14f, 0.2f), "#8E2A20", new Vector3(-2.31f, 1.22f, -0.72f)).GetComponent<MeshRenderer>() };
            Shapes.Text(transform, "CLEMENTINE", new Vector3(-2.31f, 1.16f, 0), 0.17f, Shapes.Hex("#FFF4E0"), 90f);
            Shapes.Cyl(transform, 0.05f, 0.3f, Shapes.Mat("#5D6167", 0.5f, 0.4f), new Vector3(-2.2f, 0.52f, -0.62f), new Vector3(0, 0, 90));
            exhaust = new Vector3(-2.45f, 0.52f, -0.62f);
            Wheels(new[] { new Vector3(1.45f, 0.83f, 0.92f), new Vector3(1.45f, 0.83f, -0.92f), new Vector3(-1.35f, 0.83f, 0.92f), new Vector3(-1.35f, 0.83f, -0.92f) },
                new[] { 0.45f, 0.45f, 0.45f, 0.45f }, new[] { true, true, false, false }, new[] { false, false, true, true }, "#2E2A28", "#F3E6CC", 0.5f);
            k = 20000f; c = 1700f; mu = 1.2f; maxSteer = 34f; brakeAccel = 7f; antiRoll = 9000f;
            gearTop = new[] { 6.5f, 11f, 15.5f }; gearForce = new[] { 5600f, 4300f, 3300f }; revTop = 4.5f; revForce = 3600f;
            HeadLight(new Vector3(2.5f, 1.35f, 0));
        }

        void BuildFlatbed()
        {
            const string body = "#3F8F8A", dark = "#2E6E6A", chrome = "#C9CDD0", inside = "#4A3426";
            v.rb.mass = 1500f;
            v.hx = 2.9f; v.hz = 1.1f; v.top = 1.1f;
            v.bedCenter = new Vector3(-1.55f, 1.85f, 0); v.bedHalf = new Vector3(1.45f, 0.85f, 1.05f);
            v.seatLocal = new Vector3(0.5f, 0.75f, 0.45f);
            Chassis(new Vector3(5.4f, 0.3f, 1.7f), new Vector3(0, 0.75f, 0));
            Part(new Vector3(2.8f, 0.14f, 2.1f), "#8C5A33", new Vector3(-1.55f, 1.05f, 0), true);
            for (int i = 0; i < 4; i++)
                foreach (var z in new[] { 1f, -1f })
                    Part(new Vector3(0.1f, 0.85f, 0.1f), "#7A4E2D", new Vector3(-2.85f + i * 0.86f, 1.5f, z * 1.0f), true);
            Part(new Vector3(2.8f, 0.1f, 0.08f), "#7A4E2D", new Vector3(-1.55f, 1.86f, 1.0f), true);
            Part(new Vector3(2.8f, 0.1f, 0.08f), "#7A4E2D", new Vector3(-1.55f, 1.86f, -1.0f), true);
            Part(new Vector3(0.1f, 0.85f, 2.1f), "#7A4E2D", new Vector3(-0.12f, 1.5f, 0), true);
            // cab
            Part(new Vector3(0.1f, 1.1f, 2.0f), body, new Vector3(0, 1.6f, 0), true);
            Part(new Vector3(1.3f, 0.75f, 0.1f), body, new Vector3(0.68f, 1.3f, 0.97f), true);
            Part(new Vector3(1.3f, 0.75f, 0.1f), body, new Vector3(0.68f, 1.3f, -0.97f), true);
            Part(new Vector3(1.4f, 0.12f, 2.05f), body, new Vector3(0.65f, 2.9f, 0));
            foreach (var z in new[] { 0.95f, -0.95f })
            {
                Part(new Vector3(0.1f, 1.25f, 0.1f), body, new Vector3(1.3f, 2.28f, z));
                Part(new Vector3(0.12f, 1.25f, 0.12f), body, new Vector3(0.02f, 2.28f, z));
            }
            Part(new Vector3(0.3f, 0.28f, 1.8f), inside, new Vector3(1.18f, 1.68f, 0));
            Shapes.Cyl(transform, 0.18f, 0.04f, Shapes.Mat("#2E2A28"), new Vector3(1.0f, 1.94f, 0.45f), new Vector3(0, 0, 60));
            Part(new Vector3(0.5f, 0.16f, 1.7f), "#7A4E2D", new Vector3(0.5f, 1.12f, 0));
            Part(new Vector3(0.12f, 0.55f, 1.7f), "#7A4E2D", new Vector3(0.24f, 1.45f, 0));
            Part(new Vector3(1.5f, 0.8f, 1.7f), body, new Vector3(2.05f, 1.3f, 0), true);
            Part(new Vector3(0.08f, 0.6f, 1.1f), chrome, new Vector3(2.82f, 1.2f, 0), false, 0.6f);
            Part(new Vector3(0.16f, 0.2f, 2.1f), chrome, new Vector3(2.9f, 0.85f, 0), true, 0.6f);
            foreach (var z in new[] { 1f, -1f })
            {
                Part(new Vector3(1.2f, 0.16f, 0.4f), dark, new Vector3(1.85f, 1.12f, z * 1.0f));
                Part(new Vector3(1.4f, 0.16f, 0.36f), dark, new Vector3(-1.75f, 1.0f, z * 1.08f));
            }
            lamps = new[] { Lamp(new Vector3(2.82f, 1.55f, 0.65f), 0.16f).GetComponent<MeshRenderer>(), Lamp(new Vector3(2.82f, 1.55f, -0.65f), 0.16f).GetComponent<MeshRenderer>() };
            brakes = new[] { Part(new Vector3(0.06f, 0.14f, 0.2f), "#8E2A20", new Vector3(-2.97f, 1.0f, 0.8f)).GetComponent<MeshRenderer>(), Part(new Vector3(0.06f, 0.14f, 0.2f), "#8E2A20", new Vector3(-2.97f, 1.0f, -0.8f)).GetComponent<MeshRenderer>() };
            Shapes.Cyl(transform, 0.06f, 0.9f, Shapes.Mat("#5D6167", 0.5f, 0.4f), new Vector3(0.1f, 2.4f, -1.05f), Vector3.zero);
            exhaust = new Vector3(0.1f, 2.9f, -1.05f);
            Wheels(new[] { new Vector3(1.85f, 0.93f, 1.0f), new Vector3(1.85f, 0.93f, -1.0f), new Vector3(-1.75f, 0.93f, 1.0f), new Vector3(-1.75f, 0.93f, -1.0f) },
                new[] { 0.5f, 0.5f, 0.5f, 0.5f }, new[] { true, true, false, false }, new[] { false, false, true, true }, "#2E2A28", "#E0A23B", 0.55f);
            k = 30000f; c = 2400f; mu = 1.2f; maxSteer = 30f; brakeAccel = 6.5f; antiRoll = 14000f;
            gearTop = new[] { 6.5f, 12f, 17f }; gearForce = new[] { 9000f, 7000f, 5400f }; revTop = 4.5f; revForce = 5500f;
            HeadLight(new Vector3(2.9f, 1.5f, 0));
        }

        void BuildTractor()
        {
            const string body = "#4F8F3A", dark = "#3F7A2E", rim = "#E0A23B";
            v.rb.mass = 1200f;
            v.hx = 2.0f; v.hz = 1.1f; v.top = 1.3f;
            v.bedCenter = new Vector3(-1.75f, 1.75f, 0); v.bedHalf = new Vector3(0.55f, 0.6f, 0.9f);
            v.seatLocal = new Vector3(-0.55f, 1.1f, 0);
            Chassis(new Vector3(3.2f, 0.35f, 1.1f), new Vector3(0.2f, 0.85f, 0));
            Part(new Vector3(1.9f, 0.8f, 1.0f), body, new Vector3(0.75f, 1.35f, 0), true);
            Part(new Vector3(1.7f, 0.06f, 0.06f), dark, new Vector3(0.75f, 1.76f, 0));
            Part(new Vector3(0.08f, 0.6f, 0.8f), "#2E2A28", new Vector3(1.72f, 1.3f, 0));
            // open cab: a seat, a wheel and a canopy on four posts
            Part(new Vector3(0.55f, 0.16f, 0.8f), "#2E2A28", new Vector3(-0.55f, 1.45f, 0));
            Part(new Vector3(0.12f, 0.6f, 0.8f), "#2E2A28", new Vector3(-0.82f, 1.75f, 0));
            Part(new Vector3(1.0f, 0.5f, 1.3f), dark, new Vector3(-0.55f, 1.12f, 0), true);
            Shapes.Cyl(transform, 0.2f, 0.04f, Shapes.Mat("#2E2A28"), new Vector3(-0.05f, 2.0f, 0), new Vector3(0, 0, 55));
            Part(new Vector3(0.06f, 0.5f, 0.06f), "#2E2A28", new Vector3(0.05f, 1.75f, 0));
            foreach (var x in new[] { 0.2f, -1.15f })
                foreach (var z in new[] { 0.6f, -0.6f })
                    Part(new Vector3(0.07f, 1.9f, 0.07f), "#45484C", new Vector3(x, 2.3f, z));
            Part(new Vector3(1.6f, 0.1f, 1.5f), "#E0A23B", new Vector3(-0.47f, 3.27f, 0));
            Shapes.Cyl(transform, 0.07f, 1.0f, Shapes.Mat("#45484C", 0.5f, 0.4f), new Vector3(1.2f, 2.1f, 0.3f), Vector3.zero);
            exhaust = new Vector3(1.2f, 2.65f, 0.3f);
            // rear rack and hitch
            Part(new Vector3(1.1f, 0.1f, 1.7f), "#8C5A33", new Vector3(-1.75f, 1.15f, 0), true);
            Part(new Vector3(0.1f, 0.55f, 1.7f), "#7A4E2D", new Vector3(-2.3f, 1.45f, 0), true);
            foreach (var z in new[] { 1f, -1f })
            {
                Part(new Vector3(1.1f, 0.55f, 0.1f), "#7A4E2D", new Vector3(-1.75f, 1.45f, z * 0.85f), true);
                Part(new Vector3(1.3f, 0.12f, 0.5f), dark, new Vector3(-0.9f, 1.95f, z * 1.12f));
                Part(new Vector3(0.6f, 0.1f, 0.3f), dark, new Vector3(1.4f, 1.05f, z * 0.85f));
            }
            lamps = new[] { Lamp(new Vector3(1.75f, 1.6f, 0.35f), 0.11f).GetComponent<MeshRenderer>(), Lamp(new Vector3(1.75f, 1.6f, -0.35f), 0.11f).GetComponent<MeshRenderer>() };
            brakes = new[] { Part(new Vector3(0.06f, 0.12f, 0.16f), "#8E2A20", new Vector3(-2.36f, 1.55f, 0.7f)).GetComponent<MeshRenderer>(), Part(new Vector3(0.06f, 0.12f, 0.16f), "#8E2A20", new Vector3(-2.36f, 1.55f, -0.7f)).GetComponent<MeshRenderer>() };
            Wheels(new[] { new Vector3(1.35f, 0.73f, 0.8f), new Vector3(1.35f, 0.73f, -0.8f), new Vector3(-0.9f, 1.08f, 1.0f), new Vector3(-0.9f, 1.08f, -1.0f) },
                new[] { 0.45f, 0.45f, 0.8f, 0.8f }, new[] { true, true, false, false }, new[] { false, false, true, true }, "#2E2A28", rim, 0.4f);
            k = 24000f; c = 1900f; mu = 1.35f; maxSteer = 36f; brakeAccel = 6f; antiRoll = 10000f;
            gearTop = new[] { 4.5f, 8.5f }; gearForce = new[] { 9000f, 6500f }; revTop = 3.5f; revForce = 5000f;
            mudProof = true;
            HeadLight(new Vector3(1.8f, 1.6f, 0));
        }

        void HeadLight(Vector3 at)
        {
            var g = new GameObject("Headlights"); g.transform.SetParent(transform, false);
            g.transform.localPosition = at; g.transform.localEulerAngles = new Vector3(9f, 90f, 0);
            headLight = g.AddComponent<Light>();
            headLight.type = LightType.Spot; headLight.spotAngle = 72f; headLight.range = 34f; headLight.intensity = 2.6f;
            headLight.color = Shapes.Hex("#FFE2A8"); headLight.shadows = LightShadows.None; headLight.enabled = false;
        }

        void BuildStraps()
        {
            var sv = new GameObject("Straps"); sv.transform.SetParent(transform, false); sv.SetActive(false);
            var orange = Shapes.Mat("#D9772B");
            var bc = v.bedCenter; var bh = v.bedHalf;
            float floor = bc.y - bh.y;
            for (int s = -1; s <= 1; s += 2)
            {
                float sx = bc.x + s * bh.x * 0.5f;
                Shapes.Box(sv.transform, new Vector3(0.14f, 0.06f, bh.z * 2 + 0.3f), orange, new Vector3(sx, floor + 1.25f, 0));
                Shapes.Box(sv.transform, new Vector3(0.14f, 1.3f, 0.06f), orange, new Vector3(sx, floor + 0.62f, bh.z + 0.13f));
                Shapes.Box(sv.transform, new Vector3(0.14f, 1.3f, 0.06f), orange, new Vector3(sx, floor + 0.62f, -bh.z - 0.13f));
            }
            v.strapVis = sv;
        }

        // ---------- broken down, and fixed up ----------
        public void SetBroken(bool broken)
        {
            working = !broken;
            if (broken)
            {
                radius[0] = baseRadius[0] * 0.55f;   // a flat front tyre
                pivot[0].localScale = new Vector3(1f, 0.6f, 1f);
                if (brokenSign == null)
                    brokenSign = Shapes.Sign(transform, "CLEMENTINE\nneeds fixing", new Vector3(1.55f, 1.85f, 0), 90f, 1.7f, 0.66f);
            }
            else
            {
                radius[0] = baseRadius[0];
                pivot[0].localScale = Vector3.one;
                if (brokenSign != null) Destroy(brokenSign);
                brokenSign = null;
            }
        }

        public void Repair()
        {
            SetBroken(false);
            for (int i = 0; i < 5; i++) FX.Puff(transform.TransformPoint(2.2f, 1.6f, Random.Range(-0.5f, 0.5f)), "#FFFFFF");
            v.rb.WakeUp();
        }

        // ---------- driver ----------
        public bool StartUp()
        {
            if (!working) return false;
            crankT = 0.9f; running = false;
            Sfx.Play("crank", 0.8f);
            return true;
        }

        public void Shutdown()
        {
            running = false; crankT = -1f;
            v.throttle = 0; v.steer = 0; v.brake = false;
        }

        public void Honk() { Sfx.Play("horn", 0.9f); }

        // ---------- physics ----------
        bool Cast(Vector3 from, Vector3 dir, float len, out RaycastHit best)
        {
            best = default(RaycastHit);
            float bd = float.MaxValue; bool ok = false;
            int n = Physics.RaycastNonAlloc(from, dir, hits, len, ~(1 << 2), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = hits[i];
                if (h.distance >= bd) continue;
                if (h.collider.attachedRigidbody == v.rb || h.collider.transform.IsChildOf(transform)) continue;
                best = h; bd = h.distance; ok = true;
            }
            return ok;
        }

        void FixedUpdate()
        {
            var rb = v.rb;
            float dt = Time.fixedDeltaTime;
            bool drivenNow = v.driver != null && running;
            float thr = drivenNow ? v.throttle : 0f, st = v.driver != null ? v.steer : 0f;
            float spd = Speed;
            float grip = mudProof ? 1f : PlankMat.Grip(transform.position);
            float ice = Terra.OnIce(transform.position) ? 0.12f : 1f;   // the frozen lake (v0.21): tyres barely bite

            // gearbox: shifts up near the top of each gear, down when it slows
            if (shiftT > 0) shiftT -= dt;
            if (thr > 0 && spd > -0.6f && gear < 1) gear = 1;
            if (thr < 0 && spd < 0.6f) gear = -1;
            if (thr >= 0 && gear < 0 && spd > -0.3f) gear = 1;
            if (gear > 0)
            {
                float top = gearTop[gear - 1];
                if (spd > top * 0.93f && gear < gearTop.Length && shiftT <= 0) { gear++; shiftT = 0.35f; Sfx.Play("clunk", 0.25f); }
                else if (gear > 1 && spd < gearTop[gear - 2] * 0.55f) { gear--; shiftT = 0.15f; }
            }
            float rpmT;
            if (!running) rpmT = 0f;
            else if (gear < 0) rpmT = 0.2f + 0.6f * Mathf.Clamp01(-spd / revTop) + (thr < 0 ? 0.1f : 0f);
            else
            {
                float lo = gear > 1 ? gearTop[gear - 2] * 0.5f : 0f, hi = gearTop[gear - 1];
                rpmT = 0.15f + 0.85f * Mathf.Clamp01((spd - lo) / Mathf.Max(0.1f, hi - lo));
                if (thr > 0) rpmT = Mathf.Max(rpmT, 0.35f);
            }
            rpm = Mathf.MoveTowards(rpm, rpmT, dt * (rpmT > rpm ? 2.5f : 3.5f));

            // what the driver asks for
            float driveF = 0f; braking = false;
            if (drivenNow && thr > 0 && spd < -0.6f) braking = true;
            else if (drivenNow && thr < 0 && spd > 0.6f) braking = true;
            else if (drivenNow && thr > 0 && gear > 0)
            {
                float top = gearTop[gear - 1] * Mathf.Lerp(0.45f, 1f, grip);
                driveF = gearForce[gear - 1] * thr * (spd < top ? 1f : 0f) * (shiftT > 0 ? 0.15f : 1f) * grip * grip;
            }
            else if (drivenNow && thr < 0 && gear < 0) driveF = -revForce * (spd > -revTop * grip ? 1f : 0f) * grip;
            bool hand = v.driver == null || !running || v.brake;
            bool hold = drivenNow && thr == 0 && Mathf.Abs(spd) < 0.4f;   // hill hold, so it doesn't creep
            if (v.brake && drivenNow) braking = true;

            int n = attach.Length, drivenCount = 0;
            for (int i = 0; i < n; i++) if (driven[i]) drivenCount++;
            float steerMax = Mathf.Lerp(maxSteer, maxSteer * 0.35f, Mathf.Clamp01(Mathf.Abs(spd) / 15f));
            steerAng = Mathf.MoveTowards(steerAng, st * steerMax, dt * 120f);
            var up = transform.up;
            float wheelMass = rb.mass / n;
            float latK = wheelMass / dt * 0.5f;
            var gW = Physics.gravity * wheelMass;   // tyres hold against the slope like static friction does
            if (comp == null || comp.Length != n) comp = new float[n];
            for (int i = 0; i < n; i++)
            {
                var a = transform.TransformPoint(attach[i]);
                RaycastHit h;
                if (!Cast(a, -up, rest + radius[i], out h)) { springLen[i] = Mathf.MoveTowards(springLen[i], rest, dt * 3f); comp[i] = 0; continue; }
                float len = Mathf.Max(0f, h.distance - radius[i]);
                springLen[i] = len;
                comp[i] = rest - len;
                var pv = rb.GetPointVelocity(a);
                float fs = comp[i] * k - Vector3.Dot(pv, up) * c;
                if (len < 0.06f) fs += (0.06f - len) * k * 5f;   // bump stop
                if (fs < 0) fs = 0;
                rb.AddForceAtPosition(up * fs, a);

                var fwd = transform.right;
                if (front[i]) fwd = Quaternion.AngleAxis(steerAng, up) * fwd;
                fwd = Vector3.ProjectOnPlane(fwd, h.normal).normalized;
                var side = Vector3.Cross(h.normal, fwd);
                var cv = rb.GetPointVelocity(h.point);
                float vs = Vector3.Dot(cv, side), vf = Vector3.Dot(cv, fwd);
                float lat = -vs * latK * (hand && drivenNow && !front[i] && v.brake ? 0.3f : 1f) - Vector3.Dot(gW, side);
                float lon = -vf * 35f;                                    // rolling resistance
                if (drivenNow && thr == 0 && !hold) lon += -vf * 140f;     // engine braking when you let go
                if (driven[i] && drivenCount > 0) lon += driveF / drivenCount;
                if (braking) lon += -Mathf.Sign(vf) * Mathf.Min(Mathf.Abs(vf) * latK, rb.mass * brakeAccel / n);
                if (!drivenNow || hold) lon = -vf * latK - Vector3.Dot(gW, fwd);   // parked: wheels locked
                float maxF = mu * Mathf.Max(fs, wheelMass * 4f) * Mathf.Lerp(0.6f, 1f, grip) * ice;
                float tot = Mathf.Sqrt(lat * lat + lon * lon);
                if (tot > maxF) { lat *= maxF / tot; lon *= maxF / tot; }
                rb.AddForceAtPosition(side * lat + fwd * lon, h.point + up * radius[i] * 0.85f);
            }
            // anti-roll bars between left and right wheels
            for (int i = 0; i + 1 < n; i += 2)
            {
                float d = (comp[i] - comp[i + 1]) * antiRoll;
                if (comp[i] > 0) rb.AddForceAtPosition(-up * d, transform.TransformPoint(attach[i]));
                if (comp[i + 1] > 0) rb.AddForceAtPosition(up * d, transform.TransformPoint(attach[i + 1]));
            }

            // gates, the same as the carts: closed areas push you back gently
            var vel = Compat.GetVel(rb);
            var gs = GameState.I;
            bool pushed = false;
            if (!GateArm.BogOpen && transform.position.z < Terra.BOGZ + 3f && transform.position.x < Terra.PASS && vel.z < 0) { vel.z = 2f; pushed = true; }
            if (gs != null && gs.Rank < 1 && transform.position.x < Terra.GATE + 3f && vel.x < 0) { vel.x = 2f; pushed = true; }
            if (!Terra.CinderOpen && transform.position.x > Terra.PASS - 3f && vel.x > 0) { vel.x = -2f; pushed = true; }
            if (!Terra.PuffOpen && transform.position.z > Terra.PUFFZ - 3f && transform.position.x < Terra.EastX && vel.z > 0) { vel.z = -2f; pushed = true; }
            if (!Terra.FrostOpen && transform.position.z > Terra.FROSTZ - 3f && transform.position.x < Terra.EastX && vel.z > 0) { vel.z = -2f; pushed = true; }
            if (pushed) Compat.SetVel(rb, vel);

            // a gentle hand that rights a tipped truck, and a reset if it lands on its roof
            float tilt = Vector3.Angle(up, Vector3.up);
            if (tilt > 50f) rb.AddTorque(Vector3.Cross(up, Vector3.up) * rb.mass * 18f);
            flipT = tilt > 75f && rb.angularVelocity.magnitude < 1.5f ? flipT + dt : 0f;
            if (flipT > 2.5f)
            {
                flipT = 0;
                var p = transform.position;
                rb.position = new Vector3(p.x, Terra.H(p.x, p.z) + 1.2f, p.z);
                rb.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
                Compat.SetVel(rb, Vector3.zero); rb.angularVelocity = Vector3.zero;
                if (gs != null) gs.Toast("Bram's crane set " + (model == Model.Pickup ? "Clementine" : "it") + " back on its wheels");
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float spd = Speed;
            // starting up
            if (crankT >= 0)
            {
                crankT -= dt;
                if (crankT < 0)
                {
                    running = v.driver != null;
                    if (running) { for (int i = 0; i < 3; i++) FX.Puff(transform.TransformPoint(exhaust), "#B9B4AC"); }
                }
            }
            // wheels
            for (int i = 0; i < pivot.Length; i++)
            {
                pivot[i].localPosition = attach[i] - Vector3.up * springLen[i];
                pivot[i].localRotation = front[i] ? Quaternion.Euler(0, steerAng, 0) : Quaternion.identity;
                spinner[i].Rotate(0, 0, -spd / Mathf.Max(0.2f, baseRadius[i]) * Mathf.Rad2Deg * dt, Space.Self);
            }
            // sound
            if (hum != null)
            {
                float vol = running ? 0.3f + Mathf.Abs(v.throttle) * 0.25f : 0f;
                hum.volume = Mathf.MoveTowards(hum.volume, vol, dt * 1.5f);
                hum.pitch = 0.6f + rpm * 1.3f + (model == Model.Tractor ? -0.12f : model == Model.Flatbed ? -0.06f : 0f);
                if (hum.volume > 0.001f && !hum.isPlaying) hum.Play();
                if (hum.volume <= 0.001f && hum.isPlaying) hum.Stop();
            }
            // exhaust puffs, steam when broken
            if (running)
            {
                puffT -= dt;
                if (puffT <= 0) { puffT = v.throttle > 0 ? 0.13f : 0.35f; FX.Puff(transform.TransformPoint(exhaust), v.throttle > 0 && rpm < 0.5f ? "#9E9890" : "#D9D4CC"); }
            }
            if (!working)
            {
                steamT -= dt;
                if (steamT <= 0) { steamT = 1.6f; FX.Puff(transform.TransformPoint(2.3f, 1.5f, 0), "#FFFFFF"); }
            }
            // lights
            bool dark = DayNight.I != null && DayNight.I.Daylight < 0.55f;
            if (headLight != null) headLight.enabled = running && dark;
            if (lampOn == null) { lampOn = Shapes.Glow("#FFF2B0", 2.2f); lampOff = Shapes.Mat("#FFF2B0"); brakeOn = Shapes.Glow("#FF4A3A", 2f); brakeOff = Shapes.Mat("#8E2A20"); }
            var lm = running && dark ? lampOn : lampOff;
            var bm = running && (braking || v.brake) ? brakeOn : brakeOff;
            if (lamps != null) foreach (var l in lamps) if (l.sharedMaterial != lm) l.sharedMaterial = lm;
            if (brakes != null) foreach (var b in brakes) if (b.sharedMaterial != bm) b.sharedMaterial = bm;
            if (transform.position.y < -20f) v.Place(Terra.At(transform.position.x, Terra.RZ(transform.position.x)) + Vector3.up * 2f, Quaternion.Euler(0, transform.eulerAngles.y, 0));
        }
    }
}
