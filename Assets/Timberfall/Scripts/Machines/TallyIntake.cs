using UnityEngine;

namespace Timberfall
{
    public class TallyIntake : MonoBehaviour
    {
        public TallyMill mill;
        void OnTriggerEnter(Collider c)
        {
            var rb = c.attachedRigidbody;
            if (rb == null) return;
            var p = rb.GetComponent<WoodPiece>();
            if (p != null) mill.Take(p);
        }
    }
}
