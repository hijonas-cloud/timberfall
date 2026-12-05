using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // Plot machines: the Densifier (5 buyable tiers, each adds sell value) and the Rattlebox Mill (planks).
    // No menus: drop wood into the hopper on top, watch it work, and it pops out of the front chute.
    public class Machine : MonoBehaviour
    {
        public enum Kind { Densifier, Mill }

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
            new Tier("Mk I", "Crank Densifier", 0.15f, 8f, 1, "#8C6B4A", 450, 0),
            new Tier("Mk II", "Steam Densifier", 0.30f, 5f, 1, "#5E8C6A", 2400, 1),
            new Tier("Mk III", "Ironbound Densifier", 0.50f, 4f, 2, "#4A4F57", 8000, 2),
            new Tier("Mk IV", "Frostcore Densifier", 0.75f, 3f, 2, "#7FB3D5", 32000, 4),
            new Tier("Mk V", "Heartwood Densifier", 1.00f, 3f, 3, "#C9A13B", 90000, 6),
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

        public bool Busy { get { return jobs.Count > 0; } }
        public string Title { get { return kind == Kind.Mill ? "Rattlebox Mill" : Tiers[tier].name + " (" + Tiers[tier].mk + ")"; } }

        public static Machine Create(Kind k, int tier, Vector3 pos, float yaw)
        {
            var g = new GameObject(k == Kind.Mill ? "Rattlebox Mill" : "Densifier");
            g.transform.position = pos;
            g.transform.eulerAngles = new Vector3(0, yaw, 0);
            var m = g.AddComponent<Machine>();
            m.kind = k; m.tier = tier;
            var body = g.AddComponent<BoxCollider>();
            body.center = new Vector3(0, 0.6f, 0); body.size = new Vector3(2.4f, 1.2f, 2.2f);
            var hop = new GameObject("Hopper");
            hop.transform.SetParent(g.transform, false);
            var tr = hop.AddComponent<BoxCollider>();
            tr.isTrigger = true; tr.center = new Vector3(0, 1.75f, 0.1f); tr.size = new Vector3(2.2f, 1.3f, 2f);
            hop.AddComponent<HopperTrigger>().machine = m;
            m.Rebuild();
            if (k == Kind.Mill) GameState.I.mill = m; else GameState.I.densifier = m;
            return m;
        }

        public void Rebuild()
        {
            if (look != null) Destroy(look.gameObject);
            look = new GameObject("Look").transform;
            look.SetParent(transform, false);
            var t = look;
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

        public void Feed(WoodPiece p)
        {
            if (p == null || p.busy || p.strappedTo != null) return;
            if (Player.I != null && Player.I.Held == p) Player.I.Drop();
            string reject = null;
            if (p.MaxSize() > 4.6f) reject = "Too big for the hopper. Cut it shorter";
            else if (kind == Kind.Mill && p.plank) reject = "Already planks";
            else if (kind == Kind.Densifier && p.Bonus > 0) reject = "Already dense";
            if (reject != null)
            {
                Compat.SetVel(p.rb, new Vector3(Random.Range(-2f, 2f), 5f, Random.Range(-2f, 2f)) - transform.forward * 2f);
                if (rejectCool <= 0) { GameState.I.Toast(reject); Sfx.Play("clunk"); rejectCool = 1f; }
                return;
            }
            p.busy = true;
            p.gameObject.SetActive(false);
            jobs.Add(new Job { p = p });
            Sfx.Play("clunk");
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
