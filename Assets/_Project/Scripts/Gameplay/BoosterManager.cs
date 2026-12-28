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
        Hammer = 2
    }

    /// <summary>
    /// Manages the 3 Rescue Boosters (Rotate, Refresh, Hammer 3x3):
    /// Free starter uses per run, Gold pricing afterward, and clean targeting/cancel states.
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
        public BoosterTargetingMode ActiveMode { get; private set; } = BoosterTargetingMode.None;

        private SaveManager _save;
        private BlockSpawner _spawner;
        private HoldSlotManager _holdSlot;
        private HammerBoardTarget _hammerOverlay;

        public event Action OnBoostersChanged;
        public event Action<BoosterTargetingMode> OnTargetingModeChanged;
        public event Action<string> OnBoosterFeedback;
        public event Action<int, int> OnHammerCellSelected;
        public event Action OnPieceRotated;
        public event Action OnTrayRefreshed;

        public void SetHammerOverlay(HammerBoardTarget overlay)
        {
            _hammerOverlay = overlay;
        }

        public void Initialize(SaveManager save, BlockSpawner spawner, HoldSlotManager holdSlot, GridManager grid, Camera uiCamera)
        {
            _save = save;
            _spawner = spawner;
            _holdSlot = holdSlot;

            if (_hammerOverlay != null)
            {
                _hammerOverlay.OnBoardTapped = screenPos =>
                {
                    if (ActiveMode != BoosterTargetingMode.Hammer || grid == null)
                    {
                        return;
                    }

                    if (grid.TryScreenPointToCell(screenPos, uiCamera, out int col, out int row))
                    {
                        OnHammerCellSelected?.Invoke(col, row);
                    }
                };
                _hammerOverlay.gameObject.SetActive(false);
            }

            ResetRunBoosters();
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
                OnBoosterFeedback?.Invoke($"NEED {RotateGoldCost} GOLD!");
                return;
            }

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
                OnBoosterFeedback?.Invoke($"NEED {HammerGoldCost} GOLD!");
                return;
            }

            SetTargetingMode(BoosterTargetingMode.Hammer);
        }

        public bool TryExecuteRefresh(int currentScore, int currentCombo)
        {
            CancelTargeting();

            if (!CanAffordRefresh())
            {
                OnBoosterFeedback?.Invoke($"NEED {RefreshGoldCost} GOLD!");
                return false;
            }

            if (FreeRefreshesLeft > 0)
            {
                FreeRefreshesLeft--;
            }
            else if (_save == null || !_save.TrySpendGold(RefreshGoldCost))
            {
                OnBoosterFeedback?.Invoke($"NEED {RefreshGoldCost} GOLD!");
                return false;
            }

            _spawner?.SpawnWave(currentScore, currentCombo);
            OnBoostersChanged?.Invoke();
            OnTrayRefreshed?.Invoke();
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
                OnBoosterFeedback?.Invoke("ALREADY SYMMETRIC!");
                return true;
            }

            // Always verify & consume free charge or Gold BEFORE mutating the piece
            if (FreeRotatesLeft > 0)
            {
                FreeRotatesLeft--;
            }
            else if (_save == null || !_save.TrySpendGold(RotateGoldCost))
            {
                OnBoosterFeedback?.Invoke($"NEED {RotateGoldCost} GOLD!");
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

            OnBoosterFeedback?.Invoke($"NEED {HammerGoldCost} GOLD!");
            CancelTargeting();
            return false;
        }

        public void CancelTargeting()
        {
            SetTargetingMode(BoosterTargetingMode.None);
        }

        private void SetTargetingMode(BoosterTargetingMode mode)
        {
            ActiveMode = mode;

            _spawner?.SetRotateHighlight(mode == BoosterTargetingMode.Rotate);
            _holdSlot?.SetHighlighted(mode == BoosterTargetingMode.Rotate && _holdSlot.HasPiece);

            if (_hammerOverlay != null)
            {
                _hammerOverlay.gameObject.SetActive(mode == BoosterTargetingMode.Hammer);
            }

            OnTargetingModeChanged?.Invoke(mode);
            OnBoostersChanged?.Invoke();
        }
    }
}
