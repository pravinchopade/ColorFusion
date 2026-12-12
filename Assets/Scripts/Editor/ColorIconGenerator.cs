using System;
using System.IO;
using UnityEngine;
using UnityEditor;

namespace ColorFusion.Editor
{
    /// <summary>
    /// Generates crisp procedural 2D sprites for rounded UI rects, radial glow,
    /// and colorblind-friendly geometric tile icons.
    /// </summary>
    public static class ColorIconGenerator
    {
        private const string ResourcesIconsDir = "Assets/Resources/Icons";
        private const string SpritesDir = "Assets/UI/Sprites";
        public const string AppIconPath = "Assets/UI/Icons/ColorFusionAppIcon.png";

        [MenuItem("ColorFusion/Generate Procedural Sprites & Icons")]
        public static void GenerateAll()
        {
            Directory.CreateDirectory(ResourcesIconsDir);
            Directory.CreateDirectory(SpritesDir);
            Directory.CreateDirectory("Assets/UI/Icons");

            GenerateRoundedRect(Path.Combine(SpritesDir, "RoundedRect64.png"), 64, 16);
            GenerateRoundedRect(Path.Combine(SpritesDir, "RoundedRect24.png"), 96, 24);
            GenerateRoundedRect(Path.Combine(SpritesDir, "RoundedRect16.png"), 64, 16);
            GenerateRoundedRect(Path.Combine(SpritesDir, "RoundedRect12.png"), 48, 12);
            GenerateRoundedRect(Path.Combine(SpritesDir, "RoundedRect8.png"), 32, 8);
            GenerateRoundedRect(Path.Combine(SpritesDir, "RoundedRectFull.png"), 64, 31.5f);
            GenerateRadialGlow(Path.Combine(SpritesDir, "RadialGlow128.png"), 128);
            if (!File.Exists(AppIconPath))
            {
                GenerateAppIcon(AppIconPath, 512);
            }

            // Colorblind-friendly geometric icons (128x128 white on transparent, tinted at runtime)
            GenerateCircleIcon(Path.Combine(ResourcesIconsDir, "Geo_Circle.png"), 128);
            GenerateTriangleIcon(Path.Combine(ResourcesIconsDir, "Geo_Triangle.png"), 128);
            GenerateSquareIcon(Path.Combine(ResourcesIconsDir, "Geo_Square.png"), 128);
            GenerateDiamondIcon(Path.Combine(ResourcesIconsDir, "Geo_Diamond.png"), 128);
            GenerateHexagonIcon(Path.Combine(ResourcesIconsDir, "Geo_Hexagon.png"), 128);
            GeneratePlusIcon(Path.Combine(ResourcesIconsDir, "Geo_Plus.png"), 128);
            GenerateSunIcon(Path.Combine(ResourcesIconsDir, "Geo_Sun.png"), 128);
            GenerateLeafIcon(Path.Combine(ResourcesIconsDir, "Geo_Leaf.png"), 128);
            GenerateFlowerIcon(Path.Combine(ResourcesIconsDir, "Geo_Flower.png"), 128);
            GenerateStarIcon(Path.Combine(ResourcesIconsDir, "Geo_Star.png"), 128, 5);
            GenerateStarIcon(Path.Combine(ResourcesIconsDir, "Geo_Prism.png"), 128, 8);

            AssetDatabase.Refresh();

            ConfigureSpriteImporter(Path.Combine(SpritesDir, "RoundedRect64.png"), new Vector4(18, 18, 18, 18));
            ConfigureSpriteImporter(Path.Combine(SpritesDir, "RoundedRect24.png"), new Vector4(26, 26, 26, 26));
            ConfigureSpriteImporter(Path.Combine(SpritesDir, "RoundedRect16.png"), new Vector4(18, 18, 18, 18));
            ConfigureSpriteImporter(Path.Combine(SpritesDir, "RoundedRect12.png"), new Vector4(14, 14, 14, 14));
            ConfigureSpriteImporter(Path.Combine(SpritesDir, "RoundedRect8.png"), new Vector4(10, 10, 10, 10));
            ConfigureSpriteImporter(Path.Combine(SpritesDir, "RoundedRectFull.png"), new Vector4(31, 31, 31, 31));
            ConfigureSpriteImporter(Path.Combine(SpritesDir, "RadialGlow128.png"), Vector4.zero);

            string[] iconFiles = Directory.GetFiles(ResourcesIconsDir, "*.png");
            foreach (string file in iconFiles)
            {
                ConfigureSpriteImporter(file.Replace("\\", "/"), Vector4.zero);
            }

            AssetDatabase.Refresh();
            Debug.Log("[ColorFusion] Procedural sprites and colorblind geometric icons generated.");
        }

