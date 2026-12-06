using System;
using UnityEngine;

namespace Timberfall
{
    // The goals ledger (L, v0.20): long goals for the things you do all game (felling, selling,
    // planting, hauling, exploring), each in three steps: bronze, silver and gold. A step pays a few
    // coins and a little rep the moment it's done, and the HUD shows the goal you're working on.
    // The gold steps take many hours on purpose, and the rewards are kept small so the ranks still
    // have to be earned. One of my own additions: Pause > Extras > "Goals ledger" switches it off.
    // See INVENTED.md.
    public static class Ledger
    {
        // gs.tally slots: lifetime counts kept in the save (for older saves they start in v0.20)
        public const int Felled = 0, Earned = 1, Planted = 2, Delivered = 3, Commissions = 4, DenseSold = 5, BestRun = 6;
        public const int TallySize = 12;    // 7 to 11 kept for later
        public const float RunGap = 6f;     // sales closer together than this count as one load
        public const int DoneRep = 100, DoneCoins = 10000;

        public static readonly string[] Medal = { "Bronze", "Silver", "Gold" };
        public static readonly string[] MedalHex = { "#C27C3E", "#A3ADB6", "#E4B43C" };
        public static readonly string[] MedalEdge = { "#7A4A1F", "#6E777E", "#8A6512" };
        static readonly int[] StepRep = { 3, 8, 15 };

        public class Step
        {
            public string text;
            public int need, coins, rep;
            public Func<GameState, int> have;
        }

        public class Track
        {
            public string id, name, icon;
            public string feature;              // the Extras switch it needs, or null
            public int rank;                    // the rank where it can start
            public Func<GameState, bool> known; // null: always shown; otherwise a "?" page until true
            public string hint;                 // what the "?" page says
            public Step[] steps;

            public bool On { get { return feature == null || Features.On(feature); } }
            public bool Shown(GameState gs) { return known == null || known(gs); }
            public static string Flag(string id, int i) { return "goal_" + id + "_" + i; }
            public bool Done(GameState gs, int i) { return gs.Has(Flag(id, i)); }
            // how many steps are done; also the index of the next one
            public int Medals(GameState gs) { int n = 0; for (int i = 0; i < steps.Length; i++) if (Done(gs, i)) n++; return n; }
            public int Next(GameState gs) { for (int i = 0; i < steps.Length; i++) if (!Done(gs, i)) return i; return -1; }
        }

        static Track[] all;
        public static Track[] All { get { if (all == null) all = Build(); return all; } }

        public static Track Find(string id) { foreach (var t in All) if (t.id == id) return t; return null; }

        // ---------- what each goal counts ----------
        static int T(GameState gs, int slot) { return gs.tally != null && slot >= 0 && slot < gs.tally.Length ? gs.tally[slot] : 0; }
        static int F(GameState gs, string flag) { return gs.Has(flag) ? 1 : 0; }

        // read from the Woodbook, so these count everything sold since v0.14
        public static int KindsSold(GameState gs)
        {
            int n = 0;
            for (int k = 0; k < Woods.Count; k++) { int s = Oddities.SoldSlot((WoodKind)k); if (s < gs.book.Length && gs.book[s] > 0) n++; }
            return n;
        }

        public static int BestSale(GameState gs)
        {
            int b = 0;
            for (int k = 0; k < Woods.Count; k++) { int s = Oddities.BestSlot((WoodKind)k); if (s < gs.book.Length) b = Mathf.Max(b, gs.book[s]); }
            return b;
        }

        // the map's places you find by going there (not the three you know from the start, not the secret)
        public static int PlacesFound(GameState gs) { int n = 0; foreach (var p in MapView.Places) if (!p.known && !p.secret && p.Found(gs)) n++; return n; }
        public static int PlacesTotal { get { int n = 0; foreach (var p in MapView.Places) if (!p.known && !p.secret) n++; return n; } }

        public static int OdditiesFound(GameState gs) { int n = 0; foreach (var o in Oddities.All) if (gs.Has("odd_seen_" + o.key)) n++; return n; }

