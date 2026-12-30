using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using JellyBlockBlast.Core;
using JellyBlockBlast.Data;
using JellyBlockBlast.UI;

namespace JellyBlockBlast.Gameplay
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class GameManager : MonoBehaviour
    {
        [Header("Skin & Theme Catalog (Shop + Live Swap)")]
        [SerializeField] private BlockSkinSO activeSkin;
        [SerializeField] private BoardThemeSO activeTheme;
        [SerializeField] private BlockSkinSO[] availableSkins;
        [SerializeField] private BoardThemeSO[] availableThemes;

        [Header("Systems")]
        [SerializeField] private SaveManager saveManager;
        [SerializeField] private GridManager gridManager;
        [SerializeField] private BlockSpawner blockSpawner;
        [SerializeField] private HoldSlotManager holdSlotManager;
        [SerializeField] private ComboSystem comboSystem;
        [SerializeField] private DragController dragController;
        [SerializeField] private SpecialBlockResolver specialBlockResolver;
        [SerializeField] private LevelController levelController;
        [SerializeField] private BoosterManager boosterManager;
        [SerializeField] private HudUI hudUI;
        [SerializeField] private GameOverUI gameOverUI;
        [SerializeField] private LevelResultUI levelResultUI;
        [SerializeField] private MainMenuUI mainMenuUI;
        [SerializeField] private ShopUI shopUI;
        [SerializeField] private RoomDecorUI roomDecorUI;
        [SerializeField] private SettingsUI settingsUI;
        [SerializeField] private TutorialUI tutorialUI;
        [SerializeField] private ReviveUI reviveUI;
        [SerializeField] private QuestsChestUI questsChestUI;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private ResponsiveLayoutController layoutController;

        [Header("Scene Visuals")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image trayPanelImage;
        [SerializeField] private GameObject gameplayRoot;

        public const int DailyTargetScore = 1800;
        public const int DailyGoldReward = 150;
        public const int DailyBonusStars = 2;
        public const float IdleAutoHintDelaySeconds = 6.0f;

        private static readonly WaitForSeconds CascadeStepWait = new WaitForSeconds(0.22f);

        private readonly List<Vector2Int> _placedCellsBuffer = new List<Vector2Int>(9);
        private readonly List<int> _completedRowsBuffer = new List<int>(GridManager.GridSize);
        private readonly List<int> _completedColsBuffer = new List<int>(GridManager.GridSize);
        private readonly List<Vector2Int> _explodedBombsBuffer = new List<Vector2Int>(8);
        private readonly List<Vector2Int> _cascadeAnchorBuffer = new List<Vector2Int>(8);
        private readonly List<Vector2Int> _reviveCenterCellsBuffer = new List<Vector2Int>(16);

        private GameMode _currentMode = GameMode.Endless;
        private int _currentLevelNumber = 1;
        private int _score;
        private int _goldEarnedThisRun;
        private bool _beatBestThisRun;
        private bool _isGameOver;
        private bool _inMainMenu;
        private bool _dailyWonThisRun;
        private bool _reviveUsedThisRun;
        private bool _isGravityCascading;
        private Coroutine _gravityCascadeCoroutine;
        private System.Random _dailySplashRng;
        private float _idleHintTimer;
        private bool _isIdleHintShowing;
        private bool _subscribedLoc;

        public int Score => _score;
        public GameMode CurrentMode => _currentMode;
        public int CurrentLevelNumber => _currentLevelNumber;
        public bool IsGravityCascading => _isGravityCascading;
        public bool IsIdleHintActive => _isIdleHintShowing && gridManager != null && gridManager.IsHintPreviewActive;
        public bool ReviveUsedThisRun => _reviveUsedThisRun;
        public BlockSkinSO ActiveSkin => activeSkin;
        public BoardThemeSO ActiveTheme => activeTheme;

        public void SetReferences(
            BlockSkinSO skin,
            BoardThemeSO theme,
            BlockSkinSO[] skinsCatalog,
            BoardThemeSO[] themesCatalog,
            SaveManager save,
            GridManager grid,
            BlockSpawner spawner,
            HoldSlotManager hold,
            ComboSystem combo,
            DragController drag,
            SpecialBlockResolver resolver,
            LevelController levelCtrl,
            BoosterManager boosterMgr,
            HudUI hud,
            GameOverUI gameOver,
            LevelResultUI lvlResult,
            MainMenuUI mainMenu,
            ShopUI shop,
            ResponsiveLayoutController layout,
            Camera cam,
            Image bgImage,
            Image trayBgImage,
            GameObject gameplayContainer)
        {
            activeSkin = skin;
            activeTheme = theme;
            availableSkins = skinsCatalog;
            availableThemes = themesCatalog;
            saveManager = save;
            gridManager = grid;
            blockSpawner = spawner;
            holdSlotManager = hold;
            comboSystem = combo;
            dragController = drag;
            specialBlockResolver = resolver;
            levelController = levelCtrl;
            boosterManager = boosterMgr;
            hudUI = hud;
            gameOverUI = gameOver;
            levelResultUI = lvlResult;
            mainMenuUI = mainMenu;
            shopUI = shop;
            layoutController = layout;
            mainCamera = cam;
            backgroundImage = bgImage;
            trayPanelImage = trayBgImage;
            gameplayRoot = gameplayContainer;
        }

        public void SetPhase3References(RoomDecorUI decor, SettingsUI settings, AudioManager audio)
        {
            roomDecorUI = decor;
            settingsUI = settings;
            audioManager = audio;
        }

        public void SetTutorialUI(TutorialUI tut)
        {
            tutorialUI = tut;
        }

        public void SetPhase9BReferences(ReviveUI rev, QuestsChestUI quests)
        {
            reviveUI = rev;
            questsChestUI = quests;
        }

        public void SetThemeCatalog(BoardThemeSO[] themesCatalog)
        {
            availableThemes = themesCatalog;
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
        }

        private void Start()
        {
            InitializeSystems();
            ShowMainMenu();
        }

        private void OnDestroy()
        {
            if (_subscribedLoc)
            {
                Loc.OnLanguageChanged -= HandleLanguageChanged;
                _subscribedLoc = false;
            }
            if (dragController != null)
            {
                dragController.OnPieceDroppedOnBoard -= HandlePieceDroppedOnBoard;
                dragController.OnTrayPieceDroppedOnHold -= HandleTrayPieceDroppedOnHold;
                dragController.OnPiecePickedUp -= HandlePiecePickedUp;
                dragController.OnUserPointerDown -= ClearIdleAutoHint;
                dragController.OnDragSparkleRequested -= HandleDragSparkleRequested;
                dragController.OnSlotTapIntercept = null;
            }
            if (gridManager != null)
            {
                gridManager.OnCellBurstRequested -= HandleCellBurstRequested;
            }
            if (comboSystem != null)
            {
                comboSystem.OnComboChanged -= HandleComboChanged;
                comboSystem.OnFeverChanged -= HandleFeverChanged;
            }
            if (saveManager != null)
            {
                saveManager.OnGoldChanged -= HandleGoldChanged;
                saveManager.OnHighScoreChanged -= HandleHighScoreChanged;
                saveManager.OnStarsChanged -= HandleStarsChanged;
                saveManager.OnQuestsOrChestChanged -= HandleQuestsOrChestChanged;
            }
            if (layoutController != null)
            {
                layoutController.OnLayoutUpdated -= HandleLayoutUpdated;
            }
            if (boosterManager != null)
            {
                boosterManager.OnBoostersChanged -= HandleBoostersChanged;
                boosterManager.OnTargetingModeChanged -= HandleBoosterTargetingChanged;
                boosterManager.OnBoosterFeedback -= HandleBoosterFeedback;
                boosterManager.OnHammerCellSelected -= HandleHammerCellSelected;
                boosterManager.OnPieceRotated -= HandlePieceRotated;
                boosterManager.OnTrayRefreshed -= HandleTrayRefreshed;
            }
        }

        private void InitializeSystems()
        {
            saveManager.Initialize();
            levelController.Initialize();
            audioManager?.Initialize(saveManager.Data.sfxEnabled, saveManager.Data.musicEnabled);

            // Resolve equipped skin & theme from save data
            ResolveEquippedAssets();

            layoutController.Initialize();
            layoutController.OnLayoutUpdated += HandleLayoutUpdated;

            gridManager.Initialize(activeSkin, activeTheme);
            gridManager.OnCellBurstRequested += HandleCellBurstRequested;

            blockSpawner.Initialize(activeSkin, gridManager);
            holdSlotManager.Initialize(activeSkin, activeTheme, gridManager);

            dragController.Initialize(gridManager, blockSpawner, holdSlotManager, activeSkin, mainCamera);
            dragController.OnPieceDroppedOnBoard += HandlePieceDroppedOnBoard;
            dragController.OnTrayPieceDroppedOnHold += HandleTrayPieceDroppedOnHold;
            dragController.OnPiecePickedUp += HandlePiecePickedUp;
            dragController.OnUserPointerDown += ClearIdleAutoHint;
            dragController.OnDragSparkleRequested += HandleDragSparkleRequested;

            boosterManager.Initialize(saveManager, blockSpawner, holdSlotManager, gridManager, mainCamera);
            dragController.OnSlotTapIntercept = boosterManager.HandleSlotTapForRotate;
            boosterManager.OnBoostersChanged += HandleBoostersChanged;
            boosterManager.OnTargetingModeChanged += HandleBoosterTargetingChanged;
            boosterManager.OnBoosterFeedback += HandleBoosterFeedback;
            boosterManager.OnHammerCellSelected += HandleHammerCellSelected;
            boosterManager.OnPieceRotated += HandlePieceRotated;
            boosterManager.OnTrayRefreshed += HandleTrayRefreshed;

            comboSystem.OnComboChanged += HandleComboChanged;
            comboSystem.OnFeverChanged += HandleFeverChanged;

            hudUI.Initialize(
                activeTheme,
                gridManager.BoardFrameRect,
                RestartGame,
                ShowMainMenu,
                OpenShop,
                () =>
                {
                    if (_isGameOver || _inMainMenu || _isGravityCascading) return;
                    ClearIdleAutoHint();
                    tutorialUI?.NotifyBoosterActivated();
                    audioManager?.PlayBoosterClick();
                    boosterManager.OnRotateButtonClicked();
                },
                () =>
                {
                    if (_isGameOver || _inMainMenu || _isGravityCascading) return;
                    ClearIdleAutoHint();
                    tutorialUI?.NotifyBoosterActivated();
                    audioManager?.PlayBoosterClick();
                    boosterManager.TryExecuteRefresh(_score, comboSystem.CurrentCombo);
                },
                () =>
                {
                    if (_isGameOver || _inMainMenu || _isGravityCascading) return;
                    ClearIdleAutoHint();
                    tutorialUI?.NotifyBoosterActivated();
                    audioManager?.PlayBoosterClick();
                    boosterManager.OnHammerButtonClicked();
                },
                () => { ClearIdleAutoHint(); audioManager?.PlayBoosterClick(); boosterManager.CancelTargeting(); },
                OpenSettings);

            gameOverUI.Initialize(activeTheme, RestartGame, () => audioManager?.PlayBoosterClick());
            levelResultUI.Initialize(ShowMainMenu, () => audioManager?.PlayBoosterClick());

            mainMenuUI.Initialize(
                StartLevelMode,
                StartEndlessMode,
                OpenShop,
                OpenRoomDecor,
                OpenSettings,
                StartGravityMode,
                StartDailyChallenge,
                OpenQuestsChest);

            EnsurePhase9BOverlaysCreated();
            reviveUI?.Initialize(activeTheme);
            questsChestUI?.Initialize(saveManager, audioManager, activeTheme, HandleModalOverlayClosed);
            layoutController.SetPhase9BModalReferences(reviveUI, questsChestUI);

            shopUI.Initialize(
                saveManager,
                availableSkins,
                availableThemes,
                HandleSelectOrBuySkin,
                HandleSelectOrBuyTheme,
                HandleModalOverlayClosed);

            roomDecorUI?.Initialize(
                saveManager,
                audioManager,
                HandleRoomCompleted,
                HandleModalOverlayClosed);

            settingsUI?.Initialize(
                saveManager,
                audioManager,
                ApplyAudioAndFeedbackSettings,
                HandleResetProgress,
                HandleModalOverlayClosed,
                HandleReplayTutorial);

            if (tutorialUI == null)
            {
                tutorialUI = FindAnyObjectByType<TutorialUI>(FindObjectsInactive.Include);
            }
            tutorialUI?.Initialize(
                activeTheme,
                gridManager,
                blockSpawner,
                layoutController.TrayContainerRect,
                layoutController.HoldContainerRect,
                layoutController.BoosterContainerRect,
                hudUI.FeverBarRect,
                HandleTutorialCompleted);
            layoutController.SetTutorialReference(tutorialUI);

            saveManager.OnGoldChanged += HandleGoldChanged;
            saveManager.OnHighScoreChanged += HandleHighScoreChanged;
            saveManager.OnStarsChanged += HandleStarsChanged;
            saveManager.OnQuestsOrChestChanged += HandleQuestsOrChestChanged;

            if (!_subscribedLoc)
            {
                Loc.OnLanguageChanged += HandleLanguageChanged;
                _subscribedLoc = true;
            }

            ApplyAudioAndFeedbackSettings();
            ApplySkinAndThemeLive(activeSkin, activeTheme);

            hudUI.SetBestScore(saveManager.Data.highScore);
            hudUI.SetGold(saveManager.Data.gold, animate: false);
            mainMenuUI.Refresh(saveManager);

            layoutController.ForceRebuildLayout();
        }

        private void ApplyAudioAndFeedbackSettings()
        {
            if (saveManager == null || saveManager.Data == null) return;
            audioManager?.ApplySettings(saveManager.Data.sfxEnabled, saveManager.Data.musicEnabled);
            hudUI?.SetScreenShakeEnabled(saveManager.Data.screenShakeEnabled);
            if (!saveManager.Data.autoHintEnabled)
            {
                ClearIdleAutoHint();
            }
        }

        private void HandleLanguageChanged()
        {
            RefreshModeStatCard();
            if (!_inMainMenu)
            {
                if (_currentMode == GameMode.Level)
                {
                    hudUI?.SetLevelObjectiveText(levelController.BuildObjectiveHudText(_score, gridManager));
                }
                else if (_currentMode == GameMode.DailyChallenge)
                {
                    hudUI?.SetLevelObjectiveText(BuildDailyHudText());
                }
                else if (_currentMode == GameMode.Gravity)
                {
                    hudUI?.SetLevelObjectiveText(Loc.Get("hud.gravity_banner"));
                }
            }
            mainMenuUI?.Refresh(saveManager);
        }

        private void EnsurePhase9BOverlaysCreated()
        {
            Transform safeRoot = gameplayRoot != null ? gameplayRoot.transform.parent : null;
            if (reviveUI == null)
            {
                reviveUI = FindAnyObjectByType<ReviveUI>(FindObjectsInactive.Include);
                if (reviveUI == null && safeRoot != null)
                {
                    var go = new GameObject("ReviveOverlay", typeof(RectTransform), typeof(ReviveUI));
                    go.transform.SetParent(safeRoot, false);
                    reviveUI = go.GetComponent<ReviveUI>();
                }
            }
            if (questsChestUI == null)
            {
                questsChestUI = FindAnyObjectByType<QuestsChestUI>(FindObjectsInactive.Include);
                if (questsChestUI == null && safeRoot != null)
                {
                    var go = new GameObject("QuestsChestOverlay", typeof(RectTransform), typeof(QuestsChestUI));
                    go.transform.SetParent(safeRoot, false);
                    questsChestUI = go.GetComponent<QuestsChestUI>();
                }
            }
        }

        private bool IsAnyModalOpen()
        {
            return (shopUI != null && shopUI.IsVisible)
                || (roomDecorUI != null && roomDecorUI.IsVisible)
                || (settingsUI != null && settingsUI.IsVisible)
                || (reviveUI != null && reviveUI.IsVisible)
                || (questsChestUI != null && questsChestUI.IsVisible);
        }

        private void Update()
        {
            bool canTickIdleHint = !_inMainMenu
                && !_isGameOver
                && !_isGravityCascading
                && saveManager != null && saveManager.Data != null && saveManager.Data.autoHintEnabled
                && (boosterManager == null || boosterManager.ActiveMode == BoosterTargetingMode.None)
                && (dragController == null || !dragController.IsDragging)
                && !IsAnyModalOpen();

            if (!canTickIdleHint)
            {
                _idleHintTimer = 0f;
                if (_isIdleHintShowing)
                {
                    ClearIdleAutoHint();
                }
                return;
            }

            if (!_isIdleHintShowing)
            {
                _idleHintTimer += Time.deltaTime;
                if (_idleHintTimer >= IdleAutoHintDelaySeconds)
                {
                    TriggerIdleHintNow();
                }
            }
        }

        public bool TriggerIdleHintNow()
        {
            if (gridManager == null || blockSpawner == null)
            {
                return false;
            }

            if (!gridManager.TryFindBestHintMove(
                blockSpawner,
                holdSlotManager,
                out DragSourceType bestSource,
                out int bestSlotIndex,
                out BlockPieceInstance bestPiece,
                out int bestCol,
                out int bestRow,
                out _))
            {
                return false;
            }

            _isIdleHintShowing = true;
            _idleHintTimer = IdleAutoHintDelaySeconds;
            gridManager.ShowHintPreview(bestPiece, bestCol, bestRow);

            if (bestSource == DragSourceType.TraySlot)
            {
                blockSpawner.SetHintSlotHighlight(bestSlotIndex);
                holdSlotManager?.SetHintHighlight(false);
            }
            else
            {
                blockSpawner.SetHintSlotHighlight(-1);
                holdSlotManager?.SetHintHighlight(true);
            }

            return true;
        }

        public void ClearIdleAutoHint()
        {
            _idleHintTimer = 0f;
            if (!_isIdleHintShowing && (gridManager == null || !gridManager.IsHintPreviewActive))
            {
                return;
            }

            _isIdleHintShowing = false;
            gridManager?.ClearHintPreview();
            blockSpawner?.SetHintSlotHighlight(-1);
            holdSlotManager?.SetHintHighlight(false);
        }

        private void HandleResetProgress()
        {
            saveManager.ResetAllProgress();
            ResolveEquippedAssets();
            ApplySkinAndThemeLive(activeSkin, activeTheme);
            ApplyAudioAndFeedbackSettings();
            ShowMainMenu();
            shopUI?.Refresh();
            roomDecorUI?.Refresh();
        }

        private void HandleTutorialCompleted()
        {
            saveManager?.MarkTutorialCompleted();
            audioManager?.PlayPurchaseOrDecorPop();
        }

        public void HandleReplayTutorial()
        {
            saveManager?.ResetTutorial();
            if (_inMainMenu || _isGameOver || _currentMode == GameMode.DailyChallenge)
            {
                StartLevelMode(1);
                return;
            }

            dragController?.SetEnabled(true);
            tutorialUI?.RefreshTargetRects(hudUI.FeverBarRect);
            tutorialUI?.StartTutorial();
        }

        private void HandleDragSparkleRequested(Vector3 worldPos, Color tint)
        {
            hudUI?.SpawnDragMicroSparkle(worldPos, tint);
        }

        private void HandleRoomCompleted(string roomId, int goldReward, string bonusThemeId)
        {
            mainMenuUI?.Refresh(saveManager);
            if (shopUI != null && shopUI.IsVisible) shopUI.Refresh();
        }

        private void ResolveEquippedAssets()
        {
            if (availableSkins != null && availableSkins.Length > 0)
            {
                string targetSkin = saveManager.Data.equippedSkinId;
                for (int i = 0; i < availableSkins.Length; i++)
                {
                    if (availableSkins[i] != null && availableSkins[i].skinId == targetSkin)
                    {
                        activeSkin = availableSkins[i];
                        break;
                    }
                }
                if (activeSkin == null) activeSkin = availableSkins[0];
            }
            if (activeSkin == null) activeSkin = ScriptableObject.CreateInstance<BlockSkinSO>();

            if (availableThemes != null && availableThemes.Length > 0)
            {
                string targetTheme = saveManager.Data.equippedThemeId;
                for (int i = 0; i < availableThemes.Length; i++)
                {
                    if (availableThemes[i] != null && availableThemes[i].themeId == targetTheme)
                    {
                        activeTheme = availableThemes[i];
                        break;
                    }
                }
                if (activeTheme == null) activeTheme = availableThemes[0];
            }
            if (activeTheme == null) activeTheme = ScriptableObject.CreateInstance<BoardThemeSO>();
        }

        public void ApplySkinAndThemeLive(BlockSkinSO skin, BoardThemeSO theme)
        {
            if (skin != null) activeSkin = skin;
            if (theme != null) activeTheme = theme;

            if (mainCamera != null && activeTheme != null)
            {
                mainCamera.backgroundColor = activeTheme.backgroundBottomColor;
            }
            if (backgroundImage != null && activeTheme != null)
            {
                if (activeTheme.backgroundSprite != null)
                {
                    backgroundImage.sprite = activeTheme.backgroundSprite;
                }
                backgroundImage.color = activeTheme.backgroundTopColor;
            }
            if (trayPanelImage != null && activeTheme != null)
            {
                trayPanelImage.color = activeTheme.trayPanelColor;
                if (activeTheme.roundedPanelSprite != null)
                {
                    trayPanelImage.sprite = activeTheme.roundedPanelSprite;
                    trayPanelImage.type = Image.Type.Sliced;
                }
            }

            gridManager?.ApplyThemeAndSkin(activeSkin, activeTheme);
            blockSpawner?.SetSkin(activeSkin);
            holdSlotManager?.SetSkin(activeSkin);
            holdSlotManager?.ApplyTheme(activeTheme);
            dragController?.SetSkin(activeSkin);
            hudUI?.ApplyTheme(activeTheme);
            mainMenuUI?.ApplyTheme(activeTheme);
        }

        public void ShowMainMenu()
        {
            StopGravityCascadeIfRunning();
            ClearIdleAutoHint();
            _inMainMenu = true;
            _isGameOver = false;
            blockSpawner?.SetDeterministicSeed(null);
            boosterManager?.CancelTargeting();
            dragController?.SetEnabled(false);
            hudUI?.ClearActiveEffects();
            gameOverUI?.Hide();
            levelResultUI?.Hide();
            reviveUI?.Hide();
            questsChestUI?.Hide();
            shopUI?.Hide();
            roomDecorUI?.Hide();
            settingsUI?.Hide();
            tutorialUI?.HideWithoutCompleting();
            audioManager?.SetBgmPitch(1.0f);
            saveManager?.FlushIfDirty();

            if (gameplayRoot != null) gameplayRoot.SetActive(false);
            mainMenuUI?.Refresh(saveManager);
            mainMenuUI?.Show();
        }

        public void StartEndlessMode()
        {
            _currentMode = GameMode.Endless;
            EnterGameplay();
            StartNewGame();
        }

        public void StartGravityMode()
        {
            _currentMode = GameMode.Gravity;
            EnterGameplay();
            StartNewGame();
        }

        public void StartDailyChallenge()
        {
            _currentMode = GameMode.DailyChallenge;
            EnterGameplay();
            StartNewGame();
        }

        public void StartLevelMode(int levelNumber)
        {
            _currentMode = GameMode.Level;
            _currentLevelNumber = Mathf.Clamp(levelNumber, 1, Mathf.Max(1, levelController.TotalLevels));
            EnterGameplay();
            StartNewGame();
        }

        private void EnterGameplay()
        {
            _inMainMenu = false;
            mainMenuUI?.Hide();
            shopUI?.Hide();
            roomDecorUI?.Hide();
            settingsUI?.Hide();
            questsChestUI?.Hide();
            reviveUI?.Hide();
            if (gameplayRoot != null) gameplayRoot.SetActive(true);
            layoutController?.ForceRebuildLayout();
        }

        public void OpenShop()
        {
            ClearIdleAutoHint();
            saveManager?.FlushIfDirty();
            audioManager?.PlayBoosterClick();
            boosterManager?.CancelTargeting();
            dragController?.SetEnabled(false);
            roomDecorUI?.Hide();
            settingsUI?.Hide();
            shopUI?.Show(ShopUI.ShopTab.Skins);
        }

        public void OpenRoomDecor()
        {
            ClearIdleAutoHint();
            saveManager?.FlushIfDirty();
            audioManager?.PlayBoosterClick();
            boosterManager?.CancelTargeting();
            dragController?.SetEnabled(false);
            shopUI?.Hide();
            settingsUI?.Hide();
            roomDecorUI?.Show(0);
        }

        public void OpenSettings()
        {
            ClearIdleAutoHint();
            saveManager?.FlushIfDirty();
            audioManager?.PlayBoosterClick();
            boosterManager?.CancelTargeting();
            dragController?.SetEnabled(false);
            shopUI?.Hide();
            roomDecorUI?.Hide();
            questsChestUI?.Hide();
            settingsUI?.Show();
        }

        public void OpenQuestsChest()
        {
            ClearIdleAutoHint();
            saveManager?.FlushIfDirty();
            audioManager?.PlayBoosterClick();
            boosterManager?.CancelTargeting();
            dragController?.SetEnabled(false);
            shopUI?.Hide();
            roomDecorUI?.Hide();
            settingsUI?.Hide();
            questsChestUI?.Show();
        }

        private void HandleModalOverlayClosed()
        {
            saveManager?.FlushIfDirty();
            if (!_inMainMenu && !_isGameOver && !_isGravityCascading && !IsAnyModalOpen())
            {
                dragController?.SetEnabled(true);
            }
            mainMenuUI?.Refresh(saveManager);
            hudUI?.RefreshBoosterButtons(boosterManager, saveManager.Data.gold);
        }

        public bool HandleSelectOrBuySkin(BlockSkinSO skin)
        {
            if (skin == null) return false;
            bool ok = saveManager.TryPurchaseSkin(skin.skinId, skin.price);
            if (ok)
            {
                audioManager?.PlayPurchaseOrDecorPop();
                ApplySkinAndThemeLive(skin, activeTheme);
            }
            return ok;
        }

        public bool HandleSelectOrBuyTheme(BoardThemeSO theme)
        {
            if (theme == null) return false;
            bool ok = saveManager.TryPurchaseTheme(theme.themeId, theme.price);
            if (ok)
            {
                audioManager?.PlayPurchaseOrDecorPop();
                ApplySkinAndThemeLive(activeSkin, theme);
            }
            return ok;
        }

        private void HandlePiecePickedUp()
        {
            ClearIdleAutoHint();
            audioManager?.PlayPickup();
        }

        public void RestartGame()
        {
            StartNewGame();
        }

        public void StartNewGame()
        {
            StopGravityCascadeIfRunning();
            ClearIdleAutoHint();
            _isGameOver = false;
            _score = 0;
            _goldEarnedThisRun = 0;
            _beatBestThisRun = false;
            _dailyWonThisRun = false;
            _reviveUsedThisRun = false;

            gameOverUI.Hide();
            levelResultUI.Hide();
            reviveUI?.Hide();
            dragController.SetEnabled(true);
            hudUI.ClearActiveEffects();
            holdSlotManager.ResetHold();
            comboSystem.ResetCombo();
            audioManager?.SetBgmPitch(1.0f);
            boosterManager.ResetRunBoosters();

            if (_currentMode == GameMode.Level)
            {
                _dailySplashRng = null;
                blockSpawner.SetDeterministicSeed(null);
                levelController.SetupLevel(_currentLevelNumber, gridManager);
                hudUI.SetLevelObjectiveText(levelController.BuildObjectiveHudText(0, gridManager));
            }
            else if (_currentMode == GameMode.DailyChallenge)
            {
                int todaySeed = SaveManager.GetTodaySeed();
                _dailySplashRng = new System.Random(todaySeed ^ 0x2F7B41D3);
                SetupDeterministicDailyBoard(todaySeed);
                blockSpawner.SetDeterministicSeed(todaySeed);
                hudUI.SetLevelObjectiveText(BuildDailyHudText());
            }
            else if (_currentMode == GameMode.Gravity)
            {
                _dailySplashRng = null;
                blockSpawner.SetDeterministicSeed(null);
                gridManager.ResetBoard();
                hudUI.SetLevelObjectiveText(Loc.Get("hud.gravity_banner"));
            }
            else
            {
                _dailySplashRng = null;
                blockSpawner.SetDeterministicSeed(null);
                gridManager.ResetBoard();
                hudUI.SetLevelObjectiveText(string.Empty);
            }

            RefreshModeStatCard();
            hudUI.SetScore(0, instant: true);
            hudUI.SetGold(saveManager.Data.gold, animate: false);
            hudUI.RefreshBoosterButtons(boosterManager, saveManager.Data.gold);

            blockSpawner.SpawnWave(_score, comboSystem.CurrentCombo);
            holdSlotManager.RefreshVisual();

            if (tutorialUI != null)
            {
                tutorialUI.RefreshTargetRects(hudUI.FeverBarRect);
                if (!saveManager.Data.tutorialCompleted && _currentMode != GameMode.DailyChallenge)
                {
                    tutorialUI.StartTutorial();
                }
                else
                {
                    tutorialUI.HideWithoutCompleting();
                }
            }
        }

        private void RefreshModeStatCard()
        {
            if (hudUI == null) return;

            if (_currentMode == GameMode.Endless)
            {
                hudUI.SetStatCard(Loc.Get("hud.best"), saveManager.Data.highScore, Color.white);
            }
            else if (_currentMode == GameMode.Gravity)
            {
                hudUI.SetStatCard(Loc.Get("hud.best"), saveManager.Data.gravityHighScore, Color.white);
            }
            else if (_currentMode == GameMode.DailyChallenge)
            {
                bool reached = _score >= DailyTargetScore;
                Color c = reached ? new Color(0.42f, 0.96f, 0.62f, 1f) : new Color(1.0f, 0.86f, 0.28f, 1f);
                hudUI.SetStatCard(Loc.Get("hud.goal"), DailyTargetScore, c);
            }
            else if (_currentMode == GameMode.Level)
            {
                LevelDefinition lvl = levelController != null ? levelController.CurrentLevel : null;
                if (lvl != null && lvl.targetScore > 0 && _score < lvl.targetScore)
                {
                    hudUI.SetStatCard(Loc.Get("hud.goal"), lvl.targetScore, new Color(0.56f, 0.92f, 1.0f, 1f));
                }
                else if (lvl != null && lvl.star3Score > 0)
                {
                    bool reached3Star = _score >= lvl.star3Score;
                    Color c = reached3Star ? new Color(0.42f, 0.96f, 0.62f, 1f) : new Color(1.0f, 0.86f, 0.26f, 1f);
                    hudUI.SetStatCard(Loc.Get("hud.goal3star"), lvl.star3Score, c);
                }
                else
                {
                    hudUI.SetStatCard(Loc.Get("hud.best"), saveManager.Data.highScore, Color.white);
                }
            }
        }

        private void SetupDeterministicDailyBoard(int dateSeed)
        {
            gridManager.ResetBoard();
            var rng = new System.Random(dateSeed ^ 0x5A3C9E1F);
            int colorCount = activeSkin != null ? activeSkin.ColorCount : 7;

            // Place 10 deterministic starter cells in the middle 6x6 region so every player gets the exact same board
            int placed = 0;
            int guard = 0;
            while (placed < 10 && guard < 80)
            {
                guard++;
                int c = rng.Next(1, GridManager.GridSize - 1);
                int r = rng.Next(1, GridManager.GridSize - 1);
                if (gridManager.IsOccupied(c, r))
                {
                    continue;
                }

                int colorIdx = rng.Next(0, colorCount);
                gridManager.PlacePresetCell(c, r, colorIdx, hasGem: false, iceHits: 0, countdownMoves: 0, bossHp: 0);
                placed++;
            }
        }

        private string BuildDailyHudText()
        {
            return Loc.Format("hud.daily_banner_fmt", SaveManager.GetTodayDateKey(), _score.ToString("N0"), DailyTargetScore.ToString("N0"));
        }

        private void StopGravityCascadeIfRunning()
        {
            if (_gravityCascadeCoroutine != null)
            {
                StopCoroutine(_gravityCascadeCoroutine);
                _gravityCascadeCoroutine = null;
            }
            _isGravityCascading = false;
        }

        public void HandlePieceDroppedOnBoard(
            BlockPieceInstance piece,
            int originCol,
            int originRow,
            DragSourceType sourceType,
            int traySlotIndex)
        {
            if (_isGameOver || _inMainMenu || _isGravityCascading || piece == null || !gridManager.CanPlace(piece.Shape, originCol, originRow))
            {
                return;
            }

            ClearIdleAutoHint();
            bool feverActiveOnMove = comboSystem.IsFeverActive;
            int feverMult = feverActiveOnMove ? ComboSystem.FeverRewardMultiplier : 1;

            // 1. Place piece on the 8x8 board
            gridManager.PlacePiece(piece, originCol, originRow, _placedCellsBuffer);
            audioManager?.PlayPlace();

            if (_currentMode == GameMode.Level)
            {
                levelController.RecordMove();
            }

            if (sourceType == DragSourceType.TraySlot)
            {
                blockSpawner.ConsumeSlot(traySlotIndex);
            }
            else
            {
                holdSlotManager.ConsumeHeldPiece();
            }

            AddScore(piece.Shape.Cells.Length * 10 * feverMult);
            saveManager.RecordQuestMovePlayed();
            tutorialUI?.NotifyPiecePlacedOnBoard();

            // 2. Evaluate completed rows & columns
            gridManager.FindCompletedLines(_completedRowsBuffer, _completedColsBuffer);
            int linesCleared = _completedRowsBuffer.Count + _completedColsBuffer.Count;

            comboSystem.OnMoveResolved(linesCleared, out int newCombo, out bool showComboPopup);
            if (linesCleared > 0) saveManager.RecordQuestLinesCleared(linesCleared);
            if (linesCleared > 0 && newCombo >= 2) saveManager.RecordQuestComboHit();
            bool jellyBurstTriggered = false;
            bool bossHitThisTurn = false;

            if (linesCleared > 0)
            {
                SpawnLineClearFlashes(_completedRowsBuffer, _completedColsBuffer, feverActiveOnMove);
                Vector3 centerWorld = ComputeCellsCenterWorld(_placedCellsBuffer);

                ClearResolutionResult clearResult = specialBlockResolver.ResolveClears(
                    gridManager,
                    _completedRowsBuffer,
                    _completedColsBuffer,
                    _placedCellsBuffer,
                    piece.ColorIndex,
                    newCombo);

                jellyBurstTriggered = clearResult.JellyBurstClusters > 0;
                bossHitThisTurn = clearResult.ClearSummary.BossHits > 0;
                ProcessClearRewardsAndFeedback(clearResult, centerWorld, newCombo, showComboPopup, feverMult);

                // Fever Mode mini-splash: clears 2 random adjacent occupied cells (or cracks Ice)
                if (feverActiveOnMove)
                {
                    int splashed = gridManager.TriggerFeverMiniSplash(_placedCellsBuffer, 2, out CellClearSummary splashSum, _dailySplashRng);
                    if (splashed > 0)
                    {
                        if (splashSum.BossHits > 0) bossHitThisTurn = true;
                        if (_currentMode == GameMode.Level && splashSum.GemsCollected > 0)
                        {
                            levelController.RecordClearedGems(splashSum.GemsCollected);
                        }
                        int splashPts = (splashSum.BlocksDestroyed * 25 + splashSum.IceCracked * 20) * feverMult;
                        if (splashPts > 0) AddScore(splashPts);
                        hudUI.ShowPopupAtWorld(Loc.Get("fx.fever_splash"), new Color(1.0f, 0.45f, 0.88f, 1f), centerWorld, fontSize: 42, yOffset: -120f);
                    }
                }
            }

            // 2b. Advance Fever Mode meter / 3-move countdown
            comboSystem.AdvanceFeverAfterMove(
                feverActiveOnMove,
                linesCleared,
                newCombo,
                jellyBurstTriggered,
                out bool feverJustActivated,
                out bool feverJustEnded);

            if (feverJustActivated)
            {
                audioManager?.PlayFeverActivate();
                audioManager?.SetBgmPitch(1.08f);
                Vector3 boardCenter = gridManager.GridAreaRect.position;
                hudUI.ShowPopupAtWorld(Loc.Get("fx.fever_mode"), new Color(1.0f, 0.38f, 0.78f, 1f), boardCenter, fontSize: 68, yOffset: 40f);
                hudUI.SpawnBurstAtWorld(boardCenter, new Color(1.0f, 0.84f, 0.25f, 1f), 26);
                hudUI.SpawnShockwaveAtWorld(boardCenter, new Color(1.0f, 0.38f, 0.78f, 0.95f), 64f, 460f, 0.34f);
                hudUI.TriggerBoardShake(20f, 0.25f);
            }
            else if (feverJustEnded)
            {
                audioManager?.SetBgmPitch(1.0f);
            }

            // 2c. Gravity Cascade Mode: drop blocks downward and auto-cascade any newly formed lines
            if (_currentMode == GameMode.Gravity && linesCleared > 0)
            {
                gridManager.ApplyGravityDownward();
                gridManager.FindCompletedLines(_completedRowsBuffer, _completedColsBuffer);
                if (_completedRowsBuffer.Count + _completedColsBuffer.Count > 0)
                {
                    _isGravityCascading = true;
                    dragController.SetEnabled(false);
                    _gravityCascadeCoroutine = StartCoroutine(RunGravityCascadeRoutine(piece.ColorIndex, feverMult));
                    return;
                }
            }

            FinalizeMoveAfterResolution(bossHitThisTurn);
        }

        private void FinalizeMoveAfterResolution(bool bossHitThisTurn)
        {
            // 3. Level Mode: update objectives, check Victory, advance Moving Pet Boss, tick Countdown Bombs
            if (_currentMode == GameMode.Level)
            {
                hudUI.SetLevelObjectiveText(levelController.BuildObjectiveHudText(_score, gridManager));
                if (levelController.AreObjectivesComplete(_score, gridManager))
                {
                    TriggerLevelVictory();
                    return;
                }

                // Mischievous Jelly Cat Mini-Boss hops 1 orthogonal cell if not hit this turn
                if (!bossHitThisTurn && gridManager.HasAliveBoss())
                {
                    if (gridManager.TryAdvanceBossAfterMove(out Vector2Int fromCell, out Vector2Int _, out bool leftFrost))
                    {
                        if (leftFrost)
                        {
                            Vector3 frostPos = gridManager.GetCellWorldPosition(fromCell.x, fromCell.y);
                            hudUI.ShowPopupAtWorld(Loc.Get("fx.frost"), new Color(0.65f, 0.94f, 1.0f, 1f), frostPos, fontSize: 38, yOffset: 24f);
                            hudUI.SpawnBurstAtWorld(frostPos, new Color(0.75f, 0.96f, 1.0f, 1f), 8);
                        }
                        hudUI.SetLevelObjectiveText(levelController.BuildObjectiveHudText(_score, gridManager));
                    }
                }

                // Tick remaining Countdown Bombs by 1 move
                if (gridManager.TickCountdownBombs(_explodedBombsBuffer))
                {
                    for (int i = 0; i < _explodedBombsBuffer.Count; i++)
                    {
                        Vector3 pos = gridManager.GetCellWorldPosition(_explodedBombsBuffer[i].x, _explodedBombsBuffer[i].y);
                        hudUI.SpawnBurstAtWorld(pos, new Color(1.0f, 0.30f, 0.18f, 1f), 18);
                        hudUI.ShowPopupAtWorld("BOOM!", new Color(1.0f, 0.25f, 0.25f, 1f), pos, fontSize: 64);
                    }
                    hudUI.TriggerBoardShake(26f, 0.28f);
                    TriggerLevelFailure(Loc.Get("fx.bomb_exploded"));
                    return;
                }
            }
            else if (_currentMode == GameMode.DailyChallenge)
            {
                hudUI.SetLevelObjectiveText(BuildDailyHudText());
                if (!_dailyWonThisRun && _score >= DailyTargetScore)
                {
                    TriggerDailyVictory();
                    return;
                }
            }

            // 4. Spawn a fresh wave of 3 pieces if tray is empty & flush dirty save cleanly
            if (blockSpawner.IsTrayEmpty)
            {
                blockSpawner.SpawnWave(_score, comboSystem.CurrentCombo);
                saveManager.FlushIfDirty();
            }
            else
            {
                blockSpawner.RefreshVisuals();
            }

            holdSlotManager.RefreshVisual();

            // 5. Evaluate Game Over / Level Failed
            CheckForGameOver();
        }

        private IEnumerator RunGravityCascadeRoutine(int fallbackColorIndex, int feverMult)
        {
            int cascadeStep = 1;
            while (cascadeStep < 16)
            {
                yield return CascadeStepWait;
                if (!ExecuteSingleGravityCascadeStep(cascadeStep, fallbackColorIndex, feverMult))
                {
                    break;
                }
                cascadeStep++;
            }

            _gravityCascadeCoroutine = null;
            _isGravityCascading = false;
            if (!_isGameOver && !_inMainMenu)
            {
                dragController.SetEnabled(true);
                FinalizeMoveAfterResolution(bossHitThisTurn: false);
            }
        }

        /// <summary>
        /// Synchronously flushes any pending Gravity Cascade chain (returns total cascade clears triggered).
        /// Useful for deterministic verification and immediate board settlement.
        /// </summary>
        public int FlushGravityCascadeImmediate(int fallbackColorIndex = 0)
        {
            StopGravityCascadeIfRunning();
            int feverMult = comboSystem.ActiveRewardMultiplier;
            int totalCascadeSteps = 0;
            int step = 1;
            while (step < 16)
            {
                gridManager.ApplyGravityDownward();
                if (!ExecuteSingleGravityCascadeStep(step, fallbackColorIndex, feverMult))
                {
                    break;
                }
                totalCascadeSteps++;
                step++;
            }

            if (!_isGameOver && !_inMainMenu)
            {
                dragController.SetEnabled(true);
            }
            return totalCascadeSteps;
        }

        private bool ExecuteSingleGravityCascadeStep(int cascadeStep, int fallbackColorIndex, int feverMult)
        {
            gridManager.FindCompletedLines(_completedRowsBuffer, _completedColsBuffer);
            int cascadeLines = _completedRowsBuffer.Count + _completedColsBuffer.Count;
            if (cascadeLines <= 0)
            {
                return false;
            }

            int cascadeMultiplier = cascadeStep + 1; // x2, x3, x4...
            saveManager.RecordQuestLinesCleared(cascadeLines);
            SpawnLineClearFlashes(_completedRowsBuffer, _completedColsBuffer, comboSystem.IsFeverActive);
            _cascadeAnchorBuffer.Clear();
            ClearResolutionResult res = specialBlockResolver.ResolveClears(
                gridManager,
                _completedRowsBuffer,
                _completedColsBuffer,
                _cascadeAnchorBuffer,
                fallbackColorIndex,
                comboSystem.CurrentCombo + cascadeStep);

            Vector3 boardCenter = gridManager.GridAreaRect.position;
            audioManager?.PlayLineClear(comboSystem.CurrentCombo + cascadeMultiplier);

            int cascadePts = (cascadeLines * 120 * cascadeMultiplier + res.JellyBurstExtraCells * 50) * feverMult;
            AddScore(cascadePts);

            int cascadeGold = (cascadeLines * 6 + cascadeMultiplier * 5) * feverMult;
            if (cascadeGold > 0)
            {
                _goldEarnedThisRun += cascadeGold;
                saveManager.AddGold(cascadeGold, flushImmediately: false);
                hudUI.SpawnFlyingGoldOrbs(boardCenter, Mathf.Clamp(3 + cascadeGold / 20, 3, 6));
            }

            Color cascColor = cascadeMultiplier >= 3
                ? new Color(0.35f, 0.96f, 1.0f, 1f)
                : new Color(1.0f, 0.80f, 0.24f, 1f);
            hudUI.ShowPopupAtWorld($"CASCADE x{cascadeMultiplier}!", cascColor, boardCenter, fontSize: 60, yOffset: 54f);
            hudUI.ShowPopupAtWorld($"+{cascadePts}", Color.white, boardCenter, fontSize: 44, yOffset: -6f);
            hudUI.SpawnBurstAtWorld(boardCenter, cascColor, 16);
            hudUI.TriggerBoardShake(14f + cascadeStep * 3f, 0.20f);

            // Charge Fever meter on auto-cascades too!
            if (!comboSystem.IsFeverActive)
            {
                comboSystem.AdvanceFeverAfterMove(
                    wasFeverActiveBeforeMove: false,
                    linesCleared: cascadeLines,
                    comboLevel: cascadeMultiplier,
                    jellyBurstTriggered: res.JellyBurstClusters > 0,
                    out bool feverActivated,
                    out _);

                if (feverActivated)
                {
                    audioManager?.PlayFeverActivate();
                    audioManager?.SetBgmPitch(1.08f);
                    hudUI.ShowPopupAtWorld(Loc.Get("fx.fever_mode"), new Color(1.0f, 0.38f, 0.78f, 1f), boardCenter, fontSize: 66, yOffset: 112f);
                }
            }

            gridManager.ApplyGravityDownward();
            return true;
        }

        private void ProcessClearRewardsAndFeedback(
            ClearResolutionResult clearResult,
            Vector3 centerWorld,
            int newCombo,
            bool showComboPopup,
            int feverMult)
        {
            int linesCleared = clearResult.LinesCleared;
            CellClearSummary summary = clearResult.ClearSummary;

            if (linesCleared > 0) audioManager?.PlayLineClear(Mathf.Max(1, newCombo));
            if (clearResult.JellyBurstClusters > 0) audioManager?.PlayJellyBurst();
            if (summary.IceBroken > 0) audioManager?.PlayIceCrack(broken: true);
            else if (summary.IceCracked > 0) audioManager?.PlayIceCrack(broken: false);
            if (summary.GemsCollected > 0) audioManager?.PlayGemCollect();

            if (_currentMode == GameMode.Level && summary.GemsCollected > 0)
            {
                levelController.RecordClearedGems(summary.GemsCollected);
            }

            int lineMultiplier = linesCleared >= 2 ? linesCleared : 1;
            int comboMultiplier = Mathf.Max(1, newCombo);
            // Jelly Burst awards 2x points (50 vs 25) for burst cluster cells!
            int clearPoints = (linesCleared * 100 * lineMultiplier
                + clearResult.JellyBurstExtraCells * 50
                + clearResult.SpecialExtraCells * 25
                + summary.CountdownBombsDefused * 150
                + summary.GemsCollected * 50
                + summary.IceBroken * 40
                + summary.BossHits * 100
                + (summary.BossDefeated ? 250 : 0)) * comboMultiplier * feverMult;

            if (clearPoints > 0)
            {
                AddScore(clearPoints);
            }

            if (summary.BossHits > 0)
            {
                Vector3 bossWorld = gridManager.GetCellWorldPosition(summary.LastBossHitCell.x, summary.LastBossHitCell.y);
                if (summary.BossDefeated)
                {
                    audioManager?.PlayPurchaseOrDecorPop();
                    hudUI.ShowPopupAtWorld(Loc.Get("fx.boss_defeated"), new Color(1.0f, 0.86f, 0.22f, 1f), bossWorld, fontSize: 60, yOffset: 92f);
                    hudUI.SpawnBurstAtWorld(bossWorld, new Color(1.0f, 0.84f, 0.22f, 1f), 24);
                    hudUI.SpawnShockwaveAtWorld(bossWorld, new Color(1.0f, 0.86f, 0.25f, 1f), 50f, 380f, 0.32f);
                    hudUI.TriggerBoardShake(22f, 0.26f);
                }
                else
                {
                    audioManager?.PlayBombBoom();
                    hudUI.ShowPopupAtWorld(Loc.Get("fx.boss_bonk"), new Color(1.0f, 0.36f, 0.78f, 1f), bossWorld, fontSize: 54, yOffset: 80f);
                    hudUI.TriggerBoardShake(18f, 0.22f);
                }
            }

            int goldEarned = (linesCleared * 5
                + (linesCleared >= 2 ? 10 : 0)
                + (clearResult.JellyBurstClusters > 0 ? 10 : 0)
                + (newCombo >= 2 ? newCombo * 5 : 0)
                + clearResult.TriggeredSpecials.Count * 12
                + summary.CountdownBombsDefused * 15) * feverMult;

            if (goldEarned > 0)
            {
                _goldEarnedThisRun += goldEarned;
                saveManager.AddGold(goldEarned, flushImmediately: false);
            }

            if (clearPoints > 0)
            {
                string ptsLabel = feverMult > 1 ? $"+{clearPoints} (x{feverMult}!)" : $"+{clearPoints}";
                hudUI.ShowPopupAtWorld(ptsLabel, Color.white, centerWorld, fontSize: 46, yOffset: 8f);
            }

            if (clearResult.JellyBurstClusters > 0)
            {
                Vector3 burstWorld = clearResult.JellyBurstFocusCell.x >= 0
                    ? gridManager.GetCellWorldPosition(clearResult.JellyBurstFocusCell.x, clearResult.JellyBurstFocusCell.y)
                    : centerWorld;
                Color jbColor = new Color(1.0f, 0.42f, 0.92f, 1f);
                hudUI.ShowPopupAtWorld(Loc.Get("fx.jelly_burst"), jbColor, burstWorld, fontSize: 62, yOffset: 108f);
                hudUI.SpawnBurstAtWorld(burstWorld, jbColor, 22);
                hudUI.SpawnShockwaveAtWorld(burstWorld, jbColor, 48f, 340f, 0.30f);
            }

            if (summary.CountdownBombsDefused > 0)
            {
                hudUI.ShowPopupAtWorld(Loc.Get("fx.bomb_defused"), new Color(0.42f, 0.96f, 0.62f, 1f), centerWorld, fontSize: 48, yOffset: -36f);
            }
            else if (summary.GemsCollected > 0)
            {
                hudUI.ShowPopupAtWorld($"+{summary.GemsCollected} GEM{(summary.GemsCollected > 1 ? "S" : "")}!", new Color(0.48f, 0.96f, 1.0f, 1f), centerWorld, fontSize: 44, yOffset: -36f);
            }

            if (linesCleared >= 2)
            {
                string praiseText;
                Color praiseColor;
                int praiseSize;

                if (linesCleared >= 4)
                {
                    praiseText = "UNBELIEVABLE!";
                    praiseColor = new Color(0.42f, 0.96f, 1.0f, 1f);
                    praiseSize = 70;
                }
                else if (linesCleared == 3)
                {
                    praiseText = "AMAZING!";
                    praiseColor = new Color(1.0f, 0.45f, 0.85f, 1f);
                    praiseSize = 64;
                }
                else
                {
                    praiseText = "GREAT!";
                    praiseColor = new Color(1.0f, 0.78f, 0.22f, 1f);
                    praiseSize = 58;
                }

                hudUI.ShowPopupAtWorld(praiseText, praiseColor, centerWorld, fontSize: praiseSize, yOffset: 72f);
                hudUI.SpawnBurstAtWorld(centerWorld, praiseColor, 14 + linesCleared * 6);
            }

            if (showComboPopup)
            {
                Color comboColor = newCombo >= 4
                    ? new Color(0.45f, 0.95f, 1.0f, 1f)
                    : new Color(1.0f, 0.85f, 0.22f, 1f);
                float comboOffsetY = linesCleared >= 2 ? 138f : 76f;
                hudUI.ShowPopupAtWorld($"COMBO x{newCombo}!", comboColor, centerWorld, fontSize: 58, yOffset: comboOffsetY);
            }

            for (int i = 0; i < clearResult.TriggeredSpecials.Count; i++)
            {
                SpecialEventInfo ev = clearResult.TriggeredSpecials[i];
                Vector3 pos = gridManager.GetCellWorldPosition(ev.Cell.x, ev.Cell.y);
                if (ev.Type == SpecialBlockType.Bomb)
                {
                    audioManager?.PlayBombBoom();
                    hudUI.ShowPopupAtWorld("BOMB BOOM!", activeSkin.bombGlowColor, pos, fontSize: 52, yOffset: 30f);
                    hudUI.SpawnShockwaveAtWorld(pos, activeSkin.bombGlowColor, 54f, 350f, 0.30f);
                }
                else if (ev.Type == SpecialBlockType.Lightning)
                {
                    audioManager?.PlayLightningZap();
                    hudUI.ShowPopupAtWorld("LIGHTNING ZAP!", activeSkin.lightningGlowColor, pos, fontSize: 52, yOffset: 30f);
                    hudUI.SpawnShockwaveAtWorld(pos, activeSkin.lightningGlowColor, 44f, 290f, 0.28f);
                }
            }

            // Spawn pooled zig-zag Lightning Arc chains to every zapped cell
            for (int i = 0; i < clearResult.LightningArcs.Count; i++)
            {
                LightningArcInfo arc = clearResult.LightningArcs[i];
                Vector3 fromW = gridManager.GetCellWorldPosition(arc.FromCell.x, arc.FromCell.y);
                Vector3 toW = gridManager.GetCellWorldPosition(arc.ToCell.x, arc.ToCell.y);
                hudUI.SpawnLightningArc(fromW, toW);
            }

            for (int i = 0; i < clearResult.SpawnedSpecials.Count; i++)
            {
                SpecialEventInfo ev = clearResult.SpawnedSpecials[i];
                Vector3 pos = gridManager.GetCellWorldPosition(ev.Cell.x, ev.Cell.y);
                string label = ev.Type == SpecialBlockType.Bomb ? "+ BOMB BLOCK!" : "+ LIGHTNING BLOCK!";
                Color color = ev.Type == SpecialBlockType.Bomb ? activeSkin.bombGlowColor : activeSkin.lightningGlowColor;
                hudUI.ShowPopupAtWorld(label, color, pos, fontSize: 40, yOffset: -42f);
            }

            if (goldEarned > 0)
            {
                hudUI.ShowPopupAtWorld($"+{goldEarned} GOLD", activeTheme.goldTextColor, centerWorld, fontSize: 34, yOffset: -86f);
                hudUI.SpawnFlyingGoldOrbs(centerWorld, Mathf.Clamp(3 + goldEarned / 20, 3, 6));
            }

            float shakeStrength = linesCleared >= 4 ? 26f
                : (linesCleared == 3 ? 21f
                : (linesCleared == 2 || clearResult.TriggeredSpecials.Count > 0 ? 16f : 6f));
            float shakeDuration = linesCleared >= 3 ? 0.25f : (linesCleared == 2 ? 0.21f : 0.14f);
            hudUI.TriggerBoardShake(shakeStrength, shakeDuration);
        }

        public bool ExecuteCrossLaserAtCell(int col, int row) => ExecuteHammerAtCell(col, row);

        public bool ExecuteHammerAtCell(int col, int row)
        {
            if (_isGameOver || _inMainMenu || _isGravityCascading || gridManager == null || !gridManager.IsInBounds(col, row))
            {
                return false;
            }

            ClearIdleAutoHint();

            // Validate that at least 1 occupied cell exists in row 'row' OR column 'col' before charging
            if (!gridManager.HasAnyOccupiedInCross(col, row))
            {
                Vector3 tapWorld = gridManager.GetCellWorldPosition(col, row);
                hudUI.ShowPopupAtWorld(Loc.Get("booster.empty_cross"), new Color(1f, 0.78f, 0.35f, 1f), tapWorld, fontSize: 38);
                return false;
            }

            if (!boosterManager.TryConsumeHammerCost())
            {
                return false;
            }

            Vector3 centerWorld = gridManager.GetCellWorldPosition(col, row);
            ClearResolutionResult laserRes = specialBlockResolver.ResolveCrossLaser(gridManager, col, row);

            audioManager?.PlayLightningZap();
            audioManager?.PlayBombBoom();
            if (laserRes.ClearSummary.IceBroken > 0) audioManager?.PlayIceCrack(broken: true);
            else if (laserRes.ClearSummary.IceCracked > 0) audioManager?.PlayIceCrack(broken: false);
            if (laserRes.ClearSummary.GemsCollected > 0) audioManager?.PlayGemCollect();

            // Full-row + full-column Cross Laser beam flashes + center shockwave
            hudUI.SpawnLineFlash(
                gridManager.GridAreaRect,
                row,
                isRow: true,
                gridManager.CellSize,
                gridManager.CellGap,
                new Color(0.24f, 0.96f, 1.00f, 0.94f));
            hudUI.SpawnLineFlash(
                gridManager.GridAreaRect,
                col,
                isRow: false,
                gridManager.CellSize,
                gridManager.CellGap,
                new Color(1.00f, 0.78f, 0.24f, 0.92f));

            hudUI.ShowPopupAtWorld(Loc.Get("booster.laser_popup"), new Color(0.32f, 0.96f, 1.0f, 1f), centerWorld, fontSize: 54, yOffset: 54f);
            hudUI.SpawnBurstAtWorld(centerWorld, new Color(0.42f, 0.96f, 1.0f, 1f), 22);
            hudUI.SpawnShockwaveAtWorld(centerWorld, new Color(0.30f, 0.95f, 1.0f, 0.96f), 54f, 410f, 0.30f);
            hudUI.TriggerBoardShake(20f, 0.22f);

            for (int i = 0; i < laserRes.LightningArcs.Count; i++)
            {
                LightningArcInfo arc = laserRes.LightningArcs[i];
                hudUI.SpawnLightningArc(
                    gridManager.GetCellWorldPosition(arc.FromCell.x, arc.FromCell.y),
                    gridManager.GetCellWorldPosition(arc.ToCell.x, arc.ToCell.y));
            }

            int laserScore = laserRes.ClearSummary.BlocksDestroyed * 25
                + laserRes.ClearSummary.IceCracked * 20
                + laserRes.ClearSummary.IceBroken * 40
                + laserRes.ClearSummary.GemsCollected * 50
                + laserRes.ClearSummary.CountdownBombsDefused * 150
                + laserRes.ClearSummary.BossHits * 100
                + (laserRes.ClearSummary.BossDefeated ? 250 : 0);

            if (laserScore > 0) AddScore(laserScore);

            if (laserRes.ClearSummary.BossHits > 0)
            {
                Vector3 bossWorld = gridManager.GetCellWorldPosition(laserRes.ClearSummary.LastBossHitCell.x, laserRes.ClearSummary.LastBossHitCell.y);
                hudUI.ShowPopupAtWorld(
                    laserRes.ClearSummary.BossDefeated ? Loc.Get("fx.boss_defeated") : Loc.Get("fx.boss_bonk"),
                    laserRes.ClearSummary.BossDefeated ? new Color(1.0f, 0.86f, 0.22f, 1f) : new Color(1.0f, 0.36f, 0.78f, 1f),
                    bossWorld,
                    fontSize: 56,
                    yOffset: 94f);
            }

            if (_currentMode == GameMode.Gravity)
            {
                gridManager.ApplyGravityDownward();
                gridManager.FindCompletedLines(_completedRowsBuffer, _completedColsBuffer);
                if (_completedRowsBuffer.Count + _completedColsBuffer.Count > 0)
                {
                    _isGravityCascading = true;
                    dragController.SetEnabled(false);
                    _gravityCascadeCoroutine = StartCoroutine(RunGravityCascadeRoutine(0, comboSystem.ActiveRewardMultiplier));
                    return true;
                }
            }
            else if (_currentMode == GameMode.DailyChallenge)
            {
                hudUI.SetLevelObjectiveText(BuildDailyHudText());
                if (!_dailyWonThisRun && _score >= DailyTargetScore)
                {
                    TriggerDailyVictory();
                    return true;
                }
            }
            else if (_currentMode == GameMode.Level)
            {
                if (laserRes.ClearSummary.GemsCollected > 0)
                {
                    levelController.RecordClearedGems(laserRes.ClearSummary.GemsCollected);
                }

                hudUI.SetLevelObjectiveText(levelController.BuildObjectiveHudText(_score, gridManager));
                if (levelController.AreObjectivesComplete(_score, gridManager))
                {
                    TriggerLevelVictory();
                    return true;
                }
            }

            blockSpawner.RefreshVisuals();
            holdSlotManager.RefreshVisual();
            CheckForGameOver();
            return true;
        }

        private void HandleHammerCellSelected(int col, int row)
        {
            ExecuteHammerAtCell(col, row);
        }

        private void HandlePieceRotated()
        {
            Vector3 center = gridManager.GridAreaRect.position;
            hudUI.ShowPopupAtWorld(Loc.Get("booster.rotated_popup"), new Color(0.42f, 0.92f, 1.0f, 1f), center, fontSize: 44);
            if (!_isGameOver && !_inMainMenu && !_isGravityCascading)
            {
                CheckForGameOver();
            }
        }

        private void HandleTrayRefreshed()
        {
            Vector3 center = gridManager.GridAreaRect.position;
            hudUI.ShowPopupAtWorld(Loc.Get("booster.refreshed_popup"), new Color(0.42f, 0.96f, 0.64f, 1f), center, fontSize: 44);
            if (!_isGameOver && !_inMainMenu && !_isGravityCascading)
            {
                CheckForGameOver();
            }
        }

        private void HandleBoostersChanged()
        {
            hudUI?.RefreshBoosterButtons(boosterManager, saveManager.Data.gold);
        }

        private void HandleBoosterTargetingChanged(BoosterTargetingMode mode)
        {
            ClearIdleAutoHint();
            if (mode != BoosterTargetingMode.None)
            {
                tutorialUI?.NotifyBoosterActivated();
            }
            hudUI?.SetTargetingMode(mode, boosterManager != null && boosterManager.IsShowingFirstTimeTip);
        }

        private void HandleBoosterFeedback(string message)
        {
            if (gridManager != null)
            {
                hudUI.ShowPopupAtWorld(message, new Color(1.0f, 0.78f, 0.28f, 1f), gridManager.GridAreaRect.position, fontSize: 42);
            }
        }

        private void HandleTrayPieceDroppedOnHold(int traySlotIndex)
        {
            if (_isGameOver || _inMainMenu || _isGravityCascading)
            {
                return;
            }

            ClearIdleAutoHint();

            BlockPieceInstance trayPiece = blockSpawner.GetPiece(traySlotIndex);
            if (trayPiece == null)
            {
                return;
            }

            BlockPieceInstance previousHeld = holdSlotManager.StoreOrSwap(trayPiece);
            if (previousHeld != null)
            {
                blockSpawner.SetPiece(traySlotIndex, previousHeld);
                blockSpawner.SetSlotHidden(traySlotIndex, false);
            }
            else
            {
                blockSpawner.ConsumeSlot(traySlotIndex);
                if (blockSpawner.IsTrayEmpty)
                {
                    blockSpawner.SpawnWave(_score, comboSystem.CurrentCombo);
                }
            }

            holdSlotManager.RefreshVisual();
            tutorialUI?.NotifyPieceDroppedOnHold();
            CheckForGameOver();
        }

        private void SpawnLineClearFlashes(List<int> rows, List<int> cols, bool isFever)
        {
            Color flashCol = isFever
                ? new Color(1.00f, 0.42f, 0.82f, 0.88f)
                : new Color(0.75f, 0.96f, 1.00f, 0.85f);

            for (int i = 0; i < rows.Count; i++)
            {
                hudUI.SpawnLineFlash(gridManager.GridAreaRect, rows[i], true, gridManager.CellSize, gridManager.CellGap, flashCol);
            }
            for (int i = 0; i < cols.Count; i++)
            {
                hudUI.SpawnLineFlash(gridManager.GridAreaRect, cols[i], false, gridManager.CellSize, gridManager.CellGap, flashCol);
            }
        }

        private void AddScore(int delta)
        {
            if (delta <= 0)
            {
                return;
            }

            _score += delta;
            hudUI.SetScore(_score, instant: false);

            if (_currentMode == GameMode.Endless && saveManager.TryUpdateHighScore(_score))
            {
                _beatBestThisRun = true;
            }
            else if (_currentMode == GameMode.Gravity && saveManager.TryUpdateGravityHighScore(_score))
            {
                _beatBestThisRun = true;
            }
            else if (_currentMode == GameMode.Level || _currentMode == GameMode.DailyChallenge)
            {
                RefreshModeStatCard();
            }
        }

        private void TriggerDailyVictory()
        {
            _dailyWonThisRun = true;
            _isGameOver = true;
            audioManager?.SetBgmPitch(1.0f);
            audioManager?.PlayLevelWin();
            boosterManager.CancelTargeting();
            dragController.SetEnabled(false);

            saveManager.RecordDailyVictory(_score, DailyGoldReward, DailyBonusStars, out bool firstCompletion);
            saveManager.FlushIfDirty();
            mainMenuUI?.Refresh(saveManager);

            levelResultUI.ShowDailyVictory(
                SaveManager.GetTodayDateKey(),
                _score,
                DailyGoldReward,
                DailyBonusStars,
                saveManager.Data.dailyStreak,
                firstCompletion,
                StartDailyChallenge);
        }

        private void TriggerLevelVictory()
        {
            _isGameOver = true;
            tutorialUI?.HideWithoutCompleting();
            audioManager?.SetBgmPitch(1.0f);
            audioManager?.PlayLevelWin();
            boosterManager.CancelTargeting();
            dragController.SetEnabled(false);

            // Efficiency Completion Bonus so fast pure-Ice / pure-Gem clears reliably earn 3 Stars
            int efficiencyBonus = levelController.CalculateEfficiencyBonus();
            if (efficiencyBonus > 0)
            {
                AddScore(efficiencyBonus);
            }

            int starsEarned = levelController.CalculateStars(_score);
            int goldReward = levelController.CurrentLevel != null ? levelController.CurrentLevel.goldReward : 40;
            saveManager.RecordQuestLevelWon();
            int newStars = saveManager.RecordLevelVictory(_currentLevelNumber, starsEarned, goldReward, levelController.TotalLevels);
            saveManager.FlushIfDirty();

            bool hasNext = _currentLevelNumber < levelController.TotalLevels;
            int nextLevel = hasNext ? _currentLevelNumber + 1 : _currentLevelNumber;

            levelResultUI.ShowVictory(
                _currentLevelNumber,
                starsEarned,
                _score,
                goldReward,
                newStars,
                hasNext,
                () => StartLevelMode(nextLevel));
        }

        private void TriggerLevelFailure(string reason)
        {
            _isGameOver = true;
            tutorialUI?.HideWithoutCompleting();
            audioManager?.SetBgmPitch(1.0f);
            audioManager?.PlayGameOver();
            boosterManager.CancelTargeting();
            dragController.SetEnabled(false);
            saveManager.FlushIfDirty();

            levelResultUI.ShowFailure(
                _currentLevelNumber,
                reason,
                _score,
                () => StartLevelMode(_currentLevelNumber));
        }

        public void TriggerNoMovesCheckForTest()
        {
            CheckForGameOver();
        }

        private void CheckForGameOver()
        {
            if (blockSpawner.HasAnyPlaceablePiece())
            {
                return;
            }

            if (holdSlotManager.CanPlaceHeldPiece())
            {
                return;
            }

            if (!holdSlotManager.HasPiece && blockSpawner.RemainingCount == 1)
            {
                return;
            }

            // Phase 9B, 10.5 & 10.6: Offer Second Chance / Revive ONCE per run (or usable Free Booster rescue)
            bool hasFreeBooster = boosterManager != null && boosterManager.HasAnyUsableFreeBooster();
            if ((!_reviveUsedThisRun || hasFreeBooster) && reviveUI != null)
            {
                ClearIdleAutoHint();
                boosterManager?.CancelTargeting();
                dragController?.SetEnabled(false);
                saveManager?.FlushIfDirty();
                System.Action reviveCb = !_reviveUsedThisRun ? (System.Action)(() => ExecuteRevive()) : null;
                System.Action freeBoosterCb = hasFreeBooster ? (System.Action)HandleUseFreeBoosterFromRevive : null;
                reviveUI.Show(
                    saveManager.Data.gold,
                    ReviveUI.ReviveGoldCost,
                    reviveCb,
                    CompleteGameOverAfterReviveDeclined,
                    freeBoosterCb);
                return;
            }

            CompleteGameOverAfterReviveDeclined();
        }

        private void HandleUseFreeBoosterFromRevive()
        {
            reviveUI?.Hide();
            audioManager?.PlayBoosterClick();
            if (!_inMainMenu && !_isGameOver && !_isGravityCascading && !IsAnyModalOpen())
            {
                dragController?.SetEnabled(true);
            }
            if (gridManager != null)
            {
                hudUI?.ShowPopupAtWorld(
                    Loc.Get("revive.free_booster_popup"),
                    new Color(0.28f, 0.90f, 1.0f, 1f),
                    gridManager.GridAreaRect.position,
                    fontSize: 40);
            }
        }

        public bool ExecuteRevive()
        {
            if (_reviveUsedThisRun || _isGameOver || _inMainMenu || gridManager == null)
            {
                return false;
            }

            if (saveManager == null || !saveManager.TrySpendGold(ReviveUI.ReviveGoldCost))
            {
                CompleteGameOverAfterReviveDeclined();
                return false;
            }

            _reviveUsedThisRun = true;
            ClearIdleAutoHint();
            reviveUI?.Hide();

            // Clear center 4x4 (cols 2..5, rows 2..5) safely respecting Ice, Gems, Countdown Bombs & Boss
            _reviveCenterCellsBuffer.Clear();
            for (int r = 2; r <= 5; r++)
            {
                for (int c = 2; c <= 5; c++)
                {
                    if (gridManager.IsOccupied(c, r))
                    {
                        _reviveCenterCellsBuffer.Add(new Vector2Int(c, r));
                    }
                }
            }

            if (_reviveCenterCellsBuffer.Count > 0)
            {
                gridManager.ClearCells(_reviveCenterCellsBuffer, extraBurstPerCell: 5, out CellClearSummary revSum);

                if (_currentMode == GameMode.Level)
                {
                    if (revSum.GemsCollected > 0) levelController.RecordClearedGems(revSum.GemsCollected);
                    if (revSum.BossHits > 0)
                    {
                        Vector3 bossWorld = gridManager.GetCellWorldPosition(revSum.LastBossHitCell.x, revSum.LastBossHitCell.y);
                        hudUI.ShowPopupAtWorld(
                            revSum.BossDefeated ? Loc.Get("fx.boss_defeated") : Loc.Get("fx.boss_bonk"),
                            revSum.BossDefeated ? new Color(1.0f, 0.86f, 0.22f, 1f) : new Color(1.0f, 0.36f, 0.78f, 1f),
                            bossWorld,
                            fontSize: 56,
                            yOffset: 94f);
                    }
                    hudUI.SetLevelObjectiveText(levelController.BuildObjectiveHudText(_score, gridManager));
                }
                else if (_currentMode == GameMode.Gravity)
                {
                    gridManager.ApplyGravityDownward();
                }
            }

            Vector3 boardCenter = gridManager.GridAreaRect.position;
            audioManager?.PlayFeverActivate();
            hudUI.ShowPopupAtWorld(Loc.Get("revive.popup"), new Color(0.32f, 0.98f, 0.72f, 1f), boardCenter, fontSize: 60, yOffset: 36f);
            hudUI.SpawnBurstAtWorld(boardCenter, new Color(0.32f, 0.96f, 1.0f, 1f), 26);
            hudUI.SpawnShockwaveAtWorld(boardCenter, new Color(0.30f, 0.96f, 0.78f, 0.96f), 58f, 440f, 0.34f);
            hudUI.TriggerBoardShake(18f, 0.22f);

            // Spawn fresh guaranteed-placeable wave of 3 pieces
            blockSpawner.SpawnWave(_score, comboSystem.CurrentCombo);
            holdSlotManager.RefreshVisual();

            if (_currentMode == GameMode.Gravity)
            {
                gridManager.FindCompletedLines(_completedRowsBuffer, _completedColsBuffer);
                if (_completedRowsBuffer.Count + _completedColsBuffer.Count > 0)
                {
                    StopGravityCascadeIfRunning();
                    _isGravityCascading = true;
                    dragController.SetEnabled(false);
                    _gravityCascadeCoroutine = StartCoroutine(RunGravityCascadeRoutine(0, comboSystem.ActiveRewardMultiplier));
                    return true;
                }
            }

            if (_currentMode == GameMode.Level && levelController.AreObjectivesComplete(_score, gridManager))
            {
                TriggerLevelVictory();
                return true;
            }

            dragController.SetEnabled(true);
            return true;
        }

        private void CompleteGameOverAfterReviveDeclined()
        {
            if (_currentMode == GameMode.Level)
            {
                TriggerLevelFailure(Loc.Get("fx.no_moves"));
                return;
            }

            if (_currentMode == GameMode.DailyChallenge)
            {
                _isGameOver = true;
                audioManager?.SetBgmPitch(1.0f);
                audioManager?.PlayGameOver();
                boosterManager.CancelTargeting();
                dragController.SetEnabled(false);
                saveManager.FlushIfDirty();
                levelResultUI.ShowDailyFailure(SaveManager.GetTodayDateKey(), _score, DailyTargetScore, StartDailyChallenge);
                return;
            }

            _isGameOver = true;
            audioManager?.SetBgmPitch(1.0f);
            audioManager?.PlayGameOver();
            boosterManager.CancelTargeting();
            dragController.SetEnabled(false);
            saveManager.FlushIfDirty();
            int bestForMode = _currentMode == GameMode.Gravity ? saveManager.Data.gravityHighScore : saveManager.Data.highScore;
            gameOverUI.Show(_score, bestForMode, _goldEarnedThisRun, _beatBestThisRun, isGravityMode: _currentMode == GameMode.Gravity);
        }

        private Vector3 ComputeCellsCenterWorld(List<Vector2Int> cells)
        {
            if (cells == null || cells.Count == 0)
            {
                return gridManager.GridAreaRect.position;
            }

            Vector3 sum = Vector3.zero;
            for (int i = 0; i < cells.Count; i++)
            {
                sum += gridManager.GetCellWorldPosition(cells[i].x, cells[i].y);
            }
            return sum / cells.Count;
        }

        private void HandleCellBurstRequested(Vector2 worldPos, Color color, int count)
        {
            hudUI.SpawnBurstAtWorld(worldPos, color, count);
        }

        private void HandleComboChanged(int combo, int graceMovesRemaining)
        {
            hudUI.SetComboState(combo, graceMovesRemaining);
        }

        private void HandleFeverChanged(float normalized01, bool isActive, int movesRemaining)
        {
            hudUI.SetFeverState(normalized01, isActive, movesRemaining);
        }

        private void HandleGoldChanged(int totalGold)
        {
            hudUI.SetGold(totalGold, animate: !_inMainMenu);
            hudUI.RefreshBoosterButtons(boosterManager, totalGold);
            mainMenuUI?.Refresh(saveManager);
            if (shopUI != null && shopUI.IsVisible)
            {
                shopUI.Refresh();
            }
        }

        private void HandleHighScoreChanged(int bestScore)
        {
            if (_currentMode == GameMode.Endless || _currentMode == GameMode.Gravity)
            {
                hudUI.SetBestScore(bestScore);
            }
        }

        private void HandleStarsChanged(int totalStars)
        {
            mainMenuUI?.Refresh(saveManager);
        }

        private void HandleQuestsOrChestChanged()
        {
            mainMenuUI?.Refresh(saveManager);
        }

        private void HandleLayoutUpdated()
        {
            gridManager.RefreshLayout();
            blockSpawner.RefreshVisuals();
            holdSlotManager.RefreshVisual();
        }
    }
}