        private static void ConfigureSpriteImporter(string assetPath, Vector4 border)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        private static void GenerateRoundedRect(string path, int size, float radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - half) - (half - radius);
                    float py = Mathf.Abs(y + 0.5f - half) - (half - radius);
                    float dist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f))
                                 + Mathf.Min(Mathf.Max(px, py), 0f) - radius;
                    float alpha = Mathf.Clamp01(0.5f - dist);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            SavePng(tex, path);
        }

        private static void GenerateRadialGlow(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - d), 2f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            SavePng(tex, path);
        }

        private static void GenerateCircleIcon(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float outer = size * 0.36f;
            float inner = size * 0.22f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                    float a = Mathf.Clamp01(outer - d) * Mathf.Clamp01(d - inner);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            SavePng(tex, path);
        }

        private static void GenerateTriangleIcon(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size * 0.36f;
            Vector2 c = new Vector2(size * 0.5f, size * 0.46f);
            Vector2 p0 = c + new Vector2(0, r);
            Vector2 p1 = c + new Vector2(-r * 0.866f, -r * 0.5f);
            Vector2 p2 = c + new Vector2(r * 0.866f, -r * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = SdTriangle(new Vector2(x + 0.5f, y + 0.5f), p0, p1, p2);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d) / 5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            SavePng(tex, path);
        }

        private static void GenerateSquareIcon(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float outer = size * 0.30f;
            float inner = size * 0.18f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half);
                    float dy = Mathf.Abs(y + 0.5f - half);
                    float d = Mathf.Max(dx, dy);
                    float a = Mathf.Clamp01(outer - d) * Mathf.Clamp01(d - inner);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            SavePng(tex, path);
        }

        private static void GenerateDiamondIcon(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float outer = size * 0.36f;
            float inner = size * 0.22f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Abs(x + 0.5f - half) + Mathf.Abs(y + 0.5f - half);
                    float a = Mathf.Clamp01(outer - d) * Mathf.Clamp01(d - inner);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            SavePng(tex, path);
        }

        private static void GenerateHexagonIcon(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float outer = size * 0.34f;
            float inner = size * 0.21f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - half);
                    float py = Mathf.Abs(y + 0.5f - half);
                    float d = Mathf.Max(px * 0.866025f + py * 0.5f, py);
                    float a = Mathf.Clamp01(outer - d) * Mathf.Clamp01(d - inner);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            SavePng(tex, path);
        }

        private static void GeneratePlusIcon(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float armLen = size * 0.32f;
            float armThick = size * 0.09f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half);
                    float dy = Mathf.Abs(y + 0.5f - half);
                    bool inH = dx <= armLen && dy <= armThick;
                    bool inV = dy <= armLen && dx <= armThick;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, (inH || inV) ? 1f : 0f));
                }
            }
            SavePng(tex, path);
        }

        private static void GenerateSunIcon(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float rays = size * (0.28f + 0.09f * Mathf.Cos(ang * 8f));
                    float a = Mathf.Clamp01(rays - r);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            SavePng(tex, path);
        }

        private static void GenerateLeafIcon(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - half) / (size * 0.36f);
                    float v = (y + 0.5f - half) / (size * 0.36f);
                    // Rotated vesica piscis
                    float ru = (u + v) * 0.707f;
                    float rv = (-u + v) * 0.707f;
                    float d1 = Mathf.Sqrt((ru - 0.45f) * (ru - 0.45f) + rv * rv);
                    float d2 = Mathf.Sqrt((ru + 0.45f) * (ru + 0.45f) + rv * rv);
                    float a = (d1 < 0.95f && d2 < 0.95f) ? 1f : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            SavePng(tex, path);
        }

        private static void GenerateFlowerIcon(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float petalDist = size * 0.16f;
            float petalR = size * 0.145f;
            float centerR = size * 0.11f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float minD = Vector2.Distance(p, Vector2.zero) - centerR;
                    for (int k = 0; k < 5; k++)
                    {
                        float ang = k * Mathf.PI * 2f / 5f + Mathf.PI * 0.5f;
                        Vector2 pc = new Vector2(Mathf.Cos(ang) * petalDist, Mathf.Sin(ang) * petalDist);
                        minD = Mathf.Min(minD, Vector2.Distance(p, pc) - petalR);
                    }
                    float a = Mathf.Clamp01(0.5f - minD);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            SavePng(tex, path);
        }

        private static void GenerateStarIcon(string path, int size, int points)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx) + Mathf.PI * 0.5f;
                    float wave = Mathf.Abs(Mathf.Cos(ang * points * 0.5f));
                    float starR = size * Mathf.Lerp(0.16f, 0.38f, Mathf.Pow(wave, 2f));
                    float a = Mathf.Clamp01(starR - r);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            SavePng(tex, path);
        }

        private static float SdTriangle(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
        {
            Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
            Vector2 v0 = p - p0, v1 = p - p1, v2 = p - p2;
            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            Vector2 d = Vector2.Min(
                Vector2.Min(
                    new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                    new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
                new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));
            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }

        private static void SavePng(Texture2D tex, string path)
        {
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void GenerateAppIcon(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;

            Color bgDark = new Color(0.059f, 0.090f, 0.165f, 1f);   // #0F172A
            Color bgMid = new Color(0.118f, 0.161f, 0.231f, 1f);    // #1E293B
            Color red = new Color(0.937f, 0.278f, 0.435f, 1f);      // #EF476F
            Color yellow = new Color(1.000f, 0.820f, 0.400f, 1f);   // #FFD166
            Color blue = new Color(0.067f, 0.541f, 0.698f, 1f);     // #118AB2
            Color purple = new Color(0.514f, 0.220f, 0.925f, 1f);   // #8338EC

            float tileOffset = size * 0.19f;
            float tileHalf = size * 0.165f;
            float tileRad = size * 0.055f;

            Vector2 cTL = new Vector2(half - tileOffset, half + tileOffset);
            Vector2 cTR = new Vector2(half + tileOffset, half + tileOffset);
            Vector2 cBL = new Vector2(half - tileOffset, half - tileOffset);
            Vector2 cBR = new Vector2(half + tileOffset, half - tileOffset);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float centerDist = Vector2.Distance(p, new Vector2(half, half)) / (size * 0.7f);
                    Color col = Color.Lerp(bgMid, bgDark, Mathf.Clamp01(centerDist));

                    col = BlendRoundedBox(col, p, cTL, tileHalf, tileRad, red);
                    col = BlendRoundedBox(col, p, cTR, tileHalf, tileRad, yellow);
                    col = BlendRoundedBox(col, p, cBL, tileHalf, tileRad, blue);
                    col = BlendRoundedBox(col, p, cBR, tileHalf, tileRad, purple);

                    // Center glowing Prism badge
                    float d = Vector2.Distance(p, new Vector2(half, half));
                    float glow = Mathf.Pow(Mathf.Clamp01(1f - d / (size * 0.28f)), 2.2f);
                    col = Color.Lerp(col, Color.white, glow * 0.65f);

                    float ang = Mathf.Atan2(p.y - half, p.x - half) + Mathf.PI * 0.5f;
                    float wave = Mathf.Abs(Mathf.Cos(ang * 4f));
                    float starR = size * Mathf.Lerp(0.075f, 0.185f, Mathf.Pow(wave, 2f));
                    float starAlpha = Mathf.Clamp01((starR - d) * 0.5f);
                    col = Color.Lerp(col, Color.white, starAlpha);

                    tex.SetPixel(x, y, col);
                }
            }

            SavePng(tex, path);
        }

        private static Color BlendRoundedBox(Color bg, Vector2 p, Vector2 center, float halfExtent, float radius, Color fill)
        {
            float px = Mathf.Abs(p.x - center.x) - (halfExtent - radius);
            float py = Mathf.Abs(p.y - center.y) - (halfExtent - radius);
            float dist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f))
                         + Mathf.Min(Mathf.Max(px, py), 0f) - radius;
            float alpha = Mathf.Clamp01(0.5f - dist);
            return Color.Lerp(bg, fill, alpha);
        }
    }
}
