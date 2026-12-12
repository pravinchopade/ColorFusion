namespace ColorFusion.Core
{
    /// <summary>
    /// Pure static definition of the Color Fusion mixing matrix, tiers, and base scoring.
    /// </summary>
    public static class ColorMixingMatrix
    {
        public static readonly ColorType[] PrimaryColors =
        {
            ColorType.Red,
            ColorType.Yellow,
            ColorType.Blue
        };

        /// <summary>
        /// Attempts to fuse two colors. Mixing is commutative (A + B == B + A).
        /// Incompatible colors return false and block each other.
        /// </summary>
        public static bool TryMix(ColorType a, ColorType b, out ColorType result)
        {
            if (a == ColorType.None || b == ColorType.None)
            {
                result = ColorType.None;
                return false;
            }

            // Normalize order for commutative checks
            if (a > b)
            {
                (a, b) = (b, a);
            }

            // Tier 1 -> Tier 2 (Secondary)
            if (a == ColorType.Red && b == ColorType.Yellow)
            {
                result = ColorType.Orange;
                return true;
            }
            if (a == ColorType.Yellow && b == ColorType.Blue)
            {
                result = ColorType.Green;
                return true;
            }
            if (a == ColorType.Red && b == ColorType.Blue)
            {
                result = ColorType.Purple;
                return true;
            }

            // Tier 2 + Same Tier 2 -> Tier 3 (Radiant)
            if (a == ColorType.Orange && b == ColorType.Orange)
            {
                result = ColorType.Gold;
                return true;
            }
            if (a == ColorType.Green && b == ColorType.Green)
            {
                result = ColorType.Emerald;
                return true;
            }
            if (a == ColorType.Purple && b == ColorType.Purple)
            {
                result = ColorType.Violet;
                return true;
            }

            // Tier 2 + Complementary Tier 1 -> Tier 4 (Master: Prism)
            if (a == ColorType.Blue && b == ColorType.Orange)
            {
                result = ColorType.Prism;
                return true;
            }
            if (a == ColorType.Red && b == ColorType.Green)
            {
                result = ColorType.Prism;
                return true;
            }
            if (a == ColorType.Yellow && b == ColorType.Purple)
            {
                result = ColorType.Prism;
                return true;
            }

            // Tier 4 + Tier 4 -> Supernova
            if (a == ColorType.Prism && b == ColorType.Prism)
            {
                result = ColorType.Supernova;
                return true;
            }

            result = ColorType.None;
            return false;
        }

        public static bool CanMix(ColorType a, ColorType b) => TryMix(a, b, out _);

        public static ColorTier GetTier(ColorType color)
        {
            switch (color)
            {
                case ColorType.Red:
                case ColorType.Yellow:
                case ColorType.Blue:
                    return ColorTier.Primary;

                case ColorType.Orange:
                case ColorType.Green:
                case ColorType.Purple:
                    return ColorTier.Secondary;

                case ColorType.Gold:
                case ColorType.Emerald:
                case ColorType.Violet:
                    return ColorTier.Radiant;

                case ColorType.Prism:
                    return ColorTier.Master;

                case ColorType.Supernova:
                    return ColorTier.Supernova;

                default:
                    return ColorTier.None;
            }
        }

        public static int GetBasePoints(ColorType createdColor)
        {
            switch (GetTier(createdColor))
            {
                case ColorTier.Secondary: return 20;
                case ColorTier.Radiant: return 60;
                case ColorTier.Master: return 180;
                case ColorTier.Supernova: return 500;
                default: return 0;
            }
        }

        public static string GetDisplayName(ColorType color)
        {
            switch (color)
            {
                case ColorType.Red: return "Red";
                case ColorType.Yellow: return "Yellow";
                case ColorType.Blue: return "Blue";
                case ColorType.Orange: return "Orange";
                case ColorType.Green: return "Green";
                case ColorType.Purple: return "Purple";
                case ColorType.Gold: return "Gold";
                case ColorType.Emerald: return "Emerald";
                case ColorType.Violet: return "Violet";
                case ColorType.Prism: return "Prism";
                case ColorType.Supernova: return "Supernova";
                default: return string.Empty;
            }
        }
    }
}
