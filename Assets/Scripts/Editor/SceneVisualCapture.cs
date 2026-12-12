using System.Collections.Generic;
using System.IO;
using ColorFusion.Core;
using ColorFusion.Gameplay;
using ColorFusion.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ColorFusion.Editor
{
    public static class SceneVisualCapture
    {
        private const string ArtifactDir = @"C:\Users\pravi\.gemini\antigravity\brain\b4c74eff-330a-4c7d-8002-8e35a6160d55";
        private const int CaptureWidth = 780;
        private const int CaptureHeight = 1768;

        [MenuItem("ColorFusion/Capture Verified Screenshots")]
        public static void CaptureAllScreens()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/GameScene.unity", OpenSceneMode.Single);
            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = GameObject.FindWithTag("MainCamera") ?? GameObject.Find("Main Camera");
                if (camGo != null) cam = camGo.GetComponent<Camera>();
            }

            var canvasGo = GameObject.Find("Canvas");
            if (canvasGo == null || cam == null)
            {
                Debug.LogError("[SceneVisualCapture] Missing Canvas or Camera!");
                return;
            }

            ThemeMode prevTheme = ColorFusionTheme.CurrentMode;
            bool prevSymbols = ColorFusionTheme.TileSymbolsEnabled;

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;

            var menu = Object.FindAnyObjectByType<MainMenuController>(FindObjectsInactive.Include);
            var mainHub = canvasGo.transform.Find("MainHubPanel")?.gameObject;
            var inGame = canvasGo.transform.Find("InGameLayer")?.gameObject;
            var calModal = canvasGo.transform.Find("DailyCalendarModal")?.gameObject;
            var setModal = canvasGo.transform.Find("SettingsModal")?.gameObject;
            var vicModal = canvasGo.transform.Find("VictoryModal")?.gameObject;
            var goModal = canvasGo.transform.Find("GameOverModal")?.gameObject;

            var playTab = canvasGo.transform.Find("MainHubPanel/HubSafeContent/SafeInner/TabContentHost/PlayTabView")?.gameObject;
            var stagesTab = canvasGo.transform.Find("MainHubPanel/HubSafeContent/SafeInner/TabContentHost/StagesTabView")?.gameObject;
            var guideTab = canvasGo.transform.Find("MainHubPanel/HubSafeContent/SafeInner/TabContentHost/MixGuideTabView")?.gameObject;
            var rankingsTab = canvasGo.transform.Find("MainHubPanel/HubSafeContent/SafeInner/TabContentHost/RankingsTabView")?.gameObject;

            var spawnedPreviewObjects = new List<GameObject>();

            try
            {
                ColorFusionTheme.SetThemeMode(ThemeMode.Light);
                ColorFusionTheme.SetTileSymbolsEnabled(true);
                ApplyAllThemes();

                // 1. Studio Home
                SetModalState(mainHub, inGame, calModal, setModal, vicModal, goModal, showHub: true);
                if (menu != null) menu.SwitchStudioTab(StudioTab.Play);
                else SetTabVisibility(playTab, stagesTab, guideTab, rankingsTab, 0);
                Capture(cam, "studio_home.png");

                // 2. Stages Map
                if (menu != null) menu.SwitchStudioTab(StudioTab.Stages);
                else SetTabVisibility(playTab, stagesTab, guideTab, rankingsTab, 1);
                Canvas.ForceUpdateCanvases();
                if (stagesTab != null)
                {
                    var stageScroll = stagesTab.GetComponentInChildren<ScrollRect>(true);
                    if (stageScroll != null)
                    {
                        if (stageScroll.content != null) LayoutRebuilder.ForceRebuildLayoutImmediate(stageScroll.content);
                        stageScroll.verticalNormalizedPosition = 1f;
                    }
                }
                Capture(cam, "studio_stages.png");

                // 3. Mix Guide
                if (menu != null) menu.SwitchStudioTab(StudioTab.MixGuide);
                else SetTabVisibility(playTab, stagesTab, guideTab, rankingsTab, 2);
                Capture(cam, "studio_mixguide.png");

                // 4. Rankings
                if (menu != null) menu.SwitchStudioTab(StudioTab.Rankings);
                else SetTabVisibility(playTab, stagesTab, guideTab, rankingsTab, 3);
                Capture(cam, "studio_rankings.png");

                // Return to Play tab before modals
                if (menu != null) menu.SwitchStudioTab(StudioTab.Play);
                else SetTabVisibility(playTab, stagesTab, guideTab, rankingsTab, 0);

                // 5. Daily Hub
                SetModalState(mainHub, inGame, calModal, setModal, vicModal, goModal, showHub: true, showCal: true);
                Capture(cam, "studio_dailyhub.png");

                // 6. Studio Settings & Profile
                SetModalState(mainHub, inGame, calModal, setModal, vicModal, goModal, showHub: true, showSet: true);
                Capture(cam, "studio_settings.png");

                // 7. 4x4 Gameplay (Light Mode)
                SetModalState(mainHub, inGame, calModal, setModal, vicModal, goModal, showGame: true);
                var gameUI = Object.FindAnyObjectByType<GameUIController>(FindObjectsInactive.Include);
                if (gameUI != null)
                {
                    gameUI.ConfigureForMode(GameMode.Classic);
                    gameUI.UpdateClassicScores(1240, 2850);
                    gameUI.UpdateNextTilePreview(ColorType.Blue);
                }

                var board = Object.FindAnyObjectByType<BoardController>(FindObjectsInactive.Include);
                var spawnedTiles = PopulateSampleBoard(board, spawnedPreviewObjects);
                ApplyAllThemes();
                foreach (var t in spawnedTiles) t.UpdateVisuals();
                Capture(cam, "studio_gameplay_light.png");

                // 8. 4x4 Gameplay (Dark Mode)
                ColorFusionTheme.SetThemeMode(ThemeMode.Dark);
                ApplyAllThemes();
                foreach (var t in spawnedTiles) t.UpdateVisuals();
                Capture(cam, "studio_gameplay_dark.png");

                // 9. Stage Victory Overlay (Light Mode)
                ColorFusionTheme.SetThemeMode(ThemeMode.Light);
                ApplyAllThemes();
                foreach (var t in spawnedTiles) t.UpdateVisuals();
                SetModalState(mainHub, inGame, calModal, setModal, vicModal, goModal, showGame: true, showVic: true);
                Capture(cam, "studio_victory.png");

                // 10. Game Over Overlay
                SetModalState(mainHub, inGame, calModal, setModal, vicModal, goModal, showGame: true, showGo: true);
                Capture(cam, "studio_gameover.png");
            }
            finally
            {
                foreach (var go in spawnedPreviewObjects)
                {
                    if (go != null) Object.DestroyImmediate(go);
                }

                ColorFusionTheme.SetThemeMode(prevTheme);
                ColorFusionTheme.SetTileSymbolsEnabled(prevSymbols);

                // Reopen unmodified scene cleanly so preview state is never saved
                EditorSceneManager.OpenScene("Assets/Scenes/GameScene.unity", OpenSceneMode.Single);
            }

            Debug.Log("[ColorFusion SceneVisualCapture] Captured all Tactile Studio screenshots cleanly!");
        }

        private static void SetModalState(
            GameObject mainHub,
            GameObject inGame,
            GameObject calModal,
            GameObject setModal,
            GameObject vicModal,
            GameObject goModal,
            bool showHub = false,
            bool showGame = false,
            bool showCal = false,
            bool showSet = false,
            bool showVic = false,
            bool showGo = false)
        {
            if (mainHub != null) mainHub.SetActive(showHub);
            if (inGame != null)
            {
                inGame.SetActive(showGame);
                var cg = inGame.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.alpha = showGame ? 1f : 0f;
                    cg.interactable = showGame;
                    cg.blocksRaycasts = showGame;
                }
            }
            if (calModal != null) calModal.SetActive(showCal);
            if (setModal != null) setModal.SetActive(showSet);
            if (vicModal != null) vicModal.SetActive(showVic);
            if (goModal != null) goModal.SetActive(showGo);
        }

        private static void SetTabVisibility(GameObject play, GameObject stages, GameObject guide, GameObject rankings, int idx)
        {
            if (play != null) play.SetActive(idx == 0);
            if (stages != null) stages.SetActive(idx == 1);
            if (guide != null) guide.SetActive(idx == 2);
            if (rankings != null) rankings.SetActive(idx == 3);
        }

        private static void ApplyAllThemes()
        {
            var themed = Object.FindObjectsByType<ThemedGraphic>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var tg in themed)
            {
                if (tg != null) tg.Apply();
            }
        }

        private static List<TileView> PopulateSampleBoard(BoardController board, List<GameObject> cleanup)
        {
            var tiles = new List<TileView>();
            if (board == null || board.BoardContainer == null || board.TilesLayer == null) return tiles;

            float step = board.CellSize + board.CellSpacing;
            float offset = (4 - 1) * step * 0.5f;

            if (board.CellSlotPrefab != null)
            {
                for (int r = 0; r < 4; r++)
                {
                    for (int c = 0; c < 4; c++)
                    {
                        var slot = Object.Instantiate(board.CellSlotPrefab, board.BoardContainer);
                        slot.transform.SetSiblingIndex(0);
                        var rt = slot.GetComponent<RectTransform>();
                        rt.sizeDelta = new Vector2(board.CellSize, board.CellSize);
                        rt.anchoredPosition = new Vector2(c * step - offset, offset - r * step);
                        cleanup.Add(slot);
                    }
                }
            }

            if (board.TilePrefab != null)
            {
                var sample = new (int r, int c, ColorType color)[]
                {
                    (0, 0, ColorType.Red),
                    (0, 1, ColorType.Yellow),
                    (0, 3, ColorType.Blue),
                    (1, 0, ColorType.Orange),
                    (1, 1, ColorType.Green),
                    (1, 3, ColorType.Purple),
                    (2, 0, ColorType.Gold),
                    (2, 1, ColorType.Violet),
                    (2, 2, ColorType.Prism),
                    (3, 2, ColorType.Prism),
                    (3, 0, ColorType.Emerald),
                    (3, 3, ColorType.Red)
                };

                for (int i = 0; i < sample.Length; i++)
                {
                    var item = sample[i];
                    var go = Object.Instantiate(board.TilePrefab, board.TilesLayer);
                    var rt = go.GetComponent<RectTransform>();
                    rt.sizeDelta = new Vector2(board.CellSize, board.CellSize);
                    Vector2 pos = new Vector2(item.c * step - offset, offset - item.r * step);
                    var tv = go.GetComponent<TileView>();
                    if (tv != null)
                    {
                        tv.Initialize(new TileModel(i + 1, item.color, new GridPosition(item.r, item.c)), pos, null);
                        tiles.Add(tv);
                    }
                    cleanup.Add(go);
                }
            }

            return tiles;
        }

        private static void Capture(Camera cam, string filename)
        {
            Canvas.ForceUpdateCanvases();
            CaptureCameraToFile(cam, Path.Combine(ArtifactDir, filename), CaptureWidth, CaptureHeight);
        }

        private static void CaptureCameraToFile(Camera cam, string outputPath, int width, int height)
        {
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            var prevRt = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(outputPath, png);

            cam.targetTexture = prevRt;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
