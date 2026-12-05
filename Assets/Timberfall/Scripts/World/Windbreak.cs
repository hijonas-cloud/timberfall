using UnityEngine;

namespace Timberfall
{
    // A plank panel you can stand anywhere. Logs, carts and wagons within 7 m ignore gusts.
    public class Windbreak : MonoBehaviour
    {
        public static Windbreak Create(Vector3 pos, float yaw)
        {
            var g = new GameObject("Windbreak");
            g.transform.position = pos;
            g.transform.eulerAngles = new Vector3(0, yaw, 0);
            var w = g.AddComponent<Windbreak>();
            NetId.Assign(g);
            var plank = Shapes.Mat("#A8754A");
            var dark = Shapes.Mat("#5A3A24");
            for (int i = 0; i < 4; i++)
                Shapes.Box(g.transform, new Vector3(4f, 0.42f, 0.1f), i % 2 == 0 ? plank : Shapes.Mat("#B98656"), new Vector3(0, 0.35f + i * 0.46f, 0), Vector3.zero, true);
            foreach (var x in new[] { -1.9f, 1.9f })
            {
                Shapes.Box(g.transform, new Vector3(0.18f, 2.3f, 0.18f), dark, new Vector3(x, 1.0f, 0), Vector3.zero, true);
                Shapes.Box(g.transform, new Vector3(0.1f, 0.1f, 1.4f), dark, new Vector3(x, 0.6f, 0.5f), new Vector3(-35f, 0, 0), false);
            }
            var flag = Shapes.Box(g.transform, new Vector3(0.5f, 0.25f, 0.02f), Shapes.Mat("#C0392B"), new Vector3(1.9f + 0.27f, 2.0f, 0));
            flag.AddComponent<Bobber>();
            Wind.breaks.Add(w);
            if (GameState.I != null) GameState.I.windbreaks.Add(w);
            return w;
        }

        void OnDestroy()
        {
            Wind.breaks.Remove(this);
            if (GameState.I != null) GameState.I.windbreaks.Remove(this);
        }
    }
}
