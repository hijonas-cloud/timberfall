using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // Handcart (pull with F) and ox wagon (drive with E). Real physics bodies with soft,
    // wobbly handling: loads slide and spill on sharp turns unless you strap them.
    public class Vehicle : MonoBehaviour
    {
        public enum Ride { Cart, Wagon, Trailer, Pickup, Flatbed, Tractor }
        public Ride ride;
        public Engine engine;     // set on trucks and the tractor (see Engine.cs), which drive themselves
        public bool brake;        // Space while driving
        public Vector3 bedCenter, bedHalf;   // where cargo sits, if not the whole body
        public bool isWagon, isTrailer;
        public Vehicle towedBy;   // a trailer follows the wagon's hitch
        public float hx, hz, top;
        public Rigidbody rb;
        public Player puller, driver;
        public bool strapped;
        public float throttle, steer;
        public readonly List<Collider> Colliders = new List<Collider>();
        readonly List<Transform> wheels = new List<Transform>();
        readonly List<WoodPiece> straps = new List<WoodPiece>();
        Transform[] oxLegs;
        public GameObject strapVis;
        public Vector3 seatLocal;
        bool tipping;

        public string Title { get { return engine != null ? engine.title : isWagon ? "ox wagon" : isTrailer ? "log trailer" : "handcart"; } }
        public bool Drivable { get { return isWagon || engine != null; } }
        public float ForwardSpeed { get { return Vector3.Dot(Compat.GetVel(rb), transform.right); } }

        public static Vehicle Create(bool wagon, Vector3 pos, float yaw, bool trailer = false)
        {
            var g = new GameObject(wagon ? "Ox wagon" : trailer ? "Log trailer" : "Handcart");
            g.transform.position = pos;
            g.transform.eulerAngles = new Vector3(0, yaw, 0);
            var v = g.AddComponent<Vehicle>();
            NetId.Assign(g);
            v.isWagon = wagon; v.isTrailer = trailer && !wagon;
            v.ride = wagon ? Ride.Wagon : v.isTrailer ? Ride.Trailer : Ride.Cart;
            v.rb = g.AddComponent<Rigidbody>();
            v.rb.interpolation = RigidbodyInterpolation.Interpolate;
            var t = g.transform;
            var red = Shapes.Mat(wagon ? "#B5503A" : trailer ? "#5E8C6A" : "#9C6B3E");
            var dark = Shapes.Mat("#7A4E2D");
            float wr;
            if (!wagon)
            {
                v.hx = 1.8f; v.hz = 0.9f; v.top = 1.15f; wr = 0.55f;
                v.rb.mass = 120f;
                v.Solid(Shapes.Box(t, new Vector3(3.6f, 0.5f, 1.8f), red, new Vector3(0, 0.9f, 0), Vector3.zero, true));
                v.Solid(Shapes.Box(t, new Vector3(3.6f, 0.45f, 0.1f), dark, new Vector3(0, 1.35f, 0.92f), Vector3.zero, true));
                v.Solid(Shapes.Box(t, new Vector3(3.6f, 0.45f, 0.1f), dark, new Vector3(0, 1.35f, -0.92f), Vector3.zero, true));
                v.Solid(Shapes.Box(t, new Vector3(0.1f, 0.3f, 1.8f), dark, new Vector3(-1.8f, 1.3f, 0), Vector3.zero, true));
                Shapes.Box(t, new Vector3(1.8f, 0.12f, 0.12f), Shapes.Mat("#5A3A24"), new Vector3(2.6f, 0.95f, 0));
                Shapes.Box(t, new Vector3(0.12f, 0.12f, 0.9f), Shapes.Mat("#5A3A24"), new Vector3(3.45f, 0.95f, 0));
                foreach (var p in new[] { new Vector2(-1.2f, 0.95f), new Vector2(1.2f, 0.95f), new Vector2(-1.2f, -0.95f), new Vector2(1.2f, -0.95f) }) v.Wheel(t, wr, p.x, p.y);
                v.Skid(new Vector3(3.2f, 0.3f, 1.8f));
            }
            else
            {
                v.hx = 2.5f; v.hz = 1.2f; v.top = 1.35f; wr = 0.75f;
                v.rb.mass = 700f;
                v.Solid(Shapes.Box(t, new Vector3(5f, 0.4f, 2.4f), red, new Vector3(0, 1.15f, 0), Vector3.zero, true));
                v.Solid(Shapes.Box(t, new Vector3(5f, 0.5f, 0.12f), dark, new Vector3(0, 1.6f, 1.25f), Vector3.zero, true));
                v.Solid(Shapes.Box(t, new Vector3(5f, 0.5f, 0.12f), dark, new Vector3(0, 1.6f, -1.25f), Vector3.zero, true));
                v.Solid(Shapes.Box(t, new Vector3(0.12f, 0.8f, 2.5f), dark, new Vector3(-2.5f, 1.7f, 0), Vector3.zero, true));
                v.Solid(Shapes.Box(t, new Vector3(0.12f, 1.1f, 2.5f), dark, new Vector3(2.5f, 1.85f, 0), Vector3.zero, true));
                Shapes.Box(t, new Vector3(0.8f, 0.2f, 1.6f), Shapes.Mat("#5A3A24"), new Vector3(2.1f, 2.1f, 0));
                v.seatLocal = new Vector3(2.1f, 2.2f, 0);
                foreach (var p in new[] { new Vector2(-1.7f, 1.35f), new Vector2(1.7f, 1.35f), new Vector2(-1.7f, -1.35f), new Vector2(1.7f, -1.35f) }) v.Wheel(t, wr, p.x, p.y);
                Shapes.Box(t, new Vector3(2.2f, 0.12f, 0.12f), Shapes.Mat("#5A3A24"), new Vector3(3.6f, 1.1f, 0.5f));
                Shapes.Box(t, new Vector3(2.2f, 0.12f, 0.12f), Shapes.Mat("#5A3A24"), new Vector3(3.6f, 1.1f, -0.5f));
                // the ox
                var ox = new GameObject("Ox").transform; ox.SetParent(t, false); ox.localPosition = new Vector3(4.9f, 0, 0);
                var om = Shapes.Mat("#8A5A3C"); var oc = Shapes.Mat("#E9D9BC");
                v.Solid(Shapes.Box(ox, new Vector3(2.2f, 1.2f, 1.1f), om, new Vector3(0, 1.55f, 0), Vector3.zero, true));
                Shapes.Box(ox, new Vector3(0.8f, 0.8f, 0.8f), om, new Vector3(1.3f, 1.8f, 0));
                Shapes.Box(ox, new Vector3(0.4f, 0.4f, 0.7f), oc, new Vector3(1.75f, 1.65f, 0));
                Shapes.Box(ox, new Vector3(0.1f, 0.45f, 0.1f), oc, new Vector3(1.3f, 2.35f, 0.38f), new Vector3(-25, 0, 0), false);
                Shapes.Box(ox, new Vector3(0.1f, 0.45f, 0.1f), oc, new Vector3(1.3f, 2.35f, -0.38f), new Vector3(25, 0, 0), false);
                Shapes.Box(ox, new Vector3(0.5f, 0.12f, 0.12f), Shapes.Mat("#C9772F"), new Vector3(1f, 2f, 0));
                v.oxLegs = new Transform[4];
                int i = 0;
                foreach (var p in new[] { new Vector2(0.8f, 0.4f), new Vector2(0.8f, -0.4f), new Vector2(-0.8f, 0.4f), new Vector2(-0.8f, -0.4f) })
                {
                    var l = new GameObject("Leg").transform; l.SetParent(ox, false); l.localPosition = new Vector3(p.x, 1f, p.y);
                    Shapes.Box(l, new Vector3(0.28f, 1f, 0.28f), om, new Vector3(0, -0.5f, 0));
                    v.oxLegs[i++] = l;
                }
                v.Skid(new Vector3(4.6f, 0.3f, 2.4f));
                var oxSkid = new GameObject("Ox skid"); oxSkid.transform.SetParent(t, false);
                var oc2 = oxSkid.AddComponent<BoxCollider>(); oc2.center = new Vector3(4.9f, 0.4f, 0); oc2.size = new Vector3(2.2f, 0.4f, 1f); oc2.sharedMaterial = Compat.Skid(); v.Colliders.Add(oc2);
            }
            v.rb.centerOfMass = new Vector3(0, 0.4f, 0);
            Compat.SetDamping(v.rb, 0.05f, 2f);
            // straps
            v.strapVis = new GameObject("Straps"); v.strapVis.transform.SetParent(t, false); v.strapVis.SetActive(false);
            var orange = Shapes.Mat("#D9772B");
            for (int s = -1; s <= 1; s += 2)
            {
                float sx = s * v.hx * 0.5f;
                Shapes.Box(v.strapVis.transform, new Vector3(0.14f, 0.06f, v.hz * 2 + 0.3f), orange, new Vector3(sx, v.top + 1.4f, 0));
                Shapes.Box(v.strapVis.transform, new Vector3(0.14f, 1.45f, 0.06f), orange, new Vector3(sx, v.top + 0.7f, v.hz + 0.13f));
                Shapes.Box(v.strapVis.transform, new Vector3(0.14f, 1.45f, 0.06f), orange, new Vector3(sx, v.top + 0.7f, -v.hz - 0.13f));
            }
            return v;
        }

        void Solid(GameObject g) { Colliders.Add(g.GetComponent<Collider>()); }

        void Wheel(Transform t, float r, float x, float z)
        {
            var w = new GameObject("Wheel").transform; w.SetParent(t, false); w.localPosition = new Vector3(x, r, z);
            Shapes.Cyl(w, r, 0.22f, Shapes.Mat("#4A3426"), Vector3.zero, new Vector3(90, 0, 0));
            Shapes.Box(w, new Vector3(r * 1.6f, 0.12f, 0.24f), Shapes.Mat("#9C6B3E"), Vector3.zero);
            wheels.Add(w);
        }

        void Skid(Vector3 size)
        {
            var g = new GameObject("Skid"); g.transform.SetParent(transform, false);
            var c = g.AddComponent<BoxCollider>();
            c.center = new Vector3(0, size.y / 2f, 0); c.size = size;
            c.sharedMaterial = Compat.Skid();
            Colliders.Add(c);
        }

        public List<WoodPiece> Cargo()
        {
            var list = new List<WoodPiece>(straps);
            bool bed = bedHalf != Vector3.zero;
            var hits = Physics.OverlapBox(transform.TransformPoint(bed ? bedCenter : new Vector3(0, top + 1.1f, 0)), bed ? bedHalf : new Vector3(hx + 0.3f, 1.2f, hz + 0.35f), transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                var r = h.attachedRigidbody;
                if (r == null) continue;
                var p = r.GetComponent<WoodPiece>();
                if (p != null && !p.busy && !list.Contains(p) && (Player.I == null || Player.I.Held != p)) list.Add(p);
            }
            return list;
        }

        // a strapped piece that has been taken away (delivered): drop it from the straps
        public void Forget(WoodPiece p)
        {
            if (!straps.Remove(p)) return;
            if (straps.Count == 0 && strapped) { strapped = false; if (strapVis != null) strapVis.SetActive(false); }
        }

        public int CargoValue() { int s = 0; foreach (var p in Cargo()) s += p.Value(); return s; }

        public void ToggleStrap()
        {
            if (!strapped)
            {
                var load = Cargo();
                if (load.Count == 0) { GameState.I.Toast("Nothing to strap down yet"); return; }
                foreach (var p in load) { p.StrapTo(this); straps.Add(p); }
                strapped = true;
                GameState.I.Toast("Load strapped");
            }
            else
            {
                ReleaseStraps();
                GameState.I.Toast("Straps off");
            }
            if (strapVis != null) strapVis.SetActive(strapped);
        }

        void ReleaseStraps()
        {
            foreach (var p in straps) if (p != null) p.Unstrap();
            straps.Clear();
            strapped = false;
            if (strapVis != null) strapVis.SetActive(false);
        }

        public void Tip(Vector3 beltStart, Vector3 beltDir)
        {
            if (tipping) return;
            var load = Cargo();
            if (load.Count == 0) { GameState.I.Toast("Nothing to tip"); return; }
            ReleaseStraps();
            if (strapVis != null) strapVis.SetActive(false);
            StartCoroutine(TipRoutine(load, beltStart, beltDir));
            GameState.I.Toast("Tipping the load onto the rollers");
        }

        IEnumerator TipRoutine(List<WoodPiece> load, Vector3 start, Vector3 dir)
        {
            tipping = true;
            foreach (var p in load)
            {
                if (p == null || p.busy) continue;
                p.transform.position = start + dir * 0.9f + Vector3.up * 1.6f;
                p.transform.rotation = Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up)) * Quaternion.Euler(90, 0, 0);
                Compat.SetVel(p.rb, Vector3.zero);
                p.rb.angularVelocity = Vector3.zero;
                Sfx.Play("clunk");
                yield return new WaitForSeconds(0.7f);
            }
            tipping = false;
        }

        void FixedUpdate()
        {
            if (engine != null) return;   // engine vehicles run their own physics
            var v = Compat.GetVel(rb);
            var local = transform.InverseTransformDirection(v);
            local.z *= 0.85f; // wheels resist sliding sideways
            var av = rb.angularVelocity;
            var gs = GameState.I;
            if (towedBy != null && puller == null)
            {
                var hitch = towedBy.transform.TransformPoint(-towedBy.hx - 0.3f, 0, 0);
                var to = hitch - transform.position; to.y = 0;
                float dist = to.magnitude;
                var fwd = transform.right; fwd.y = 0; fwd.Normalize();
                float want = dist > 3.5f ? Mathf.Min(14f, (dist - 3.5f) * 10f) : 0f;
                local.x = Mathf.Lerp(local.x, want * Mathf.Max(0, Vector3.Dot(fwd, to.normalized)), 0.5f);
                if (dist > 0.6f) av.y = Vector3.SignedAngle(fwd, to, Vector3.up) * Mathf.Deg2Rad * 3f;
                if (dist > 12f) { Unhitch(); if (gs != null) gs.Toast("The trailer came unhitched!"); }
            }
            else if (puller != null)
            {
                var to = puller.transform.position - transform.position; to.y = 0;
                float dist = to.magnitude;
                var fwd = transform.right; fwd.y = 0; fwd.Normalize();
                float want = dist > 3.3f ? Mathf.Min(12f, (dist - 3.3f) * 8f) : 0f;
                local.x = Mathf.Lerp(local.x, want * Mathf.Max(0, Vector3.Dot(fwd, to.normalized)), 0.4f);
                if (dist > 0.6f) av.y = Vector3.SignedAngle(fwd, to, Vector3.up) * Mathf.Deg2Rad * 4f;
            }
            else if (driver != null)
            {
                float target = throttle * (throttle > 0 ? 8f : 3f);
                local.x = Mathf.Lerp(local.x, target, Time.fixedDeltaTime * (throttle != 0 ? 1.2f : 2f));
                av.y = steer * local.x * 0.28f;
            }
            else
            {
                local.x *= Mathf.Abs(local.x) < 1f ? 0.85f : 0.97f;
                av.y *= 0.9f;
            }
            // bog mud: wheels sink and drag unless there's a plank mat underneath
            float grip = PlankMat.Grip(transform.position);
            if (grip < 1f) { local.x = Mathf.Clamp(local.x, -8f * grip, 8f * grip); local.x *= 0.97f; }
            v = transform.TransformDirection(local);
            if (!GateArm.BogOpen && transform.position.z < Terra.BOGZ + 3f && transform.position.x < Terra.PASS && v.z < 0) v.z = 2f;
            if (gs != null && gs.Rank < 1 && transform.position.x < Terra.GATE + 3f && v.x < 0) v.x = 2f;
            if (!Terra.CinderOpen && transform.position.x > Terra.PASS - 3f && v.x > 0) v.x = -2f;
            if (!Terra.PuffOpen && transform.position.z > Terra.PUFFZ - 3f && transform.position.x < Terra.EastX && v.z > 0) v.z = -2f;
            if (!Terra.FrostOpen && transform.position.z > Terra.FROSTZ - 3f && transform.position.x < Terra.EastX && v.z > 0) v.z = -2f;
            Compat.SetVel(rb, v);
            rb.angularVelocity = av;
            // a gentle hand that rights tipped carts, so jank never costs progress
            float tilt = Vector3.Angle(transform.up, Vector3.up);
            if (tilt > 45f) rb.AddTorque(Vector3.Cross(transform.up, Vector3.up) * rb.mass * 25f);
        }

        void Update()
        {
            float sp = ForwardSpeed;
            foreach (var w in wheels) w.Rotate(0, 0, -sp * Time.deltaTime * 90f, Space.Self);
            if (oxLegs != null)
                for (int i = 0; i < oxLegs.Length; i++)
                    oxLegs[i].localEulerAngles = new Vector3(0, 0, Mathf.Sin(Time.time * 8f + (i % 2) * Mathf.PI) * Mathf.Min(30f, Mathf.Abs(sp) * 6f));
            if (transform.position.y < -20f) { transform.position = Terra.At(transform.position.x, Terra.RZ(transform.position.x)) + Vector3.up * 2f; Compat.SetVel(rb, Vector3.zero); }
        }

        public void Place(Vector3 pos, Quaternion rot)
        {
            transform.SetPositionAndRotation(pos + Vector3.up * 0.2f, rot);
            rb.position = transform.position; rb.rotation = rot;
            Compat.SetVel(rb, Vector3.zero); rb.angularVelocity = Vector3.zero;
        }

        public void Unhitch()
        {
            var was = towedBy;
            towedBy = null;
            if (was != null) foreach (var a in Colliders) foreach (var b in was.Colliders) if (a != null && b != null) Physics.IgnoreCollision(a, b, false);
        }

        public void Hitch(Vehicle wagon)
        {
            towedBy = wagon;
            if (wagon == null) return;
            foreach (var a in Colliders) foreach (var b in wagon.Colliders) Physics.IgnoreCollision(a, b, true);
        }

        public Vector3 SeatPoint { get { return transform.TransformPoint(seatLocal); } }
    }
}
