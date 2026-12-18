# Changelog

## v0.25.0 — dev tools for testing (2026-12-18)

A tab in the pause menu for testing late-game things without the long climb. Not run in Unity yet (the scripts compile against Unity's 2021.3 libraries).

- **Esc > Dev.** Always there, no switch needed. Everything it does goes into your save like normal play, so use a spare save if you want to keep your real one honest.
  - **Max everything:** Master Woodcutter, +1,000,000 coins, the Emberglass axe, all three emberglass shards, every tool, outfit and vehicle (wagon, trailer, Clementine fixed, tractor, flatbed), and a full seed pouch. Machines that need placing (mill, workbench, densifiers, conveyors) stay in the shop; you have the coins to buy them.
  - **Rank:** jump straight to any of the six ranks, up or down.
  - **Coins:** +1,000, +10,000, +100,000 or +1,000,000.
  - **Axe:** pick any of the five axes, sharpen it, or make it blunt to test sharpening.
  - **Unlocks:** all 3 shards, light the Five Lanterns (wakes the starbloom), show the whole map (secrets stay secret), fill the seed pouch.
  - **Go to:** jump to your plot, the shop, the Exchange, the lookout, the bog, Puffcap Woods, the top of the Ice Run, the frozen lake, Cinder Camp, the Cinderpeak rim, Starfall Hollow's vines, the Gloam or the Brink. You let go of anything you're holding or pulling first, and it doesn't work while driving. Gates still check your rank.
  - **Time of day:** morning, noon, dusk or midnight (for Moonlit willow and the night lights).
- The old P / Shift+P test shortcuts are still in Extras.
- The version on the title screen was still saying 0.23.0; it now says 0.25.0.

## v0.24.0 — places you shouldn't be, and prices you have to find out (2026-12-17)

Not run in Unity yet (the scripts do compile against Unity's 2021.3 libraries).

- **Two secret places, each with a rare wood that grows nowhere else.** Nothing on the map, the Woodbook or an arrival card mentions them until you've been there. Finding one gives 30 rep, puts it on your map and gives its wood a Woodbook row.
  - **Hollin's Dig** (Whistlecliff Ridge, Rank 1). An old mine in the bluff at the ridge's north-west corner, just north of the lookout, boarded up with a KEEP OUT sign. Crouch (C) through the gap low on the right of the boards. An incline climbs into the dark, turns west, then north to a drop where the floor has fallen in: 3 m across, 4.5 m deep, with one old plank left over it. Walk the plank or jump it. Past it is **the Gloam**, a grotto lit through a hole in its roof, where two **gloamjade** trees grow (pale bark, glowing jade crown and jade heartwood). Needs a steel axe. Fall into the drop and you can't climb out the way you came: a low passage leads east to a crack in the bluff's east face. Carrying a heavy log back over that plank is the hard part.
  - **The Brink** (Frostpine Heights, Rank 3). Just east of the top of the Ice Run, a cairn at the foot of the north wall says TURN BACK. From it, a broken line of ledges climbs the wall eastwards to a crag at the very top edge of the world, where two wind-bent **brinkgold** trees grow (dark bark, gold needles combed out to one side). Needs the Ridgeforged axe. Three of the ledges are rotten (paler, with cracks): stand on one for more than a second and it gives way. It's back about 15 seconds later. Fell brinkgold from the north side and it drops off the crag to the plateau. You can just see the gold over the crag's edge from the plateau.
  - Both woods drop no seeds and grow back where they stood in about 9 minutes. Gloamjade swings: 6 steel, 4 Ridgeforged, 3 Emberglass. Brinkgold: 5 Ridgeforged, 3 Emberglass. They're the most valuable woods in the game; how valuable is for you to find out.
- **No prices until you sell.** Wood no longer says what it's worth anywhere before you sell it, so you find out at the Exchange and work out for yourself how much the mill, the densifier and each forest's trick add.
  - Gone: "worth about" on logs you look at or carry, the coin total on carts, wagons and trucks, "Worth about" after crafting or milling, "+15% value" after the densifier, the "×2.5" style multipliers in the Woodbook, "+50%" on prize wood (cards, signs and toasts), "Worth 3 times..." on rare trees, "worth 8 times plain wood" for emberwood, the percentages in the shop's mill and densifier text, and the market rush's percentage.
  - Still there, because you've earned them by selling: the gold price that floats up after each sale and the "+coins" toast, and the Woodbook's "Sold N · best X coins" for each wood. Fixed rewards (orders, deliveries, commissions, ledger steps, shop prices) are unchanged.
- The ledger's "Every grain" still asks for 8 kinds of wood, so the secret woods aren't needed for it.
- Old saves load as before. A few windbirches that stood where the bluff now is, and a few frostpines at the foot of the north wall, are gone.

## v0.23.0 — heavy logs, a dulling axe, and chops you can feel (2026-12-16)

Not run in Unity yet.

- **Axe wear.** Every hit wears the edge a little. A dull axe still cuts, but at 60% of its bite. The flint hatchet goes dull in about 4 pines, iron in about 12, steel in about 45, and the Ridgeforged axe hardly ever. **The Emberglass axe never dulls.** A new axe head comes sharp.
  - **Sharpening:** stand by a **grindstone** and press **R** (1.2 s). There's one in Fennick's yard and one in the corner of your plot. A **pocket whetstone** (250) lets you sharpen anywhere with R, but it takes 2.6 s.
  - A small bar under the axe slot shows your edge: green, then amber, then red. You get a toast at half-dull and at blunt.
- **Weight.** Logs are light, hefty, heavy or very heavy (shown when you look at one). Carrying a heavy log slows you down a lot (up to 60% slower), and its far end drags along the ground. Pulling a loaded handcart slows you by what's on it. The new **hauling harness** (900, Journeyman) halves the slowdown. Trucks and wagons feel like a relief.
- **Every hit has weight.**
  - A low, woody thunk under each chop, and it gets deeper as the cut goes deeper. More chips fly as the cut deepens.
  - The notch grows taller as you cut and has a dark groove in the middle.
  - The tree creaks at 60% and again, louder and further over, at 85%.
  - When you cut through, the tree doesn't drop right away. It groans and tips over for about a second ("Creeeak... stand clear!"), and then it falls.

## v0.22.0 — slow, weighty chopping (2026-12-16)

Every tree should feel like a small job worth finishing, and every new axe should feel like a big jump. Not run in Unity yet.

- **Slower swing.** A swing takes 0.55 s (was 0.38 s), 0.42 s with the hickory handle. Each hit shakes the camera a little harder.
- **Smaller bites.** Swings through a full pine trunk, by axe: flint hatchet **12**, iron **7**, steel **4**, Ridgeforged **3**, Emberglass **2** (it was 5, 4, 3, 2, 2). Branches come off in about half the swings of a trunk.
- **Every axe says what it buys you.** The shop text and the toast when you fit a new head say how many swings a pine now takes, and how many it took before.
- **Trees are worth more.** All wood pays 1.5 times as much as before. Reputation from sales is one point per 300 coins (was 200), so you rank up per tree at the same pace.
- **Swings left.** Aim at a trunk or branch and the info line shows how many swings are left and what the wood is worth.

| Swings to fell | Flint | Iron | Steel | Ridge | Ember |
|---|---|---|---|---|---|
| Pine, apple, birch | 12–13 | 7 | 4 | 3 | 2 |
| Puffwood | 11 | 6 | 4 | 3 | 2 |
| Glowcap willow | — | — | 5 | 4 | 3 |
| Frostpine | — | — | 7 | 5 | 4 |
| Emberwood | — | — | — | 5 | 3 |

## v0.21.0 — the north, and a trick for every forest (2026-12-16)

The world nearly doubles, every forest plays differently, and the first hour is friendlier. None of this has run in Unity yet: tell me what looks or feels off.

- **A bigger world: the north.** A new road, the **Northway**, leaves the main road west of your plot (signpost "NORTHWAY ^"), cuts through the valley's north wall in a narrow gap and runs on to two new areas. The world now reaches 340 m north instead of 120 m.
- **Puffcap Woods (Rank 1).** A forest of giant mushrooms past the Puffcap gap. Their stalks are **puffwood** (2 times plain wood): soft (quick to chop), light (logs bounce, tumble and throw far), and every hit puffs out spores. Orange **bounce caps** on the ground throw you about 6 m into the air, and they bounce logs, carts and trucks too.
- **Frostpine Heights (Rank 3).** Snow up a long slope to a plateau, with tall **frostpine** (6 times plain wood, needs the steel axe) and snow falling around you.
  - **The Ice Run:** an 80 m chute of glassy ice from the plateau down to a catch pen by the Northway. Push logs in at the top and they slide all the way down at speed. You can ride it yourself.
  - **The frozen lake:** flat ice where your feet keep sliding and trucks barely grip.
  - The **Frostpine lodge** and a warm fire beside the catch pen.
- **A trick for every forest (prize wood).** Do the forest's trick and that wood is worth **+50%**. Its name shows on the sell pop and the price tag.

  | Wood | Trick | Prize name |
  | --- | --- | --- |
  | Windbirch | Fell it during a gust (chop it nearly through, wait for the gust, finish it) | Windswept |
  | Glowcap willow | Fell it at night | Moonlit |
  | Puffwood | Bounce the log off a bounce cap | Boinged |
  | Frostpine | Send the log down the whole Ice Run | Ice-cured |

- **Apples.** Chopping an apple tree shakes up to 3 apples out of its crown. Walk over one to eat it: 20 seconds of **apple pep** (you run about a third faster). The HUD shows the time left.
- **Arrival cards.** The first time you walk into each area its name comes up big, with one line on its trick.
- **First-day guide.** A checklist on the HUD for a new game: grab the cart, sell at the Exchange, fell a tree, carry a log, buy something, finish Auntie Plume's first order. Each step pays 25 coins and the whole list 100 more. Saves already past the first order skip it. Switch: Esc > Extras > First-day guide.
- **Sale pops.** Every sale floats its price up from the bottom of the screen, big and gold, with what you sold. Prize and dense wood get a cream tag, and a quick run of sales counts up ("haul x4").
- **A quicker start.** The flint hatchet hits harder (a pine trunk is about 5 hits, was 7) and the iron axe a little harder (about 4, was 5). Everything later is unchanged, so the long climb stays slow.
- **New delivery jobs:** puffwood for Bram's fence posts (Rank 1), Boinged puffwood for Tamsin's porch (Rank 1), Ice-cured frostpine for Auntie Plume's mantel (Rank 3). Market rushes can now be for puffwood or frostpine.
- **Map and Woodbook.** The map grows north once you've been to Puffcap Woods, with five new places (Puffcap gap, Frostpine gate, the catch pen and lodge, the top of the Ice Run, the frozen lake) and the Ice Run dotted in. The Woodbook has rows for puffwood and frostpine, and each wood's row names its trick.
- **Old saves** load as before. The valley is unchanged except for the trees that stood on the new road. The "Valley walker" goal now counts 12 places and "Every grain" all 8 woods.

## v0.20.0 — the goals ledger (2026-12-06)

Long goals for the whole game, so there's always something to work towards between one rank and the next.

- **Goals ledger (press L).** 13 goals, each in three steps: bronze, silver and gold.

  | Goal | Bronze | Silver | Gold |
  | --- | --- | --- | --- |
  | Timber! (trees felled) | 10 | 60 | 250 |
  | Coin by coin (coins earned from wood: sales, orders, commissions, deliveries) | 2,000 | 25,000 | 150,000 |
  | Big haul (pieces sold in one go, one right after another) | 5 | 10 | 18 |
  | Every grain (kinds of wood sold) | 2 | 4 | all 6 |
  | Prize piece (one piece sold for) | 200 | 1,500 | 6,000 |
  | Green thumb (seeds planted) | 5 | 25 | 100 |
  | Dense and proud (dense pieces sold, from Journeyman) | 10 | 60 | 250 |
  | Joiner (commissions filled, from Journeyman) | 2 | 10 | 30 |
  | Good neighbour (delivery jobs finished) | 3 | 12 | 40 |
  | Valley walker (places found on the map) | 2 | 4 | all 7 |
  | Odd one out (rare trees found) | 1 | 3 | all 5 |
  | Cinderpeak (from Woodwright) | first ledge | the rim | all 3 shards |
  | ??? | a page that stays blank until you find a certain secret | | |

- **Rewards.** Each step pays the moment it's done. Bronze: 50 to 200 coins and 3 rep. Silver: 400 to 800 coins and 8 rep. Gold: 1,500 to 4,000 coins, 15 rep and a "Gold medal!" shout. Filling every page pays 10,000 coins and 100 rep. The rewards are small on purpose: about 340 rep across all 39 steps, most of it from gold steps, so the ranks still take real work.
- **Your goal on the HUD.** A small card under the rank card shows the goal you're working on and how far along you are. It picks the step you're closest to finishing and stays with it until that step is done, so it doesn't jump around with every sale. Click a goal in the ledger to pin it to the HUD instead (click again to unpin). The card glows for a moment when you win a medal.
- **Old saves.** Goals the game could already tell (kinds of wood sold and the best price, from the Woodbook; places found; rare trees; Cinderpeak flags and shards; the secret) count straight away, and pay out the first time you load. Counts the game didn't keep before (trees felled, coins earned, seeds planted, loads, dense pieces, commissions, deliveries) start from zero.
- The ledger has its own switch in Esc > Extras ("Goals ledger"). Switching it off hides the ledger and the HUD card and stops the payouts.

## v0.19.0 — Starfall Hollow, a secret (2026-12-06)

A secret place on the north hill, for the players who go looking.

- **Starfall Hollow.** Up the hill north of the Timber Exchange stands a ring of tall, mossy crags: the rim of a crater a falling star left long ago. The only way in is a narrow crack in its south face, hidden behind a curtain of vines (push through them). It's 1.6 m wide, so you walk in and nothing on wheels follows. Inside is a quiet mossy glade with a pond, ferns, glowing flowers, fireflies and a soft light at night.
- **Clues, no signposts.** The crag can be seen from the meadow. Biscuit catches a scent and runs to the vines when you're near. Fireflies drift out through the vines at dusk, there's a faint chime nearby, the map shows an odd flat ring on the hill, and the Woodbook has a new mystery row: "Marrow swears a star fell on the north hill long ago, and something grew where it landed."
- **Finding it** gives 40 rep, puts Starfall Hollow on your map and the starbloom in your Woodbook.
- **The starbloom.** The valley's only starbloom tree grows in the hollow: a tall silver trunk with a night-blue crown full of glowing blossoms. Its wood is worth 10 times plain wood, the most of any. At first your axe just rings off its glassy bark.
- **The Five Lanterns.** A shrine at the back of the hollow, built round the fallen star itself. Lay one log of each wood in its stone basin (applewood, pine, windbirch, glowcap willow and emberwood) and that wood's lantern lights (+20 rep each). Press E at the shrine to see which are still dark. Emberwood comes from Cinderpeak, so lighting all five takes most of the game.
- **When all five are lit**, the starbloom wakes (+150 rep): it can be cut, and it grows back in about 12 minutes, though it never drops seeds. And Starfall's blessing makes every sapling you plant grow twice as fast from then on.
- You can't plant anything in or right round the hollow.
- The valley is otherwise untouched: every tree is where it was, and old saves load as before.

## v0.18.0 — Cinderpeak (2026-12-05)

A new area east of the valley: a smoking volcano you climb by jumping up a stair of stone columns, to cut the most valuable wood in the game.

- **Cinder Pass.** The east end of the main road no longer stops at a rockslide. At Rank 3 (Woodwright) the gate lifts and the road runs on through the valley wall into the Cinder basin, a plain of ash with Cinderpeak in the middle. The haze thins as you come through the pass, so the volcano looms up.
- **Cinder Camp.** The road ends at a camp with Ashby's forge hut, a fire pit and signposts. Ashby is a badger and a smith: press E beside Ashby for tips. Biscuit waits by the fire while you're on the volcano (too hot for paws).
- **The Cinder Stair.** The steep upper slope is hot scree: you slide straight down it and can't jump while sliding. The only way up is 33 basalt columns that spiral round the cone, with three ledges to rest on, three columns across a lava flow, and the crater rim at the top. The jumps get a little longer and the columns a little smaller as you climb.
- **Ropes.** Each ledge flag you touch (and the one on the rim) drops a rope to the rope post at the bottom of the stair. Press E at the post to go straight up to the highest flag you've reached, so a fall only costs the walk back. Each flag gives rep the first time: 5, 10, 15, then 20 for the rim.
- **Lava.** Three glowing flows run down the cone into pools, and a lava lake fills the crater. Step in and Ashby hauls you out at the camp. A log that rolls into lava burns up.
- **Emberwood.** A new wood worth 8 times plain wood (glowcap willow is 4.5). It grows only on Cinderpeak: two trees on Ledge 1, three each on Ledges 2 and 3, and two big "heartfire" trees on the rim. It needs the Ridgeforged axe (other axes barely scorch it), and a trunk takes about 4 hits. Chop from the uphill side and the tree falls off the ledge and tumbles down the scree to the foot of the cone, where you load it up. Emberwood drops no seeds and takes about 7 minutes to grow back. It has a Woodbook row (a mystery until you've seen one), its own map colour, charcoal bark with glowing cracks, and comes out of the densifier glowing orange.
- **Emberglass axe.** Three emberglass shards are hidden on Cinderpeak: one on the far side of the rim, one on a pillar off the third ledge and one on a pillar in a lava flow (+15 rep each). With all three and Rank 4 (Cinder-walker), Fennick takes the order for the Emberglass axe: 30,000 coins, 5 times as deep as flint.
- **New order and delivery job.** Order 7, Ashby's forge order: sell 4 pieces of emberwood (6,000 coins, 200 rep). Delivery job: 3 emberwood logs to Ashby's forge (3,000 coins, 40 rep).
- **Map.** Once you've been through the pass, the map widens to show the Cinder basin, with Cinder Pass, Cinder Camp, the Cinder Stair (dotted up the cone) and the rim. The legend shows emberwood once you've seen it.
- The rockslide at the east end of the road is gone (the west one stays). Nothing you plant grows in the ash.
- **Test shortcut:** with Esc > Extras > Test shortcuts on, Shift+P gives 100 rep (P still gives 1,000 coins), so you can try new areas without the long climb through the ranks.
- The valley itself is untouched: every tree, rock and oddity is exactly where it was, and old saves load as before.

## v0.17.0 — slow and earned (2026-12-05)

Upgrades now take real work. Nothing can be rushed with coins alone: most things also need a rank, and ranks come from orders, deliveries, commissions, rare trees and (a little) from every sale.

**Ranks** (the rank card now shows what the next rank opens):

| Rank | Rep | Opens |
| --- | --- | --- |
| Apprentice | 0 | the meadow |
| Journeyman | 150 (was 100) | Whistlecliff Ridge, the mill, the workbench, the densifier |
| Lantern-bearer | 450 (was 300) | Mirelight Bog (with a lantern), the steel axe |
| Woodwright (new) | 1,000 | the Ridgeforged axe, the Mk III densifier, the flatbed |
| Cinder-walker (new) | 1,800 | the Mk IV densifier |
| Master Woodcutter (new) | 3,000 | the Mk V densifier |

Saves from before this version keep their rank: your rep is scaled up to match the new ladder.

**Axes:** a new fourth axe, the **Ridgeforged axe** (12,000, Woodwright). Chopping takes more swings: a pine trunk is about 7 hits with the flint hatchet, 5 with iron, 3 with steel and 2 or 3 with the Ridgeforged axe (it was 4 with flint).

**Prices:**

| Item | Was | Now | Rank |
| --- | --- | --- | --- |
| Seed pouch | 25 | 75 | |
| Strap tool | 40 | 120 | |
| Work cap | 50 | 150 | |
| Bucksaw | 60 | 220 | |
| Iron axe head | 80 | 600 | |
| Pike pole | 120 | 450 | |
| Fix up Clementine | 250 | 1,400 | |
| Rattlebox Mill | 300 | 2,000 | Journeyman (new) |
| Workbench | 200 | 1,200 | Journeyman (new) |
| Densifier Mk I | 450 | 2,500 | Journeyman (new) |
| Densifier Mk II | 2,400 | 7,000 | Lantern-bearer (was Journeyman) |
| Densifier Mk III | 8,000 | 18,000 | Woodwright (was Lantern-bearer) |
| Densifier Mk IV | 32,000 | 45,000 | Cinder-walker (couldn't be reached before) |
| Densifier Mk V | 90,000 | 100,000 | Master Woodcutter (couldn't be reached before) |
| Steel axe head | 1,200 | 4,000 | Lantern-bearer (was Journeyman) |
| Ridgeforged axe | new | 12,000 | Woodwright |
| Windbreak panel | 120 | 300 | Journeyman |
| Conveyor section | 45 | 160 | Journeyman |
| Bandana and flannel | 400 | 800 | Journeyman |
| Seedcatcher charm | 600 | 2,200 | Lantern-bearer (was Journeyman) |
| Hickory handle | 800 | 3,000 | Lantern-bearer (was Journeyman) |
| Ox wagon | 1,800 | 3,500 | Journeyman |
| Hooded lantern | 350 | 1,500 | Lantern-bearer |
| Plank road mat | 80 | 150 | Lantern-bearer |
| Log trailer | 1,400 | 5,000 | Lantern-bearer (was Journeyman) |
| Mud tractor | 2,600 | 9,000 | Lantern-bearer |
| Bramble flatbed | 4,800 | 16,000 | Woodwright (was Lantern-bearer) |

**Earning:** deliveries pay about 50% more (380 to 1,600), commissions about 50% more, and the story orders pay a little more coin but less rep (40 to 150 each). Every 200 coins of wood you sell adds 1 rep. Replanting a wild stump gives 2 rep (was 3) and a new wild tree 1 (was 2), and saplings take about three minutes to grow (was 35 seconds), so replanting can't be farmed.

**The P shortcut** (+1,000 coins) is now off. Switch it on in Esc > Extras > Test shortcuts if you want it for testing.

## v0.16.3 — bug hunt (2026-12-05)

- **Fixed: coins lost when you opened the shop while carrying a machine you hadn't placed yet.** Opening the shop now puts the unplaced machine back and refunds it first.
- **Fixed: quitting while placing a machine lost its price.** The save now refunds a machine that was bought but not placed.
- **Fixed: wood inside the densifier or the mill vanished if you saved or quit while it was working.** It's now saved and comes back beside the machine's chute, unprocessed.
- **Fixed: both ends of the main road ran straight off the edge of the world.** A rockslide now closes the road at the far end of the ridge and east of the Timber Exchange, and invisible walls stop you (and your logs) at the very edge of the valley.
- Fixed: the log trailer couldn't be bought if the Bramble flatbed was your only vehicle that can tow it.
- Fixed: when the trailer came unhitched on its own, it couldn't bump into the vehicle that had been towing it.
- Fixed: the hickory handle didn't show on your axe until you also bought a new axe head.
- Fixed: strapping an empty cart said "Load strapped". Now it says there's nothing to strap.

## v0.16.2 — bare wood from the densifier (2026-12-05)

- Logs that come out of the densifier now have their bark stripped and show the tree's own wood: rosy applewood, honey pine, creamy windbirch and glowing teal willow, with grain running along the log. Before, every dense log turned the same dark brown.
- Each densifier tier squeezes the wood a shade deeper and glossier, so a Mk V log looks richer than a Mk I.
- Rare wood keeps a hint of what made it special when it's densified (ghostly white, gold, or the twistwood's russet, whose spiral bands become spiral grain).
- Dense planks and anything crafted from them keep their wood's colour too, instead of one brown for all.
- Every cut end, dense or not, now shows growth rings round a dark centre.

## v0.16.1 — crash fix: trees hitting the ground (2026-12-05)

- **Fixed: the game could crash when a felled tree hit the ground.** The landing show (dust, leaves, crash sound) was being built while Unity was still in the middle of reporting the collision. Now the tree only notes that it landed, and the show plays a moment later, outside the physics step.
- Every decorative block in the game (leaves, dust, chips, signs, trims) is now a plain mesh with no collider. Before, each one was made with a collider that was thrown away straight after, thousands of times while the valley was built and every time a chip flew. Loading is quicker and there's much less for physics to trip over.
- The same "only take note during physics" rule now applies to machine hoppers and the tally mill's mouth, which switch a log off when it drops in.
- A stump no longer snaps straight or wobbles under the log that's still sitting on it.
- Glowcap willows keep their natural lean when you chop them (they used to snap upright on the first hit).
- A falling tree keeps its crown until it lands, then sheds it.
- Safety nets: the split-second "Timber!" slow-motion can never get stuck, flying chips and leaves are capped at 260 at once, and a log that a physics glitch throws somewhere impossible is put back on your plot.

## v0.16.0 — delivery jobs (2026-12-05)

- Neighbours now ask for wood delivered to their door: Auntie Plume at her new cottage on the north meadow, Bram at his new woodshed behind the shop, Tamsin at Whistlecliff Lookout (Rank 1) and Old Wick at his lamp shed in Mirelight Bog (Rank 2).
- The current job is pinned under the commissions with how far away it is, marked on the map, and lit up in the world with a glowing ring and a tall beacon.
- Park inside the ring, or drop the wood there: anything that matches is taken and counted, even straight from your truck bed. Deliveries pay more than selling the same wood, plus rep.
- Small offcuts and rare oddity wood don't count, so you can't lose a ghost birch by accident.
- Switch: Esc > Extras > Delivery jobs.

## v0.15.0 — Biscuit (2026-12-05)

- Biscuit, a ginger dog, is asleep on a blanket outside your plot gate. Look at Biscuit and press E to say hello.
- Biscuit follows you everywhere, sits when you stop, naps when you're busy, and catches up after zip-lines and long drives.
- Biscuit rides in the back of Clementine, the flatbed and the tractor, ears flapping.
- Biscuit barks at falling trees, and sometimes runs off to a rare tree you haven't found yet and barks until you follow.
- Press E while looking at Biscuit for a pat.
- Switch: Esc > Extras > Biscuit the dog.

## v0.14.0 — rare trees and the Woodbook (2026-12-05)

- Five kinds of rare "oddity" tree are hidden around the valley: the ghost birch (ridge), goldleaf apple, twistwood pine and hollow apple (meadow), and the lantern willow (bog). Each has its own look and sells for 2 to 6 times its plain wood. The hollow apple has a squirrel's stash inside: 120 coins and 3 seeds when it falls.
- Walk close to one to discover it: its name pops up, you get +10 rep, and it's added to the Woodbook and the map. All five: +50 rep.
- **Woodbook (J):** a page for each wood with how many pieces you've sold and your best price, and a card for each oddity (a hint until you find it).
- Rare wood keeps its bark, glow and price through cutting, the densifier, saving and loading.
- Switch: Esc > Extras > Rare trees and the Woodbook.

## v0.13.0 — Timber! (2026-12-05)

- Chopping feels heavier. Each axe hit kicks the camera a little and shakes a few leaves out of the crown.
- About 60% of the way through a standing trunk, the tree groans and leans a few degrees away from you.
- The last blow cracks, the game holds still for a split second, and a big **Timber!** pops up on screen.
- Trees now start to fall slowly and gather speed, then land with a deep crash, dust along the trunk, a shower of leaves and a screen shake that's stronger the closer you are.
- Fixed (with the effects on): the "Picked up a seed" message was hidden by "Timber!" straight away. Now both show.
- All of this is one switch: Esc > Extras > Timber! effects. Off brings back the old fall.

## v0.12.0 — valley map and the Extras switches (2026-12-05)

- New file `INVENTED.md`: a list of every idea I added on my own (not just what you asked for), with the version, the files it touched, and how to switch it off or undo it.
- New **Extras** tab in the pause menu (Esc): an On/Off switch for each of my additions from now on. Switches are remembered on your computer.
- **Valley map (M):** a hand-drawn parchment map of Hollowmere Valley, painted from the real terrain with hill shading and contour lines. It shows you as an arrow turned the way you look, every tree coloured by wood (stumps too), your vehicles, the roads, your plot and the Exchange. The ridge gate, the lookout and the bog gate show as "?" until you've been near them, and you get a "Found ..." note when you do. Esc or M closes it.
- Fixed: opening the pause menu or the shop while holding W in a truck left the pedal held down, so the truck drove off on its own. Menus now let go of the pedals.
- The Controls list in the pause menu scrolls, so the longer list fits.

## v0.11.0 — real engines: Clementine, a flatbed and a mud tractor (2026-12-05)

- Clementine, an old orange pickup, is broken down on the lane beside your plot with a flat tyre and a steaming radiator. Fix her up at Fennick's for 250 coins and she's yours from the very start of the game.
- Engine vehicles drive like cars instead of being pushed: W and S for gas and reverse, A and D to steer, Space for the brake (a quick handbrake slide at speed), click for the horn, E to hop in and out. She cranks a few times before the engine catches.
- Each one has a three-gear (or two-gear) automatic gearbox with a clunk on each shift, sprung suspension on every wheel, body roll in corners, headlights and tail lights that come on at dusk, exhaust puffs and an engine hum that rises with the revs.
- A dashboard replaces the toolbelt while you drive: a speedometer needle, km/h, the gear and a rev bar.
- Two more vehicles from Rank 2, on Fennick's Hauling tab:
  - Mud tractor, 2600: slow (about 30 km/h) but it never sinks in bog mud, and it tows the log trailer.
  - Bramble flatbed truck, 4800: big stake bed for about 10 logs, the fastest thing in the valley (about 60 km/h), and bouncy, so strap the load.
- The log trailer now hitches behind any of them (ox wagon, Clementine, the tractor or the flatbed). Press F beside it.
- Straps (G) and tipping onto the sell conveyor (T) work on the truck beds like on the carts.
- If a truck ends up on its roof, it rolls itself back onto its wheels after a couple of seconds.
- Saves keep every vehicle, where it is, and which one the trailer is hitched to. Older saves load fine.

## v0.10.0 — numbered toolbelt and painted icons (2026-12-05)

- The hotbar is now a toolbelt with six numbered slots. Press **1** axe, **2** bucksaw, **3** pike pole, **4** strap tool, **5** seeds, **6** hooded lantern. The tool shows in your hand, in first and third person.
- Left click uses whatever is in your hand: the axe chops, the bucksaw saws logs on the ground (2.2 times the axe's speed, but it can't fell standing trees), the pike hooks a log from twice as far away, the strap tool straps the nearest load, seeds plant where you aim (press 5 again to change the seed), and the lantern, held up, lights twice as far at night.
- Tools you don't own yet sit in the hotbar as a faded picture with a padlock, so you can see what to save for.
- Every shop item, tool and seed has a real painted picture instead of a coloured block: axes for each tier, the bucksaw, pike, strap, seed pouch, all four seeds, lantern, cap, flannel, charm, hickory handle, mill, workbench, each densifier tier (with gold stars per tier), windbreak, conveyor, plank mat, ox wagon, trailer and a coin. They are drawn by code (`UI/IconArt.cs`), so there are still no image files to import.
- Changed: the bucksaw and the pike pole now work when they are in your hand, not passively. Holding click to grab still works with any tool, and Q, Z and G still work as before.

## v0.9.0 — cozy woodshop UI (2026-12-05)

- New look for every screen: wooden frames, parchment panels, rounded amber buttons that press down, and two friendly fonts (Fredoka for titles, Nunito for text, both free under the SIL Open Font License).
- Title menu: a big "Timberfall" title with Play, Settings, Controls and Credits tabs. Settings use sliders.
- Pause menu: a "Paused" card with Settings and Controls tabs, plus Back to work, Save, Main menu and Quit.
- Fennick & Bram's shop is now a catalog: Tools, Machines, Hauling and Style tabs, a grid of item cards with icons, prices and status chips, and a detail pane with a big Buy button.
- HUD: coin pill, rank card with a progress bar, a clock pill, the current order pinned as a paper note, a toast that rises and fades, a hotbar with icon slots, and key-cap hints instead of plain text.

## v0.8.1 — sign fix, brighter nights (2026-12-05)

- Fixed: sign text showed through the player, walls and trees, and the two faces of each sign overlapped into mirrored nonsense (like "TIMBER EXCHANGE" printed over its own reflection). Sign text now uses a proper depth-tested material (`Resources/TimberfallText3D.shader`), so you only see the face pointing at you, and things in front hide it.
- Nights are a soft moonlit blue instead of near-black, and a little shorter (about 9:30 PM to 4:30 AM). The sun never drops below a dim moonlight level.

## v0.8.0 — co-op groundwork (2026-12-05)

- Every wood piece, machine, vehicle, windbreak, plank mat and conveyor section now has a stable id (`NetId`) that is kept in the save. These are what networked objects will hang on.
- A command layer: selling, buying, strapping and workbench recipe changes now go through `GameState.Do(Cmd)`. In single player nothing changes. Later, a network layer can send these commands to the host so co-op players share one set of coins and rep.
- `docs/COOP-PLAN.md`: the step-by-step plan for online co-op with Netcode for GameObjects and Relay (Unity 6 Multiplayer Services). It covers which packages, the connect code, who owns what (held logs, driven wagons, machines, wind) and which scripts change.
- No gameplay changes in this version. Everything should play the same as v0.7.0.

## v0.7.0 — Mirelight Bog, day and night (2026-12-05)

- Mirelight Bog: a low, lumpy marsh south of the valley behind its own gate, reached by a raised causeway road from the main road (signpost "MIRELIGHT BOG"). It has ponds, glowing lantern posts and a thick stand of glowcap willow.
- The bog gate opens for Lantern-bearers (Rank 2) who own a **Hooded lantern** (350 at Fennick's).
- Glowcap willow: a new wood worth 4.5 times applewood (windbirch is 2.5). Short leaning trunks with glowing teal curtains, and the cut face glows too. It needs a steel axe; anything softer barely scratches it.
- Mud: carts and wagons in the bog crawl and sink to a slow drag, and you walk slower. **Plank road mats** (80 each, Rank 2) fix it: lay them on the mud and anything near them moves normally.
- Day and night: the sun now crosses the sky. A full day is 12 minutes of play, with an orange dusk and a deep blue night. The clock shows the day number. The hooded lantern lights up around you after dark.
- New story order: the Lantern Festival wants glowcap willow. It's the last order before Auntie Plume's rocking chair.
- Market rushes can now pick glowcap willow once you're Rank 2. Plank mats and the lantern are saved.

## v0.6.0 — sound and menus (2026-12-05)

- Ambient sound: birdsong in the meadow and a wind loop that gets louder on the ridge and swells with each gust. Both fade as you move between areas. Everything is still generated in code, with no audio files.
- New sounds: footsteps (quicker when running), a whoosh when a gust hits, and a thud when you land from a big jump.
- New title menu: a TIMBERFALL banner with blocky trees, and Play, Controls and Credits tabs. Settings and a Quit button are right on the Play tab.
- The pause menu now has Main menu (saves, then goes back to the title) and Quit (saves, then quits), next to Back to work and Save now.

## v0.5.0 — more store items, log trailer, outfits (2026-12-05)

- Fennick's shop now has 10 more items. Starting tools:
  - Seed pouch, 25: holds 20 seeds. Without it your pockets hold 3.
  - Patched work cap, 50: flops when you run.
  - Bucksaw, 60: logs on the ground cut twice as fast.
  - Pike pole, 120: grab from twice as far away.
- From Rank 1:
  - Conveyor section, 45: a 4 m roller conveyor for your plot that drops wood into machine hoppers. Buy as many as you like.
  - Bandana and flannel, 400: blue flannel shirt and a flapping red bandana.
  - Seedcatcher charm, 600: +1 seed per tree.
  - Hickory handle, 800: swings 25% faster.
  - Log trailer, 1400: needs the ox wagon.
- Log trailer: it hitches behind the ox wagon and follows (and snakes) on turns. F beside it unhitches it. Back the wagon up to it and press F to hitch again, or pull it by hand. It can be strapped and tipped like the other vehicles, and gusts push it too.
- The save keeps the trailer (hitched or not), conveyor sections and everything you bought.
- The help card is taller to fit the new controls.

## v0.4.0 — Whistlecliff Ridge, wind, road events (2026-12-05)

- Whistlecliff Ridge is a real place now: past the gate the road winds about 6 m up onto an open plateau full of windbirch, with the Whistlecliff lookout (hut and windsock) at the top.
- Gusts on the ridge every 30 to 55 seconds. A warning comes first ("Wind's picking up from the north"), then a few seconds of wind that rolls loose logs, shoves carts and rocks unstrapped loads. Windbirch trees sway. The windsock shows the wind direction.
- Windbreak panels (120 at Fennick's, Rank 1, buy as many as you like): stand them anywhere off the road. Anything within 7 m ignores gusts.
- Zip-line from the lookout down to the ridge road. Press E at the tower.
- Second road: a dirt lane from the main road straight down to your plot gate.
- Road events every 3 to 5 minutes: a tree comes down across the road (free wood to chop and sell), or Marrow calls a market rush (+30% for one wood type for 3 minutes, shown at the top of the screen).
- New story order between the birch planks and the rocking chair: Marrow wants dense windbirch for the lookout.
- HUD banner for wind and market rushes. Windbreaks are saved.
- Fix found while checking the terrain: the old valley wall made the far ridge a 15 m cliff beside the road. The ridge is now a plateau.

## v0.3.0 — workbench, commissions, seeds (2026-12-05)

- Joiner's workbench (200 at Fennick's): place it on your plot and drop planks on top. It crafts a crate (2 planks), signpost (2), stool (3), rocking chair (5) or table (6), each worth 1.6 to 2.2 times the planks. Press E beside it to change the recipe. One wood type per piece; dense planks make dense goods.
- Commission board beside Fennick's shop with three rotating jobs, like "Stool in dense pine". Sell a matching good for bonus coins and reputation. They also show on the HUD.
- Fourth story order: Auntie Plume finally gets her rocking chair.
- Seeds: felling a tree gives you a seed of that wood. Q plants it where you aim, Z picks which seed. Replanting a wild stump earns +3 rep (+2 elsewhere in the wild); planting inside your plot grows a private grove.
- Saplings grow slower, and wild stumps take 90 seconds to come back on their own.
- The save file now keeps seeds, commissions, the workbench and its planks, crafted goods and planted trees. Older saves still load.
- Choices made overnight: goods can't be densified or milled (densify the planks first), and the bench only takes one wood type at a time so values stay simple.

## v0.2.0 — saving, settings, pause menu (2026-12-05)

- Save and load: coins, reputation, orders, tools, machines, carts and wagon, your position, and every loose piece of wood (logs too, not just planks). Felled trees come back as saplings.
- Autosaves every minute and when you quit. The start card offers Continue or New game.
- Pause menu (H or Esc): mouse sensitivity, field of view, volume, invert Y, and Save now. Settings are remembered.

## v0.1.0 — first playable demo (2026-12-05)

- Mossbottom Meadow built from code: rolling ground, dirt road, your fenced plot, the Whistlecliff Ridge gate.
- Trees with square trunks and flat tilted leaf slabs: applewood, pine, and windbirch past the gate (worth 2.5 times as much).
- Aimed chopping: hit the same height to cut deeper, a new height starts a new cut. Cut-off wood stays whole with its branches; felled trees fall away from you and regrow from a sapling.
- Third-person camera with mouse-wheel zoom down to first person, jump, crouch.
- Click-and-hold grabbing with a springy, swingy hold; crouching steadies it.
- Handcart (pull with F) with a starter load, ox wagon to buy and drive (E). Loads slide and spill unless strapped (G).
- Timber Exchange: roller conveyor (steel frame, silver rollers) into Marrow's Tally Mill, which pays out and drops coins in its tray. Press T beside it to tip a whole load.
- Plot machines: Densifier Mk I to Mk V (+15% to +100% value, upgrades trade in the old press for 60%), Rattlebox Mill (planks worth 2.5 times as much).
- Fennick & Bram's shop, three starter orders, ranks that open the ridge gate.
