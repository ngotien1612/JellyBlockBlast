using System;
using UnityEngine;

namespace JellyBlockBlast.Core
{
    public class ComboSystem : MonoBehaviour
    {
        public const int ComboGraceMoves = 3;

        public int CurrentCombo { get; private set; }
        public int MovesSinceLastClear { get; private set; }
        public int GraceMovesRemaining => CurrentCombo > 0 ? Mathf.Max(0, ComboGraceMoves - MovesSinceLastClear) : 0;

        public event Action<int, int> OnComboChanged;

        public void ResetCombo()
        {
            CurrentCombo = 0;
            MovesSinceLastClear = 0;
            OnComboChanged?.Invoke(CurrentCombo, GraceMovesRemaining);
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
    }
}
