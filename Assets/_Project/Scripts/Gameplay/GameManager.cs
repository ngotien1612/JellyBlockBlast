using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using JellyBlockBlast.Core;
using JellyBlockBlast.Data;
using JellyBlockBlast.UI;

namespace JellyBlockBlast.Gameplay
{
    public class GameManager : MonoBehaviour
    {
        [Header("Default Assets (Phase 2 Swappable)")]
        [SerializeField] private BlockSkinSO activeSkin;
        [SerializeField] private BoardThemeSO activeTheme;

        [Header("Systems")]
        [SerializeField] private SaveManager saveManager;
        [SerializeField] private GridManager gridManager;
        [SerializeField] private BlockSpawner blockSpawner;
        [SerializeField] private HoldSlotManager holdSlotManager;
        [SerializeField] private ComboSystem comboSystem;
        [SerializeField] private DragController dragController;
        [SerializeField] private SpecialBlockResolver specialBlockResolver;
        [SerializeField] private HudUI hudUI;
        [SerializeField] private GameOverUI gameOverUI;
        [SerializeField] private ResponsiveLayoutController layoutController;

        [Header("Background Visuals")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image trayPanelImage;

        private readonly List<Vector2Int> _placedCellsBuffer = new List<Vector2Int>(9);
        private readonly List<int> _completedRowsBuffer = new List<int>(GridManager.GridSize);
        private readonly List<int> _completedColsBuffer = new List<int>(GridManager.GridSize);

        private int _score;
        private int _goldEarnedThisRun;
        private bool _beatBestThisRun;
        private bool _isGameOver;

        public int Score => _score;

        public void SetReferences(
            BlockSkinSO skin,
            BoardThemeSO theme,
            SaveManager save,
            GridManager grid,
            BlockSpawner spawner,
            HoldSlotManager hold,
            ComboSystem combo,
            DragController drag,
            SpecialBlockResolver resolver,
            HudUI hud,
            GameOverUI gameOver,
            ResponsiveLayoutController layout,
            Camera cam,
            Image bgImage,
            Image trayBgImage)
        {
            activeSkin = skin;
            activeTheme = theme;
            saveManager = save;
            gridManager = grid;
            blockSpawner = spawner;
            holdSlotManager = hold;
            comboSystem = combo;
            dragController = drag;
            specialBlockResolver = resolver;
            hudUI = hud;
            gameOverUI = gameOver;
            layoutController = layout;
            mainCamera = cam;
            backgroundImage = bgImage;
            trayPanelImage = trayBgImage;
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
        }

        private void Start()
        {
            InitializeSystems();
            StartNewGame();
        }

        private void OnDestroy()
        {
            if (dragController != null)
            {
                dragController.OnPieceDroppedOnBoard -= HandlePieceDroppedOnBoard;
                dragController.OnTrayPieceDroppedOnHold -= HandleTrayPieceDroppedOnHold;
            }
            if (gridManager != null)
            {
                gridManager.OnCellBurstRequested -= HandleCellBurstRequested;
            }
            if (comboSystem != null)
            {
                comboSystem.OnComboChanged -= HandleComboChanged;
            }
            if (saveManager != null)
            {
                saveManager.OnGoldChanged -= HandleGoldChanged;
                saveManager.OnHighScoreChanged -= HandleHighScoreChanged;
            }
            if (layoutController != null)
            {
                layoutController.OnLayoutUpdated -= HandleLayoutUpdated;
            }
        }

        private void InitializeSystems()
        {
            saveManager.Initialize();

            if (activeSkin == null)
            {
                activeSkin = ScriptableObject.CreateInstance<BlockSkinSO>();
            }
            if (activeTheme == null)
            {
                activeTheme = ScriptableObject.CreateInstance<BoardThemeSO>();
            }

            ApplyTheme(activeTheme);

            layoutController.Initialize();
            layoutController.OnLayoutUpdated += HandleLayoutUpdated;

            gridManager.Initialize(activeSkin, activeTheme);
            gridManager.OnCellBurstRequested += HandleCellBurstRequested;

            blockSpawner.Initialize(activeSkin, gridManager);
            holdSlotManager.Initialize(activeSkin, activeTheme, gridManager);

            dragController.Initialize(gridManager, blockSpawner, holdSlotManager, activeSkin, mainCamera);
            dragController.OnPieceDroppedOnBoard += HandlePieceDroppedOnBoard;
            dragController.OnTrayPieceDroppedOnHold += HandleTrayPieceDroppedOnHold;

            comboSystem.OnComboChanged += HandleComboChanged;

            hudUI.Initialize(activeTheme, gridManager.BoardFrameRect, RestartGame);
            gameOverUI.Initialize(activeTheme, RestartGame);

            saveManager.OnGoldChanged += HandleGoldChanged;
            saveManager.OnHighScoreChanged += HandleHighScoreChanged;

            hudUI.SetBestScore(saveManager.Data.highScore);
            hudUI.SetGold(saveManager.Data.gold, animate: false);

            // Force one synchronized layout pass so grid & tray previews have exact screen sizes on frame 1
            layoutController.ForceRebuildLayout();
        }

        public void ApplyTheme(BoardThemeSO theme)
        {
            if (theme == null)
            {
                return;
            }

            if (mainCamera != null)
            {
                mainCamera.backgroundColor = theme.backgroundBottomColor;
            }

            if (backgroundImage != null)
            {
                backgroundImage.color = theme.backgroundTopColor;
            }

            if (trayPanelImage != null)
            {
                trayPanelImage.color = theme.trayPanelColor;
                if (theme.roundedPanelSprite != null)
                {
                    trayPanelImage.sprite = theme.roundedPanelSprite;
                    trayPanelImage.type = Image.Type.Sliced;
                }
            }
        }

        public void RestartGame()
        {
            StartNewGame();
        }

        public void StartNewGame()
        {
            _isGameOver = false;
            _score = 0;
            _goldEarnedThisRun = 0;
            _beatBestThisRun = false;

            gameOverUI.Hide();
            dragController.SetEnabled(true);
            hudUI.ClearActiveEffects();
            gridManager.ResetBoard();
            holdSlotManager.ResetHold();
            comboSystem.ResetCombo();

            hudUI.SetScore(0, instant: true);
            hudUI.SetBestScore(saveManager.Data.highScore);
            hudUI.SetGold(saveManager.Data.gold, animate: false);

            blockSpawner.SpawnWave(_score, comboSystem.CurrentCombo);
            holdSlotManager.RefreshVisual();
        }

        private void HandlePieceDroppedOnBoard(
            BlockPieceInstance piece,
            int originCol,
            int originRow,
            DragSourceType sourceType,
            int traySlotIndex)
        {
            if (_isGameOver || piece == null || !gridManager.CanPlace(piece.Shape, originCol, originRow))
            {
                return;
            }

            // 1. Place piece on the 8x8 board
            gridManager.PlacePiece(piece, originCol, originRow, _placedCellsBuffer);

            if (sourceType == DragSourceType.TraySlot)
            {
                blockSpawner.ConsumeSlot(traySlotIndex);
            }
            else
            {
                holdSlotManager.ConsumeHeldPiece();
            }

            int placementPoints = piece.Shape.Cells.Length * 10;
            AddScore(placementPoints);

            // 2. Evaluate completed rows & columns
            gridManager.FindCompletedLines(_completedRowsBuffer, _completedColsBuffer);
            int linesCleared = _completedRowsBuffer.Count + _completedColsBuffer.Count;

            comboSystem.OnMoveResolved(linesCleared, out int newCombo, out bool showComboPopup);

            if (linesCleared > 0)
            {
                Vector3 centerWorld = ComputeCellsCenterWorld(_placedCellsBuffer);

                // 3. Resolve line clears, Bomb/Lightning chain reactions, and new special spawns
                ClearResolutionResult clearResult = specialBlockResolver.ResolveClears(
                    gridManager,
                    _completedRowsBuffer,
                    _completedColsBuffer,
                    _placedCellsBuffer,
                    piece.ColorIndex,
                    newCombo);

                int lineMultiplier = linesCleared >= 2 ? linesCleared : 1;
                int comboMultiplier = Mathf.Max(1, newCombo);
                int clearPoints = (linesCleared * 100 * lineMultiplier + clearResult.SpecialExtraCells * 25) * comboMultiplier;
                AddScore(clearPoints);

                // Award Gold from line clears, combos, and specials
                int goldEarned = linesCleared * 5
                    + (linesCleared >= 2 ? 10 : 0)
                    + (newCombo >= 2 ? newCombo * 5 : 0)
                    + clearResult.TriggeredSpecials.Count * 12;

                _goldEarnedThisRun += goldEarned;
                saveManager.AddGold(goldEarned);

                // Juicy floating popups, celebratory callouts, burst & micro screen shake
                hudUI.ShowPopupAtWorld($"+{clearPoints}", Color.white, centerWorld, fontSize: 46, yOffset: 8f);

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
                        hudUI.ShowPopupAtWorld("BOMB BOOM!", activeSkin.bombGlowColor, pos, fontSize: 52, yOffset: 30f);
                    }
                    else if (ev.Type == SpecialBlockType.Lightning)
                    {
                        hudUI.ShowPopupAtWorld("LIGHTNING ZAP!", activeSkin.lightningGlowColor, pos, fontSize: 52, yOffset: 30f);
                    }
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
                }

                float shakeStrength;
                float shakeDuration;
                if (linesCleared >= 4)
                {
                    shakeStrength = 26f;
                    shakeDuration = 0.28f;
                }
                else if (linesCleared == 3)
                {
                    shakeStrength = 21f;
                    shakeDuration = 0.24f;
                }
                else if (linesCleared == 2 || clearResult.TriggeredSpecials.Count > 0)
                {
                    shakeStrength = 16f;
                    shakeDuration = 0.21f;
                }
                else
                {
                    shakeStrength = 6f;
                    shakeDuration = 0.14f;
                }

                hudUI.TriggerBoardShake(shakeStrength, shakeDuration);
            }

