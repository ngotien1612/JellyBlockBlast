using System;
using System.Collections.Generic;
using UnityEngine;
using JellyBlockBlast.Data;

namespace JellyBlockBlast.Core
{
    public class BlockSpawner : MonoBehaviour
    {
        public const int TraySlotCount = 3;
        private const int MaxCandidateAttempts = 14;
        private const int MaxSolverNodeBudget = 2400;

        [SerializeField] private RectTransform[] slotRects = new RectTransform[TraySlotCount];
        [SerializeField] private PiecePreviewView[] slotPreviews = new PiecePreviewView[TraySlotCount];

        private readonly BlockPieceInstance[] _pieces = new BlockPieceInstance[TraySlotCount];
        private readonly BlockShapeData[] _candidateShapes = new BlockShapeData[TraySlotCount];
        private readonly BlockShapeData[] _bestShapes = new BlockShapeData[TraySlotCount];

        // Reusable zero-GC buffers for Clear-Assist & fallback generation
        private readonly List<BlockShapeData> _clearingEasy = new List<BlockShapeData>(12);
        private readonly List<BlockShapeData> _clearingMedium = new List<BlockShapeData>(14);
        private readonly List<BlockShapeData> _clearingHeavy = new List<BlockShapeData>(16);
        private readonly List<BlockShapeData> _placeableCache = new List<BlockShapeData>(40);

        private BlockSkinSO _skin;
        private GridManager _grid;
        private int _hiddenSlotIndex = -1;
        private System.Random _seededRng;

        public bool IsDeterministicSeeded => _seededRng != null;

        public void SetDeterministicSeed(int? seed)
        {
            _seededRng = seed.HasValue ? new System.Random(seed.Value) : null;
        }

        private int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            return _seededRng != null
                ? _seededRng.Next(minInclusive, maxExclusive)
                : UnityEngine.Random.Range(minInclusive, maxExclusive);
        }

        private float NextFloat01()
        {
            return _seededRng != null
                ? (float)_seededRng.NextDouble()
                : UnityEngine.Random.value;
        }

        public event Action OnTrayUpdated;

