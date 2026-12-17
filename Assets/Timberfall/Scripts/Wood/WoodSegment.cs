using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // One square length of wood (trunk or branch), pivot at its base, growing along local +Y.
    // You can cut it anywhere: hitting the same height cuts deeper, a different height starts a new cut.
    // When a cut goes all the way through, everything above it becomes a new loose WoodPiece.
    public class WoodSegment : MonoBehaviour
    {
        public float L, W, bonus;
        public WoodKind kind;
        public int odd;   // wood from an oddity tree (see Oddities): its own bark and a higher price
        public int trait; // prize wood (v0.21, see Woods.TraitName): worth half as much again
        public bool branch;

        public class Cut { public float h, depth; public Vector3 normal; public GameObject mark, shade; }
        public readonly List<Cut> cuts = new List<Cut>();

        Transform vis, capTop, capBot;
        BoxCollider col;
        const float Tol = 0.18f;

        public static WoodSegment Create(Transform parent, Vector3 localPos, Quaternion localRot, float L, float W, WoodKind k, bool branch, float bonus)
        {
            var g = new GameObject(branch ? "Branch" : "Log");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localRotation = localRot;
            var s = g.AddComponent<WoodSegment>();
            s.L = L; s.W = W; s.kind = k; s.branch = branch; s.bonus = bonus;
            s.Build();
            return s;
        }

        public void Build()
        {
            if (vis == null)
            {
                vis = Shapes.Box(transform, Vector3.one, Woods.Bark(kind, bonus), Vector3.zero).transform;
                vis.name = "Bark";
                capTop = Shapes.Box(transform, Vector3.one, Woods.Ring(kind, bonus), Vector3.zero).transform;
                capBot = Shapes.Box(transform, Vector3.one, Woods.Ring(kind, bonus), Vector3.zero).transform;
                capTop.name = capBot.name = "Rings";
                col = gameObject.AddComponent<BoxCollider>();
            }
            vis.localPosition = new Vector3(0, L / 2f, 0);
            vis.localScale = new Vector3(W, L, W);
            capTop.localPosition = new Vector3(0, L - 0.005f, 0);
            capBot.localPosition = new Vector3(0, 0.005f, 0);
            capTop.localScale = capBot.localScale = new Vector3(W * 0.86f, 0.02f, W * 0.86f);
            Material side, end;
            if (bonus > 0)
            {
                // through the densifier: bark off, the tree's own wood showing (see Woods.Bare)
                side = Woods.Bare(kind, bonus, odd);
                end = Woods.BareEnd(kind, bonus, odd);
                // the twistwood's spiral bands become its spiral grain
                foreach (Transform ch in transform)
                    if (ch.name == "Twist band") { var r = ch.GetComponent<MeshRenderer>(); if (r != null) r.sharedMaterial = Shapes.Mat("#" + ColorUtility.ToHtmlStringRGB(Woods.BareColor(kind, bonus, odd) * 0.78f)); }
            }
            else
            {
                var ob = odd != 0 ? Oddities.Bark(odd) : null;
                var or = odd != 0 ? Oddities.Ring(odd) : null;
                side = ob != null ? ob : Woods.Bark(kind, 0f);
                end = or != null ? or : Woods.Ring(kind, 0f);
            }
            vis.GetComponent<MeshRenderer>().sharedMaterial = side;
            capTop.GetComponent<MeshRenderer>().sharedMaterial = capBot.GetComponent<MeshRenderer>().sharedMaterial = end;
            col.center = vis.localPosition;
            col.size = vis.localScale;
        }

        public bool IsStandingTrunk
        {
            get { var t = GetComponentInParent<TreeRoot>(); return t != null && t.trunk == this; }
        }

        // Returns the cut being aimed at (or null for a fresh spot) and the local height.
        public Cut CutNear(Vector3 worldPoint, out float y)
        {
            var lp = transform.InverseTransformPoint(worldPoint);
            y = Mathf.Clamp(lp.y, 0.12f, L - 0.08f);
            foreach (var c in cuts) if (Mathf.Abs(c.h - y) < Tol) return c;
            return null;
        }

        // v0.22: slow and weighty. A pine trunk takes 12 flint swings, 7 iron, 4 steel, 3 Ridgeforged, 2 Emberglass.
        // Emberwood is the toughest: about 5 swings with the Ridgeforged axe, 3 with the Emberglass.
        // Branches are thin and come off in about half the swings of a trunk.
        public float PerHit(float power)
        {
            float tough = kind == WoodKind.Birch ? 1.4f : kind == WoodKind.Ember ? 1.5f : kind == WoodKind.Star ? 1.3f : kind == WoodKind.Frost ? 1.4f : kind == WoodKind.Puff ? 0.7f : kind == WoodKind.Jade ? 1.3f : kind == WoodKind.Brink ? 1.5f : 1f;
            return power * 0.06f / Mathf.Max(0.08f, W * 0.5f) / tough * (branch ? 1.6f : 1f);
        }

        // swings left to get through a cut that is already this deep
        public int SwingsLeft(float depth, float power)
        {
            float per = PerHit(power);
            return per <= 0 ? 99 : Mathf.Max(1, Mathf.CeilToInt((1f - depth) / per - 0.001f));
        }

        public void Hit(Vector3 worldPoint, float power, Vector3 chopperPos)
        {
            // cut through and groaning over (v0.23): nothing more to do but get out of the way
            var standingIn = GetComponentInParent<TreeRoot>();
            if (standingIn != null && standingIn.trunk == this && standingIn.Toppling) return;
            float y;
            var c = CutNear(worldPoint, out y);
            if (c == null)
            {
                var lp = transform.InverseTransformPoint(worldPoint);
                var n = Mathf.Abs(lp.x) > Mathf.Abs(lp.z) ? new Vector3(Mathf.Sign(lp.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(lp.z));
                c = new Cut { h = y, normal = n };
                cuts.Add(c);
            }
            float before = c.depth;
            c.depth += PerHit(power);
            DrawCut(c);
            // puffwood is a mushroom: every hit puffs out a little cloud of spores (v0.21)
            if (kind == WoodKind.Puff) for (int i = 0; i < 3; i++) FX.Puff(worldPoint + Random.insideUnitSphere * 0.35f, i == 0 ? "#F1E8FF" : "#D6C3EE");
            // an apple tree you chop shakes a few apples loose from its crown (v0.21): eat one for a burst of speed
            if (kind == WoodKind.Apple && !branch)
            {
                var at = GetComponentInParent<TreeRoot>();
                if (at != null && at.trunk == this && !at.felled && at.apples > 0 && Random.value < 0.55f)
                {
                    at.apples--;
                    Apple.Drop(at.transform.position + Vector3.up * 4.2f + new Vector3(Random.Range(-1.4f, 1.4f), 0, Random.Range(-1.4f, 1.4f)));
                }
            }
            // nearly through a standing trunk: it groans and leans away from you
            // v0.23: and again, louder and further, when it's nearly through
            bool creak1 = before < 0.6f && c.depth >= 0.6f, creak2 = before < 0.85f && c.depth >= 0.85f;
            if ((creak1 || creak2) && c.depth < 1f && Features.On("juice"))
            {
                var tree = GetComponentInParent<TreeRoot>();
                if (tree != null && tree.trunk == this && !tree.felled)
                {
                    var away = transform.position - chopperPos; away.y = 0;
                    tree.Creak(away, creak2 ? 5f : 3f);
                    Sfx.Play("creak", creak2 ? 1f : 0.8f);
                }
            }
            if (c.depth >= 1f)
            {
                // a standing trunk doesn't drop the instant you're through (v0.23): it groans and tips for a
                // moment first, then goes (TreeRoot.Topple calls Fell when it's time)
                var tree = GetComponentInParent<TreeRoot>();
                if (tree != null && tree.trunk == this && !tree.felled && Features.On("juice")) tree.Topple(this, c, chopperPos);
                else Split(c, chopperPos);
            }
        }

        // TreeRoot.Topple calls this once the trunk has finished groaning
        public void Fell(Cut c, Vector3 chopperPos) { if (cuts.Contains(c)) Split(c, chopperPos); }

        void DrawCut(Cut c)
        {
            if (c.mark == null) { c.mark = Shapes.Box(transform, Vector3.one, Woods.CutMat, Vector3.zero); c.mark.name = "Cut"; }
            // v0.23: the notch opens wider as it goes deeper, with a dark groove at its heart that grows with it
            float d = Mathf.Clamp(c.depth, 0.08f, 1f), th = 0.12f + 0.2f * d;
            c.mark.transform.localPosition = c.normal * (W / 2f - W * d / 2f + 0.012f) + Vector3.up * c.h;
            bool alongX = Mathf.Abs(c.normal.x) > 0;
            c.mark.transform.localScale = alongX
                ? new Vector3(W * d + 0.02f, th, W * 1.04f)
                : new Vector3(W * 1.04f, th, W * d + 0.02f);
            if (c.shade == null) { c.shade = Shapes.Box(transform, Vector3.one, Shapes.Mat("#5A3A24"), Vector3.zero); c.shade.name = "Notch"; }
            float sh = th * (0.2f + 0.3f * d), sw = W * (0.5f + 0.45f * d);
            c.shade.transform.localPosition = c.normal * (W / 2f + 0.014f) + Vector3.up * (c.h - th * 0.12f);
            c.shade.transform.localScale = alongX ? new Vector3(0.012f, sh, sw) : new Vector3(sw, sh, 0.012f);
        }

        // The trick for the tree you've just felled, if you pulled it off (see Woods.TraitName), or 0.
        public static int FellTrait(WoodKind k, Vector3 at)
        {
            if (k == WoodKind.Birch && Wind.I != null && Wind.I.Gusting && Terra.OnRidge(at)) return 1;
            if (k == WoodKind.Willow && DayNight.I != null && DayNight.I.Night) return 2;
            return 0;
        }

        void Split(Cut c, Vector3 chopperPos)
        {
            float h = c.h;
            if (c.mark != null) Destroy(c.mark);
            if (c.shade != null) Destroy(c.shade);
            cuts.Remove(c);

            var tree = GetComponentInParent<TreeRoot>();
            bool standing = tree != null && tree.trunk == this;
            var oldPiece = GetComponentInParent<WoodPiece>();

            // new loose top part, same orientation, starting at the cut
            var topGo = new GameObject(branch ? "Branch" : "Log");
            topGo.transform.position = transform.TransformPoint(0, h, 0);
            topGo.transform.rotation = transform.rotation;
            topGo.transform.localScale = transform.lossyScale;
            var top = topGo.AddComponent<WoodSegment>();
            top.L = L - h; top.W = W; top.kind = kind; top.branch = branch; top.bonus = bonus; top.odd = odd; top.trait = trait;
            top.Build();

            // everything attached above the cut goes with the top part
            var move = new List<Transform>();
            foreach (Transform ch in transform)
            {
                if (ch == vis || ch == capTop || ch == capBot) continue;
                if (ch.localPosition.y >= h - 0.01f) move.Add(ch);
            }
            foreach (var t in move) t.SetParent(topGo.transform, true);
            foreach (var k in cuts.ToArray())
                if (k.h > h) { k.h -= h; cuts.Remove(k); top.cuts.Add(k); }

            L = h;
            Build();

            var piece = topGo.AddComponent<WoodPiece>();
            piece.Init();
            if (oldPiece != null) oldPiece.Recalc();

            var gs = GameState.I;
            if (standing)
            {
                tree.Felled();
                // each forest's trick (v0.21): windbirch felled in a gust, willow felled at night
                int tr = FellTrait(kind, topGo.transform.position);
                if (tr != 0 && piece.SetTrait(tr) && gs != null)
                {
                    gs.Toast(Woods.TraitName(tr) + " " + Woods.Name(kind).ToLowerInvariant() + "! Every log from this tree should fetch more");
                    FX.Sparkle(topGo.transform.position + Vector3.up * 1.5f);
                    Sfx.Play("chime", 0.5f);
                }
                // trees fall away from you
                var away = topGo.transform.position - chopperPos; away.y = 0;
                if (away.sqrMagnitude < 0.01f) away = Vector3.right;
                away.Normalize();
                if (Features.On("juice"))
                {
                    // a slower, heavier fall: a gentle shove, then Faller keeps leaning on it and makes a show of the landing
                    piece.rb.AddForceAtPosition(away * piece.rb.mass * 1.2f, topGo.transform.TransformPoint(0, top.L * 0.8f, 0), ForceMode.Impulse);
                    topGo.AddComponent<Faller>().Begin(away, kind, piece.rb, top.L);
                    if (gs != null) gs.Shout("Timber!");
                    Sfx.Play("crack", 0.9f);
                    Player.HitStop(0.07f);
                    Player.Shake(0.3f);
                }
                else
                {
                    piece.rb.AddForceAtPosition(away * piece.rb.mass * 2.5f, topGo.transform.TransformPoint(0, top.L * 0.8f, 0), ForceMode.Impulse);
                    if (gs != null) gs.Toast("Timber!");
                    Sfx.Play("clunk");
                }
            }
            else if (gs != null) gs.Toast(branch ? "Crack!" : "Chop!");
        }
    }
}
