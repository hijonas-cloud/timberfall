using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // The mouth of the tally mill. Like the machine hoppers, it only notes what came in during the
    // physics step and swallows it in Update, where switching colliders off is safe.
    public class TallyIntake : MonoBehaviour
    {
        public TallyMill mill;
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
            foreach (var p in list) if (p != null && mill != null) mill.Take(p);
        }
    }
}
