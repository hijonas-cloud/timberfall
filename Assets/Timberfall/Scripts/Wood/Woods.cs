using UnityEngine;

namespace Timberfall
{
    public enum WoodKind { Apple, Pine, Birch, Willow }

    // Wood types: name, sell multiplier and colours (normal and densified).
    public static class Woods
    {
        public static string Name(WoodKind k)
        {
            switch (k) { case WoodKind.Pine: return "Pine"; case WoodKind.Birch: return "Windbirch"; case WoodKind.Willow: return "Glowcap willow"; default: return "Applewood"; }
        }
        public const int Count = 4;
        public static float Mult(WoodKind k) { return k == WoodKind.Birch ? 2.5f : k == WoodKind.Willow ? 4.5f : 1f; }

        public static Material Bark(WoodKind k, float bonus)
        {
            if (bonus > 0) return Shapes.Mat("#4A2F1D");
            switch (k) { case WoodKind.Pine: return Shapes.Mat("#6B4A2E"); case WoodKind.Birch: return Shapes.Mat("#ECE7DA"); case WoodKind.Willow: return Shapes.Mat("#3F4A44"); default: return Shapes.Mat("#7A4E2D"); }
        }
        public static Material Ring(WoodKind k, float bonus)
        {
            if (bonus > 0) return Shapes.Mat("#B98C5A");
            if (k == WoodKind.Willow) return Shapes.Glow("#7FE3D0", 1.1f);   // the cut face glows teal
            return k == WoodKind.Birch ? Shapes.Mat("#F3E6CC") : Shapes.Mat("#E8C79A");
        }
        public static Material Plank(WoodKind k, float bonus)
        {
            if (bonus > 0) return Shapes.Mat("#B98C5A");
            switch (k) { case WoodKind.Pine: return Shapes.Mat("#E9CE9C"); case WoodKind.Birch: return Shapes.Mat("#F5EAD3"); case WoodKind.Willow: return Shapes.Glow("#A8E8DA", 0.5f); default: return Shapes.Mat("#E8C79A"); }
        }
        public static Material CutMat { get { return Shapes.Mat("#F1D9AE"); } }
        public static Material Leaf(WoodKind k, int v)
        {
            if (k == WoodKind.Pine) return Shapes.Mat(v % 2 == 0 ? "#2F6B3E" : "#3D7A49");
            if (k == WoodKind.Birch) return Shapes.Mat(v % 2 == 0 ? "#D9D46A" : "#C4CF6A");
            if (k == WoodKind.Willow) return Shapes.Glow(v % 2 == 0 ? "#4FD1B8" : "#3AA894", 1.2f);
            string[] c = { "#4F8F3A", "#5E9E45", "#6FA845", "#C9772F", "#E0A23B" };
            return Shapes.Mat(c[Mathf.Abs(v) % c.Length]);
        }
    }

    // Marks a leaf slab so felled wood can shed it.

}
