using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TMPro;
using ColorFusion.Core;
using ColorFusion.Gameplay;
using ColorFusion.Services;
using ColorFusion.UI;

namespace ColorFusion.Tests.PlayMode
{
    public class BoardControllerPlayModeTests
    {
        private GameObject _go;
        private BoardController _controller;

        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            BoardController.ClearSavedGameState();
            _go = new GameObject("TestBoardController", typeof(RectTransform));
            _controller = _go.AddComponent<BoardController>();
        }

        [TearDown]
        public void TearDown()
        {
            BoardController.ClearSavedGameState();
            if (_go != null) UnityEngine.Object.Destroy(_go);
        }

        [UnityTest]
        public IEnumerator ClassicGame_SaveAndRestore_SurvivesControllerRecreation()
        {
            yield return null;

            _controller.StartMode(GameMode.Classic);
            _controller.SaveActiveGameState();

            string saved = PlayerPrefs.GetString(BoardController.SavedGameKey, string.Empty);
            Assert.IsFalse(string.IsNullOrEmpty(saved));

            UnityEngine.Object.Destroy(_go);
            yield return null;

            _go = new GameObject("RestoredBoardController", typeof(RectTransform));
            _controller = _go.AddComponent<BoardController>();
            yield return null;

            Assert.IsTrue(_controller.TryRestoreSavedGame());
        }

        [UnityTest]
        public IEnumerator CorruptedSavedGame_IsSafelyDiscardedOnStartup()
        {
            PlayerPrefs.SetString(BoardController.SavedGameKey, "{corrupted_json!!!");
            PlayerPrefs.Save();

            yield return null;

            Assert.IsFalse(_controller.TryRestoreSavedGame());
            Assert.AreEqual(string.Empty, PlayerPrefs.GetString(BoardController.SavedGameKey, string.Empty));
        }

