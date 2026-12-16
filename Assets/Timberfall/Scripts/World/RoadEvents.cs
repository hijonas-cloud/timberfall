using UnityEngine;

namespace Timberfall
{
    // Little things that happen on the road while you work: a tree comes down across it (free wood),
    // or Marrow announces a market rush on one kind of wood.
    public class RoadEvents : MonoBehaviour
    {
        public static RoadEvents I;
        public WoodKind rushKind;
        public float rushT;
        float next = 150f;

        public const float RushBonus = 0.3f;
        void Awake() { I = this; }

        public bool Rush(WoodPiece p) { return rushT > 0 && p.Kind == rushKind; }

        void Update()
        {
            if (!Hud.Started) return;
            float dt = Time.deltaTime;
            if (rushT > 0) { rushT -= dt; if (rushT <= 0 && GameState.I != null) GameState.I.Toast("The market rush is over"); }
            next -= dt;
            if (next <= 0)
            {
                next = Random.Range(180f, 300f);
                if (Random.value < 0.5f) Windfall(); else StartRush();
            }
        }

        public void Windfall()
        {
            float x = 0;
            for (int n = 0; n < 20; n++)
            {
                x = Random.Range(-62f, 32f);
                if (Mathf.Abs(x - Terra.LX) > 6f && Mathf.Abs(x - 16f) > 8f) break;
            }
            float z = Terra.RZ(x);
            var kind = Random.value < 0.5f ? WoodKind.Apple : WoodKind.Pine;
            var seg = WoodSegment.Create(null, Terra.At(x, z - 3.2f) + Vector3.up * 0.5f, Quaternion.Euler(90f, Random.Range(-15f, 15f), 0), 6.4f, 0.85f, kind, false, 0);
            seg.gameObject.AddComponent<WoodPiece>().Init();
            string where = x < Terra.LX ? "west of your plot lane" : x < 16f ? "between your plot and the shop" : "east of the shop";
            GameState.I.Toast("A " + Woods.Name(kind).ToLowerInvariant() + " came down across the road " + where + "! Free wood");
            Sfx.Play("chop");
        }

        public void StartRush()
        {
            var gs = GameState.I;
            float r = Random.value;
            rushKind = gs.Rank >= 3 && r < 0.1f ? WoodKind.Frost : gs.Rank >= 2 && r < 0.2f ? WoodKind.Willow : gs.Rank >= 1 && r < 0.3f ? WoodKind.Puff : gs.Rank >= 1 && r < 0.42f ? WoodKind.Birch : r < 0.7f ? WoodKind.Apple : WoodKind.Pine;
            rushT = 180f;
            gs.Toast("Market rush! Marrow pays +" + Mathf.RoundToInt(RushBonus * 100) + "% for " + Woods.Name(rushKind).ToLowerInvariant() + " for 3 minutes");
            Sfx.Play("bell");
        }
    }
}
