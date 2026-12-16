using UnityEngine;

namespace Timberfall
{
    // A loose physics piece of wood (a log with whatever was attached, or a stack of planks).
    // Its value comes from its size, wood type, milling and densifying.
    public class WoodPiece : MonoBehaviour
    {
        public Rigidbody rb;
        public bool plank;
        public bool good;          // a crafted item from the workbench
        public int recipe;
        public WoodKind plankKind;
        public float plankValue, plankBonus;
        public bool busy;          // inside a machine or being sold
        public Vehicle strappedTo;
        float leafTimer = 1.4f, burnT;

        public void Init()
        {
            rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            Compat.SetDamping(rb, 0.05f, 0.2f);
            // pieces that end up overlapping (a stack, a log dropped into another) ease apart instead of flying
            rb.maxDepenetrationVelocity = 4f;
            Recalc();
            if (NetId.Of(this) == 0) NetId.Assign(gameObject);
            if (GameState.I != null && !GameState.I.pieces.Contains(this)) GameState.I.pieces.Add(this);
        }

        public void Recalc()
        {
            if (rb == null) return;
            float v = 0;
            if (good) v = 0.3f + Crafting.Recipes[recipe].planks * 0.12f;
            else if (plank) v = 0.4f;
            else foreach (var s in GetComponentsInChildren<WoodSegment>()) v += s.L * s.W * s.W;
            // puffwood (v0.21) is light and springy: its logs bounce, tumble and throw a long way
            rb.mass = Mathf.Clamp(v * 60f * (Kind == WoodKind.Puff ? 0.35f : 1f), 2f, 250f);
        }

        // A falling tree keeps its crown until it lands (see Faller), then sheds it shortly after.
        public void HoldLeaves(float secs) { if (leafTimer > 0) leafTimer = secs; }

