using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // Plot machines: the Densifier (5 buyable tiers, each adds sell value) and the Rattlebox Mill (planks).
    // No menus: drop wood into the hopper on top, watch it work, and it pops out of the front chute.
    public class Machine : MonoBehaviour
    {
        public enum Kind { Densifier, Mill, Workbench, Windbreak, Conveyor, Mat }   // the last two are only used for placement

        public struct Tier
        {
            public string mk, name, color;
            public float bonus, time;
            public int cap, price, rank;
            public Tier(string mk, string name, float bonus, float time, int cap, string color, int price, int rank)
            { this.mk = mk; this.name = name; this.bonus = bonus; this.time = time; this.cap = cap; this.color = color; this.price = price; this.rank = rank; }
        }

        public static readonly Tier[] Tiers =
        {
            new Tier("Mk I", "Crank Densifier", 0.15f, 8f, 1, "#8C6B4A", 2500, 1),
            new Tier("Mk II", "Steam Densifier", 0.30f, 5f, 1, "#5E8C6A", 7000, 2),
            new Tier("Mk III", "Ironbound Densifier", 0.50f, 4f, 2, "#4A4F57", 18000, 3),
            new Tier("Mk IV", "Frostcore Densifier", 0.75f, 3f, 2, "#7FB3D5", 45000, 4),
            new Tier("Mk V", "Heartwood Densifier", 1.00f, 3f, 3, "#C9A13B", 100000, 5),
        };

        public static Tier TierFor(float bonus)
        {
            var best = Tiers[0];
            foreach (var t in Tiers) if (Mathf.Abs(t.bonus - bonus) < Mathf.Abs(best.bonus - bonus)) best = t;
            return best;
        }

        public Kind kind;
        public int tier;
        class Job { public WoodPiece p; public float t; }
        readonly List<Job> jobs = new List<Job>();
        Transform look, press, spin;
        Vector3 steamPt;
        bool hasSteam;
        float rejectCool;

        // Workbench state: which recipe it makes and the planks waiting on it.
        public int recipe;
        public WoodKind loadKind;
        public float loadBonus;
        public readonly List<float> loaded = new List<float>();
        float craftT = -1f;
        TextMesh benchText;

        public bool Busy { get { return jobs.Count > 0 || craftT >= 0; } }
        // wood dropped in but not finished yet (saved as if it had just come out of the chute)
        public List<WoodPiece> Waiting { get { var l = new List<WoodPiece>(); foreach (var j in jobs) if (j.p != null) l.Add(j.p); return l; } }
        public Vector3 OutPoint { get { return transform.TransformPoint(0, 1f, -2f); } }
        public string Title { get { return NameFor(kind, tier); } }
        public static string NameFor(Kind k, int tier)
        {
            if (k == Kind.Mill) return "Rattlebox Mill";
            if (k == Kind.Workbench) return "Joiner's workbench";
            if (k == Kind.Windbreak) return "Windbreak panel";
            if (k == Kind.Conveyor) return "Conveyor section";
            if (k == Kind.Mat) return "Plank road mat";
            return Tiers[tier].name + " (" + Tiers[tier].mk + ")";
        }
        public Crafting.Recipe Recipe { get { return Crafting.Recipes[recipe]; } }
        public string BenchStatus
        {
            get
            {
                string s = Recipe.name + " · " + loaded.Count + " / " + Recipe.planks + " planks";
                if (loaded.Count > 0) s += " (" + (loadBonus > 0 ? "dense " : "") + Woods.Name(loadKind).ToLowerInvariant() + ")";
                if (craftT >= 0) s += " · crafting";
                return s;
            }
        }

        public void NextRecipe()
        {
            if (craftT >= 0) { GameState.I.Toast("Wait for the bench to finish"); return; }
            recipe = (recipe + 1) % Crafting.Recipes.Length;
            RefreshBench();
            GameState.I.Toast("Workbench set to " + Recipe.name + " (" + Recipe.planks + " planks)");
            Sfx.Play("clunk");
        }

        void RefreshBench()
        {
            if (benchText != null) benchText.text = Recipe.name.ToUpperInvariant() + "\n" + loaded.Count + " / " + Recipe.planks + " PLANKS";
        }

        public static Machine Create(Kind k, int tier, Vector3 pos, float yaw)
        {
            var g = new GameObject(NameFor(k, tier));
            g.transform.position = pos;
            g.transform.eulerAngles = new Vector3(0, yaw, 0);
            var m = g.AddComponent<Machine>();
            NetId.Assign(g);
            m.kind = k; m.tier = tier;
            var body = g.AddComponent<BoxCollider>();
            body.center = new Vector3(0, 0.6f, 0); body.size = new Vector3(2.4f, 1.2f, 2.2f);
            if (k == Kind.Workbench) { body.center = new Vector3(0, 0.54f, 0); body.size = new Vector3(2.6f, 1.08f, 1.6f); }
            var hop = new GameObject("Hopper");
            hop.transform.SetParent(g.transform, false);
            var tr = hop.AddComponent<BoxCollider>();
            tr.isTrigger = true; tr.center = new Vector3(0, 1.75f, 0.1f); tr.size = new Vector3(2.2f, 1.3f, 2f);
            hop.AddComponent<HopperTrigger>().machine = m;
            m.Rebuild();
            if (k == Kind.Mill) GameState.I.mill = m;
            else if (k == Kind.Workbench) GameState.I.workbench = m;
            else GameState.I.densifier = m;
            return m;
        }

        public void Rebuild()
        {
            if (look != null) Destroy(look.gameObject);
            look = new GameObject("Look").transform;
            look.SetParent(transform, false);
            var t = look;
            if (kind == Kind.Workbench) { BuildBench(t); return; }
            bool mill = kind == Kind.Mill;
            var bodyMat = mill ? Shapes.Mat("#7A4E2D") : Shapes.Mat(Tiers[tier].color, tier >= 2 ? 0.3f : 0f, 0.2f);
            Shapes.Box(t, new Vector3(2.4f, 1.2f, 2.2f), bodyMat, new Vector3(0, 0.6f, 0));
            // open funnel hopper
            var steel = Shapes.Mat("#8C979B", 0.5f, 0.4f);
            Shapes.Box(t, new Vector3(2.3f, 0.7f, 0.08f), steel, new Vector3(0, 1.55f, 1.05f), new Vector3(-25, 0, 0), false);
            Shapes.Box(t, new Vector3(2.3f, 0.7f, 0.08f), steel, new Vector3(0, 1.55f, -0.85f), new Vector3(25, 0, 0), false);
            Shapes.Box(t, new Vector3(0.08f, 0.7f, 2.1f), steel, new Vector3(1.15f, 1.55f, 0.1f), new Vector3(0, 0, 25), false);
            Shapes.Box(t, new Vector3(0.08f, 0.7f, 2.1f), steel, new Vector3(-1.15f, 1.55f, 0.1f), new Vector3(0, 0, -25), false);
            // front plate and output chute
            var plate = Shapes.Mat("#B8BDC2", 0.5f, 0.4f);
            Shapes.Box(t, new Vector3(1.4f, 0.9f, 0.08f), plate, new Vector3(0, 0.7f, -1.13f));
            Shapes.Box(t, new Vector3(1.2f, 0.1f, 1.1f), plate, new Vector3(0, 0.35f, -1.6f), new Vector3(-20, 0, 0), false);
            hasSteam = false; press = null; spin = null;
            if (mill)
            {
                spin = Shapes.Cyl(t, 0.6f, 0.06f, Shapes.Mat("#C9CDC8", 0.6f, 0.5f), new Vector3(1.25f, 1f, -0.4f), new Vector3(0, 0, 90)).transform;
                Shapes.Sign(t, "RATTLEBOX MILL", new Vector3(0, 0.85f, -1.2f), 0, 1.9f, 0.42f);
            }
            else
            {
                var dark = Shapes.Mat("#2E3236", 0.4f, 0.3f);
                Shapes.Box(t, new Vector3(0.2f, 2.2f, 0.2f), dark, new Vector3(1.05f, 1.9f, -0.2f));
                Shapes.Box(t, new Vector3(0.2f, 2.2f, 0.2f), dark, new Vector3(-1.05f, 1.9f, -0.2f));
                Shapes.Box(t, new Vector3(2.4f, 0.25f, 0.35f), dark, new Vector3(0, 3f, -0.2f));
                press = Shapes.Box(t, new Vector3(1.6f, 0.25f, 1f), Shapes.Mat("#3B3B3B"), new Vector3(0, 2.5f, -0.2f)).transform;
                var wheel = new GameObject("Crank").transform;
                wheel.SetParent(t, false); wheel.localPosition = new Vector3(1.32f, 0.9f, 0.3f);
                Shapes.Cyl(wheel, 0.45f, 0.08f, Shapes.Mat("#5A3A24"), Vector3.zero, new Vector3(0, 0, 90));
                Shapes.Box(wheel, new Vector3(0.1f, 0.1f, 0.5f), Shapes.Mat("#C9A13B", 0.5f, 0.4f), new Vector3(0.08f, 0.3f, 0));
                spin = wheel;
                if (tier >= 1)
                {
                    Shapes.Box(t, new Vector3(0.3f, 1.6f, 0.3f), Shapes.Mat("#C9A13B", 0.5f, 0.4f), new Vector3(-0.9f, 2f, 0.8f));
                    steamPt = new Vector3(-0.9f, 2.9f, 0.8f); hasSteam = true;
                }
                if (tier >= 2)
                    for (int i = -1; i <= 1; i += 2) for (int k = -1; k <= 1; k += 2)
                        Shapes.Box(t, Vector3.one * 0.14f, plate, new Vector3(i * 1.21f, 1f, k * 0.9f));
                Shapes.Sign(t, Tiers[tier].mk, new Vector3(0, 0.85f, -1.2f), 0, 0.9f, 0.42f, "#F2C14E", "#3B2E24");
            }
        }

        void BuildBench(Transform t)
        {
            var top = Shapes.Mat("#B07A45");
            var dark = Shapes.Mat("#5A3A24");
            Shapes.Box(t, new Vector3(2.6f, 0.16f, 1.6f), top, new Vector3(0, 1.0f, 0));
            for (int i = -1; i <= 1; i += 2) for (int j = -1; j <= 1; j += 2)
                    Shapes.Box(t, new Vector3(0.16f, 0.95f, 0.16f), dark, new Vector3(i * 1.15f, 0.47f, j * 0.65f));
            Shapes.Box(t, new Vector3(2.3f, 0.08f, 1.3f), dark, new Vector3(0, 0.3f, 0));
            // low rails so planks dropped on top stay put until they're taken in
            Shapes.Box(t, new Vector3(2.6f, 0.16f, 0.06f), dark, new Vector3(0, 1.16f, 0.78f));
            Shapes.Box(t, new Vector3(0.06f, 0.16f, 1.6f), dark, new Vector3(1.28f, 1.16f, 0));
            Shapes.Box(t, new Vector3(0.06f, 0.16f, 1.6f), dark, new Vector3(-1.28f, 1.16f, 0));
            // vise, saw and a tool rack
            var steel = Shapes.Mat("#8C979B", 0.5f, 0.4f);
            Shapes.Box(t, new Vector3(0.3f, 0.3f, 0.3f), steel, new Vector3(-1.05f, 1.2f, -0.6f));
            Shapes.Box(t, new Vector3(0.06f, 0.06f, 0.5f), steel, new Vector3(-1.05f, 1.2f, -0.9f));
            spin = Shapes.Cyl(t, 0.32f, 0.04f, Shapes.Mat("#C9CDC8", 0.6f, 0.5f), new Vector3(0.9f, 1.45f, 0.4f), new Vector3(0, 0, 90)).transform;
            Shapes.Box(t, new Vector3(2.2f, 0.8f, 0.08f), dark, new Vector3(0, 1.6f, 0.82f));
            for (int i = 0; i < 4; i++) Shapes.Box(t, new Vector3(0.06f, 0.5f, 0.06f), steel, new Vector3(-0.75f + i * 0.5f, 1.6f, 0.76f));
            Shapes.Sign(t, "WORKBENCH", new Vector3(0, 0.62f, -0.84f), 0, 1.5f, 0.32f);
            Shapes.Box(t, new Vector3(2.2f, 0.55f, 0.06f), dark, new Vector3(0, 2.3f, 0.82f));
            benchText = Shapes.Text(t, "", new Vector3(0, 2.3f, 0.78f), 0.2f, Shapes.Hex("#F2C14E"), 0f);
            RefreshBench();
        }

        public void Feed(WoodPiece p)
        {
            if (p == null || p.busy || p.strappedTo != null) return;
            if (Player.I != null && Player.I.Held == p) Player.I.Drop();
            string reject = null;
            if (p.MaxSize() > 4.6f) reject = "Too big for the hopper. Cut it shorter";
            else if (p.good) reject = "That's already crafted. Sell it or fill a commission";
            else if (kind == Kind.Mill && p.plank) reject = "Already planks";
            else if (kind == Kind.Densifier && p.Bonus > 0) reject = "Already dense";
            else if (kind == Kind.Workbench && !p.plank) reject = "The workbench only takes planks. Mill your logs first";
            else if (kind == Kind.Workbench && loaded.Count > 0 && (p.Kind != loadKind || Mathf.Abs(p.Bonus - loadBonus) > 0.01f))
                reject = "Keep one wood per piece: the bench holds " + (loadBonus > 0 ? "dense " : "") + Woods.Name(loadKind).ToLowerInvariant() + " planks";
            else if (kind == Kind.Workbench && craftT >= 0) reject = "Busy crafting. Try again in a moment";
            if (reject != null)
            {
                Compat.SetVel(p.rb, new Vector3(Random.Range(-2f, 2f), 5f, Random.Range(-2f, 2f)) - transform.forward * 2f);
                if (rejectCool <= 0) { GameState.I.Toast(reject); Sfx.Play("clunk"); rejectCool = 1f; }
                return;
            }
            if (kind == Kind.Workbench)
            {
                if (loaded.Count == 0) { loadKind = p.Kind; loadBonus = p.Bonus; }
                loaded.Add(p.plankValue);
                p.busy = true;
                Destroy(p.gameObject);
                RefreshBench();
                Sfx.Play("clunk");
                if (loaded.Count < Recipe.planks) GameState.I.Toast(Recipe.name + ": " + loaded.Count + " / " + Recipe.planks + " planks");
                return;
            }
            p.busy = true;
            p.gameObject.SetActive(false);
            jobs.Add(new Job { p = p });
            Sfx.Play("clunk");
        }

        void FinishCraft()
        {
            int need = Recipe.planks;
            float sum = 0;
            for (int i = 0; i < need && loaded.Count > 0; i++) { sum += loaded[0]; loaded.RemoveAt(0); }
            var outPos = transform.TransformPoint(0, 1.2f, -1.9f);
            var o = Crafting.MakeGood(outPos, transform.rotation, recipe, loadKind, sum * Recipe.mult, loadBonus);
            Compat.SetVel(o.rb, -transform.forward * 2f + Vector3.up);
            GameState.I.Toast("Made a " + Recipe.name.ToLowerInvariant() + "! Worth about " + o.Value());
            Sfx.Play("buy");
            RefreshBench();
        }

        // Restores a saved workbench load.
        public void LoadBench(int r, int k, float b, List<float> vals)
        {
            recipe = Mathf.Clamp(r, 0, Crafting.Recipes.Length - 1);
            loadKind = (WoodKind)k; loadBonus = b;
            loaded.Clear(); if (vals != null) loaded.AddRange(vals);
            RefreshBench();
        }

        void Finish(WoodPiece p)
        {
            var outPos = transform.TransformPoint(0, 1f, -2f);
            WoodPiece o;
            if (kind == Kind.Mill)
            {
                float val = p.RawValue() * 2.5f, b = p.Bonus;
                var k = p.Kind;
                Destroy(p.gameObject);
                o = WoodPiece.MakePlanks(outPos, transform.rotation * Quaternion.Euler(0, 90, 0), k, val, b);
                GameState.I.Toast("Planks! Worth about " + o.Value());
            }
            else
            {
                o = p;
                p.Densify(Tiers[tier].bonus);
                p.transform.position = outPos;
                p.gameObject.SetActive(true);
                p.busy = false;
                GameState.I.Toast("Squeezed! +" + Mathf.RoundToInt(Tiers[tier].bonus * 100) + "% value");
            }
            Compat.SetVel(o.rb, -transform.forward * 2.5f + Vector3.up);
            Sfx.Play("clunk");
        }

        void Update()
        {
            float dt = Time.deltaTime;
            rejectCool -= dt;
            if (kind == Kind.Workbench)
            {
                if (craftT < 0 && loaded.Count >= Recipe.planks) { craftT = 0; Sfx.Play("chop"); }
                if (craftT >= 0)
                {
                    craftT += dt;
                    if (Random.value < dt * 5f) FX.Puff(transform.TransformPoint(0, 1.3f, 0), "#E8C79A");
                    if (craftT >= 4f) { craftT = -1f; FinishCraft(); }
                }
                if (spin != null) spin.Rotate((craftT >= 0 ? 900f : 0f) * dt, 0, 0, Space.Self);
                if (look != null) look.localPosition = craftT >= 0 ? new Vector3(0, Mathf.Sin(Time.time * 30f) * 0.01f, 0) : Vector3.zero;
                return;
            }
            int cap = kind == Kind.Mill ? 1 : Tiers[tier].cap;
            float time = kind == Kind.Mill ? 3f : Tiers[tier].time;
            for (int i = 0; i < Mathf.Min(cap, jobs.Count); i++)
            {
                jobs[i].t += dt;
                if (jobs[i].t >= time) { var p = jobs[i].p; jobs.RemoveAt(i); i--; if (p != null) Finish(p); }
            }
            bool busy = Busy;
            if (spin != null) spin.Rotate(busy ? (kind == Kind.Mill ? 1400f : 240f) * dt : (kind == Kind.Mill ? 90f : 0f) * dt, 0, 0, Space.Self);
            if (press != null) { var lp = press.localPosition; lp.y = busy ? 2.1f + Mathf.Abs(Mathf.Sin(Time.time * 3f)) * 0.45f : 2.5f; press.localPosition = lp; }
            if (look != null) look.localPosition = busy ? new Vector3(0, Mathf.Sin(Time.time * 40f) * 0.015f, 0) : Vector3.zero;
            if (busy && Random.value < dt * 3f) FX.Puff(transform.TransformPoint(0, 1.4f, -1.2f), kind == Kind.Mill ? "#E8C79A" : "#F4EFE6");
            if (busy && hasSteam && Random.value < dt * 4f) FX.Puff(transform.TransformPoint(steamPt), "#FFFFFF");
        }
    }

}
