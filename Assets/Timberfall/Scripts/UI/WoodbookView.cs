using UnityEngine;

namespace Timberfall
{
    // The Woodbook (J): every wood you've cut and sold, and the rare trees you've found.
    // Part of my "Rare trees and the Woodbook" addition (Extras). See INVENTED.md.
    public static class WoodbookView
    {
        static readonly string[] TreeIcon = { "tree_apple", "tree_pine", "tree_birch", "tree_willow", "tree_ember", "tree_star", "tree_puff", "tree_frost", "tree_jade", "tree_brink" };
        static readonly string[] Where = { "All over the meadow · chop it and apples fall", "All over the meadow", "Whistlecliff Ridge (Rank 1) · fell in a gust: Windswept", "Mirelight Bog (Rank 2) · fell at night: Moonlit", "Cinderpeak's ledges, past Cinder Pass (Rank 3)", "Starfall Hollow, the only one", "Puffcap Woods (Rank 1) · bounce it: Boinged", "Frostpine Heights (Rank 3) · down the Ice Run: Ice-cured", "Hollin's Dig, past the drop", "The Brink, top of the north wall" };

        public static void Draw(float W, float H, GameState gs)
        {
            float w = Mathf.Min(W - 40f, 1000f), h = Mathf.Min(H - 40f, 660f);
            var r = new Rect(W / 2 - w / 2, H / 2 - h / 2, w, h);
            int found = 0; foreach (var o in Oddities.All) if (gs.Has("odd_seen_" + o.key)) found++;
            Ui.Panel(r, "Woodbook", "Every wood you've found · oddities " + found + " of " + Oddities.All.Length + " · J or Esc to close");

            // left: the woods (emberwood stays a mystery until you've seen one)
            var lr = new Rect(r.x + 32, r.y + 104, 330, h - 144);
            GUI.Box(lr, GUIContent.none, Ui.Get("detail"));
            GUI.Label(new Rect(lr.x + 16, lr.y + 12, lr.width - 32, 20), "WOODS", Ui.Get("label"));
            // v0.24: no prices up front. A wood's row shows what you've sold and the best you've been paid, so
            // you work out what each wood (and each machine) is worth by selling. The two secret woods only get a
            // row once you've found where they grow.
            var shown = new System.Collections.Generic.List<WoodKind>();
            for (int k = 0; k < Woods.Count; k++)
            {
                var kk = (WoodKind)k;
                if (kk == WoodKind.Jade && !gs.Has("seen_gloam") || kk == WoodKind.Brink && !gs.Has("seen_brink")) continue;
                shown.Add(kk);
            }
            int rows = shown.Count;
            float rowH = (lr.height - 44) / rows, isz = Mathf.Min(64f, rowH - 6f);
            bool compact = rowH < 58f;   // with both secret woods found, the place line makes way
            for (int n = 0; n < rows; n++)
            {
                var kind = shown[n]; int k = (int)kind;
                float y = lr.y + 38 + n * rowH;
                bool known = kind == WoodKind.Ember ? gs.Has("seen_ember") : kind == WoodKind.Star ? gs.Has("seen_starbloom") : kind == WoodKind.Puff ? gs.Has("area_puff") : kind == WoodKind.Frost ? gs.Has("area_frost") : true;
                Icons.Draw(new Rect(lr.x + 12, y, isz, isz), TreeIcon[k], known ? 1f : 0.9f, !known);
                if (!known)
                {
                    GUI.Label(new Rect(lr.x + 30, y + isz / 2 - 20, 40, 40), "?", Ui.Get("h1"));
                    GUI.Label(new Rect(lr.x + 86, y + 2, lr.width - 100, 24), "???", Ui.Get("h3"));
                    GUI.Label(new Rect(lr.x + 86, y + 26, lr.width - 100, 34), kind == WoodKind.Star
                        ? "Marrow swears a star fell on the north hill long ago, and something grew where it landed."
                        : kind == WoodKind.Puff ? "Up the Northway, past the gap in the north wall, the trees are... soft? (Rank 1)"
                        : kind == WoodKind.Frost ? "Snow lies all year at the top of the Northway (Rank 3)."
                        : "Something smoulders past Cinder Pass, east of the Exchange (Rank 3).", Ui.Get("tiny"));
                    continue;
                }
                GUI.Label(new Rect(lr.x + 86, y + 2, lr.width - 100, 24), Woods.Name(kind), Ui.Get("h3"));
                if (!compact) GUI.Label(new Rect(lr.x + 86, y + 26, lr.width - 100, 20), Where[k], Ui.Get("tiny"));
                int sold = gs.book[Oddities.SoldSlot(kind)], best = gs.book[Oddities.BestSlot(kind)];
                string st = sold > 0 ? "Sold " + sold + " · best " + best.ToString("N0") + " coins" : "None sold yet";
                GUI.Label(new Rect(lr.x + 86, y + (compact ? 24 : 44), lr.width - 100, 20), st, Ui.Get("small"));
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
