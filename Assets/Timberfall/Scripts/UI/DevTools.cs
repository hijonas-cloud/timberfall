using UnityEngine;

namespace Timberfall
{
    // Dev tools (v0.25): a tab in the pause menu for testing late-game things without the long climb.
    // Jump to any rank, add coins, pick any axe, max everything out in one click, light the Five Lanterns,
    // jump to any place on the map and set the time of day. Everything it does goes into the save like
    // normal play, so try it on a spare save if you care about your real one.
    public static class DevTools
    {
        static Vector2 scroll;

        // Things the shop can hand over straight away. Machines (mill, bench, densifiers, conveyors,
        // windbreaks, mats) need placing on your plot, so those stay in the shop.
        static readonly string[] Instant =
        {
            "pouch", "strap", "cap", "bucksaw", "whetstone", "pike", "clementine", "harness", "flannel", "charm", "hickory",
            "wagon", "lantern", "trailer", "tractor", "flatbed", "iron", "steel", "ridge", "ember",
        };

        class Spot { public string name; public System.Func<Vector3> at; public bool inside; }

        // Where "Go to" can take you. Outdoor spots drop you on whatever is highest there;
        // the two underground or high-up secret spots drop you onto the floor just below the point.
        static readonly Spot[] Spots =
        {
            new Spot { name = "Your plot", at = () => new Vector3(Terra.PX, 0, Terra.PZ) },
            new Spot { name = "Fennick & Bram", at = () => new Vector3(16f, 0, -6f) },
            new Spot { name = "Timber Exchange", at = () => new Vector3(Terra.YX, 0, Terra.YZ) },
            new Spot { name = "Whistlecliff Lookout", at = () => new Vector3(-108f, 0, Terra.RZ(-108f) + 7f) },
            new Spot { name = "Mirelight Bog", at = () => new Vector3(Terra.BX, 0, Terra.BOGZ - 8f) },
            new Spot { name = "Puffcap Woods", at = () => new Vector3(Terra.NX(Terra.PUFFZ + 20f), 0, Terra.PUFFZ + 20f) },
            new Spot { name = "Top of the Ice Run", at = () => new Vector3(Terra.RunTop.x, 0, Terra.RunTop.y) },
            new Spot { name = "Frozen lake", at = () => new Vector3(Terra.LKX, 0, Terra.LKZ) },
            new Spot { name = "Cinder Camp", at = () => new Vector3(Terra.CampX - 6f, 0, Terra.CampZ + 10f) },
            new Spot { name = "Cinderpeak rim", at = () => Volcano.RimAt },
            new Spot { name = "Starfall Hollow (vines)", at = () => Hollow.Mouth },
            new Spot { name = "The Gloam (secret)", at = () => Secrets.Cell(4f, 26f, Secrets.MineF + 1.5f), inside = true },
            new Spot { name = "The Brink (secret)", at = () => new Vector3(76.5f, Secrets.CragTop + 1.5f, 335f), inside = true },
        };

        static void Row(string label)
        {
            GUILayout.Space(10);
            GUILayout.Label(label, Ui.Get("h3"));
            GUILayout.Space(2);
        }

        // the shop's buttons, with a smaller font so long names like "Master Woodcutter" fit
        static readonly System.Collections.Generic.Dictionary<string, GUIStyle> small = new System.Collections.Generic.Dictionary<string, GUIStyle>();
        static bool Btn(string text, float w, string style = "btnCream")
        {
            GUIStyle s;
            if (!small.TryGetValue(style, out s)) { s = new GUIStyle(Ui.Get(style)) { fontSize = 15 }; s.padding = new RectOffset(8, 8, 6, 10); small[style] = s; }
            var r = GUILayoutUtility.GetRect(w, 38, GUILayout.Width(w));
            if (r.Contains(Event.current.mousePosition) && Event.current.type == EventType.Repaint) r.y -= 2;
            return GUI.Button(r, text, s);
        }

