using UnityEngine;

namespace Timberfall
{
    // The Woodbook (J): every wood you've cut and sold, and the rare trees you've found.
    // Part of my "Rare trees and the Woodbook" addition (Extras). See INVENTED.md.
    public static class WoodbookView
    {
        static readonly string[] TreeIcon = { "tree_apple", "tree_pine", "tree_birch", "tree_willow" };
        static readonly string[] Where = { "All over the meadow", "All over the meadow", "Past the Whistlecliff gate (Rank 1)", "Mirelight Bog (Rank 2)" };

        public static void Draw(float W, float H, GameState gs)
        {
            float w = Mathf.Min(W - 40f, 1000f), h = Mathf.Min(H - 40f, 660f);
            var r = new Rect(W / 2 - w / 2, H / 2 - h / 2, w, h);
            int found = 0; foreach (var o in Oddities.All) if (gs.Has("odd_seen_" + o.key)) found++;
            Ui.Panel(r, "Woodbook", "Every wood you've found · oddities " + found + " of " + Oddities.All.Length + " · J or Esc to close");

            // left: the four woods
            var lr = new Rect(r.x + 32, r.y + 104, 330, h - 144);
            GUI.Box(lr, GUIContent.none, Ui.Get("detail"));
            GUI.Label(new Rect(lr.x + 16, lr.y + 12, lr.width - 32, 20), "WOODS", Ui.Get("label"));
            float rowH = (lr.height - 44) / 4f;
            for (int k = 0; k < 4; k++)
            {
                var kind = (WoodKind)k;
                float y = lr.y + 38 + k * rowH;
                Icons.Draw(new Rect(lr.x + 12, y, 64, 64), TreeIcon[k]);
                GUI.Label(new Rect(lr.x + 86, y + 2, lr.width - 100, 24), Woods.Name(kind) + "  <size=13><color=#A8741A>×" + Woods.Mult(kind).ToString("0.#") + "</color></size>", Ui.Get("h3"));
                GUI.Label(new Rect(lr.x + 86, y + 26, lr.width - 100, 20), Where[k], Ui.Get("tiny"));
                string st = gs.book[k] > 0 ? "Sold " + gs.book[k] + " · best " + gs.book[4 + k].ToString("N0") + " coins" : "None sold yet";
                GUI.Label(new Rect(lr.x + 86, y + 44, lr.width - 100, 20), st, Ui.Get("small"));
            }

            // right: the oddities
            var gr = new Rect(lr.xMax + 18, lr.y, r.xMax - 32 - lr.xMax - 18, lr.height);
            GUI.Label(new Rect(gr.x + 4, gr.y - 2, gr.width, 20), "ODDITIES · walk close to one to log it", Ui.Get("label"));
            int cols = 2; float gap = 12, cw = (gr.width - gap) / cols, ch = (gr.height - 24 - gap * 2) / 3f;
            for (int i = 0; i < Oddities.All.Length; i++)
            {
                var o = Oddities.All[i];
                bool seen = gs.Has("odd_seen_" + o.key);
                var cr = new Rect(gr.x + (i % cols) * (cw + gap), gr.y + 22 + (i / cols) * (ch + gap), cw, ch);
                GUI.Box(cr, GUIContent.none, Ui.Get(seen ? "card" : "detail"));
                Icons.Draw(new Rect(cr.x + 8, cr.y + 8, 72, 72), o.icon, seen ? 1f : 0.9f, !seen);
                if (!seen) GUI.Label(new Rect(cr.x + 30, cr.y + 26, 40, 40), "?", Ui.Get("h1"));
                float tx = cr.x + 88, tw = cr.width - 96;
                GUI.Label(new Rect(tx, cr.y + 8, tw, 24), seen ? o.name : "???", Ui.Get("h3"));
                string body = seen ? o.desc : o.hint;
                GUI.Label(new Rect(tx, cr.y + 32, tw, ch - 52), body, Ui.Get("tiny"));
                if (seen)
                {
                    string chip = gs.book[8 + o.id] > 0 ? "Felled " + gs.book[8 + o.id] : "Found";
                    float cwid = Ui.ChipWidth(chip);
                    Ui.Chip(new Rect(cr.xMax - cwid - 10, cr.yMax - 30, cwid, 22), chip, Shapes.Hex("#E2EFD6"), Ui.LeafDark);
                }
            }
            if (found == Oddities.All.Length)
            {
                var done = new GUIStyle(Ui.Get("h3")) { alignment = TextAnchor.MiddleRight };
                done.normal.textColor = Ui.Gold;
                GUI.Label(new Rect(gr.x, gr.yMax - 26, gr.width, 24), "Every oddity found. Marrow is impressed.", done);
            }
        }
    }
}
