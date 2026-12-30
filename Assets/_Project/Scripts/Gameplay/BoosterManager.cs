using System;
using UnityEngine;
using JellyBlockBlast.Core;
using JellyBlockBlast.Data;

namespace JellyBlockBlast.Gameplay
{
    public enum BoosterTargetingMode
    {
        None = 0,
        Rotate = 1,
        Hammer = 2,
        CrossLaser = 2
    }

    /// <summary>
    /// Manages the 3 Rescue Boosters (Rotate 90°, Refresh Wave, Cross Laser '+'):
    /// Free starter uses per run, Gold pricing afterward, live '+' board preview, and first-use tips.
    /// </summary>
    public class BoosterManager : MonoBehaviour
    {
        public const int RotateStarterFree = 2;
        public const int RefreshStarterFree = 1;
        public const int HammerStarterFree = 1;

        public const int RotateGoldCost = 30;
        public const int RefreshGoldCost = 40;
        public const int HammerGoldCost = 60;

        public int FreeRotatesLeft { get; private set; }
        public int FreeRefreshesLeft { get; private set; }
        public int FreeHammersLeft { get; private set; }
        public bool HasAnyFreeBooster => FreeRotatesLeft > 0 || FreeRefreshesLeft > 0 || FreeHammersLeft > 0;
        public BoosterTargetingMode ActiveMode { get; private set; } = BoosterTargetingMode.None;

        public bool HasAnyUsableFreeBooster()
        {
            if (FreeRefreshesLeft > 0)
            {
                return true;
            }

            if (FreeHammersLeft > 0 && _grid != null && _grid.GetOccupiedCellCount() > 0)
            {
                return true;
            }

            if (FreeRotatesLeft > 0)
            {
                if (_spawner != null)
                {
                    for (int i = 0; i < BlockSpawner.TraySlotCount; i++)
                    {
                        BlockPieceInstance piece = _spawner.GetPiece(i);
                        if (piece != null && piece.Shape != null && !piece.Shape.IsRotationallySymmetric())
                        {
                            return true;
                        }
                    }
                }

                if (_holdSlot != null && _holdSlot.HeldPiece != null && _holdSlot.HeldPiece.Shape != null &&
                    !_holdSlot.HeldPiece.Shape.IsRotationallySymmetric())
                {
                    return true;
                }
            }

            return false;
        }
        public bool IsShowingFirstTimeTip { get; private set; }
        public HammerBoardTarget HammerOverlay => hammerOverlay;

        [Header("Board Targeting Overlay")]
        [SerializeField] private HammerBoardTarget hammerOverlay;

        private SaveManager _save;
        private BlockSpawner _spawner;
        private HoldSlotManager _holdSlot;
        private GridManager _grid;
        private Camera _uiCamera;

        public event Action OnBoostersChanged;
        public event Action<BoosterTargetingMode> OnTargetingModeChanged;
        public event Action<string> OnBoosterFeedback;
        public event Action<int, int> OnHammerCellSelected;
        public event Action OnPieceRotated;
        public event Action OnTrayRefreshed;

        public void SetHammerOverlay(HammerBoardTarget overlay)
        {
            hammerOverlay = overlay;
        }

        public void Initialize(SaveManager save, BlockSpawner spawner, HoldSlotManager holdSlot, GridManager grid, Camera uiCamera)
        {
            _save = save;
            _spawner = spawner;
            _holdSlot = holdSlot;
            _grid = grid;
            _uiCamera = uiCamera;

            EnsureHammerOverlayResolved();

            if (hammerOverlay != null)
            {
                hammerOverlay.EnsureSubtleRaycastSurface();

                hammerOverlay.OnBoardHovered = screenPos =>
                {
                    if (ActiveMode != BoosterTargetingMode.Hammer || _grid == null)
                    {
                        return;
                    }

                    if (_grid.TryScreenPointToCell(screenPos, _uiCamera, out int col, out int row))
                    {
                        _grid.ShowCrossLaserPreview(col, row);
                    }
                    else
                    {
                        _grid.ClearCrossLaserPreview();
                    }
                };

                hammerOverlay.OnBoardExited = () =>
                {
                    if (ActiveMode != BoosterTargetingMode.Hammer || _grid == null)
                    {
                        return;
                    }

                    _grid.ClearCrossLaserPreview();
                };

                hammerOverlay.OnBoardTapped = screenPos =>
                {
                    if (ActiveMode != BoosterTargetingMode.Hammer || _grid == null)
                    {
                        return;
                    }

                    if (_grid.TryScreenPointToCell(screenPos, _uiCamera, out int col, out int row))
                    {
                        OnHammerCellSelected?.Invoke(col, row);
                    }
                };
                hammerOverlay.gameObject.SetActive(false);
            }

            ResetRunBoosters();
        }

        private void EnsureHammerOverlayResolved()
        {
            if (hammerOverlay != null)
            {
                return;
            }

            if (_grid != null && _grid.GridAreaRect != null)
            {
                hammerOverlay = _grid.GridAreaRect.GetComponentInChildren<HammerBoardTarget>(true);
            }

            if (hammerOverlay == null)
            {
                hammerOverlay = FindAnyObjectByType<HammerBoardTarget>(FindObjectsInactive.Include);
            }
        }

        public void ResetRunBoosters()
        {
            FreeRotatesLeft = RotateStarterFree;
            FreeRefreshesLeft = RefreshStarterFree;
            FreeHammersLeft = HammerStarterFree;
            CancelTargeting();
            OnBoostersChanged?.Invoke();
        }

        public bool CanAffordRotate() => FreeRotatesLeft > 0 || (_save != null && _save.Data.gold >= RotateGoldCost);
        public bool CanAffordRefresh() => FreeRefreshesLeft > 0 || (_save != null && _save.Data.gold >= RefreshGoldCost);
        public bool CanAffordHammer() => FreeHammersLeft > 0 || (_save != null && _save.Data.gold >= HammerGoldCost);

