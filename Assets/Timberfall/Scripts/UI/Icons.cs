using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // Item and tool pictures for the hotbar and the shop. Each one is painted once by IconArt the
    // first time it's shown, turned into a texture with mipmaps (so it stays crisp when drawn small),
    // and kept for the rest of the session.
    public static class Icons
    {
        public const int Size = 128;
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        public static Texture2D Get(string id)
        {
            Texture2D t;
            if (cache.TryGetValue(id, out t) && t != null) return t;
            var px = IconArt.Paint(id, Size);
            var cols = new Color32[Size * Size];
            // the painter writes the top row first; Unity textures start at the bottom
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int s = ((Size - 1 - y) * Size + x) * 4;
                    cols[y * Size + x] = new Color32(px[s], px[s + 1], px[s + 2], px[s + 3]);
                }
            t = new Texture2D(Size, Size, TextureFormat.RGBA32, true)
            {
                name = "TF icon " + id, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave,
            };
            t.SetPixels32(cols);
            t.Apply(true, true);
            cache[id] = t;
            return t;
        }

        // Which picture a shop item uses.
        public static string ForItem(string itemId)
        {
            switch (itemId)
            {
                case "iron": return "axe1";
                case "steel": return "axe2";
                case "ridge": return "axe3";
                case "ember": return "axe4";
                case "clementine": return "truck";
            }
            return IconArt.Has(itemId) || itemId.StartsWith("den") ? itemId : "crate";
        }

        public static string ForSeed(WoodKind k)
        {
            switch (k) { case WoodKind.Pine: return "seed_pine"; case WoodKind.Birch: return "seed_birch"; case WoodKind.Willow: return "seed_willow"; default: return "seed_apple"; }
        }

        // Draws an icon fitted inside r. Locked items are drawn as a faded brown silhouette.
        public static void Draw(Rect r, string id, float alpha = 1f, bool locked = false)
        {
            var c = GUI.color;
            GUI.color = locked ? new Color(0.42f, 0.32f, 0.22f, 0.4f * alpha) : new Color(c.r, c.g, c.b, c.a * alpha);
            GUI.DrawTexture(r, Get(id), ScaleMode.ScaleToFit, true);
            GUI.color = c;
        }
    }
}
