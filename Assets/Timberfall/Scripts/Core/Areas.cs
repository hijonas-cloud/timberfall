using UnityEngine;

namespace Timberfall
{
    // Arrival cards (v0.21). The first time you walk into each part of the world, its name comes up big in the
    // middle of the screen with one line on what's special there: the forest's trick (v0.24: not what it pays).
    public static class Areas
    {
        public class Area { public string id, name, line; }

        public static readonly Area[] All =
        {
            new Area { id = "meadow", name = "Mossbottom Meadow", line = "Chop an apple tree and apples fall. Eat one to run faster for a while" },
            new Area { id = "ridge", name = "Whistlecliff Ridge", line = "Fell windbirch during a gust for Windswept wood. The gust rolls your logs, so strap them" },
            new Area { id = "bog", name = "Mirelight Bog", line = "Fell glowcap willow at night for Moonlit wood" },
            new Area { id = "puff", name = "Puffcap Woods", line = "Jump on the bounce caps. Bounce a puffwood log off one for Boinged wood" },
            new Area { id = "frost", name = "Frostpine Heights", line = "Push frostpine into the Ice Run. Logs that ride it all the way down come out Ice-cured" },
            new Area { id = "cinder", name = "The Cinder basin", line = "Climb Cinderpeak's column stair for emberwood. Chop from uphill and the tree tumbles down to you" },
        };

        public static Area Card;   // the card showing now, if any
        public static float CardT;  // seconds it has left
        public const float CardLen = 6f;
        static float tickT;

        public static Area At(Vector3 p)
        {
            if (Terra.HollowR(p.x, p.z) < Terra.HRingOut) return null;   // the hollow keeps its own secret
            string id = Terra.InFrost(p) ? "frost" : Terra.InPuffcap(p) ? "puff" : Terra.InEast(p) ? "cinder" : Terra.InBog(p) ? "bog" : Terra.OnRidge(p) ? "ridge" : p.z < Terra.PUFFZ ? "meadow" : null;
            foreach (var a in All) if (a.id == id) return a;
            return null;
        }

        // Called by the HUD while playing.
        public static void Tick(GameState gs, Vector3 pos)
        {
            if (CardT > 0f) CardT -= Time.deltaTime;
            tickT -= Time.deltaTime;
            if (tickT > 0f) return;
            tickT = 0.5f;
            var a = At(pos);
            if (a == null || gs.Has("area_" + a.id)) return;
            gs.flags.Add("area_" + a.id);
            Card = a; CardT = CardLen;
            Sfx.Play("chime", 0.6f);
        }

        // The card: the place's name, big, and its line on a cream strip underneath. Fades in and out.
        public static void Draw(float W, float H)
        {
            if (Card == null || CardT <= 0f) return;
            float age = CardLen - CardT;
            float a = Mathf.Clamp01(age * 3f) * Mathf.Clamp01(CardT * 1.5f);
            var col = GUI.color; GUI.color = new Color(1, 1, 1, a);
            var big = new GUIStyle(Ui.Get("title")) { alignment = TextAnchor.MiddleCenter, fontSize = 64 };
            big.normal.textColor = Ui.Cream;
            float y = H * 0.26f - (1f - Mathf.Clamp01(age * 2.5f)) * 20f;
            Ui.ShadowLabel(new Rect(0, y, W, 80), Card.name, big, new Color(0.25f, 0.13f, 0.04f, 0.85f));
            var lc = new GUIContent(Card.line); var ls = Ui.Get("pillCream").CalcSize(lc);
            GUI.Box(new Rect(W / 2 - ls.x / 2, y + 84, ls.x, 38), lc, Ui.Get("pillCream"));
            GUI.color = col;
        }
    }
}
