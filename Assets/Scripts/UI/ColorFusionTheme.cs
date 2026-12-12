using System;
using UnityEngine;

namespace ColorFusion.UI
{
    public enum ThemeMode
    {
        System = 0,
        Light = 1,
        Dark = 2
    }

    public enum ThemeRole
    {
        Surface,
        SurfaceDim,
        SurfaceContainerLowest,
        SurfaceContainerLow,
        SurfaceContainer,
        SurfaceContainerHigh,
        SurfaceContainerHighest,
        Primary,
        OnPrimary,
        PrimaryContainer,
        OnPrimaryContainer,
        PrimaryLip,
        PrimaryAction,
        OnPrimaryAction,
        CardSurface,
        CardLip,
        OnSurface,
        OnSurfaceVariant,
        Error,
        ErrorContainer,
        OnErrorContainer,
        InverseSurface,
        InverseOnSurface,
        Scrim,
        Secondary,
        OnSecondary,
        SecondaryContainer,
        OnSecondaryContainer,
        Tertiary,
        OnTertiary,
        TertiaryContainer,
        OnTertiaryContainer,
        Outline,
        OutlineVariant,
        StudioTeal
    }

    /// <summary>
    /// Optional ScriptableObject storing Tactile Paint &amp; Pigment Studio design tokens.
    /// </summary>
    [CreateAssetMenu(fileName = "ColorFusionThemeConfig", menuName = "ColorFusion/Theme Config")]
    public class ColorFusionThemeConfig : ScriptableObject
    {
        [Header("Brand & Pigment Accents")]
        public Color StudioTeal = new Color(0.165f, 0.616f, 0.561f, 1f); // #2A9D8F

        [Header("Light Studio Paper")]
        public Color LightPrimary = new Color(0.733f, 0f, 0.082f, 1f);       // #BB0015
        public Color LightSecondary = new Color(0f, 0.380f, 0.643f, 1f);     // #0061A4
        public Color LightTertiary = new Color(0.478f, 0.329f, 0f, 1f);      // #7A5400
        public Color LightSurface = new Color(1f, 0.973f, 0.969f, 1f);       // #FFF8F7
        public Color LightOnSurface = new Color(0.161f, 0.090f, 0.082f, 1f); // #291715

        [Header("Dark Espresso Studio")]
        public Color DarkPrimary = new Color(1f, 0.706f, 0.675f, 1f);        // #FFB4AC
        public Color DarkSecondary = new Color(0.620f, 0.792f, 1f, 1f);      // #9ECAFF
        public Color DarkTertiary = new Color(1f, 0.729f, 0.212f, 1f);       // #FFBA36
        public Color DarkSurface = new Color(0.122f, 0.059f, 0.051f, 1f);    // #1F0F0D
        public Color DarkOnSurface = new Color(0.992f, 0.859f, 0.843f, 1f);  // #FDDBD7
    }

    /// <summary>
    /// Canonical Tactile Paint &amp; Pigment Studio theme controller for Color Fusion.
    /// Supports System, Light, and Dark appearance modes plus the Tile Symbols colorblind aid.
    /// </summary>
    public static class ColorFusionTheme
    {
        private const string ThemePrefKey = "CF_ThemeMode";
        private const string TileSymbolsPrefKey = "CF_TileSymbols";

        private static bool _initialized;
        private static ThemeMode _mode = ThemeMode.System;
        private static bool _tileSymbolsEnabled = true;

        public static event Action OnThemeChanged;
        public static event Action OnTileSymbolsChanged;

        public static readonly Color StudioTeal = Hex("#2A9D8F");

        public static ThemeMode CurrentMode
        {
            get
            {
                EnsureInitialized();
                return _mode;
            }
        }

        public static bool IsDarkActive
        {
            get
            {
                EnsureInitialized();
                if (_mode == ThemeMode.Dark) return true;
                if (_mode == ThemeMode.Light) return false;
                return IsSystemDarkMode();
            }
        }

        public static bool TileSymbolsEnabled
        {
            get
            {
                EnsureInitialized();
                return _tileSymbolsEnabled;
            }
        }

        private static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            _mode = (ThemeMode)Mathf.Clamp(PlayerPrefs.GetInt(ThemePrefKey, (int)ThemeMode.System), 0, 2);
            _tileSymbolsEnabled = PlayerPrefs.GetInt(TileSymbolsPrefKey, 1) == 1;
        }

        public static void SetThemeMode(ThemeMode mode)
        {
            EnsureInitialized();
            _mode = mode;
            PlayerPrefs.SetInt(ThemePrefKey, (int)mode);
            PlayerPrefs.Save();
            OnThemeChanged?.Invoke();
        }

