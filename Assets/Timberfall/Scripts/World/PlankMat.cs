using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // A mat of planks laid over the mud. Carts and wagons on or near one don't bog down.
    public class PlankMat : MonoBehaviour
    {
        public static readonly List<PlankMat> all = new List<PlankMat>();

        public static PlankMat Create(Vector3 pos, float yaw)
        {
            var g = new GameObject("Plank mat");
            g.transform.position = pos;
            g.transform.eulerAngles = new Vector3(0, yaw, 0);
            var m = g.AddComponent<PlankMat>();
            NetId.Assign(g);
            for (int i = 0; i < 7; i++)
                Shapes.Box(g.transform, new Vector3(3.4f, 0.1f, 0.5f), Shapes.Mat(i % 2 == 0 ? "#A8754A" : "#B98656"), new Vector3(0, 0.06f, -1.65f + i * 0.55f), Vector3.zero, true);
            foreach (var x in new[] { -1.2f, 1.2f }) Shapes.Box(g.transform, new Vector3(0.14f, 0.08f, 4f), Shapes.Mat("#5A3A24"), new Vector3(x, 0.13f, 0));
            all.Add(m);
            if (GameState.I != null) GameState.I.mats.Add(m);
            return m;
        }

        void OnDestroy() { all.Remove(this); if (GameState.I != null) GameState.I.mats.Remove(this); }

        public static bool Near(Vector3 p, float r)
        {
            foreach (var m in all)
            {
                if (m == null) continue;
                var d = m.transform.position - p; d.y = 0;
                if (d.magnitude < r) return true;
            }
            return false;
        }

        // How much mud is slowing something at p: 1 = not at all.
        public static float Grip(Vector3 p) { return !Terra.InBog(p) || Near(p, 3.4f) ? 1f : 0.35f; }
    }
}