        public void OnRotateButtonClicked()
        {
            if (ActiveMode == BoosterTargetingMode.Rotate)
            {
                CancelTargeting();
                return;
            }

            if (!CanAffordRotate())
            {
                OnBoosterFeedback?.Invoke(Loc.Format("booster.need_gold_fmt", RotateGoldCost));
                return;
            }

            IsShowingFirstTimeTip = _save != null && _save.ConsumeFirstTimeRotateTip();
            SetTargetingMode(BoosterTargetingMode.Rotate);
        }

        public void OnHammerButtonClicked()
        {
            if (ActiveMode == BoosterTargetingMode.Hammer)
            {
                CancelTargeting();
                return;
            }

            if (!CanAffordHammer())
            {
                OnBoosterFeedback?.Invoke(Loc.Format("booster.need_gold_fmt", HammerGoldCost));
                return;
            }

            IsShowingFirstTimeTip = _save != null && _save.ConsumeFirstTimeLaserTip();
            SetTargetingMode(BoosterTargetingMode.Hammer);
        }

        public bool TryExecuteRefresh(int currentScore, int currentCombo)
        {
            CancelTargeting();

            if (!CanAffordRefresh())
            {
                OnBoosterFeedback?.Invoke(Loc.Format("booster.need_gold_fmt", RefreshGoldCost));
                return false;
            }

            if (FreeRefreshesLeft > 0)
            {
                FreeRefreshesLeft--;
            }
            else if (_save == null || !_save.TrySpendGold(RefreshGoldCost))
            {
                OnBoosterFeedback?.Invoke(Loc.Format("booster.need_gold_fmt", RefreshGoldCost));
                return false;
            }

            _spawner?.SpawnWave(currentScore, currentCombo);
            OnBoostersChanged?.Invoke();
            OnTrayRefreshed?.Invoke();

            if (_save != null && _save.ConsumeFirstTimeRefreshTip())
            {
                OnBoosterFeedback?.Invoke(Loc.Get("booster.tip_refresh"));
            }

            return true;
        }

        /// <summary>
        /// Called by DragController when Rotate targeting mode intercepts a tap on a Tray Slot or Hold Slot.
        /// Rejects rotationally symmetric shapes without charging, and consumes cost BEFORE mutating the piece.
        /// </summary>
        public bool HandleSlotTapForRotate(DragSourceType sourceType, int slotIndex)
        {
            if (ActiveMode != BoosterTargetingMode.Rotate)
            {
                return false;
            }

            BlockPieceInstance targetPiece = sourceType == DragSourceType.TraySlot
                ? _spawner?.GetPiece(slotIndex)
                : _holdSlot?.HeldPiece;

            if (targetPiece == null || targetPiece.Shape == null)
            {
                return true; // Consume tap on empty slot while staying in Rotate mode
            }

            if (targetPiece.Shape.IsRotationallySymmetric())
            {
                OnBoosterFeedback?.Invoke(Loc.Get("booster.symmetric"));
                return true;
            }

            // Always verify & consume free charge or Gold BEFORE mutating the piece
            if (FreeRotatesLeft > 0)
            {
                FreeRotatesLeft--;
            }
            else if (_save == null || !_save.TrySpendGold(RotateGoldCost))
            {
                OnBoosterFeedback?.Invoke(Loc.Format("booster.need_gold_fmt", RotateGoldCost));
                CancelTargeting();
                return true;
            }

            bool rotated = sourceType == DragSourceType.TraySlot
                ? (_spawner != null && _spawner.RotatePieceInSlot(slotIndex))
                : (_holdSlot != null && _holdSlot.RotateHeldPiece());

            CancelTargeting();
            OnBoostersChanged?.Invoke();
            if (rotated)
            {
                OnPieceRotated?.Invoke();
            }
            return true;
        }

        public bool TryConsumeHammerCost()
        {
            if (FreeHammersLeft > 0)
            {
                FreeHammersLeft--;
                CancelTargeting();
                OnBoostersChanged?.Invoke();
                return true;
            }

            if (_save != null && _save.TrySpendGold(HammerGoldCost))
            {
                CancelTargeting();
                OnBoostersChanged?.Invoke();
                return true;
            }

            OnBoosterFeedback?.Invoke(Loc.Format("booster.need_gold_fmt", HammerGoldCost));
            CancelTargeting();
            return false;
        }

        public void CancelTargeting()
        {
            IsShowingFirstTimeTip = false;
            SetTargetingMode(BoosterTargetingMode.None);
        }

        private void SetTargetingMode(BoosterTargetingMode mode)
        {
            ActiveMode = mode;

            _spawner?.SetRotateHighlight(mode == BoosterTargetingMode.Rotate);
            _holdSlot?.SetRotateHighlight(mode == BoosterTargetingMode.Rotate);

            bool laserActive = mode == BoosterTargetingMode.Hammer;
            EnsureHammerOverlayResolved();
            if (hammerOverlay != null)
            {
                if (laserActive)
                {
                    hammerOverlay.EnsureSubtleRaycastSurface();
                    hammerOverlay.transform.SetAsLastSibling();
                }
                hammerOverlay.gameObject.SetActive(laserActive);
            }

            if (laserActive && _grid != null)
            {
                _grid.TryFindBestCrossLaserCell(out int bestCol, out int bestRow);
                _grid.ShowCrossLaserPreview(bestCol, bestRow);
            }
            else
            {
                _grid?.ClearCrossLaserPreview();
            }

            OnTargetingModeChanged?.Invoke(mode);
            OnBoostersChanged?.Invoke();
        }
    }
}
