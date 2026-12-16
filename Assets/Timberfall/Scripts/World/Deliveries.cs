using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // Delivery jobs: neighbours around the valley want wood brought to their door. One job at a time
    // shows on a note under the commissions, its drop-off spot lights up with a glowing ring and a beacon,
    // and anything matching that sits inside the ring (on the ground or still in your truck bed) is
    // taken and counted. Pays better than selling the same wood. One of my own additions:
    // Extras > "Delivery jobs".
    public class Deliveries : MonoBehaviour
    {
        public static Deliveries I;
        public const float Radius = 4.2f;

        public class Spot { public string id, name; public Vector3 pos; public GameObject beacon; }
        public class Job
        {
            public string who, what, spot; public int need, pay, rep, rank;
            public System.Func<WoodPiece, bool> test;
            public System.Func<GameState, bool> can;
        }

        public readonly List<Spot> spots = new List<Spot>();
        public Job[] jobs;
        public int current = -1, count;
        float nextT = 40f, checkT;

        public Job Current { get { return current >= 0 && current < jobs.Length && Features.On("deliveries") ? jobs[current] : null; } }
        public Spot SpotFor(Job j) { foreach (var s in spots) if (s.id == j.spot) return s; return null; }

        static bool Log(WoodPiece p) { return !p.plank && !p.good && p.Value() >= 8; }

        public static void Build(Transform root)
        {
            var g = new GameObject("Deliveries");
            g.transform.SetParent(root, false);
            var d = g.AddComponent<Deliveries>();
            I = d;
            d.jobs = new[]
            {
                new Job { who = "Auntie Plume", what = "logs of any wood for her stove", spot = "plume", need = 5, pay = 380, rep = 10, test = p => Log(p) },
                new Job { who = "Bram", what = "pine logs for the woodshed", spot = "shed", need = 4, pay = 400, rep = 10, test = p => Log(p) && p.Kind == WoodKind.Pine },
                new Job { who = "Auntie Plume", what = "applewood logs for smoking her jam", spot = "plume", need = 4, pay = 340, rep = 12, test = p => Log(p) && p.Kind == WoodKind.Apple },
                new Job { who = "Bram", what = "planks to fix the shed roof", spot = "shed", need = 6, pay = 900, rep = 15, test = p => p.plank, can = s => s.mill != null },
                new Job { who = "Tamsin", what = "windbirch logs to patch the hut", spot = "lookout", need = 5, pay = 750, rep = 20, rank = 1, test = p => Log(p) && p.Kind == WoodKind.Birch },
                new Job { who = "Tamsin", what = "dense logs for a new railing", spot = "lookout", need = 4, pay = 1100, rep = 25, rank = 1, test = p => Log(p) && p.Bonus > 0, can = s => s.densifier != null },
                new Job { who = "Old Wick", what = "glowcap willow logs for new lamps", spot = "bog", need = 3, pay = 1600, rep = 30, rank = 2, test = p => Log(p) && p.Kind == WoodKind.Willow },
                new Job { who = "Ashby", what = "emberwood logs to stoke the forge", spot = "camp", need = 3, pay = 3000, rep = 40, rank = 3, test = p => Log(p) && p.Kind == WoodKind.Ember },
                // v0.21: the north's woods
                new Job { who = "Bram", what = "puffwood logs for springy fence posts", spot = "shed", need = 4, pay = 700, rep = 15, rank = 1, test = p => Log(p) && p.Kind == WoodKind.Puff },
                new Job { who = "Tamsin", what = "Boinged puffwood for a bouncy porch", spot = "lookout", need = 3, pay = 1000, rep = 20, rank = 1, test = p => Log(p) && p.Kind == WoodKind.Puff && p.Trait == 3 },
                new Job { who = "Auntie Plume", what = "Ice-cured frostpine for a new mantel", spot = "plume", need = 3, pay = 2600, rep = 35, rank = 3, test = p => Log(p) && p.Kind == WoodKind.Frost && p.Trait == 4 },
            };
            d.AddSpot(root, "plume", "Plume's cottage", -34f, 42f, Cottage);
            d.AddSpot(root, "shed", "Bram's woodshed", 8f, -17f, Woodshed);
            d.AddSpot(root, "lookout", "Whistlecliff Lookout", -101f, Terra.RZ(-101f) + 9f, null);
            d.AddSpot(root, "bog", "Wick's lamp shed", Terra.BX + 10f, -97f, LampShed);
            d.AddSpot(root, "camp", "Ashby's forge", Terra.CampX + 7f, Terra.CampZ + 2f, null);   // the forge itself is built with Cinderpeak
        }

        void AddSpot(Transform root, string id, string name, float x, float z, System.Action<Transform, Vector3> building)
        {
            var at = Terra.At(x, z);
            // clear any wild trees off the spot (hidden at once, so nothing else picks them this frame)
            foreach (var t in Object.FindObjectsByType<TreeRoot>(FindObjectsSortMode.None))
                if (new Vector2(t.transform.position.x - x, t.transform.position.z - z).magnitude < 9f) { t.gameObject.SetActive(false); Object.Destroy(t.gameObject); }
            if (building != null) building(root, at);

            // the drop-off: a ring of glowing stakes and a tall beacon, only lit while a job wants this spot
            var b = new GameObject("Drop-off: " + name);
            b.transform.SetParent(root, false);
            b.transform.position = at;
            var glow = Shapes.Glow("#F2C14E", 1.6f);
            for (int i = 0; i < 18; i++)
            {
                float a = i * Mathf.PI * 2f / 18f;
                var p = new Vector3(Mathf.Cos(a) * Radius, 0, Mathf.Sin(a) * Radius);
                var sp = Terra.At(x + p.x, z + p.z) - at;
                Shapes.Box(b.transform, new Vector3(0.16f, 0.5f, 0.16f), glow, sp + Vector3.up * 0.25f);
            }
            Shapes.Box(b.transform, new Vector3(0.14f, 9f, 0.14f), Shapes.Glow("#FBE29A", 1.2f), new Vector3(0, 4.5f, 0));
            Shapes.Box(b.transform, new Vector3(0.6f, 0.6f, 0.6f), glow, new Vector3(0, 9.2f, 0), new Vector3(45f, 0, 45f), false);
            b.SetActive(false);
            spots.Add(new Spot { id = id, name = name, pos = at, beacon = b });
        }

        // ---------- the jobs ----------
        void Update()
        {
            var gs = GameState.I;
            if (gs == null || !Hud.Started) return;
            var job = Current;
            foreach (var s in spots) { bool lit = job != null && s.id == job.spot; if (s.beacon.activeSelf != lit) s.beacon.SetActive(lit); }
            if (!Features.On("deliveries")) return;

            if (job == null)
            {
                nextT -= Time.deltaTime;
                if (nextT > 0) return;
                nextT = 10f;
                var open = new List<int>();
                for (int i = 0; i < jobs.Length; i++)
                    if (jobs[i].rank <= gs.Rank && (jobs[i].can == null || jobs[i].can(gs)) && i != lastJob) open.Add(i);
                if (open.Count == 0) return;
                current = open[Random.Range(0, open.Count)]; count = 0;
                job = jobs[current];
                gs.Toast("New delivery: " + job.who + " wants " + job.need + " " + job.what);
                Sfx.Play("paper", 0.7f);
                return;
            }

            checkT -= Time.deltaTime;
            if (checkT > 0) return;
            checkT = 0.5f;
            var spot = SpotFor(job);
            if (spot == null) return;
            int got = 0;
            foreach (var p in gs.pieces.ToArray())
            {
                if (count >= job.need) break;
                if (p == null || p.busy || (Player.I != null && Player.I.Held == p)) continue;
                var pos = p.transform.position;
                if (new Vector2(pos.x - spot.pos.x, pos.z - spot.pos.z).magnitude > Radius || Mathf.Abs(pos.y - spot.pos.y) > 4f) continue;
                if (IsOdd(p) || !job.test(p)) continue;
                Take(gs, p);
                count++; got++;
            }
            if (got > 0)
            {
                Sfx.Play("coin", 0.6f);
                if (count < job.need) gs.Toast("Delivered " + count + " of " + job.need + " for " + job.who);
            }
            if (count >= job.need)
            {
                gs.coins += job.pay; gs.rep += job.rep;
                gs.Count(Ledger.Delivered); gs.Count(Ledger.Earned, job.pay);
                gs.Shout("Delivered!");
                gs.Toast(job.who + " pays " + job.pay + " coins · +" + job.rep + " rep");
                Sfx.Play("buy");
                lastJob = current;
                current = -1; count = 0; nextT = 35f;
            }
        }
        int lastJob = -1;

        static bool IsOdd(WoodPiece p)
        {
            foreach (var s in p.GetComponentsInChildren<WoodSegment>()) if (s.odd != 0) return true;
            return false;
        }

        static void Take(GameState gs, WoodPiece p)
        {
            foreach (var v in gs.Vehicles) v.Forget(p);
            p.Unstrap();
            var at = p.transform.position;
            for (int i = 0; i < 3; i++) FX.Puff(at + Random.insideUnitSphere * 0.4f, "#FFF8EC");
            FX.Coin(at + Vector3.up * 0.5f, new Vector3(0, 4f, 0), at.y - 0.3f);
            p.busy = true;
            Object.Destroy(p.gameObject);
        }

        // ---------- the buildings ----------
        static void Cottage(Transform root, Vector3 at)
        {
            var c = new GameObject("Plume's cottage").transform; c.SetParent(root, false);
            c.position = at + new Vector3(-7f, 0, 4f);
            c.eulerAngles = new Vector3(0, 160f, 0);
            Shapes.Box(c, new Vector3(5.4f, 3f, 4.2f), Shapes.Mat("#EFE2C2"), new Vector3(0, 1.5f, 0), Vector3.zero, true);
            var beam = Shapes.Mat("#6B4A2E");
            foreach (var x in new[] { -2.7f, 0f, 2.7f }) Shapes.Box(c, new Vector3(0.18f, 3f, 4.26f), beam, new Vector3(x, 1.5f, 0));
            Shapes.Box(c, new Vector3(5.46f, 0.18f, 4.26f), beam, new Vector3(0, 2.9f, 0));
            WorldBuilder.Roof(c, 5.4f, 4.2f, 3f, Shapes.Mat("#B5503A"));
            Shapes.Box(c, new Vector3(1.1f, 2f, 0.1f), Shapes.Mat("#5E8C6A"), new Vector3(1.2f, 1f, -2.13f));
            Shapes.Box(c, new Vector3(0.9f, 0.8f, 0.08f), Shapes.Glow("#F7C66B", 0.7f), new Vector3(-1.3f, 1.7f, -2.13f));
            Shapes.Box(c, new Vector3(0.6f, 1.6f, 0.6f), Shapes.Mat("#8A8A86"), new Vector3(1.8f, 4.1f, 0.8f));
            Shapes.Sign(c, "PLUME'S\nCOTTAGE", new Vector3(-1.3f, 2.55f, -2.2f), 0f, 1.6f, 0.6f);
            // a woodpile waiting to grow
            for (int i = 0; i < 3; i++) Shapes.Box(c, new Vector3(0.4f, 0.4f, 1.6f), Shapes.Mat("#9C6B3E"), new Vector3(3.3f, 0.2f + (i == 2 ? 0.38f : 0f), -0.6f + (i == 1 ? 0.45f : i == 2 ? 0.22f : 0f)));
        }

        static void Woodshed(Transform root, Vector3 at)
        {
            var s = new GameObject("Bram's woodshed").transform; s.SetParent(root, false);
            s.position = at + new Vector3(6f, 0, -2f);
            s.eulerAngles = new Vector3(0, -70f, 0);
            var wood = Shapes.Mat("#8A5A33");
            Shapes.Box(s, new Vector3(4.4f, 2.6f, 0.2f), wood, new Vector3(0, 1.3f, 1.4f), Vector3.zero, true);
            foreach (var x in new[] { -2.1f, 2.1f }) Shapes.Box(s, new Vector3(0.22f, 2.4f, 0.22f), wood, new Vector3(x, 1.2f, -1.3f), Vector3.zero, true);
            Shapes.Box(s, new Vector3(4.8f, 0.16f, 3.4f), Shapes.Mat("#5A3A24"), new Vector3(0, 2.55f, 0.05f), new Vector3(-8f, 0, 0), false);
            for (int r = 0; r < 3; r++) for (int i = 0; i < 6 - r; i++)
                Shapes.Box(s, new Vector3(0.36f, 0.36f, 1.5f), Shapes.Mat(i % 2 == 0 ? "#9C6B3E" : "#B07A45"), new Vector3(-1.6f + i * 0.42f + r * 0.21f, 0.18f + r * 0.34f, 0.5f), new Vector3(0, 90f, 0), false);
            Shapes.Sign(s, "BRAM'S WOODSHED", new Vector3(0, 2.2f, 1.25f), 180f, 2.6f, 0.5f);
        }

        static void LampShed(Transform root, Vector3 at)
        {
            var s = new GameObject("Wick's lamp shed").transform; s.SetParent(root, false);
            s.position = at + new Vector3(6f, 0, 3f);
            s.eulerAngles = new Vector3(0, 200f, 0);
            Shapes.Box(s, new Vector3(3.2f, 2.4f, 2.8f), Shapes.Mat("#5A6B5E"), new Vector3(0, 1.2f, 0), Vector3.zero, true);
            WorldBuilder.Roof(s, 3.2f, 2.8f, 2.4f, Shapes.Mat("#3F4A44"));
            Shapes.Box(s, new Vector3(0.9f, 1.8f, 0.08f), Shapes.Mat("#3B2E24"), new Vector3(0.6f, 0.9f, -1.42f));
            Shapes.Box(s, new Vector3(0.12f, 2.6f, 0.12f), Shapes.Mat("#5A4330"), new Vector3(-1.9f, 1.3f, -1.6f));
            Shapes.Box(s, new Vector3(0.36f, 0.36f, 0.36f), Shapes.Glow("#7FE3D0", 1.8f), new Vector3(-1.9f, 2.7f, -1.6f));
            Shapes.Sign(s, "WICK'S LAMPS", new Vector3(-0.5f, 1.95f, -1.45f), 0f, 1.6f, 0.45f);
        }
    }
}
