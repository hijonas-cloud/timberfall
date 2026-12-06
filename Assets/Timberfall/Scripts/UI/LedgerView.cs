using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // The goals ledger (L): one card per goal with its bronze, silver and gold medals. Click a card to
    // pin that goal to the HUD. Part of my "Goals ledger" addition (Extras). See INVENTED.md and Ledger.cs.
    public static class LedgerView
    {
        public static void Draw(float W, float H, GameState gs)
        {
            float w = Mathf.Min(W - 40f, 1060f), h = Mathf.Min(H - 40f, 690f);
            var r = new Rect(W / 2 - w / 2, H / 2 - h / 2, w, h);
            int total; int got = Ledger.MedalCount(gs, out total);
            Ui.Panel(r, "Goals ledger", "Medals " + got + " of " + total + " · click a goal to pin it to your HUD · L or Esc to close");

            var list = new List<Ledger.Track>();
            foreach (var t in Ledger.All) if (t.On) list.Add(t);
            const int cols = 3; const float gap = 12f;
            var gr = new Rect(r.x + 32, r.y + 104, r.width - 64, r.height - 144);
            int rows = Mathf.Max(1, Mathf.CeilToInt((list.Count + 1) / (float)cols));   // +1: room for the summary
            float cw = (gr.width - gap * (cols - 1)) / cols, ch = Mathf.Min(120f, (gr.height - gap * (rows - 1)) / rows);
            for (int i = 0; i < list.Count; i++)
                Card(new Rect(gr.x + (i % cols) * (cw + gap), gr.y + (i / cols) * (ch + gap), cw, ch), list[i], gs);

            // the summary fills the rest of the last row
            int at = list.Count, left = cols - at % cols;
            var sr = new Rect(gr.x + (at % cols) * (cw + gap), gr.y + (at / cols) * (ch + gap), cw * left + gap * (left - 1), ch);
            Summary(sr, gs);
        }

        static void Card(Rect cr, Ledger.Track t, GameState gs)
        {
            if (!t.Shown(gs))
            {
                GUI.Box(cr, GUIContent.none, Ui.Get("detail"));
                Icons.Draw(new Rect(cr.x + 10, cr.y + 14, 58, 58), t.icon, 0.9f, true);
                GUI.Label(new Rect(cr.x + 28, cr.y + 22, 40, 40), "?", Ui.Get("h1"));
                GUI.Label(new Rect(cr.x + 78, cr.y + 8, cr.width - 88, 24), "???", Ui.Get("h3"));
                GUI.Label(new Rect(cr.x + 78, cr.y + 32, cr.width - 88, cr.height - 38), t.hint, Ui.Get("tiny"));
                return;
            }
            bool open = gs.Rank >= t.rank, pinned = gs.ledgerPin == t.id;
            int next = t.Next(gs);
            // the whole card is a toggle: on means it's pinned to the HUD
            bool now = GUI.Toggle(cr, pinned, GUIContent.none, Ui.Get("card"));
            if (now != pinned && (next >= 0 || pinned)) { Ledger.Pin(gs, t); Sfx.Play("tick"); }

            Icons.Draw(new Rect(cr.x + 10, cr.y + 14, 58, 58), t.icon, 1f, !open);
            float tx = cr.x + 78, tw = cr.width - 88;
            GUI.Label(new Rect(tx, cr.y + 8, tw - 66, 24), t.name, Ui.Get("h3"));
            for (int j = 0; j < t.steps.Length && j < 3; j++)
            {
                var c = new Vector2(cr.xMax - 18 - (2 - j) * 20, cr.y + 19);
                if (t.Done(gs, j)) Ui.Dot(c, 7, Shapes.Hex(Ledger.MedalHex[j]), Shapes.Hex(Ledger.MedalEdge[j]));
                else Ui.Dot(c, 7, Ui.Line, Ui.Lip);
            }

            if (next < 0)
            {
                var gold = new GUIStyle(Ui.Get("small")); gold.normal.textColor = Ui.Gold;
                GUI.Label(new Rect(tx, cr.y + 34, tw, 22), "All three medals!", gold);
                Ui.Bar(new Rect(tx, cr.y + 60, tw, 10), 1f, Shapes.Hex(Ledger.MedalHex[2]));
                GUI.Label(new Rect(tx, cr.y + 74, tw, 20), t.steps[t.steps.Length - 1].text + ": done", Ui.Get("tiny"));
                if (pinned) PinChip(cr);
                return;
            }
            var s = t.steps[next];
            Fit(new Rect(tx, cr.y + 34, tw, 22), s.text, Ui.Get("small"), Ui.Get("tiny"));
            int have = Ledger.Have(gs, s);
            string num = s.need > 1 ? Mathf.Min(have, s.need).ToString("N0") + " / " + s.need.ToString("N0") : have >= 1 ? "done" : "not yet";
            var ns = new GUIStyle(Ui.Get("tiny")) { alignment = TextAnchor.MiddleRight, wordWrap = false };
            float nw = ns.CalcSize(new GUIContent(num)).x + 8;
            Ui.Bar(new Rect(tx, cr.y + 60, tw - nw, 10), open ? Ledger.Frac(gs, s) : 0f, Shapes.Hex(Ledger.MedalHex[next]));
            GUI.Label(new Rect(tx + tw - nw, cr.y + 54, nw, 20), num, ns);
            string pay = open ? Ledger.Medal[next] + ": +" + s.coins.ToString("N0") + " coins · +" + s.rep + " rep"
                : "Opens at " + GameState.RankName[Mathf.Clamp(t.rank, 0, GameState.RankName.Length - 1)];
            GUI.Label(new Rect(tx, cr.y + 74, tw, 20), pay, Ui.Get("tiny"));
            if (pinned) PinChip(cr);
        }

        // under the picture, where there's room
        static void PinChip(Rect cr)
        {
            float pw = Ui.ChipWidth("Pinned");
            Ui.Chip(new Rect(cr.x + 39 - pw / 2, cr.yMax - 26, pw, 20), "Pinned", Shapes.Hex("#FDE3C4"), Ui.AmberDark);
        }

        // a line of text, in the smaller style if it doesn't fit
        public static void Fit(Rect r, string text, GUIStyle big, GUIStyle small)
        {
            var c = new GUIContent(text);
            var s = big.CalcSize(c).x <= r.width ? big : small;
            var one = new GUIStyle(s) { wordWrap = false, clipping = TextClipping.Clip };
            GUI.Label(r, c, one);
        }

        static void Summary(Rect sr, GameState gs)
        {
            GUI.Box(sr, GUIContent.none, Ui.Get("detail"));
            float x = sr.x + 16, y = sr.y + 10;
            GUI.Label(new Rect(x, y, sr.width - 32, 18), "YOUR MEDALS", Ui.Get("label"));
            int[] per = new int[3]; int[] of = new int[3];
            foreach (var t in Ledger.All)
            {
                if (!t.On) continue;
                for (int j = 0; j < 3 && j < t.steps.Length; j++) { of[j]++; if (t.Done(gs, j)) per[j]++; }
            }
            float cx = x, step = Mathf.Min(150f, (sr.width - 32) / 3f);
            bool narrow = step < 120f;
            for (int j = 0; j < 3; j++)
            {
                Ui.Dot(new Vector2(cx + 9, y + 36), 9, Shapes.Hex(Ledger.MedalHex[j]), Shapes.Hex(Ledger.MedalEdge[j]));
                GUI.Label(new Rect(cx + 24, y + 25, step - 26, 24), (narrow ? "" : Ledger.Medal[j] + " ") + per[j] + "/" + of[j], Ui.Get("small"));
                cx += step;
            }
            string body = gs.Has("ledger_done")
                ? "Every goal in the ledger. The whole valley talks about you now."
                : "Each step pays the moment it's done. Gold steps take many hours, on purpose. Fill every page for +" + Ledger.DoneCoins.ToString("N0") + " coins and +" + Ledger.DoneRep + " rep.";
            GUI.Label(new Rect(x, y + 52, sr.width - 32, sr.height - 60), body, Ui.Get("tiny"));
        }
    }
}
