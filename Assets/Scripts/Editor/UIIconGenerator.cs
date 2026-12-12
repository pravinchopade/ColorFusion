using System;
using System.IO;
using UnityEngine;
using UnityEditor;

namespace ColorFusion.Editor
{
    public static class UIIconGenerator
    {
        private const string SpritesDir = "Assets/UI/Sprites";

        [MenuItem("ColorFusion/Generate All UI Sprites & Icons")]
        public static void GenerateAll()
        {
            if (!Directory.Exists(SpritesDir))
            {
                Directory.CreateDirectory(SpritesDir);
            }

            GenerateGearIcon();
            GenerateStarIcon();
            GenerateMusicIcon();
            GenerateSpeakerIcon();
            GenerateHapticsIcon();
            GenerateBellIcon();
            GeneratePlayIcon();
            GenerateMedalIcon();
            GenerateLeafIcon();
            GenerateCollectionIcon();
            GenerateUndoIcon();
            GenerateShuffleIcon();
            GenerateHammerIcon();
            GenerateTrophyIcon();
            GenerateCrownIcon();
            GenerateGooglePlayIcon();
            GenerateGiftIcon();
            GenerateCloseIcon();
            GenerateUserIcon();
            GenerateBackIcon();
            GenerateRefreshIcon();
            GenerateReplayIcon();
            GenerateChevronIcons();
            GenerateCalendarIcon();
            GenerateExploreIcon();
            GenerateInfoIcon();
            GenerateLockIcon();
            GenerateMapIcon();
            GenerateFlameIcon();
            GenerateHistoryIcon();
            GenerateVerifiedIcon();
            GenerateHomeIcon();
            GeneratePaletteIcon();
            GenerateEraserIcon();
            GenerateVisibilityIcon();
            GenerateShieldIcon();
            GenerateMailIcon();
            GenerateArrowOutwardIcon();
            GenerateSpaceBackground();

            AssetDatabase.Refresh();

            // Configure texture importers
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Gear.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Star.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Music.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Sound.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Haptics.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Bell.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Play.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Medal.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Leaf.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Collection.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Undo.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Shuffle.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Hammer.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Trophy.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Crown.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_GooglePlay.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Gift.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Close.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_User.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Back.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Refresh.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Replay.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_ChevronRight.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_ChevronLeft.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Calendar.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Explore.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Info.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Lock.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Map.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Home.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Palette.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Eraser.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Visibility.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Shield.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_Mail.png"));
            ConfigureImporter(Path.Combine(SpritesDir, "Icon_ArrowOutward.png"));

            AssetDatabase.Refresh();
            Debug.Log("[ColorFusion] All High-Quality UI Icons generated successfully!");
        }

        private static void ConfigureImporter(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
        }

        private static void SaveTexture(Texture2D tex, string fileName)
        {
            byte[] bytes = tex.EncodeToPNG();
            string path = Path.Combine(SpritesDir, fileName);
            File.WriteAllBytes(path, bytes);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        // 1. Gear Cog Icon
        private static void GenerateGearIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float outerR = 52f;
            float rootR = 40f;
            float holeR = 18f;
            int teeth = 6;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - center;
                    float dist = p.magnitude;
                    float angle = Mathf.Atan2(p.y, p.x);
                    if (angle < 0) angle += Mathf.PI * 2f;

                    // Tooth wave
                    float toothPattern = Mathf.Cos(angle * teeth);
                    float targetR = Mathf.Lerp(rootR, outerR, Mathf.Clamp01(toothPattern * 3f + 0.5f));

                    float outerAlpha = Mathf.Clamp01(targetR - dist + 0.5f);
                    float innerAlpha = Mathf.Clamp01(dist - holeR + 0.5f);
                    float alpha = Mathf.Clamp01(outerAlpha * innerAlpha);

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Gear.png");
        }

        // 2. Crisp 5-Point Star Icon
        private static void GenerateStarIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f - 2f);
            float rOuter = 52f;
            float rInner = 22f;

