using UnityEngine;

namespace Timberfall
{
    // A tree that has just been cut through ("Timber! effects" switch). For its first moments it keeps
    // leaning on the trunk so it always goes over, slowly at first, and when it lands it makes a show
    // of it: a heavy crash, dust along the trunk, a burst of leaves and a little screen shake.
    //
    // The collision callback only takes note that the tree has landed. Everything it spawns happens in
    // the next Update, because making or destroying objects while Unity is still handing out collision
    // reports is what crashed the game when a tree hit the ground (fixed in 0.16.1).
    public class Faller : MonoBehaviour
    {
        Vector3 away;
        WoodKind kind;
        Rigidbody rb;
        WoodPiece piece;
        float t, len;
        bool down, done;

        public void Begin(Vector3 away, WoodKind kind, Rigidbody rb, float len)
        {
            this.away = away; this.kind = kind; this.rb = rb; this.len = len;
            piece = GetComponent<WoodPiece>();
            // keep the crown on until it lands, so the leaves burst off on impact rather than in mid-air
            if (piece != null) piece.HoldLeaves(9f);
        }

        void FixedUpdate()
        {
            if (rb == null || down || done) return;
            t += Time.fixedDeltaTime;
            // a steady lean near the top for the first half second, so the fall starts slow and builds
            if (t < 0.5f && !rb.isKinematic) rb.AddForceAtPosition(away * rb.mass * 3f, transform.TransformPoint(0, len * 0.85f, 0));
            // in case it settles without a hard hit (soft slope, caught on a branch)
            if (t > 0.8f && Vector3.Angle(transform.up, Vector3.up) > 70f && Compat.GetVel(rb).magnitude < 0.8f) down = true;
            if (t > 8f) done = true;
        }

        void OnCollisionEnter(Collision c)
        {
            if (down || done || t < 0.35f) return;
            if (c.relativeVelocity.sqrMagnitude < 4f) return;
            down = true;   // only a note: the show happens in Update, outside the physics step
        }

        void Update()
        {
            if (rb == null || done) { Finish(); return; }
            if (!down) return;
            done = true;
            try { Show(); }
            catch (System.Exception e) { Debug.LogWarning("Timberfall: skipped the tree landing effects (" + e.Message + ")"); }
            Finish();
        }

        void Finish()
        {
            if (piece != null) piece.HoldLeaves(0.5f);
            Destroy(this);
        }

        void Show()
        {
            // dust along the length of the trunk, where it meets the ground
            for (int i = 0; i <= 5; i++)
            {
                var p = transform.TransformPoint(0, len * i / 5f, 0);
                float gy = Terra.H(p.x, p.z);
                p.y = p.y - gy > 2f ? p.y - 0.3f : gy + 0.25f;   // landed up on a ledge, not on the ground below it
                FX.Dust(p, Random.Range(0.7f, 1.1f));
            }
            // a burst of leaves from the crown
            var crown = transform.TransformPoint(0, len, 0);
            FX.Leaves(crown + Vector3.up * 0.8f, Woods.Leaf(kind, 0), 8, 1.8f);
            FX.Leaves(crown + Vector3.up * 0.8f, Woods.Leaf(kind, 1), 6, 1.8f);
            // louder and shakier the closer you are
            float d = Player.I != null ? Vector3.Distance(Player.I.transform.position, transform.TransformPoint(0, len * 0.5f, 0)) : 20f;
            float near = Mathf.Clamp01(1f - (d - 5f) / 40f);
            Sfx.Play("crash", 0.35f + 0.65f * near);
            Player.Shake(0.55f * near);
            if (Dog.I != null && Dog.I.Friend && near > 0.3f) Dog.I.Bark();
        }
    }
}
