# What I invented

You asked me to add ideas of my own and to make sure you can go back on any of them. This page lists every one: what it is, which version added it, which files it touched, and how to undo it. Things you asked for directly (the numbered hotbar, the painted icons, a real car with an engine) aren't listed, only the parts I decided on myself.

## How to undo something

- **Switch it off in the game.** Most of these have an on/off switch: press **Esc**, then open the **Extras** tab. The switch is remembered on your computer, and you can turn it back on any time.
- **Take it out of the code.** Every version is one commit on GitHub whose message starts with its number (for example `v0.12.0: ...`). `git revert <commit>` removes that whole version. If you'd rather remove only one part of a version, tell me which and I'll do it.
- **Change it.** Tell me what you'd like different ("make the map smaller", "the tractor should be cheaper") and I'll change it in the next version.

## The list

| Version | What | Switch in Extras | Commit |
| --- | --- | --- | --- |
| v0.10.0 | Bucksaw and pike work only while they're in your hand | none, ask me | `c1121b2` |
| v0.11.0 | Clementine's story: she starts broken down by your plot | none, ask me | `9ef63ae` |
| v0.11.0 | The Bramble flatbed truck (4800, Rank 2) | none, ask me | `9ef63ae` |
| v0.11.0 | The mud tractor (2600, Rank 2) | none, ask me | `9ef63ae` |
| v0.11.0 | Handbrake slide, truck dashboard, self-righting trucks | none, ask me | `9ef63ae` |
| v0.12.0 | Extras tab with on/off switches | (it's the switches) | `a716876` |
| v0.12.0 | Valley map on M, places you find | Valley map | `a716876` |
| v0.13.0 | Timber! effects: creak, lean, crash, dust, leaves, shake | Timber! effects | `ba9d3c0` |
| v0.14.0 | Five rare "oddity" trees and the Woodbook (J) | Rare trees and the Woodbook | `6ddfbef` |
| v0.15.0 | Biscuit the dog | Biscuit the dog | `c41b3c8` |
| v0.16.0 | Delivery jobs, Plume's cottage, Bram's woodshed, Wick's lamp shed, two new neighbours | Delivery jobs | `e2c44a5` |
| v0.16.2 | Growth rings on every cut end, dense wood a shade deeper per densifier tier | none, ask me | `3c5d1ea` |
| v0.17.0 | Three new ranks (Woodwright, Cinder-walker, Master Woodcutter) and the "Next:" line on the rank card | none, ask me | `35fde4f` |
| v0.17.0 | The Ridgeforged axe (12,000, Woodwright) | none, ask me | `35fde4f` |
| v0.17.0 | 1 rep for every 200 coins of wood sold | none, ask me | `35fde4f` |
| v0.17.0 | Test shortcuts switch (the P coin key is now off unless switched on) | Test shortcuts | `35fde4f` |
| v0.18.0 | Cinder Pass at Rank 3, the Cinder basin and Cinder Camp | none, ask me | `c1b848f` |
| v0.18.0 | Hot scree, the 33-column Cinder Stair, ledge flags and the rope post | none, ask me | `c1b848f` |
| v0.18.0 | Lava flows and the crater lake (Ashby hauls you out, logs burn up) | none, ask me | `c1b848f` |
| v0.18.0 | Emberwood (8 times plain wood, no seeds, Ridgeforged axe or better) | none, ask me | `c1b848f` |
| v0.18.0 | Ashby the badger, the emberglass shards and the Emberglass axe (30,000, Rank 4) | none, ask me | `c1b848f` |
| v0.18.0 | Ashby's forge order (order 7) and the emberwood delivery job | none, ask me | `c1b848f` |
| v0.18.0 | Shift+P test shortcut (+100 rep) | Test shortcuts | `c1b848f` |
| v0.19.0 | Starfall Hollow: a secret crater glade on the north hill, behind vines | none, ask me | `f753e19` |
| v0.19.0 | The starbloom tree (10 times plain wood, one only, no seeds) | none, ask me | `f753e19` |
| v0.19.0 | The Five Lanterns shrine, its rewards and Starfall's blessing | none, ask me | `f753e19` |
| v0.19.0 | The clues: Biscuit's scent, fireflies, the chime, the Woodbook rumour | none, ask me | `f753e19` |
| v0.20.0 | The goals ledger (L): 13 goals with bronze, silver and gold steps, and their rewards | Goals ledger | `111cb53` |
| v0.20.0 | The goal card under the rank card (the step you're closest to, or the one you pin) | Goals ledger | `111cb53` |
| v0.21.0 | The north: the Northway, Puffcap Woods (Rank 1) and Frostpine Heights (Rank 3) | none, ask me | v0.21.0 |
| v0.21.0 | Puffwood and frostpine, bounce caps, the Ice Run, the frozen lake, the Frostpine lodge | none, ask me | v0.21.0 |
| v0.21.0 | Prize wood: Windswept, Moonlit, Boinged and Ice-cured, each +50% | none, ask me | v0.21.0 |
| v0.21.0 | Apples and apple pep | none, ask me | v0.21.0 |
| v0.21.0 | Arrival cards for each area | none, ask me | v0.21.0 |
| v0.21.0 | The first-day guide | First-day guide | v0.21.0 |
| v0.21.0 | Sale pops, and a harder-hitting flint hatchet and iron axe | none, ask me | v0.21.0 |

## Details

### v0.10.0: tools work from your hand

Before, owning the bucksaw made all your chopping faster and owning the pike made your reach longer, all the time. With the numbered toolbelt I made them proper tools instead: the bucksaw saws logs on the ground (2.2 times the axe) but can't fell a standing tree, and the pike hooks logs from twice as far, both only while they're in your hand.

- Files: `Scripts/Player/Player.cs` (`Hit`, `Reach`, `Mouse`).
- To undo: ask me to make the bucksaw and pike passive again. Reverting the whole commit would also remove the hotbar and icons you asked for.

### v0.11.0: Clementine, the flatbed and the tractor

You asked for a real car with an engine, maybe the first one or one you buy. I made it a story: Clementine, an old orange pickup, is broken down on the lane beside your plot with a flat tyre and steam coming out. Bram (of Fennick & Bram) fixes her for 250, so you can have her early. I also added two bigger engine vehicles for later, and a few driving extras.

- Clementine (pickup): about 4 logs, up to about 56 km/h, three gears.
- Bramble flatbed truck, 4800 at Rank 2: about 10 logs, about 60 km/h, bouncy.
- Mud tractor, 2600 at Rank 2: about 30 km/h, never sinks in bog mud, tows the log trailer.
- Extras: Space at speed does a handbrake slide; a dashboard (speed, gear, revs) replaces the toolbelt while driving; a truck that lands on its roof rolls back onto its wheels after a couple of seconds.
- Files: `Scripts/Vehicles/Engine.cs` (new), `Scripts/Vehicles/Vehicle.cs`, `Scripts/World/WorldBuilder.cs` (Clementine's spot), `Scripts/Core/GameState.cs` (shop items), `Scripts/Core/SaveSystem.cs`, `Scripts/Player/Player.cs`, `Scripts/UI/Hud.cs` (dashboard), `Scripts/Core/Sfx.cs` (engine, crank, horn).
- To undo: ask me. For example "Clementine should work from the start" or "remove the flatbed". Reverting the commit removes every engine vehicle.

### v0.12.0: Extras switches

A new **Extras** tab in the pause menu lists everything from v0.12.0 on, each with an On/Off button.

- Files: `Scripts/Core/Features.cs` (new: the list of switches), `Scripts/UI/Hud.cs` (the tab).

### v0.12.0: Valley map

Press **M** for a hand-drawn map of Hollowmere Valley, drawn from the real terrain with contour lines and hill shading. It shows you (an arrow turned the way you're looking), every tree coloured by wood type, stumps, your vehicles, and the places you know. Places off the beaten track (the ridge gate, the lookout, the bog gate) show as "?" until you've been near them, and a toast tells you when you find one. Driving stops while the map is open.

- Switch: Extras > Valley map.
- Files: `Scripts/UI/MapView.cs` (new), `Scripts/UI/Hud.cs`, `Scripts/UI/IconArt.cs` (arrow, cabin, shop, flag and handcart pictures), `Scripts/Core/Sfx.cs` (paper sound).

### v0.13.0: Timber! effects

Chopping is what you do most, so I made it feel better:

- Every axe hit gives the camera a small kick, and shakes a few leaves loose from the crown.
- When a standing trunk is about 60% cut through, it groans (a new creak sound) and leans a few degrees away from you, so you know it's about to go.
- The last blow snaps with a crack, the game freezes for a split second (a "hit-stop"), and a big bouncy **Timber!** pops up in the middle of the screen. Before, "Timber!" was a toast that also hid the "Picked up a seed" message.
- The tree starts to fall slowly and builds up speed instead of being flung, then lands with a deep crash, a line of dust along the trunk, a burst of leaves, and a screen shake that's stronger the closer you stand.

- Switch: Extras > Timber! effects. Off brings back the old fall exactly.
- Files: `Scripts/Wood/Faller.cs` (new: the fall and the landing), `Scripts/Wood/WoodSegment.cs` (creak and the cut-through), `Scripts/Wood/TreeRoot.cs` (lean), `Scripts/Player/Player.cs` (screen shake, hit-stop, leaves on each hit), `Scripts/Core/FX.cs` (falling leaves and dust), `Scripts/Core/Sfx.cs` (creak, crack and crash sounds), `Scripts/Core/GameState.cs` and `Scripts/UI/Hud.cs` (the big shout).

### v0.14.0: Rare trees and the Woodbook

I wanted a reason to explore every corner and a little surprise now and then, so a few wild trees are now oddities. Each looks different and sells for a lot more:

| Oddity | Where | Worth |
| --- | --- | --- |
| Ghost birch: frost-white bark, silver leaves, faint glow | past the ridge gate | 3 times a windbirch |
| Goldleaf apple: gold leaves that sparkle | the meadow | 6 times applewood |
| Twistwood pine: a corkscrew trunk | the meadow | 4 times pine |
| Hollow apple: a squirrel peeks out of a hole | the meadow | felling it spills a stash of 120 coins and 3 seeds |
| Lantern willow: fireflies, extra-bright curtains | Mirelight Bog | twice a glowcap willow |

- Walk within about 11 m of one and it's logged: a big shout with its name, +10 rep, and it appears in the **Woodbook** (press **J**) and on the map. Finding all five gives +50 rep.
- The Woodbook also keeps, for each of the four woods, how many pieces you've sold and your best price.
- The same trees are odd every time you start (they're picked by a hash of their position, so the forest itself doesn't change). Felled ones grow back as ordinary saplings, and any wild tree that regrows has a small chance of coming back odd.
- Oddity wood keeps its look and value when cut, densified, saved and loaded.
- Switch: Extras > Rare trees and the Woodbook (takes effect the next time you start the game).
- Files: `Scripts/Wood/Oddities.cs` and `Scripts/Wood/OddityMarker.cs` (new), `Scripts/UI/WoodbookView.cs` (new), `Scripts/Wood/TreeRoot.cs`, `Scripts/Wood/WoodSegment.cs`, `Scripts/Wood/WoodPiece.cs` (value), `Scripts/Core/SaveSystem.cs` (oddity wood and Woodbook stats are saved), `Scripts/Core/GameState.cs`, `Scripts/World/WorldBuilder.cs`, `Scripts/UI/Hud.cs`, `Scripts/UI/MapView.cs`, `Scripts/UI/IconArt.cs` (tree and oddity pictures).

### v0.15.0: Biscuit the dog

A cozy game needs a dog. Biscuit is a scruffy ginger dog with floppy ears and a blue collar, asleep on a striped blanket just outside your plot gate.

- Look at Biscuit and press **E** to say hello. From then on Biscuit follows you: trots a step behind, sits when you stop, and flops down for a nap if you stand still for a while. E again for a pat.
- Biscuit hops into the back of Clementine, the flatbed or the tractor when you drive, ears flapping in the wind, and hops out when you do.
- If you zip down from the lookout or drive off on the wagon, Biscuit catches up.
- Biscuit barks when a tree crashes down nearby.
- Every so often, if there's a rare tree you haven't found within about 50 m, Biscuit catches the scent, runs over to it and barks until you come and see.
- Switch: Extras > Biscuit the dog (hides Biscuit and the blanket).
- Files: `Scripts/World/Dog.cs` (new), `Scripts/World/WorldBuilder.cs`, `Scripts/Player/Player.cs` (E to say hello or pet), `Scripts/Wood/Faller.cs` (bark), `Scripts/Core/Sfx.cs` (woof).

### v0.16.0: Delivery jobs

Now that you have trucks, I wanted places to drive to. Neighbours ask for wood brought to their door:

| Who | Where | Wants | Pays |
| --- | --- | --- | --- |
| Auntie Plume | her new cottage on the north meadow | 5 logs of any wood, or 4 applewood logs | 260 or 220, +10 to 12 rep |
| Bram | his new woodshed behind the shop | 4 pine logs, or 6 planks (once you own the mill) | 280 or 520, +10 to 15 rep |
| Tamsin (new) | Whistlecliff Lookout, Rank 1 | 5 windbirch logs, or 4 dense logs (once you own a densifier) | 480 or 520, +20 to 25 rep |
| Old Wick (new) | a lamp shed deep in Mirelight Bog, Rank 2 | 3 glowcap willow logs | 950, +30 rep |

- One job at a time. It shows on a note under the commissions (with the distance), on the map, and as a glowing ring with a tall beacon at the drop-off.
- Anything that matches inside the ring counts, on the ground or still in your truck bed, so you can simply drive in and park. Small offcuts and rare oddity wood never count.
- A new job comes along about half a minute after you finish one. The current job is saved.
- I added three small buildings for this (Plume's cottage, Bram's woodshed, Wick's lamp shed) and cleared the trees right where they stand.
- Switch: Extras > Delivery jobs (the buildings stay).
- Files: `Scripts/World/Deliveries.cs` (new), `Scripts/World/WorldBuilder.cs`, `Scripts/Vehicles/Vehicle.cs` (straps let go of delivered wood), `Scripts/Core/SaveSystem.cs`, `Scripts/UI/Hud.cs` (the note), `Scripts/UI/MapView.cs` (the pin).

### v0.16.2: Growth rings and densifier shades

You asked for wood that comes out of the densifier to lose its bark and show the colour of its tree. That part is yours. Two touches on top are mine:

- **Growth rings.** Every cut end (on any log, dense or not) shows rings round a dark centre and a couple of drying cracks, painted in code. Undo: ask me and cut ends go back to one flat colour.
- **Shades per tier.** Each densifier tier makes the bare wood a little deeper and glossier (Mk I honey pine, Mk V amber pine), so you can see how far a log has been squeezed. Undo: ask me and every tier gives the same shade.
- Files: `Scripts/Wood/WoodTex.cs` (new: the grain and ring pictures), `Scripts/Wood/Woods.cs` (the bare-wood colours), `Scripts/Wood/WoodSegment.cs`, `Scripts/Wood/Oddities.cs`.

### v0.17.0: Slow and earned

You asked for upgrades that take time to earn. The new prices, the slower chopping and the slower saplings are that. These parts were my own choices about how to do it:

- **Three more ranks.** Woodwright (1,000 rep), Cinder-walker (1,800) and Master Woodcutter (3,000) give the long game something to aim for, and the Mk IV and Mk V densifiers can finally be reached. The rank card shows what the next rank opens. Undo: ask me (for example "only three ranks again").
- **The Ridgeforged axe.** A fourth axe between steel and the end of the game, for Woodwrights, so there's an axe goal after steel. Undo: ask me.
- **Rep from sales.** One rep per 200 coins of wood sold, so rank creeps up while you simply work, not only from orders and jobs. Undo: ask me.
- **Test shortcuts.** The P key (+1,000 coins) is kept but switched off. Turn it on in Extras when you want to test something quickly.
- Old saves keep their rank (rep is scaled by 1.5 when an older save loads).
- Files: `Scripts/Core/GameState.cs` (ranks, prices, axes, orders, sales rep), `Scripts/Machines/Machine.cs` (densifier prices and ranks), `Scripts/Wood/WoodSegment.cs` (chop depth), `Scripts/Wood/TreeRoot.cs` (sapling growth), `Scripts/Wood/Crafting.cs` (commission pay), `Scripts/World/Deliveries.cs` (delivery pay), `Scripts/Player/Player.cs` (replant rep, axe model, P key), `Scripts/UI/Hud.cs` (rank card), `Scripts/UI/IconArt.cs` (two new axe pictures), `Scripts/Core/Features.cs`, `Scripts/Core/SaveSystem.cs`.

### v0.18.0: Cinderpeak

You asked for more places on the map, like a volcano you parkour up to cut trees and then take them down. That's the volcano and the climb. How it plays is my own design, and so is everything around it:

- **Cinder Pass and the Cinder basin.** The east end of the main road used to stop at a rockslide. Now it runs through a pass in the valley wall (a gate that opens at Rank 3, Woodwright) into a new plain of ash, 160 by 240 m, with the volcano in the middle and Cinder Camp where the road ends. The valley you know didn't move: the basin is built after everything else, with its own random numbers.
- **Hot scree and the Cinder Stair.** The volcano's upper slope is too steep and loose to climb: you slide down it and can't jump while sliding. So the parkour is a set path: 33 basalt columns spiralling up round the cone, with three ledges, three columns standing across a lava flow, and the rim. Every jump was checked in code to be within reach (at most 0.8 m up and about 2.5 m across).
- **Flags and ropes.** Touching a ledge flag drops a rope to the bottom of the stair, and E at the rope post takes you up to the highest one. I added this so a fall near the top doesn't send you all the way back, which felt more frustrating than hard.
- **Lava.** Three flows, three pools and a crater lake. Falling in sends you to the camp fire (no penalty beyond the walk). Logs that roll in burn up, so where you fell a tree matters.
- **Emberwood.** The reason to climb: the most valuable wood (8 times plain wood), only on the volcano (10 trees), only with the Ridgeforged axe or better, no seeds, slow to regrow. Its logs fall off the ledges and tumble down to the foot of the cone, which is the "take them down" part.
- **Ashby, the shards and the Emberglass axe.** A badger smith at the camp gives tips. Three emberglass shards hidden on the climb (the rim, a pillar off Ledge 3, a pillar in a lava flow) plus Rank 4 unlock a fifth axe, the Emberglass axe (30,000), so there's a long-term goal after the Ridgeforged axe.
- **Order 7 and a delivery job** for emberwood, so there's a reason to keep going back.
- **Shift+P** (only with Extras > Test shortcuts on) gives 100 rep, so you can try the volcano without hours of play first.
- Undo: ask me (for example "open the pass from the start", "no hot scree", "make emberwood worth less"). Reverting the commit removes the whole area.
- Files: `Scripts/World/Volcano.cs` (new: the layout, building it, lava, flags, ropes, shards, Ashby), `Scripts/World/Terra.cs` (the basin's ground and the cone's shape), `Scripts/World/WorldBuilder.cs`, `Scripts/Player/Player.cs` (scree, lava, the pass, the rope post), `Scripts/Wood/Woods.cs`, `Scripts/Wood/WoodTex.cs` (ember bark), `Scripts/Wood/TreeRoot.cs` (emberwood trees), `Scripts/Wood/WoodPiece.cs` (burning), `Scripts/Wood/WoodSegment.cs`, `Scripts/Wood/Faller.cs`, `Scripts/Wood/Oddities.cs` and `Scripts/UI/WoodbookView.cs` (the Woodbook row), `Scripts/Core/GameState.cs` (axe, order, shards), `Scripts/World/Deliveries.cs`, `Scripts/World/Dog.cs`, `Scripts/World/GateArm.cs`, `Scripts/Vehicles/Vehicle.cs` and `Scripts/Vehicles/Engine.cs` (the pass gate), `Scripts/UI/MapView.cs`, `Scripts/UI/IconArt.cs` (emberwood and shard pictures), `Scripts/UI/Hud.cs` (shard count), `Scripts/Core/FX.cs` (smoke and embers), `Scripts/Core/Sfx.cs` (rumble and sizzle), `Scripts/Core/Features.cs`.

### v0.19.0: Starfall Hollow

You said "maybe a secret place". This is it, and all the details are mine:

- **Where and how it's hidden.** A ring of mossy crags on the north hill above the Timber Exchange, the rim of an old star crater, 9 to 19 m tall so no one can climb in (checked in code all the way round, and the way in was checked to be clear). The way in is a 1.6 m crack behind a vine curtain you can walk through, too narrow for any vehicle, so whatever you take in or out, you carry.
- **Clues instead of signs.** The crag is visible from the meadow, Biscuit sniffs at the vines when you're near, fireflies and tiny glowing flowers by the curtain, a soft chime, an odd flat ring on the map, and a rumour in the Woodbook. Secret places feel best when you find them yourself, so nothing in the game names it until you've been inside.
- **The starbloom.** One tree, worth 10 times plain wood. It can't be cut until the shrine is complete, then it grows back (about 12 minutes) but never drops seeds, so it stays special.
- **The Five Lanterns.** A long-term collection goal that ties every area together: one log each of applewood, pine, windbirch (Whistlecliff), glowcap willow (Mirelight Bog) and emberwood (Cinderpeak). Rewards: 40 rep for finding the hollow, 20 per lantern, 150 for all five, the starbloom, and Starfall's blessing (saplings you plant grow twice as fast).
- Undo: ask me (for example "make the starbloom cuttable straight away", "put a sign on the hollow", "no blessing"). Reverting the commit removes the hollow.
- Files: `Scripts/World/Hollow.cs` (new: the crags, crack, vines, glade, shrine, fireflies, offerings), `Scripts/World/Terra.cs` (the hollow's floor), `Scripts/World/WorldBuilder.cs`, `Scripts/Wood/Woods.cs`, `Scripts/Wood/WoodTex.cs` (starbloom bark), `Scripts/Wood/TreeRoot.cs` (the tree, its blossoms, growth and the blessing), `Scripts/Wood/WoodSegment.cs`, `Scripts/Wood/Oddities.cs`, `Scripts/Player/Player.cs` (glassy bark, no planting there, E at the shrine), `Scripts/World/Dog.cs` (the scent), `Scripts/UI/MapView.cs` (a secret place), `Scripts/UI/WoodbookView.cs` (the rumour row), `Scripts/UI/IconArt.cs` (starbloom picture), `Scripts/Core/FX.cs` (sparkles), `Scripts/Core/Sfx.cs` (the chime).

### v0.20.0: the goals ledger

You asked me to make the game longer and more interesting, and to make every upgrade take time. When I looked into what keeps people playing tycoon and crafting games, the same answer kept coming up: a long goal you can see, with small wins along the way. The ledger is that, and all of it is my own design:

- **13 goals in three steps each.** Felling, earning, big loads, every kind of wood, a prize piece, planting, dense wood, commissions, deliveries, the map, rare trees, Cinderpeak, and a secret page. Bronze comes early, silver in the middle of the game, and gold takes many hours (250 trees, 150,000 coins, 18 pieces in one load).
- **Small rewards.** About 340 rep and 44,000 coins across all 39 steps, mostly from the gold steps, so the climb to Master Woodcutter (3,000 rep) still has to be earned with orders, deliveries and commissions. Filling every page adds 10,000 coins and 100 rep.
- **A goal on the HUD.** Something to aim for at a glance without opening anything. It stays on one goal until that step is done instead of jumping to whatever is closest after every sale. You can pin any goal you like.
- **A blank page.** The last card is a "?" with Marrow's rumour until you find the secret hollow, a nudge to go looking without giving it away.
- **Old saves** get credit for what the game already knew (Woodbook, map, flags). New counts start at zero.
- Undo: Esc > Extras > Goals ledger switches off the ledger, the HUD card and the payouts. Ask me to change any goal, number or reward.
- Files: `Scripts/Core/Ledger.cs` (new: the goals, what they count, the payouts, the HUD's pick), `Scripts/UI/LedgerView.cs` (new: the ledger page), `Scripts/UI/Hud.cs` (L key, the goal card), `Scripts/Core/GameState.cs` (lifetime counts, counting sales), `Scripts/Core/SaveSystem.cs` (saving the counts and the pin), `Scripts/Wood/TreeRoot.cs` (trees felled), `Scripts/Player/Player.cs` (seeds planted), `Scripts/World/Deliveries.cs` (jobs finished), `Scripts/Core/Features.cs` (the switch).

### v0.21.0: the north, and a trick for every forest

You asked for a bigger map, more interesting tree areas and a better overall feel. The concept page ("Timberfall biome revamp") explains the thinking. What I decided on myself:

- **Where the new land goes.** North of the valley, up a new road (the Northway), so nothing in the valley had to move. Puffcap Woods opens at Rank 1 so the early game has a second place to go besides the ridge; Frostpine Heights opens at Rank 3 next to Cinder Pass, as the easier of the two.
- **The two new woods.** Puffwood (2 times plain wood) is soft and light, so it's fun to throw around. Frostpine (6 times) sits between glowcap willow and emberwood and needs the steel axe. Neither drops seeds: like emberwood, each grows only in its own area.
- **Prize wood.** One trick per forest, always +50%, so the rule is easy to remember. Apples are the meadow's toy rather than a prize, because the meadow is where you warm up.
- **The first-day guide, arrival cards and sale pops**, so a new player knows what to do and every sale feels like a reward.
- **A quicker start**: the flint hatchet 1.35 times as strong as before and the iron axe 1.7 (was 1.6). Prices and ranks are unchanged.
- Files: `Scripts/World/North.cs` (new), `Scripts/World/Terra.cs`, `Scripts/Core/Areas.cs` (new), `Scripts/Core/Guide.cs` (new), `Scripts/Wood/Apple.cs` (new), `Scripts/Wood/Woods.cs`, `WoodSegment.cs`, `WoodPiece.cs`, `TreeRoot.cs`, `Scripts/UI/Hud.cs`, `MapView.cs`, `WoodbookView.cs`, `IconArt.cs`, `Scripts/Player/Player.cs`, `Scripts/Vehicles/Engine.cs`, `Vehicle.cs`, `Scripts/World/WorldBuilder.cs`, `Deliveries.cs`, `RoadEvents.cs`, `GateArm.cs`, `Scripts/Core/GameState.cs`, `SaveSystem.cs`, `Features.cs`, `FX.cs`, `Sfx.cs`, `Shapes.cs`.
- To undo: switch the guide off in Extras, or ask me to take out any one part (for example "no apples" or "puffwood should be worth more").

