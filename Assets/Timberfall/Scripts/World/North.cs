using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // The north (v0.21): the world grows past the valley's north wall. The Northway leaves the main road west of
    // your plot and cuts through the wall in a narrow gap.
    //
    // Puffcap Woods (Rank 1): a forest of giant mushrooms. Their stalks are puffwood (light, soft and springy,
    // twice plain wood), every hit puffs out spores, and short bounce caps on the ground launch you, your logs
    // and even your truck into the air. A puffwood log that bounces off a cap comes out "Boinged": +50%.
    //
    // Frostpine Heights (Rank 3): a snowy slope up to a plateau with a frozen lake you skid across, tall
    // frostpines (six times plain wood) and the Ice Run, a long icy chute down to a catch pen by the road. Push
    // a log in at the top and it slides all the way down; frostpine that rides the whole run comes out
    // "Ice-cured": +50%.
    //
    // Built after the valley with its own random numbers, so the valley's forest stays exactly as it was.
    public static class North
    {
        public static readonly List<Vector2> CapSpots = new List<Vector2>();

        public static void Build(Transform root)
        {
            var n = new GameObject("The north").transform; n.SetParent(root, false);
            Terra.BuildNorth(n);
            ClearRoad();
            Gates(n);
            Puffcap(n);
            Frost(n);
        }

        static float Hash(float a, float b) { float v = Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.5453f; return v - Mathf.Floor(v); }

        // the Northway runs through the meadow's forest: the trees standing on it make way
        static void ClearRoad()
        {
            foreach (var t in Object.FindObjectsByType<TreeRoot>(FindObjectsSortMode.None))
            {
                var p = t.transform.position;
                if (t.odd != 0 || p.z < Terra.NorthRoadStart - 2f || p.z > Terra.NorthZ) continue;
                if (Mathf.Abs(p.x - Terra.NX(p.z)) < 6.5f) Object.Destroy(t.gameObject);
            }
        }

        static bool OffRoad(float x, float z, float clear)
        {
            if (z > Terra.NorthRoadStart && z < Terra.NorthRoadEnd + 4f && Mathf.Abs(x - Terra.NX(z)) < clear) return false;
            return true;
        }

        static bool OffRun(float x, float z, float clear)
        {
            float t, side; Terra.RunCoords(x, z, out t, out side);
            if (t > -0.12f && t < 1.08f && Mathf.Abs(side) < clear) return false;
            if (Mathf.Abs(x - Terra.PenAt.x) < Terra.PenW + clear && Mathf.Abs(z - Terra.PenAt.y) < Terra.PenD + clear) return false;
            return true;
        }

        // ---------- gates and signs ----------
        static void Gates(Transform n)
        {
            var bark = Shapes.Mat("#7A4E2D");
            // the junction on the main road
            float jz = Terra.RZ(Terra.NRX);
            Shapes.Post(n, "NORTHWAY ^\nPuffcap Woods · Frostpine Heights", Terra.At(Terra.NRX + 4.2f, jz + 4.4f), 180f, 3.6f);

            // the Puffcap gap: a fence across the cut, and a barrier on the road
            float gz = Terra.PUFFZ, rx = Terra.NX(gz);
            for (float x = rx - 15f; x <= rx + 15f; x += 3f)
            {
                if (Mathf.Abs(x - rx) < 3.5f) continue;
                Shapes.Box(n, new Vector3(0.25f, 1.4f, 0.25f), bark, Terra.At(x, gz) + Vector3.up * 0.7f);
                Shapes.Box(n, new Vector3(3f, 0.12f, 0.1f), bark, Terra.At(x + 1.5f, gz) + Vector3.up * 1.1f);
            }
            Arm(n, new Vector3(rx - 3.2f, 0, gz), "#8F7BB8", 1);
            Shapes.Post(n, "PUFFCAP WOODS\nopens at Rank 1 (Journeyman)", Terra.At(rx + 4.6f, gz - 3f), 180f, 3.6f);

            // the Frostpine line: a fence right across the woods, and a barrier on the road
            float fz = Terra.FROSTZ, fx = Terra.NX(fz);
            for (float x = -104f; x <= 84f; x += 3f)
            {
                if (Mathf.Abs(x - fx) < 3.5f) continue;
                Shapes.Box(n, new Vector3(0.25f, 1.4f, 0.25f), bark, Terra.At(x, fz) + Vector3.up * 0.7f);
                Shapes.Box(n, new Vector3(3f, 0.12f, 0.1f), bark, Terra.At(x + 1.5f, fz) + Vector3.up * 1.1f);
            }
            Arm(n, new Vector3(fx - 3.2f, 0, fz), "#5B8FB0", 2);
            Shapes.Post(n, "FROSTPINE HEIGHTS\nopens at Rank 3 (Woodwright)", Terra.At(fx + 4.6f, fz - 3f), 180f, 3.6f);
        }

        static void Arm(Transform n, Vector3 at, string stripe, int which)
        {
            var arm = new GameObject("North barrier").transform; arm.SetParent(n, false);
            arm.position = Terra.At(at.x, at.z) + Vector3.up * 1.1f;
            arm.eulerAngles = new Vector3(0, 90f, 0);
            for (int k = 0; k < 6; k++)
                Shapes.Box(arm, new Vector3(0.18f, 0.18f, 1f), Shapes.Mat(k % 2 == 0 ? stripe : "#FFF8EC"), new Vector3(0, 0, 0.5f + k));
            arm.gameObject.AddComponent<GateArm>().north = which;
        }

        // ---------- Puffcap Woods ----------
        static void Puffcap(Transform n)
        {
            var w = new GameObject("Puffcap Woods").transform; w.SetParent(n, false);
            CapSpots.Clear();
            // two bounce caps right past the gate, so you meet them straight away, then more through the woods
            float bz = Terra.PUFFZ + 20f;
            AddCap(w, Terra.NX(bz) + 7f, bz, 1.1f);
            AddCap(w, Terra.NX(bz + 9f) - 7.5f, bz + 9f, 1f);
            for (int i = 0, tries = 0; i < 18 && tries < 600; tries++)
            {
                float x = Random.Range(-100f, 80f), z = Random.Range(Terra.PUFFZ + 24f, Terra.FROSTZ - 6f);
                if (!OffRoad(x, z, 6f) || NearCap(x, z, 12f)) continue;
                AddCap(w, x, z, Random.Range(0.85f, 1.25f));
                i++;
            }
            // the puffcaps themselves: a wood of giant mushrooms
            var placed = new List<Vector2>();
            for (int i = 0, tries = 0; i < 46 && tries < 3000; tries++)
            {
                float x = Random.Range(-102f, 82f), z = Random.Range(Terra.PUFFZ + 20f, Terra.FROSTZ - 5f);
                if (!OffRoad(x, z, 7f) || NearCap(x, z, 6f)) continue;
                bool bad = false;
                foreach (var p in placed) if ((p - new Vector2(x, z)).magnitude < 6.5f) { bad = true; break; }
                if (bad) continue;
                TreeRoot.Make(w, x, z, WoodKind.Puff);
                placed.Add(new Vector2(x, z));
                i++;
            }
            // little mushrooms and glowing spore lights, just for looks
            var stalk = Shapes.Mat("#F3EAD8");
            for (int i = 0; i < 60; i++)
            {
                float x = Random.Range(-102f, 82f), z = Random.Range(Terra.PUFFZ + 12f, Terra.FROSTZ - 3f);
                if (!OffRoad(x, z, 4f)) continue;
                var at = Terra.At(x, z);
                float s = Random.Range(0.4f, 1f);
                Shapes.Box(w, new Vector3(0.18f, 0.5f, 0.18f) * s, stalk, at + Vector3.up * 0.25f * s);
                Shapes.Box(w, new Vector3(0.7f, 0.22f, 0.7f) * s, Woods.Leaf(WoodKind.Puff, i), at + Vector3.up * 0.55f * s, new Vector3(0, Random.Range(0f, 90f), 0), false);
            }
            var spore = Shapes.Glow("#E9DCFF", 1.4f);
            for (int i = 0; i < 40; i++)
            {
                float x = Random.Range(-100f, 80f), z = Random.Range(Terra.PUFFZ + 16f, Terra.FROSTZ - 4f);
                var b = Shapes.Box(w, Vector3.one * 0.12f, spore, Terra.At(x, z) + Vector3.up * Random.Range(1.2f, 4f));
                b.AddComponent<Drifter>();
            }
            Shapes.Post(w, "PUFFCAP WOODS\njump on the bounce caps!", Terra.At(Terra.NX(Terra.PUFFZ + 12f) + 4.4f, Terra.PUFFZ + 12f), 180f, 3.4f);
            Shapes.Post(w, "BOUNCE A PUFFWOOD LOG\noff a cap: Boinged wood\nfetches more", Terra.At(Terra.NX(bz + 4f) + 4.4f, bz + 4f), 180f, 3.8f);
        }

        static bool NearCap(float x, float z, float r)
        {
            foreach (var c in CapSpots) if ((c - new Vector2(x, z)).magnitude < r) return true;
            return false;
        }

        static void AddCap(Transform parent, float x, float z, float k)
        {
            CapSpots.Add(new Vector2(x, z));
            BounceCap.Create(parent, Terra.At(x, z), k);
        }

        // ---------- Frostpine Heights ----------
        static void Frost(Transform n)
        {
            var f = new GameObject("Frostpine Heights").transform; f.SetParent(n, false);
            IceRun(f);
            Lake(f);
            Lodge(f);
            // frostpines up the slope and across the plateau, thickest near the top of the Ice Run
            var placed = new List<Vector2>();
            for (int i = 0, tries = 0; i < 38 && tries < 3000; tries++)
            {
                float x = Random.Range(-102f, 82f), z = Random.Range(Terra.FROSTZ + 14f, 331f);
                if (i < 14) { x = Random.Range(8f, 80f); z = Random.Range(300f, 331f); }   // a grove by the run's mouth
                if (!OffRoad(x, z, 7f) || !OffRun(x, z, 6f)) continue;
                if (new Vector2(x - Terra.LKX, z - Terra.LKZ).magnitude < Terra.LKR + 5f) continue;
                if (new Vector2(x - Terra.RunTop.x, z - Terra.RunTop.y).magnitude < 7f) continue;
                bool bad = false;
                foreach (var p in placed) if ((p - new Vector2(x, z)).magnitude < 5.5f) { bad = true; break; }
                if (bad) continue;
                TreeRoot.Make(f, x, z, WoodKind.Frost);
                placed.Add(new Vector2(x, z));
                i++;
            }
            // snowdrifts and rocks
            var snow = Shapes.Mat("#F4F8FA"); var rock = Shapes.Mat("#8C8F93");
            for (int i = 0; i < 40; i++)
            {
                float x = Random.Range(-102f, 82f), z = Random.Range(Terra.FROSTZ + 4f, 332f);
                if (!OffRoad(x, z, 5f) || !OffRun(x, z, 4f) || new Vector2(x - Terra.LKX, z - Terra.LKZ).magnitude < Terra.LKR + 2f) continue;
                var at = Terra.At(x, z);
                if (i % 3 == 0) Shapes.Box(f, new Vector3(Random.Range(1f, 2f), Random.Range(0.6f, 1.2f), Random.Range(1f, 1.8f)), rock, at + Vector3.up * 0.3f, new Vector3(Random.Range(-10f, 10f), Random.Range(0f, 90f), 0), true);
                else Shapes.Box(f, new Vector3(Random.Range(2f, 4f), 0.5f, Random.Range(1.4f, 2.6f)), snow, at + Vector3.up * 0.12f, new Vector3(0, Random.Range(0f, 180f), 0), false);
            }
            // falling snow drifts down around you while you're up here (see Snowfall)
            f.gameObject.AddComponent<Snowfall>();
        }

        // The Ice Run: one straight chute of glassy ice with packed-snow walls, a loading deck at the top and the
        // catch pen at the bottom.
        static void IceRun(Transform f)
        {
            Vector2 a = Terra.RunTop, b = Terra.RunBot;
            float ya = Terra.RunTopY, yb = Terra.RunBotY;
            var d = b - a; float lh = d.magnitude, drop = ya - yb;
            float len = Mathf.Sqrt(lh * lh + drop * drop);
            var run = new GameObject("Ice Run").transform; run.SetParent(f, false);
            run.position = new Vector3((a.x + b.x) * 0.5f, (ya + yb) * 0.5f, (a.y + b.y) * 0.5f);
            run.eulerAngles = new Vector3(Mathf.Atan2(drop, lh) * Mathf.Rad2Deg, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 0);
            var ice = Shapes.Mat("#CFE8F4", 0f, 0.92f);
            var wall = Shapes.Mat("#EEF4F7");
            var floor = Shapes.Box(run, new Vector3(4.2f, 0.3f, len + 0.6f), ice, new Vector3(0, -0.15f, 0), Vector3.zero, true);
            floor.GetComponent<BoxCollider>().sharedMaterial = Compat.Skid();
            floor.AddComponent<IceFloor>();
            foreach (var sx in new[] { -2.3f, 2.3f })
            {
                var w = Shapes.Box(run, new Vector3(0.4f, 1.5f, len + 0.6f), wall, new Vector3(sx, 0.6f, 0), Vector3.zero, true);
                w.GetComponent<BoxCollider>().sharedMaterial = Compat.Skid();
                // blue stripes along the top of the walls, so the run reads from far away
                Shapes.Box(run, new Vector3(0.42f, 0.14f, len + 0.6f), Shapes.Mat("#5B8FB0"), new Vector3(sx, 1.36f, 0));
            }
            // the top end is open: walk in behind the mouth and push your logs in (or ride it down yourself)
            // the start zone: anything that enters here is riding the run
            var start = new GameObject("Ice Run start"); start.transform.SetParent(run, false);
            start.transform.localPosition = new Vector3(0, 0.9f, -len * 0.5f + 6f);
            var sc = start.AddComponent<BoxCollider>(); sc.isTrigger = true; sc.size = new Vector3(4f, 2.2f, 12f);
            start.AddComponent<IceRunZone>().start = true;

            // the loading deck at the top: a wooden platform beside the mouth, and a sign
            var top = Terra.At(a.x, a.y);
            var deck = Shapes.Mat("#9C6B3E");
            var side = new Vector3(-d.y, 0, d.x).normalized;
            Shapes.Box(f, new Vector3(3f, 0.3f, 4f), deck, top + side * 4f + Vector3.up * 0.5f, new Vector3(0, run.eulerAngles.y, 0), true);
            Shapes.Post(f, "ICE RUN\npush frostpine in at the top\n(or ride it yourself)", top + side * 6.5f, run.eulerAngles.y + 180f, 3.6f);

            // the catch pen at the bottom: packed-snow banks on three sides, open where the run comes in
            var pen = new GameObject("Catch pen").transform; pen.SetParent(f, false);
            pen.position = new Vector3(Terra.PenAt.x, Terra.PenY, Terra.PenAt.y);
            float W = Terra.PenW, D = Terra.PenD;
            Shapes.Box(pen, new Vector3(W * 2f + 1.2f, 2.6f, 1.2f), wall, new Vector3(0, 1.1f, -D - 0.6f), Vector3.zero, true);
            Shapes.Box(pen, new Vector3(1.2f, 2.6f, D * 2f), wall, new Vector3(-W - 0.6f, 1.1f, 0), Vector3.zero, true);
            Shapes.Box(pen, new Vector3(1.2f, 2.6f, D * 2f), wall, new Vector3(W + 0.6f, 1.1f, 0), Vector3.zero, true);
            foreach (var x in new[] { -W - 0.6f, W + 0.6f }) Shapes.Box(pen, new Vector3(1.3f, 0.2f, D * 2f), Shapes.Mat("#5B8FB0"), new Vector3(x, 2.45f, 0));
            var end = new GameObject("Ice Run end"); end.transform.SetParent(pen, false);
            end.transform.localPosition = new Vector3(0, 1.4f, 0);
            var ec = end.AddComponent<BoxCollider>(); ec.isTrigger = true; ec.size = new Vector3(W * 2f, 2.8f, D * 2f);
            end.AddComponent<IceRunZone>().start = false;
            Shapes.Post(f, "CATCH PEN\nfrostpine that rode the whole run\ncomes out Ice-cured", new Vector3(Terra.PenAt.x + W + 2.4f, Terra.PenY, Terra.PenAt.y - D + 1f), 180f, 4.4f);
        }

        // The frozen lake: flat glassy ice. You skid across it, and so do trucks.
        static void Lake(Transform f)
        {
            var l = new GameObject("Frozen lake").transform; l.SetParent(f, false);
            l.position = new Vector3(Terra.LKX, Terra.LakeY - 0.1f, Terra.LKZ);
            var ice = Shapes.Mat("#BFE3F2", 0f, 0.95f);
            float s = Terra.LKR * 2f * 0.92f;
            for (int i = 0; i < 4; i++)
            {
                var b = Shapes.Box(l, new Vector3(s, 0.3f, s), ice, Vector3.zero, new Vector3(0, i * 22.5f, 0), true);
                b.GetComponent<BoxCollider>().sharedMaterial = Compat.Skid();
                b.AddComponent<IceFloor>().flat = true;
            }
            var crack = Shapes.Mat("#F4FAFD");
            for (int i = 0; i < 9; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), r = Random.Range(1f, Terra.LKR - 3f);
                Shapes.Box(l, new Vector3(Random.Range(1.5f, 4f), 0.02f, 0.08f), crack, new Vector3(Mathf.Cos(a) * r, 0.16f, Mathf.Sin(a) * r), new Vector3(0, Random.Range(0f, 180f), 0), false);
            }
            Shapes.Post(f, "FROZEN LAKE\nhold on to your hat", Terra.At(Terra.LKX + Terra.LKR + 2.5f, Terra.LKZ - 5f), 270f, 3.2f);
        }

        // A warm little lodge by the catch pen, with a fire to stand by.
        static void Lodge(Transform f)
        {
            var h = new GameObject("Frostpine lodge").transform; h.SetParent(f, false);
            float x = Terra.PenAt.x + 14f, z = Terra.PenAt.y - 2f;
            h.position = Terra.At(x, z);
            h.eulerAngles = new Vector3(0, -90f, 0);
            Shapes.Box(h, new Vector3(4.6f, 2.8f, 3.8f), Shapes.Mat("#8A5A3A"), new Vector3(0, 1.4f, 0), Vector3.zero, true);
            WorldBuilder.Roof(h, 4.6f, 3.8f, 2.8f, Shapes.Mat("#F4F8FA"));
            Shapes.Box(h, new Vector3(1f, 1.9f, 0.1f), Shapes.Mat("#5A3A24"), new Vector3(0.9f, 0.95f, -1.92f));
            Shapes.Box(h, new Vector3(0.8f, 0.7f, 0.08f), Shapes.Glow("#F7C66B", 0.8f), new Vector3(-1.1f, 1.6f, -1.92f));
            Shapes.Sign(h, "FROSTPINE\nLODGE", new Vector3(-1.1f, 2.45f, -1.98f), 0, 2f, 0.6f);
            var fire = Terra.At(x - 3.5f, z - 3f);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                Shapes.Box(f, new Vector3(0.45f, 0.3f, 0.45f), Shapes.Mat("#73777C"), fire + new Vector3(Mathf.Cos(a) * 0.8f, 0.15f, Mathf.Sin(a) * 0.8f));
            }
            Shapes.Box(f, new Vector3(0.6f, 0.5f, 0.6f), Shapes.Glow("#FF8A3D", 2f), fire + Vector3.up * 0.3f, new Vector3(0, 45f, 0), false);
        }
    }

    // A short, fat mushroom with a springy cap (v0.21). Step on it and it throws you high into the air; logs,
    // carts and trucks bounce off it too. A puffwood log that bounces off one comes out Boinged (+50%).
    public class BounceCap : MonoBehaviour
    {
        public float power = 15f;
        Transform cap;
        float squash;
        readonly List<Vector3> pops = new List<Vector3>();
        readonly List<WoodPiece> boinged = new List<WoodPiece>();


        public static BounceCap Create(Transform parent, Vector3 at, float k)
        {
            var g = new GameObject("Bounce cap");
            g.transform.SetParent(parent, false);
            g.transform.position = at;
            var b = g.AddComponent<BounceCap>();
            b.power = 14f + 2f * k;
            // low enough to jump onto (its top is about a metre up)
            Shapes.Box(g.transform, new Vector3(0.9f, 0.7f, 0.9f) * k, Shapes.Mat("#F3EAD8"), new Vector3(0, 0.35f * k, 0), Vector3.zero, true);
            b.cap = new GameObject("Cap").transform; b.cap.SetParent(g.transform, false);
            b.cap.localPosition = new Vector3(0, 0.7f * k, 0);
            var top = Shapes.Box(b.cap, new Vector3(3.4f, 0.55f, 3.4f) * k, Shapes.Glow("#E0663A", 0.25f), Vector3.zero, new Vector3(0, 45f, 0), true);
            top.GetComponent<BoxCollider>().sharedMaterial = PhysicsMaterialAlias.Spring();
            Shapes.Box(b.cap, new Vector3(2.4f, 0.4f, 2.4f) * k, Shapes.Glow("#F28A5C", 0.25f), new Vector3(0, 0.4f * k, 0), Vector3.zero, false);
            var spot = Shapes.Glow("#FFF1E0", 0.5f);
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f + 0.4f;
                Shapes.Box(b.cap, new Vector3(0.36f, 0.1f, 0.36f) * k, spot, new Vector3(Mathf.Cos(a) * 0.95f * k, 0.6f * k, Mathf.Sin(a) * 0.95f * k));
            }
            top.AddComponent<BounceTop>().owner = b;
            return b;
        }

        // the player landed on it (Player calls this from its own collision callback)
        public void Launch(Player p)
        {
            squash = 1f;
            pops.Add(cap.position + Vector3.up * 0.6f);
        }

        // something with a rigidbody hit the cap: throw it upwards. Only notes things here, the effects play in Update.
        public void Hit(Rigidbody rb)
        {
            if (rb == null || rb.isKinematic) return;
            var v = Compat.GetVel(rb);
            float up = rb.GetComponent<Vehicle>() != null ? power * 0.55f : power * 0.8f;
            if (v.y < up) { v.y = up; Compat.SetVel(rb, v); }
            squash = 1f;
            if (pops.Count < 6) pops.Add(rb.position);
            var wp = rb.GetComponent<WoodPiece>();
            if (wp != null && !boinged.Contains(wp)) boinged.Add(wp);
        }

        void Update()
        {
            if (squash > 0f)
            {
                squash = Mathf.Max(0f, squash - Time.deltaTime * 3f);
                float s = Mathf.Sin(squash * Mathf.PI * 3f) * squash * 0.25f;
                cap.localScale = new Vector3(1f + s, 1f - s, 1f + s);
            }
            if (pops.Count > 0)
            {
                foreach (var p in pops) { FX.Puff(p, "#F1E8FF"); FX.Puff(p + Vector3.up * 0.4f, "#D6C3EE"); }
                Sfx.Play("boing", 0.8f);
                pops.Clear();
            }
            if (boinged.Count > 0)
            {
                var gs = GameState.I;
                foreach (var wp in boinged)
                {
                    if (wp == null || wp.busy || wp.Kind != WoodKind.Puff) continue;
                    if (wp.SetTrait(3) && gs != null)
                    {
                        gs.Toast("Boinged puffwood! That should fetch more");
                        FX.Sparkle(wp.transform.position + Vector3.up * 0.5f);
                    }
                }
                boinged.Clear();
            }
        }
    }

    // The springy top of a bounce cap.
    public class BounceTop : MonoBehaviour
    {
        public BounceCap owner;
        // only a real landing throws it up again; after that the cap's own springiness lets it settle
        void OnCollisionEnter(Collision c) { if (owner != null && c.rigidbody != null && c.relativeVelocity.magnitude > 2.5f) owner.Hit(c.rigidbody); }
    }

    // A bouncy physics material, for the bounce caps (built in either Unity 6's or older editors' names).
    public static class PhysicsMaterialAlias
    {
#if UNITY_6000_0_OR_NEWER
        static PhysicsMaterial m;
        public static PhysicsMaterial Spring()
        {
            if (m == null) { m = new PhysicsMaterial("Spring"); m.bounciness = 0.8f; m.bounceCombine = PhysicsMaterialCombine.Maximum; m.dynamicFriction = 0.3f; m.staticFriction = 0.3f; }
            return m;
        }
#else
        static PhysicMaterial m;
        public static PhysicMaterial Spring()
        {
            if (m == null) { m = new PhysicMaterial("Spring"); m.bounciness = 0.8f; m.bounceCombine = PhysicMaterialCombine.Maximum; m.dynamicFriction = 0.3f; m.staticFriction = 0.3f; }
            return m;
        }
#endif
    }

    // Ice: the Ice Run's floor (you slide down it) and the frozen lake (flat: you skid across it).
    public class IceFloor : MonoBehaviour { public bool flat; }

    // The Ice Run's start and end. Anything that slides through the start is riding the run; frostpine that
    // reaches the catch pen after riding it comes out Ice-cured.
    public class IceRunZone : MonoBehaviour
    {
        public bool start;
        static readonly Dictionary<WoodPiece, float> riding = new Dictionary<WoodPiece, float>();
        readonly List<WoodPiece> arrived = new List<WoodPiece>();

        void OnTriggerEnter(Collider c)
        {
            var wp = c.GetComponentInParent<WoodPiece>();
            if (wp == null || wp.busy) return;
            if (start) riding[wp] = Time.time;
            else if (!arrived.Contains(wp)) arrived.Add(wp);
        }

        void Update()
        {
            if (start || arrived.Count == 0) return;
            var gs = GameState.I;
            foreach (var wp in arrived)
            {
                if (wp == null) continue;
                float t;
                if (!riding.TryGetValue(wp, out t) || Time.time - t > 40f) continue;
                riding.Remove(wp);
                Sfx.Play("whoosh", 0.6f);
                FX.Puff(wp.transform.position, "#FFFFFF");
                if (wp.Kind == WoodKind.Frost && wp.SetTrait(4) && gs != null)
                {
                    gs.Toast("Ice-cured frostpine! That should fetch more");
                    FX.Sparkle(wp.transform.position + Vector3.up * 0.5f);
                    Sfx.Play("chime", 0.5f);
                }
            }
            arrived.Clear();
            // forget logs that were destroyed or sold
            var gone = new List<WoodPiece>();
            foreach (var kv in riding) if (kv.Key == null) gone.Add(kv.Key);
            foreach (var g in gone) riding.Remove(g);
        }
    }

    // A glowing spore that drifts lazily up and down.
    public class Drifter : MonoBehaviour
    {
        Vector3 home; float ph;
        void Start() { home = transform.position; ph = Random.Range(0f, 10f); }
        void Update()
        {
            float t = Time.time * 0.4f + ph;
            transform.position = home + new Vector3(Mathf.Sin(t * 1.3f) * 0.8f, Mathf.Sin(t) * 0.6f, Mathf.Cos(t * 0.9f) * 0.8f);
        }
    }

    // Snow drifting down around you while you're in Frostpine Heights.
    public class Snowfall : MonoBehaviour
    {
        float t;
        void Update()
        {
            var p = Player.I;
            if (p == null || !Terra.InFrost(p.transform.position)) return;
            t -= Time.deltaTime;
            if (t > 0f) return;
            t = 0.08f;
            var at = p.transform.position + new Vector3(Random.Range(-9f, 9f), Random.Range(5f, 8f), Random.Range(-9f, 9f));
            FX.Snow(at);
        }
    }
}
