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
        public bool branch;

        public class Cut { public float h, depth; public Vector3 normal; public GameObject mark; }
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

        public void Hit(Vector3 worldPoint, float power, Vector3 chopperPos)
        {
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
            // v0.17: about 7 flint hits through a pine trunk, 5 with iron, 3 with steel, 2 or 3 with the Ridgeforged axe
            // emberwood is the toughest: about 4 hits through a trunk with the Ridgeforged axe, 3 with the Emberglass
            c.depth += power * 0.06f / Mathf.Max(0.08f, W * 0.5f) / (kind == WoodKind.Birch ? 1.4f : kind == WoodKind.Ember ? 1.5f : kind == WoodKind.Star ? 1.3f : 1f);
            DrawCut(c);
            // nearly through a standing trunk: it groans and leans away from you
            if (before < 0.6f && c.depth >= 0.6f && c.depth < 1f && Features.On("juice"))
            {
                var tree = GetComponentInParent<TreeRoot>();
                if (tree != null && tree.trunk == this && !tree.felled)
                {
                    var away = transform.position - chopperPos; away.y = 0;
                    tree.Creak(away);
                    Sfx.Play("creak", 0.8f);
                }
            }
            if (c.depth >= 1f) Split(c, chopperPos);
        }

        void DrawCut(Cut c)
        {
            if (c.mark == null) { c.mark = Shapes.Box(transform, Vector3.one, Woods.CutMat, Vector3.zero); c.mark.name = "Cut"; }
            float d = Mathf.Clamp(c.depth, 0.08f, 1f), th = 0.14f + 0.06f * d;
            c.mark.transform.localPosition = c.normal * (W / 2f - W * d / 2f + 0.012f) + Vector3.up * c.h;
            c.mark.transform.localScale = Mathf.Abs(c.normal.x) > 0
                ? new Vector3(W * d + 0.02f, th, W * 1.04f)
                : new Vector3(W * 1.04f, th, W * d + 0.02f);
        }

        void Split(Cut c, Vector3 chopperPos)
        {
            float h = c.h;
            if (c.mark != null) Destroy(c.mark);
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
            top.L = L - h; top.W = W; top.kind = kind; top.branch = branch; top.bonus = bonus; top.odd = odd;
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
