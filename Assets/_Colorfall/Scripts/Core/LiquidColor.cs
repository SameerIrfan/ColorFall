using System.Collections.Generic;

namespace Colorfall.Core
{
    public enum LiquidColor : byte
    {
        None = 0,
        Cyan = 1,
        Magenta = 2,
        Yellow = 3,
        Green = 4,
        Red = 5,
        Blue = 6,
        // Secondary colours (World 3)
        Orange = 7,
        Violet = 8,
    }

    public readonly struct Recipe
    {
        public readonly LiquidColor A, B, Result;
        public Recipe(LiquidColor a, LiquidColor b, LiquidColor result) { A = a; B = b; Result = result; }
        public bool Matches(LiquidColor x, LiquidColor y) => (x == A && y == B) || (x == B && y == A);
    }

    /// <summary>Central recipe database (GDD 2.6). Fixed recipes, no free RGB blending.</summary>
    public static class RecipeBook
    {
        public static readonly IReadOnlyList<Recipe> All = new[]
        {
            new Recipe(LiquidColor.Cyan, LiquidColor.Yellow, LiquidColor.Green),
            new Recipe(LiquidColor.Yellow, LiquidColor.Magenta, LiquidColor.Red),
            new Recipe(LiquidColor.Magenta, LiquidColor.Cyan, LiquidColor.Blue),
            new Recipe(LiquidColor.Red, LiquidColor.Yellow, LiquidColor.Orange),
            new Recipe(LiquidColor.Blue, LiquidColor.Red, LiquidColor.Violet),
        };

        /// <summary>Number of recipes enabled: the three primaries plus Orange and Violet (World 3).</summary>
        public const int EnabledCount = 5;

        public static bool TryMix(LiquidColor a, LiquidColor b, out LiquidColor result)
        {
            for (int i = 0; i < EnabledCount; i++)
            {
                if (All[i].Matches(a, b)) { result = All[i].Result; return true; }
            }
            result = LiquidColor.None;
            return false;
        }
    }

    public static class LiquidColorUtil
    {
        public static bool TryParse(string s, out LiquidColor c)
        {
            switch (s.Trim().ToLowerInvariant())
            {
                case "cyan": case "c": c = LiquidColor.Cyan; return true;
                case "magenta": case "m": c = LiquidColor.Magenta; return true;
                case "yellow": case "y": c = LiquidColor.Yellow; return true;
                case "green": case "g": c = LiquidColor.Green; return true;
                case "red": case "r": c = LiquidColor.Red; return true;
                case "blue": case "b": c = LiquidColor.Blue; return true;
                case "orange": c = LiquidColor.Orange; return true;
                case "violet": case "purple": c = LiquidColor.Violet; return true;
            }
            c = LiquidColor.None;
            return false;
        }

        public static string Name(LiquidColor c) => c.ToString();
    }
}