        // Draws the tab. Returns true when the pause menu should close (after a jump somewhere).
        public static bool Draw(float w)
        {
            var gs = GameState.I;
            if (gs == null) return false;
            bool close = false;
            GUILayout.Label("For testing. Changes go into your save like normal play. Now: " + GameState.RankName[gs.Rank] + " (" + gs.rep.ToString("N0") + " rep), " + gs.coins.ToString("N0") + " coins, " + GameState.AxeNames[gs.axeTier] + ".", Ui.Get("small"));
            scroll = GUILayout.BeginScrollView(scroll);

            GUILayout.Space(6);
            if (Ui.Button(GUILayoutUtility.GetRect(w - 30, 48), "Max everything", "btnGreen")) MaxOut(gs);
            GUILayout.Label("Master Woodcutter, +1,000,000 coins, the Emberglass axe, all three shards, every tool, outfit and vehicle, and a full seed pouch. Machines still need placing: buy them from the shop as usual.", Ui.Get("small"));

            Row("Rank");
            GUILayout.BeginHorizontal();
            for (int i = 0; i < 3; i++) if (Btn(GameState.RankName[i], 176, gs.Rank == i ? "btnGreen" : "btnCream")) SetRank(gs, i);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            for (int i = 3; i < GameState.RankName.Length; i++) if (Btn(GameState.RankName[i], 176, gs.Rank == i ? "btnGreen" : "btnCream")) SetRank(gs, i);
            GUILayout.EndHorizontal();

            Row("Coins");
            GUILayout.BeginHorizontal();
            int[] adds = { 1000, 10000, 100000, 1000000 };
            foreach (var a in adds) if (Btn("+" + a.ToString("N0"), 130)) { gs.coins = (int)Mathf.Min(int.MaxValue, (long)gs.coins + a); gs.Toast("Dev: +" + a.ToString("N0") + " coins"); Sfx.Play("coin"); }
            GUILayout.EndHorizontal();

            Row("Axe");
            GUILayout.BeginHorizontal();
            for (int i = 0; i < GameState.AxeNames.Length; i++)
            {
                string n = GameState.AxeNames[i].Replace(" axe", "").Replace(" hatchet", "");
                if (Btn(n, 104, gs.axeTier == i ? "btnGreen" : "btnCream")) { gs.axeTier = i; gs.dull = 0f; gs.Toast("Dev: " + GameState.AxeNames[i] + ", freshly sharpened"); Sfx.Play("buy"); }
            }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (Btn("Sharpen", 130)) { gs.dull = 0f; gs.Toast("Dev: razor sharp"); Sfx.Play("tick"); }
            if (Btn("Make it blunt", 160)) { gs.dull = 1f; gs.Toast("Dev: your axe is blunt"); Sfx.Play("tick"); }
            GUILayout.EndHorizontal();

            Row("Unlocks");
            GUILayout.BeginHorizontal();
            if (Btn("All 3 shards", 170)) { for (int i = 1; i <= 3; i++) AddFlag(gs, "shard_" + i); gs.Toast("Dev: all three emberglass shards"); Sfx.Play("chime"); }
            if (Btn("Light the Five Lanterns", 250)) LightLanterns(gs);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (Btn("Show the whole map", 230)) RevealMap(gs);
            if (Btn("Fill seed pouch", 190)) FillSeeds(gs);
            GUILayout.EndHorizontal();

            Row("Go to");
            if (Player.I != null && Player.I.driving != null) GUILayout.Label("Hop out of the vehicle first.", Ui.Get("small"));
            for (int i = 0; i < Spots.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                for (int j = i; j < Mathf.Min(i + 2, Spots.Length); j++)
                    if (Btn(Spots[j].name, 266)) close |= GoTo(gs, Spots[j]);
                GUILayout.EndHorizontal();
            }
            GUILayout.Label("Gates still check your rank, so set the rank first for the far places.", Ui.Get("small"));

            Row("Time of day");
            GUILayout.BeginHorizontal();
            string[] times = { "Morning", "Noon", "Dusk", "Midnight" };
            int[] hours = { 7, 12, 19, 0 };
            for (int i = 0; i < times.Length; i++) if (Btn(times[i], 130)) SetHour(gs, hours[i], times[i]);
            GUILayout.EndHorizontal();

            GUILayout.Space(12);
            GUILayout.EndScrollView();
            return close;
        }

