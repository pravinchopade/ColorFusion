using UnityEngine;
using ColorFusion.Core;

namespace ColorFusion.Gameplay
{
    public readonly struct TileVisualStyle
    {
        public Color FillColor { get; }
        public Color BorderColor { get; }
        public Color TextColor { get; }
        public Color IconColor { get; }
        public string Label { get; }
        public string IconResourcePath { get; }
        public string Symbol { get; }

        public TileVisualStyle(
            Color fill,
            Color border,
            Color text,
            Color icon,
            string label,
            string iconResourcePath)
            : this(fill, border, text, icon, label, iconResourcePath, "")
        {
        }

        public TileVisualStyle(
            Color fill,
            Color border,
            Color text,
            Color icon,
            string label,
            string iconResourcePath,
            string symbol)
        {
            FillColor = fill;
            BorderColor = border;
            TextColor = text;
            IconColor = icon;
            Label = label;
            IconResourcePath = iconResourcePath;
            Symbol = symbol;
        }
    }

    public static class ColorPalette
    {
        private static readonly Color EspressoText = Hex("#291715");

        public static TileVisualStyle GetStyle(ColorType color)
        {
            switch (color)
            {
                case ColorType.Red:
                    return new TileVisualStyle(
                        Hex("#E31F26"), Hex("#A8000E"), Color.white, new Color(1f, 1f, 1f, 0.92f),
                        "RED", "Icons/Geo_Circle", "R");

                case ColorType.Yellow:
                    return new TileVisualStyle(
                        Hex("#FCB315"), Hex("#C28500"), EspressoText, new Color(0.161f, 0.090f, 0.082f, 0.85f),
                        "YELLOW", "Icons/Geo_Triangle", "Y");

                case ColorType.Blue:
                    return new TileVisualStyle(
                        Hex("#006EB8"), Hex("#004C80"), Color.white, new Color(1f, 1f, 1f, 0.92f),
                        "BLUE", "Icons/Geo_Square", "B");

                case ColorType.Orange:
                    return new TileVisualStyle(
                        Hex("#F97316"), Hex("#BD4F04"), EspressoText, new Color(0.161f, 0.090f, 0.082f, 0.82f),
                        "ORANGE", "Icons/Geo_Diamond", "O");

                case ColorType.Green:
                    return new TileVisualStyle(
                        Hex("#22A06B"), Hex("#147049"), EspressoText, new Color(0.161f, 0.090f, 0.082f, 0.82f),
                        "GREEN", "Icons/Geo_Hexagon", "G");

                case ColorType.Purple:
                    return new TileVisualStyle(
                        Hex("#7C3AED"), Hex("#5720B6"), Color.white, new Color(1f, 1f, 1f, 0.92f),
                        "PURPLE", "Icons/Geo_Plus", "P");

                case ColorType.Gold:
                    return new TileVisualStyle(
                        Hex("#FFBA36"), Hex("#9A6B00"), EspressoText, new Color(0.161f, 0.090f, 0.082f, 0.85f),
                        "GOLD", "Icons/Geo_Sun", "Gd");

                case ColorType.Emerald:
                    return new TileVisualStyle(
                        Hex("#2A9D8F"), Hex("#1B6B62"), EspressoText, new Color(0.161f, 0.090f, 0.082f, 0.82f),
                        "EMERALD", "Icons/Geo_Leaf", "Em");

                case ColorType.Violet:
                    return new TileVisualStyle(
                        Hex("#7C3AED"), Hex("#5720B6"), Color.white, new Color(1f, 1f, 1f, 0.92f),
                        "VIOLET", "Icons/Geo_Flower", "Vi");

                case ColorType.Prism:
                    return new TileVisualStyle(
                        Hex("#FFFFFF"), Hex("#E7BDB8"), Hex("#0061A4"), new Color(0f, 0.380f, 0.643f, 0.92f),
                        "PRISM", "Icons/Geo_Prism", "Pr");

                case ColorType.Supernova:
                    return new TileVisualStyle(
                        Hex("#FFF8F7"), Hex("#FFBA36"), Hex("#BB0015"), new Color(0.733f, 0f, 0.082f, 0.95f),
                        "NOVA", "Icons/Geo_Prism", "*");

                default:
                    return new TileVisualStyle(
                        Hex("#392523"), Hex("#291715"), Color.white, Color.clear,
                        "", "", "");
            }
        }

        public static Color GetLipColor(ColorType color) => GetStyle(color).BorderColor;

        public static string GetSymbol(ColorType color) => GetStyle(color).Symbol;

        public static Color HexColor(string hex) => Hex(hex);

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
                return c;
            return Color.magenta;
        }
    }
}