            // Precompute 10 vertices of a sharp 5-point star (top point at 90 deg)
            Vector2[] pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = (90f + i * 36f) * Mathf.Deg2Rad;
                float r = (i % 2 == 0) ? rOuter : rInner;
                pts[i] = center + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    // Point-in-polygon + edge distance for crisp anti-aliased 5-point star
                    bool inside = false;
                    float minEdge = 999f;
                    for (int i = 0, j = 9; i < 10; j = i++)
                    {
                        if (((pts[i].y > p.y) != (pts[j].y > p.y)) &&
                            (p.x < (pts[j].x - pts[i].x) * (p.y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x))
                        {
                            inside = !inside;
                        }
                        minEdge = Mathf.Min(minEdge, DistToSegment(p, pts[i], pts[j]));
                    }
                    float signedDist = inside ? minEdge : -minEdge;
                    float alpha = Mathf.Clamp01(signedDist + 0.9f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Star.png");
        }

        // 3. Music Note Icon
        private static void GenerateMusicIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float alpha = 0f;

                    // Note Head: Tilted Oval at (45, 38)
                    Vector2 headCenter = new Vector2(46f, 38f);
                    Vector2 dHead = new Vector2(x - headCenter.x, y - headCenter.y);
                    // rotate by -25 degrees
                    float rotX = dHead.x * 0.906f + dHead.y * 0.422f;
                    float rotY = -dHead.x * 0.422f + dHead.y * 0.906f;
                    float headDist = (rotX * rotX) / (20f * 20f) + (rotY * rotY) / (14f * 14f);
                    if (headDist <= 1.15f)
                    {
                        alpha = Mathf.Max(alpha, Mathf.Clamp01((1.15f - headDist) * 3f));
                    }

                    // Vertical Stem from x = 58..68, y = 38..102
                    if (x >= 58 && x <= 69 && y >= 36 && y <= 104)
                    {
                        alpha = 1f;
                    }

                    // Flag curve from (69, 104) down to (98, 70)
                    if (x >= 68 && x <= 98 && y >= 64 && y <= 104)
                    {
                        float nx = (x - 68f) / 30f;
                        float expectedY = 104f - nx * nx * 38f;
                        float dy = Mathf.Abs(y - expectedY);
                        if (dy <= 8f)
                        {
                            alpha = Mathf.Max(alpha, Mathf.Clamp01((8f - dy) / 2f));
                        }
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Music.png");
        }

        // 4. Speaker Sound Icon
        private static void GenerateSpeakerIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float alpha = 0f;

                    // Speaker Back Box: x=24..46, y=48..80
                    if (x >= 24 && x <= 46 && y >= 48 && y <= 80)
                    {
                        alpha = 1f;
                    }

                    // Speaker Cone: x=46..72, y expands from 48..80 to 28..100
                    if (x >= 46 && x <= 72)
                    {
                        float t = (x - 46f) / 26f;
                        float minY = Mathf.Lerp(48f, 26f, t);
                        float maxY = Mathf.Lerp(80f, 102f, t);
                        if (y >= minY && y <= maxY)
                        {
                            alpha = 1f;
                        }
                    }

                    // Arc 1: radius 32 from (52, 64), angle -45 to +45
                    Vector2 arcCenter = new Vector2(52f, 64f);
                    Vector2 p = new Vector2(x, y) - arcCenter;
                    float dist = p.magnitude;
                    float angleDeg = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;

                    if (Mathf.Abs(angleDeg) <= 45f)
                    {
                        // Inner wave
                        float d1 = Mathf.Abs(dist - 34f);
                        if (d1 <= 4.5f) alpha = Mathf.Max(alpha, Mathf.Clamp01((4.5f - d1) / 1.5f));

                        // Outer wave
                        float d2 = Mathf.Abs(dist - 52f);
                        if (d2 <= 4.5f) alpha = Mathf.Max(alpha, Mathf.Clamp01((4.5f - d2) / 1.5f));
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Sound.png");
        }

        // 5. Haptics / Vibration Icon
        private static void GenerateHapticsIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float alpha = 0f;

                    // Solid filled phone body (Material vibration FILL 1)
                    float dx = Mathf.Abs(x - 64f) - 18f;
                    float dy = Mathf.Abs(y - 64f) - 32f;
                    float phoneDist = Mathf.Max(dx, dy);
                    if (phoneDist <= 1.2f)
                    {
                        alpha = Mathf.Clamp01(1.2f - phoneDist);
                    }

                    // Crisp side vibration bars
                    float bar1 = DistToSegment(new Vector2(x, y), new Vector2(34f, 44f), new Vector2(34f, 84f));
                    float bar2 = DistToSegment(new Vector2(x, y), new Vector2(22f, 52f), new Vector2(22f, 76f));
                    float bar3 = DistToSegment(new Vector2(x, y), new Vector2(94f, 44f), new Vector2(94f, 84f));
                    float bar4 = DistToSegment(new Vector2(x, y), new Vector2(106f, 52f), new Vector2(106f, 76f));
                    float barDist = Mathf.Min(Mathf.Min(bar1, bar2), Mathf.Min(bar3, bar4));
                    alpha = Mathf.Max(alpha, Mathf.Clamp01(4.2f - barDist + 0.8f));

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Haptics.png");
        }

        // 6. Bell Reminder Icon
        private static void GenerateBellIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float alpha = 0f;

                    // Bell body: y=38..94, center x=64
                    if (y >= 38 && y <= 96)
                    {
                        float ny = (y - 38f) / 58f;
                        // Bell flare curve
                        float widthAtY = Mathf.Lerp(38f, 14f, Mathf.Pow(ny, 0.7f));
                        float dx = Mathf.Abs(x - 64f);
                        if (dx <= widthAtY)
                        {
                            alpha = Mathf.Clamp01(widthAtY - dx + 1f);
                        }
                    }

                    // Top Ring: center (64, 98), radius 7
                    Vector2 topCenter = new Vector2(64f, 98f);
                    float distTop = (new Vector2(x, y) - topCenter).magnitude;
                    if (distTop <= 8f) alpha = Mathf.Max(alpha, Mathf.Clamp01(8f - distTop));

