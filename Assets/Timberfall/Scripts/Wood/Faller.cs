using UnityEngine;

namespace Timberfall
{
    // A tree that has just been cut through ("Timber! effects" switch). For its first moments it keeps
    // leaning on the trunk so it always goes over, slowly at first, and when it lands it makes a show
    // of it: a heavy crash, dust along the trunk, a burst of leaves and a little screen shake.
    public class Faller : MonoBehaviour
    {
        Vector3 away;
        WoodKind kind;
        Rigidbody rb;
        float t, len;
        bool landed;

        public void Begin(Vector3 away, WoodKind kind, Rigidbody rb, float len)
        {
            this.away = away; this.kind = kind; this.rb = rb; this.len = len;
        }

        void FixedUpdate()
        {
            if (rb == null || landed) { Destroy(this); return; }
            t += Time.fixedDeltaTime;
            // a steady lean near the top for the first half second, so the fall starts slow and builds
            if (t < 0.5f) rb.AddForceAtPosition(away * rb.mass * 3f, transform.TransformPoint(0, len * 0.85f, 0));
            // in case it settles without a hard hit (soft slope, caught on a branch)
            if (t > 0.8f && Vector3.Angle(transform.up, Vector3.up) > 70f && Compat.GetVel(rb).magnitude < 0.8f) Land();
            if (t > 8f) Destroy(this);
        }

        void OnCollisionEnter(Collision c)
        {
            if (landed || t < 0.35f) return;
            if (c.relativeVelocity.magnitude < 2f) return;
            Land();
        }

        void Land()
        {
            if (landed) return;
            landed = true;
            // dust along the length of the trunk, where it meets the ground
            for (int i = 0; i <= 5; i++)
            {
                var p = transform.TransformPoint(0, len * i / 5f, 0);
                p.y = Terra.H(p.x, p.z) + 0.25f;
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
            Destroy(this);
        }
    }
}
