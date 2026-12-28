using System;
using UnityEngine;

namespace JellyBlockBlast.Core
{
    public class ComboSystem : MonoBehaviour
    {
        public const int ComboGraceMoves = 3;
        public const int FeverDurationMoves = 3;
        public const int FeverRewardMultiplier = 3;

        public int CurrentCombo { get; private set; }
        public int MovesSinceLastClear { get; private set; }
        public int GraceMovesRemaining => CurrentCombo > 0 ? Mathf.Max(0, ComboGraceMoves - MovesSinceLastClear) : 0;

        // Phase 4A: Fever Mode (Sugar Rush)
        public float FeverMeter { get; private set; } // 0..100
        public bool IsFeverActive { get; private set; }
        public int FeverMovesRemaining { get; private set; }
        public int ActiveRewardMultiplier => IsFeverActive ? FeverRewardMultiplier : 1;

        public event Action<int, int> OnComboChanged;
        public event Action<float, bool, int> OnFeverChanged;

        public void ResetCombo()
        {
            CurrentCombo = 0;
            MovesSinceLastClear = 0;
            FeverMeter = 0f;
            IsFeverActive = false;
            FeverMovesRemaining = 0;
            OnComboChanged?.Invoke(CurrentCombo, GraceMovesRemaining);
            OnFeverChanged?.Invoke(0f, false, 0);
        }

        /// <summary>
        /// Evaluates combo state after each placement.
        /// Consecutive clears within 3 moves increment the combo multiplier.
        /// </summary>
        public void OnMoveResolved(int linesCleared, out int newCombo, out bool showComboPopup)
        {
            if (linesCleared > 0)
            {
                if (CurrentCombo == 0 || MovesSinceLastClear < ComboGraceMoves)
                {
                    CurrentCombo++;
                }
                else
                {
                    CurrentCombo = 1;
                }

                MovesSinceLastClear = 0;
                newCombo = CurrentCombo;
                showComboPopup = CurrentCombo >= 2;
            }
            else
            {
                if (CurrentCombo > 0)
                {
                    MovesSinceLastClear++;
                    if (MovesSinceLastClear >= ComboGraceMoves)
                    {
                        CurrentCombo = 0;
                        MovesSinceLastClear = 0;
                    }
                }

                newCombo = CurrentCombo;
                showComboPopup = false;
            }

            OnComboChanged?.Invoke(CurrentCombo, GraceMovesRemaining);
        }

        /// <summary>
        /// Advances Fever Mode after a placement finishes:
        /// - If Fever was already active on this move, decrements remaining Fever moves (3 -> 2 -> 1 -> 0).
        /// - Otherwise charges Fever Meter (+20% per line clear +10% per combo level +10% per Jelly Burst)
        ///   and activates Fever Mode (3x rewards for the next 3 moves) upon reaching 100%.
        /// </summary>
        public void AdvanceFeverAfterMove(
            bool wasFeverActiveBeforeMove,
            int linesCleared,
            int comboLevel,
            bool jellyBurstTriggered,
            out bool feverJustActivated,
            out bool feverJustEnded)
        {
            feverJustActivated = false;
            feverJustEnded = false;

            if (wasFeverActiveBeforeMove)
            {
                FeverMovesRemaining--;
                if (FeverMovesRemaining <= 0)
                {
                    IsFeverActive = false;
                    FeverMovesRemaining = 0;
                    FeverMeter = 0f;
                    feverJustEnded = true;
                }
                OnFeverChanged?.Invoke(FeverMeter / 100f, IsFeverActive, FeverMovesRemaining);
                return;
            }

            if (linesCleared > 0)
            {
                float gain = linesCleared * 20f;
                if (comboLevel >= 2) gain += comboLevel * 10f;
                if (jellyBurstTriggered) gain += 10f;

                FeverMeter = Mathf.Min(100f, FeverMeter + gain);
                if (FeverMeter >= 100f)
                {
                    FeverMeter = 100f;
                    IsFeverActive = true;
                    FeverMovesRemaining = FeverDurationMoves;
                    feverJustActivated = true;
                }

                OnFeverChanged?.Invoke(FeverMeter / 100f, IsFeverActive, FeverMovesRemaining);
            }
        }
    }
}
