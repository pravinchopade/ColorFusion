using UnityEngine;
using UnityEditor;
using TMPro;

namespace ColorFusion.Editor
{
    public static class FontAssetHelper
    {
        [MenuItem("ColorFusion/Fonts/Get Display Font")]
        public static TMP_FontAsset GetDisplayFont()
        {
            TMP_FontAsset dynaPuff = GetOrCreateStitchFont("Assets/UI/Fonts/DynaPuff.ttf", "Assets/UI/Fonts/DynaPuff_SDF.asset", "DynaPuff_SDF", 0.04f);
            if (dynaPuff != null) return dynaPuff;

            TMP_FontAsset afacad = GetOrCreateStitchFont("Assets/UI/Fonts/AfacadFlux.ttf", "Assets/UI/Fonts/AfacadFlux_SDF.asset", "AfacadFlux_SDF", 0.03f);
            if (afacad != null) return afacad;

            TMP_FontAsset fredoka = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/Fredoka_SDF.asset");
            if (fredoka != null) ConfigureCleanDefaultMaterial(fredoka);
            return fredoka;
        }

        public static TMP_FontAsset GetToyGameFont() => GetDisplayFont();

        public static TMP_FontAsset GetBodyFont()
        {
            TMP_FontAsset rubik = GetOrCreateStitchFont("Assets/UI/Fonts/Rubik.ttf", "Assets/UI/Fonts/Rubik_SDF.asset", "Rubik_SDF", 0.0f);
            if (rubik != null) return rubik;

            TMP_FontAsset instrument = GetOrCreateStitchFont("Assets/UI/Fonts/InstrumentSans.ttf", "Assets/UI/Fonts/InstrumentSans_SDF.asset", "InstrumentSans_SDF", 0.0f);
            if (instrument != null) return instrument;
            return GetDisplayFont();
        }

        public static TMP_FontAsset GetMonoFont()
        {
            TMP_FontAsset scp = GetOrCreateStitchFont("Assets/UI/Fonts/SourceCodePro.ttf", "Assets/UI/Fonts/SourceCodePro_SDF.asset", "SourceCodePro_SDF", 0.0f);
            if (scp != null) return scp;
            return GetBodyFont();
        }

        private static TMP_FontAsset GetOrCreateStitchFont(string ttfPath, string assetPath, string assetName, float faceDilate)
        {
            TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (fontAsset != null)
            {
                ConfigureCleanDefaultMaterial(fontAsset, faceDilate);
                return fontAsset;
            }

            AssetDatabase.ImportAsset(ttfPath, ImportAssetOptions.ForceUpdate);
            Font font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null) return null;

            fontAsset = TMP_FontAsset.CreateFontAsset(
                font,
                90,
                9,
                UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true
            );
            if (fontAsset == null) return null;

            fontAsset.name = assetName;
            AssetDatabase.CreateAsset(fontAsset, assetPath);
            if (fontAsset.material != null)
            {
                fontAsset.material.name = assetName + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
                ConfigureCleanDefaultMaterial(fontAsset, faceDilate);
            }
            if (fontAsset.atlasTexture != null)
            {
                fontAsset.atlasTexture.name = assetName + " Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            }
            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return fontAsset;
        }

        public static Material GetToyButtonMaterial(TMP_FontAsset fontAsset)
        {
            if (fontAsset == null || fontAsset.material == null) return null;

            string matPath = "Assets/UI/Fonts/Fredoka_ToyButton.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(fontAsset.material);
                mat.name = "Fredoka_ToyButton";
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.SetTexture(ShaderUtilities.ID_MainTex, fontAsset.material.GetTexture(ShaderUtilities.ID_MainTex));
            }

            mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.03f);
            mat.DisableKeyword("OUTLINE_ON");
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0f);
            mat.EnableKeyword("UNDERLAY_ON");
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.30f));
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.0f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.16f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.04f);
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.14f);

            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        public static void ConfigureCleanDefaultMaterial(TMP_FontAsset fontAsset, float faceDilate = 0.02f)
        {
            if (fontAsset == null || fontAsset.material == null) return;
            var mat = fontAsset.material;
            mat.SetFloat(ShaderUtilities.ID_FaceDilate, faceDilate);
            mat.DisableKeyword("OUTLINE_ON");
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0f);
            mat.DisableKeyword("UNDERLAY_ON");
            EditorUtility.SetDirty(mat);
        }
    }
}