            // 4. Spawn a fresh wave of 3 pieces if tray is empty
            if (blockSpawner.IsTrayEmpty)
            {
                blockSpawner.SpawnWave(_score, comboSystem.CurrentCombo);
            }
            else
            {
                blockSpawner.RefreshVisuals();
            }

            holdSlotManager.RefreshVisual();

            // 5. Evaluate Game Over
            CheckForGameOver();
        }

        private void HandleTrayPieceDroppedOnHold(int traySlotIndex)
        {
            if (_isGameOver)
            {
                return;
            }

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
            CheckForGameOver();
        }

        private void AddScore(int delta)
        {
            if (delta <= 0)
            {
                return;
            }

            _score += delta;
            hudUI.SetScore(_score, instant: false);

            if (saveManager.TryUpdateHighScore(_score))
            {
                _beatBestThisRun = true;
            }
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

            // If hold slot is empty and only 1 tray piece remains, player can stash it to draw a fresh 3-piece wave
            if (!holdSlotManager.HasPiece && blockSpawner.RemainingCount == 1)
            {
                return;
            }

            _isGameOver = true;
            dragController.SetEnabled(false);
            gameOverUI.Show(_score, saveManager.Data.highScore, _goldEarnedThisRun, _beatBestThisRun);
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

        private void HandleGoldChanged(int totalGold)
        {
            hudUI.SetGold(totalGold, animate: true);
        }

        private void HandleHighScoreChanged(int bestScore)
        {
            hudUI.SetBestScore(bestScore);
        }

        private void HandleLayoutUpdated()
        {
            gridManager.RefreshLayout();
            blockSpawner.RefreshVisuals();
            holdSlotManager.RefreshVisual();
        }
    }
}
