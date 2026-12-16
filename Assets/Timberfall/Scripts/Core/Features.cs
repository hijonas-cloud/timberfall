using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // The things I added on my own (INVENTED.md lists each one, the version and the files).
    // Every one of them can be switched off in Pause > Extras. The choice is kept on this computer,
    // not in the save. Everything starts switched on, except the test shortcuts.
    public static class Features
    {
        public class Info
        {
            public readonly string id, name, desc, ver;
            public readonly bool def;   // on or off until you change it
            public Info(string id, string name, string desc, string ver, bool def = true) { this.id = id; this.name = name; this.desc = desc; this.ver = ver; this.def = def; }
        }

        public static readonly Info[] All =
        {
            new Info("map", "Valley map", "Press M for a hand-drawn map: you, your vehicles, every tree, and the places you've found so far.", "v0.12"),
            new Info("juice", "Timber! effects", "Trees creak when they're nearly through, lean, then crash down with dust, falling leaves and a little screen shake. Each axe hit kicks a bit.", "v0.13"),
            new Info("oddities", "Rare trees and the Woodbook", "Five kinds of rare tree hide around the valley, worth far more than plain wood. Walk near one to log it in your Woodbook (J). Switching this takes effect the next time you start the game.", "v0.14"),
            new Info("dog", "Biscuit the dog", "A ginger dog asleep by your plot gate. Say hello and Biscuit follows you, rides in your truck, and sniffs out rare trees you haven't found.", "v0.15"),
            new Info("deliveries", "Delivery jobs", "Neighbours ask for wood at their door: Plume's cottage, Bram's woodshed, the lookout and the bog. Drive it into the glowing ring. Pays better than selling.", "v0.16"),
            new Info("ledger", "Goals ledger", "Press L for long goals in three steps each, bronze, silver and gold: felling, selling, planting, hauling, exploring. Each step pays a few coins and a little rep, and the HUD shows the goal you're working on.", "v0.20"),
            new Info("guide", "First-day guide", "A short checklist on screen for a new game: grab the cart, sell, fell a tree, carry a log, buy something, finish the first order. Each step pays a few coins.", "v0.21"),
            new Info("shortcuts", "Test shortcuts", "P gives 1,000 coins and Shift+P 100 rep. Off unless you switch it on, so upgrades are earned. Handy for trying things out quickly.", "v0.17", false),
        };

        static bool Default(string id) { foreach (var f in All) if (f.id == id) return f.def; return true; }

        static readonly Dictionary<string, bool> cache = new Dictionary<string, bool>();

        public static bool On(string id)
        {
            bool on;
            if (!cache.TryGetValue(id, out on)) { on = PlayerPrefs.GetInt("tf_feat_" + id, Default(id) ? 1 : 0) == 1; cache[id] = on; }
            return on;
        }

        public static void Set(string id, bool on)
        {
            cache[id] = on;
            PlayerPrefs.SetInt("tf_feat_" + id, on ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
