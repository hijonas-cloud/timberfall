using System;
using UnityEngine;

namespace Timberfall
{
    // Everything that changes shared progress (coins, rep, owned items, seeds) goes through GameState.Do.
    // Single player runs it at once. In co-op, a network layer sets Commands.Route so clients send the
    // command to the host instead, and only the host runs it. See docs/COOP-PLAN.md.
    public enum CmdType { Sell, Buy, Plant, Strap, Recipe }

    [Serializable]
    public struct Cmd
    {
        public CmdType type;
        public int target;      // NetId of the piece, vehicle or machine it acts on
        public string item;     // shop item id for Buy
        public int kind;        // wood kind for Plant
        public Vector3 pos;     // where, for Plant

        public static Cmd Sell(WoodPiece p) { return new Cmd { type = CmdType.Sell, target = NetId.Of(p) }; }
        public static Cmd Buy(string item) { return new Cmd { type = CmdType.Buy, item = item }; }
        public static Cmd Plant(int kind, Vector3 at) { return new Cmd { type = CmdType.Plant, kind = kind, pos = at }; }
        public static Cmd Strap(Vehicle v) { return new Cmd { type = CmdType.Strap, target = NetId.Of(v) }; }
        public static Cmd Recipe(Machine m) { return new Cmd { type = CmdType.Recipe, target = NetId.Of(m) }; }

        public override string ToString() { return type + (item != null ? " " + item : "") + (target != 0 ? " #" + target : ""); }
    }

    public static class Commands
    {
        // When set (by a future network layer), return true to say "I sent it to the host, don't run it here".
        public static Func<Cmd, bool> Route;
        public static bool Log;
    }
}
