using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // The open top of a machine. The trigger only notes what fell in: the machine then switches the
    // piece off or reshapes it, and doing that while Unity is still reporting the trigger can crash it,
    // so the hand-over happens in Update.
    public class HopperTrigger : MonoBehaviour
    {
        public Machine machine;
        readonly List<WoodPiece> arrived = new List<WoodPiece>();

        void OnTriggerEnter(Collider c)
        {
            var rb = c.attachedRigidbody;
            if (rb == null) return;
            var p = rb.GetComponent<WoodPiece>();
            if (p != null && !arrived.Contains(p)) arrived.Add(p);
        }

        void Update()
        {
            if (arrived.Count == 0) return;
            var list = arrived.ToArray();
            arrived.Clear();
            foreach (var p in list) if (p != null && machine != null) machine.Feed(p);
        }
    }
}
