# Co-op plan for Timberfall

This is how to add online co-op (2 to 4 players, one hosts, friends join with a code). v0.8.0 laid the groundwork, so this plan only adds things and doesn't rewrite the game.

## What v0.8.0 already did

- **Stable ids (`Scripts/Net/NetId.cs`).** Every wood piece, machine, vehicle, windbreak, plank mat and conveyor section gets a number when it spawns. The save keeps these numbers. They map one-to-one onto networked objects later.
- **A command layer (`Scripts/Net/Commands.cs`, `GameState.Do`).** Selling, buying, strapping and changing the workbench recipe all go through `GameState.Do(Cmd)`. A `Cmd` is a small serializable struct: type, target id, item id, kind and position. In single player `Do` runs the command at once. In co-op, the network layer sets `Commands.Route`, so clients send the command to the host and only the host runs it (`GameState.Run`). That keeps coins, rep and orders in one place.

## Packages to add (Unity 6)

Install these from the Package Manager's Unity Registry:

1. **Netcode for GameObjects**: `com.unity.netcode.gameobjects`.
2. **Multiplayer Services**: `com.unity.services.multiplayer`. In Unity 6 this replaces the standalone Relay package, which is deprecated. It includes Relay and Authentication.
3. Unity Transport comes with them. Web builds need Transport 2.0.0 or later and `UseWebSockets = true`.

Then link the project to a Unity Cloud project (Edit > Project Settings > Services). Use the versions the Package Manager offers for your editor rather than pinning old ones.

## Connecting through Relay

These are the host and client calls from Unity's "Use Relay with Netcode for GameObjects" guide. Put them in a new `Scripts/Net/CoopSession.cs`:

```csharp
// Host
await UnityServices.InitializeAsync();
if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
var alloc = await RelayService.Instance.CreateAllocationAsync(3);           // 3 friends + host
NetworkManager.Singleton.GetComponent<UnityTransport>().SetRelayServerData(AllocationUtils.ToRelayServerData(alloc, "dtls"));
string joinCode = await RelayService.Instance.GetJoinCodeAsync(alloc.AllocationId);
NetworkManager.Singleton.StartHost();

// Client
var join = await RelayService.Instance.JoinAllocationAsync(joinCode);
NetworkManager.Singleton.GetComponent<UnityTransport>().SetRelayServerData(AllocationUtils.ToRelayServerData(join, "dtls"));
NetworkManager.Singleton.StartClient();
```

Add a "Host co-op" button (it shows the join code) and a "Join" box to the title menu's Play tab in `Hud.StartCard`.

## Who owns what

| Thing | Owner | Why |
| --- | --- | --- |
| Coins, rep, orders, commissions, shop, seeds, owned items | Host only (`GameState.Run`) | One truth for the shared farm. Clients send `Cmd`s. |
| Each player's fox | That player | Movement feels instant. Use a client-authoritative NetworkTransform. |
| A log you are holding | Whoever grabbed it | The host gives ownership on grab (`ChangeOwnership`) and takes it back on drop, so the springy hold has no lag. |
| Loose logs on the ground | Host | The host runs physics. Clients see NetworkTransform plus NetworkRigidbody. |
| Wagon or cart being driven or pulled | The driver or puller | Same idea as held logs: ownership moves to whoever's on it, and back to the host when they get off. |
| Machines, conveyors, the Tally Mill | Host | Hoppers and triggers fire on the host only, and their results replicate. |
| Trees and cuts | Host | `WoodSegment.Hit` becomes a server RPC carrying the hit point and power. The split result spawns as a NetworkObject. |
| Wind, road events, day and night | Host | They're random, so the host rolls them and sends start events. Clients play the effects. |

## Scripts that change

- **`Bootstrap` / `WorldBuilder`:** The world is still built from code on every machine. The random seed is already fixed (`20261205`), so the terrain and trees match. Only dynamic things spawn over the network.
- **`WoodPiece`, `Machine`, `Vehicle`, `Windbreak`, `PlankMat`, conveyor sections:** Add `NetworkObject` and, for the physical ones, `NetworkTransform` and `NetworkRigidbody` when they spawn. Look them up by `NetId` in RPCs.
- **`Player`:** Spawn one per client. Only the local player reads input and drives the camera. Chop, grab and plant become server RPCs.
- **`GameState`:** Set `Commands.Route` while a client, and mirror coins, rep and order progress to clients with `NetworkVariable`s.
- **`SaveSystem`:** Only the host saves. A joining client gets the host's world state, not its own save.
- **`Hud`:** Add the host and join buttons and a small list of players.

## Order to build it in

1. Packages, the `CoopSession` buttons, and two foxes walking around together.
2. Logs: host physics, grab ownership, selling through `Cmd`.
3. Chopping and tree state.
4. Vehicles, then machines.
5. Shared progress UI, and a host-only save.
6. Polish: name tags, a "friend is holding this" outline, and the co-op crosscut saw from the store catalog.