        [UnityTest]
        public IEnumerator GameManager_BackNavigationDuringGameplay_ClosesSettingsModalBeforeGameplayExit()
        {
            var menuGo = new GameObject("MainMenuController");
            var settingsModal = new GameObject("SettingsModal");
            settingsModal.SetActive(true);

            var menu = menuGo.AddComponent<MainMenuController>();
            typeof(MainMenuController).GetField("_settingsModal", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(menu, settingsModal);

            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            typeof(GameManager).GetField("_menuController", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(gm, menu);

            yield return null;

            typeof(GameManager).GetProperty("CurrentState", BindingFlags.Public | BindingFlags.Instance)
                .SetValue(gm, GameState.Playing);

            var handleBack = typeof(GameManager).GetMethod("HandleBackNavigation", BindingFlags.NonPublic | BindingFlags.Instance);
            handleBack.Invoke(gm, null);

            Assert.IsFalse(menu.IsSettingsOpen);
            Assert.AreEqual(GameState.Playing, gm.CurrentState);

            UnityEngine.Object.Destroy(gmGo);
            UnityEngine.Object.Destroy(menuGo);
            UnityEngine.Object.Destroy(settingsModal);
        }

        [UnityTest]
        public IEnumerator GameManager_FirstTimeDailyChallenge_DisablesHudRestartAndArchiveKeepsIt()
        {
            var dmGo = new GameObject("DailyManager");
            dmGo.AddComponent<DailyChallengeManager>();

            var uiGo = new GameObject("GameUIController");
            var ui = uiGo.AddComponent<GameUIController>();
            var restartGo = new GameObject("RestartButton", typeof(RectTransform), typeof(Button));
            var restartBtn = restartGo.GetComponent<Button>();
            typeof(GameUIController).GetField("_restartButton", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(ui, restartBtn);

            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            typeof(GameManager).GetField("_uiController", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(gm, ui);

            yield return null;

            gm.StartGameWithMode(GameMode.DailyChallenge);
            Assert.IsFalse(restartBtn.gameObject.activeSelf);

            gm.StartArchiveDailyChallenge(DateTime.UtcNow.Date.AddDays(-1));
            Assert.IsTrue(restartBtn.gameObject.activeSelf);

            UnityEngine.Object.Destroy(gmGo);
            UnityEngine.Object.Destroy(uiGo);
            UnityEngine.Object.Destroy(restartGo);
            UnityEngine.Object.Destroy(dmGo);
        }

        [UnityTest]
        public IEnumerator DailyChallengeManager_SeventhCompletionInMonth_GrantsBleachMilestone()
        {
            var boosterGo = new GameObject("BoosterManagerMilestoneTest");
            var bm = boosterGo.AddComponent<BoosterManager>();
            var dailyGo = new GameObject("DailyManagerMilestoneTest");
            var dm = dailyGo.AddComponent<DailyChallengeManager>();
            yield return null;

            int initialBleach = bm.GetCount(BoosterType.Bleach);
            DateTime todayUtc = DateTime.UtcNow.Date;
            DateTime targetMonthDate = todayUtc.Day >= 7
                ? todayUtc
                : new DateTime(todayUtc.Year, todayUtc.Month, 1).AddDays(-1);

            for (int i = 1; i <= 6; i++)
            {
                DateTime d = targetMonthDate.AddDays(-i);
                PlayerPrefs.SetInt("CF_DailyBest_" + d.ToString("yyyyMMdd"), 100);
            }

            if (targetMonthDate == todayUtc) dm.StartDailyChallenge();
            else dm.StartArchiveChallenge(targetMonthDate);

            dm.OnMoveMade(dm.ActiveGoal.TargetColor, 500);

            Assert.AreEqual(initialBleach + DailyChallengeManager.MonthlyMilestoneBleachBonus, bm.GetCount(BoosterType.Bleach));
            Assert.IsFalse(DailyChallengeManager.TryGrantMonthlyMilestone(targetMonthDate, todayUtc));

            UnityEngine.Object.Destroy(dailyGo);
            UnityEngine.Object.Destroy(boosterGo);
        }

        [UnityTest]
        public IEnumerator BoardController_RecoverFromDeadlockIfNeeded_ClearsGameOver()
        {
            _controller.StartNewGame(seed: 123);
            yield return null;

            int[] deadlocked = new int[16];
            for (int i = 0; i < 16; i++) deadlocked[i] = (int)ColorType.Gold;
            deadlocked[0] = (int)ColorType.Yellow;
            deadlocked[15] = (int)ColorType.Blue;

            Assert.IsTrue(_controller.Model.TryRestoreState(4, 4, deadlocked, 200, ColorType.Red, 3));
            Assert.IsTrue(_controller.Model.IsGameOver);

            _controller.RecoverFromDeadlockIfNeeded();
            yield return new WaitForSeconds(0.35f);

            Assert.IsFalse(_controller.Model.IsGameOver);
            Assert.IsTrue(_controller.Model.HasAnyValidMoves());
            Assert.IsTrue(_controller.IsInteractable);
        }

        [UnityTest]
        public IEnumerator BoardController_BleachConfirmOnRelease_CancelsOffTileAndErasesOnSameTile()
        {
            var boosterGo = new GameObject("BoosterManagerBleachTest");
            var boosterMgr = boosterGo.AddComponent<BoosterManager>();
            yield return null;

            var tilePrefab = new GameObject("TilePrefab", typeof(RectTransform), typeof(TileView));
            _controller.TilePrefab = tilePrefab;
            _controller.StartNewGame(seed: 77);
            yield return null;

            int initialBleach = boosterMgr.GetCount(BoosterType.Bleach);
            _controller.SetBleachMode(true);
            Assert.IsTrue(_controller.IsBleachModeActive);

            var viewsField = typeof(BoardController).GetField("_tileViews", BindingFlags.NonPublic | BindingFlags.Instance);
            var views = (Dictionary<int, TileView>)viewsField.GetValue(_controller);
            var en = views.Values.GetEnumerator();
            en.MoveNext();
            TileView firstTile = en.Current;
            en.MoveNext();
            TileView otherTile = en.Current;

            var downMethod = typeof(BoardController).GetMethod("OnTilePointerDown", BindingFlags.NonPublic | BindingFlags.Instance);
            var upMethod = typeof(BoardController).GetMethod("OnTilePointerUp", BindingFlags.NonPublic | BindingFlags.Instance);

            downMethod.Invoke(_controller, new object[] { firstTile });
            Assert.AreEqual(initialBleach, boosterMgr.GetCount(BoosterType.Bleach));

            upMethod.Invoke(_controller, new object[] { otherTile });
            Assert.AreEqual(initialBleach, boosterMgr.GetCount(BoosterType.Bleach));
            Assert.IsTrue(_controller.IsBleachModeActive);

            downMethod.Invoke(_controller, new object[] { firstTile });
            upMethod.Invoke(_controller, new object[] { firstTile });
            yield return new WaitForSeconds(0.28f);

            Assert.AreEqual(initialBleach - 1, boosterMgr.GetCount(BoosterType.Bleach));
            Assert.IsFalse(_controller.IsBleachModeActive);

            UnityEngine.Object.Destroy(tilePrefab);
            UnityEngine.Object.Destroy(boosterGo);
        }

        [UnityTest]
        public IEnumerator GameUIController_DailyVictory_PopulatesRunStatsAndShareAndPeek()
        {
            var uiGo = new GameObject("GameUIControllerVictoryTest");
            var ui = uiGo.AddComponent<GameUIController>();

            var victoryPanel = new GameObject("VictoryModal", typeof(RectTransform));
            var dialogGo = new GameObject("Dialog", typeof(RectTransform));
            dialogGo.transform.SetParent(victoryPanel.transform, false);
            var capGo = new GameObject("Cap", typeof(RectTransform));
            capGo.transform.SetParent(dialogGo.transform, false);
            var summaryGo = new GameObject("SummaryCard", typeof(RectTransform));
            summaryGo.transform.SetParent(capGo.transform, false);
            var scoreLblGo = new GameObject("ScoreLabel", typeof(RectTransform));
            scoreLblGo.transform.SetParent(summaryGo.transform, false);
            var scoreGo = new GameObject("Score", typeof(RectTransform), typeof(TextMeshProUGUI));
            scoreGo.transform.SetParent(summaryGo.transform, false);
            victoryPanel.SetActive(false);

            typeof(GameUIController).GetField("_victoryPanel", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(ui, victoryPanel);
            typeof(GameUIController).GetField("_victoryScoreText", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(ui, scoreGo.GetComponent<TextMeshProUGUI>());

            yield return null;

            ui.ShowDailyVictory(1850, streak: 4, isArchive: false, highestColor: ColorType.Prism, bestCombo: 3, activeDateString: "2026-12-12", targetColor: ColorType.Prism);

            var runStats = capGo.transform.Find("RunStatsText")?.GetComponent<TextMeshProUGUI>();
            Assert.IsNotNull(runStats);
            Assert.IsTrue(runStats.text.Contains("Prism"));
            Assert.IsTrue(runStats.text.Contains("3"));

            var shareBtn = capGo.transform.Find("ShareDailyButton")?.GetComponent<Button>();
            Assert.IsNotNull(shareBtn);
            Assert.IsTrue(shareBtn.gameObject.activeSelf);

            var peekBtn = capGo.transform.Find("PeekBoardButton")?.GetComponent<ModalPeekHoldHandler>();
            Assert.IsNotNull(peekBtn);
            peekBtn.OnPointerDown(null);
            Assert.Less(victoryPanel.GetComponent<CanvasGroup>().alpha, 0.2f);
            peekBtn.OnPointerUp(null);
            Assert.AreEqual(1f, victoryPanel.GetComponent<CanvasGroup>().alpha, 0.01f);

            UnityEngine.Object.Destroy(victoryPanel);
            UnityEngine.Object.Destroy(uiGo);
        }

        [UnityTest]
        public IEnumerator TileView_SwipePreviewStates_HaveDistinctScaleAlphaAndSelectionRing()
        {
            GameObject MakeTileGo(int id, ColorType color, out TileView view, out Image capImg, out GameObject selGo)
            {
                var go = new GameObject($"Tile_{id}", typeof(RectTransform));
                selGo = new GameObject("SelectionIndicator", typeof(RectTransform), typeof(Image));
                selGo.transform.SetParent(go.transform, false);
                selGo.SetActive(false);

                var cap = new GameObject("Cap", typeof(RectTransform), typeof(Image));
                cap.transform.SetParent(go.transform, false);
                capImg = cap.GetComponent<Image>();

                var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                txtGo.transform.SetParent(cap.transform, false);

                view = go.AddComponent<TileView>();
                view.BackgroundImage = capImg;
                view.LabelText = txtGo.GetComponent<TextMeshProUGUI>();
                view.SelectionIndicator = selGo;

                view.Initialize(new TileModel(id, color, new GridPosition(0, 0)), Vector2.zero, null);
                return go;
            }

            var g1 = MakeTileGo(1, ColorType.Red, out var mergingView, out var mergingCap, out var mergingRing);
            var g2 = MakeTileGo(2, ColorType.Blue, out var dimmedView, out var dimmedCap, out var dimmedRing);

            yield return null;

            mergingView.SetSwipePreviewState(isMerging: true, isDimmed: false);
            dimmedView.SetSwipePreviewState(isMerging: false, isDimmed: true);
            yield return null;

            Assert.IsTrue(mergingRing.activeSelf);
            Assert.IsFalse(dimmedRing.activeSelf);
            Assert.Greater(mergingView.transform.localScale.x, dimmedView.transform.localScale.x);
            Assert.AreEqual(1f, mergingCap.color.a, 0.01f);
            Assert.Less(dimmedCap.color.a, 0.40f);

            UnityEngine.Object.Destroy(g1);
            UnityEngine.Object.Destroy(g2);
        }

        [UnityTest]
        public IEnumerator GameScene_MainHub_EventSystemAndButtonsClickable()
        {
            yield return SceneManager.LoadSceneAsync("GameScene", LoadSceneMode.Single);
            yield return null;
            yield return null;

            var es = EventSystem.current;
            Assert.IsNotNull(es, "EventSystem.current is null");
            var module = es.currentInputModule as InputSystemUIInputModule;
            Assert.IsNotNull(module, $"Expected InputSystemUIInputModule, got {es.currentInputModule?.GetType().Name}");
            Assert.IsNotNull(module.actionsAsset, "InputSystemUIInputModule.actionsAsset is null");
            Assert.IsNotNull(module.point?.action, "Point action is null");
            Assert.IsNotNull(module.leftClick?.action, "LeftClick action is null");

            var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuController>();
            Assert.IsNotNull(menu, "MainMenuController missing");
            Assert.IsTrue(menu.IsMainHubOpen, "MainHubPanel is not open at startup");

            var settingsBtnGo = GameObject.Find("TopSettingsBtn");
            Assert.IsNotNull(settingsBtnGo, "TopSettingsBtn not found");
            var rt = settingsBtnGo.GetComponent<RectTransform>();
            Vector3[] corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Vector2 screenPos = (corners[0] + corners[2]) * 0.5f;

            var ped = new PointerEventData(es) { position = screenPos };
            var results = new List<RaycastResult>();
            es.RaycastAll(ped, results);
            Assert.Greater(results.Count, 0, $"RaycastAll at {screenPos} hit nothing");
            string topHit = results[0].gameObject.name;
            var hitBtn = results[0].gameObject.GetComponentInParent<Button>();
            Assert.IsNotNull(hitBtn, $"Top hit '{topHit}' has no parent Button (hits: {string.Join(",", results.ConvertAll(r => r.gameObject.name))})");

            ExecuteEvents.ExecuteHierarchy(results[0].gameObject, ped, ExecuteEvents.pointerClickHandler);
            yield return null;
            Assert.IsTrue(menu.IsSettingsOpen, $"Clicking '{topHit}' did not open SettingsModal");

            menu.CloseSettings();
            yield return null;

            var playBtnGo = GameObject.Find("PlayBtn");
            Assert.IsNotNull(playBtnGo, "PlayBtn not found");
            playBtnGo.GetComponent<RectTransform>().GetWorldCorners(corners);
            ped.position = (corners[0] + corners[2]) * 0.5f;
            results.Clear();
            es.RaycastAll(ped, results);
            Assert.Greater(results.Count, 0, "RaycastAll on PlayBtn hit nothing");
            ExecuteEvents.ExecuteHierarchy(results[0].gameObject, ped, ExecuteEvents.pointerClickHandler);
            yield return null;

            Assert.IsNotNull(GameManager.Instance, "GameManager.Instance was destroyed!");
            Assert.AreEqual(GameState.Playing, GameManager.Instance.CurrentState, "PlayBtn did not start Playing state");

            var managersGo = GameObject.Find("Managers");
            if (managersGo != null) UnityEngine.Object.Destroy(managersGo);
            var notifGo = GameObject.Find("NotificationService");
            if (notifGo != null) UnityEngine.Object.Destroy(notifGo);
        }

        [UnityTest]
        public IEnumerator GameScene_GameplayTouch_Boosters_VictoryBounds_And_StageFilter()
        {
            Assert.AreEqual("https://colorfusion-game.web.app/privacy", MainMenuController.PrivacyPolicyUrl);

            yield return SceneManager.LoadSceneAsync("GameScene", LoadSceneMode.Single);
            yield return null;
            yield return null;

            var es = EventSystem.current;
            Assert.IsNotNull(es);
            Assert.GreaterOrEqual(es.pixelDragThreshold, 20, "EventSystem.pixelDragThreshold should be DPI-scaled >= 20 for mobile tap ease");

            var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuController>();
            var gameUI = UnityEngine.Object.FindAnyObjectByType<GameUIController>();
            Assert.IsNotNull(menu);
            Assert.IsNotNull(gameUI);

            // Stage filter toggle round-trip: All -> Needs 3 Stars -> All without chapter overlap
            menu.SwitchStudioTab(StudioTab.Stages);
            yield return null;

            var needsBtn = GameObject.Find("NeedsStarsTab")?.GetComponent<Button>();
            var allBtn = GameObject.Find("AllChaptersTab")?.GetComponent<Button>();
            Assert.IsNotNull(needsBtn);
            Assert.IsNotNull(allBtn);

            needsBtn.onClick.Invoke();
            yield return null;
            allBtn.onClick.Invoke();
            yield return null;

            var ch0 = GameObject.Find("ChapterCard_0")?.GetComponent<RectTransform>();
            var ch1 = GameObject.Find("ChapterCard_1")?.GetComponent<RectTransform>();
            Assert.IsNotNull(ch0);
            Assert.IsNotNull(ch1);
            Vector3[] c0 = new Vector3[4];
            Vector3[] c1 = new Vector3[4];
            ch0.GetWorldCorners(c0);
            ch1.GetWorldCorners(c1);
            Assert.GreaterOrEqual(c0[0].y, c1[1].y - 1f, "ChapterCard_0 overlaps ChapterCard_1 after filter round-trip!");

            // Enter gameplay via PlayBtn
            menu.SwitchStudioTab(StudioTab.Play);
            yield return null;
            GameObject.Find("PlayBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;

            var board = UnityEngine.Object.FindAnyObjectByType<BoardController>();
            Assert.IsNotNull(board);
            Assert.IsTrue(board.IsInteractable, "Board should be interactable after starting level");

            // Dismiss tutorial if shown on fresh PlayerPrefs
            if (PlayerPrefs.GetInt("CF_TutorialSeen", 0) == 0)
            {
                PlayerPrefs.SetInt("CF_TutorialSeen", 1);
            }

            // Test Booster BleachBtn UI raycast + toggle
            var bleachBtn = GameObject.Find("BleachBtn")?.GetComponent<Button>();
            Assert.IsNotNull(bleachBtn);
            Vector3[] corners = new Vector3[4];
            bleachBtn.GetComponent<RectTransform>().GetWorldCorners(corners);
            var ped = new PointerEventData(es) { position = (corners[0] + corners[2]) * 0.5f };
            var results = new List<RaycastResult>();
            es.RaycastAll(ped, results);
            Assert.Greater(results.Count, 0);
            ExecuteEvents.ExecuteHierarchy(results[0].gameObject, ped, ExecuteEvents.pointerClickHandler);
            yield return null;
            Assert.IsTrue(board.IsBleachModeActive, "Clicking BleachBtn did not activate Bleach mode!");

            // Toggle Bleach off cleanly before testing tile swipe forwarding
            ExecuteEvents.ExecuteHierarchy(results[0].gameObject, ped, ExecuteEvents.pointerClickHandler);
            yield return null;
            Assert.IsFalse(board.IsBleachModeActive);

            // Ensure swiping directly on a TileView forwards pointer/drag events to BoardController
            var anyTile = board.GetComponentInChildren<TileView>();
            Assert.IsNotNull(anyTile, "Expected spawned TileView on board");
            anyTile.GetComponent<RectTransform>().GetWorldCorners(corners);
            Vector2 startPos = (corners[0] + corners[2]) * 0.5f;
            Vector2[] dirs = { new Vector2(220f, 0f), new Vector2(-220f, 0f), new Vector2(0f, -220f), new Vector2(0f, 220f) };
            for (int d = 0; d < dirs.Length && !board.Model.CanUndo; d++)
            {
                var swipePed = new PointerEventData(es) { position = startPos, pressPosition = startPos };
                ExecuteEvents.ExecuteHierarchy(anyTile.gameObject, swipePed, ExecuteEvents.pointerDownHandler);
                swipePed.position = startPos + dirs[d];
                ExecuteEvents.ExecuteHierarchy(anyTile.gameObject, swipePed, ExecuteEvents.beginDragHandler);
                ExecuteEvents.ExecuteHierarchy(anyTile.gameObject, swipePed, ExecuteEvents.dragHandler);
                ExecuteEvents.ExecuteHierarchy(anyTile.gameObject, swipePed, ExecuteEvents.endDragHandler);
                ExecuteEvents.ExecuteHierarchy(anyTile.gameObject, swipePed, ExecuteEvents.pointerUpHandler);
                yield return new WaitForSeconds(0.32f);
            }
            Assert.IsTrue(board.Model.CanUndo, "Swiping directly on a TileView never triggered a valid board move!");

            // Check Victory modal button widths stay bounded inside Dialog
            gameUI.ShowLevelVictory(15, 3, 980, ColorType.Supernova, 36, 0, ColorType.Supernova, 1);
            yield return null;

            var dialogCap = GameObject.Find("VictoryModal/Dialog/Cap")?.GetComponent<RectTransform>();
            var replayCap = GameObject.Find("VictoryModal/Dialog/ReplayButton/Cap")?.GetComponent<RectTransform>();
            var stagesCap = GameObject.Find("VictoryModal/Dialog/StagesButton/Cap")?.GetComponent<RectTransform>();
            Assert.IsNotNull(dialogCap);
            Assert.IsNotNull(replayCap);
            Assert.IsNotNull(stagesCap);
            Assert.LessOrEqual(dialogCap.rect.height, 480f, $"Victory Dialog Cap stretched too tall: {dialogCap.rect.height}");
            Assert.LessOrEqual(replayCap.rect.width, 150f, $"Replay Cap stretched too wide: {replayCap.rect.width}");
            Assert.LessOrEqual(stagesCap.rect.width, 150f, $"Stages Cap stretched too wide: {stagesCap.rect.width}");

            // Also verify Daily Archive Victory layout (Share CTA full width + Replay & Home symmetric, Streak label)
            gameUI.ShowDailyVictory(420, 1, isArchive: true, ColorType.Prism, 2, "2026-12-09", ColorType.Prism);
            yield return null;
            var shareRt = GameObject.Find("VictoryModal/Dialog/ShareDailyButton")?.GetComponent<RectTransform>();
            var homeRt = GameObject.Find("VictoryModal/Dialog/HomeButton")?.GetComponent<RectTransform>();
            var movesLbl = GameObject.Find("VictoryModal/Dialog/SummaryCard/MovesCol/Label")?.GetComponent<TextMeshProUGUI>();
            Assert.IsNotNull(shareRt);
            Assert.IsNotNull(homeRt);
            Assert.AreEqual(302f, shareRt.rect.width, 1f);
            Assert.AreEqual(146f, homeRt.rect.width, 1f);
            Assert.AreEqual("Streak", movesLbl?.text);

            // Verify Prism & Supernova target text stays high-contrast (not white-on-white) and goals require exact target
            ColorFusionTheme.SetThemeMode(ThemeMode.Light);
            gameUI.UpdateLevelObjective(19, ColorType.Prism, 24);
            var goalTxt = GameObject.Find("ObjectiveHUD/GoalValue")?.GetComponent<TextMeshProUGUI>();
            Assert.IsNotNull(goalTxt);
            Assert.AreEqual("Prism", goalTxt.text);
            Assert.Less((goalTxt.color.r + goalTxt.color.g + goalTxt.color.b) / 3f, 0.7f, "Prism target color must contrast against white card");
            Assert.IsFalse(GameModeCatalog.IsGoalSatisfied(ColorType.Prism, ColorType.Emerald), "Prism must not short-circuit Emerald levels");
            Assert.IsTrue(GameModeCatalog.IsGoalSatisfied(ColorType.Emerald, ColorType.Emerald));

            var managersGo = GameObject.Find("Managers");
            if (managersGo != null) UnityEngine.Object.Destroy(managersGo);
            var notifGo = GameObject.Find("NotificationService");
            if (notifGo != null) UnityEngine.Object.Destroy(notifGo);
        }

        [UnityTest]
        public IEnumerator BoardController_BleachLastTileGuardAndEmptyBoardRespawn()
        {
            var tilePrefab = new GameObject("TilePrefabEmptyBoard", typeof(RectTransform), typeof(TileView));
            _controller.TilePrefab = tilePrefab;
            _controller.StartNewGame(seed: 12);
            yield return null;

            var boosterGo = new GameObject("BoosterManagerEmptyBoardTest");
            var boosterMgr = boosterGo.AddComponent<BoosterManager>();
            boosterMgr.AddCount(BoosterType.Bleach, 3);
            yield return null;

            // Leave 1 tile via BoardController Bleach on the first tile
            var initialTiles = _controller.GetComponentsInChildren<TileView>();
            Assert.GreaterOrEqual(initialTiles.Length, 2);

            var onDown = typeof(BoardController).GetMethod("OnTilePointerDown", BindingFlags.NonPublic | BindingFlags.Instance);
            var onUp = typeof(BoardController).GetMethod("OnTilePointerUp", BindingFlags.NonPublic | BindingFlags.Instance);
            for (int i = 0; i < initialTiles.Length - 1; i++)
            {
                _controller.SetBleachMode(true);
                onDown.Invoke(_controller, new object[] { initialTiles[i] });
                onUp.Invoke(_controller, new object[] { initialTiles[i] });
                yield return new WaitForSeconds(0.28f);
            }

            Assert.AreEqual(1, _controller.Model.GetTileCount());

            _controller.ToggleBleachMode();
            yield return null;
            Assert.IsFalse(_controller.IsBleachModeActive, "ToggleBleachMode should block bleaching when only 1 tile remains");

            // Even if the final tile is erased directly, EnsureBoardNotEmpty refills 2 primary tiles
            var remaining = _controller.GetComponentsInChildren<TileView>();
            Assert.AreEqual(1, remaining.Length);
            _controller.SetBleachMode(true);
            onDown.Invoke(_controller, new object[] { remaining[0] });
            onUp.Invoke(_controller, new object[] { remaining[0] });
            yield return new WaitForSeconds(0.28f);

            Assert.GreaterOrEqual(_controller.Model.GetTileCount(), 2, "Erasing last tile must respawn primary tiles so board never sticks empty");
            UnityEngine.Object.Destroy(tilePrefab);
            UnityEngine.Object.Destroy(boosterGo);
        }

        [UnityTest]
        public IEnumerator BoardController_StuckAnimationLock_AutoRecoversWithinTimeout()
        {
            _controller.StartNewGame(seed: 19);
            yield return null;

            var animField = typeof(BoardController).GetField("_isAnimating", BindingFlags.NonPublic | BindingFlags.Instance);
            animField.SetValue(_controller, true);
            _controller.IsInteractable = false;
            yield return null;

            yield return new WaitForSecondsRealtime(0.95f);

            Assert.IsFalse((bool)animField.GetValue(_controller), "Watchdog must clear stuck _isAnimating flag");
            Assert.IsTrue(_controller.IsInteractable, "Watchdog must restore IsInteractable");
        }

        [UnityTest]
        public IEnumerator BoardController_ZeroBoosters_AlwaysAttemptRewardedAd()
        {
            if (AdService.Instance != null)
            {
                UnityEngine.Object.DestroyImmediate(AdService.Instance.gameObject);
            }
            if (BoosterManager.Instance != null)
            {
                UnityEngine.Object.DestroyImmediate(BoosterManager.Instance.gameObject);
            }

            var boosterGo = new GameObject("BoosterMgrAdTest");
            var boosterMgr = boosterGo.AddComponent<BoosterManager>();
            int prevUndo = boosterMgr.GetCount(BoosterType.Undo);
            int prevShuffle = boosterMgr.GetCount(BoosterType.Shuffle);
            int prevBleach = boosterMgr.GetCount(BoosterType.Bleach);
            boosterMgr.AddCount(BoosterType.Undo, -prevUndo);
            boosterMgr.AddCount(BoosterType.Shuffle, -prevShuffle);
            boosterMgr.AddCount(BoosterType.Bleach, -prevBleach);

            var messages = new List<string>();
            boosterMgr.OnBoosterMessage += msg => messages.Add(msg);

            _controller.StartNewGame(seed: 23);
            yield return null;
            messages.Clear();

            _controller.PerformUndo();
            _controller.PerformShuffle();
            _controller.ToggleBleachMode();
            yield return null;

            Assert.AreEqual(3, messages.Count, $"Expected 3 ad messages, got ({messages.Count}): [{string.Join(" | ", messages)}]");
            Assert.IsTrue(messages.TrueForAll(m => m.Contains("unavailable") || m.Contains("Ad not ready")),
                $"Unexpected messages: [{string.Join(" | ", messages)}]");

            boosterMgr.AddCount(BoosterType.Undo, prevUndo);
            boosterMgr.AddCount(BoosterType.Shuffle, prevShuffle);
            boosterMgr.AddCount(BoosterType.Bleach, prevBleach);
            UnityEngine.Object.Destroy(boosterGo);
        }
    }
}