        static bool Bad(Vector3 v) { return float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) || float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z); }

        void Update()
        {
            // safety net: a piece knocked to an impossible place by a physics glitch is put back on the plot
            // before the bad numbers can spread to everything it touches
            if (!busy && strappedTo == null && rb != null && (Bad(transform.position) || Bad(Compat.GetVel(rb)) || Bad(rb.angularVelocity)))
            {
                transform.position = Terra.At(Terra.PX, Terra.PZ) + Vector3.up * 3f;
                transform.rotation = Quaternion.identity;
                if (!rb.isKinematic) { Compat.SetVel(rb, Vector3.zero); rb.angularVelocity = Vector3.zero; }
                return;
            }
            if (leafTimer > 0)
            {
                leafTimer -= Time.deltaTime;
                if (leafTimer <= 0)
                {
                    foreach (var l in GetComponentsInChildren<Leaf>())
                    {
                        var r = l.GetComponentInChildren<MeshRenderer>();
                        FX.Chips(l.transform.position, r != null ? r.sharedMaterial : Woods.Leaf(WoodKind.Apple, 0), 10, 7f);
                        Destroy(l.gameObject);
                    }
                }
            }
            if (!busy && transform.position.y < -20f) { transform.position = Terra.At(Terra.PX, Terra.PZ) + Vector3.up * 3f; Compat.SetVel(rb, Vector3.zero); }
            // on Cinderpeak a log that rolls into the lava burns up (v0.18)
            if (!busy && strappedTo == null && rb != null && transform.position.x > 140f)
            {
                burnT -= Time.deltaTime;
                if (burnT <= 0f) { burnT = 0.2f; if (Volcano.InLava(rb.worldCenterOfMass, 0.75f)) Volcano.Burn(this); }
            }
        }

        void OnDestroy() { if (GameState.I != null) GameState.I.pieces.Remove(this); }

        public WoodKind Kind
        {
            get
            {
                if (plank || good) return plankKind;
                var s = GetComponent<WoodSegment>();
                if (s == null) s = GetComponentInChildren<WoodSegment>();
                return s != null ? s.kind : WoodKind.Pine;
            }
        }

        public float Bonus
        {
            get
            {
                if (plank || good) return plankBonus;
                var s = GetComponent<WoodSegment>();
                if (s == null) s = GetComponentInChildren<WoodSegment>();
                return s != null ? s.bonus : 0f;
            }
        }

        public int Value()
        {
            if (plank || good) return Mathf.Max(1, Mathf.RoundToInt(plankValue * (1f + plankBonus)));
            float v = 0;
            foreach (var s in GetComponentsInChildren<WoodSegment>())
                v += s.L * (s.W * 0.5f) * (s.W * 0.5f) * Woods.Mult(s.kind) * (1f + s.bonus) * (s.odd != 0 ? Oddities.Mult(s.odd) : 1f) * (s.trait != 0 ? Woods.TraitMult : 1f);
            return Mathf.Max(1, Mathf.RoundToInt(v * 120f));   // v0.22: 80 -> 120, every tree is worth more now it takes longer to fell
        }

        // prize wood (v0.21): the trick of the forest it came from, or 0
        public int Trait
        {
            get
            {
                if (plank || good) return 0;
                foreach (var s in GetComponentsInChildren<WoodSegment>()) if (s.trait != 0) return s.trait;
                return 0;
            }
        }

        // Marks every length of this piece as prize wood of the given kind. False if it already was.
        public bool SetTrait(int t)
        {
            if (plank || good || Trait != 0) return false;
            foreach (var s in GetComponentsInChildren<WoodSegment>()) s.trait = t;
            return true;
        }

        public float RawValue() { return Value() / (1f + Bonus); }

        public string Label()
        {
            string s = Woods.Name(Kind) + (plank ? " planks" : " wood");
            if (good) s = Woods.Name(Kind).ToLowerInvariant() + " " + Crafting.Recipes[recipe].name.ToLowerInvariant();
            if (Bonus > 0) s = "Dense " + s.ToLowerInvariant() + " (" + Machine.TierFor(Bonus).mk + ")";
            else if (good) s = char.ToUpperInvariant(s[0]) + s.Substring(1);
            int t = Trait;
            if (t != 0) s = Woods.TraitName(t) + " " + char.ToLowerInvariant(s[0]) + s.Substring(1);
            return s;
        }

        public float MaxSize()
        {
            var rs = GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return 0;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        }

        public void Densify(float b)
        {
            if (plank)
            {
                plankBonus = b;
                foreach (var r in GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = Woods.Plank(plankKind, b);
            }
            else
            {
                foreach (var s in GetComponentsInChildren<WoodSegment>()) { s.bonus = b; s.Build(); }
            }
            transform.localScale *= 0.9f;
            Recalc();
        }

        public static WoodPiece MakePlanks(Vector3 pos, Quaternion rot, WoodKind k, float value, float bonus)
        {
            var g = new GameObject("Planks");
            g.transform.position = pos;
            g.transform.rotation = rot;
            for (int i = 0; i < 3; i++)
                Shapes.Box(g.transform, new Vector3(2.4f, 0.12f, 0.34f), Woods.Plank(k, bonus),
                    new Vector3(0, 0.07f + i * 0.13f, i == 1 ? 0.18f : -0.18f + (i == 2 ? 0.18f : 0f)), Vector3.zero, true);
            var p = g.AddComponent<WoodPiece>();
            p.plank = true; p.plankKind = k; p.plankValue = value; p.plankBonus = bonus;
            p.leafTimer = 0;
            p.Init();
            return p;
        }

        // Strapping holds the piece still on a vehicle bed.
        public void StrapTo(Vehicle v)
        {
            strappedTo = v;
            rb.isKinematic = true;
            transform.SetParent(v.transform, true);
            foreach (var a in GetComponentsInChildren<Collider>()) foreach (var b in v.Colliders) Physics.IgnoreCollision(a, b, true);
        }

        public void Unstrap()
        {
            if (strappedTo == null) return;
            var v = strappedTo;
            strappedTo = null;
            transform.SetParent(null, true);
            rb.isKinematic = false;
            Compat.SetVel(rb, Compat.GetVel(v.rb));
            foreach (var a in GetComponentsInChildren<Collider>()) foreach (var b in v.Colliders) Physics.IgnoreCollision(a, b, false);
        }
    }
}
