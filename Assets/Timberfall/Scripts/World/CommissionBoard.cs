using UnityEngine;

namespace Timberfall
{
    // The notice board beside Fennick's shop. Shows the three open commissions and keeps them current.
    public class CommissionBoard : MonoBehaviour
    {
        public TextMesh[] lines;
        float t;

        public static void Build(Transform parent, Vector3 localPos, float yaw)
        {
            var b = new GameObject("Commission board").transform;
            b.SetParent(parent, false);
            b.localPosition = localPos;
            b.localEulerAngles = new Vector3(0, yaw, 0);
            var wood = Shapes.Mat("#7A4E2D");
            Shapes.Box(b, new Vector3(0.18f, 2.6f, 0.18f), wood, new Vector3(-1.7f, 1.3f, 0), Vector3.zero, true);
            Shapes.Box(b, new Vector3(0.18f, 2.6f, 0.18f), wood, new Vector3(1.7f, 1.3f, 0), Vector3.zero, true);
            Shapes.Box(b, new Vector3(3.4f, 1.7f, 0.1f), Shapes.Mat("#C99B62"), new Vector3(0, 1.75f, 0));
            Shapes.Box(b, new Vector3(3.6f, 0.14f, 0.3f), Shapes.Mat("#B5503A"), new Vector3(0, 2.66f, 0));
            Shapes.Text(b, "COMMISSIONS", new Vector3(0, 2.4f, -0.07f), 0.22f, Shapes.Hex("#3B2E24"), 0);
            var board = b.gameObject.AddComponent<CommissionBoard>();
            board.lines = new TextMesh[3];
            for (int i = 0; i < 3; i++)
            {
                Shapes.Box(b, new Vector3(3.1f, 0.42f, 0.02f), Shapes.Mat("#F4EFE6"), new Vector3(0, 2.0f - i * 0.48f, -0.06f));
                board.lines[i] = Shapes.Text(b, "", new Vector3(0, 2.0f - i * 0.48f, -0.08f), 0.15f, Shapes.Hex("#3B2E24"), 0);
            }
        }

        void Update()
        {
            t -= Time.deltaTime;
            if (t > 0 || GameState.I == null) return;
            t = 0.5f;
            var cs = GameState.I.commissions;
            for (int i = 0; i < lines.Length; i++)
                lines[i].text = i < cs.Count ? cs[i].Text + "\n" + cs[i].Reward : "";
        }
    }
}