        static Track Three(string id, string name, string icon, string fmt, Func<GameState, int> have, int a, int b, int c, int ca, int cb, int cc)
        {
            var need = new[] { a, b, c }; var coins = new[] { ca, cb, cc };
            var steps = new Step[3];
            for (int i = 0; i < 3; i++)
                steps[i] = new Step { text = string.Format(fmt, need[i].ToString("N0")), need = need[i], coins = coins[i], rep = StepRep[i], have = have };
            return new Track { id = id, name = name, icon = icon, steps = steps };
        }

        static Step One(string text, int need, int coins, int tier, Func<GameState, int> have)
        {
            return new Step { text = text, need = need, coins = coins, rep = StepRep[tier], have = have };
        }

        static Track[] Build()
        {
            int places = PlacesTotal, odd = Oddities.All.Length;
            var grain = Three("grain", "Every grain", "tree_birch", "Sell {0} kinds of wood", KindsSold, 2, 4, Woods.Count, 50, 600, 3000);
            grain.steps[2].text = "Sell all " + Woods.Count + " kinds of wood";
            var walk = Three("explore", "Valley walker", "flag", "Find {0} places on the map", PlacesFound, 2, 4, places, 50, 400, 1500);
            walk.steps[2].text = "Find all " + places + " places on the map";
            var odds = Three("odd", "Odd one out", "odd_twist", "Find {0} rare trees", OdditiesFound, 1, 3, odd, 50, 400, 1500);
            odds.steps[0].text = "Find a rare tree"; odds.steps[2].text = "Find all " + odd + " rare trees"; odds.feature = "oddities";
            var dense = Three("dense", "Dense and proud", "den1", "Sell {0} dense pieces", gs => T(gs, DenseSold), 10, 60, 250, 150, 800, 3000);
            dense.rank = 1;
            var joiner = Three("joiner", "Joiner", "bench", "Fill {0} commissions", gs => T(gs, Commissions), 2, 10, 30, 150, 800, 3000);
            joiner.rank = 1;
            var deliver = Three("deliver", "Good neighbour", "crate", "Finish {0} delivery jobs", gs => T(gs, Delivered), 3, 12, 40, 150, 800, 3000);
            deliver.feature = "deliveries";
            return new[]
            {
                Three("fell", "Timber!", "axe1", "Fell {0} trees", gs => T(gs, Felled), 10, 60, 250, 100, 500, 2500),
                Three("earn", "Coin by coin", "coin", "Earn {0} coins from wood", gs => T(gs, Earned), 2000, 25000, 150000, 100, 800, 4000),
                Three("haul", "Big haul", "flatbed", "Sell {0} pieces in one go", gs => T(gs, BestRun), 5, 10, 18, 100, 500, 2000),
                grain,
                Three("prize", "Prize piece", "charm", "Sell one piece for {0} coins", BestSale, 200, 1500, 6000, 100, 600, 2500),
                Three("plant", "Green thumb", "seed_apple", "Plant {0} seeds", gs => T(gs, Planted), 5, 25, 100, 50, 400, 2000),
                dense, joiner, deliver, walk, odds,
                new Track
                {
                    id = "cinder", name = "Cinderpeak", icon = "shard", rank = 3,
                    steps = new[]
                    {
                        One("Reach the first ledge of Cinder Stair", 1, 200, 0, gs => F(gs, "cflag_1")),
                        One("Climb Cinder Stair to the rim", 1, 800, 1, gs => F(gs, "cflag_4")),
                        One("Find all 3 emberglass shards", 3, 3000, 2, gs => gs.Shards),
                    },
                },
                new Track
                {
                    id = "starfall", name = "Starfall Hollow", icon = "tree_star",
                    known = gs => gs.Has("seen_starfall"),
                    hint = "A page left blank. Marrow swears a star fell on the north hill long ago.",
                    steps = new[]
                    {
                        One("Find the hidden hollow", 1, 200, 0, gs => F(gs, "seen_starfall")),
                        One("Light 3 of the five lanterns", 3, 800, 1, Hollow.Lit),
                        One("Wake the starbloom", 1, 3000, 2, gs => F(gs, "star_bloom")),
                    },
                },
            };
        }

