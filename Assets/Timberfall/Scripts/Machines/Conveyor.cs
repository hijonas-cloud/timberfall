using UnityEngine;

namespace Timberfall
{
    // A gravity-style roller conveyor (dark steel frame, silver rollers, bolted legs).
    // Anything resting on it rolls along toward its far end.
    public class Conveyor : MonoBehaviour
    {
        public float speed = 1.6f;
        public Vector3 Dir { get { return transform.forward; } }

        // A 4 m section from the shop: high enough at its far end to drop wood into a hopper.
        public static GameObject PlaceSection(Vector3 pos, float yaw)
        {
            var g = new GameObject("Conveyor section");
            NetId.Assign(g);
            g.transform.position = pos;
            g.transform.eulerAngles = new Vector3(0, yaw, 0);
            Build(g.transform, new Vector3(0, 0, -2f), 4f, 1.2f, 1.5f, 1.3f);
            if (GameState.I != null) GameState.I.conveyors.Add(g);
            return g;
        }

        public static Conveyor Build(Transform parent, Vector3 localPos, float L, float W, float h0, float h1)
        {
            var root = new GameObject("Roller conveyor").transform;
            root.SetParent(parent, false);
            root.localPosition = localPos;
            var steel = Shapes.Mat("#2E3236", 0.5f, 0.35f);
            var roller = Shapes.Mat("#C9CED3", 0.7f, 0.6f);
            var plate = Shapes.Mat("#B8BDC2", 0.5f, 0.4f);

            var deck = new GameObject("Belt").transform;
            deck.SetParent(root, false);
            deck.localPosition = new Vector3(0, h0, 0);
            deck.localEulerAngles = new Vector3(Mathf.Atan((h0 - h1) / L) * Mathf.Rad2Deg, 0, 0);
            var c = deck.gameObject.AddComponent<Conveyor>();
            var bc = deck.gameObject.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, -0.1f, L / 2f);
            bc.size = new Vector3(W, 0.2f, L);
            // side rails (C-channel look) and lips that keep logs on
            for (int s = -1; s <= 1; s += 2)
            {
                Shapes.Box(deck, new Vector3(0.12f, 0.32f, L + 0.2f), steel, new Vector3(s * (W / 2f + 0.06f), -0.08f, L / 2f), Vector3.zero, true);
                Shapes.Box(deck, new Vector3(0.04f, 0.18f, L + 0.2f), steel, new Vector3(s * (W / 2f + 0.14f), -0.12f, L / 2f));
            }
            Shapes.Box(deck, new Vector3(W + 0.4f, 0.36f, 0.08f), plate, new Vector3(0, -0.1f, -0.1f));
            for (float z = 0.2f; z < L; z += 0.32f)
                Shapes.Cyl(deck, 0.07f, W, roller, new Vector3(0, 0, z), new Vector3(0, 0, 90));
            // legs, feet and cross bars
            for (float z = 0.6f; z < L; z += 2.4f)
            {
                float h = h0 + (h1 - h0) * z / L - 0.2f;
                for (int s = -1; s <= 1; s += 2)
                {
                    Shapes.Box(root, new Vector3(0.14f, h, 0.14f), steel, new Vector3(s * (W / 2f + 0.02f), h / 2f, z));
                    Shapes.Box(root, new Vector3(0.36f, 0.04f, 0.36f), plate, new Vector3(s * (W / 2f + 0.02f), 0.02f, z));
                }
                Shapes.Box(root, new Vector3(W, 0.08f, 0.08f), steel, new Vector3(0, h * 0.45f, z));
            }
            return c;
        }

        void OnCollisionStay(Collision col)
        {
            var r = col.rigidbody;
            if (r == null || r.isKinematic) return;
            var v = Compat.GetVel(r);
            float along = Vector3.Dot(v, Dir);
            v += Dir * (speed - along) * 0.3f;
            float lat = Vector3.Dot(r.worldCenterOfMass - transform.position, transform.right);
            v -= transform.right * lat * 0.08f;
            Compat.SetVel(r, v);
        }
    }
}