        static void AddFlag(GameState gs, string f) { if (!gs.Has(f)) gs.flags.Add(f); }

        public static void SetRank(GameState gs, int r)
        {
            r = Mathf.Clamp(r, 0, GameState.RankRep.Length - 1);
            bool down = r < gs.Rank;
            gs.rep = GameState.RankRep[r];
            if (down) { gs.SyncRank(); gs.Toast("Dev: back to " + GameState.RankName[r]); }
            // going up, GameState's own "Rank up!" toast and bell fire on the next frame
            // fresh commissions that match the new rank
            gs.commissions.Clear();
            gs.FillCommissions();
        }

        public static void MaxOut(GameState gs)
        {
            SetRank(gs, GameState.RankRep.Length - 1);
            gs.coins = (int)Mathf.Min(int.MaxValue, (long)gs.coins + 1000000);
            for (int i = 1; i <= 3; i++) AddFlag(gs, "shard_" + i);
            // buy everything that doesn't need placing, in shop order so the trailer has something to hitch to
            int got = 0;
            foreach (var id in Instant)
            {
                var it = gs.Items.Find(x => x.id == id);
                if (it == null) continue;
                Machine.Kind k; int t;
                // Buy checks rank and coins itself and does nothing if the item is already owned
                if (gs.Status(it) == "") { gs.coins += it.price; if (gs.Buy(it, out k, out t)) got++; else gs.coins -= it.price; }
            }
            gs.dull = 0f;
            FillSeeds(gs, false);
            if (Player.I != null) Player.I.RefreshOutfit();
            gs.Toast("Dev: maxed out. " + got + " things from the shop, free. Vehicles are waiting on the road");
            gs.toastT = 5f;
            Sfx.Play("bell");
        }

        static void LightLanterns(GameState gs)
        {
            for (int i = 0; i < 5; i++) AddFlag(gs, Hollow.LitFlag(i));
            AddFlag(gs, "star_bloom");
            gs.Toast("Dev: all five lanterns lit. The starbloom can be cut, and saplings grow twice as fast");
            Sfx.Play("chime");
        }

        // Every place that isn't a secret goes on the map, and every area counts as visited (so no arrival cards).
        static void RevealMap(GameState gs)
        {
            foreach (var pl in MapView.Places) if (!pl.secret) AddFlag(gs, "seen_" + pl.id);
            foreach (var a in Areas.All) AddFlag(gs, "area_" + a.id);
            AddFlag(gs, "seen_cinder");
            gs.Toast("Dev: the whole map is drawn in (the secrets stay secret)");
            Sfx.Play("paper");
        }

        static void FillSeeds(GameState gs, bool say = true)
        {
            AddFlag(gs, "pouch");
            for (int i = 0; i < gs.seeds.Length; i++) gs.seeds[i] = 0;
            for (int n = 0; n < gs.SeedCap; n++) gs.seeds[n % gs.seeds.Length]++;
            if (say) { gs.Toast("Dev: seed pouch full"); Sfx.Play("tick"); }
        }

        static void SetHour(GameState gs, int hour, string name)
        {
            float day = Mathf.Floor(gs.clockMinutes / 1440f) + 1f;   // always forward, so the day count keeps going up
            gs.clockMinutes = day * 1440f + hour * 60f;
            gs.Toast("Dev: " + name.ToLowerInvariant());
        }

        static bool GoTo(GameState gs, Spot s)
        {
            var p = Player.I;
            if (p == null) return false;
            if (p.driving != null) { gs.Toast("Hop out of the vehicle first"); return false; }
            var at = s.at();
            // land on whatever is under the spot: the ground, a roof, a crag top, a cave floor
            var from = new Vector3(at.x, s.inside ? at.y + 1f : 400f, at.z);
            RaycastHit h;
            Vector3 land = Physics.Raycast(from, Vector3.down, out h, s.inside ? 8f : 800f, ~0, QueryTriggerInteraction.Ignore)
                ? h.point : (s.inside ? at : Terra.At(at.x, at.z));
            p.TeleportTo(land + Vector3.up * 1.1f);
            gs.Toast("Dev: " + s.name);
            Sfx.Play("jump", 0.5f);
            return true;
        }
    }
}
