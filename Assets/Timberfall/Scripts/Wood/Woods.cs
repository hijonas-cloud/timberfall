using UnityEngine;

namespace Timberfall
{
    public enum WoodKind { Apple, Pine, Birch, Willow, Ember, Star, Puff, Frost, Jade, Brink }

    // Wood types: name, sell multiplier and colours (normal and densified).
    public static class Woods
    {
        public static string Name(WoodKind k)
        {
            switch (k) { case WoodKind.Pine: return "Pine"; case WoodKind.Birch: return "Windbirch"; case WoodKind.Willow: return "Glowcap willow"; case WoodKind.Ember: return "Emberwood"; case WoodKind.Star: return "Starbloom"; case WoodKind.Puff: return "Puffwood"; case WoodKind.Frost: return "Frostpine"; case WoodKind.Jade: return "Gloamjade"; case WoodKind.Brink: return "Brinkgold"; default: return "Applewood"; }
        }
        public const int Count = 10;
        public const int Common = 8;      // the woods you can find without knowing a secret (the ledger's "Every grain" counts these)
        // v0.24: the two secret woods. Gloamjade grows in the grotto at the back of Hollin's Dig, the boarded-up mine
        // in the ridge's west cliff; brinkgold on the Brink, a crag on top of the north wall above Frostpine Heights.
        public static bool Secret(WoodKind k) { return k == WoodKind.Jade || k == WoodKind.Brink; }
        public const int SeedKinds = 4;   // emberwood (v0.18), starbloom (v0.19), puffwood and frostpine (v0.21) drop no seeds: each grows in its own place only
        // ---------- prize wood (v0.21) ----------
        // Each forest has a trick, and wood cut the right way is worth half as much again:
        // 1 Windswept (windbirch felled in a gust), 2 Moonlit (willow felled at night),
        // 3 Boinged (puffwood bounced off a bounce cap), 4 Ice-cured (frostpine down the whole Ice Run).
        public const float TraitMult = 1.5f;
        public static string TraitName(int t)
        {
            switch (t) { case 1: return "Windswept"; case 2: return "Moonlit"; case 3: return "Boinged"; case 4: return "Ice-cured"; default: return ""; }
        }

        public static float Mult(WoodKind k) { return k == WoodKind.Birch ? 2.5f : k == WoodKind.Willow ? 4.5f : k == WoodKind.Ember ? 8f : k == WoodKind.Star ? 10f : k == WoodKind.Puff ? 2f : k == WoodKind.Frost ? 6f : k == WoodKind.Jade ? 12f : k == WoodKind.Brink ? 14f : 1f; }

        public static Material Bark(WoodKind k, float bonus)
        {
            if (bonus > 0) return Shapes.Mat("#4A2F1D");
            switch (k) { case WoodKind.Pine: return Shapes.Mat("#6B4A2E"); case WoodKind.Birch: return Shapes.Mat("#ECE7DA"); case WoodKind.Willow: return Shapes.Mat("#3F4A44"); case WoodKind.Ember: return WoodTex.EmberBark; case WoodKind.Star: return WoodTex.StarBark; case WoodKind.Puff: return Shapes.Mat("#F1E8D6"); case WoodKind.Frost: return Shapes.Mat("#5B5A63"); case WoodKind.Jade: return Shapes.Mat("#AEB8AA", 0f, 0.35f); case WoodKind.Brink: return Shapes.Mat("#3E3530"); default: return Shapes.Mat("#7A4E2D"); }
        }
        // A cut end, with its growth rings. Each wood has its own colour; the willow's glows teal.
        public static Material Ring(WoodKind k, float bonus)
        {
            if (bonus > 0) return BareEnd(k, bonus, 0);
            if (k == WoodKind.Willow) return WoodTex.Mat("ring willow", WoodTex.Rings, Shapes.Hex("#7FE3D0"), 0.12f, 1.1f);
            if (k == WoodKind.Ember) return WoodTex.Mat("ring ember", WoodTex.Rings, Shapes.Hex("#FF9A4A"), 0.12f, 1.2f);
            if (k == WoodKind.Star) return WoodTex.Mat("ring star", WoodTex.Rings, Shapes.Hex("#D6E2FF"), 0.2f, 0.9f);
            if (k == WoodKind.Puff) return WoodTex.Mat("ring puff", WoodTex.Rings, Shapes.Hex("#E7D9F4"), 0.12f, 0.35f);
            if (k == WoodKind.Frost) return WoodTex.Mat("ring frost", WoodTex.Rings, Shapes.Hex("#DDEFF7"), 0.18f, 0f);
            if (k == WoodKind.Jade) return WoodTex.Mat("ring jade", WoodTex.Rings, Shapes.Hex("#6FE0A4"), 0.3f, 0.9f);
            if (k == WoodKind.Brink) return WoodTex.Mat("ring brink", WoodTex.Rings, Shapes.Hex("#F6D36A"), 0.35f, 0.7f);
            return WoodTex.Mat("ring " + (int)k, WoodTex.Rings, Shapes.Hex(k == WoodKind.Birch ? "#F3E6CC" : k == WoodKind.Pine ? "#EDCF98" : "#EBC49C"), 0.12f, 0f);
        }