        // ---------- progress ----------
        public static int Have(GameState gs, Step s) { return Mathf.Max(0, s.have(gs)); }
        public static float Frac(GameState gs, Step s) { return Mathf.Clamp01(Have(gs, s) / (float)Mathf.Max(1, s.need)); }

        // Tracks you can work on now: switched on, found, and open at your rank.
        public static bool Open(GameState gs, Track t) { return t.On && t.Shown(gs) && gs.Rank >= t.rank; }

        public static int MedalCount(GameState gs, out int total)
        {
            int n = 0; total = 0;
            foreach (var t in All)
            {
                if (!t.On) continue;
                total += t.steps.Length;
                n += t.Medals(gs);
            }
            return n;
        }

        // ---------- the HUD's goal: the pinned one, else the one you were already working on ----------
        static string autoId;
        static int autoStep = -1;
        public static Track Current(GameState gs, out int step)
        {
            step = -1;
            var pin = string.IsNullOrEmpty(gs.ledgerPin) ? null : Find(gs.ledgerPin);
            if (pin != null && pin.On && pin.Shown(gs)) { step = pin.Next(gs); if (step >= 0) return pin; }
            // stick with the goal on the HUD until that step is done, so it doesn't jump around with every sale
            var cur = autoId != null ? Find(autoId) : null;
            if (cur != null && Open(gs, cur) && cur.Next(gs) == autoStep && autoStep >= 0) { step = autoStep; return cur; }
            Track best = null; float bk = -1f; int bs = -1;
            foreach (var t in All)
            {
                if (!Open(gs, t)) continue;
                int i = t.Next(gs);
                if (i < 0) continue;
                float k = Frac(gs, t.steps[i]) - i * 0.25f;   // a bronze step before a silver one
                if (k > bk) { bk = k; best = t; bs = i; }
            }
            autoId = best != null ? best.id : null;
            autoStep = bs;
            step = bs;
            return best;
        }

        public static void Pin(GameState gs, Track t)
        {
            gs.ledgerPin = t == null || gs.ledgerPin == t.id ? "" : t.id;
            autoId = null; autoStep = -1;
        }

        // ---------- checking and paying, twice a second while you play ----------
        static float tickT;
        public static float StampT;   // the HUD card glows for a moment after a step is done

        public static void Tick(GameState gs)
        {
            if (StampT > 0) StampT -= Time.deltaTime;
            if (!Features.On("ledger")) return;
            tickT -= Time.deltaTime;
            if (tickT > 0) return;
            tickT = 0.5f;
            int got = 0, coins = 0, rep = 0, topTier = -1;
            string last = "";
            foreach (var t in All)
            {
                if (!t.On || !t.Shown(gs)) continue;
                for (int i = 0; i < t.steps.Length; i++)
                {
                    var s = t.steps[i];
                    if (t.Done(gs, i) || Have(gs, s) < s.need) continue;
                    gs.flags.Add(Track.Flag(t.id, i));
                    got++; coins += s.coins; rep += s.rep; topTier = Mathf.Max(topTier, i);
                    last = s.text;
                }
            }
            if (got > 0)
            {
                gs.coins += coins; gs.rep += rep;
                StampT = 2.5f;
                if (got == 1) gs.Toast(Medal[topTier] + " medal: " + last + "! +" + coins.ToString("N0") + " coins · +" + rep + " rep");
                else gs.Toast(got + " ledger goals done! +" + coins.ToString("N0") + " coins · +" + rep + " rep (L)");
                if (topTier == 2) gs.Shout("Gold medal!");
                Sfx.Play(topTier == 2 ? "buy" : "bell");
            }

            // every goal in the ledger (the ones switched on)
            if (gs.Has("ledger_done")) return;
            int total; int n = MedalCount(gs, out total);
            if (n >= total && total > 0)
            {
                gs.flags.Add("ledger_done");
                gs.coins += DoneCoins; gs.rep += DoneRep;
                gs.Shout("Ledger complete!");
                gs.Toast("Every goal in the ledger! +" + DoneCoins.ToString("N0") + " coins · +" + DoneRep + " rep");
                Sfx.Play("buy");
            }
        }
    }
}
