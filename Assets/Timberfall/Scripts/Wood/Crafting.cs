using System;
using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // Workbench recipes, crafted goods and the commission board.
    public static class Crafting
    {
        public struct Recipe
        {
            public string name;
            public int planks;
            public float mult;
            public Recipe(string name, int planks, float mult) { this.name = name; this.planks = planks; this.mult = mult; }
        }

        public static readonly Recipe[] Recipes =
        {
            new Recipe("Crate", 2, 1.6f),
            new Recipe("Signpost", 2, 1.7f),
            new Recipe("Stool", 3, 1.8f),
            new Recipe("Rocking chair", 5, 2.2f),
            new Recipe("Table", 6, 2.0f),
        };
        public const int RockingChair = 3;

        public static WoodPiece MakeGood(Vector3 pos, Quaternion rot, int recipe, WoodKind k, float value, float bonus)
        {
            var g = new GameObject(Recipes[recipe].name);
            g.transform.SetPositionAndRotation(pos, rot);
            var m = Woods.Plank(k, bonus);
            var t = g.transform;
            switch (recipe)
            {
                case 0: // crate
                    Shapes.Box(t, new Vector3(1f, 0.8f, 1f), m, new Vector3(0, 0.4f, 0), Vector3.zero, true);
                    for (int i = -1; i <= 1; i += 2) Shapes.Box(t, new Vector3(1.04f, 0.12f, 1.04f), Woods.Bark(k, bonus), new Vector3(0, 0.4f + i * 0.25f, 0));
                    break;
                case 1: // signpost
                    Shapes.Box(t, new Vector3(0.15f, 1.6f, 0.15f), m, new Vector3(0, 0.8f, 0), Vector3.zero, true);
                    Shapes.Box(t, new Vector3(1.2f, 0.4f, 0.08f), m, new Vector3(0.3f, 1.3f, 0), Vector3.zero, true);
                    break;
                case 2: // stool
                    Shapes.Box(t, new Vector3(0.8f, 0.12f, 0.8f), m, new Vector3(0, 0.7f, 0), Vector3.zero, true);
                    for (int i = -1; i <= 1; i += 2) for (int j = -1; j <= 1; j += 2)
                            Shapes.Box(t, new Vector3(0.1f, 0.64f, 0.1f), m, new Vector3(i * 0.32f, 0.32f, j * 0.32f), Vector3.zero, true);
                    break;
                case 3: // rocking chair
                    Shapes.Box(t, new Vector3(0.9f, 0.12f, 0.9f), m, new Vector3(0, 0.6f, 0), Vector3.zero, true);
                    Shapes.Box(t, new Vector3(0.9f, 1f, 0.12f), m, new Vector3(0, 1.1f, -0.42f), new Vector3(-8, 0, 0), true);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Shapes.Box(t, new Vector3(0.1f, 0.12f, 1.3f), Woods.Bark(k, bonus), new Vector3(i * 0.4f, 0.08f, 0), new Vector3(0, 0, 0), true);
                        Shapes.Box(t, new Vector3(0.1f, 0.5f, 0.1f), m, new Vector3(i * 0.4f, 0.35f, 0.35f));
                        Shapes.Box(t, new Vector3(0.1f, 0.5f, 0.1f), m, new Vector3(i * 0.4f, 0.35f, -0.35f));
                    }
                    break;
                default: // table
                    Shapes.Box(t, new Vector3(2f, 0.12f, 1.2f), m, new Vector3(0, 0.9f, 0), Vector3.zero, true);
                    for (int i = -1; i <= 1; i += 2) for (int j = -1; j <= 1; j += 2)
                            Shapes.Box(t, new Vector3(0.12f, 0.84f, 0.12f), m, new Vector3(i * 0.88f, 0.42f, j * 0.5f), Vector3.zero, true);
                    break;
            }
            var p = g.AddComponent<WoodPiece>();
            p.good = true; p.recipe = recipe; p.plankKind = k; p.plankValue = value; p.plankBonus = bonus;
            p.Init();
            return p;
        }
    }

    [Serializable]
    public class Commission
    {
        public int recipe, kind, coins, rep;
        public bool dense, anyWood;

        public string Text
        {
            get
            {
                string wood = anyWood ? "any wood" : Woods.Name((WoodKind)kind).ToLowerInvariant();
                return Crafting.Recipes[recipe].name + " in " + (dense ? "dense " : "") + wood;
            }
        }
        public string Reward { get { return "+" + coins + " coins, +" + rep + " rep"; } }

        public bool Matches(WoodPiece p)
        {
            if (!p.good || p.recipe != recipe) return false;
            if (!anyWood && p.Kind != (WoodKind)kind) return false;
            if (dense && p.Bonus <= 0) return false;
            return true;
        }

        public static Commission Random(int rank)
        {
            var c = new Commission();
            c.recipe = UnityEngine.Random.Range(0, Crafting.Recipes.Length);
            c.anyWood = UnityEngine.Random.value < 0.3f;
            c.kind = rank >= 1 && UnityEngine.Random.value < 0.35f ? (int)WoodKind.Birch : UnityEngine.Random.value < 0.5f ? (int)WoodKind.Apple : (int)WoodKind.Pine;
            c.dense = UnityEngine.Random.value < 0.25f;
            int planks = Crafting.Recipes[c.recipe].planks;
            c.coins = Mathf.RoundToInt((planks * 90 + (c.dense ? 180 : 0) + (c.kind == (int)WoodKind.Birch && !c.anyWood ? 300 : 0)) / 10f) * 10;
            c.rep = 10 + planks * 4 + (c.dense ? 10 : 0);
            return c;
        }
    }
}
