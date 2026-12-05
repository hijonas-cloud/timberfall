using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // A stable number for anything that co-op players need to agree on: wood pieces, machines, vehicles,
    // windbreaks, mats and conveyor sections. Ids are saved, so they survive a reload. When Netcode for
    // GameObjects is added, these map onto NetworkObjects (see docs/COOP-PLAN.md).
    public class NetId : MonoBehaviour
    {
        public int id;
        static int next = 1;
        static readonly Dictionary<int, NetId> all = new Dictionary<int, NetId>();

        public static int Assign(GameObject g, int wanted = 0)
        {
            var n = g.GetComponent<NetId>();
            if (n == null) n = g.AddComponent<NetId>();
            if (n.id != 0) all.Remove(n.id);
            int id = wanted > 0 && !all.ContainsKey(wanted) ? wanted : next;
            if (id >= next) next = id + 1;
            n.id = id;
            all[id] = n;
            return id;
        }

        public static int Of(Component c)
        {
            if (c == null) return 0;
            var n = c.GetComponent<NetId>();
            return n != null ? n.id : 0;
        }

        public static T Find<T>(int id) where T : Component
        {
            NetId n;
            if (id == 0 || !all.TryGetValue(id, out n) || n == null) return null;
            return n.GetComponent<T>();
        }

        // Clears ids from a previous scene, so a reload doesn't leave stale entries.
        public static void Reset() { all.Clear(); next = 1; }

        void OnDestroy() { NetId cur; if (all.TryGetValue(id, out cur) && cur == this) all.Remove(id); }
    }
}