                    // Clapper: center (64, 32), radius 7
                    Vector2 clapCenter = new Vector2(64f, 32f);
                    float distClap = (new Vector2(x, y) - clapCenter).magnitude;
                    if (distClap <= 7f) alpha = Mathf.Max(alpha, Mathf.Clamp01(7f - distClap));

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Bell.png");
        }

        // 7. Play Arrow Icon
        private static void GeneratePlayIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float alpha = 0f;
                    // Right-pointing triangle: x=40..94, y=28..100
                    if (x >= 38 && x <= 96)
                    {
                        float nx = (x - 38f) / 58f;
                        float halfH = (1f - nx) * 36f;
                        float dy = Mathf.Abs(y - 64f);
                        if (dy <= halfH)
                        {
                            alpha = Mathf.Clamp01(halfH - dy + 1f);
                        }
                    }
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Play.png");
        }

        // 8. Medal Icon
        private static void GenerateMedalIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 coinCenter = new Vector2(64f, 74f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float alpha = 0f;

                    // Coin circle: radius 34
                    float dist = (new Vector2(x, y) - coinCenter).magnitude;
                    if (dist <= 35f)
                    {
                        alpha = Mathf.Clamp01(35f - dist);
                    }

                    // Ribbon tails hanging down (y=16..54)
                    if (y <= 54 && y >= 18)
                    {
                        // Left ribbon: x=40..56
                        if (x >= 40 && x <= 56) alpha = Mathf.Max(alpha, 1f);
                        // Right ribbon: x=72..88
                        if (x >= 72 && x <= 88) alpha = Mathf.Max(alpha, 1f);
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Medal.png");
        }

        // 9. Leaf Garden Icon
        private static void GenerateLeafIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float alpha = 0f;
                    // Leaf shape tilted from (30, 30) to (98, 98)
                    Vector2 p = new Vector2(x - 64f, y - 64f);
                    // Rotate 45 degrees
                    float rx = (p.x + p.y) * 0.707f;
                    float ry = (-p.x + p.y) * 0.707f;

                    if (rx >= -42f && rx <= 42f)
                    {
                        float leafW = (1f - (rx * rx) / (44f * 44f)) * 26f;
                        float dy = Mathf.Abs(ry);
                        if (dy <= leafW)
                        {
                            alpha = Mathf.Clamp01(leafW - dy + 1f);
                        }
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Leaf.png");
        }

        // 10. Collection / Book Icon
        private static void GenerateCollectionIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float alpha = 0f;

                    // Book cover: x=34..94, y=30..98
                    float dx = Mathf.Abs(x - 64f) - 26f;
                    float dy = Mathf.Abs(y - 64f) - 30f;
                    float d = Mathf.Max(dx, dy);
                    if (d <= 0f)
                    {
                        // Spine groove at center x=64
                        if (Mathf.Abs(x - 64f) >= 3f) alpha = 1f;
                        else alpha = 0.3f;
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Collection.png");
        }

        // 11. Undo / Rewind Loop Icon
        private static void GenerateUndoIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(64f, 60f);
            float radius = 32f;
            float thickness = 10f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float alpha = 0f;
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - center;
                    float dist = p.magnitude;
                    float angle = Mathf.Atan2(p.y, p.x); // -PI to PI

                    // Circular arc from -50 deg to +150 deg (leaving top-left open for arrowhead)
                    if (dist >= radius - thickness * 0.5f && dist <= radius + thickness * 0.5f)
                    {
                        if (angle > -0.9f && angle < 2.5f)
                        {
                            float radDist = Mathf.Abs(dist - radius);
                            alpha = Mathf.Clamp01(thickness * 0.5f - radDist + 0.5f);
                        }
                    }

                    // Arrowhead pointing down-left at top tip (around x=40, y=86)
                    Vector2 tip = new Vector2(36f, 84f);
                    Vector2 pTip = new Vector2(x + 0.5f, y + 0.5f) - tip;
                    // rotate by ~30 deg
                    float ax = pTip.x * 0.866f - pTip.y * 0.5f;
                    float ay = pTip.x * 0.5f + pTip.y * 0.866f;
                    // triangle pointing left
                    if (ax >= -14f && ax <= 8f && Mathf.Abs(ay) <= (ax + 14f) * 0.8f)
                    {
                        alpha = Mathf.Max(alpha, 1f);
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Undo.png");
        }

        // 12. Shuffle / Crossing Arrows Icon
        private static void GenerateShuffleIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float alpha = 0f;

                    // Line 1: from (26, 88) crossing down to (92, 40)
                    float t = Mathf.Clamp01((x - 26f) / 66f);
                    float y1 = Mathf.Lerp(88f, 40f, t * t * (3f - 2f * t)); // smoothstep curve
                    float d1 = Mathf.Abs(y - y1);
                    if (x >= 24 && x <= 92 && d1 <= 5.5f)
                    {
                        alpha = Mathf.Max(alpha, Mathf.Clamp01(5.5f - d1 + 0.5f));
                    }

                    // Line 2: from (26, 40) crossing up to (92, 88)
                    float y2 = Mathf.Lerp(40f, 88f, t * t * (3f - 2f * t));
                    float d2 = Mathf.Abs(y - y2);
                    // gap in the middle so lines cross cleanly
                    bool isGap = (x >= 54 && x <= 64 && Mathf.Abs(y - 64f) <= 10f);
                    if (x >= 24 && x <= 92 && d2 <= 5.5f && !isGap)
                    {
                        alpha = Mathf.Max(alpha, Mathf.Clamp01(5.5f - d2 + 0.5f));
                    }

                    // Arrowhead 1 at (92, 40) pointing right
                    Vector2 tip1 = new Vector2(92f, 40f);
                    Vector2 dArrow1 = new Vector2(x - tip1.x, y - tip1.y);
                    if (dArrow1.x >= -12f && dArrow1.x <= 10f && Mathf.Abs(dArrow1.y) <= (10f - dArrow1.x) * 0.7f)
                    {
                        alpha = Mathf.Max(alpha, 1f);
                    }

                    // Arrowhead 2 at (92, 88) pointing right
                    Vector2 tip2 = new Vector2(92f, 88f);
                    Vector2 dArrow2 = new Vector2(x - tip2.x, y - tip2.y);
                    if (dArrow2.x >= -12f && dArrow2.x <= 10f && Mathf.Abs(dArrow2.y) <= (10f - dArrow2.x) * 0.7f)
                    {
                        alpha = Mathf.Max(alpha, 1f);
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Shuffle.png");
        }

        // 13. Hammer / Garden Mallet Icon
        private static void GenerateHammerIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float alpha = 0f;

                    // Rotate coordinates by 45 degrees around center (64, 64)
                    Vector2 p = new Vector2(x - 64f, y - 64f);
                    float rx = (p.x + p.y) * 0.707f;
                    float ry = (-p.x + p.y) * 0.707f;

                    // Handle: along rx axis, rx in [-38..18], ry in [-5..5]
                    if (rx >= -38f && rx <= 18f && Mathf.Abs(ry) <= 5.5f)
                    {
                        alpha = Mathf.Max(alpha, Mathf.Clamp01(5.5f - Mathf.Abs(ry) + 0.5f));
                    }

                    // Hammer Head: centered around rx = 24, spanning ry in [-26..26], rx in [16..32]
                    float dxHead = Mathf.Abs(rx - 24f) - 8f;
                    float dyHead = Mathf.Abs(ry) - 24f;
                    float dHead = Mathf.Max(dxHead, dyHead);
                    if (dHead <= 0f)
                    {
                        alpha = Mathf.Max(alpha, 1f);
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Hammer.png");
        }

        // 14. Deep Space Micro-Star Background (Matches User Reference 1)
        private static void GenerateSpaceBackground()
        {
            int w = 540;
            int h = 960;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);

            Color topColor = new Color(0.024f, 0.039f, 0.086f, 1f); // #060A16
            Color bottomColor = new Color(0.040f, 0.098f, 0.184f, 1f); // #0A192F

            for (int y = 0; y < h; y++)
            {
                float t = (float)y / h;
                Color rowColor = Color.Lerp(bottomColor, topColor, t);
                for (int x = 0; x < w; x++)
                {
                    tex.SetPixel(x, y, rowColor);
                }
            }

            var rng = new System.Random(1337);
            int starCount = 240;
            for (int i = 0; i < starCount; i++)
            {
                int sx = rng.Next(4, w - 4);
                int sy = rng.Next(4, h - 4);
                float brightness = (float)rng.NextDouble() * 0.55f + 0.25f;
                Color starColor = new Color(brightness, brightness * 0.98f, brightness * 1.05f);

                Color current = tex.GetPixel(sx, sy);
                tex.SetPixel(sx, sy, Color.Lerp(current, starColor, brightness));

                if (rng.NextDouble() < 0.25)
                {
                    tex.SetPixel(sx + 1, sy, Color.Lerp(tex.GetPixel(sx + 1, sy), starColor, brightness * 0.5f));
                    tex.SetPixel(sx, sy + 1, Color.Lerp(tex.GetPixel(sx, sy + 1), starColor, brightness * 0.5f));
                }
            }

            tex.Apply();
            byte[] bytes = tex.EncodeToJPG(94);
            string bgDir = "Assets/UI/Backgrounds";
            if (!Directory.Exists(bgDir)) Directory.CreateDirectory(bgDir);
            File.WriteAllBytes(Path.Combine(bgDir, "ColorFusionMenuBg.jpg"), bytes);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        // 14. Trophy Icon
        private static void GenerateTrophyIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, Color.clear);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - 64f) / 64f;
                    float ny = (y - 64f) / 64f;

                    // Cup body (parabolic bowl from y=0 to y=0.55)
                    bool inCup = (ny >= -0.05f && ny <= 0.55f && Mathf.Abs(nx) <= (0.45f - (0.55f - ny) * (0.55f - ny) * 0.45f));
                    // Cup rim
                    bool inRim = (ny >= 0.50f && ny <= 0.60f && Mathf.Abs(nx) <= 0.50f);
                    // Stem (y = -0.35 to -0.05)
                    bool inStem = (ny >= -0.38f && ny <= -0.05f && Mathf.Abs(nx) <= 0.11f);
                    // Base pedestal (y = -0.58 to -0.38)
                    bool inBase = (ny >= -0.58f && ny <= -0.38f && Mathf.Abs(nx) <= (0.42f - (ny + 0.58f) * 0.35f));

                    // Handles (left and right curved loops)
                    float distL = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.44f, 0.28f));
                    bool inHandleL = (distL >= 0.16f && distL <= 0.26f && nx <= -0.25f && ny >= 0.05f && ny <= 0.50f);
                    float distR = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.44f, 0.28f));
                    bool inHandleR = (distR >= 0.16f && distR <= 0.26f && nx >= 0.25f && ny >= 0.05f && ny <= 0.50f);

                    if (inCup || inRim || inStem || inBase || inHandleL || inHandleR)
                    {
                        tex.SetPixel(x, y, Color.white);
                    }
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Trophy.png");
        }

        // 15. Crown Icon
        private static void GenerateCrownIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, Color.clear);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - 64f) / 64f;
                    float ny = (y - 64f) / 64f;

                    // Base band
                    bool inBase = (ny >= -0.42f && ny <= -0.22f && Mathf.Abs(nx) <= 0.52f);
                    // 3 spikes (left peak at nx=-0.42, center at nx=0, right at nx=0.42)
                    bool inCenterPeak = (ny >= -0.22f && ny <= 0.50f && Mathf.Abs(nx) <= (0.50f - ny) * 0.38f);
                    bool inLeftPeak = (ny >= -0.22f && ny <= 0.36f && Mathf.Abs(nx + 0.40f) <= (0.36f - ny) * 0.35f);
                    bool inRightPeak = (ny >= -0.22f && ny <= 0.36f && Mathf.Abs(nx - 0.40f) <= (0.36f - ny) * 0.35f);
                    // Jewels on peaks
                    bool inCenterJewel = Vector2.Distance(new Vector2(nx, ny), new Vector2(0f, 0.50f)) <= 0.08f;
                    bool inLeftJewel = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.40f, 0.36f)) <= 0.07f;
                    bool inRightJewel = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.40f, 0.36f)) <= 0.07f;

                    if (inBase || inCenterPeak || inLeftPeak || inRightPeak || inCenterJewel || inLeftJewel || inRightJewel)
                    {
                        tex.SetPixel(x, y, Color.white);
                    }
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Crown.png");
        }

        // 16. Google Play Games Controller Icon
        private static void GenerateGooglePlayIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, Color.clear);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - 64f) / 64f;
                    float ny = (y - 64f) / 64f;

                    // Gamepad body (rounded capsule/lozenge shape)
                    float distL = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.35f, -0.05f));
                    float distR = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.35f, -0.05f));
                    bool inBody = (distL <= 0.36f || distR <= 0.36f || (Mathf.Abs(nx) <= 0.35f && ny >= -0.26f && ny <= 0.30f));

                    // D-pad cross cutouts / shapes on left
                    bool inDpadH = (nx >= -0.52f && nx <= -0.22f && Mathf.Abs(ny + 0.05f) <= 0.05f);
                    bool inDpadV = (Mathf.Abs(nx + 0.37f) <= 0.05f && ny >= -0.20f && ny <= 0.10f);

                    // Action buttons cutouts on right
                    bool inBtn1 = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.37f, 0.08f)) <= 0.05f;
                    bool inBtn2 = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.37f, -0.18f)) <= 0.05f;
                    bool inBtn3 = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.24f, -0.05f)) <= 0.05f;
                    bool inBtn4 = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.50f, -0.05f)) <= 0.05f;

                    if (inBody)
                    {
                        if (inDpadH || inDpadV || inBtn1 || inBtn2 || inBtn3 || inBtn4)
                            tex.SetPixel(x, y, new Color(0.15f, 0.15f, 0.15f, 0.9f));
                        else
                            tex.SetPixel(x, y, Color.white);
                    }
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_GooglePlay.png");
        }

        // 17. Gift Icon
        private static void GenerateGiftIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, Color.clear);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - 64f) / 64f;
                    float ny = (y - 64f) / 64f;

                    // Box body
                    bool inBox = (ny >= -0.52f && ny <= 0.05f && Mathf.Abs(nx) <= 0.44f);
                    // Box lid
                    bool inLid = (ny >= 0.05f && ny <= 0.22f && Mathf.Abs(nx) <= 0.50f);
                    // Ribbon cross (vertical)
                    bool inRibbonV = (Mathf.Abs(nx) <= 0.07f && ny >= -0.52f && ny <= 0.22f);
                    // Ribbon cross (horizontal)
                    bool inRibbonH = (ny >= -0.26f && ny <= -0.14f && Mathf.Abs(nx) <= 0.44f);

                    // Bow loops on top
                    float bowDistL = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.16f, 0.35f));
                    bool inBowL = (bowDistL >= 0.08f && bowDistL <= 0.16f && nx <= 0.05f);
                    float bowDistR = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.16f, 0.35f));
                    bool inBowR = (bowDistR >= 0.08f && bowDistR <= 0.16f && nx >= -0.05f);

                    if (inBox || inLid || inBowL || inBowR)
                    {
                        if (inRibbonV || inRibbonH)
                            tex.SetPixel(x, y, new Color(0.95f, 0.95f, 0.95f, 1f));
                        else
                            tex.SetPixel(x, y, Color.white);
                    }
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Gift.png");
        }

        // 18. Close 'X' Icon
        private static void GenerateCloseIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, Color.clear);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - 64f) / 64f;
                    float ny = (y - 64f) / 64f;

                    float d1 = Mathf.Abs(nx - ny) / 1.414f;
                    float d2 = Mathf.Abs(nx + ny) / 1.414f;

                    if ((d1 <= 0.10f || d2 <= 0.10f) && Mathf.Abs(nx) <= 0.44f && Mathf.Abs(ny) <= 0.44f)
                    {
                        tex.SetPixel(x, y, Color.white);
                    }
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Close.png");
        }

        // 19. User / Player Profile Silhouette Icon (Head + Shoulders)
        private static void GenerateUserIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            Vector2 headCenter = new Vector2(64f, 86f);
            float headR = 20f;
            Vector2 bodyCenter = new Vector2(64f, 24f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float alpha = 0f;

                    // Head circle
                    float headDist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), headCenter);
                    alpha = Mathf.Max(alpha, Mathf.Clamp01(headR - headDist + 0.8f));

                    // Rounded shoulders (upper half-ellipse above y = 24)
                    if (y >= 24 && y <= 62)
                    {
                        float dx = (x + 0.5f - bodyCenter.x) / 38f;
                        float dy = (y + 0.5f - bodyCenter.y) / 34f;
                        float ellDist = Mathf.Sqrt(dx * dx + dy * dy);
                        float ellAlpha = Mathf.Clamp01((1f - ellDist) * 20f);
                        float bottomFade = Mathf.Clamp01((y - 23f) * 0.5f);
                        alpha = Mathf.Max(alpha, ellAlpha * bottomFade);
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_User.png");
        }

        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }

        // 20. Back Arrow Icon
        private static void GenerateBackIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = 5.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d1 = DistToSegment(p, new Vector2(30f, 64f), new Vector2(98f, 64f));
                    float d2 = DistToSegment(p, new Vector2(30f, 64f), new Vector2(60f, 94f));
                    float d3 = DistToSegment(p, new Vector2(30f, 64f), new Vector2(60f, 34f));
                    float d = Mathf.Min(d1, Mathf.Min(d2, d3));
                    float a = Mathf.Clamp01(r - d + 0.8f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Back.png");
        }

        // 21. Refresh Circular Arrow Icon
        private static void GenerateRefreshIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(64f, 64f);
            float radius = 34f;
            float thickness = 5.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    Vector2 dp = p - c;
                    float dist = dp.magnitude;
                    float angle = Mathf.Atan2(dp.y, dp.x) * Mathf.Rad2Deg; // -180..180
                    if (angle < 0) angle += 360f;
                    // Arc from 35 deg to 315 deg
                    bool inArc = angle >= 35f && angle <= 325f;
                    float ringDist = inArc ? Mathf.Abs(dist - radius) : 999f;
                    // Arrowhead near 35 deg (top-right)
                    Vector2 tip = c + new Vector2(Mathf.Cos(32f * Mathf.Deg2Rad), Mathf.Sin(32f * Mathf.Deg2Rad)) * radius;
                    float ah1 = DistToSegment(p, tip, tip + new Vector2(-16f, 6f));
                    float ah2 = DistToSegment(p, tip, tip + new Vector2(-2f, 18f));
                    float d = Mathf.Min(ringDist, Mathf.Min(ah1, ah2));
                    float a = Mathf.Clamp01(thickness - d + 0.8f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Refresh.png");
        }

        // 21B. Replay Icon (Material Symbols 'replay': counter-clockwise circular arrow)
        private static void GenerateReplayIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(64f, 64f);
            float radius = 34f;
            float thickness = 5.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    Vector2 dp = p - c;
                    float dist = dp.magnitude;
                    float angle = Mathf.Atan2(dp.y, dp.x) * Mathf.Rad2Deg; // -180..180
                    if (angle < 0) angle += 360f;
                    // Counter-clockwise arc from 135 deg around to 45 deg (gap at top-left 45..135)
                    bool inArc = (angle >= 135f || angle <= 45f);
                    float ringDist = inArc ? Mathf.Abs(dist - radius) : 999f;
                    // Arrowhead at 135 deg pointing counter-clockwise (down-left)
                    Vector2 tip = c + new Vector2(Mathf.Cos(135f * Mathf.Deg2Rad), Mathf.Sin(135f * Mathf.Deg2Rad)) * radius;
                    float ah1 = DistToSegment(p, tip, tip + new Vector2(18f, 4f));
                    float ah2 = DistToSegment(p, tip, tip + new Vector2(2f, -18f));
                    float d = Mathf.Min(ringDist, Mathf.Min(ah1, ah2));
                    float a = Mathf.Clamp01(thickness - d + 0.8f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Replay.png");
        }

        // 22. Chevron Left & Right Icons
        private static void GenerateChevronIcons()
        {
            int size = 128;
            float r = 5.5f;
            var texR = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var texL = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dR = Mathf.Min(
                        DistToSegment(p, new Vector2(48f, 94f), new Vector2(80f, 64f)),
                        DistToSegment(p, new Vector2(80f, 64f), new Vector2(48f, 34f)));
                    texR.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - dR + 0.8f)));

                    float dL = Mathf.Min(
                        DistToSegment(p, new Vector2(80f, 94f), new Vector2(48f, 64f)),
                        DistToSegment(p, new Vector2(48f, 64f), new Vector2(80f, 34f)));
                    texL.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - dL + 0.8f)));
                }
            }
            texR.Apply();
            texL.Apply();
            SaveTexture(texR, "Icon_ChevronRight.png");
            SaveTexture(texL, "Icon_ChevronLeft.png");
        }

        // 23. Calendar Icon
        private static void GenerateCalendarIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - 64f) / 64f;
                    float ny = (y - 64f) / 64f;
                    bool outer = Mathf.Abs(nx) <= 0.56f && ny >= -0.56f && ny <= 0.44f;
                    bool inner = Mathf.Abs(nx) <= 0.42f && ny >= -0.42f && ny <= 0.14f;
                    bool ringL = Mathf.Abs(nx + 0.26f) <= 0.06f && ny >= 0.38f && ny <= 0.62f;
                    bool ringR = Mathf.Abs(nx - 0.26f) <= 0.06f && ny >= 0.38f && ny <= 0.62f;
                    bool dot1 = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.22f, -0.06f)) <= 0.07f;
                    bool dot2 = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.0f, -0.06f)) <= 0.07f;
                    bool dot3 = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.22f, -0.06f)) <= 0.07f;
                    bool dot4 = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.22f, -0.26f)) <= 0.07f;
                    bool dot5 = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.0f, -0.26f)) <= 0.07f;
                    bool fill = (outer && !inner) || ringL || ringR || dot1 || dot2 || dot3 || dot4 || dot5;
                    tex.SetPixel(x, y, fill ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Calendar.png");
        }

        // 24. Explore Compass Icon
        private static void GenerateExploreIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(64f, 64f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dist = Vector2.Distance(p, c);
                    float ring = Mathf.Abs(dist - 40f);
                    float a = Mathf.Clamp01(5.5f - ring + 0.8f);
                    // Diamond needle tilted 45 deg
                    Vector2 d = p - c;
                    float u = (d.x + d.y) * 0.7071f;
                    float v = (-d.x + d.y) * 0.7071f;
                    bool inNeedle = Mathf.Abs(v) <= (24f - Mathf.Abs(u)) * 0.42f && Mathf.Abs(u) <= 24f;
                    if (inNeedle) a = 1f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Explore.png");
        }

        // 25. Info Circle-i Icon
        private static void GenerateInfoIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(64f, 64f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float ring = Mathf.Abs(Vector2.Distance(p, c) - 40f);
                    float a = Mathf.Clamp01(5f - ring + 0.8f);
                    float dot = Vector2.Distance(p, new Vector2(64f, 84f));
                    a = Mathf.Max(a, Mathf.Clamp01(6f - dot + 0.8f));
                    float stem = DistToSegment(p, new Vector2(64f, 40f), new Vector2(64f, 68f));
                    a = Mathf.Max(a, Mathf.Clamp01(5f - stem + 0.8f));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Info.png");
        }

        // 26. Padlock Icon
        private static void GenerateLockIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    // Rounded body: x in [30, 98], y in [20, 70]
                    float bodyDx = Mathf.Max(0f, Mathf.Abs(p.x - 64f) - 26f);
                    float bodyDy = Mathf.Max(0f, Mathf.Abs(p.y - 45f) - 18f);
                    float bodyDist = Mathf.Sqrt(bodyDx * bodyDx + bodyDy * bodyDy) - 8f;
                    float bodyA = Mathf.Clamp01(0.8f - bodyDist);

                    // Keyhole cutout
                    float khCircle = Vector2.Distance(p, new Vector2(64f, 49f)) - 6.5f;
                    float khStem = DistToSegment(p, new Vector2(64f, 34f), new Vector2(64f, 49f)) - 3.5f;
                    float khA = Mathf.Clamp01(0.8f - Mathf.Min(khCircle, khStem));
                    bodyA = Mathf.Max(0f, bodyA - khA);

                    // Shackle arch centered at (64, 70), radius 20, thickness 8, top half (y >= 70)
                    float shackleR = Vector2.Distance(p, new Vector2(64f, 78f));
                    float shackleRing = Mathf.Abs(shackleR - 20f) - 4.5f;
                    float shackleA = p.y >= 78f ? Mathf.Clamp01(0.8f - shackleRing) : 0f;
                    float legL = DistToSegment(p, new Vector2(44f, 68f), new Vector2(44f, 78f)) - 4.5f;
                    float legR = DistToSegment(p, new Vector2(84f, 68f), new Vector2(84f, 78f)) - 4.5f;
                    shackleA = Mathf.Max(shackleA, Mathf.Clamp01(0.8f - Mathf.Min(legL, legR)));

                    float a = Mathf.Max(bodyA, shackleA);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Lock.png");
        }

        // 27. Folded Map Icon
        private static void GenerateMapIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - 64f) / 44f; // [-1, 1]
                    float ny = (y + 0.5f - 64f) / 40f; // [-1, 1]
                    float a = 0f;
                    if (Mathf.Abs(nx) <= 1f)
                    {
                        // 3-panel folded map zig-zag y offset
                        float offset = 0f;
                        if (nx < -0.333f) offset = (nx + 0.667f) * 0.28f;
                        else if (nx < 0.333f) offset = -nx * 0.28f;
                        else offset = (nx - 0.667f) * 0.28f;

                        float top = 0.72f + offset;
                        float bot = -0.72f + offset;
                        if (ny >= bot && ny <= top)
                        {
                            // Clean Material-style fold creases
                            bool crease1 = Mathf.Abs(nx + 0.333f) < 0.06f;
                            bool crease2 = Mathf.Abs(nx - 0.333f) < 0.06f;
                            a = (crease1 || crease2) ? 0f : 1f;
                        }
                    }
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Map.png");
        }

        // 28. Flame Icon (3-tongue local_fire_department silhouette for Daily Hub Streak)
        private static void GenerateFlameIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - 64f) / 40f; // -1..1
                    float ny = (y + 0.5f - 60f) / 48f; // -1 bottom..+1 top
                    float a = 0f;

                    // Base rounded bowl + main tall flame (slightly curved tip)
                    float bowlDist = Mathf.Sqrt(nx * nx + Mathf.Pow((ny + 0.35f) * 1.15f, 2f));
                    bool inBowl = bowlDist <= 0.72f && ny >= -0.98f;

                    float mainA = 0f;
                    if (ny >= -0.85f && ny <= 1.0f)
                    {
                        float t = (ny + 0.85f) / 1.85f; // 0..1
                        float centerX = Mathf.Sin(t * Mathf.PI) * 0.14f - 0.04f;
                        float halfW = (1f - t) * 0.72f * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(t * 0.85f + 0.15f) * Mathf.PI), 0.35f);
                        float d = Mathf.Abs(nx - centerX) - halfW;
                        mainA = Mathf.Clamp01(-d * 16f);
                    }

                    // Left secondary tongue
                    float leftA = 0f;
                    if (ny >= -0.5f && ny <= 0.45f)
                    {
                        float t = (ny + 0.5f) / 0.95f;
                        float cx = -0.36f - t * 0.12f;
                        float hw = Mathf.Sin(t * Mathf.PI) * 0.24f;
                        leftA = Mathf.Clamp01((hw - Mathf.Abs(nx - cx)) * 16f);
                    }

                    // Right secondary tongue
                    float rightA = 0f;
                    if (ny >= -0.5f && ny <= 0.35f)
                    {
                        float t = (ny + 0.5f) / 0.85f;
                        float cx = 0.34f + t * 0.10f;
                        float hw = Mathf.Sin(t * Mathf.PI) * 0.22f;
                        rightA = Mathf.Clamp01((hw - Mathf.Abs(nx - cx)) * 16f);
                    }

                    a = Mathf.Max(inBowl ? Mathf.Clamp01((0.72f - bowlDist) * 16f) : 0f, Mathf.Max(mainA, Mathf.Max(leftA, rightA)));

                    // Inner flame cutout near bottom center
                    if (ny >= -0.78f && ny <= 0.15f)
                    {
                        float it = (ny + 0.78f) / 0.93f;
                        float icx = 0.02f;
                        float ihw = Mathf.Sin(Mathf.Pow(it, 0.7f) * Mathf.PI) * 0.28f;
                        float id = Mathf.Abs(nx - icx) - ihw;
                        if (id < 0.06f)
                        {
                            a *= Mathf.Clamp01((id + 0.06f) * 14f);
                        }
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Flame.png");
        }

        // 29. History Icon (counter-clockwise clock arrow for Past Days)
        private static void GenerateHistoryIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(66f, 64f);
            float radius = 34f;
            float thickness = 5.2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    Vector2 dp = p - c;
                    float dist = dp.magnitude;
                    float angle = Mathf.Atan2(dp.y, dp.x) * Mathf.Rad2Deg;
                    if (angle < 0) angle += 360f;
                    // Arc from 150 deg counter-clockwise? Actually open at bottom-left 185..245
                    bool inArc = (angle <= 155f || angle >= 225f);
                    float ringDist = inArc ? Mathf.Abs(dist - radius) : 999f;
                    // Arrowhead at 155 deg pointing down-left
                    Vector2 tip = c + new Vector2(Mathf.Cos(155f * Mathf.Deg2Rad), Mathf.Sin(155f * Mathf.Deg2Rad)) * radius;
                    float ah1 = DistToSegment(p, tip, tip + new Vector2(16f, 6f));
                    float ah2 = DistToSegment(p, tip, tip + new Vector2(4f, -16f));
                    // Clock hands
                    float h1 = DistToSegment(p, c, c + new Vector2(0f, 18f));
                    float h2 = DistToSegment(p, c, c + new Vector2(14f, -10f));
                    float d = Mathf.Min(ringDist, Mathf.Min(Mathf.Min(ah1, ah2), Mathf.Min(h1, h2)));
                    float a = Mathf.Clamp01(thickness - d + 0.8f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_History.png");
        }

        // 30. Verified Badge Icon (circle with crisp checkmark)
        private static void GenerateVerifiedIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(64f, 64f);
            float outerR = 46f;
            Vector2 p1 = new Vector2(44f, 64f);
            Vector2 p2 = new Vector2(58f, 49f);
            Vector2 p3 = new Vector2(86f, 79f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dist = (p - c).magnitude;
                    float circleAlpha = Mathf.Clamp01(outerR - dist + 1.0f);
                    float checkDist = Mathf.Min(DistToSegment(p, p1, p2), DistToSegment(p, p2, p3));
                    float checkCut = Mathf.Clamp01((checkDist - 4.2f) + 0.8f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, circleAlpha * checkCut));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Verified.png");
        }

        // 31. Home Icon (Play Dock Tab)
        private static void GenerateHomeIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float roof = Mathf.Min(DistToSegment(new Vector2(px, py), new Vector2(22, 64), new Vector2(64, 102)),
                                           DistToSegment(new Vector2(px, py), new Vector2(64, 102), new Vector2(106, 64)));
                    bool inBody = px >= 32 && px <= 96 && py >= 24 && py <= 68;
                    bool inDoor = px >= 53 && px <= 75 && py >= 24 && py <= 52;
                    bool inRoofTri = py >= 64 && py <= 96 && Mathf.Abs(px - 64f) <= (96f - py) * 1.15f;
                    float bodyA = (inBody && !inDoor) || inRoofTri ? 1f : 0f;
                    float edgeA = Mathf.Clamp01(5.0f - roof + 0.8f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Max(bodyA, edgeA)));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Home.png");
        }

        // 32. Palette Icon (Mix Guide Dock Tab)
        private static void GeneratePaletteIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(64f, 64f);
            Vector2[] dots = {
                new Vector2(46f, 78f), new Vector2(68f, 84f),
                new Vector2(84f, 68f), new Vector2(42f, 54f)
            };
            Vector2 thumbHole = new Vector2(74f, 42f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = Vector2.Distance(p, c);
                    bool cutCorner = p.x > 64f && p.y < 52f && Vector2.Distance(p, new Vector2(86f, 38f)) < 20f;
                    float alpha = Mathf.Clamp01(44f - d + 1.0f);
                    if (cutCorner) alpha = 0f;
                    float hole = Vector2.Distance(p, thumbHole);
                    if (hole < 10f) alpha = 0f;
                    for (int i = 0; i < dots.Length; i++)
                    {
                        if (Vector2.Distance(p, dots[i]) < 7.5f) alpha = 0f;
                    }
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Palette.png");
        }

        // 33. Eraser Icon (Bleach ink_eraser)
        private static void GenerateEraserIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    Vector2 d = p - new Vector2(64f, 68f);
                    float rx = (d.x + d.y) * 0.7071f;
                    float ry = (-d.x + d.y) * 0.7071f;
                    bool inBlock = Mathf.Abs(rx) <= 28f && Mathf.Abs(ry) <= 17f;
                    float line = DistToSegment(p, new Vector2(26f, 28f), new Vector2(102f, 28f));
                    float divider = DistToSegment(p, new Vector2(56f, 52f), new Vector2(72f, 84f));
                    float a = inBlock ? 1f : 0f;
                    if (divider < 3f && inBlock) a = 0.25f;
                    a = Mathf.Max(a, Mathf.Clamp01(4.2f - line + 0.8f));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Eraser.png");
        }

        // 34. Visibility Eye Icon (Tile Symbols toggle)
        private static void GenerateVisibilityIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(64f, 64f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dx = (p.x - 64f) / 46f;
                    float curveY = (1f - dx * dx) * 26f;
                    float dy = Mathf.Abs(p.y - 64f);
                    float rim = Mathf.Abs(dy - curveY);
                    float eyeRim = (Mathf.Abs(dx) <= 1f) ? Mathf.Clamp01(5.0f - rim + 0.8f) : 0f;
                    float pupilD = Vector2.Distance(p, c);
                    float ring = Mathf.Clamp01(17f - pupilD) * Mathf.Clamp01(pupilD - 10f);
                    float dot = Mathf.Clamp01(7.5f - pupilD);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Max(eyeRim, Mathf.Max(ring, dot))));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Visibility.png");
        }

        // 35. Shield Icon (Privacy Policy)
        private static void GenerateShieldIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float dx = Mathf.Abs(px - 64f);
                    float maxW = py >= 60f ? 34f : Mathf.Lerp(2f, 34f, Mathf.Clamp01((py - 22f) / 38f));
                    bool inside = py >= 22f && py <= 98f && dx <= maxW;
                    float checkDist = Mathf.Min(DistToSegment(new Vector2(px, py), new Vector2(49, 60), new Vector2(59, 50)),
                                                DistToSegment(new Vector2(px, py), new Vector2(59, 50), new Vector2(79, 72)));
                    float a = inside ? 1f : 0f;
                    if (inside && checkDist < 3.6f) a = 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Shield.png");
        }

        // 36. Mail Icon (Contact Us)
        private static void GenerateMailIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dx = Mathf.Abs(p.x - 64f);
                    float dy = Mathf.Abs(p.y - 64f);
                    bool inRect = dx <= 42f && dy <= 30f;
                    bool innerHole = dx <= 34f && dy <= 22f;
                    float v1 = DistToSegment(p, new Vector2(26f, 88f), new Vector2(64f, 58f));
                    float v2 = DistToSegment(p, new Vector2(64f, 58f), new Vector2(102f, 88f));
                    float a = (inRect && !innerHole) ? 1f : 0f;
                    a = Mathf.Max(a, Mathf.Clamp01(4.2f - Mathf.Min(v1, v2) + 0.8f));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_Mail.png");
        }

        // 37. Arrow Outward Icon (Classic Mode Bento card)
        private static void GenerateArrowOutwardIcon()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d1 = DistToSegment(p, new Vector2(36f, 36f), new Vector2(92f, 92f));
                    float d2 = DistToSegment(p, new Vector2(54f, 92f), new Vector2(92f, 92f));
                    float d3 = DistToSegment(p, new Vector2(92f, 54f), new Vector2(92f, 92f));
                    float d = Mathf.Min(d1, Mathf.Min(d2, d3));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(5.5f - d + 0.8f)));
                }
            }
            tex.Apply();
            SaveTexture(tex, "Icon_ArrowOutward.png");
        }
    }
}