        public static void SetTileSymbolsEnabled(bool enabled)
        {
            EnsureInitialized();
            if (_tileSymbolsEnabled == enabled) return;
            _tileSymbolsEnabled = enabled;
            PlayerPrefs.SetInt(TileSymbolsPrefKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            OnTileSymbolsChanged?.Invoke();
        }

        public static void NotifyThemeRefresh()
        {
            EnsureInitialized();
            OnThemeChanged?.Invoke();
        }

        private static bool IsSystemDarkMode()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var resources = activity.Call<AndroidJavaObject>("getResources"))
                using (var config = resources.Call<AndroidJavaObject>("getConfiguration"))
                {
                    int uiMode = config.Get<int>("uiMode");
                    const int UI_MODE_NIGHT_MASK = 0x30;
                    const int UI_MODE_NIGHT_YES = 0x20;
                    return (uiMode & UI_MODE_NIGHT_MASK) == UI_MODE_NIGHT_YES;
                }
            }
            catch
            {
                return false;
            }
#else
            return false;
#endif
        }

        public static Color GetColor(ThemeRole role)
        {
            bool dark = IsDarkActive;
            switch (role)
            {
                case ThemeRole.Surface:                 return dark ? Dark.Surface : Light.Surface;
                case ThemeRole.SurfaceDim:              return dark ? Dark.SurfaceDim : Light.SurfaceDim;
                case ThemeRole.SurfaceContainerLowest:  return dark ? Dark.SurfaceContainerLowest : Light.SurfaceContainerLowest;
                case ThemeRole.SurfaceContainerLow:     return dark ? Dark.SurfaceContainerLow : Light.SurfaceContainerLow;
                case ThemeRole.SurfaceContainer:        return dark ? Dark.SurfaceContainer : Light.SurfaceContainer;
                case ThemeRole.SurfaceContainerHigh:    return dark ? Dark.SurfaceContainerHigh : Light.SurfaceContainerHigh;
                case ThemeRole.SurfaceContainerHighest: return dark ? Dark.SurfaceContainerHighest : Light.SurfaceContainerHighest;
                case ThemeRole.Primary:                 return dark ? Dark.Primary : Light.Primary;
                case ThemeRole.OnPrimary:               return dark ? Dark.OnPrimary : Light.OnPrimary;
                case ThemeRole.PrimaryContainer:        return dark ? Dark.PrimaryContainer : Light.PrimaryContainer;
                case ThemeRole.OnPrimaryContainer:      return dark ? Dark.OnPrimaryContainer : Light.OnPrimaryContainer;
                case ThemeRole.PrimaryLip:              return dark ? Dark.PrimaryLip : Light.PrimaryLip;
                case ThemeRole.PrimaryAction:           return dark ? Dark.PrimaryContainer : Light.Primary;
                case ThemeRole.OnPrimaryAction:         return dark ? Dark.OnPrimaryContainer : Light.OnPrimary;
                case ThemeRole.CardSurface:             return dark ? Dark.SurfaceContainer : Light.SurfaceContainerLowest;
                case ThemeRole.CardLip:                 return dark ? Dark.SurfaceContainerHigh : Light.OutlineVariant;
                case ThemeRole.OnSurface:               return dark ? Dark.OnSurface : Light.OnSurface;
                case ThemeRole.OnSurfaceVariant:        return dark ? Dark.OnSurfaceVariant : Light.OnSurfaceVariant;
                case ThemeRole.Error:                   return dark ? Dark.Error : Light.Error;
                case ThemeRole.ErrorContainer:          return dark ? Dark.ErrorContainer : Light.ErrorContainer;
                case ThemeRole.OnErrorContainer:        return dark ? Dark.OnErrorContainer : Light.OnErrorContainer;
                case ThemeRole.InverseSurface:          return dark ? Dark.InverseSurface : Light.InverseSurface;
                case ThemeRole.InverseOnSurface:        return dark ? Dark.InverseOnSurface : Light.InverseOnSurface;
                case ThemeRole.Scrim:                   return dark ? Dark.Scrim : Light.Scrim;
                case ThemeRole.Secondary:               return dark ? Dark.Secondary : Light.Secondary;
                case ThemeRole.OnSecondary:             return dark ? Dark.OnSecondary : Light.OnSecondary;
                case ThemeRole.SecondaryContainer:      return dark ? Dark.SecondaryContainer : Light.SecondaryContainer;
                case ThemeRole.OnSecondaryContainer:    return dark ? Dark.OnSecondaryContainer : Light.OnSecondaryContainer;
                case ThemeRole.Tertiary:                return dark ? Dark.Tertiary : Light.Tertiary;
                case ThemeRole.OnTertiary:              return dark ? Dark.OnTertiary : Light.OnTertiary;
                case ThemeRole.TertiaryContainer:       return dark ? Dark.TertiaryContainer : Light.TertiaryContainer;
                case ThemeRole.OnTertiaryContainer:     return dark ? Dark.OnTertiaryContainer : Light.OnTertiaryContainer;
                case ThemeRole.Outline:                 return dark ? Dark.Outline : Light.Outline;
                case ThemeRole.OutlineVariant:          return dark ? Dark.OutlineVariant : Light.OutlineVariant;
                case ThemeRole.StudioTeal:              return StudioTeal;
                default:                                return dark ? Dark.OnSurface : Light.OnSurface;
            }
        }

        public static class Light
        {
            public static readonly Color Primary = Hex("#BB0015");
            public static readonly Color OnPrimary = Hex("#FFFFFF");
            public static readonly Color PrimaryContainer = Hex("#E31F26");
            public static readonly Color OnPrimaryContainer = Hex("#FFFAFF");
            public static readonly Color PrimaryLip = Hex("#8A000E");

            public static readonly Color Secondary = Hex("#0061A4");
            public static readonly Color OnSecondary = Hex("#FFFFFF");
            public static readonly Color SecondaryContainer = Hex("#64B0FE");
            public static readonly Color OnSecondaryContainer = Hex("#004171");

            public static readonly Color Tertiary = Hex("#7A5400");
            public static readonly Color OnTertiary = Hex("#FFFFFF");
            public static readonly Color TertiaryContainer = Hex("#9A6B00");
            public static readonly Color OnTertiaryContainer = Hex("#FFFAF9");

            public static readonly Color Error = Hex("#BA1A1A");
            public static readonly Color OnError = Hex("#FFFFFF");
            public static readonly Color ErrorContainer = Hex("#FFDAD6");
            public static readonly Color OnErrorContainer = Hex("#93000A");

            public static readonly Color Background = Hex("#FFF8F7");
            public static readonly Color Surface = Hex("#FFF8F7");
            public static readonly Color SurfaceDim = Hex("#F4D2CF");

            public static readonly Color SurfaceContainerLowest = Hex("#FFFFFF");
            public static readonly Color SurfaceContainerLow = Hex("#FFF0EF");
            public static readonly Color SurfaceContainer = Hex("#FFE9E6");
            public static readonly Color SurfaceContainerHigh = Hex("#FFE2DE");
            public static readonly Color SurfaceContainerHighest = Hex("#FDDBD7");

            public static readonly Color OnSurface = Hex("#291715");
            public static readonly Color OnSurfaceVariant = Hex("#5D3F3C");

            public static readonly Color Outline = Hex("#926F6B");
            public static readonly Color OutlineVariant = Hex("#E7BDB8");

            public static readonly Color InverseSurface = Hex("#402B29");
            public static readonly Color InverseOnSurface = Hex("#FFEDEA");
            public static readonly Color InversePrimary = Hex("#FFB4AC");
            public static readonly Color Scrim = new Color(0f, 0f, 0f, 0.60f);
        }

        public static class Dark
        {
            public static readonly Color Primary = Hex("#FFB4AC");
            public static readonly Color OnPrimary = Hex("#690007");
            public static readonly Color PrimaryContainer = Hex("#E31F26");
            public static readonly Color OnPrimaryContainer = Hex("#FFFAFF");
            public static readonly Color PrimaryLip = Hex("#8A000E");

            public static readonly Color Secondary = Hex("#9ECAFF");
            public static readonly Color OnSecondary = Hex("#003258");
            public static readonly Color SecondaryContainer = Hex("#006EB8");
            public static readonly Color OnSecondaryContainer = Hex("#E2EDFF");

            public static readonly Color Tertiary = Hex("#FFBA36");
            public static readonly Color OnTertiary = Hex("#432C00");
            public static readonly Color TertiaryContainer = Hex("#9A6B00");
            public static readonly Color OnTertiaryContainer = Hex("#FFFAF9");

            public static readonly Color Error = Hex("#FFB4AB");
            public static readonly Color OnError = Hex("#690005");
            public static readonly Color ErrorContainer = Hex("#93000A");
            public static readonly Color OnErrorContainer = Hex("#FFDAD6");

            public static readonly Color Background = Hex("#1F0F0D");
            public static readonly Color Surface = Hex("#1F0F0D");
            public static readonly Color SurfaceDim = Hex("#1F0F0D");

            public static readonly Color SurfaceContainerLowest = Hex("#1A0A08");
            public static readonly Color SurfaceContainerLow = Hex("#291715");
            public static readonly Color SurfaceContainer = Hex("#2D1B19");
            public static readonly Color SurfaceContainerHigh = Hex("#392523");
            public static readonly Color SurfaceContainerHighest = Hex("#45302D");

            public static readonly Color OnSurface = Hex("#FDDBD7");
            public static readonly Color OnSurfaceVariant = Hex("#E7BDB8");

            public static readonly Color Outline = Hex("#AD8884");
            public static readonly Color OutlineVariant = Hex("#5D3F3C");

            public static readonly Color InverseSurface = Hex("#FDDBD7");
            public static readonly Color InverseOnSurface = Hex("#402B29");
            public static readonly Color InversePrimary = Hex("#C00016");
            public static readonly Color Scrim = new Color(0f, 0f, 0f, 0.65f);
        }

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
        }
    }
}