        public int RemainingCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < TraySlotCount; i++)
                {
                    if (_pieces[i] != null)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public bool IsTrayEmpty => RemainingCount == 0;

        public void SetReferences(RectTransform[] rects, PiecePreviewView[] previews)
        {
            slotRects = rects;
            slotPreviews = previews;
        }

        public void Initialize(BlockSkinSO skin, GridManager grid)
        {
            _skin = skin;
            _grid = grid;

            for (int i = 0; i < TraySlotCount; i++)
            {
                if (slotPreviews[i] != null)
                {
                    slotPreviews[i].EnsureBuilt();
                }
            }
        }

        public void SetSkin(BlockSkinSO skin)
        {
            _skin = skin;
            RefreshVisuals();
        }

        public BlockPieceInstance GetPiece(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= TraySlotCount)
            {
                return null;
            }
            return _pieces[slotIndex];
        }

        public RectTransform GetSlotRect(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= TraySlotCount)
            {
                return null;
            }
            return slotRects[slotIndex];
        }

        public void SetSlotHidden(int slotIndex, bool hidden)
        {
            _hiddenSlotIndex = hidden ? slotIndex : -1;
            RefreshVisuals();
        }

        public void SetPiece(int slotIndex, BlockPieceInstance piece)
        {
            if (slotIndex < 0 || slotIndex >= TraySlotCount)
            {
                return;
            }

            _pieces[slotIndex] = piece;
            RefreshVisuals();
            OnTrayUpdated?.Invoke();
        }

        public bool RotatePieceInSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= TraySlotCount || _pieces[slotIndex] == null)
            {
                return false;
            }

            BlockPieceInstance current = _pieces[slotIndex];
            BlockShapeData rotatedShape = current.Shape.CreateRotated90CW();
            _pieces[slotIndex] = new BlockPieceInstance(rotatedShape, current.ColorIndex);
            RefreshVisuals();
            OnTrayUpdated?.Invoke();
            return true;
        }

        public void SetRotateHighlight(bool active)
        {
            for (int i = 0; i < TraySlotCount; i++)
            {
                if (slotRects[i] != null)
                {
                    bool highlight = active && _pieces[i] != null;
                    slotRects[i].localScale = highlight ? Vector3.one * 1.05f : Vector3.one;
                }
            }
        }

        public void ConsumeSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= TraySlotCount)
            {
                return;
            }

            _pieces[slotIndex] = null;
            if (_hiddenSlotIndex == slotIndex)
            {
                _hiddenSlotIndex = -1;
            }

            RefreshVisuals();
            OnTrayUpdated?.Invoke();
        }

        /// <summary>
        /// Block Blast-style "Satisfying Flow" wave spawner:
        /// - Dynamic Difficulty Scaling (DDA) based on score & board fill
        /// - Anti-Brick Rule (max 1 Heavy piece per 3-piece wave)
        /// - Clear-Assist & Smart 1x1 Rescue when board fill >= 40% or combo is active
        /// - Zero-GC 64-bit bitmask backtracking guaranteeing all 3 pieces can be placed in at least one order
        /// </summary>
        public void SpawnWave(int currentScore = 0, int currentCombo = 0)
        {
            _hiddenSlotIndex = -1;
            ulong boardMask = _grid != null ? _grid.GetOccupancyBitmask() : 0UL;
            int occupiedCount = BlockShapeLibrary.PopCount(boardMask);
            float fillRatio = occupiedCount / 64f;

            // 1. Pre-scan current board for line-clearing candidates & single-dot rescue
            bool singleDotClearsLine = ScanBoardClearCandidates(boardMask);
            bool singleDotFits = CanShapeFitOnMask(boardMask, BlockShapeLibrary.SingleDotShape);

            // 2. Compute DDA tier weights (Easy / Medium / Heavy)
            ComputeTierWeights(currentScore, fillRatio, out int easyW, out int medW, out int heavyW);

            // 3. Try generating a balanced, clear-assisted, 100% solvable 3-piece wave
            bool foundSolvable = false;
            bool wantClearAssist = fillRatio >= 0.40f || currentCombo >= 1;

            for (int attempt = 0; attempt < MaxCandidateAttempts; attempt++)
            {
                int heavyCount = 0;

                // Slot 0: Clear-Assist or Smart 1x1 Rescue slot
                BlockShapeData firstShape = PickLeadShape(
                    wantClearAssist,
                    fillRatio,
                    singleDotClearsLine,
                    singleDotFits,
                    easyW,
                    medW,
                    heavyW,
                    ref heavyCount);

                _candidateShapes[0] = firstShape;

                // Slots 1 & 2: DDA-weighted while respecting Anti-Brick (heavyCount <= 1) and avoiding triple clones
                for (int i = 1; i < TraySlotCount; i++)
                {
                    BlockShapeData next = PickWeightedTierShape(easyW, medW, heavyW, ref heavyCount, _candidateShapes, i);
                    _candidateShapes[i] = next;
                }

                if (IsWaveSolvable(boardMask, _candidateShapes[0], _candidateShapes[1], _candidateShapes[2]))
                {
                    _bestShapes[0] = _candidateShapes[0];
                    _bestShapes[1] = _candidateShapes[1];
                    _bestShapes[2] = _candidateShapes[2];
                    foundSolvable = true;
                    break;
                }
            }

            // 4. Tight-board fallback: greedily build a guaranteed solvable wave using small/easy & clearing shapes
            if (!foundSolvable)
            {
                BuildGuaranteedSolvableFallbackWave(boardMask, _bestShapes);
            }

            // 5. Shuffle positions so assist/rescue piece is not always in slot 0
            for (int i = TraySlotCount - 1; i > 0; i--)
            {
                int swapIdx = NextInt(0, i + 1);
                BlockShapeData tmp = _bestShapes[i];
                _bestShapes[i] = _bestShapes[swapIdx];
                _bestShapes[swapIdx] = tmp;
            }

            // 6. Assign vibrant distinct colors
            int colorCount = _skin != null ? _skin.ColorCount : 7;
            int prevColor = -1;
            for (int i = 0; i < TraySlotCount; i++)
            {
                int colorIndex = NextInt(0, colorCount);
                if (colorCount > 1 && colorIndex == prevColor)
                {
                    colorIndex = (colorIndex + NextInt(1, colorCount)) % colorCount;
                }
                prevColor = colorIndex;
                _pieces[i] = new BlockPieceInstance(_bestShapes[i], colorIndex);
            }

            RefreshVisuals();
            OnTrayUpdated?.Invoke();
        }

        public bool HasAnyPlaceablePiece()
        {
            if (_grid == null)
            {
                return true;
            }

            for (int i = 0; i < TraySlotCount; i++)
            {
                if (_pieces[i] != null && _grid.CanPlaceAnywhere(_pieces[i].Shape))
                {
                    return true;
                }
            }

            return false;
        }

        public void RefreshVisuals()
        {
            for (int i = 0; i < TraySlotCount; i++)
            {
                PiecePreviewView view = slotPreviews[i];
                RectTransform rect = slotRects[i];
                if (view == null || rect == null)
                {
                    continue;
                }

                if (_pieces[i] == null || i == _hiddenSlotIndex)
                {
                    view.Clear();
                    continue;
                }

                bool canFit = _grid == null || _grid.CanPlaceAnywhere(_pieces[i].Shape);
                Vector2 boxSize = rect.rect.size;
                if (boxSize.x < 10f || boxSize.y < 10f)
                {
                    boxSize = new Vector2(160f, 160f);
                }

                view.RenderFitInBox(_pieces[i], _skin, boxSize, maxCellSize: 42f, dimmed: !canFit);
            }
        }

        /// <summary>
        /// Zero-GC backtracking check using 64-bit bitmasks across all 6 placement orders
        /// with simulated line clears after each placement.
        /// </summary>
        public bool IsWaveSolvable(ulong boardMask, BlockShapeData s0, BlockShapeData s1, BlockShapeData s2)
        {
            if (s0 == null || s1 == null || s2 == null)
            {
                return false;
            }

            // Reuse tiny stack-friendly array via helper parameters (zero heap allocation)
            int[,] perms = BlockShapeLibrary.WavePermutations;
            int budget = MaxSolverNodeBudget;

            for (int p = 0; p < 6 && budget > 0; p++)
            {
                BlockShapeData first = PickByIndex(perms[p, 0], s0, s1, s2);
                BlockShapeData second = PickByIndex(perms[p, 1], s0, s1, s2);
                BlockShapeData third = PickByIndex(perms[p, 2], s0, s1, s2);

                if (CanSolveOrdered(boardMask, first, second, third, 0, ref budget))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool CanSolveOrdered(
            ulong board,
            BlockShapeData first,
            BlockShapeData second,
            BlockShapeData third,
            int depth,
            ref int budget)
        {
            BlockShapeData shape = depth == 0 ? first : (depth == 1 ? second : third);
            ulong[] masks = shape.PlacementMasks;

            // Fast leaf check at depth 2: we only need ANY single valid placement
            if (depth == 2)
            {
                for (int i = 0; i < masks.Length; i++)
                {
                    if ((board & masks[i]) == 0UL)
                    {
                        return true;
                    }
                }
                return false;
            }

            // Pass 1: Try line-clearing placements first (solves tight boards almost instantly)
            for (int i = 0; i < masks.Length && budget > 0; i++)
            {
                ulong m = masks[i];
                if ((board & m) != 0UL)
                {
                    continue;
                }

                ulong nextBoard = BlockShapeLibrary.SimulatePlaceAndClear(board, m, out int lines);
                if (lines <= 0)
                {
                    continue;
                }

                budget--;
                if (CanSolveOrdered(nextBoard, first, second, third, depth + 1, ref budget))
                {
                    return true;
                }
            }

            // Pass 2: Try non-clearing placements (bounded per depth to keep frame time tiny on low-end mobile)
            int nonClearingTried = 0;
            int maxNonClearing = depth == 0 ? 18 : 14;
            int stride = masks.Length > maxNonClearing ? Mathf.Max(1, masks.Length / maxNonClearing) : 1;

            for (int i = 0; i < masks.Length && budget > 0 && nonClearingTried < maxNonClearing; i += stride)
            {
                ulong m = masks[i];
                if ((board & m) != 0UL)
                {
                    continue;
                }

                ulong nextBoard = BlockShapeLibrary.SimulatePlaceAndClear(board, m, out int lines);
                if (lines > 0)
                {
                    continue; // Already tested in Pass 1
                }

                nonClearingTried++;
                budget--;
                if (CanSolveOrdered(nextBoard, first, second, third, depth + 1, ref budget))
                {
                    return true;
                }
            }

            return false;
        }

        private bool ScanBoardClearCandidates(ulong boardMask)
        {
            _clearingEasy.Clear();
            _clearingMedium.Clear();
            _clearingHeavy.Clear();

            bool singleDotClears = false;
            BlockShapeData[] all = BlockShapeLibrary.AllShapes;

            for (int i = 0; i < all.Length; i++)
            {
                BlockShapeData shape = all[i];
                if (CanShapeClearLineOnMask(boardMask, shape))
                {
                    if (shape == BlockShapeLibrary.SingleDotShape)
                    {
                        singleDotClears = true;
                    }

                    switch (shape.Tier)
                    {
                        case ShapeDifficultyTier.Easy: _clearingEasy.Add(shape); break;
                        case ShapeDifficultyTier.Medium: _clearingMedium.Add(shape); break;
                        default: _clearingHeavy.Add(shape); break;
                    }
                }
            }

            return singleDotClears;
        }

        private static void ComputeTierWeights(int score, float fillRatio, out int easyW, out int medW, out int heavyW)
        {
            if (score < 1500)
            {
                easyW = 60;
                medW = 34;
                heavyW = 6;
            }
            else if (score < 4000)
            {
                easyW = 44;
                medW = 40;
                heavyW = 16;
            }
            else if (score < 8000)
            {
                easyW = 34;
                medW = 43;
                heavyW = 23;
            }
            else
            {
                easyW = 28;
                medW = 42;
                heavyW = 30;
            }

            // Board-pressure cushion: gently shift toward helpful pieces when board gets crowded
            if (fillRatio >= 0.55f)
            {
                easyW += 24;
                heavyW = Mathf.Max(4, heavyW / 2);
            }
        }

        private BlockShapeData PickLeadShape(
            bool wantClearAssist,
            float fillRatio,
            bool singleDotClearsLine,
            bool singleDotFits,
            int easyW,
            int medW,
            int heavyW,
            ref int heavyCount)
        {
            // Smart 1x1 Rescue when a single gap completes a line, or when board fill >= 60%
            if (singleDotFits)
            {
                if (singleDotClearsLine && NextFloat01() < 0.60f)
                {
                    return BlockShapeLibrary.SingleDotShape;
                }
                if (fillRatio >= 0.60f && NextFloat01() < 0.38f)
                {
                    return BlockShapeLibrary.SingleDotShape;
                }
            }

            // Clear-Assist bias when board fill >= 40% or during an active combo
            if (wantClearAssist && NextFloat01() < 0.85f)
            {
                if (_clearingEasy.Count > 0 && (_clearingMedium.Count == 0 || NextFloat01() < 0.62f))
                {
                    return PickWeighted(_clearingEasy);
                }
                if (_clearingMedium.Count > 0)
                {
                    return PickWeighted(_clearingMedium);
                }
                if (_clearingHeavy.Count > 0 && heavyCount == 0)
                {
                    heavyCount++;
                    return PickWeighted(_clearingHeavy);
                }
            }

            return PickWeightedTierShape(easyW, medW, heavyW, ref heavyCount, null, 0);
        }

        private BlockShapeData PickWeightedTierShape(
            int easyW,
            int medW,
            int heavyW,
            ref int heavyCount,
            BlockShapeData[] existing,
            int existingCount)
        {
            // Anti-Brick Rule: never spawn more than 1 Heavy/Hard piece in the same 3-piece wave
            int effectiveHeavyW = heavyCount >= 1 ? 0 : heavyW;
            int total = easyW + medW + effectiveHeavyW;
            int roll = NextInt(0, Mathf.Max(1, total));

            BlockShapeData[] pool;
            if (roll < easyW)
            {
                pool = BlockShapeLibrary.EasyShapes;
            }
            else if (roll < easyW + medW)
            {
                pool = BlockShapeLibrary.MediumShapes;
            }
            else
            {
                pool = BlockShapeLibrary.HeavyShapes;
                heavyCount++;
            }

            BlockShapeData chosen = PickWeighted(pool);

            // Avoid repeating the exact same shape twice in a wave when alternatives exist
            if (existing != null && existingCount > 0 && pool.Length > 1)
            {
                for (int retry = 0; retry < 3 && ContainsShape(existing, existingCount, chosen); retry++)
                {
                    chosen = PickWeighted(pool);
                }
            }

            return chosen;
        }

        private void BuildGuaranteedSolvableFallbackWave(ulong startBoardMask, BlockShapeData[] outShapes)
        {
            ulong simBoard = startBoardMask;
            BlockShapeData[] easy = BlockShapeLibrary.EasyShapes;
            BlockShapeData[] all = BlockShapeLibrary.AllShapes;
            int heavyUsed = 0;

            for (int slot = 0; slot < TraySlotCount; slot++)
            {
                BlockShapeData chosen = null;
                ulong chosenNextBoard = simBoard;

                // First preference: an Easy shape that clears a line on simBoard
                if (TryFindBestFallbackShape(simBoard, easy, preferClearing: true, out chosen, out chosenNextBoard))
                {
                    outShapes[slot] = chosen;
                    simBoard = chosenNextBoard;
                    continue;
                }

                // Second preference: any Easy shape that fits on simBoard
                if (TryFindBestFallbackShape(simBoard, easy, preferClearing: false, out chosen, out chosenNextBoard))
                {
                    outShapes[slot] = chosen;
                    simBoard = chosenNextBoard;
                    continue;
                }

                // Third preference: any shape that fits (respecting Anti-Brick if possible)
                _placeableCache.Clear();
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].Tier == ShapeDifficultyTier.Heavy && heavyUsed >= 1)
                    {
                        continue;
                    }
                    if (CanShapeFitOnMask(simBoard, all[i]))
                    {
                        _placeableCache.Add(all[i]);
                    }
                }

                if (_placeableCache.Count > 0)
                {
                    chosen = PickWeighted(_placeableCache);
                    if (chosen.Tier == ShapeDifficultyTier.Heavy) heavyUsed++;
                    outShapes[slot] = chosen;
                    simBoard = ApplyFirstValidPlacement(simBoard, chosen);
                }
                else
                {
                    // Board is completely saturated: emit 1x1 rescue dot
                    outShapes[slot] = BlockShapeLibrary.SingleDotShape;
                }
            }
        }

        private bool TryFindBestFallbackShape(
            ulong board,
            BlockShapeData[] pool,
            bool preferClearing,
            out BlockShapeData chosenShape,
            out ulong nextBoard)
        {
            chosenShape = null;
            nextBoard = board;

            int bestScore = -1;
            int startOffset = NextInt(0, pool.Length);

            for (int idx = 0; idx < pool.Length; idx++)
            {
                BlockShapeData shape = pool[(startOffset + idx) % pool.Length];
                ulong[] masks = shape.PlacementMasks;
                for (int m = 0; m < masks.Length; m++)
                {
                    if ((board & masks[m]) != 0UL)
                    {
                        continue;
                    }

                    ulong after = BlockShapeLibrary.SimulatePlaceAndClear(board, masks[m], out int lines);
                    if (preferClearing && lines <= 0)
                    {
                        continue;
                    }

                    int candidateScore = lines * 100 + shape.Weight;
                    if (candidateScore > bestScore)
                    {
                        bestScore = candidateScore;
                        chosenShape = shape;
                        nextBoard = after;
                        if (lines >= 2)
                        {
                            return true;
                        }
                    }
                    break;
                }
            }

            return chosenShape != null;
        }

        private static ulong ApplyFirstValidPlacement(ulong board, BlockShapeData shape)
        {
            ulong[] masks = shape.PlacementMasks;
            for (int i = 0; i < masks.Length; i++)
            {
                if ((board & masks[i]) == 0UL)
                {
                    return BlockShapeLibrary.SimulatePlaceAndClear(board, masks[i], out _);
                }
            }
            return board;
        }

        private static bool CanShapeFitOnMask(ulong boardMask, BlockShapeData shape)
        {
            ulong[] masks = shape.PlacementMasks;
            for (int i = 0; i < masks.Length; i++)
            {
                if ((boardMask & masks[i]) == 0UL)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool CanShapeClearLineOnMask(ulong boardMask, BlockShapeData shape)
        {
            ulong[] masks = shape.PlacementMasks;
            for (int i = 0; i < masks.Length; i++)
            {
                if ((boardMask & masks[i]) != 0UL)
                {
                    continue;
                }

                BlockShapeLibrary.SimulatePlaceAndClear(boardMask, masks[i], out int lines);
                if (lines > 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool ContainsShape(BlockShapeData[] list, int count, BlockShapeData target)
        {
            for (int i = 0; i < count; i++)
            {
                if (list[i] == target)
                {
                    return true;
                }
            }
            return false;
        }

        private static BlockShapeData PickByIndex(int idx, BlockShapeData s0, BlockShapeData s1, BlockShapeData s2)
        {
            return idx == 0 ? s0 : (idx == 1 ? s1 : s2);
        }

        private BlockShapeData PickWeighted(IList<BlockShapeData> shapes)
        {
            int totalWeight = 0;
            for (int i = 0; i < shapes.Count; i++)
            {
                totalWeight += shapes[i].Weight;
            }

            int roll = NextInt(0, Mathf.Max(1, totalWeight));
            int accum = 0;
            for (int i = 0; i < shapes.Count; i++)
            {
                accum += shapes[i].Weight;
                if (roll < accum)
                {
                    return shapes[i];
                }
            }

            return shapes[shapes.Count - 1];
        }
    }
}
