using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using ColorFusion.Core;
using ColorFusion.Gameplay;
using ColorFusion.UI;
using ColorFusion.Services;

namespace ColorFusion.Editor
{
    public static class GameSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/GameScene.unity";
        public const string PrefabDir = "Assets/Prefabs";
        public const string TilePrefabPath = PrefabDir + "/TilePrefab.prefab";
        public const string CellSlotPrefabPath = PrefabDir + "/CellSlot.prefab";
        public const string FloatingPopupPrefabPath = PrefabDir + "/FloatingPopup.prefab";
        public const string ShockwavePrefabPath = PrefabDir + "/Shockwave.prefab";

        private const float RefWidth = 390f;
        private const float RefHeight = 884f;
        private const float PageMargin = 20f;
        private const float ContentWidth = RefWidth - PageMargin * 2f; // 350f
        private const float CellSize = 72f;
        private const float CellSpacing = 8f;

        private struct StudioSprites
        {
            public Sprite r24, r16, r12, r8, pill, glow;
            public Sprite gear, star, music, sound, haptics, bell, play, medal, undo, shuffle, bleach;
            public Sprite trophy, crown, googlePlay, gift, close, user, back, refresh, replay;
            public Sprite chevronRight, chevronLeft, calendar, explore, lockIcon, map, flame, history;
            public Sprite verified, home, palette, visibility, shield, mail, arrowOutward, circle;
        }

        [MenuItem("ColorFusion/Rebuild Tactile Studio Scene")]
        public static void BuildGameScene()
        {
            if (!Directory.Exists(PrefabDir)) Directory.CreateDirectory(PrefabDir);
            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");

            TMP_FontAsset displayFont = FontAssetHelper.GetDisplayFont();
            TMP_FontAsset bodyFont = FontAssetHelper.GetBodyFont();
            TMP_FontAsset monoFont = FontAssetHelper.GetMonoFont();

            ColorIconGenerator.GenerateAll();
            UIIconGenerator.GenerateAll();
            AssetDatabase.Refresh();

            StudioSprites sp = LoadStudioSprites();

            GameObject cellSlotPrefab = BuildCellSlotPrefab(sp.r12);
            GameObject tilePrefab = BuildTilePrefab(sp.r12, sp.glow, bodyFont);
            GameObject floatingPopupPrefab = BuildFloatingPopupPrefab(bodyFont);
            GameObject shockwavePrefab = BuildShockwavePrefab(sp.glow);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            camGo.tag = "MainCamera";
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = ColorFusionTheme.Light.Surface;
            ThemedGraphic.Attach(camGo, ThemeRole.Surface);
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<AudioListener>();
            var cameraShaker = camGo.AddComponent<CameraShaker>();

            // EventSystem
            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            eventSystemGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            eventSystemGo.AddComponent<StandaloneInputModule>();
#endif

            // Root Canvas (390x884 Tactile Studio Reference Resolution)
            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefWidth, RefHeight);
            scaler.matchWidthOrHeight = 0f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var bgGo = CreateFullScreenPanel(canvasGo.transform, "AmbientBackdrop");
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = ColorFusionTheme.Light.Surface;
            bgImg.raycastTarget = false;
            ThemedGraphic.Attach(bgGo, ThemeRole.Surface);

            // =========================================================================
            // 1. IN-GAME 4x4 BOARD & HUD LAYER
            // =========================================================================
            var inGameLayerGo = CreateFullScreenPanel(canvasGo.transform, "InGameLayer");
            inGameLayerGo.AddComponent<SafeAreaFitter>();
            var inGameCanvasGroup = inGameLayerGo.AddComponent<CanvasGroup>();
            inGameCanvasGroup.alpha = 0f;
            inGameCanvasGroup.interactable = false;
            inGameCanvasGroup.blocksRaycasts = false;
            var swipeSurface = inGameLayerGo.AddComponent<Image>();
            swipeSurface.color = new Color(0f, 0f, 0f, 0f);
            swipeSurface.raycastTarget = true;
            inGameLayerGo.SetActive(false);

            var gameSafeGo = CreateFullScreenPanel(inGameLayerGo.transform, "GameSafeContent");
            var gameSafeRect = gameSafeGo.GetComponent<RectTransform>();
            gameSafeRect.offsetMin = new Vector2(PageMargin, 16f);
            gameSafeRect.offsetMax = new Vector2(-PageMargin, -16f);

            // Top Gameplay Header: Back | ModeTitle | Restart + Settings
            var gameTopNav = CreateAnchoredTopRect(gameSafeGo.transform, "TopNavBar", 0f, ContentWidth, 44f);
            var homeBtnGo = CreateStudioIconBtn(gameTopNav.transform, "HomeButton", sp.back, new Vector2(-ContentWidth * 0.5f + 20f, 0f), 40f, sp.r16);
            var homeBtn = homeBtnGo.GetComponent<Button>();