        // ---------- bare wood ----------
        // Wood that has been through the densifier comes out stripped of its bark, showing the tree's own
        // wood: rosy applewood, honey pine, creamy windbirch, glowing teal willow. Each densifier tier
        // squeezes it a shade deeper and glossier, so you can tell a Mk V log from a Mk I at a glance.
        static readonly string[] BareLight = { "#E6B98C", "#ECCB8A", "#F4E8D0", "#93DFCF", "#F0884A", "#DCE6FF", "#E9DDF6", "#DCEEF5", "#9FE8C0", "#F7E08E" };   // Apple, Pine, Birch, Willow, Ember, Star, Puff, Frost, Jade, Brink
        static readonly string[] BareDeep = { "#9E4F2C", "#B36F2A", "#CFA567", "#2E9E88", "#9A2C12", "#4E5FA8", "#8A64B8", "#4F8FB0", "#1E7A50", "#B07A14" };

        public static Color BareColor(WoodKind k, float bonus, int odd)
        {
            int i = Mathf.Clamp((int)k, 0, BareLight.Length - 1);
            var c = Color.Lerp(Shapes.Hex(BareLight[i]), Shapes.Hex(BareDeep[i]), 0.2f + 0.5f * Mathf.Clamp01(bonus));
            // rare wood keeps a hint of what made it special: ghostly white, gold, or the twistwood's russet
            string o = odd == 1 ? "#F1F3EE" : odd == 2 ? "#F2C95E" : odd == 3 ? "#C98F4E" : null;
            if (o != null) c = Color.Lerp(c, Shapes.Hex(o), 0.7f);
            return c;
        }

        static float BareGlow(WoodKind k, int odd) { return k == WoodKind.Jade ? 0.55f : k == WoodKind.Brink ? 0.35f : k == WoodKind.Willow ? 0.45f : k == WoodKind.Ember ? 0.6f : k == WoodKind.Star ? 0.5f : odd == 2 ? 0.3f : odd == 1 ? 0.12f : 0f; }

        // The four long sides of a bare log, with the grain running along it.
        public static Material Bare(WoodKind k, float bonus, int odd)
        {
            return WoodTex.Mat("bare " + (int)k + " " + Mathf.RoundToInt(bonus * 100f) + " " + odd, WoodTex.Grain,
                BareColor(k, bonus, odd), 0.25f + 0.3f * Mathf.Clamp01(bonus), BareGlow(k, odd));
        }

        // The ends of a bare log: a little lighter than the sides, with rings.
        public static Material BareEnd(WoodKind k, float bonus, int odd)
        {
            return WoodTex.Mat("bare end " + (int)k + " " + Mathf.RoundToInt(bonus * 100f) + " " + odd, WoodTex.Rings,
                Color.Lerp(BareColor(k, bonus, odd), Color.white, 0.22f), 0.2f + 0.3f * Mathf.Clamp01(bonus), k == WoodKind.Willow || k == WoodKind.Ember || k == WoodKind.Star || Secret(k) ? 1f : BareGlow(k, odd));
        }

