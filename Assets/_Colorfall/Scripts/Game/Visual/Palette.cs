using Colorfall.Core;
using UnityEngine;

namespace Colorfall.Visual
{
    /// <summary>The Luminous Ceramic palette (GDD 6.3) plus UI tones. One source of truth for every colour.</summary>
    public static class Palette
    {
        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        // Liquids
        public static readonly Color Cyan = Hex("#27DDE0");
        public static readonly Color Magenta = Hex("#E84DAB");
        public static readonly Color Yellow = Hex("#F3D64E");
        public static readonly Color Green = Hex("#79D58B");
        public static readonly Color Red = Hex("#E66B62");
        public static readonly Color Blue = Hex("#638DE8");
        public static readonly Color Violet = Hex("#A68AE9");
        public static readonly Color Orange = Hex("#F0A25A");

        // Environment
        public static readonly Color Porcelain = Hex("#F0EDE5");
        public static readonly Color Cream = Hex("#E6DCC9");
        public static readonly Color MutedBlue = Hex("#B9D4DE");
        public static readonly Color Lavender = Hex("#C9C1D9");
        public static readonly Color Brass = Hex("#B68A50");
        public static readonly Color BrassLight = Hex("#D9B77A");
        public static readonly Color Copper = Hex("#C07A55");
        public static readonly Color Leaf = Hex("#6FAF7E");
        public static readonly Color LeafDark = Hex("#4F8A62");
        public static readonly Color Terracotta = Hex("#D48C6E");
        public static readonly Color Stone = Hex("#C9C6BC");
        public static readonly Color Walnut = Hex("#7A5A43");
        public static readonly Color Slate = Hex("#6E6A86");

        // UI
        public static readonly Color Ink = Hex("#123E40");
        public static readonly Color InkSoft = Hex("#49645F");
        public static readonly Color Paper = Hex("#FFFCF0");
        public static readonly Color Danger = Hex("#D8574B");
        public static readonly Color Success = Hex("#387A56");
        public static readonly Color DeepTeal = Hex("#07383D");
        public static readonly Color LightMint = Hex("#BEEAD9");
        public static readonly Color PaleRim = Hex("#A7C9B8");
        public static readonly Color ActionMint = Hex("#92E9CC");
        public static readonly Color ActionPeach = Hex("#F6A48F");
        public static readonly Color ActionLime = Hex("#C4E6A0");
        public static readonly Color ActionBlue = Hex("#AFD3FA");
        public static readonly Color ActionRim = Hex("#428A80");
        public static readonly Color BrassInk = Hex("#805127");

        public static Color Liquid(LiquidColor c)
        {
            switch (c)
            {
                case LiquidColor.Cyan: return Cyan;
                case LiquidColor.Magenta: return Magenta;
                case LiquidColor.Yellow: return Yellow;
                case LiquidColor.Green: return Green;
                case LiquidColor.Red: return Red;
                case LiquidColor.Blue: return Blue;
                case LiquidColor.Violet: return Violet;
                case LiquidColor.Orange: return Orange;
            }
            return Porcelain;
        }

        /// <summary>Colour-blind support (GDD 6.3): every liquid colour has a distinct shape.</summary>
        public enum Symbol { Circle, Triangle, Square, Diamond, Plus, Hexagon, Star, Drop }

        public static Symbol SymbolOf(LiquidColor c)
        {
            switch (c)
            {
                case LiquidColor.Cyan: return Symbol.Circle;
                case LiquidColor.Magenta: return Symbol.Triangle;
                case LiquidColor.Yellow: return Symbol.Square;
                case LiquidColor.Green: return Symbol.Diamond;
                case LiquidColor.Red: return Symbol.Plus;
                case LiquidColor.Blue: return Symbol.Hexagon;
                case LiquidColor.Violet: return Symbol.Star;
            }
            return Symbol.Drop;
        }

        public static string SymbolChar(LiquidColor c)
        {
            switch (SymbolOf(c))
            {
                case Symbol.Circle: return "●";
                case Symbol.Triangle: return "▲";
                case Symbol.Square: return "■";
                case Symbol.Diamond: return "◆";
                case Symbol.Plus: return "✚";
                case Symbol.Hexagon: return "⬢";
                case Symbol.Star: return "★";
            }
            return "•";
        }

        public static Color WithAlpha(this Color c, float a) { c.a = a; return c; }

        public static Color Mul(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
    }
}
