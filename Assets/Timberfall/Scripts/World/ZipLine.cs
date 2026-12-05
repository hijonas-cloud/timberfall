using UnityEngine;

namespace Timberfall
{
    // A zip-line from the Whistlecliff lookout down to the ridge road. Press E at the tower to ride.
    public class ZipLine : MonoBehaviour
    {
        public static ZipLine I;
        public Vector3 top, bottom;      // cable ends
        public Vector3 boardPoint;       // stand here and press E
        public Vector3 landPoint;

        public float Length { get { return Vector3.Distance(top, bottom); } }

        public static ZipLine Build(Transform parent, Vector2 a, Vector2 b)
        {
            var g = new GameObject("Zip-line");
            g.transform.SetParent(parent, false);
            var z = g.AddComponent<ZipLine>();
            I = z;
            float ga = Terra.H(a.x, a.y), gb = Terra.H(b.x, b.y);
            float yb = gb + 2.6f;
            // tall enough that a rider hanging 1.9 m under the cable clears the ground everywhere
            float ya = ga + 6f;
            for (int i = 1; i < 40; i++)
            {
                float t = i / 40f;
                var p = Vector2.Lerp(a, b, t);
                float need = Terra.H(p.x, p.y) + 2.6f;
                // cable height at t is ya*(1-t) + yb*t >= need
                float req = (need - yb * t) / (1f - t);
                if (req > ya) ya = req;
            }
            ya = Mathf.Min(ya, ga + 16f);
            z.top = new Vector3(a.x, ya, a.y);
            z.bottom = new Vector3(b.x, yb, b.y);
            var wood = Shapes.Mat("#7A4E2D");
            var steel = Shapes.Mat("#8C979B", 0.5f, 0.4f);
            float th = ya - ga;
            // tower with a ladder look
            foreach (var o in new[] { new Vector2(-0.8f, -0.8f), new Vector2(0.8f, -0.8f), new Vector2(-0.8f, 0.8f), new Vector2(0.8f, 0.8f) })
                Shapes.Box(g.transform, new Vector3(0.22f, th + 0.6f, 0.22f), wood, new Vector3(a.x + o.x, ga + (th + 0.6f) / 2f, a.y + o.y), Vector3.zero, true);
            Shapes.Box(g.transform, new Vector3(2f, 0.15f, 2f), wood, new Vector3(a.x, ya + 0.3f, a.y));
            for (float y = 0.5f; y < th; y += 0.6f)
                Shapes.Box(g.transform, new Vector3(1.6f, 0.08f, 0.08f), wood, new Vector3(a.x, ga + y, a.y - 0.85f));
            Shapes.Box(g.transform, new Vector3(0.22f, 3.2f, 0.22f), wood, new Vector3(b.x, gb + 1.6f, b.y), Vector3.zero, true);
            // the cable
            var mid = (z.top + z.bottom) / 2f;
            var cable = Shapes.Box(g.transform, new Vector3(0.05f, 0.05f, z.Length), steel, mid);
            cable.transform.rotation = Quaternion.LookRotation(z.bottom - z.top);
            var dir = new Vector2(b.x - a.x, b.y - a.y).normalized;
            z.boardPoint = Terra.At(a.x - dir.x * 1.6f, a.y - dir.y * 1.6f);
            z.landPoint = Terra.At(b.x + dir.x * 1.5f, b.y + dir.y * 1.5f);
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            Shapes.Post(g.transform, "ZIP-LINE\nE to ride down", z.boardPoint + new Vector3(-dir.y, 0, dir.x) * 1.6f, yaw, 2.4f);
            return z;
        }
    }
}
