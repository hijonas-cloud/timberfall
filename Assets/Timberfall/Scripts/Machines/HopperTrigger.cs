using UnityEngine;

namespace Timberfall
{
    public class HopperTrigger : MonoBehaviour
    {
        public Machine machine;
        void OnTriggerEnter(Collider c)
        {
            var rb = c.attachedRigidbody;
            if (rb == null) return;
            var p = rb.GetComponent<WoodPiece>();
            if (p != null) machine.Feed(p);
        }
    }
}