            var modeTitleGo = CreateText(gameTopNav.transform, "ModeTitle", "Classic Mode", 21f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(160f, 34f), displayFont);
            modeTitleGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-22f, 0f);
            var modeTitleText = modeTitleGo.GetComponent<TextMeshProUGUI>();
            modeTitleText.enableAutoSizing = true; modeTitleText.fontSizeMin = 15f; modeTitleText.fontSizeMax = 21f;
            modeTitleText.textWrappingMode = TextWrappingModes.NoWrap;
            modeTitleText.color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(modeTitleGo, ThemeRole.OnSurface);

            var restartBtnGo = CreateStudioIconBtn(gameTopNav.transform, "RestartButton", sp.refresh ?? sp.undo, new Vector2(ContentWidth * 0.5f - 66f, 0f), 40f, sp.r16);
            var restartBtn = restartBtnGo.GetComponent<Button>();
            var inGameSettingsBtnGo = CreateStudioIconBtn(gameTopNav.transform, "InGameSettingsButton", sp.gear, new Vector2(ContentWidth * 0.5f - 20f, 0f), 40f, sp.r16);
            var inGameSettingsBtn = inGameSettingsBtnGo.GetComponent<Button>();

            // Middle Gameplay VLG between Header & Booster Dock
            var gameBodyGo = CreateFullScreenPanel(gameSafeGo.transform, "GameWorkspace");
            var gameBodyRect = gameBodyGo.GetComponent<RectTransform>();
            gameBodyRect.offsetMin = new Vector2(0f, 96f);
            gameBodyRect.offsetMax = new Vector2(0f, -56f);
            var gameVlg = gameBodyGo.AddComponent<VerticalLayoutGroup>();
            gameVlg.spacing = 14f;
            gameVlg.childAlignment = TextAnchor.MiddleCenter;
            gameVlg.childControlWidth = false; gameVlg.childControlHeight = false;
            gameVlg.childForceExpandWidth = false; gameVlg.childForceExpandHeight = false;

            // 3-Column HUD Strip (Score/Target | Best/Moves | Next Tile Pill)
            var hudStrip = CreateStudioCard(gameBodyGo.transform, "HUDContainer", Vector2.zero, new Vector2(ContentWidth, 66f), ThemeRole.CardSurface, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            AddLayoutSize(hudStrip, ContentWidth, 66f);

            var div1 = CreateRect(hudStrip.transform, "Div1", new Vector2(-58f, 0f), new Vector2(1f, 44f));
            div1.AddComponent<Image>().color = ColorFusionTheme.Light.OutlineVariant;
            div1.GetComponent<Image>().raycastTarget = false;
            ThemedGraphic.Attach(div1, ThemeRole.OutlineVariant);

            var div2 = CreateRect(hudStrip.transform, "Div2", new Vector2(58f, 0f), new Vector2(1f, 44f));
            div2.AddComponent<Image>().color = ColorFusionTheme.Light.OutlineVariant;
            div2.GetComponent<Image>().raycastTarget = false;
            ThemedGraphic.Attach(div2, ThemeRole.OutlineVariant);

            // Classic HUD columns
            var classicHudGo = CreateFullScreenPanel(hudStrip.transform, "ClassicHUD");
            var scoreLblGo = CreateText(classicHudGo.transform, "ScoreLabel", "Score", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(104f, 16f), bodyFont);
            scoreLblGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-114f, 15f);
            scoreLblGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(scoreLblGo, ThemeRole.OnSurfaceVariant);

            var scoreValGo = CreateText(classicHudGo.transform, "ScoreValue", "0", 20f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(106f, 26f), displayFont);
            scoreValGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-114f, -8f);
            var scoreValTxt = scoreValGo.GetComponent<TextMeshProUGUI>();
            scoreValTxt.enableAutoSizing = true; scoreValTxt.fontSizeMin = 14f; scoreValTxt.fontSizeMax = 20f;
            scoreValTxt.color = ColorFusionTheme.Light.Primary;
            ThemedGraphic.Attach(scoreValGo, ThemeRole.Primary);

            var bestLblGo = CreateText(classicHudGo.transform, "BestLabel", "Best", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(104f, 16f), bodyFont);
            bestLblGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 15f);
            bestLblGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(bestLblGo, ThemeRole.OnSurfaceVariant);

            var bestValGo = CreateText(classicHudGo.transform, "BestValue", "0", 20f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(106f, 26f), displayFont);
            bestValGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -8f);
            var bestValTxt = bestValGo.GetComponent<TextMeshProUGUI>();
            bestValTxt.enableAutoSizing = true; bestValTxt.fontSizeMin = 14f; bestValTxt.fontSizeMax = 20f;
            bestValTxt.color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(bestValGo, ThemeRole.OnSurface);

            // Objective HUD columns
            var objHudGo = CreateFullScreenPanel(hudStrip.transform, "ObjectiveHUD");
            objHudGo.SetActive(false);
            var goalLblGo = CreateText(objHudGo.transform, "GoalLabel", "Target", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(104f, 16f), bodyFont);
            goalLblGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-114f, 15f);
            var goalLblTxt = goalLblGo.GetComponent<TextMeshProUGUI>();
            goalLblTxt.color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(goalLblGo, ThemeRole.OnSurfaceVariant);

            var goalValGo = CreateText(objHudGo.transform, "GoalValue", "Orange", 18f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(106f, 26f), displayFont);
            goalValGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-114f, -8f);
            var goalValTxt = goalValGo.GetComponent<TextMeshProUGUI>();
            goalValTxt.enableAutoSizing = true; goalValTxt.fontSizeMin = 13f; goalValTxt.fontSizeMax = 18f;
            goalValTxt.color = ColorPalette.GetStyle(ColorType.Orange).FillColor;

            var movesLblGo = CreateText(objHudGo.transform, "MovesLabel", "Moves left", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(104f, 16f), bodyFont);
            movesLblGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 15f);
            movesLblGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(movesLblGo, ThemeRole.OnSurfaceVariant);

            var movesValGo = CreateText(objHudGo.transform, "MovesValue", "12", 20f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(104f, 26f), displayFont);
            movesValGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -8f);
            var movesValTxt = movesValGo.GetComponent<TextMeshProUGUI>();
            movesValTxt.color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(movesValGo, ThemeRole.OnSurface);

            // Column 3: Next Tile Pill (Shared)
            var nextLblGo = CreateText(hudStrip.transform, "NextLabel", "Next", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(100f, 16f), bodyFont);
            nextLblGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(114f, 16f);
            nextLblGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(nextLblGo, ThemeRole.OnSurfaceVariant);

            var nextPillGo = CreateRect(hudStrip.transform, "NextTileBadge", new Vector2(114f, -9f), new Vector2(86f, 26f));
            var nextLipGo = CreateRect(nextPillGo.transform, "Lip", new Vector2(0f, -2f), new Vector2(86f, 26f));
            var nextLipImg = nextLipGo.AddComponent<Image>();
            nextLipImg.sprite = sp.r12; nextLipImg.type = Image.Type.Sliced; nextLipImg.color = ColorPalette.GetLipColor(ColorType.Red); nextLipImg.raycastTarget = false;
            var nextCapGo = CreateRect(nextPillGo.transform, "Cap", Vector2.zero, new Vector2(86f, 26f));
            var nextBgImg = nextCapGo.AddComponent<Image>();
            nextBgImg.sprite = sp.r12; nextBgImg.type = Image.Type.Sliced; nextBgImg.color = ColorPalette.GetStyle(ColorType.Red).FillColor; nextBgImg.raycastTarget = false;

            var nextHlg = nextCapGo.AddComponent<HorizontalLayoutGroup>();
            nextHlg.spacing = 4f; nextHlg.padding = new RectOffset(8, 8, 2, 2); nextHlg.childAlignment = TextAnchor.MiddleCenter;
            nextHlg.childControlWidth = false; nextHlg.childControlHeight = false;

            var nextIconGo = CreateRect(nextCapGo.transform, "GeoIcon", Vector2.zero, new Vector2(14f, 14f));
            var nextIconImg = nextIconGo.AddComponent<Image>();
            nextIconImg.preserveAspect = true; nextIconImg.raycastTarget = false;
            nextIconImg.sprite = Resources.Load<Sprite>("Icons/Geo_Circle");
            var nextTxtGo = CreateText(nextCapGo.transform, "Label", "RED", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(54f, 18f), bodyFont);
            var nextTxt = nextTxtGo.GetComponent<TextMeshProUGUI>();
            nextTxt.enableAutoSizing = true; nextTxt.fontSizeMin = 9f; nextTxt.fontSizeMax = 12f;
            nextTxt.color = Color.white;

            // Recessed Tactile 4x4 Mixing Board Tray (344x344)
            float boardTraySize = 344f;
            var boardFrameCard = CreateStudioCard(gameBodyGo.transform, "BoardTray", Vector2.zero, new Vector2(boardTraySize, boardTraySize), ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            AddLayoutSize(boardFrameCard, boardTraySize, boardTraySize);

            var boardContainerGo = CreateRect(boardFrameCard.transform, "BoardContainer", Vector2.zero, new Vector2(312f, 312f));
            var tilesLayerGo = CreateFullScreenPanel(boardContainerGo.transform, "TilesLayer");
            var effectsLayerGo = CreateFullScreenPanel(boardContainerGo.transform, "EffectsLayer");
            effectsLayerGo.AddComponent<ConfettiCelebration>();

            // Floating Swipe Preview Badge above Board
            var previewBadgeGo = CreateRect(boardFrameCard.transform, "TopPreviewBadge", new Vector2(0f, boardTraySize * 0.5f + 16f), new Vector2(110f, 30f));
            var pbShadow = CreateRect(previewBadgeGo.transform, "ShadowBase", new Vector2(0f, -3f), new Vector2(110f, 30f));
            var pbShadowImg = pbShadow.AddComponent<Image>();
            pbShadowImg.sprite = sp.pill; pbShadowImg.type = Image.Type.Sliced; pbShadowImg.color = new Color(0f, 0f, 0f, 0.25f); pbShadowImg.raycastTarget = false;
            var pbCap = CreateRect(previewBadgeGo.transform, "Cap", Vector2.zero, new Vector2(110f, 30f));
            var previewBadgeImg = pbCap.AddComponent<Image>();
            previewBadgeImg.sprite = sp.pill; previewBadgeImg.type = Image.Type.Sliced; previewBadgeImg.color = ColorPalette.GetStyle(ColorType.Orange).FillColor; previewBadgeImg.raycastTarget = false;
            var pbTxtGo = CreateText(pbCap.transform, "Text", "ORANGE", 13f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(96f, 24f), bodyFont);
            var previewBadgeText = pbTxtGo.GetComponent<TextMeshProUGUI>();
            previewBadgeText.raycastTarget = false;
            previewBadgeGo.SetActive(false);

            // Prompt Banner Toast
            var promptBannerGo = CreateRect(boardFrameCard.transform, "PromptBanner", new Vector2(0f, -boardTraySize * 0.5f + 22f), new Vector2(300f, 32f));
            var pbBannerImg = promptBannerGo.AddComponent<Image>();
            pbBannerImg.sprite = sp.pill; pbBannerImg.type = Image.Type.Sliced; pbBannerImg.color = ColorFusionTheme.Light.InverseSurface; pbBannerImg.raycastTarget = false;
            ThemedGraphic.Attach(promptBannerGo, ThemeRole.InverseSurface);
            var promptTxtGo = CreateText(promptBannerGo.transform, "Text", "Tap a tile to erase with Bleach!", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(280f, 24f), bodyFont);
            var promptText = promptTxtGo.GetComponent<TextMeshProUGUI>();
            promptText.color = ColorFusionTheme.Light.InverseOnSurface;
            ThemedGraphic.Attach(promptTxtGo, ThemeRole.InverseOnSurface);
            promptBannerGo.SetActive(false);

            // Live Merge Callout Bar below Board
            var calloutBarGo = CreateRect(gameBodyGo.transform, "LiveMergeCallout", Vector2.zero, new Vector2(ContentWidth, 28f));
            AddLayoutSize(calloutBarGo, ContentWidth, 28f);
            var calloutHlg = calloutBarGo.AddComponent<HorizontalLayoutGroup>();
            calloutHlg.spacing = 8f; calloutHlg.childAlignment = TextAnchor.MiddleCenter;
            calloutHlg.childControlWidth = false; calloutHlg.childControlHeight = false;

            var calloutPillGo = CreateRect(calloutBarGo.transform, "CalloutPill", Vector2.zero, new Vector2(114f, 22f));
            var calloutPillImg = calloutPillGo.AddComponent<Image>();
            calloutPillImg.sprite = sp.pill; calloutPillImg.type = Image.Type.Sliced; calloutPillImg.color = ColorFusionTheme.StudioTeal; calloutPillImg.raycastTarget = false;
            var calloutPillTxtGo = CreateText(calloutPillGo.transform, "Text", "+20 Green", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(106f, 20f), bodyFont);
            var calloutPillTxt = calloutPillTxtGo.GetComponent<TextMeshProUGUI>();
            calloutPillTxt.enableAutoSizing = true; calloutPillTxt.fontSizeMin = 9f; calloutPillTxt.fontSizeMax = 12f;
            calloutPillTxt.color = ColorFusionTheme.Light.OnPrimary;

            var calloutDescGo = CreateText(calloutBarGo.transform, "CalloutDesc", "Swipe tiles to fuse colors!", 14f, FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(220f, 22f), bodyFont);
            var calloutDescTxt = calloutDescGo.GetComponent<TextMeshProUGUI>();
            calloutDescTxt.enableAutoSizing = true; calloutDescTxt.fontSizeMin = 11f; calloutDescTxt.fontSizeMax = 14f;
            calloutDescTxt.color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(calloutDescGo, ThemeRole.OnSurfaceVariant);

            // Bottom 3-Column Booster Palette Dock
            var boosterDockCard = CreateStudioCard(gameSafeGo.transform, "BoosterTray", new Vector2(0f, 41f), new Vector2(ContentWidth, 82f), ThemeRole.CardSurface, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            var boosterDockRect = boosterDockCard.GetComponent<RectTransform>();
            boosterDockRect.anchorMin = new Vector2(0.5f, 0f); boosterDockRect.anchorMax = new Vector2(0.5f, 0f);
            boosterDockRect.anchoredPosition = new Vector2(0f, 41f);

            var (undoBtn, undoBadgeTxt, _) = CreateStudioBoosterButton(boosterDockCard.transform, "UndoBtn", new Vector2(-108f, 0f), new Vector2(102f, 64f), sp.undo, "Undo", ThemeRole.Secondary, sp.r16, sp.pill, bodyFont);
            var (shufBtn, shufBadgeTxt, _) = CreateStudioBoosterButton(boosterDockCard.transform, "ShuffleBtn", new Vector2(0f, 0f), new Vector2(102f, 64f), sp.shuffle, "Shuffle", ThemeRole.StudioTeal, sp.r16, sp.pill, bodyFont);
            var (bleachBtn, bleachBadgeTxt, bleachBtnImg) = CreateStudioBoosterButton(boosterDockCard.transform, "BleachBtn", new Vector2(108f, 0f), new Vector2(102f, 64f), sp.bleach, "Bleach", ThemeRole.Primary, sp.r16, sp.pill, bodyFont);

            // Wire BoardController
            var boardController = inGameLayerGo.AddComponent<BoardController>();
            boardController.BoardContainer = boardContainerGo.GetComponent<RectTransform>();
            boardController.TilesLayer = tilesLayerGo.GetComponent<RectTransform>();
            boardController.EffectsLayer = effectsLayerGo.GetComponent<RectTransform>();
            boardController.TilePrefab = tilePrefab;
            boardController.CellSlotPrefab = cellSlotPrefab;
            boardController.FloatingPopupPrefab = floatingPopupPrefab;
            boardController.ShockwavePrefab = shockwavePrefab;
            boardController.CellSize = CellSize;
            boardController.CellSpacing = CellSpacing;
            boardController.PreviewBadge = previewBadgeGo;
            boardController.PreviewBadgeBg = previewBadgeImg;
            boardController.PreviewBadgeText = previewBadgeText;
            boardController.BoardShaker = cameraShaker;

            // =========================================================================
            // 2. GAME OVER, STAGE VICTORY & RESET CONFIRM MODALS
            // =========================================================================
            var gameOverModalGo = CreateFullScreenPanel(canvasGo.transform, "GameOverModal");
            var gameOverBg = gameOverModalGo.AddComponent<Image>();
            gameOverBg.color = ColorFusionTheme.Light.Scrim; gameOverBg.raycastTarget = true;
            ThemedGraphic.Attach(gameOverModalGo, ThemeRole.Scrim);
            var goDialogCard = CreateStudioCard(gameOverModalGo.transform, "Dialog", Vector2.zero, new Vector2(ContentWidth, 390f), ThemeRole.CardSurface, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            var goTitleGo = CreateText(goDialogCard.transform, "Title", "Out of Moves", 24f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(310f, 34f), displayFont);
            goTitleGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 152f);
            goTitleGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.Error;
            ThemedGraphic.Attach(goTitleGo, ThemeRole.Error);

            var goSummary = CreateStudioCard(goDialogCard.transform, "SummaryCard", new Vector2(0f, 84f), new Vector2(310f, 86f), ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, sp.r16, 0f, outlineWidth: 1f);
            var goScoreVal = CreateText(goSummary.transform, "FinalScore", "0", 28f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(280f, 34f), displayFont);
            goScoreVal.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 14f);
            goScoreVal.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(goScoreVal, ThemeRole.OnSurface);
            var goBestVal = CreateText(goSummary.transform, "BestScore", "Best 0", 13f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(280f, 20f), bodyFont);
            goBestVal.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -18f);
            goBestVal.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(goBestVal, ThemeRole.OnSurfaceVariant);

            var watchAdBtnGo = CreateStudioPrimaryBtn(goDialogCard.transform, "WatchAdButton", "Watch Ad (+5 Moves)", new Vector2(0f, -22f), new Vector2(310f, 48f), sp.r16, bodyFont, 15f, sp.play);
            var retryBtnGo = CreateStudioSecondaryBtn(goDialogCard.transform, "RetryButton", "Try Again", new Vector2(-77f, -86f), new Vector2(148f, 44f), sp.r16, bodyFont, 14f, sp.refresh);
            var goHomeBtnGo = CreateStudioSecondaryBtn(goDialogCard.transform, "HomeButton", "Home", new Vector2(77f, -86f), new Vector2(148f, 44f), sp.r16, bodyFont, 14f, sp.home);
            gameOverModalGo.SetActive(false);

            // Stage Victory Modal (Screen 8 Exact Specification)
            var victoryModalGo = CreateFullScreenPanel(canvasGo.transform, "VictoryModal");
            var vicBg = victoryModalGo.AddComponent<Image>();
            vicBg.color = ColorFusionTheme.Light.Scrim; vicBg.raycastTarget = true;
            ThemedGraphic.Attach(victoryModalGo, ThemeRole.Scrim);

            var vicDialog = CreateStudioCard(victoryModalGo.transform, "Dialog", Vector2.zero, new Vector2(ContentWidth, 476f), ThemeRole.CardSurface, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            var starsRowGo = CreateRect(vicDialog.transform, "StarsRow", new Vector2(0f, 198f), new Vector2(180f, 48f));
            var starImgs = new Image[3];
            Vector2[] starPos = { new Vector2(-46f, -2f), new Vector2(0f, 4f), new Vector2(46f, -2f) };
            float[] starSizes = { 30f, 38f, 30f };
            float[] starRots = { 12f, 0f, -12f };
            for (int i = 0; i < 3; i++)
            {
                var st = CreateRect(starsRowGo.transform, $"Star_{i + 1}", starPos[i], new Vector2(starSizes[i], starSizes[i]));
                st.transform.localRotation = Quaternion.Euler(0f, 0f, starRots[i]);
                var stImg = st.AddComponent<Image>();
                stImg.sprite = sp.star; stImg.color = ColorPalette.GetStyle(ColorType.Yellow).FillColor; stImg.preserveAspect = true; stImg.raycastTarget = false;
                starImgs[i] = stImg;
            }

            var vicEyebrowGo = CreateText(vicDialog.transform, "Eyebrow", "CHAPTER 1 · LEVEL 1 COMPLETE", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(310f, 18f), bodyFont);
            vicEyebrowGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 152f);
            var vicEyebrowTxt = vicEyebrowGo.GetComponent<TextMeshProUGUI>();
            vicEyebrowTxt.color = ColorFusionTheme.Light.Primary;
            ThemedGraphic.Attach(vicEyebrowGo, ThemeRole.Primary);

            var vicTitleGo = CreateText(vicDialog.transform, "Title", "Radiant Clear!", 24f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(310f, 34f), displayFont);
            vicTitleGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 126f);
            var vicTitleTxt = vicTitleGo.GetComponent<TextMeshProUGUI>();
            vicTitleTxt.color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(vicTitleGo, ThemeRole.OnSurface);

            var vicHiddenStarsSub = CreateText(vicDialog.transform, "StarsSubText", "Make Orange", 1, FontStyles.Normal, TextAlignmentOptions.Center, Vector2.one, bodyFont);
            vicHiddenStarsSub.SetActive(false);

            // Target Forged Showcase Box
            var targetShowcase = CreateStudioCard(vicDialog.transform, "TargetShowcase", new Vector2(0f, 68f), new Vector2(302f, 68f), ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, sp.r16, 0f, outlineWidth: 1f);
            var (showcaseBgImg, showcaseLipImg, showcaseSymTxt) = CreateMiniTactileTile(targetShowcase.transform, "TargetTile", new Vector2(-62f, 2f), 48f, ColorType.Orange, sp.r12, bodyFont);
            var showcaseIconImg = showcaseBgImg.transform.Find("Icon").GetComponent<Image>();
            var showcaseCornerTxt = showcaseBgImg.transform.Find("Corner").GetComponent<TextMeshProUGUI>();

            var forgedLblGo = CreateText(targetShowcase.transform, "ForgedLabel", "TARGET FORGED", 11f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(150f, 16f), bodyFont);
            forgedLblGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(48f, 10f);
            forgedLblGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(forgedLblGo, ThemeRole.OnSurfaceVariant);

            var forgedNameGo = CreateText(targetShowcase.transform, "ForgedName", "Make Orange", 16f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(150f, 22f), bodyFont);
            forgedNameGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(48f, -9f);
            var forgedNameTxt = forgedNameGo.GetComponent<TextMeshProUGUI>();
            forgedNameTxt.color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(forgedNameGo, ThemeRole.OnSurface);

            // 3-Column Summary (Score | Moves Left | Max Combo)
            var vicSummaryRow = CreateRect(vicDialog.transform, "SummaryCard", new Vector2(0f, -12f), new Vector2(302f, 64f));
            var colScoreCard = CreateStudioCard(vicSummaryRow.transform, "ScoreCol", new Vector2(-103f, 0f), new Vector2(96f, 64f), ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, sp.r16, 0f, outlineWidth: 1f);
            var colScoreLbl = CreateText(colScoreCard.transform, "ScoreLabel", "Score", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(88f, 16f), bodyFont);
            colScoreLbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 12f);
            colScoreLbl.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(colScoreLbl, ThemeRole.OnSurfaceVariant);
            var vicScoreGo = CreateText(colScoreCard.transform, "Score", "1,840", 16f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(88f, 22f), bodyFont);
            vicScoreGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -10f);
            var vicScoreTxt = vicScoreGo.GetComponent<TextMeshProUGUI>();
            vicScoreTxt.enableAutoSizing = true; vicScoreTxt.fontSizeMin = 12f; vicScoreTxt.fontSizeMax = 16f;
            vicScoreTxt.color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(vicScoreGo, ThemeRole.OnSurface);

            var colMovesCard = CreateStudioCard(vicSummaryRow.transform, "MovesCol", Vector2.zero, new Vector2(96f, 64f), ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, sp.r16, 0f, outlineWidth: 1f);
            var colMovesLbl = CreateText(colMovesCard.transform, "Label", "Moves Left", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(88f, 16f), bodyFont);
            colMovesLbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 12f);
            colMovesLbl.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(colMovesLbl, ThemeRole.OnSurfaceVariant);
            var vicMovesGo = CreateText(colMovesCard.transform, "Val", "+4", 16f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(88f, 22f), bodyFont);
            vicMovesGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -10f);
            var vicMovesTxt = vicMovesGo.GetComponent<TextMeshProUGUI>();
            vicMovesTxt.color = ColorFusionTheme.Light.Secondary;
            ThemedGraphic.Attach(vicMovesGo, ThemeRole.Secondary);

            var colComboCard = CreateStudioCard(vicSummaryRow.transform, "ComboCol", new Vector2(103f, 0f), new Vector2(96f, 64f), ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, sp.r16, 0f, outlineWidth: 1f);
            var colComboLbl = CreateText(colComboCard.transform, "Label", "Max Combo", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(88f, 16f), bodyFont);
            colComboLbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 12f);
            colComboLbl.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(colComboLbl, ThemeRole.OnSurfaceVariant);
            var vicComboGo = CreateText(colComboCard.transform, "Val", "3×", 16f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(88f, 22f), bodyFont);
            vicComboGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -10f);
            var vicComboTxt = vicComboGo.GetComponent<TextMeshProUGUI>();
            vicComboTxt.color = ColorFusionTheme.Light.Primary;
            ThemedGraphic.Attach(vicComboGo, ThemeRole.Primary);

            var vicStarBonusPill = new GameObject("BonusPill");
            vicStarBonusPill.transform.SetParent(vicDialog.transform, false);
            vicStarBonusPill.SetActive(false);
            var vicStarBonusTxt = CreateText(vicStarBonusPill.transform, "Text", "", 1, FontStyles.Normal, TextAlignmentOptions.Center, Vector2.one, bodyFont).GetComponent<TextMeshProUGUI>();

            var nextLvlBtnGo = CreateStudioPrimaryBtn(vicDialog.transform, "NextLevelButton", "Next Level", new Vector2(0f, -104f), new Vector2(302f, 50f), sp.r16, bodyFont, 15f, sp.arrowOutward, iconOnRight: true);
            var vicReplayBtnGo = CreateStudioSecondaryBtn(vicDialog.transform, "ReplayButton", "Replay", new Vector2(-77f, -172f), new Vector2(146f, 44f), sp.r16, bodyFont, 13f, sp.refresh);
            var vicStagesBtnGo = CreateStudioSecondaryBtn(vicDialog.transform, "StagesButton", "Stages", new Vector2(77f, -172f), new Vector2(146f, 44f), sp.r16, bodyFont, 13f, sp.map);
            var vicHomeBtnGo = CreateStudioSecondaryBtn(vicDialog.transform, "HomeButton", "Home", new Vector2(77f, -158f), new Vector2(146f, 44f), sp.r16, bodyFont, 13f, sp.home);
            vicHomeBtnGo.SetActive(false);
            victoryModalGo.SetActive(false);

            // Reset Confirm Modal
            var resetConfirmModalGo = CreateFullScreenPanel(canvasGo.transform, "ResetConfirmModal");
            var rcBg = resetConfirmModalGo.AddComponent<Image>();
            rcBg.color = ColorFusionTheme.Light.Scrim; rcBg.raycastTarget = true;
            ThemedGraphic.Attach(resetConfirmModalGo, ThemeRole.Scrim);
            var rcDialog = CreateStudioCard(resetConfirmModalGo.transform, "Dialog", Vector2.zero, new Vector2(320f, 190f), ThemeRole.CardSurface, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            var rcTitle = CreateText(rcDialog.transform, "Title", "Restart Game?", 22f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(280f, 30f), displayFont);
            rcTitle.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 52f);
            rcTitle.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(rcTitle, ThemeRole.OnSurface);
            var rcSub = CreateText(rcDialog.transform, "Sub", "Your current board will be reset.", 14f, FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(280f, 24f), bodyFont);
            rcSub.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 14f);
            rcSub.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(rcSub, ThemeRole.OnSurfaceVariant);
            var rcCancelBtnGo = CreateStudioSecondaryBtn(rcDialog.transform, "CancelButton", "Cancel", new Vector2(-72f, -44f), new Vector2(132f, 44f), sp.r16, bodyFont, 14f);
            var rcConfirmBtnGo = CreateStudioPrimaryBtn(rcDialog.transform, "ConfirmButton", "Restart", new Vector2(72f, -44f), new Vector2(132f, 44f), sp.r16, bodyFont, 14f);
            resetConfirmModalGo.SetActive(false);

            // Wire GameUIController
            var uiController = canvasGo.AddComponent<GameUIController>();
            var uiSo = new SerializedObject(uiController);
            uiSo.FindProperty("_boardController").objectReferenceValue = boardController;
            uiSo.FindProperty("_inGameCanvasGroup").objectReferenceValue = inGameCanvasGroup;
            uiSo.FindProperty("_classicHud").objectReferenceValue = classicHudGo;
            uiSo.FindProperty("_objectiveHud").objectReferenceValue = objHudGo;
            uiSo.FindProperty("_scoreText").objectReferenceValue = scoreValTxt;
            uiSo.FindProperty("_bestScoreText").objectReferenceValue = bestValTxt;
            uiSo.FindProperty("_modeTitleText").objectReferenceValue = modeTitleText;
            uiSo.FindProperty("_goalLabelText").objectReferenceValue = goalLblTxt;
            uiSo.FindProperty("_goalText").objectReferenceValue = goalValTxt;
            uiSo.FindProperty("_movesText").objectReferenceValue = movesValTxt;
            uiSo.FindProperty("_nextTileBg").objectReferenceValue = nextBgImg;
            uiSo.FindProperty("_nextTileLip").objectReferenceValue = nextLipImg;
            uiSo.FindProperty("_nextTileIcon").objectReferenceValue = nextIconImg;
            uiSo.FindProperty("_nextTileLabel").objectReferenceValue = nextTxt;
            uiSo.FindProperty("_calloutPillBg").objectReferenceValue = calloutPillImg;
            uiSo.FindProperty("_calloutPillText").objectReferenceValue = calloutPillTxt;
            uiSo.FindProperty("_calloutDescText").objectReferenceValue = calloutDescTxt;
            uiSo.FindProperty("_homeButton").objectReferenceValue = homeBtn;
            uiSo.FindProperty("_restartButton").objectReferenceValue = restartBtn;
            uiSo.FindProperty("_settingsButton").objectReferenceValue = inGameSettingsBtn;
            uiSo.FindProperty("_resetConfirmModal").objectReferenceValue = resetConfirmModalGo;
            uiSo.FindProperty("_resetCancelButton").objectReferenceValue = rcCancelBtnGo.GetComponent<Button>();
            uiSo.FindProperty("_resetConfirmButton").objectReferenceValue = rcConfirmBtnGo.GetComponent<Button>();
            uiSo.FindProperty("_gameOverPanel").objectReferenceValue = gameOverModalGo;
            uiSo.FindProperty("_gameOverTitleText").objectReferenceValue = goTitleGo.GetComponent<TextMeshProUGUI>();
            uiSo.FindProperty("_finalScoreText").objectReferenceValue = goScoreVal.GetComponent<TextMeshProUGUI>();
            uiSo.FindProperty("_gameOverBestScoreText").objectReferenceValue = goBestVal.GetComponent<TextMeshProUGUI>();
            uiSo.FindProperty("_watchAdButton").objectReferenceValue = watchAdBtnGo.GetComponent<Button>();
            uiSo.FindProperty("_retryButton").objectReferenceValue = retryBtnGo.GetComponent<Button>();
            uiSo.FindProperty("_gameOverHomeButton").objectReferenceValue = goHomeBtnGo.GetComponent<Button>();
            uiSo.FindProperty("_victoryPanel").objectReferenceValue = victoryModalGo;
            uiSo.FindProperty("_victoryEyebrowText").objectReferenceValue = vicEyebrowTxt;
            uiSo.FindProperty("_victoryTitleText").objectReferenceValue = vicTitleTxt;
            uiSo.FindProperty("_starsText").objectReferenceValue = vicHiddenStarsSub.GetComponent<TextMeshProUGUI>();
            uiSo.FindProperty("_starsContainer").objectReferenceValue = starsRowGo;
            var starProp = uiSo.FindProperty("_starIcons");
            starProp.arraySize = 3;
            for (int i = 0; i < 3; i++) starProp.GetArrayElementAtIndex(i).objectReferenceValue = starImgs[i];
            uiSo.FindProperty("_victoryTargetShowcase").objectReferenceValue = targetShowcase;
            uiSo.FindProperty("_victoryTargetBadgeBg").objectReferenceValue = showcaseBgImg;
            uiSo.FindProperty("_victoryTargetBadgeLip").objectReferenceValue = showcaseLipImg;
            uiSo.FindProperty("_victoryTargetIcon").objectReferenceValue = showcaseIconImg;
            uiSo.FindProperty("_victoryTargetCornerSymbolText").objectReferenceValue = showcaseCornerTxt;
            uiSo.FindProperty("_victoryTargetSymbolText").objectReferenceValue = showcaseSymTxt;
            uiSo.FindProperty("_victoryTargetNameText").objectReferenceValue = forgedNameTxt;
            uiSo.FindProperty("_victoryScoreText").objectReferenceValue = vicScoreTxt;
            uiSo.FindProperty("_victoryMovesLeftText").objectReferenceValue = vicMovesTxt;
            uiSo.FindProperty("_victoryMovesContainer").objectReferenceValue = colMovesCard;
            uiSo.FindProperty("_victoryComboText").objectReferenceValue = vicComboTxt;
            uiSo.FindProperty("_victoryComboContainer").objectReferenceValue = colComboCard;
            uiSo.FindProperty("_victoryStarBonusPill").objectReferenceValue = vicStarBonusPill;
            uiSo.FindProperty("_victoryStarBonusText").objectReferenceValue = vicStarBonusTxt;
            uiSo.FindProperty("_nextLevelButton").objectReferenceValue = nextLvlBtnGo.GetComponent<Button>();
            uiSo.FindProperty("_nextLevelButtonText").objectReferenceValue = nextLvlBtnGo.transform.Find("Cap/Label").GetComponent<TextMeshProUGUI>();
            uiSo.FindProperty("_victoryReplayButton").objectReferenceValue = vicReplayBtnGo.GetComponent<Button>();
            uiSo.FindProperty("_victoryStagesButton").objectReferenceValue = vicStagesBtnGo.GetComponent<Button>();
            uiSo.FindProperty("_victoryHomeButton").objectReferenceValue = vicHomeBtnGo.GetComponent<Button>();
            uiSo.FindProperty("_boosterTray").objectReferenceValue = boosterDockCard;
            uiSo.FindProperty("_undoButton").objectReferenceValue = undoBtn;
            uiSo.FindProperty("_undoBadgeText").objectReferenceValue = undoBadgeTxt;
            uiSo.FindProperty("_shuffleButton").objectReferenceValue = shufBtn;
            uiSo.FindProperty("_shuffleBadgeText").objectReferenceValue = shufBadgeTxt;
            uiSo.FindProperty("_bleachButton").objectReferenceValue = bleachBtn;
            uiSo.FindProperty("_bleachBadgeText").objectReferenceValue = bleachBadgeTxt;
            uiSo.FindProperty("_bleachButtonBg").objectReferenceValue = bleachBtnImg;
            uiSo.FindProperty("_promptBanner").objectReferenceValue = promptBannerGo;
            uiSo.FindProperty("_promptBannerText").objectReferenceValue = promptText;
            uiSo.ApplyModifiedProperties();

            // =========================================================================
            // 3. 4-TAB TACTILE STUDIO SHELL (Play / Stages / Mix Guide / Rankings)
            // =========================================================================
            var mainHubPanelGo = CreateFullScreenPanel(canvasGo.transform, "MainHubPanel");
            var mainHubCanvasGroup = mainHubPanelGo.AddComponent<CanvasGroup>();
            var hubBgImg = mainHubPanelGo.AddComponent<Image>();
            hubBgImg.color = ColorFusionTheme.Light.Surface; hubBgImg.raycastTarget = true;
            ThemedGraphic.Attach(mainHubPanelGo, ThemeRole.Surface);

            var hubSafeGo = CreateFullScreenPanel(mainHubPanelGo.transform, "HubSafeContent");
            hubSafeGo.AddComponent<SafeAreaFitter>();
            var hubSafeInner = CreateFullScreenPanel(hubSafeGo.transform, "SafeInner");
            var hubSafeRect = hubSafeInner.GetComponent<RectTransform>();
            hubSafeRect.offsetMin = new Vector2(PageMargin, 14f);
            hubSafeRect.offsetMax = new Vector2(-PageMargin, -14f);

            // Identical Compact Top Studio Bar
            var topStudioBar = CreateAnchoredTopRect(hubSafeInner.transform, "TopStudioBar", 0f, ContentWidth, 44f);
            // 3 overlapping pigment circles + DynaPuff title
            var markGroup = CreateRect(topStudioBar.transform, "PigmentMark", new Vector2(-ContentWidth * 0.5f + 18f, 0f), new Vector2(36f, 16f));
            Color[] dotCols = { ColorPalette.GetStyle(ColorType.Red).FillColor, ColorPalette.GetStyle(ColorType.Yellow).FillColor, ColorPalette.GetStyle(ColorType.Blue).FillColor };
            for (int i = 0; i < 3; i++)
            {
                var dotGo = CreateRect(markGroup.transform, $"Dot_{i}", new Vector2(-10f + i * 10f, 0f), new Vector2(16f, 16f));
                var dotImg = dotGo.AddComponent<Image>();
                dotImg.sprite = sp.circle ?? sp.pill; dotImg.color = dotCols[i]; dotImg.raycastTarget = false;
            }
            var topBarTitleGo = CreateText(topStudioBar.transform, "TopBarTitle", "Color <color=#BB0015>Fusion</color>", 22f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(174f, 32f), displayFont);
            topBarTitleGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-48f, 0f);
            var topBarTitleTxt = topBarTitleGo.GetComponent<TextMeshProUGUI>();
            topBarTitleTxt.enableAutoSizing = true; topBarTitleTxt.fontSizeMin = 16f; topBarTitleTxt.fontSizeMax = 22f;
            topBarTitleTxt.textWrappingMode = TextWrappingModes.NoWrap;
            topBarTitleTxt.overflowMode = TextOverflowModes.Ellipsis;
            topBarTitleTxt.color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(topBarTitleGo, ThemeRole.OnSurface);

            // Star Counter Pill + Settings (single Studio Settings & Profile entry)
            var starPillGo = CreateStudioCard(topStudioBar.transform, "StarCounterPill", new Vector2(85f, 0f), new Vector2(92f, 32f), ThemeRole.CardSurface, ThemeRole.OutlineVariant, sp.pill, 0f, outlineWidth: 1f);
            var starPillIcon = CreateRect(starPillGo.transform, "StarIcon", new Vector2(-28f, 0f), new Vector2(14f, 14f));
            var spIconImg = starPillIcon.AddComponent<Image>();
            spIconImg.sprite = sp.star; spIconImg.color = ColorPalette.GetStyle(ColorType.Yellow).FillColor; spIconImg.preserveAspect = true; spIconImg.raycastTarget = false;
            var starPillTxtGo = CreateText(starPillGo.transform, "StarValue", "0", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(56f, 20f), bodyFont);
            starPillTxtGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(11f, 0f);
            var topBestScoreTxt = starPillTxtGo.GetComponent<TextMeshProUGUI>();
            topBestScoreTxt.enableAutoSizing = true; topBestScoreTxt.fontSizeMin = 9f; topBestScoreTxt.fontSizeMax = 12f;
            topBestScoreTxt.textWrappingMode = TextWrappingModes.NoWrap;
            topBestScoreTxt.color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(starPillTxtGo, ThemeRole.OnSurface);

            Button profileBtn = null;
            var topSettingsBtnGo = CreateStudioIconBtn(topStudioBar.transform, "TopSettingsBtn", sp.gear, new Vector2(ContentWidth * 0.5f - 20f, 0f), 38f, sp.r16);
            var topSettingsBtn = topSettingsBtnGo.GetComponent<Button>();

            var hiddenGamerTag = CreateText(hubSafeInner.transform, "HiddenGamerTag", "Player", 1, FontStyles.Normal, TextAlignmentOptions.Center, Vector2.one, displayFont);
            hiddenGamerTag.SetActive(false);
            var hiddenLvlBadge = CreateText(hubSafeInner.transform, "HiddenLvlBadge", "Lv 1", 1, FontStyles.Normal, TextAlignmentOptions.Center, Vector2.one, displayFont);
            hiddenLvlBadge.SetActive(false);

            // Middle Tab Content Host (stretched cleanly between Top Bar & Bottom Dock)
            var tabHostGo = CreateFullScreenPanel(hubSafeInner.transform, "TabContentHost");
            var tabHostRect = tabHostGo.GetComponent<RectTransform>();
            tabHostRect.offsetMin = new Vector2(0f, 78f);
            tabHostRect.offsetMax = new Vector2(0f, -54f);

            // --- TAB 0: STUDIO HOME (PLAY) ---
            var playTabGo = CreateFullScreenPanel(tabHostGo.transform, "PlayTabView");
            var playVlg = playTabGo.AddComponent<VerticalLayoutGroup>();
            playVlg.spacing = 14f; playVlg.childAlignment = TextAnchor.MiddleCenter;
            playVlg.childControlWidth = false; playVlg.childControlHeight = false;
            playVlg.childForceExpandWidth = false; playVlg.childForceExpandHeight = false;

            // Hero Stage Adventure Card
            var heroCard = CreateStudioCard(playTabGo.transform, "StageAdventureHeroCard", Vector2.zero, new Vector2(ContentWidth, 256f), ThemeRole.CardSurface, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            AddLayoutSize(heroCard, ContentWidth, 256f);

            var heroEyebrowGo = CreateText(heroCard.transform, "ChapterEyebrow", "CHAPTER 1 · PRIMARY MIXING", 11f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(236f, 16f), bodyFont);
            heroEyebrowGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-40f, 102f);
            var heroEyebrowTxt = heroEyebrowGo.GetComponent<TextMeshProUGUI>();
            heroEyebrowTxt.color = ColorFusionTheme.Light.Primary;
            ThemedGraphic.Attach(heroEyebrowGo, ThemeRole.Primary);

            var heroTitleGo = CreateText(heroCard.transform, "Title", "Stage Adventure", 20f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(236f, 26f), bodyFont);
            heroTitleGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-40f, 82f);
            var lvlTitleTxt = heroTitleGo.GetComponent<TextMeshProUGUI>();
            lvlTitleTxt.color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(heroTitleGo, ThemeRole.OnSurface);

            var lvPillGo = CreateStudioCard(heroCard.transform, "LvPill", new Vector2(118f, 92f), new Vector2(80f, 26f), ThemeRole.SurfaceContainer, ThemeRole.OutlineVariant, sp.pill, 0f);
            var lvPillTxtGo = CreateText(lvPillGo.transform, "Text", "Lv 1 / 50", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(72f, 20f), bodyFont);
            var heroLvPillTxt = lvPillTxtGo.GetComponent<TextMeshProUGUI>();
            heroLvPillTxt.textWrappingMode = TextWrappingModes.NoWrap;
            heroLvPillTxt.enableAutoSizing = true; heroLvPillTxt.fontSizeMin = 9f; heroLvPillTxt.fontSizeMax = 12f;
            heroLvPillTxt.color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(lvPillTxtGo, ThemeRole.OnSurface);

            // Recessed Mixing Tray Preview
            var mixTrayCard = CreateStudioCard(heroCard.transform, "MixingTray", new Vector2(0f, 10f), new Vector2(318f, 106f), ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, sp.r16, 0f, outlineWidth: 1f);
            var (mixABg, mixALip, mixATxt) = CreateMiniTactileTile(mixTrayCard.transform, "IngA", new Vector2(-80f, 15f), 48f, ColorType.Red, sp.r12, bodyFont);
            var plusTxtGo = CreateText(mixTrayCard.transform, "Plus", "+", 20f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(20f, 28f), displayFont);
            plusTxtGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-42f, 15f);
            plusTxtGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(plusTxtGo, ThemeRole.OnSurfaceVariant);

            var (mixBBg, mixBLip, mixBTxt) = CreateMiniTactileTile(mixTrayCard.transform, "IngB", new Vector2(-4f, 15f), 48f, ColorType.Yellow, sp.r12, bodyFont);
            var arrowImgGo = CreateRect(mixTrayCard.transform, "Arrow", new Vector2(34f, 15f), new Vector2(20f, 20f));
            var arrowImg = arrowImgGo.AddComponent<Image>();
            arrowImg.sprite = sp.arrowOutward ?? sp.chevronRight; arrowImg.color = ColorFusionTheme.Light.OnSurfaceVariant; arrowImg.preserveAspect = true; arrowImg.raycastTarget = false;
            ThemedGraphic.Attach(arrowImgGo, ThemeRole.OnSurfaceVariant);

            var (mixResBg, mixResLip, mixResTxt) = CreateMiniTactileTile(mixTrayCard.transform, "Result", new Vector2(76f, 15f), 54f, ColorType.Orange, sp.r12, bodyFont);
            var mixCaptionGo = CreateText(mixTrayCard.transform, "Caption", "Target: <b>Make Orange</b> in 12 moves", 14f, FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(296f, 22f), bodyFont);
            mixCaptionGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -31f);
            var lvlSubTxt = mixCaptionGo.GetComponent<TextMeshProUGUI>();
            lvlSubTxt.enableAutoSizing = true; lvlSubTxt.fontSizeMin = 11f; lvlSubTxt.fontSizeMax = 14f;
            lvlSubTxt.color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(mixCaptionGo, ThemeRole.OnSurfaceVariant);

            // Split Action Row: Play Level 1 + All 50
            var lvlPlayBtnGo = CreateStudioPrimaryBtn(heroCard.transform, "PlayBtn", "Play Level 1", new Vector2(-50f, -86f), new Vector2(218f, 48f), sp.r16, bodyFont, 15f, sp.play);
            var lvlPlayBtn = lvlPlayBtnGo.GetComponent<Button>();
            var lvlPlayBtnTxt = lvlPlayBtnGo.transform.Find("Cap/Label").GetComponent<TextMeshProUGUI>();

            var all50BtnGo = CreateStudioSecondaryBtn(heroCard.transform, "StagesButton", "All 50", new Vector2(114f, -86f), new Vector2(90f, 48f), sp.r16, bodyFont, 12f, sp.map, ThemeRole.Secondary);
            var openStageMapBtn = all50BtnGo.GetComponent<Button>();

            // 2-Column Mode Bento Grid
            var bentoRowGo = CreateRect(playTabGo.transform, "ModeBentoGrid", Vector2.zero, new Vector2(ContentWidth, 128f));
            AddLayoutSize(bentoRowGo, ContentWidth, 128f);

            // Left Bento: Classic Mode
            var clsCard = CreateStudioCard(bentoRowGo.transform, "ClassicCard", new Vector2(-91f, 0f), new Vector2(167f, 128f), ThemeRole.CardSurface, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            var clsBtn = clsCard.AddComponent<Button>(); clsBtn.targetGraphic = clsCard.transform.Find("Cap").GetComponent<Image>();
            clsCard.transform.Find("Cap").GetComponent<Image>().raycastTarget = true;
            clsCard.AddComponent<TactileToyButton>();

            var clsBadgeGo = CreateStudioCard(clsCard.transform, "TealBadge", new Vector2(-47f, 28f), new Vector2(40f, 40f), ThemeRole.StudioTeal, ThemeRole.StudioTeal, sp.r12, 0f);
            var clsBadgeIcon = CreateRect(clsBadgeGo.transform, "Icon", Vector2.zero, new Vector2(20f, 20f));
            var clsBImg = clsBadgeIcon.AddComponent<Image>(); clsBImg.sprite = sp.trophy; clsBImg.color = ColorFusionTheme.Light.OnSurface; clsBImg.preserveAspect = true; clsBImg.raycastTarget = false;
            var clsOutward = CreateRect(clsCard.transform, "Outward", new Vector2(54f, 34f), new Vector2(18f, 18f));
            var clsOutImg = clsOutward.AddComponent<Image>(); clsOutImg.sprite = sp.arrowOutward ?? sp.chevronRight; clsOutImg.color = ColorFusionTheme.Light.OnSurfaceVariant; clsOutImg.preserveAspect = true; clsOutImg.raycastTarget = false;
            ThemedGraphic.Attach(clsOutward, ThemeRole.OnSurfaceVariant);

            var clsTitleGo = CreateText(clsCard.transform, "Title", "Classic Mode", 16f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(135f, 22f), bodyFont);
            clsTitleGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -18f);
            var clsTitleTxt = clsTitleGo.GetComponent<TextMeshProUGUI>(); clsTitleTxt.color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(clsTitleGo, ThemeRole.OnSurface);
            var clsSubGo = CreateText(clsCard.transform, "Sub", "Best 0 · Endless", 13f, FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(135f, 20f), bodyFont);
            clsSubGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -40f);
            var clsSubTxt = clsSubGo.GetComponent<TextMeshProUGUI>(); clsSubTxt.enableAutoSizing = true; clsSubTxt.fontSizeMin = 10f; clsSubTxt.fontSizeMax = 13f;
            clsSubTxt.color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(clsSubGo, ThemeRole.OnSurfaceVariant);

            // Right Bento: Daily Puzzle + Archive Pill
            var dlyCard = CreateStudioCard(bentoRowGo.transform, "DailyCard", new Vector2(91f, 0f), new Vector2(167f, 128f), ThemeRole.CardSurface, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            var dlyBtn = dlyCard.AddComponent<Button>(); dlyBtn.targetGraphic = dlyCard.transform.Find("Cap").GetComponent<Image>();
            dlyCard.transform.Find("Cap").GetComponent<Image>().raycastTarget = true;
            dlyCard.AddComponent<TactileToyButton>();

            var dlyBadgeGo = CreateRect(dlyCard.transform, "BlueBadge", new Vector2(-47f, 28f), new Vector2(40f, 40f));
            var dlyBadgeImg = dlyBadgeGo.AddComponent<Image>(); dlyBadgeImg.sprite = sp.r12; dlyBadgeImg.type = Image.Type.Sliced; dlyBadgeImg.color = ColorPalette.GetStyle(ColorType.Blue).FillColor; dlyBadgeImg.raycastTarget = false;
            var dlyBIcon = CreateRect(dlyBadgeGo.transform, "Icon", Vector2.zero, new Vector2(20f, 20f));
            var dlyBIImg = dlyBIcon.AddComponent<Image>(); dlyBIImg.sprite = sp.calendar; dlyBIImg.color = Color.white; dlyBIImg.preserveAspect = true; dlyBIImg.raycastTarget = false;

            var archivePillGo = CreateStudioCard(dlyCard.transform, "ArchivePill", new Vector2(36f, 34f), new Vector2(64f, 24f), ThemeRole.SurfaceContainer, ThemeRole.OutlineVariant, sp.pill, 0f);
            archivePillGo.transform.Find("Cap").GetComponent<Image>().raycastTarget = true;
            var dailyArchiveBtn = archivePillGo.AddComponent<Button>(); dailyArchiveBtn.targetGraphic = archivePillGo.transform.Find("Cap").GetComponent<Image>();
            var archTxtGo = CreateText(archivePillGo.transform, "Text", "Archive", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(58f, 18f), bodyFont);
            archTxtGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.Secondary;
            ThemedGraphic.Attach(archTxtGo, ThemeRole.Secondary);

            var dlyDoneGo = CreateStudioCard(dlyCard.transform, "DoneBadge", new Vector2(44f, 6f), new Vector2(48f, 20f), ThemeRole.StudioTeal, ThemeRole.StudioTeal, sp.pill, 0f);
            CreateText(dlyDoneGo.transform, "Text", "Done", 11f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(42f, 16f), bodyFont).GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
            dlyDoneGo.SetActive(false);

            var dlyTitleGo = CreateText(dlyCard.transform, "Title", "Daily Puzzle", 16f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(135f, 22f), bodyFont);
            dlyTitleGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -18f);
            var dlyTitleTxt = dlyTitleGo.GetComponent<TextMeshProUGUI>(); dlyTitleTxt.color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(dlyTitleGo, ThemeRole.OnSurface);
            var dlySubGo = CreateText(dlyCard.transform, "Sub", "0d · 03h 15m", 13f, FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(135f, 20f), bodyFont);
            dlySubGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -40f);
            var dlySubTxt = dlySubGo.GetComponent<TextMeshProUGUI>(); dlySubTxt.enableAutoSizing = true; dlySubTxt.fontSizeMin = 10f; dlySubTxt.fontSizeMax = 13f;
            dlySubTxt.color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(dlySubGo, ThemeRole.OnSurfaceVariant);

            // Daily Gift Supply Strip
            var giftStrip = CreateStudioCard(playTabGo.transform, "DailyGiftStrip", Vector2.zero, new Vector2(ContentWidth, 66f), ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            AddLayoutSize(giftStrip, ContentWidth, 66f);
            var giftBox = CreateStudioCard(giftStrip.transform, "GiftIconBox", new Vector2(-136f, 0f), new Vector2(40f, 40f), ThemeRole.CardSurface, ThemeRole.OutlineVariant, sp.r12, 0f, outlineWidth: 1f);
            var giftIcon = CreateRect(giftBox.transform, "Icon", Vector2.zero, new Vector2(22f, 22f));
            var giftImg = giftIcon.AddComponent<Image>(); giftImg.sprite = sp.gift; giftImg.color = ColorFusionTheme.Light.Primary; giftImg.preserveAspect = true; giftImg.raycastTarget = false;
            ThemedGraphic.Attach(giftIcon, ThemeRole.Primary);

            var giftDotGo = CreateRect(giftBox.transform, "NotificationDot", new Vector2(16f, 16f), new Vector2(8f, 8f));
            var giftDotImg = giftDotGo.AddComponent<Image>(); giftDotImg.sprite = sp.circle ?? sp.pill; giftDotImg.color = ColorFusionTheme.Light.Primary; giftDotImg.raycastTarget = false;
            ThemedGraphic.Attach(giftDotGo, ThemeRole.Primary);

            var giftTitleGo = CreateText(giftStrip.transform, "Title", "Daily Gift Ready", 15f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(180f, 20f), bodyFont);
            giftTitleGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-18f, 10f);
            var giftTitleTxt = giftTitleGo.GetComponent<TextMeshProUGUI>(); giftTitleTxt.color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(giftTitleGo, ThemeRole.OnSurface);

            var giftSubGo = CreateText(giftStrip.transform, "Sub", "+1 Undo · +1 Shuffle · +1 Bleach", 12f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(190f, 18f), bodyFont);
            giftSubGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-13f, -10f);
            var dailyGiftToastTxt = giftSubGo.GetComponent<TextMeshProUGUI>(); dailyGiftToastTxt.enableAutoSizing = true; dailyGiftToastTxt.fontSizeMin = 9f; dailyGiftToastTxt.fontSizeMax = 12f;
            dailyGiftToastTxt.color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(giftSubGo, ThemeRole.OnSurfaceVariant);

            var claimBtnGo = CreateStudioCard(giftStrip.transform, "ClaimButton", new Vector2(126f, 0f), new Vector2(68f, 32f), ThemeRole.StudioTeal, ThemeRole.StudioTeal, sp.pill, 0f);
            claimBtnGo.transform.Find("Cap").GetComponent<Image>().raycastTarget = true;
            var dockGiftBtn = claimBtnGo.AddComponent<Button>(); dockGiftBtn.targetGraphic = claimBtnGo.transform.Find("Cap").GetComponent<Image>();
            claimBtnGo.AddComponent<TactileToyButton>();
            var claimTxtGo = CreateText(claimBtnGo.transform, "Label", "Claim", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(60f, 22f), bodyFont);
            var dailyGiftBtnLabel = claimTxtGo.GetComponent<TextMeshProUGUI>(); dailyGiftBtnLabel.color = ColorFusionTheme.Light.OnSurface;

            // --- TAB 1: STAGES (STAGE MAP) ---
            var stagesTabGo = CreateFullScreenPanel(tabHostGo.transform, "StagesTabView");
            stagesTabGo.SetActive(false);

            var stageFilterCard = CreateStudioCard(stagesTabGo.transform, "FilterBar", new Vector2(0f, 0f), new Vector2(ContentWidth, 42f), ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, sp.r16, 0f, outlineWidth: 1f);
            var sfRect = stageFilterCard.GetComponent<RectTransform>();
            sfRect.anchorMin = new Vector2(0.5f, 1f); sfRect.anchorMax = new Vector2(0.5f, 1f);
            sfRect.anchoredPosition = new Vector2(0f, -21f);

            var (stageFilterAllBtn, stageFilterAllBg, stageFilterAllTxt) = CreateSegmentTabBtn(stageFilterCard.transform, "AllChaptersTab", "All Chapters (6)", new Vector2(-84f, 0f), new Vector2(166f, 34f), sp.r12, bodyFont, true);
            var (stageFilterReplayBtn, stageFilterReplayBg, stageFilterReplayTxt) = CreateSegmentTabBtn(stageFilterCard.transform, "NeedsStarsTab", "Needs 3 Stars", new Vector2(84f, 0f), new Vector2(166f, 34f), sp.r12, bodyFont, false);

            var stageScrollGo = CreateFullScreenPanel(stagesTabGo.transform, "StageScroll");
            var stageHitImg = stageScrollGo.AddComponent<Image>();
            stageHitImg.color = Color.clear; stageHitImg.raycastTarget = true;
            var stageScrollRectTf = stageScrollGo.GetComponent<RectTransform>();
            stageScrollRectTf.offsetMin = Vector2.zero; stageScrollRectTf.offsetMax = new Vector2(0f, -52f);
            var stageScroll = stageScrollGo.AddComponent<ScrollRect>();
            stageScroll.horizontal = false; stageScroll.vertical = true;
            stageScroll.decelerationRate = 0.25f; stageScroll.scrollSensitivity = 28f;
            var stageVp = CreateFullScreenPanel(stageScrollGo.transform, "Viewport");
            stageVp.AddComponent<RectMask2D>();
            var stageContentGo = CreateAnchoredTopRect(stageVp.transform, "Content", 0f, ContentWidth, 1200f);
            var scRect = stageContentGo.GetComponent<RectTransform>();
            scRect.pivot = new Vector2(0.5f, 1f);
            scRect.anchoredPosition = Vector2.zero;
            var stageContentVlg = stageContentGo.AddComponent<VerticalLayoutGroup>();
            stageContentVlg.spacing = 12f; stageContentVlg.childAlignment = TextAnchor.UpperCenter;
            stageContentVlg.childControlWidth = false; stageContentVlg.childControlHeight = false;
            stageContentGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            stageScroll.viewport = stageVp.GetComponent<RectTransform>();
            stageScroll.content = stageContentGo.GetComponent<RectTransform>();

            var stageEmptyGo = CreateText(stageContentGo.transform, "EmptyState", "All unlocked levels already have 3 stars!", 14f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(ContentWidth, 80f), bodyFont);
            stageEmptyGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(stageEmptyGo, ThemeRole.OnSurfaceVariant);
            stageEmptyGo.SetActive(false);

            int[] chStarts = { 1, 8, 16, 26, 36, 46 };
            int[] chEnds = { 7, 15, 25, 35, 45, 50 };
            string[] chNames = { "Primary Mixing", "Radiant Evolution", "Prismatic Flow", "Radiant Mastery", "Expert Spectrum", "Grandmaster Fusion" };

            for (int c = 0; c < chStarts.Length; c++)
            {
                int count = chEnds[c] - chStarts[c] + 1;
                int rows = Mathf.CeilToInt(count / 3f);
                float gridH = rows * 84f + Mathf.Max(0, rows - 1) * 8f;
                float expandedH = 80f + gridH;
                float initH = c == 0 ? expandedH : 72f;

                var chCard = CreateStudioCard(stageContentGo.transform, $"ChapterCard_{c}", Vector2.zero, new Vector2(ContentWidth, initH), ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
                AddLayoutSize(chCard, ContentWidth, initH);
                chCard.AddComponent<VerticalLayoutGroup>().padding = new RectOffset(14, 14, 14, 14);
                var chVlg = chCard.GetComponent<VerticalLayoutGroup>();
                chVlg.spacing = 10f; chVlg.childControlWidth = false; chVlg.childControlHeight = false;

                // Header (for unlocked / filtered)
                var chHeaderGo = CreateRect(chCard.transform, "Header", Vector2.zero, new Vector2(322f, 42f));
                AddLayoutSize(chHeaderGo, 322f, 42f);
                var chEye = CreateText(chHeaderGo.transform, "Eyebrow", $"CHAPTER {c + 1}", 11f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(200f, 16f), bodyFont);
                chEye.GetComponent<RectTransform>().anchoredPosition = new Vector2(-60f, 10f);
                chEye.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.Primary;
                ThemedGraphic.Attach(chEye, ThemeRole.Primary);

                var chTitle = CreateText(chHeaderGo.transform, "Title", chNames[c], 18f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(220f, 24f), bodyFont);
                chTitle.GetComponent<RectTransform>().anchoredPosition = new Vector2(-50f, -8f);
                chTitle.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
                ThemedGraphic.Attach(chTitle, ThemeRole.OnSurface);

                var chStarPill = CreateStudioCard(chHeaderGo.transform, "StarPill", new Vector2(118f, 0f), new Vector2(78f, 26f), ThemeRole.SurfaceContainer, ThemeRole.OutlineVariant, sp.pill, 0f);
                var chStarTxt = CreateText(chStarPill.transform, "Text", $"0 / {count * 3}", 12f, FontStyles.Bold, TextAlignmentOptions.Right, new Vector2(46f, 20f), bodyFont);
                chStarTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(-8f, 0f);
                chStarTxt.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
                ThemedGraphic.Attach(chStarTxt, ThemeRole.OnSurface);
                var chStarIc = CreateRect(chStarPill.transform, "StarIcon", new Vector2(23f, 0f), new Vector2(12f, 12f));
                var chStarImg = chStarIc.AddComponent<Image>(); chStarImg.sprite = sp.star; chStarImg.color = ColorPalette.GetStyle(ColorType.Yellow).FillColor; chStarImg.preserveAspect = true; chStarImg.raycastTarget = false;
                chHeaderGo.SetActive(c == 0);

                // Locked Summary Row
                var lockedRow = CreateRect(chCard.transform, "LockedSummary", Vector2.zero, new Vector2(322f, 44f));
                AddLayoutSize(lockedRow, 322f, 44f);
                var lockBox = CreateStudioCard(lockedRow.transform, "LockBox", new Vector2(-141f, 0f), new Vector2(40f, 40f), ThemeRole.SurfaceContainer, ThemeRole.OutlineVariant, sp.r12, 0f, outlineWidth: 1f);
                var lockIc = CreateRect(lockBox.transform, "Icon", Vector2.zero, new Vector2(18f, 18f));
                var lockImg = lockIc.AddComponent<Image>(); lockImg.sprite = sp.lockIcon ?? sp.close; lockImg.color = ColorFusionTheme.Light.OnSurfaceVariant; lockImg.preserveAspect = true; lockImg.raycastTarget = false;
                ThemedGraphic.Attach(lockIc, ThemeRole.OnSurfaceVariant);

                var lockTextGroup = CreateRect(lockedRow.transform, "TextGroup", new Vector2(-12f, 0f), new Vector2(190f, 40f));
                var lEye = CreateText(lockTextGroup.transform, "Eyebrow", $"CHAPTER {c + 1} · LEVELS {chStarts[c]}–{chEnds[c]}", 11f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(190f, 16f), bodyFont);
                lEye.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 10f);
                lEye.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.Secondary;
                ThemedGraphic.Attach(lEye, ThemeRole.Secondary);
                var lTitle = CreateText(lockTextGroup.transform, "Title", chNames[c], 15f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(190f, 20f), bodyFont);
                lTitle.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -9f);
                lTitle.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
                ThemedGraphic.Attach(lTitle, ThemeRole.OnSurface);

                var lockStarsTxt = CreateText(lockedRow.transform, "Stars", $"0 / {count * 3}", 12f, FontStyles.Bold, TextAlignmentOptions.Right, new Vector2(54f, 20f), bodyFont);
                lockStarsTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(114f, 0f);
                lockStarsTxt.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurfaceVariant;
                ThemedGraphic.Attach(lockStarsTxt, ThemeRole.OnSurfaceVariant);
                var lockStarIc = CreateRect(lockedRow.transform, "StarIcon", new Vector2(150f, 0f), new Vector2(12f, 12f));
                var lockStarImg = lockStarIc.AddComponent<Image>(); lockStarImg.sprite = sp.star; lockStarImg.color = ColorFusionTheme.Light.OnSurfaceVariant; lockStarImg.preserveAspect = true; lockStarImg.raycastTarget = false;
                ThemedGraphic.Attach(lockStarIc, ThemeRole.OnSurfaceVariant);
                lockedRow.SetActive(c > 0);

                // 3-Column Grid
                var gridGo = CreateRect(chCard.transform, "Grid", Vector2.zero, new Vector2(322f, gridH));
                AddLayoutSize(gridGo, 322f, gridH);
                gridGo.SetActive(c == 0);
                var gridLayout = gridGo.AddComponent<GridLayoutGroup>();
                gridLayout.cellSize = new Vector2(100f, 84f); gridLayout.spacing = new Vector2(10f, 8f);
                gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gridLayout.constraintCount = 3;

                for (int lvl = chStarts[c]; lvl <= chEnds[c]; lvl++)
                {
                    LevelGoal cfg = GameModeCatalog.GetLevel(lvl);
                    TileVisualStyle targetSt = ColorPalette.GetStyle(cfg.TargetColor);
                    string targetName = ColorMixingMatrix.GetDisplayName(cfg.TargetColor);

                    var cell = CreateStudioCard(gridGo.transform, $"StageCell_{lvl}", Vector2.zero, new Vector2(100f, 84f), ThemeRole.CardSurface, ThemeRole.OutlineVariant, sp.r16, 0f, outlineWidth: 1f);
                    cell.transform.Find("Cap").GetComponent<Image>().raycastTarget = true;
                    var cellBtn = cell.AddComponent<Button>(); cellBtn.targetGraphic = cell.transform.Find("Cap").GetComponent<Image>();
                    cell.AddComponent<TactileToyButton>();

                    var topRow = CreateRect(cell.transform, "TopRow", new Vector2(0f, 22f), new Vector2(82f, 22f));
                    var lNum = CreateText(topRow.transform, "LevelNum", lvl.ToString(), 15f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(40f, 20f), bodyFont);
                    lNum.GetComponent<RectTransform>().anchoredPosition = new Vector2(-20f, 0f);
                    lNum.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;

                    var tBadge = CreateRect(topRow.transform, "TargetBadge", new Vector2(30f, 0f), new Vector2(20f, 20f));
                    var tBg = tBadge.AddComponent<Image>(); tBg.sprite = sp.r8; tBg.type = Image.Type.Sliced; tBg.color = targetSt.FillColor; tBg.raycastTarget = false;
                    var tSym = CreateText(tBadge.transform, "Symbol", targetSt.Symbol, 11f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(18f, 18f), bodyFont);
                    tSym.GetComponent<TextMeshProUGUI>().color = targetSt.TextColor;

                    var subLbl = CreateText(cell.transform, "SubLabel", targetName, 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(88f, 16f), bodyFont);
                    subLbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -2f);
                    subLbl.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurfaceVariant;

                    var sRow = CreateRect(cell.transform, "StarsRow", new Vector2(0f, -24f), new Vector2(60f, 14f));
                    for (int s = 1; s <= 3; s++)
                    {
                        var st = CreateRect(sRow.transform, $"Star_{s}", new Vector2((s - 2) * 16f, 0f), new Vector2(13f, 13f));
                        var stImg = st.AddComponent<Image>(); stImg.sprite = sp.star; stImg.color = ColorFusionTheme.Light.OutlineVariant; stImg.preserveAspect = true; stImg.raycastTarget = false;
                    }
                }
            }

            // --- TAB 2: MIX GUIDE ---
            var mixGuideTabGo = CreateFullScreenPanel(tabHostGo.transform, "MixGuideTabView");
            mixGuideTabGo.SetActive(false);
            var mgVlg = mixGuideTabGo.AddComponent<VerticalLayoutGroup>();
            mgVlg.spacing = 12f; mgVlg.childAlignment = TextAnchor.MiddleCenter;
            mgVlg.childControlWidth = false; mgVlg.childControlHeight = false;

            // Card 1: 1. Primary Mixing
            var mgCard1 = CreateStudioCard(mixGuideTabGo.transform, "PrimaryMixingCard", Vector2.zero, new Vector2(ContentWidth, 206f), ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            AddLayoutSize(mgCard1, ContentWidth, 206f);
            var mg1Title = CreateText(mgCard1.transform, "Title", "1. Primary Mixing", 16f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(318f, 22f), bodyFont);
            mg1Title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 76f);
            mg1Title.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(mg1Title, ThemeRole.OnSurface);

            CreateMixEquationRow(mgCard1.transform, "Eq1", new Vector2(0f, 34f), ColorType.Red, ColorType.Yellow, ColorType.Orange, sp.r16, sp.r8, sp.arrowOutward ?? sp.chevronRight, bodyFont);
            CreateMixEquationRow(mgCard1.transform, "Eq2", new Vector2(0f, -18f), ColorType.Yellow, ColorType.Blue, ColorType.Green, sp.r16, sp.r8, sp.arrowOutward ?? sp.chevronRight, bodyFont);
            CreateMixEquationRow(mgCard1.transform, "Eq3", new Vector2(0f, -70f), ColorType.Red, ColorType.Blue, ColorType.Purple, sp.r16, sp.r8, sp.arrowOutward ?? sp.chevronRight, bodyFont);

            // Card 2: 2. Radiant & Supernova
            var mgCard2 = CreateStudioCard(mixGuideTabGo.transform, "RadiantSupernovaCard", Vector2.zero, new Vector2(ContentWidth, 160f), ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            AddLayoutSize(mgCard2, ContentWidth, 160f);
            var mg2Title = CreateText(mgCard2.transform, "Title", "2. Radiant & Supernova", 16f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(318f, 22f), bodyFont);
            mg2Title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 54f);
            mg2Title.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(mg2Title, ThemeRole.OnSurface);

            var subRad = CreateStudioCard(mgCard2.transform, "RadiantCol", new Vector2(-81f, -14f), new Vector2(154f, 98f), ThemeRole.CardSurface, ThemeRole.OutlineVariant, sp.r16, 0f, outlineWidth: 1f);
            var srLbl = CreateText(subRad.transform, "Label", "RADIANT GEMS", 11f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(132f, 16f), bodyFont);
            srLbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 29f); srLbl.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.Tertiary;
            ThemedGraphic.Attach(srLbl, ThemeRole.Tertiary);
            var srBody = CreateText(subRad.transform, "Body", "Pair matching secondaries for Gold, Emerald & Violet.", 12.5f, FontStyles.Normal, TextAlignmentOptions.TopLeft, new Vector2(132f, 58f), bodyFont);
            srBody.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -12f);
            var srBodyTmp = srBody.GetComponent<TextMeshProUGUI>();
            srBodyTmp.textWrappingMode = TextWrappingModes.Normal;
            srBodyTmp.color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(srBody, ThemeRole.OnSurfaceVariant);

            var subNova = CreateStudioCard(mgCard2.transform, "SupernovaCol", new Vector2(81f, -14f), new Vector2(154f, 98f), ThemeRole.CardSurface, ThemeRole.OutlineVariant, sp.r16, 0f, outlineWidth: 1f);
            var snLbl = CreateText(subNova.transform, "Label", "SUPERNOVA", 11f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(132f, 16f), bodyFont);
            snLbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 29f); snLbl.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.Primary;
            ThemedGraphic.Attach(snLbl, ThemeRole.Primary);
            var snBody = CreateText(subNova.transform, "Body", "Merge 2 Prisms to clear a 3x3 board blast!", 12.5f, FontStyles.Normal, TextAlignmentOptions.TopLeft, new Vector2(132f, 58f), bodyFont);
            snBody.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -12f);
            var snBodyTmp = snBody.GetComponent<TextMeshProUGUI>();
            snBodyTmp.textWrappingMode = TextWrappingModes.Normal;
            snBodyTmp.color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(snBody, ThemeRole.OnSurfaceVariant);

            // Card 3: 3. Studio Boosters
            var mgCard3 = CreateStudioCard(mixGuideTabGo.transform, "StudioBoostersCard", Vector2.zero, new Vector2(ContentWidth, 124f), ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            AddLayoutSize(mgCard3, ContentWidth, 124f);
            var mg3Title = CreateText(mgCard3.transform, "Title", "3. Studio Boosters", 16f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(318f, 22f), bodyFont);
            mg3Title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 36f);
            mg3Title.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(mg3Title, ThemeRole.OnSurface);

            CreateMixGuideBoosterCard(mgCard3.transform, "UndoCard", new Vector2(-108f, -18f), sp.undo, "Undo", ThemeRole.Secondary, sp.r16, bodyFont);
            CreateMixGuideBoosterCard(mgCard3.transform, "ShuffleCard", new Vector2(0f, -18f), sp.shuffle, "Shuffle", ThemeRole.StudioTeal, sp.r16, bodyFont);
            CreateMixGuideBoosterCard(mgCard3.transform, "BleachCard", new Vector2(108f, -18f), sp.bleach, "Bleach", ThemeRole.Primary, sp.r16, bodyFont);

            // --- TAB 3: RANKINGS ---
            var rankingsTabGo = CreateFullScreenPanel(tabHostGo.transform, "RankingsTabView");
            rankingsTabGo.SetActive(false);

            var lbTabsCard = CreateStudioCard(rankingsTabGo.transform, "RankTabsBar", Vector2.zero, new Vector2(ContentWidth, 42f), ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, sp.r16, 0f, outlineWidth: 1f);
            var lbtRect = lbTabsCard.GetComponent<RectTransform>();
            lbtRect.anchorMin = new Vector2(0.5f, 1f); lbtRect.anchorMax = new Vector2(0.5f, 1f);
            lbtRect.anchoredPosition = new Vector2(0f, -21f);

            var (tabAllBtn, tabAllBg, tabAllTxt) = CreateSegmentTabBtn(lbTabsCard.transform, "TabClassic", "Classic", new Vector2(-112f, 0f), new Vector2(110f, 34f), sp.r12, bodyFont, true);
            var (tabDailyBtn, tabDailyBg, tabDailyTxt) = CreateSegmentTabBtn(lbTabsCard.transform, "TabDaily", "Daily", new Vector2(0f, 0f), new Vector2(110f, 34f), sp.r12, bodyFont, false);
            var (tabLevelBtn, tabLevelBg, tabLevelTxt) = CreateSegmentTabBtn(lbTabsCard.transform, "TabStars", "Stars", new Vector2(112f, 0f), new Vector2(110f, 34f), sp.r12, bodyFont, false);

            var lbListCard = CreateStudioCard(rankingsTabGo.transform, "LeaderboardListCard", Vector2.zero, new Vector2(ContentWidth, 280f), ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            var llRect = lbListCard.GetComponent<RectTransform>();
            llRect.anchorMin = Vector2.zero; llRect.anchorMax = Vector2.one;
            llRect.offsetMin = new Vector2(0f, 84f); llRect.offsetMax = new Vector2(0f, -54f);

            var lbScrollGo = CreateFullScreenPanel(lbListCard.transform, "Scroll");
            var lbHitImg = lbScrollGo.AddComponent<Image>();
            lbHitImg.color = Color.clear; lbHitImg.raycastTarget = true;
            var lbScroll = lbScrollGo.AddComponent<ScrollRect>(); lbScroll.horizontal = false; lbScroll.vertical = true;
            lbScroll.decelerationRate = 0.25f; lbScroll.scrollSensitivity = 28f;
            var lbVp = CreateFullScreenPanel(lbScrollGo.transform, "Viewport"); lbVp.AddComponent<RectMask2D>();
            var lbListContainer = CreateAnchoredTopRect(lbVp.transform, "Container", 0f, 318f, 300f);
            var lbContRect = lbListContainer.GetComponent<RectTransform>();
            lbContRect.pivot = new Vector2(0.5f, 1f);
            lbContRect.anchoredPosition = Vector2.zero;
            var lbVlg = lbListContainer.AddComponent<VerticalLayoutGroup>();
            lbVlg.spacing = 2f; lbVlg.childControlWidth = false; lbVlg.childControlHeight = false;
            lbListContainer.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            lbScroll.viewport = lbVp.GetComponent<RectTransform>();
            lbScroll.content = lbListContainer.GetComponent<RectTransform>();

            var lbRowPrefab = BuildLeaderboardRow(lbListContainer.transform, sp.circle ?? sp.pill, bodyFont);
            lbRowPrefab.SetActive(false);

            var lbEmptyGo = CreateFullScreenPanel(lbListCard.transform, "EmptyState");
            var lbEmptyMsg = CreateText(lbEmptyGo.transform, "Message", "Connect Google Play Games to view global rankings", 14f, FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(280f, 48f), bodyFont);
            lbEmptyMsg.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 24f);
            var lbEmptyMsgTmp = lbEmptyMsg.GetComponent<TextMeshProUGUI>();
            lbEmptyMsgTmp.textWrappingMode = TextWrappingModes.Normal;
            lbEmptyMsgTmp.color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(lbEmptyMsg, ThemeRole.OnSurfaceVariant);
            var lbEmptyConnGo = CreateStudioSecondaryBtn(lbEmptyGo.transform, "ConnectBtn", "Connect", new Vector2(0f, -26f), new Vector2(130f, 38f), sp.r12, bodyFont, 13f, null, ThemeRole.Secondary);
            lbEmptyGo.SetActive(true);

            // Pinned Your Rank Card
            var yourRankCard = CreateStudioCard(rankingsTabGo.transform, "YourRankCard", Vector2.zero, new Vector2(ContentWidth, 72f), ThemeRole.CardSurface, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            var yrRect = yourRankCard.GetComponent<RectTransform>();
            yrRect.anchorMin = new Vector2(0.5f, 0f); yrRect.anchorMax = new Vector2(0.5f, 0f);
            yrRect.anchoredPosition = new Vector2(0f, 36f);

            var yrTitleGo = CreateText(yourRankCard.transform, "RankTitle", "Your Rank: Unranked", 15f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(210f, 22f), bodyFont);
            yrTitleGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-52f, 10f);
            yrTitleGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(yrTitleGo, ThemeRole.OnSurface);

            var yrSubGo = CreateText(yourRankCard.transform, "AuthStatus", "Connect Google Play Games to compete", 12f, FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(220f, 18f), bodyFont);
            yrSubGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-47f, -11f);
            yrSubGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(yrSubGo, ThemeRole.OnSurfaceVariant);

            var hiddenUserName = CreateText(yourRankCard.transform, "UserName", "Player", 1, FontStyles.Normal, TextAlignmentOptions.Left, Vector2.one, bodyFont); hiddenUserName.SetActive(false);
            var hiddenUserScore = CreateText(yourRankCard.transform, "UserScore", "0", 1, FontStyles.Normal, TextAlignmentOptions.Left, Vector2.one, bodyFont); hiddenUserScore.SetActive(false);

            var gpConnectGo = CreateStudioSecondaryBtn(yourRankCard.transform, "ConnectButton", "Connect", new Vector2(118f, 0f), new Vector2(82f, 34f), sp.r12, bodyFont, 12f, null, ThemeRole.Secondary);

            // Bottom 4-Tab Studio Palette Dock
            var studioDockCard = CreateStudioCard(hubSafeInner.transform, "BottomStudioDock", new Vector2(0f, 34f), new Vector2(ContentWidth, 68f), ThemeRole.CardSurface, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            var sdRect = studioDockCard.GetComponent<RectTransform>();
            sdRect.anchorMin = new Vector2(0.5f, 0f); sdRect.anchorMax = new Vector2(0.5f, 0f);
            sdRect.anchoredPosition = new Vector2(0f, 34f);

            var (navPlayBtn, navPlayBg, navPlayIc, navPlayTxt) = CreateStudioDockTab(studioDockCard.transform, "NavPlay", new Vector2(-126f, 0f), sp.home, "Play", sp.r16, bodyFont, true);
            var (navStagesBtn, navStagesBg, navStagesIc, navStagesTxt) = CreateStudioDockTab(studioDockCard.transform, "NavStages", new Vector2(-42f, 0f), sp.map, "Stages", sp.r16, bodyFont, false);
            var (navGuideBtn, navGuideBg, navGuideIc, navGuideTxt) = CreateStudioDockTab(studioDockCard.transform, "NavGuide", new Vector2(42f, 0f), sp.palette, "Mix Guide", sp.r16, bodyFont, false);
            var (navRankBtn, navRankBg, navRankIc, navRankTxt) = CreateStudioDockTab(studioDockCard.transform, "NavRankings", new Vector2(126f, 0f), sp.trophy, "Rankings", sp.r16, bodyFont, false);

            // =========================================================================
            // 4. DAILY HUB TASK FLOW SCREEN (Contextual Header, NO Bottom Dock)
            // =========================================================================
            var calModalGo = CreateFullScreenPanel(canvasGo.transform, "DailyCalendarModal");
            var calBg = calModalGo.AddComponent<Image>(); calBg.color = ColorFusionTheme.Light.Surface; calBg.raycastTarget = true;
            ThemedGraphic.Attach(calModalGo, ThemeRole.Surface);
            var calSafe = CreateFullScreenPanel(calModalGo.transform, "SafeContent"); calSafe.AddComponent<SafeAreaFitter>();
            var calInner = CreateFullScreenPanel(calSafe.transform, "DailyHubContent");
            var calInnerRect = calInner.GetComponent<RectTransform>();
            calInnerRect.offsetMin = new Vector2(PageMargin, 14f); calInnerRect.offsetMax = new Vector2(-PageMargin, -14f);

            var calHeader = CreateAnchoredTopRect(calInner.transform, "Header", 0f, ContentWidth, 44f);
            var calCloseBtn = CreateStudioIconBtn(calHeader.transform, "BackBtn", sp.back, new Vector2(-ContentWidth * 0.5f + 20f, 0f), 40f, sp.r16).GetComponent<Button>();
            var calHeaderTitle = CreateText(calHeader.transform, "Title", "Daily Hub", 24f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(160f, 34f), displayFont);
            calHeaderTitle.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(calHeaderTitle, ThemeRole.OnSurface);

            var streakPill = CreateStudioCard(calHeader.transform, "StreakPill", new Vector2(ContentWidth * 0.5f - 30f, 0f), new Vector2(60f, 32f), ThemeRole.CardSurface, ThemeRole.OutlineVariant, sp.pill, 0f, outlineWidth: 1f);
            var streakFlame = CreateRect(streakPill.transform, "Flame", new Vector2(-14f, 0f), new Vector2(16f, 16f));
            var sfImg = streakFlame.AddComponent<Image>(); sfImg.sprite = sp.flame; sfImg.color = ColorFusionTheme.Light.Primary; sfImg.preserveAspect = true; sfImg.raycastTarget = false;
            ThemedGraphic.Attach(streakFlame, ThemeRole.Primary);
            var streakTxtGo = CreateText(streakPill.transform, "Text", "0d", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(32f, 20f), bodyFont);
            streakTxtGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(9f, 0f);
            streakTxtGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(streakTxtGo, ThemeRole.OnSurface);

            var calBodyGo = CreateFullScreenPanel(calInner.transform, "DailyBody");
            var calBodyRect = calBodyGo.GetComponent<RectTransform>();
            calBodyRect.offsetMin = Vector2.zero; calBodyRect.offsetMax = new Vector2(0f, -54f);
            var calVlg = calBodyGo.AddComponent<VerticalLayoutGroup>();
            calVlg.spacing = 14f; calVlg.childAlignment = TextAnchor.UpperCenter;
            calVlg.childControlWidth = false; calVlg.childControlHeight = false;

            // December Milestone Card (7 Circular Orbs)
            var milCard = CreateStudioCard(calBodyGo.transform, "MilestoneCard", Vector2.zero, new Vector2(ContentWidth, 128f), ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            AddLayoutSize(milCard, ContentWidth, 128f);
            var milTitleGo = CreateText(milCard.transform, "Title", "December Milestone", 16f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(190f, 22f), bodyFont);
            milTitleGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-62f, 38f);
            milTitleGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(milTitleGo, ThemeRole.OnSurface);

            var milCountGo = CreateText(milCard.transform, "Count", "0 / 7 Solved", 12f, FontStyles.Bold, TextAlignmentOptions.Right, new Vector2(100f, 18f), bodyFont);
            milCountGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(108f, 38f);
            milCountGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.Secondary;
            ThemedGraphic.Attach(milCountGo, ThemeRole.Secondary);

            var orbsRowGo = CreateRect(milCard.transform, "OrbsRow", new Vector2(0f, 2f), new Vector2(318f, 34f));
            for (int i = 0; i < 7; i++)
            {
                bool isReward = i == 6;
                var orb = CreateRect(orbsRowGo.transform, $"Orb_{i + 1}", new Vector2((i - 3) * 46f, 0f), new Vector2(32f, 32f));
                var oImg = orb.AddComponent<Image>(); oImg.sprite = isReward ? sp.pill : (sp.circle ?? sp.pill);
                oImg.color = isReward ? ColorFusionTheme.StudioTeal : ColorFusionTheme.Light.SurfaceContainer; oImg.raycastTarget = false;
                var oTxt = CreateText(orb.transform, "Text", isReward ? "+3" : (i + 1).ToString(), 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(28f, 22f), bodyFont);
                oTxt.GetComponent<TextMeshProUGUI>().color = isReward ? Color.white : ColorFusionTheme.Light.OnSurfaceVariant;
                if (!isReward) ThemedGraphic.Attach(oTxt, ThemeRole.OnSurfaceVariant);
            }
            var milSubGo = CreateText(milCard.transform, "Sub", "Solve 7 days this month to unlock +3 Bleach boosters.", 13f, FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(318f, 20f), bodyFont);
            milSubGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -36f);
            milSubGo.GetComponent<TextMeshProUGUI>().enableAutoSizing = true; milSubGo.GetComponent<TextMeshProUGUI>().fontSizeMin = 10f; milSubGo.GetComponent<TextMeshProUGUI>().fontSizeMax = 13f;
            milSubGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(milSubGo, ThemeRole.OnSurfaceVariant);

            // Today's Challenge Card
            var todayCard = CreateStudioCard(calBodyGo.transform, "TodayCard", Vector2.zero, new Vector2(ContentWidth, 134f), ThemeRole.CardSurface, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            AddLayoutSize(todayCard, ContentWidth, 134f);
            var todayEyeGo = CreateText(todayCard.transform, "Eyebrow", "DEC 12 · SEEDED PUZZLE", 11f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(210f, 16f), bodyFont);
            todayEyeGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-54f, 40f);
            todayEyeGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.Secondary;
            ThemedGraphic.Attach(todayEyeGo, ThemeRole.Secondary);

            var todayTitleGo = CreateText(todayCard.transform, "Title", "Today's Challenge", 20f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(220f, 26f), bodyFont);
            todayTitleGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-49f, 18f);
            todayTitleGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(todayTitleGo, ThemeRole.OnSurface);

            var movesPill = CreateStudioCard(todayCard.transform, "MovesPill", new Vector2(118f, 28f), new Vector2(82f, 26f), ThemeRole.SurfaceContainer, ThemeRole.OutlineVariant, sp.pill, 0f);
            var movesPillTxt = CreateText(movesPill.transform, "Text", "22 Moves", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(74f, 20f), bodyFont);
            movesPillTxt.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(movesPillTxt, ThemeRole.OnSurface);

            var playTodayBtnGo = CreateStudioPrimaryBtn(todayCard.transform, "PlayTodayBtn", "Play Today", new Vector2(0f, -28f), new Vector2(318f, 48f), sp.r16, bodyFont, 15f, sp.play);

            // Past Challenges 4-Column Grid Card
            var pastCard = CreateStudioCard(calBodyGo.transform, "PastChallengesCard", Vector2.zero, new Vector2(ContentWidth, 272f), ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            AddLayoutSize(pastCard, ContentWidth, 272f);

            var pastTitleGo = CreateText(pastCard.transform, "Title", "Past Challenges", 16f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(150f, 22f), bodyFont);
            pastTitleGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-84f, 106f);
            pastTitleGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(pastTitleGo, ThemeRole.OnSurface);

            var calPrevBtn = CreateStudioIconBtn(pastCard.transform, "PrevBtn", sp.chevronLeft, new Vector2(22f, 106f), 26f, sp.r8).GetComponent<Button>();
            var calMonthRangeGo = CreateText(pastCard.transform, "MonthRange", "Dec 1 – Dec 12", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(90f, 20f), bodyFont);
            calMonthRangeGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(82f, 106f);
            calMonthRangeGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(calMonthRangeGo, ThemeRole.OnSurfaceVariant);
            var calNextBtn = CreateStudioIconBtn(pastCard.transform, "NextBtn", sp.chevronRight, new Vector2(142f, 106f), 26f, sp.r8).GetComponent<Button>();

            var calGridGo = CreateRect(pastCard.transform, "CalendarGrid", new Vector2(0f, -16f), new Vector2(318f, 204f));
            var calGridLayout = calGridGo.AddComponent<GridLayoutGroup>();
            calGridLayout.cellSize = new Vector2(73f, 60f); calGridLayout.spacing = new Vector2(8f, 8f);
            calGridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount; calGridLayout.constraintCount = 4;
            for (int i = 0; i < 12; i++)
            {
                var cCell = CreateStudioCard(calGridGo.transform, $"DayCell_{i}", Vector2.zero, new Vector2(73f, 60f), ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, sp.r12, 0f, outlineWidth: 1f);
                cCell.transform.Find("Cap").GetComponent<Image>().raycastTarget = true;
                var cBtn = cCell.AddComponent<Button>(); cBtn.targetGraphic = cCell.transform.Find("Cap").GetComponent<Image>();
                cCell.AddComponent<TactileToyButton>();
                var dNum = CreateText(cCell.transform, "DayNum", $"Dec {i + 1}", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(66f, 16f), bodyFont);
                dNum.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 10f);
                dNum.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
                ThemedGraphic.Attach(dNum, ThemeRole.OnSurface);
                var sTxt = CreateText(cCell.transform, "ScoreTxt", i == 11 ? "Today" : "Play", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(66f, 16f), bodyFont);
                sTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -10f);
                sTxt.GetComponent<TextMeshProUGUI>().color = i == 11 ? ColorFusionTheme.Light.Primary : ColorFusionTheme.Light.OnSurfaceVariant;
                ThemedGraphic.Attach(sTxt, i == 11 ? ThemeRole.Primary : ThemeRole.OnSurfaceVariant);
            }
            calModalGo.SetActive(false);

            // =========================================================================
            // 5. STUDIO SETTINGS & PROFILE TASK FLOW SCREEN (No Bottom Dock)
            // =========================================================================
            var settingsModalGo = CreateFullScreenPanel(canvasGo.transform, "SettingsModal");
            var setBg = settingsModalGo.AddComponent<Image>(); setBg.color = ColorFusionTheme.Light.Surface; setBg.raycastTarget = true;
            ThemedGraphic.Attach(settingsModalGo, ThemeRole.Surface);
            var setSafe = CreateFullScreenPanel(settingsModalGo.transform, "SafeContent"); setSafe.AddComponent<SafeAreaFitter>();
            var setInner = CreateFullScreenPanel(setSafe.transform, "SettingsContent");
            var setInnerRect = setInner.GetComponent<RectTransform>();
            setInnerRect.offsetMin = new Vector2(PageMargin, 14f); setInnerRect.offsetMax = new Vector2(-PageMargin, -14f);

            var setHeader = CreateAnchoredTopRect(setInner.transform, "Header", 0f, ContentWidth, 44f);
            var setCloseBtn = CreateStudioIconBtn(setHeader.transform, "BackBtn", sp.back, new Vector2(-ContentWidth * 0.5f + 20f, 0f), 40f, sp.r16).GetComponent<Button>();
            var setHeaderTitle = CreateText(setHeader.transform, "Title", "Studio Settings", 21f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(246f, 34f), displayFont);
            var setTitleTmp = setHeaderTitle.GetComponent<TextMeshProUGUI>();
            setTitleTmp.enableAutoSizing = true; setTitleTmp.fontSizeMin = 17f; setTitleTmp.fontSizeMax = 22f;
            setTitleTmp.textWrappingMode = TextWrappingModes.NoWrap;
            setTitleTmp.color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(setHeaderTitle, ThemeRole.OnSurface);

            var setBody = CreateFullScreenPanel(setInner.transform, "SettingsBody");
            var setBodyRect = setBody.GetComponent<RectTransform>();
            setBodyRect.offsetMin = new Vector2(0f, 24f); setBodyRect.offsetMax = new Vector2(0f, -54f);
            var setVlg = setBody.AddComponent<VerticalLayoutGroup>();
            setVlg.spacing = 12f; setVlg.childAlignment = TextAnchor.UpperCenter;
            setVlg.childControlWidth = false; setVlg.childControlHeight = false;

            // Player Profile Card
            var profCard = CreateStudioCard(setBody.transform, "PlayerProfileCard", Vector2.zero, new Vector2(ContentWidth, 74f), ThemeRole.CardSurface, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            AddLayoutSize(profCard, ContentWidth, 74f);
            var profAvatar = CreateStudioCard(profCard.transform, "Avatar", new Vector2(-134f, 0f), new Vector2(44f, 44f), ThemeRole.SurfaceContainer, ThemeRole.OutlineVariant, sp.pill, 0f, outlineWidth: 1f);
            var profAvIcon = CreateRect(profAvatar.transform, "Icon", Vector2.zero, new Vector2(22f, 22f));
            var paiImg = profAvIcon.AddComponent<Image>(); paiImg.sprite = sp.user; paiImg.color = ColorFusionTheme.Light.Primary; paiImg.preserveAspect = true; paiImg.raycastTarget = false;
            ThemedGraphic.Attach(profAvIcon, ThemeRole.Primary);

            var profNameGo = CreateText(profCard.transform, "Name", "Player", 16f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(154f, 22f), bodyFont);
            profNameGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-26f, 11f);
            profNameGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(profNameGo, ThemeRole.OnSurface);

            var profSubGo = CreateText(profCard.transform, "Meta", "Local Guest · Lv 1 · 0d Streak", 12f, FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(164f, 18f), bodyFont);
            profSubGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-21f, -10f);
            profSubGo.GetComponent<TextMeshProUGUI>().enableAutoSizing = true; profSubGo.GetComponent<TextMeshProUGUI>().fontSizeMin = 9f; profSubGo.GetComponent<TextMeshProUGUI>().fontSizeMax = 12f;
            profSubGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(profSubGo, ThemeRole.OnSurfaceVariant);

            var profGpBtnGo = CreateStudioSecondaryBtn(profCard.transform, "GooglePlayBtn", "Google Play", new Vector2(114f, 0f), new Vector2(90f, 34f), sp.r12, bodyFont, 12f, null, ThemeRole.Secondary);
            var profGpBtn = profGpBtnGo.GetComponent<Button>();
            var profGpTxt = profGpBtnGo.transform.Find("Cap/Label").GetComponent<TextMeshProUGUI>();

            // Toggles Card (Ambient Music, Sound Effects, Haptic Pulse, Tile Symbols, Daily Reminders)
            var togglesCard = CreateStudioCard(setBody.transform, "TogglesCard", Vector2.zero, new Vector2(ContentWidth, 260f), ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            AddLayoutSize(togglesCard, ContentWidth, 260f);
            var musicToggle = CreateStudioSettingsRow(togglesCard.transform, "MusicRow", new Vector2(0f, 100f), sp.music, ThemeRole.Secondary, "Ambient Music", "Studio puzzle beats", sp.pill, bodyFont);
            var soundToggle = CreateStudioSettingsRow(togglesCard.transform, "SoundRow", new Vector2(0f, 50f), sp.sound, ThemeRole.Secondary, "Sound Effects", "Merge & supernova chimes", sp.pill, bodyFont);
            var hapticsToggle = CreateStudioSettingsRow(togglesCard.transform, "HapticsRow", new Vector2(0f, 0f), sp.haptics, ThemeRole.Secondary, "Haptic Pulse", "Tactile feedback on fusion", sp.pill, bodyFont);
            var symbolsToggle = CreateStudioSettingsRow(togglesCard.transform, "SymbolsRow", new Vector2(0f, -50f), sp.visibility ?? sp.explore, ThemeRole.Primary, "Tile Symbols", "Show R/Y/B letters for colorblind aid", sp.pill, bodyFont);
            var remindersToggle = CreateStudioSettingsRow(togglesCard.transform, "RemindersRow", new Vector2(0f, -100f), sp.bell, ThemeRole.Secondary, "Daily Reminders", "Puzzle & streak alerts", sp.pill, bodyFont);

            // Appearance Card (System / Light / Dark)
            var appCard = CreateStudioCard(setBody.transform, "AppearanceCard", Vector2.zero, new Vector2(ContentWidth, 88f), ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, sp.r24, 0f, outlineWidth: 1f);
            AddLayoutSize(appCard, ContentWidth, 88f);
            var appTitle = CreateText(appCard.transform, "Title", "Appearance", 16f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(318f, 22f), bodyFont);
            appTitle.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 20f);
            appTitle.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(appTitle, ThemeRole.OnSurface);

            var appSeg = CreateStudioCard(appCard.transform, "ThemeSeg", new Vector2(0f, -14f), new Vector2(318f, 40f), ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, sp.r12, 0f, outlineWidth: 1f);
            var (thSysBtn, thSysBg, thSysTxt) = CreateSegmentTabBtn(appSeg.transform, "SystemBtn", "System", new Vector2(-102f, 0f), new Vector2(100f, 32f), sp.r8, bodyFont, true);
            var (thLgtBtn, thLgtBg, thLgtTxt) = CreateSegmentTabBtn(appSeg.transform, "LightBtn", "Light", new Vector2(0f, 0f), new Vector2(100f, 32f), sp.r8, bodyFont, false);
            var (thDrkBtn, thDrkBg, thDrkTxt) = CreateSegmentTabBtn(appSeg.transform, "DarkBtn", "Dark", new Vector2(102f, 0f), new Vector2(100f, 32f), sp.r8, bodyFont, false);

            // Support Footer Row
            var supportRow = CreateRect(setBody.transform, "SupportRow", Vector2.zero, new Vector2(ContentWidth, 44f));
            AddLayoutSize(supportRow, ContentWidth, 44f);
            var privacyBtnGo = CreateStudioSecondaryBtn(supportRow.transform, "PrivacyBtn", "Privacy Policy", new Vector2(-89f, 0f), new Vector2(170f, 44f), sp.r16, bodyFont, 12f, sp.shield, ThemeRole.Secondary);
            var contactBtnGo = CreateStudioSecondaryBtn(supportRow.transform, "ContactBtn", "Contact Us", new Vector2(89f, 0f), new Vector2(170f, 44f), sp.r16, bodyFont, 12f, sp.mail, ThemeRole.Secondary);

            // Version Footer (Source Code Pro)
            var versionFooter = CreateText(setInner.transform, "VersionFooter", "Color Fusion · v1.0.0", 12f, FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(ContentWidth, 18f), monoFont);
            var vfRect = versionFooter.GetComponent<RectTransform>();
            vfRect.anchorMin = new Vector2(0.5f, 0f); vfRect.anchorMax = new Vector2(0.5f, 0f);
            vfRect.anchoredPosition = new Vector2(0f, 10f);
            versionFooter.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(versionFooter, ThemeRole.OnSurfaceVariant);

            settingsModalGo.SetActive(false);

            // =========================================================================
            // 6. EXIT TOAST
            // =========================================================================
            var toastGo = CreateRect(canvasGo.transform, "ExitToast", new Vector2(0f, -350f), new Vector2(280f, 36f));
            var toastImg = toastGo.AddComponent<Image>(); toastImg.sprite = sp.pill; toastImg.type = Image.Type.Sliced;
            toastImg.color = ColorFusionTheme.Light.InverseSurface; toastImg.raycastTarget = false;
            var toastTxtGo = CreateText(toastGo.transform, "Text", "Press BACK again to exit", 13f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(260f, 24f), bodyFont);
            toastTxtGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.InverseOnSurface;
            var toastCg = toastGo.AddComponent<CanvasGroup>(); toastCg.alpha = 0f; toastCg.interactable = false; toastCg.blocksRaycasts = false;
            var exitToast = toastGo.AddComponent<ExitToast>();
            exitToast.CanvasGroup = toastCg; exitToast.MessageText = toastTxtGo.GetComponent<TextMeshProUGUI>();

            // Wire MainMenuController
            var menuController = canvasGo.AddComponent<MainMenuController>();
            var menuSo = new SerializedObject(menuController);
            menuSo.FindProperty("_mainHubPanel").objectReferenceValue = mainHubPanelGo;
            menuSo.FindProperty("_mainHubCanvasGroup").objectReferenceValue = mainHubCanvasGroup;
            menuSo.FindProperty("_playTabView").objectReferenceValue = playTabGo;
            menuSo.FindProperty("_stagesTabView").objectReferenceValue = stagesTabGo;
            menuSo.FindProperty("_mixGuideTabView").objectReferenceValue = mixGuideTabGo;
            menuSo.FindProperty("_rankingsTabView").objectReferenceValue = rankingsTabGo;

            menuSo.FindProperty("_topBarTitleText").objectReferenceValue = topBarTitleTxt;
            menuSo.FindProperty("_profileNameText").objectReferenceValue = hiddenGamerTag.GetComponent<TextMeshProUGUI>();
            menuSo.FindProperty("_profileLevelText").objectReferenceValue = hiddenLvlBadge.GetComponent<TextMeshProUGUI>();
            menuSo.FindProperty("_topBestScoreText").objectReferenceValue = topBestScoreTxt;
            menuSo.FindProperty("_profileButton").objectReferenceValue = profileBtn;
            menuSo.FindProperty("_settingsButton").objectReferenceValue = topSettingsBtn;

            menuSo.FindProperty("_navPlayBtn").objectReferenceValue = navPlayBtn;
            menuSo.FindProperty("_navStagesBtn").objectReferenceValue = navStagesBtn;
            menuSo.FindProperty("_navGuideBtn").objectReferenceValue = navGuideBtn;
            menuSo.FindProperty("_navRankingsBtn").objectReferenceValue = navRankBtn;
            menuSo.FindProperty("_navPlayBg").objectReferenceValue = navPlayBg;
            menuSo.FindProperty("_navStagesBg").objectReferenceValue = navStagesBg;
            menuSo.FindProperty("_navGuideBg").objectReferenceValue = navGuideBg;
            menuSo.FindProperty("_navRankingsBg").objectReferenceValue = navRankBg;
            menuSo.FindProperty("_navPlayIcon").objectReferenceValue = navPlayIc;
            menuSo.FindProperty("_navStagesIcon").objectReferenceValue = navStagesIc;
            menuSo.FindProperty("_navGuideIcon").objectReferenceValue = navGuideIc;
            menuSo.FindProperty("_navRankingsIcon").objectReferenceValue = navRankIc;
            menuSo.FindProperty("_navPlayTxt").objectReferenceValue = navPlayTxt;
            menuSo.FindProperty("_navStagesTxt").objectReferenceValue = navStagesTxt;
            menuSo.FindProperty("_navGuideTxt").objectReferenceValue = navGuideTxt;
            menuSo.FindProperty("_navRankingsTxt").objectReferenceValue = navRankTxt;

            menuSo.FindProperty("_levelAdventurePlayButton").objectReferenceValue = lvlPlayBtn;
            menuSo.FindProperty("_openStageMapButton").objectReferenceValue = openStageMapBtn;
            menuSo.FindProperty("_heroChapterEyebrowText").objectReferenceValue = heroEyebrowTxt;
            menuSo.FindProperty("_levelAdventureTitleText").objectReferenceValue = lvlTitleTxt;
            menuSo.FindProperty("_heroLevelPillText").objectReferenceValue = heroLvPillTxt;
            menuSo.FindProperty("_levelAdventureSubText").objectReferenceValue = lvlSubTxt;
            menuSo.FindProperty("_levelPlayButtonText").objectReferenceValue = lvlPlayBtnTxt;
            menuSo.FindProperty("_heroMixIngABg").objectReferenceValue = mixABg;
            menuSo.FindProperty("_heroMixIngALip").objectReferenceValue = mixALip;
            menuSo.FindProperty("_heroMixIngAText").objectReferenceValue = mixATxt;
            menuSo.FindProperty("_heroMixIngBBg").objectReferenceValue = mixBBg;
            menuSo.FindProperty("_heroMixIngBLip").objectReferenceValue = mixBLip;
            menuSo.FindProperty("_heroMixIngBText").objectReferenceValue = mixBTxt;
            menuSo.FindProperty("_heroMixResultBg").objectReferenceValue = mixResBg;
            menuSo.FindProperty("_heroMixResultLip").objectReferenceValue = mixResLip;
            menuSo.FindProperty("_heroMixResultText").objectReferenceValue = mixResTxt;

            menuSo.FindProperty("_classicPlayButton").objectReferenceValue = clsBtn;
            menuSo.FindProperty("_classicTitleText").objectReferenceValue = clsTitleTxt;
            menuSo.FindProperty("_classicSubText").objectReferenceValue = clsSubTxt;
            menuSo.FindProperty("_dailyChallengePlayButton").objectReferenceValue = dlyBtn;
            menuSo.FindProperty("_dailyTitleText").objectReferenceValue = dlyTitleTxt;
            menuSo.FindProperty("_dailySubText").objectReferenceValue = dlySubTxt;
            menuSo.FindProperty("_dailyCompletedBadge").objectReferenceValue = dlyDoneGo;
            menuSo.FindProperty("_dailyGiftDockButton").objectReferenceValue = dockGiftBtn;
            menuSo.FindProperty("_dailyGiftTitleText").objectReferenceValue = giftTitleTxt;
            menuSo.FindProperty("_dailyGiftBtnLabel").objectReferenceValue = dailyGiftBtnLabel;
            menuSo.FindProperty("_dailyGiftDot").objectReferenceValue = giftDotGo;
            menuSo.FindProperty("_dailyGiftToastText").objectReferenceValue = dailyGiftToastTxt;

            menuSo.FindProperty("_tabAllTimeBtn").objectReferenceValue = tabAllBtn;
            menuSo.FindProperty("_tabDailyBtn").objectReferenceValue = tabDailyBtn;
            menuSo.FindProperty("_tabLevelBtn").objectReferenceValue = tabLevelBtn;
            menuSo.FindProperty("_tabAllTimeBg").objectReferenceValue = tabAllBg;
            menuSo.FindProperty("_tabDailyBg").objectReferenceValue = tabDailyBg;
            menuSo.FindProperty("_tabLevelBg").objectReferenceValue = tabLevelBg;
            menuSo.FindProperty("_tabAllTimeTxt").objectReferenceValue = tabAllTxt;
            menuSo.FindProperty("_tabDailyTxt").objectReferenceValue = tabDailyTxt;
            menuSo.FindProperty("_tabLevelTxt").objectReferenceValue = tabLevelTxt;
            menuSo.FindProperty("_leaderboardListContainer").objectReferenceValue = lbListContainer.transform;
            menuSo.FindProperty("_leaderboardRowPrefab").objectReferenceValue = lbRowPrefab;
            menuSo.FindProperty("_leaderboardEmptyState").objectReferenceValue = lbEmptyGo;
            menuSo.FindProperty("_leaderboardEmptyConnectBtn").objectReferenceValue = lbEmptyConnGo.GetComponent<Button>();
            menuSo.FindProperty("_userRankText").objectReferenceValue = yrTitleGo.GetComponent<TextMeshProUGUI>();
            menuSo.FindProperty("_userNameText").objectReferenceValue = hiddenUserName.GetComponent<TextMeshProUGUI>();
            menuSo.FindProperty("_userScoreText").objectReferenceValue = hiddenUserScore.GetComponent<TextMeshProUGUI>();
            menuSo.FindProperty("_userAuthStatusText").objectReferenceValue = yrSubGo.GetComponent<TextMeshProUGUI>();
            menuSo.FindProperty("_googlePlaySignInButton").objectReferenceValue = gpConnectGo.GetComponent<Button>();

            menuSo.FindProperty("_settingsModal").objectReferenceValue = settingsModalGo;
            menuSo.FindProperty("_closeSettingsButton").objectReferenceValue = setCloseBtn;
            menuSo.FindProperty("_privacyPolicyButton").objectReferenceValue = privacyBtnGo.GetComponent<Button>();
            menuSo.FindProperty("_contactUsButton").objectReferenceValue = contactBtnGo.GetComponent<Button>();
            menuSo.FindProperty("_musicToggle").objectReferenceValue = musicToggle;
            menuSo.FindProperty("_soundToggle").objectReferenceValue = soundToggle;
            menuSo.FindProperty("_hapticsToggle").objectReferenceValue = hapticsToggle;
            menuSo.FindProperty("_tileSymbolsToggle").objectReferenceValue = symbolsToggle;
            menuSo.FindProperty("_remindersToggle").objectReferenceValue = remindersToggle;
            menuSo.FindProperty("_themeSystemBtn").objectReferenceValue = thSysBtn;
            menuSo.FindProperty("_themeLightBtn").objectReferenceValue = thLgtBtn;
            menuSo.FindProperty("_themeDarkBtn").objectReferenceValue = thDrkBtn;
            menuSo.FindProperty("_themeSystemBg").objectReferenceValue = thSysBg;
            menuSo.FindProperty("_themeLightBg").objectReferenceValue = thLgtBg;
            menuSo.FindProperty("_themeDarkBg").objectReferenceValue = thDrkBg;
            menuSo.FindProperty("_themeSystemTxt").objectReferenceValue = thSysTxt;
            menuSo.FindProperty("_themeLightTxt").objectReferenceValue = thLgtTxt;
            menuSo.FindProperty("_themeDarkTxt").objectReferenceValue = thDrkTxt;

            menuSo.FindProperty("_profileModalNameText").objectReferenceValue = profNameGo.GetComponent<TextMeshProUGUI>();
            menuSo.FindProperty("_profileModalBestText").objectReferenceValue = profSubGo.GetComponent<TextMeshProUGUI>();
            menuSo.FindProperty("_profilePlayGamesButton").objectReferenceValue = profGpBtn;
            menuSo.FindProperty("_profilePlayGamesStatusText").objectReferenceValue = profGpTxt;

            menuSo.FindProperty("_dailyArchiveButton").objectReferenceValue = dailyArchiveBtn;
            menuSo.FindProperty("_dailyCalendarModal").objectReferenceValue = calModalGo;
            menuSo.FindProperty("_closeDailyCalendarButton").objectReferenceValue = calCloseBtn;
            menuSo.FindProperty("_calendarPrevMonthButton").objectReferenceValue = calPrevBtn;
            menuSo.FindProperty("_calendarNextMonthButton").objectReferenceValue = calNextBtn;
            menuSo.FindProperty("_calendarMonthTitleText").objectReferenceValue = calMonthRangeGo.GetComponent<TextMeshProUGUI>();
            menuSo.FindProperty("_calendarGridContainer").objectReferenceValue = calGridGo.transform;
            menuSo.FindProperty("_dailyHubStreakText").objectReferenceValue = streakTxtGo.GetComponent<TextMeshProUGUI>();
            menuSo.FindProperty("_dailyHubMilestoneTitleText").objectReferenceValue = milTitleGo.GetComponent<TextMeshProUGUI>();
            menuSo.FindProperty("_dailyHubMilestoneCountText").objectReferenceValue = milCountGo.GetComponent<TextMeshProUGUI>();
            menuSo.FindProperty("_dailyHubMilestoneOrbs").objectReferenceValue = orbsRowGo.transform;
            menuSo.FindProperty("_dailyHubMilestoneSubText").objectReferenceValue = milSubGo.GetComponent<TextMeshProUGUI>();
            menuSo.FindProperty("_dailyHubTodayEyebrowText").objectReferenceValue = todayEyeGo.GetComponent<TextMeshProUGUI>();
            menuSo.FindProperty("_dailyHubTodayTitleText").objectReferenceValue = todayTitleGo.GetComponent<TextMeshProUGUI>();
            menuSo.FindProperty("_dailyHubTodaySubText").objectReferenceValue = movesPillTxt.GetComponent<TextMeshProUGUI>();
            menuSo.FindProperty("_dailyHubTodayPlayButton").objectReferenceValue = playTodayBtnGo.GetComponent<Button>();
            menuSo.FindProperty("_dailyHubTodayPlayLabel").objectReferenceValue = playTodayBtnGo.transform.Find("Cap/Label").GetComponent<TextMeshProUGUI>();
            menuSo.FindProperty("_dailyHubTodayPlayIcon").objectReferenceValue = playTodayBtnGo.transform.Find("Cap/Icon")?.GetComponent<Image>();
            menuSo.FindProperty("_playIconSprite").objectReferenceValue = sp.play;
            menuSo.FindProperty("_replayIconSprite").objectReferenceValue = sp.replay ?? sp.refresh;

            menuSo.FindProperty("_stageFilterAllBtn").objectReferenceValue = stageFilterAllBtn;
            menuSo.FindProperty("_stageFilterReplayBtn").objectReferenceValue = stageFilterReplayBtn;
            menuSo.FindProperty("_stageFilterAllBg").objectReferenceValue = stageFilterAllBg;
            menuSo.FindProperty("_stageFilterReplayBg").objectReferenceValue = stageFilterReplayBg;
            menuSo.FindProperty("_stageFilterAllTxt").objectReferenceValue = stageFilterAllTxt;
            menuSo.FindProperty("_stageFilterReplayTxt").objectReferenceValue = stageFilterReplayTxt;
            menuSo.FindProperty("_stageMapContentContainer").objectReferenceValue = stageContentGo.transform;
            menuSo.FindProperty("_stageEmptyState").objectReferenceValue = stageEmptyGo;
            menuSo.ApplyModifiedProperties();

            // =========================================================================
            // 7. CORE MANAGERS & DEDICATED NOTIFICATION SERVICE
            // =========================================================================
            var managersGo = new GameObject("Managers");
            var audioService = managersGo.AddComponent<AudioService>();
            var hapticService = managersGo.AddComponent<HapticService>();
            var scoreManager = managersGo.AddComponent<ScoreManager>();
            var levelManager = managersGo.AddComponent<LevelManager>();
            var dailyManager = managersGo.AddComponent<DailyChallengeManager>();
            var leaderboardService = managersGo.AddComponent<LeaderboardService>();
            var adService = managersGo.AddComponent<AdService>();
            var boosterManager = managersGo.AddComponent<BoosterManager>();

            var notifGo = new GameObject("NotificationService");
            notifGo.AddComponent<NotificationService>();

            var gameManager = managersGo.AddComponent<GameManager>();
            var gmSo = new SerializedObject(gameManager);
            gmSo.FindProperty("_boardController").objectReferenceValue = boardController;
            gmSo.FindProperty("_scoreManager").objectReferenceValue = scoreManager;
            gmSo.FindProperty("_levelManager").objectReferenceValue = levelManager;
            gmSo.FindProperty("_dailyManager").objectReferenceValue = dailyManager;
            gmSo.FindProperty("_uiController").objectReferenceValue = uiController;
            gmSo.FindProperty("_menuController").objectReferenceValue = menuController;
            gmSo.FindProperty("_audioService").objectReferenceValue = audioService;
            gmSo.FindProperty("_hapticService").objectReferenceValue = hapticService;
            gmSo.FindProperty("_adService").objectReferenceValue = adService;
            gmSo.FindProperty("_boosterManager").objectReferenceValue = boosterManager;
            gmSo.FindProperty("_leaderboardService").objectReferenceValue = leaderboardService;
            gmSo.ApplyModifiedProperties();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ColorFusion] Tactile Studio scene rebuilt at: {ScenePath}");
        }

        private static StudioSprites LoadStudioSprites()
        {
            return new StudioSprites
            {
                r24 = LoadSprite("Assets/UI/Sprites/RoundedRect24.png"),
                r16 = LoadSprite("Assets/UI/Sprites/RoundedRect16.png"),
                r12 = LoadSprite("Assets/UI/Sprites/RoundedRect12.png"),
                r8 = LoadSprite("Assets/UI/Sprites/RoundedRect8.png"),
                pill = LoadSprite("Assets/UI/Sprites/RoundedRectFull.png") ?? LoadSprite("Assets/UI/Sprites/RoundedRect64.png"),
                glow = LoadSprite("Assets/UI/Sprites/RadialGlow128.png"),
                gear = LoadSprite("Assets/UI/Sprites/Icon_Gear.png"),
                star = LoadSprite("Assets/UI/Sprites/Icon_Star.png"),
                music = LoadSprite("Assets/UI/Sprites/Icon_Music.png"),
                sound = LoadSprite("Assets/UI/Sprites/Icon_Sound.png"),
                haptics = LoadSprite("Assets/UI/Sprites/Icon_Haptics.png"),
                bell = LoadSprite("Assets/UI/Sprites/Icon_Bell.png"),
                play = LoadSprite("Assets/UI/Sprites/Icon_Play.png"),
                medal = LoadSprite("Assets/UI/Sprites/Icon_Medal.png"),
                undo = LoadSprite("Assets/UI/Sprites/Icon_Undo.png"),
                shuffle = LoadSprite("Assets/UI/Sprites/Icon_Shuffle.png"),
                bleach = LoadSprite("Assets/UI/Sprites/Icon_Eraser.png") ?? LoadSprite("Assets/UI/Sprites/Icon_Hammer.png"),
                trophy = LoadSprite("Assets/UI/Sprites/Icon_Trophy.png"),
                crown = LoadSprite("Assets/UI/Sprites/Icon_Crown.png"),
                googlePlay = LoadSprite("Assets/UI/Sprites/Icon_GooglePlay.png"),
                gift = LoadSprite("Assets/UI/Sprites/Icon_Gift.png"),
                close = LoadSprite("Assets/UI/Sprites/Icon_Close.png"),
                user = LoadSprite("Assets/UI/Sprites/Icon_User.png"),
                back = LoadSprite("Assets/UI/Sprites/Icon_Back.png"),
                refresh = LoadSprite("Assets/UI/Sprites/Icon_Refresh.png"),
                replay = LoadSprite("Assets/UI/Sprites/Icon_Replay.png"),
                chevronRight = LoadSprite("Assets/UI/Sprites/Icon_ChevronRight.png"),
                chevronLeft = LoadSprite("Assets/UI/Sprites/Icon_ChevronLeft.png"),
                calendar = LoadSprite("Assets/UI/Sprites/Icon_Calendar.png"),
                explore = LoadSprite("Assets/UI/Sprites/Icon_Explore.png"),
                lockIcon = LoadSprite("Assets/UI/Sprites/Icon_Lock.png"),
                map = LoadSprite("Assets/UI/Sprites/Icon_Map.png"),
                flame = LoadSprite("Assets/UI/Sprites/Icon_Flame.png"),
                history = LoadSprite("Assets/UI/Sprites/Icon_History.png"),
                verified = LoadSprite("Assets/UI/Sprites/Icon_Verified.png"),
                home = LoadSprite("Assets/UI/Sprites/Icon_Home.png"),
                palette = LoadSprite("Assets/UI/Sprites/Icon_Palette.png"),
                visibility = LoadSprite("Assets/UI/Sprites/Icon_Visibility.png"),
                shield = LoadSprite("Assets/UI/Sprites/Icon_Shield.png"),
                mail = LoadSprite("Assets/UI/Sprites/Icon_Mail.png"),
                arrowOutward = LoadSprite("Assets/UI/Sprites/Icon_ArrowOutward.png"),
                circle = Resources.Load<Sprite>("Icons/Geo_Circle")
            };
        }

        private static Sprite LoadSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // --- PREFAB BUILDERS (390x884 Tactile Scale) ---

        private static GameObject BuildCellSlotPrefab(Sprite rounded)
        {
            var go = new GameObject("CellSlot");
            go.AddComponent<RectTransform>().sizeDelta = new Vector2(CellSize, CellSize);
            var border = CreateFullScreenPanel(go.transform, "Border");
            var bImg = border.AddComponent<Image>();
            if (rounded != null) { bImg.sprite = rounded; bImg.type = Image.Type.Sliced; }
            bImg.color = ColorFusionTheme.Light.OutlineVariant; bImg.raycastTarget = false;
            ThemedGraphic.Attach(border, ThemeRole.OutlineVariant);

            var fill = CreateRect(go.transform, "Fill", Vector2.zero, new Vector2(CellSize - 2f, CellSize - 2f));
            var fImg = fill.AddComponent<Image>();
            if (rounded != null) { fImg.sprite = rounded; fImg.type = Image.Type.Sliced; }
            fImg.color = ColorFusionTheme.Light.SurfaceContainer; fImg.raycastTarget = false;
            ThemedGraphic.Attach(fill, ThemeRole.SurfaceContainer);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, CellSlotPrefabPath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject BuildTilePrefab(Sprite rounded, Sprite radialGlow, TMP_FontAsset bodyFont)
        {
            var go = new GameObject("TilePrefab");
            go.AddComponent<RectTransform>().sizeDelta = new Vector2(CellSize, CellSize);
            var hitImg = go.AddComponent<Image>();
            hitImg.color = new Color(0f, 0f, 0f, 0.001f); hitImg.raycastTarget = true;

            var selGo = CreateRect(go.transform, "SelectionIndicator", Vector2.zero, new Vector2(CellSize + 6f, CellSize + 6f));
            var selImg = selGo.AddComponent<Image>();
            if (rounded != null) { selImg.sprite = rounded; selImg.type = Image.Type.Sliced; }
            selImg.color = ColorFusionTheme.Light.OnSurface; selImg.raycastTarget = false;
            selGo.SetActive(false);

            var shadowGo = CreateRect(go.transform, "ShadowBase", new Vector2(0f, -4f), new Vector2(CellSize, CellSize));
            var shadowImg = shadowGo.AddComponent<Image>();
            if (rounded != null) { shadowImg.sprite = rounded; shadowImg.type = Image.Type.Sliced; }
            shadowImg.color = ColorPalette.GetLipColor(ColorType.Red); shadowImg.raycastTarget = false;

            var capGo = CreateRect(go.transform, "Cap", Vector2.zero, new Vector2(CellSize, CellSize));
            var bgImg = capGo.AddComponent<Image>();
            if (rounded != null) { bgImg.sprite = rounded; bgImg.type = Image.Type.Sliced; }
            bgImg.color = ColorPalette.GetStyle(ColorType.Red).FillColor; bgImg.raycastTarget = false;

            var iconGo = CreateRect(capGo.transform, "GeometricIcon", new Vector2(0f, 10f), new Vector2(28f, 28f));
            var iconImg = iconGo.AddComponent<Image>();
            iconImg.preserveAspect = true; iconImg.raycastTarget = false;

            var symGo = CreateText(capGo.transform, "SymbolText", "R", 10f, FontStyles.Bold, TextAlignmentOptions.TopLeft, new Vector2(18f, 14f), bodyFont);
            symGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-22f, 24f);
            var symTxt = symGo.GetComponent<TextMeshProUGUI>(); symTxt.raycastTarget = false;

            var labelGo = CreateText(capGo.transform, "LabelText", "RED", 11f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(CellSize - 8f, 18f), bodyFont);
            labelGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -18f);
            var tmp = labelGo.GetComponent<TextMeshProUGUI>();
            tmp.enableAutoSizing = true; tmp.fontSizeMin = 8f; tmp.fontSizeMax = 11f; tmp.raycastTarget = false;

            var glowGo = CreateRect(capGo.transform, "GlowOverlay", Vector2.zero, new Vector2(CellSize, CellSize));
            var glowImg = glowGo.AddComponent<Image>();
            if (radialGlow != null) glowImg.sprite = radialGlow;
            glowImg.color = new Color(1f, 1f, 1f, 0f); glowImg.raycastTarget = false;

            var tv = go.AddComponent<TileView>();
            tv.BackgroundImage = bgImg;
            tv.BorderImage = shadowImg;
            tv.GeometricIconImage = iconImg;
            tv.GlowOverlayImage = glowImg;
            tv.SelectionIndicator = selGo;
            tv.LabelText = tmp;
            tv.SymbolText = symTxt;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, TilePrefabPath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject BuildFloatingPopupPrefab(TMP_FontAsset font)
        {
            var go = new GameObject("FloatingPopup");
            go.AddComponent<RectTransform>().sizeDelta = new Vector2(140f, 28f);
            var cg = go.AddComponent<CanvasGroup>();
            var txtGo = CreateText(go.transform, "PopupText", "+20", 15f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(140f, 28f), font);
            var tmp = txtGo.GetComponent<TextMeshProUGUI>();
            tmp.enableAutoSizing = true; tmp.fontSizeMin = 11f; tmp.fontSizeMax = 17f;

            var popup = go.AddComponent<FloatingPopup>();
            popup.PopupText = tmp;
            popup.CanvasGroup = cg;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, FloatingPopupPrefabPath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject BuildShockwavePrefab(Sprite radialGlow)
        {
            var go = new GameObject("Shockwave");
            go.AddComponent<RectTransform>().sizeDelta = new Vector2(CellSize, CellSize);
            var img = go.AddComponent<Image>();
            if (radialGlow != null) img.sprite = radialGlow;
            img.color = Color.white; img.raycastTarget = false;
            var sw = go.AddComponent<ShockwaveEffect>();
            sw.RingImage = img;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, ShockwavePrefabPath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        // --- UI COMPONENT HELPERS ---

        private static GameObject CreateFullScreenPanel(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            return go;
        }

        private static GameObject CreateRect(Transform parent, string name, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchoredPosition = anchoredPos; rect.sizeDelta = size;
            return go;
        }

        private static GameObject CreateAnchoredTopRect(Transform parent, string name, float topOffset, float width, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f); rect.anchorMax = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -topOffset - height * 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            return go;
        }

        private static void AddLayoutSize(GameObject go, float width, float height)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.preferredWidth = width; le.preferredHeight = height;
        }

        private static GameObject CreateText(Transform parent, string name, string text, float fontSize, FontStyles style, TextAlignmentOptions align, Vector2 size, TMP_FontAsset font)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>().sizeDelta = size;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text; tmp.fontSize = fontSize; tmp.fontStyle = style;
            tmp.alignment = align; tmp.raycastTarget = false;
            return go;
        }

        private static GameObject CreateStudioCard(Transform parent, string name, Vector2 pos, Vector2 size, ThemeRole fillRole, ThemeRole borderRole, Sprite rounded, float lipHeight, float outlineWidth = 0f)
        {
            var root = CreateRect(parent, name, pos, size);
            if (outlineWidth > 0f)
            {
                var borderGo = CreateRect(root.transform, "Border", Vector2.zero, Vector2.zero);
                var bRect = borderGo.GetComponent<RectTransform>();
                bRect.anchorMin = Vector2.zero; bRect.anchorMax = Vector2.one;
                bRect.offsetMin = new Vector2(-outlineWidth, -outlineWidth);
                bRect.offsetMax = new Vector2(outlineWidth, outlineWidth);
                var bLe = borderGo.AddComponent<LayoutElement>(); bLe.ignoreLayout = true;
                var bImg = borderGo.AddComponent<Image>();
                if (rounded != null) { bImg.sprite = rounded; bImg.type = Image.Type.Sliced; }
                bImg.color = ColorFusionTheme.GetColor(borderRole); bImg.raycastTarget = false;
                ThemedGraphic.Attach(borderGo, borderRole);
            }
            if (lipHeight > 0.01f)
            {
                var lipGo = CreateRect(root.transform, "Lip", Vector2.zero, Vector2.zero);
                var lRect = lipGo.GetComponent<RectTransform>();
                lRect.anchorMin = Vector2.zero; lRect.anchorMax = Vector2.one;
                lRect.offsetMin = new Vector2(0f, -lipHeight);
                lRect.offsetMax = new Vector2(0f, -lipHeight);
                var lLe = lipGo.AddComponent<LayoutElement>(); lLe.ignoreLayout = true;
                var lipImg = lipGo.AddComponent<Image>();
                if (rounded != null) { lipImg.sprite = rounded; lipImg.type = Image.Type.Sliced; }
                lipImg.color = ColorFusionTheme.GetColor(borderRole); lipImg.raycastTarget = false;
                ThemedGraphic.Attach(lipGo, borderRole);
            }
            var capGo = CreateRect(root.transform, "Cap", Vector2.zero, Vector2.zero);
            var cRect = capGo.GetComponent<RectTransform>();
            cRect.anchorMin = Vector2.zero; cRect.anchorMax = Vector2.one;
            cRect.offsetMin = Vector2.zero; cRect.offsetMax = Vector2.zero;
            var cLe = capGo.AddComponent<LayoutElement>(); cLe.ignoreLayout = true;
            var capImg = capGo.AddComponent<Image>();
            if (rounded != null) { capImg.sprite = rounded; capImg.type = Image.Type.Sliced; }
            capImg.color = ColorFusionTheme.GetColor(fillRole); capImg.raycastTarget = false;
            ThemedGraphic.Attach(capGo, fillRole);
            return root;
        }

        private static GameObject CreateStudioIconBtn(Transform parent, string name, Sprite icon, Vector2 pos, float size, Sprite rounded)
        {
            var root = CreateStudioCard(parent, name, pos, new Vector2(size, size), ThemeRole.CardSurface, ThemeRole.OutlineVariant, rounded, 0f, outlineWidth: 1f);
            var capImg = root.transform.Find("Cap").GetComponent<Image>(); capImg.raycastTarget = true;
            var btn = root.AddComponent<Button>(); btn.targetGraphic = capImg;
            root.AddComponent<TactileToyButton>();
            if (icon != null)
            {
                var icGo = CreateRect(root.transform.Find("Cap"), "Icon", Vector2.zero, new Vector2(size * 0.50f, size * 0.50f));
                var icImg = icGo.AddComponent<Image>(); icImg.sprite = icon; icImg.color = ColorFusionTheme.Light.OnSurface; icImg.preserveAspect = true; icImg.raycastTarget = false;
                ThemedGraphic.Attach(icGo, ThemeRole.OnSurface);
            }
            return root;
        }

        private static GameObject CreateStudioPrimaryBtn(Transform parent, string name, string label, Vector2 pos, Vector2 size, Sprite rounded, TMP_FontAsset font, float fontSize, Sprite icon = null, bool iconOnRight = false)
        {
            var root = CreateStudioCard(parent, name, pos, size, ThemeRole.PrimaryAction, ThemeRole.PrimaryLip, rounded, 4f);
            var capGo = root.transform.Find("Cap").gameObject;
            var capImg = capGo.GetComponent<Image>(); capImg.raycastTarget = true;
            var btn = root.AddComponent<Button>(); btn.targetGraphic = capImg;
            root.AddComponent<TactileToyButton>();

            var hlg = capGo.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f; hlg.padding = new RectOffset(14, 14, 0, 0); hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false; hlg.childControlHeight = false;

            GameObject iconGo = null;
            if (icon != null)
            {
                iconGo = CreateRect(capGo.transform, "Icon", Vector2.zero, new Vector2(18f, 18f));
                var icImg = iconGo.AddComponent<Image>(); icImg.sprite = icon; icImg.color = ColorFusionTheme.Light.OnPrimary; icImg.preserveAspect = true; icImg.raycastTarget = false;
                ThemedGraphic.Attach(iconGo, ThemeRole.OnPrimaryAction);
            }

            var lblGo = CreateText(capGo.transform, "Label", label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(size.x - 56f, size.y - 8f), font);
            var lblTxt = lblGo.GetComponent<TextMeshProUGUI>();
            lblTxt.enableAutoSizing = true; lblTxt.fontSizeMin = 12f; lblTxt.fontSizeMax = fontSize;
            lblTxt.color = ColorFusionTheme.Light.OnPrimary;
            ThemedGraphic.Attach(lblGo, ThemeRole.OnPrimaryAction);

            if (iconGo != null && iconOnRight) iconGo.transform.SetAsLastSibling();
            return root;
        }

        private static GameObject CreateStudioSecondaryBtn(Transform parent, string name, string label, Vector2 pos, Vector2 size, Sprite rounded, TMP_FontAsset font, float fontSize, Sprite icon = null, ThemeRole textRole = ThemeRole.OnSurface)
        {
            var root = CreateStudioCard(parent, name, pos, size, ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, rounded, 0f, outlineWidth: 1f);
            var capGo = root.transform.Find("Cap").gameObject;
            var capImg = capGo.GetComponent<Image>(); capImg.raycastTarget = true;
            var btn = root.AddComponent<Button>(); btn.targetGraphic = capImg;
            root.AddComponent<TactileToyButton>();

            var hlg = capGo.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f; hlg.padding = new RectOffset(10, 10, 0, 0); hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false; hlg.childControlHeight = false;

            if (icon != null)
            {
                var iconGo = CreateRect(capGo.transform, "Icon", Vector2.zero, new Vector2(16f, 16f));
                var icImg = iconGo.AddComponent<Image>(); icImg.sprite = icon; icImg.color = ColorFusionTheme.GetColor(textRole); icImg.preserveAspect = true; icImg.raycastTarget = false;
                ThemedGraphic.Attach(iconGo, textRole);
            }

            float lblW = icon != null ? size.x - 42f : size.x - 16f;
            var lblGo = CreateText(capGo.transform, "Label", label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(lblW, size.y - 6f), font);
            var lblTxt = lblGo.GetComponent<TextMeshProUGUI>();
            lblTxt.enableAutoSizing = true; lblTxt.fontSizeMin = 10f; lblTxt.fontSizeMax = fontSize;
            lblTxt.color = ColorFusionTheme.GetColor(textRole);
            ThemedGraphic.Attach(lblGo, textRole);
            return root;
        }

        private static (Image bg, Image lip, TextMeshProUGUI text) CreateMiniTactileTile(Transform parent, string name, Vector2 pos, float size, ColorType color, Sprite rounded, TMP_FontAsset font)
        {
            TileVisualStyle st = ColorPalette.GetStyle(color);
            var root = CreateRect(parent, name, pos, new Vector2(size, size));
            float lipOffset = Mathf.Clamp(size * 0.07f, 2.5f, 4f);
            var lip = CreateRect(root.transform, "Lip", new Vector2(0f, -lipOffset), new Vector2(size, size));
            var lipImg = lip.AddComponent<Image>(); if (rounded != null) { lipImg.sprite = rounded; lipImg.type = Image.Type.Sliced; }
            lipImg.color = st.BorderColor; lipImg.raycastTarget = false;

            var cap = CreateRect(root.transform, "Cap", Vector2.zero, new Vector2(size, size));
            var capImg = cap.AddComponent<Image>(); if (rounded != null) { capImg.sprite = rounded; capImg.type = Image.Type.Sliced; }
            capImg.color = st.FillColor; capImg.raycastTarget = false;

            float cornerSz = Mathf.Max(12f, size * 0.30f);
            var cornerGo = CreateText(cap.transform, "Corner", st.Symbol, Mathf.Clamp(size * 0.19f, 6.5f, 10f), FontStyles.Bold, TextAlignmentOptions.TopLeft, new Vector2(cornerSz, cornerSz), font);
            var cornerRect = cornerGo.GetComponent<RectTransform>();
            cornerRect.anchorMin = new Vector2(0f, 1f); cornerRect.anchorMax = new Vector2(0f, 1f);
            cornerRect.anchoredPosition = new Vector2(cornerSz * 0.5f + size * 0.08f, -cornerSz * 0.5f - size * 0.06f);
            var cornerTmp = cornerGo.GetComponent<TextMeshProUGUI>();
            cornerTmp.textWrappingMode = TextWrappingModes.NoWrap;
            cornerTmp.color = st.TextColor;

            float iconSize = size * 0.44f;
            var iconGo = CreateRect(cap.transform, "Icon", new Vector2(0f, size * 0.06f), new Vector2(iconSize, iconSize));
            var iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = !string.IsNullOrEmpty(st.IconResourcePath) ? Resources.Load<Sprite>(st.IconResourcePath) : null;
            iconImg.color = st.IconColor;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            iconImg.enabled = iconImg.sprite != null;

            float lblMax = Mathf.Clamp(size * 0.17f, 6.5f, 9.5f);
            var txtGo = CreateText(cap.transform, "Symbol", st.Label, lblMax, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(size - 4f, size * 0.28f), font);
            txtGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -size * 0.30f);
            var txt = txtGo.GetComponent<TextMeshProUGUI>();
            txt.enableAutoSizing = true; txt.fontSizeMin = 5f; txt.fontSizeMax = lblMax;
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            txt.color = st.TextColor;
            return (capImg, lipImg, txt);
        }

        private static (Button btn, Image bg, Image icon, TextMeshProUGUI label) CreateStudioDockTab(Transform parent, string name, Vector2 pos, Sprite icon, string label, Sprite rounded, TMP_FontAsset font, bool active)
        {
            var go = CreateRect(parent, name, pos, new Vector2(78f, 54f));
            var bgImg = go.AddComponent<Image>();
            if (rounded != null) { bgImg.sprite = rounded; bgImg.type = Image.Type.Sliced; }
            bgImg.color = active ? ColorFusionTheme.Light.SurfaceContainer : new Color(0f, 0f, 0f, 0f);
            bgImg.raycastTarget = true;
            var btn = go.AddComponent<Button>(); btn.targetGraphic = bgImg; btn.transition = Selectable.Transition.None;

            Color fg = active ? ColorFusionTheme.Light.Primary : ColorFusionTheme.Light.OnSurfaceVariant;
            var icGo = CreateRect(go.transform, "Icon", new Vector2(0f, 9f), new Vector2(20f, 20f));
            var icImg = icGo.AddComponent<Image>(); icImg.sprite = icon; icImg.color = fg; icImg.preserveAspect = true; icImg.raycastTarget = false;

            var lblGo = CreateText(go.transform, "Label", label, 11f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(74f, 16f), font);
            lblGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -15f);
            var txt = lblGo.GetComponent<TextMeshProUGUI>(); txt.color = fg;
            return (btn, bgImg, icImg, txt);
        }

        private static (Button btn, Image bg, TextMeshProUGUI txt) CreateSegmentTabBtn(Transform parent, string name, string label, Vector2 pos, Vector2 size, Sprite rounded, TMP_FontAsset font, bool active)
        {
            var go = CreateRect(parent, name, pos, size);
            var img = go.AddComponent<Image>();
            if (rounded != null) { img.sprite = rounded; img.type = Image.Type.Sliced; }
            img.color = active ? ColorFusionTheme.Light.SurfaceContainerLowest : new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = true;
            var btn = go.AddComponent<Button>(); btn.targetGraphic = img; btn.transition = Selectable.Transition.None;
            var lbl = CreateText(go.transform, "Label", label, 12f, FontStyles.Bold, TextAlignmentOptions.Center, size - new Vector2(8f, 4f), font);
            var txt = lbl.GetComponent<TextMeshProUGUI>();
            txt.color = active ? ColorFusionTheme.Light.Primary : ColorFusionTheme.Light.OnSurfaceVariant;
            return (btn, img, txt);
        }

        private static (Button btn, TextMeshProUGUI badge, Image capImg) CreateStudioBoosterButton(Transform parent, string name, Vector2 pos, Vector2 size, Sprite icon, string label, ThemeRole accentRole, Sprite roundedBtn, Sprite roundedPill, TMP_FontAsset font)
        {
            var root = CreateStudioCard(parent, name, pos, size, ThemeRole.SurfaceContainerLow, ThemeRole.OutlineVariant, roundedBtn, 0f, outlineWidth: 1f);
            var capGo = root.transform.Find("Cap").gameObject;
            var capImg = capGo.GetComponent<Image>(); capImg.raycastTarget = true;
            var btn = root.AddComponent<Button>(); btn.targetGraphic = capImg;
            root.AddComponent<TactileToyButton>();

            var icGo = CreateRect(capGo.transform, "Icon", new Vector2(0f, 10f), new Vector2(22f, 22f));
            var icImg = icGo.AddComponent<Image>(); icImg.sprite = icon; icImg.color = ColorFusionTheme.GetColor(accentRole); icImg.preserveAspect = true; icImg.raycastTarget = false;
            ThemedGraphic.Attach(icGo, accentRole);

            var lblGo = CreateText(capGo.transform, "Label", label, 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(size.x - 10f, 18f), font);
            lblGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -15f);
            lblGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(lblGo, ThemeRole.OnSurface);

            // Top-right circular count pill (-top-2 -right-1)
            var badgeGo = CreateRect(root.transform, "Badge", new Vector2(size.x * 0.5f - 6f, size.y * 0.5f - 2f), new Vector2(22f, 22f));
            var bImg = badgeGo.AddComponent<Image>(); bImg.sprite = roundedPill; bImg.type = Image.Type.Sliced; bImg.color = ColorFusionTheme.GetColor(accentRole); bImg.raycastTarget = false;
            ThemedGraphic.Attach(badgeGo, accentRole);
            var bTxtGo = CreateText(badgeGo.transform, "Text", "3", 11f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(20f, 18f), font);
            var bTxt = bTxtGo.GetComponent<TextMeshProUGUI>();
            bTxt.color = accentRole == ThemeRole.StudioTeal ? ColorFusionTheme.Light.OnSurface : ColorFusionTheme.Light.OnPrimary;
            return (btn, bTxt, capImg);
        }

        private static void CreateMixEquationRow(Transform parent, string name, Vector2 pos, ColorType a, ColorType b, ColorType res, Sprite rowRounded, Sprite tileRounded, Sprite arrow, TMP_FontAsset font)
        {
            var row = CreateStudioCard(parent, name, pos, new Vector2(318f, 44f), ThemeRole.CardSurface, ThemeRole.OutlineVariant, rowRounded, 0f);
            CreateMiniTactileTile(row.transform, "A", new Vector2(-126f, 1.5f), 36f, a, tileRounded, font);
            var pTxt = CreateText(row.transform, "Plus", "+", 14f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(14f, 20f), font);
            pTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(-98f, 0f); pTxt.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(pTxt, ThemeRole.OnSurfaceVariant);

            CreateMiniTactileTile(row.transform, "B", new Vector2(-70f, 1.5f), 36f, b, tileRounded, font);
            var arrGo = CreateRect(row.transform, "Arrow", new Vector2(-42f, 0f), new Vector2(15f, 15f));
            var arrImg = arrGo.AddComponent<Image>(); arrImg.sprite = arrow; arrImg.color = ColorFusionTheme.Light.OnSurfaceVariant; arrImg.preserveAspect = true; arrImg.raycastTarget = false;
            ThemedGraphic.Attach(arrGo, ThemeRole.OnSurfaceVariant);

            CreateMiniTactileTile(row.transform, "Res", new Vector2(-14f, 1.5f), 36f, res, tileRounded, font);
            var nameTxt = CreateText(row.transform, "ResultName", ColorMixingMatrix.GetDisplayName(res), 14f, FontStyles.Bold, TextAlignmentOptions.Right, new Vector2(110f, 22f), font);
            nameTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(92f, 0f);
            nameTxt.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(nameTxt, ThemeRole.OnSurface);
        }

        private static void CreateMixGuideBoosterCard(Transform parent, string name, Vector2 pos, Sprite icon, string label, ThemeRole accentRole, Sprite rounded, TMP_FontAsset font)
        {
            var card = CreateStudioCard(parent, name, pos, new Vector2(98f, 62f), ThemeRole.CardSurface, ThemeRole.OutlineVariant, rounded, 0f, outlineWidth: 1f);
            var icGo = CreateRect(card.transform, "Icon", new Vector2(0f, 11f), new Vector2(22f, 22f));
            var icImg = icGo.AddComponent<Image>(); icImg.sprite = icon; icImg.color = ColorFusionTheme.GetColor(accentRole); icImg.preserveAspect = true; icImg.raycastTarget = false;
            ThemedGraphic.Attach(icGo, accentRole);
            var lblGo = CreateText(card.transform, "Label", label, 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(88f, 18f), font);
            lblGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -15f);
            lblGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(lblGo, ThemeRole.OnSurface);
        }

        private static GameObject BuildLeaderboardRow(Transform parent, Sprite circle, TMP_FontAsset font)
        {
            var row = CreateRect(parent, "LeaderboardRowPrefab", Vector2.zero, new Vector2(318f, 44f));
            AddLayoutSize(row, 318f, 44f);
            var av = CreateRect(row.transform, "Avatar", new Vector2(-132f, 0f), new Vector2(28f, 28f));
            var avImg = av.AddComponent<Image>(); avImg.sprite = circle; avImg.color = ColorFusionTheme.Light.SurfaceContainer; avImg.raycastTarget = false;
            var rTxt = CreateText(av.transform, "Rank", "1", 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(26f, 20f), font);
            rTxt.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;

            var nameGo = CreateText(row.transform, "Name", "Player", 15f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(150f, 24f), font);
            nameGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-34f, 0f);
            nameGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;

            var scoreGo = CreateText(row.transform, "Score", "0", 15f, FontStyles.Bold, TextAlignmentOptions.Right, new Vector2(96f, 24f), font);
            scoreGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(100f, 0f);
            scoreGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.Primary;

            var divGo = CreateRect(row.transform, "Divider", new Vector2(0f, -21f), new Vector2(304f, 1f));
            var divImg = divGo.AddComponent<Image>(); divImg.color = ColorFusionTheme.Light.OutlineVariant; divImg.raycastTarget = false;
            return row;
        }

        private static ToggleSwitch CreateStudioSettingsRow(Transform parent, string name, Vector2 pos, Sprite icon, ThemeRole iconRole, string title, string sub, Sprite pill, TMP_FontAsset font)
        {
            var row = CreateRect(parent, name, pos, new Vector2(318f, 44f));
            if (icon != null)
            {
                var icGo = CreateRect(row.transform, "Icon", new Vector2(-142f, 0f), new Vector2(22f, 22f));
                var icImg = icGo.AddComponent<Image>(); icImg.sprite = icon; icImg.color = ColorFusionTheme.GetColor(iconRole); icImg.preserveAspect = true; icImg.raycastTarget = false;
                ThemedGraphic.Attach(icGo, iconRole);
            }
            var tGo = CreateText(row.transform, "Title", title, 15f, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(210f, 20f), font);
            tGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-18f, 9f);
            tGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurface;
            ThemedGraphic.Attach(tGo, ThemeRole.OnSurface);

            var sGo = CreateText(row.transform, "Sub", sub, 11f, FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(220f, 16f), font);
            sGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-13f, -9f);
            sGo.GetComponent<TextMeshProUGUI>().enableAutoSizing = true; sGo.GetComponent<TextMeshProUGUI>().fontSizeMin = 9f; sGo.GetComponent<TextMeshProUGUI>().fontSizeMax = 11f;
            sGo.GetComponent<TextMeshProUGUI>().color = ColorFusionTheme.Light.OnSurfaceVariant;
            ThemedGraphic.Attach(sGo, ThemeRole.OnSurfaceVariant);

            // Teal Studio Toggle Switch (48x26)
            var swGo = CreateRect(row.transform, "ToggleSwitch", new Vector2(132f, 0f), new Vector2(48f, 26f));
            var swBg = swGo.AddComponent<Image>(); swBg.sprite = pill; swBg.type = Image.Type.Sliced; swBg.color = ColorFusionTheme.StudioTeal; swBg.raycastTarget = true;
            swGo.AddComponent<Button>();

            var hGo = CreateRect(swGo.transform, "Handle", new Vector2(10f, 0f), new Vector2(20f, 20f));
            var hImg = hGo.AddComponent<Image>(); hImg.sprite = pill; hImg.type = Image.Type.Sliced; hImg.color = Color.white; hImg.raycastTarget = false;

            var toggle = swGo.AddComponent<ToggleSwitch>();
            var tSo = new SerializedObject(toggle);
            tSo.FindProperty("_backgroundImage").objectReferenceValue = swBg;
            tSo.FindProperty("_handle").objectReferenceValue = hGo.GetComponent<RectTransform>();
            tSo.FindProperty("_handleOffX").floatValue = -10f;
            tSo.FindProperty("_handleOnX").floatValue = 10f;
            tSo.FindProperty("_onColor").colorValue = ColorFusionTheme.StudioTeal;
            tSo.FindProperty("_offColor").colorValue = ColorFusionTheme.Hex("#926F6B");
            tSo.ApplyModifiedProperties();
            return toggle;
        }
    }
}
