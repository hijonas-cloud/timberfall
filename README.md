# Timberfall (Unity 6)

A cozy co-op lumber tycoon in Hollowmere valley. This project is the playable demo that grows into the full game.

Since v0.21 the world runs north up the Northway to Puffcap Woods (giant mushrooms and bounce caps) and Frostpine Heights (the Ice Run and a frozen lake), and every forest has a trick that makes its wood worth +50%. See `CHANGELOG.md`.

## Open it

1. Install **Unity Hub** from https://unity.com/download, then in Hub go to **Installs > Install Editor** and pick the latest **Unity 6** version (6000.x LTS). Tick "Microsoft Visual Studio Community" if you don't have a code editor.
2. In Hub, click **Add > Add project from disk** and pick this `TimberfallUnity` folder. If Hub asks which editor version to use, choose your Unity 6 install.
3. The first open takes a few minutes while Unity imports. The `Timberfall Demo` scene is created and opened for you.
4. Press **Play** (or use the menu **Timberfall > Play Demo**). Click "Click to start".

If you ever open a different scene, use **Timberfall > Open Demo Scene** to get back.

The project uses Unity's Built-in renderer, so it opens with no extra packages. It also works inside a **Universal 3D (URP)** project: copy `Assets/Timberfall` into it.

## Controls

| Action | Key |
| --- | --- |
| Look, walk, run | Mouse, W A S D, Shift |
| Zoom first person to third person | Mouse wheel |
| Jump, crouch | Space, C |
| Pick a tool: axe, bucksaw, pike, strap, seeds, lantern | 1 to 6 (press 5 again to change the seed) |
| Use the tool in your hand (chop, saw, hook, strap, plant) | Left click |
| Grab and carry wood | Click and hold (or hold right click), let go to drop |
| Pull the handcart | F |
| Get in or out of a vehicle (ox wagon, Clementine, tractor, flatbed), open the shop | E |
| Drive an engine vehicle: gas and reverse, steer, brake | W and S, A and D, Space |
| Horn while driving | Left click |
| Strap the load | G (needs the strap tool) |
| Tip the load onto the sell conveyor | T |
| Turn a machine while placing | R |
| Change the workbench recipe | E beside the bench |
| Plant a seed, pick seed type | Q, Z |
| Ride the zip-line | E at the lookout tower |
| Valley map | M |
| Woodbook (woods and rare trees you've found) | J |
| Goals ledger (long goals with bronze, silver and gold medals; click one to pin it) | L |
| Say hello to Biscuit, pat Biscuit | Look at Biscuit, E |
| Help / pause (the Extras tab switches my additions on or off) | H or Esc |
| Test shortcuts: +1,000 coins, +100 rep (switch them on first: Esc > Extras > Test shortcuts) | P, Shift+P |
| Climb the rope to the highest Cinder Stair flag you've reached | E at the rope post |
| Read the Five Lanterns shrine (somewhere secret) | E beside it |

## How the code is laid out

Everything is built from code at runtime (`WorldBuilder`), so there are no prefabs to break yet.

| Folder | What's in it |
| --- | --- |
| `Scripts/Core` | `GameState` (coins, rep, orders, shop), `Ledger` (the goals ledger), `Areas` (arrival cards), `Guide` (the first-day checklist), `GameInput` (old and new Input System), `Shapes` (blocky meshes, materials, signs), `FX`, `Sfx` |
| `Scripts/World` | `Terra` (valley shape, road, plot and yard pads, the Cinder basin's ground, the north's ground and the Northway), `North` (Puffcap Woods, bounce caps, Frostpine Heights, the Ice Run, the frozen lake), `Volcano` (Cinderpeak: the stair, lava, camp, shards), `Hollow` (Starfall Hollow: the secret glade and its shrine), `WorldBuilder`, `CommissionBoard`, `Wind`, `Windbreak`, `ZipLine`, `RoadEvents`, `DayNight`, `PlankMat`, `Bootstrap` |
| `Scripts/Wood` | `TreeRoot`, `WoodSegment` (aimed cuts, splitting), `WoodPiece` (loose physics wood, value), `Crafting` (recipes, goods, commissions) |
| `Scripts/Player` | `Player`: camera zoom, jump, crouch, chop, grab, carts, placement |
| `Scripts/Vehicles` | `Vehicle`: handcart, ox wagon and trailer, straps, tipping. `Engine`: Clementine, the flatbed and the tractor (suspension, gears, steering, lights, engine sound) |
| `Scripts/Machines` | `Conveyor`, `TallyMill` (sell machine), `Machine` (Densifier tiers, Rattlebox Mill, workbench) |
| `Scripts/UI` | `Hud`: HUD, shop, pause and Extras tabs. `MapView`: the valley map. `WoodbookView` and `LedgerView`: the Woodbook and the goals ledger. `IconArt` and `Icons`: the painted pictures |
| `Scripts/Net` | `NetId` (stable ids), `Commands` (the command layer co-op will use). See `docs/COOP-PLAN.md` |
| `Editor` | `TimberfallSetup`: creates the demo scene and the Timberfall menu |

See `CHANGELOG.md` for what changed in each version and `TRY-THIS-FIRST.md` for a quick tour.

Ideas I added on my own are listed in `INVENTED.md`, with how to switch each one off or undo it.
