using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // A treadle grindstone (v0.23): stand by one with your axe in hand and press R to put a fresh edge on it.
    // There is one in Fennick's yard and one on your plot. A pocket whetstone does the same anywhere, but slower.
    public class Grindstone : MonoBehaviour
    {
        static readonly List<Grindstone> all = new List<Grindstone>();
        Transform wheel;
        float spin;

        public static void Clear() { all.Clear(); }

        public static Grindstone Near(Vector3 at, float r)
        {
            foreach (var g in all)
            {
                if (g == null) continue;
                var d = g.transform.position - at; d.y = 0;
                if (d.magnitude < r) return g;
            }
            return null;
        }

        public static Grindstone Build(Transform parent, Vector3 localPos, float yaw)
        {
            var go = new GameObject("Grindstone");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = new Vector3(0, yaw, 0);
            var g = go.AddComponent<Grindstone>();
            var wood = Shapes.Mat("#8A5A33");
            var dark = Shapes.Mat("#5A3A24");
            // a low trestle frame
            foreach (var x in new[] { -0.32f, 0.32f })
            {
                Shapes.Box(go.transform, new Vector3(0.12f, 0.8f, 0.12f), wood, new Vector3(x, 0.4f, -0.35f), new Vector3(8f, 0, 0), false);
                Shapes.Box(go.transform, new Vector3(0.12f, 0.8f, 0.12f), wood, new Vector3(x, 0.4f, 0.35f), new Vector3(-8f, 0, 0), false);
                Shapes.Box(go.transform, new Vector3(0.1f, 0.1f, 0.8f), dark, new Vector3(x, 0.74f, 0), Vector3.zero, false);
            }
            Shapes.Box(go.transform, new Vector3(0.9f, 0.9f, 0.9f), dark, new Vector3(0, 0.45f, 0), Vector3.zero, true).GetComponent<Renderer>().enabled = false;
            // a trough of water under the stone
            Shapes.Box(go.transform, new Vector3(0.5f, 0.18f, 0.6f), dark, new Vector3(0, 0.3f, 0), Vector3.zero, false);
            Shapes.Box(go.transform, new Vector3(0.42f, 0.02f, 0.52f), Shapes.Mat("#6FA9C4"), new Vector3(0, 0.39f, 0), Vector3.zero, false);
            // the stone wheel: two squares turned 45 degrees make an octagon
            var w = new GameObject("Wheel").transform;
            w.SetParent(go.transform, false);
            w.localPosition = new Vector3(0, 0.85f, 0);
            var stone = Shapes.Mat("#A7ADB0");
            Shapes.Box(w, new Vector3(0.16f, 0.62f, 0.62f), stone, Vector3.zero, Vector3.zero, false);
            Shapes.Box(w, new Vector3(0.16f, 0.62f, 0.62f), stone, Vector3.zero, new Vector3(45f, 0, 0), false);
            Shapes.Box(w, new Vector3(0.6f, 0.06f, 0.06f), dark, Vector3.zero, Vector3.zero, false);
            // a crank handle so it reads as something you turn
            Shapes.Box(w, new Vector3(0.06f, 0.06f, 0.22f), wood, new Vector3(0.33f, 0, 0.1f), Vector3.zero, false);
            g.wheel = w;
            all.Add(g);
            return g;
        }

        public void Spin() { spin = 1.2f; }

        void OnDestroy() { all.Remove(this); }

        void Update()
        {
            if (spin <= 0 || wheel == null) return;
            spin -= Time.deltaTime;
            wheel.localRotation *= Quaternion.Euler(Time.deltaTime * 540f, 0, 0);
        }
    }
}
