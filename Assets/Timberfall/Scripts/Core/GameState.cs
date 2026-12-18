using System;
using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // Coins, reputation, orders and the shop. One instance lives in the scene.
    public class GameState : MonoBehaviour
    {
        public static GameState I;
        public const string Version = "0.25.0";

        public int coins = 200, rep, orderIndex, orderCount, axeTier;
        public bool strapTool;
        // axe wear (v0.23): 0 is razor sharp, 1 is as dull as it gets. A dull axe still cuts, at 60% of its bite.
        // Cheap heads dull fast, good ones hold an edge, and the Emberglass axe never dulls.
        public float dull;
        static readonly float[] WearPerHit = { 1f / 50f, 1f / 90f, 1f / 180f, 1f / 450f, 0f };
        public float Edge { get { return 1f - dull; } }
        public float EdgeMult { get { return 1f - 0.4f * Mathf.Clamp01(dull); } }
        public bool NeverDulls { get { return axeTier >= WearPerHit.Length - 1; } }
        public void Wear()
        {
            float before = dull;
            dull = Mathf.Clamp01(dull + WearPerHit[Mathf.Clamp(axeTier, 0, WearPerHit.Length - 1)]);
            if (before < 0.5f && dull >= 0.5f) Toast("Your axe is going dull. Press R at a grindstone (Fennick's yard or your plot) to sharpen it");
            else if (before < 0.95f && dull >= 0.95f) Toast("Your axe is blunt. It bites at 60% until you sharpen it (R at a grindstone)");
        }
        public Machine densifier, mill, workbench;
        public int[] seeds = new int[Woods.SeedKinds];   // apple, pine, birch, willow (emberwood has none)
        public readonly List<Commission> commissions = new List<Commission>();
        public readonly List<Windbreak> windbreaks = new List<Windbreak>();
        public Vehicle wagon, cart, trailer, truck, flatbed, tractor;
        public IEnumerable<Vehicle> Vehicles { get { foreach (var v in new[] { cart, wagon, trailer, truck, flatbed, tractor }) if (v != null) yield return v; } }
        public readonly List<GameObject> conveyors = new List<GameObject>();
        public readonly List<PlankMat> mats = new List<PlankMat>();
        public bool Has(string f) { return flags.Contains(f); }
        public int SeedCap { get { return Has("pouch") ? 20 : 3; } }
        public Vector3 beltDir = Vector3.forward;
        public readonly List<WoodPiece> pieces = new List<WoodPiece>();
        public readonly List<string> flags = new List<string>();
        public int[] book = new int[Oddities.BookSize];   // Woodbook stats: pieces sold and best price per wood, oddities felled
        public int[] tally = new int[Ledger.TallySize];   // lifetime counts for the goals ledger (v0.20): trees felled, coins earned...
        public string ledgerPin = "";                      // the ledger goal pinned to the HUD, or ""
        float lastSaleT = -99f; int saleRun;               // pieces sold one right after another, for the "Big haul" goal
        float autosave = 60f;
        public Vector3 shopPoint, dockPoint;
        public float clockMinutes = 13 * 60;

        public string toast = "";
        public float toastT;
        public string shout = "";   // a big bouncy word in the middle of the screen, like "Timber!"
        public float shoutT;
        // sale pops (v0.21): every sale floats its price up from the bottom of the screen, big and gold
        public class Pop { public string text, sub; public float t = 1.8f; public bool prize; public int run; }
        public readonly List<Pop> pops = new List<Pop>();
        int lastRank;

        public class Order
        {
            public string who, title, desc;
            public int need, rep, coins;
            public Func<WoodPiece, bool> test;
        }

        public readonly Order[] orders =
        {
            new Order { who = "AUNTIE PLUME'S ORDER", title = "Applewood rocking chair", desc = "pieces of wood sold", need = 6, rep = 40, coins = 150, test = p => true },
            new Order { who = "AUNTIE PLUME'S ORDER", title = "A sturdy dense table", desc = "dense pieces sold (use a Densifier)", need = 4, rep = 60, coins = 450, test = p => p.Bonus > 0 },
            new Order { who = "MARROW'S RUSH ORDER", title = "Windbirch planks for the ridge", desc = "windbirch planks sold", need = 3, rep = 80, coins = 900, test = p => p.plank && p.Kind == WoodKind.Birch },
            new Order { who = "MARROW'S RIDGE ORDER", title = "Dense windbirch for the lookout", desc = "dense windbirch pieces sold", need = 4, rep = 110, coins = 1600, test = p => p.Bonus > 0 && p.Kind == WoodKind.Birch },
            new Order { who = "THE LANTERN FESTIVAL", title = "Glowcap willow for the lanterns", desc = "glowcap willow pieces sold", need = 3, rep = 150, coins = 3200, test = p => p.Kind == WoodKind.Willow },
            new Order { who = "AUNTIE PLUME'S ORDER", title = "The rocking chair, at last", desc = "rocking chair sold (workbench, 5 planks)", need = 1, rep = 120, coins = 1400, test = p => p.good && p.recipe == Crafting.RockingChair },
            new Order { who = "ASHBY'S FORGE ORDER", title = "Emberwood for the great bellows", desc = "emberwood pieces sold (Cinderpeak, Rank 3)", need = 4, rep = 200, coins = 6000, test = p => p.Kind == WoodKind.Ember },
        };

        // Slow on purpose (v0.17): each rank takes real work, and each one opens something worth having.
        public static readonly int[] RankRep = { 0, 150, 450, 1000, 1800, 3000 };
        public static readonly string[] RankName = { "Apprentice", "Journeyman", "Lantern-bearer", "Woodwright", "Cinder-walker", "Master Woodcutter" };
        public static readonly string[] RankPerk =
        {
            "", "opens Whistlecliff Ridge, the mill and the densifier", "opens Mirelight Bog (bring a lantern) and the steel axe",
            "opens Cinder Pass to Cinderpeak, the Ridgeforged axe and the Mk III densifier", "the Emberglass axe (bring 3 shards) and the Mk IV densifier", "the Mk V densifier",
        };
        float salesRep;   // a little reputation for every sale: one point per 300 coins of wood (v0.22: wood pays 1.5x, so this keeps rep per tree the same)
        public int Rank { get { int r = 0; for (int i = 0; i < RankRep.Length; i++) if (rep >= RankRep[i]) r = i; return r; } }
        public Order Current { get { return orderIndex < orders.Length ? orders[orderIndex] : null; } }

        public static readonly string[] AxeNames = { "Flint hatchet", "Iron axe", "Steel axe", "Ridgeforged axe", "Emberglass axe" };
        static readonly float[] AxePowers = { 0.58f, 1f, 1.75f, 2.35f, 3.55f };   // v0.22: slow, weighty chopping. A pine trunk is 12 flint swings, 7 iron, 4 steel, 3 Ridgeforged, 2 Emberglass
        // how many swings a full-grown pine trunk takes with this axe (shown when you buy one)
        public static int PineSwings(int tier) { return Mathf.CeilToInt(1f / (AxePowers[Mathf.Clamp(tier, 0, AxePowers.Length - 1)] * 0.06f / 0.41f) - 0.001f); }
        // emberglass shards found on Cinderpeak (v0.18): three make an Emberglass axe
        public int Shards { get { int n = 0; for (int i = 1; i <= 3; i++) if (Has("shard_" + i)) n++; return n; } }
        public float AxePower { get { return AxePowers[Mathf.Clamp(axeTier, 0, AxePowers.Length - 1)]; } }

        void Awake() { I = this; NetId.Reset(); FillCommissions(); }

        // ---------- the command layer (see Net/Commands.cs) ----------
        public Machine.Kind lastPlaceKind;
        public int lastPlaceTier = -1;
        public int lastPay;

        public bool Do(Cmd c)
        {
            if (Commands.Log) Debug.Log("Timberfall cmd: " + c);
            if (Commands.Route != null && Commands.Route(c)) return true;
            return Run(c);
        }

        // Runs a command on this machine. In co-op only the host calls this.
        public bool Run(Cmd c)
        {
            switch (c.type)
            {
                case CmdType.Sell:
                {
                    var p = NetId.Find<WoodPiece>(c.target);
                    if (p == null) return false;
                    lastPay = Sell(p);
                    return true;
                }
                case CmdType.Buy:
                {
                    var it = Items.Find(x => x.id == c.item);
                    if (it == null) return false;
                    return Buy(it, out lastPlaceKind, out lastPlaceTier);
                }
                case CmdType.Strap:
                {
                    var v = NetId.Find<Vehicle>(c.target);
                    if (v == null) return false;
                    v.ToggleStrap();
                    return true;
                }
                case CmdType.Recipe:
                {
                    var m = NetId.Find<Machine>(c.target);
                    if (m == null) return false;
                    m.NextRecipe();
                    return true;
                }
                default:
                    return false;   // Plant runs in Player for now; listed so the network layer knows the shape
            }
        }

        public void FillCommissions()
        {
            while (commissions.Count < 3) commissions.Add(Commission.Random(Rank));
        }

        // Returns how many seeds actually fit.
        public int AddSeed(WoodKind k, int n)
        {
            if ((int)k < 0 || (int)k >= seeds.Length) return 0;
            int total = 0; foreach (var n0 in seeds) total += n0;
            int fit = Mathf.Clamp(SeedCap - total, 0, n);
            seeds[(int)k] += fit;
            return fit;
        }

        void Update()
        {
            // the only slow-motion in the game is the split-second hit-stop on "Timber!": never let it stick
            if (Time.timeScale != 1f && !Player.Stopping) Time.timeScale = 1f;
            if (toastT > 0) toastT -= Time.deltaTime;
            if (shoutT > 0) shoutT -= Time.unscaledDeltaTime;
            if (Hud.Started)
            {
                autosave -= Time.deltaTime;
                if (autosave <= 0) { autosave = 60f; SaveSystem.Save(); }
            }
            clockMinutes += Time.deltaTime * 2f;
            int r = Rank;
            if (r > lastRank)
            {
                lastRank = r;
                Toast("Rank up! You are now a " + RankName[r]);
                Sfx.Play("bell");
            }
        }

        public void SyncRank() { lastRank = Rank; }

        // adds to one of the goals ledger's lifetime counts (Ledger.Felled, Ledger.Earned...)
        public void Count(int slot, int n = 1)
        {
            if (slot >= 0 && slot < tally.Length) tally[slot] = (int)Math.Min(int.MaxValue, (long)tally[slot] + n);
        }
        void OnApplicationQuit() { if (Hud.Started) SaveSystem.Save(); }

        public void Toast(string s) { toast = s; toastT = 1.8f; }
        public void Shout(string s) { shout = s; shoutT = 1.3f; }

        public int Sell(WoodPiece p)
        {
            int pay = p.Value();
            bool rush = RoadEvents.I != null && RoadEvents.I.Rush(p);
            if (rush) pay = Mathf.RoundToInt(pay * (1f + RoadEvents.RushBonus));
            coins += pay;
            Oddities.Sold(this, p, pay);
            // the goals ledger's counts
            saleRun = Time.time - lastSaleT < Ledger.RunGap ? saleRun + 1 : 1;
            lastSaleT = Time.time;
            if (saleRun > tally[Ledger.BestRun]) tally[Ledger.BestRun] = saleRun;
            if (p.Bonus > 0) Count(Ledger.DenseSold);
            int earned = pay;
            salesRep += pay / 300f;
            int gotRep = Mathf.FloorToInt(salesRep);
            if (gotRep > 0) { rep += gotRep; salesRep -= gotRep; }
            var o = Current;
            if (o != null && o.test(p))
            {
                orderCount++;
                if (orderCount >= o.need)
                {
                    coins += o.coins; rep += o.rep; orderIndex++; orderCount = 0;
                    earned += o.coins;
                    Invoke("OrderDone", 0.9f);
                    lastDone = o;
                }
            }
            string extra = "";
            if (p.good)
            {
                for (int i = 0; i < commissions.Count; i++)
                {
                    var c = commissions[i];
                    if (!c.Matches(p)) continue;
                    coins += c.coins; rep += c.rep; pay += c.coins;
                    earned += c.coins; Count(Ledger.Commissions);
                    extra = "  ·  commission filled! +" + c.rep + " rep";
                    commissions.RemoveAt(i);
                    commissions.Insert(i, Commission.Random(Rank));
                    break;
                }
            }
            Count(Ledger.Earned, earned);
            if (pops.Count >= 5) pops.RemoveAt(0);
            pops.Add(new Pop { text = "+" + pay.ToString("N0"), sub = p.Label() + (rush ? " · market rush!" : ""), prize = p.Trait != 0 || p.Bonus > 0, run = saleRun });
            Toast("+" + pay + " coins" + (rush ? " (market rush!)" : "") + (gotRep > 0 && extra == "" ? " · +" + gotRep + " rep" : "") + extra);
            Sfx.Play("bell");
            return pay;
        }

        Order lastDone;
        void OrderDone() { if (lastDone != null) { Toast("Order done! +" + lastDone.coins + " coins, +" + lastDone.rep + " rep"); Sfx.Play("buy"); } }

        // ---------- shop ----------
        public class Item
        {
            public string id, name, desc;
            public int price, rank, tier = -1;
        }

        List<Item> items;
        public List<Item> Items
        {
            get
            {
                if (items == null)
                {
                    items = new List<Item>
                    {
                        new Item { id = "pouch", name = "Seed pouch", price = 75, desc = "Holds 20 seeds instead of 3. Replanting a wild stump earns reputation." },
                        new Item { id = "strap", name = "Strap tool", price = 120, desc = "Press G by a cart or wagon to strap the load so it can't spill." },
                        new Item { id = "cap", name = "Patched work cap", price = 150, desc = "Your first hat. Flops when you run. Purely for looks." },
                        new Item { id = "bucksaw", name = "Bucksaw", price = 220, desc = "Cuts felled logs on the ground twice as fast as an axe, so you can size them for the cart." },
                        new Item { id = "iron", name = "Iron axe head", price = 600, desc = "A real axe at last. A pine falls in 7 swings instead of 12." },
                        new Item { id = "whetstone", name = "Pocket whetstone", price = 250, desc = "Sharpen your axe anywhere with R. Slower than a grindstone, but no walk back." },
                        new Item { id = "pike", name = "Pike pole", price = 450, desc = "Press 3 to hold it, then click a log to hook it from twice as far away." },
                        new Item { id = "clementine", name = "Fix up Clementine", price = 1400, desc = "The old orange pickup parked by your plot. Bram patches her tyre and radiator. A real engine: carries about 4 logs and goes three times as fast as the cart." },
                        new Item { id = "mill", name = "Rattlebox Mill", price = 2000, rank = 1, desc = "For your plot. Logs dropped in the hopper come out as planks, and planks sell for more than logs." },
                        new Item { id = "bench", name = "Joiner's workbench", price = 1200, rank = 1, desc = "For your plot. Drop planks on it to craft crates, stools, chairs and tables for the commission board. E changes what it makes." },
                    };
                    for (int i = 0; i < Machine.Tiers.Length; i++)
                    {
                        var t = Machine.Tiers[i];
                        items.Add(new Item { id = "den" + i, tier = i, name = t.name + " (" + t.mk + ")", price = t.price, rank = t.rank,
                            desc = "For your plot. Squeezes wood denser, and dense wood sells for more." + (i > 0 ? " Squeezes harder than your old press, and trades it in for 60%." : "") });
                    }
                    items.Add(new Item { id = "steel", name = "Steel axe head", price = 4000, rank = 2, desc = "A pine falls in 4 swings, and it's the first head that can cut glowcap willow and frostpine." });
                    items.Add(new Item { id = "ridge", name = "Ridgeforged axe", price = 12000, rank = 3, desc = "Forged by Bram from ridge iron and quenched in snowmelt. A pine falls in 3 swings, and it's the first head that can cut emberwood." });
                    items.Add(new Item { id = "ember", name = "Emberglass axe", price = 30000, rank = 4, desc = "Ashby forges it at Cinder Camp from three emberglass shards you find on Cinderpeak; Fennick takes the order. A pine falls in 2 swings." });
                    items.Add(new Item { id = "windbreak", name = "Windbreak panel", price = 300, rank = 1, desc = "Stand it anywhere. Logs, carts and wagons within 7 m ignore ridge gusts. Buy as many as you like." });
                    items.Add(new Item { id = "conveyor", name = "Conveyor section", price = 160, rank = 1, desc = "A 4 m roller conveyor for your plot, like the one at the sell yard. Line them up to feed your machines. Buy as many as you like." });
                    items.Add(new Item { id = "harness", name = "Hauling harness", price = 900, rank = 1, desc = "Leather shoulder straps. Heavy logs and loaded carts slow you down half as much." });
                    items.Add(new Item { id = "flannel", name = "Bandana and flannel", price = 800, rank = 1, desc = "Ridge outfit with a flapping bandana. Purely for looks." });
                    items.Add(new Item { id = "charm", name = "Seedcatcher charm", price = 2200, rank = 2, desc = "+1 seed from every tree you fell." });
                    items.Add(new Item { id = "hickory", name = "Hickory handle", price = 3000, rank = 2, desc = "Swings 25% faster than ash." });
                    items.Add(new Item { id = "wagon", name = "Ox wagon", price = 3500, rank = 1, desc = "Carries about 9 logs. Press E to drive it. Sways on every turn." });
                    items.Add(new Item { id = "lantern", name = "Hooded lantern", price = 1500, rank = 2, desc = "Lights up around you after dark. With it, Lantern-bearers may pass the Mirelight Bog gate." });
                    items.Add(new Item { id = "mat", name = "Plank road mat", price = 150, rank = 2, desc = "Lay it on the bog mud. Carts and wagons near it don't sink. Buy as many as you like." });
                    items.Add(new Item { id = "trailer", name = "Log trailer", price = 5000, rank = 2, desc = "Hitches behind the ox wagon, Clementine, the tractor or the flatbed for a second load. Snakes on downhill turns. F beside it hitches or unhitches." });
                    items.Add(new Item { id = "tractor", name = "Mud tractor", price = 9000, rank = 2, desc = "Chugs through bog mud without sinking and tows the log trailer. A small rack on the back. Slow but unstoppable." });
                    items.Add(new Item { id = "flatbed", name = "Bramble flatbed truck", price = 16000, rank = 3, desc = "A big teal truck with a stake bed for about 10 logs. Fast and bouncy: strap the load before the bumps." });
                }
                return items;
            }
        }

        // An item's price as written in the shop, for messages that mention it ("1,400").
        public string Price(string id)
        {
            var it = Items.Find(x => x.id == id);
            return it != null ? it.price.ToString("N0") : "?";
        }

        public string Status(Item it)
        {
            if (it.id == "strap" && strapTool) return "Owned";
            if (it.id == "iron" && axeTier >= 1) return "Owned";
            if (it.id == "steel" && axeTier >= 2) return "Owned";
            if (it.id == "ridge" && axeTier >= 3) return "Owned";
            if (it.id == "ember" && axeTier >= 4) return "Owned";
            if (it.id == "mill" && mill != null) return "Owned";
            if (it.id == "bench" && workbench != null) return "Owned";
            if (it.id == "wagon" && wagon != null) return "Owned";
            if (it.id == "trailer" && trailer != null) return "Owned";
            if (it.id == "clementine" && Has("clementine")) return "Owned";
            if (it.id == "tractor" && tractor != null) return "Owned";
            if (it.id == "flatbed" && flatbed != null) return "Owned";
            if (it.id == "lantern" && Has("lantern")) return "Owned";
            if (it.id == "pouch" || it.id == "cap" || it.id == "bucksaw" || it.id == "pike" || it.id == "flannel" || it.id == "charm" || it.id == "hickory" || it.id == "whetstone" || it.id == "harness")
                if (Has(it.id)) return "Owned";
            if (it.id == "trailer" && wagon == null && tractor == null && flatbed == null && !Has("clementine") && Rank >= it.rank) return "Needs something to tow it";
            if (it.tier >= 0 && densifier != null && densifier.tier >= it.tier) return "Owned";
            if (Rank < it.rank) return it.rank < RankName.Length ? "Needs " + RankName[it.rank] : "Later areas";
            if (it.id == "ember" && Shards < 3) return "Needs 3 emberglass shards (have " + Shards + ")";
            if (coins < it.price) return "Save up";
            return "";
        }

        // Returns a machine kind to place, or null.
        public bool Buy(Item it, out Machine.Kind placeKind, out int placeTier)
        {
            placeKind = Machine.Kind.Densifier; placeTier = -1;
            if (Status(it) != "") return false;
            coins -= it.price;
            if (!flags.Contains("guide_buy")) flags.Add("guide_buy");   // the first-day guide (v0.21)
            Sfx.Play("buy");
            switch (it.id)
            {
                case "strap": strapTool = true; Toast("Strap tool: press G by a cart"); break;
                case "iron": dull = 0f; axeTier = Mathf.Max(axeTier, 1); Toast("Iron axe head fitted. A pine now falls in " + PineSwings(1) + " swings (was " + PineSwings(0) + ")"); break;
                case "steel": dull = 0f; axeTier = Mathf.Max(axeTier, 2); Toast("Steel axe head fitted. A pine now falls in " + PineSwings(2) + " swings (was " + PineSwings(1) + ")"); break;
                case "ridge": dull = 0f; axeTier = Mathf.Max(axeTier, 3); Toast("The Ridgeforged axe is yours. Feel that bite. A pine now falls in " + PineSwings(3) + " swings (was " + PineSwings(2) + ")"); break;
                case "ember": dull = 0f; axeTier = Mathf.Max(axeTier, 4); Toast("The Emberglass axe! Its edge glows like the crater. A pine now falls in " + PineSwings(4) + " swings (was " + PineSwings(3) + ")"); break;
                case "wagon":
                    var x = 22f;
                    wagon = Vehicle.Create(true, Terra.At(x, Terra.RZ(x)) + Vector3.up * 0.3f, -Mathf.Atan(Terra.RoadSlope(x)) * Mathf.Rad2Deg);
                    Toast("Your ox wagon is waiting on the road");
                    break;
                case "mill": placeKind = Machine.Kind.Mill; placeTier = 0; break;
                case "bench": placeKind = Machine.Kind.Workbench; placeTier = 0; break;
                case "windbreak": placeKind = Machine.Kind.Windbreak; placeTier = 0; break;
                case "conveyor": placeKind = Machine.Kind.Conveyor; placeTier = 0; break;
                case "mat": placeKind = Machine.Kind.Mat; placeTier = 0; break;
                case "lantern": flags.Add("lantern"); Toast(Rank >= 2 ? "Hooded lantern lit. The Mirelight gate is open to you" : "Hooded lantern bought"); break;
                case "pouch": case "cap": case "bucksaw": case "pike": case "flannel": case "charm": case "hickory": case "whetstone": case "harness":
                    flags.Add(it.id);
                    Toast(it.name + (it.id == "cap" || it.id == "flannel" ? ": looking sharp" : " bought"));
                    if (Player.I != null) Player.I.RefreshOutfit();
                    break;
                case "trailer":
                {
                    var tow = wagon != null ? wagon : tractor != null ? tractor : flatbed != null ? flatbed : truck;
                    trailer = Vehicle.Create(false, tow.transform.TransformPoint(-tow.hx - 3.7f, 0.3f, 0), tow.transform.eulerAngles.y, true);
                    trailer.Hitch(tow);
                    Toast("Log trailer hitched to your " + tow.Title);
                    break;
                }
                case "clementine":
                    flags.Add("clementine");
                    if (truck != null) truck.engine.Repair();
                    Toast("Clementine coughs, sputters and purrs. Press E beside her to drive");
                    break;
                case "tractor":
                case "flatbed":
                {
                    float vx = it.id == "tractor" ? 33f : 6f;
                    var veh = Engine.Create(it.id == "tractor" ? Engine.Model.Tractor : Engine.Model.Flatbed, Terra.At(vx, Terra.RZ(vx)) + Vector3.up * 0.4f, -Mathf.Atan(Terra.RoadSlope(vx)) * Mathf.Rad2Deg);
                    if (it.id == "tractor") tractor = veh; else flatbed = veh;
                    Toast("Your " + veh.Title + " is waiting on the road" + (it.id == "tractor" ? " by the shop" : " west of the shop"));
                    break;
                }
                default:
                    if (densifier != null)
                    {
                        coins += Mathf.RoundToInt(Machine.Tiers[densifier.tier].price * 0.6f);
                        densifier.tier = it.tier;
                        densifier.Rebuild();
                        Toast(Machine.Tiers[it.tier].name + " installed! Old press traded in");
                    }
                    else { placeKind = Machine.Kind.Densifier; placeTier = it.tier; }
                    break;
            }
            return true;
        }
    }
}