        public static Material Plank(WoodKind k, float bonus)
        {
            if (bonus > 0)
            {
                // dense planks keep their wood's colour too, a shade deeper per tier
                var c = Color.Lerp(BareColor(k, bonus, 0), Color.white, 0.12f);
                string hex = "#" + ColorUtility.ToHtmlStringRGB(c);
                return k == WoodKind.Willow || k == WoodKind.Ember || k == WoodKind.Star || Secret(k) ? Shapes.Glow(hex, 0.4f) : Shapes.Mat(hex, 0f, 0.25f + 0.3f * Mathf.Clamp01(bonus));
            }
            switch (k) { case WoodKind.Pine: return Shapes.Mat("#E9CE9C"); case WoodKind.Birch: return Shapes.Mat("#F5EAD3"); case WoodKind.Willow: return Shapes.Glow("#A8E8DA", 0.5f); case WoodKind.Ember: return Shapes.Glow("#F29A5E", 0.35f); case WoodKind.Star: return Shapes.Glow("#E6ECFF", 0.3f); case WoodKind.Puff: return Shapes.Mat("#EDE2F5"); case WoodKind.Frost: return Shapes.Mat("#E3EEF2"); case WoodKind.Jade: return Shapes.Glow("#A9EBC6", 0.45f); case WoodKind.Brink: return Shapes.Glow("#F3D98A", 0.3f); default: return Shapes.Mat("#E8C79A"); }
        }
        public static Material CutMat { get { return Shapes.Mat("#F1D9AE"); } }
        public static Material Leaf(WoodKind k, int v)
        {
            if (k == WoodKind.Pine) return Shapes.Mat(v % 2 == 0 ? "#2F6B3E" : "#3D7A49");
            if (k == WoodKind.Birch) return Shapes.Mat(v % 2 == 0 ? "#D9D46A" : "#C4CF6A");
            if (k == WoodKind.Willow) return Shapes.Glow(v % 2 == 0 ? "#4FD1B8" : "#3AA894", 1.2f);
            // emberwood's crown smoulders: glowing orange and red leaves, with a few gone to ash
            if (k == WoodKind.Ember) { int e = Mathf.Abs(v) % 3; return e == 2 ? Shapes.Mat("#3A302C") : Shapes.Glow(e == 0 ? "#FF7A2E" : "#E0441F", e == 0 ? 1.3f : 1.1f); }
            // starbloom: a night-blue crown (its glowing blossoms are added by TreeRoot)
            if (k == WoodKind.Star) return Shapes.Mat(Mathf.Abs(v) % 2 == 0 ? "#2E3A6B" : "#3B4C8A");
            // puffwood (v0.21): a giant mushroom's cap, soft lilac with paler spots, glowing faintly
            if (k == WoodKind.Puff) { int e = Mathf.Abs(v) % 3; return Shapes.Glow(e == 0 ? "#B79AD6" : e == 1 ? "#A98FCF" : "#E9E0F6", 0.18f); }
            // frostpine (v0.21): blue-green needles, every other tier dusted with snow
            if (k == WoodKind.Frost) return Shapes.Mat(Mathf.Abs(v) % 3 == 2 ? "#F4F8FA" : Mathf.Abs(v) % 2 == 0 ? "#3F6E6A" : "#4E817C");
            // gloamjade (v0.24): a drooping crown of deep jade leaves that glows in the dark of the mine
            if (k == WoodKind.Jade) return Shapes.Glow(Mathf.Abs(v) % 3 == 0 ? "#2FB27A" : Mathf.Abs(v) % 3 == 1 ? "#1F8A5E" : "#57D69A", 0.9f);
            // brinkgold (v0.24): wind-combed needles of pale gold, catching the light up on the north wall
            if (k == WoodKind.Brink) return Shapes.Glow(Mathf.Abs(v) % 3 == 0 ? "#F2C24A" : Mathf.Abs(v) % 3 == 1 ? "#E0A92E" : "#FFE08A", 0.35f);
            string[] c = { "#4F8F3A", "#5E9E45", "#6FA845", "#C9772F", "#E0A23B" };
            return Shapes.Mat(c[Mathf.Abs(v) % c.Length]);
        }
    }

    // Marks a leaf slab so felled wood can shed it.

}
