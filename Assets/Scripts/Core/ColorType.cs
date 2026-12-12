namespace ColorFusion.Core
{
    public enum ColorTier
    {
        None = 0,
        Primary = 1,
        Secondary = 2,
        Radiant = 3,
        Master = 4,
        Supernova = 5
    }

    public enum ColorType
    {
        None = 0,

        // Tier 1: Primary (spawnable)
        Red = 1,
        Yellow = 2,
        Blue = 3,

        // Tier 2: Secondary
        Orange = 10,
        Green = 11,
        Purple = 12,

        // Tier 3: Radiant
        Gold = 20,
        Emerald = 21,
        Violet = 22,

        // Tier 4: Master Fusion
        Prism = 30,

        // Special trigger (clears 3x3 area on Prism + Prism)
        Supernova = 40
    }
}
