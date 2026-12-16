using UnityEngine;

namespace Timberfall
{
    // The first-day guide (v0.21): a short checklist on the HUD for a new game, so nobody has to read a text file
    // to know what to do. Each step ticks itself off when you do it and pays a few coins; the last one pays a
    // little more. Saves that are already past Auntie Plume's first order skip it. Pause > Extras switches it off.
    public static class Guide
    {
        class Step { public string text; public System.Func<GameState, bool> done; }

        static readonly Step[] Steps =
        {
            new Step { text = "Grab the handcart: walk up to it, press F", done = gs => Player.I != null && Player.I.pulling != null },
            new Step { text = "Pull it to the Exchange, tip the logs: T", done = gs => gs.tally != null && gs.tally[Ledger.Earned] > 0 },
            new Step { text = "Fell a tree: keep hitting one spot", done = gs => gs.tally != null && gs.tally[Ledger.Felled] > 0 },
            new Step { text = "Carry a log: click and hold, let go", done = gs => Player.I != null && Player.I.Held != null },
            new Step { text = "Buy something at Fennick & Bram's (E)", done = gs => gs.Has("guide_buy") },
            new Step { text = "Finish Auntie Plume's first order", done = gs => gs.orderIndex >= 1 },
        };
        const int StepCoins = 25, DoneCoins = 100;
        static float tickT, flashT;

        public static bool Active(GameState gs) { return gs != null && Features.On("guide") && !gs.Has("guide_done"); }

        public static void Tick(GameState gs)
        {
            if (flashT > 0f) flashT -= Time.deltaTime;
            if (!Active(gs)) return;
            tickT -= Time.deltaTime;
            if (tickT > 0f) return;
            tickT = 0.25f;
            // an old save that's already past the first order: nothing to teach
            if (!gs.Has("guide_started"))
            {
                gs.flags.Add("guide_started");
                if (gs.orderIndex >= 1) { gs.flags.Add("guide_done"); return; }
            }
            int left = 0;
            for (int i = 0; i < Steps.Length; i++)
            {
                string f = "guide_" + i;
                if (gs.Has(f)) continue;
                if (Steps[i].done(gs))
                {
                    gs.flags.Add(f);
                    gs.coins += StepCoins;
                    gs.Toast("Guide: done! +" + StepCoins + " coins");
                    Sfx.Play("coin");
                    flashT = 0.8f;
                }
                else left++;
            }
            if (left == 0)
            {
                gs.flags.Add("guide_done");
                gs.coins += DoneCoins;
                gs.Shout("Field guide done!");
                gs.Toast("+" + DoneCoins + " coins. Press L for long goals, M for the map");
                Sfx.Play("bell");
            }
        }

        // The checklist card, under the rank and goal cards.
        public static void Draw(Rect r, GameState gs)
        {
            if (!Active(gs)) return;
            int next = -1;
            for (int i = 0; i < Steps.Length; i++) if (!gs.Has("guide_" + i)) { next = i; break; }
            if (next < 0) return;
            float rowH = 22f;
            r.height = 36 + Steps.Length * rowH + 8;
            GUI.Box(r, GUIContent.none, Ui.Get("hud"));
            if (flashT > 0f)
            {
                var col = GUI.color; GUI.color = new Color(1, 1, 1, flashT);
                GUI.Box(r, GUIContent.none, Ui.Get("hud"));
                GUI.color = col;
            }
            GUI.Label(new Rect(r.x + 14, r.y + 8, r.width - 28, 20), "FIRST DAY · " + CountDone(gs) + " of " + Steps.Length, Ui.Get("label"));
            for (int i = 0; i < Steps.Length; i++)
            {
                bool done = gs.Has("guide_" + i);
                float y = r.y + 32 + i * rowH;
                Ui.Dot(new Vector2(r.x + 22, y + 10), 6, done ? Ui.Leaf : i == next ? Ui.Amber : Ui.Parchment, Ui.InkSoft);
                var st = new GUIStyle(Ui.Get(i == next ? "small" : "tiny")) { wordWrap = false, clipping = TextClipping.Clip };
                if (i == next) { st.normal.textColor = Ui.Ink; st.fontStyle = FontStyle.Bold; }
                if (done) st.normal.textColor = new Color(st.normal.textColor.r, st.normal.textColor.g, st.normal.textColor.b, 0.55f);
                GUI.Label(new Rect(r.x + 34, y, r.width - 44, rowH), Steps[i].text, st);
            }
        }

        static int CountDone(GameState gs) { int n = 0; for (int i = 0; i < Steps.Length; i++) if (gs.Has("guide_" + i)) n++; return n; }
    }
}
