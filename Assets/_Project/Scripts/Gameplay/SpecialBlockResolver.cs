using System.Collections.Generic;
using UnityEngine;
using JellyBlockBlast.Core;

namespace JellyBlockBlast.Gameplay
{
    public struct SpecialEventInfo
    {
        public SpecialBlockType Type;
        public Vector2Int Cell;
        public int ColorIndex;
    }

    public sealed class ClearResolutionResult
    {
        public int LinesCleared;
        public int TotalCellsCleared;
        public int SpecialExtraCells;
        public readonly List<SpecialEventInfo> TriggeredSpecials = new List<SpecialEventInfo>(8);
        public readonly List<SpecialEventInfo> SpawnedSpecials = new List<SpecialEventInfo>(4);

        public void Reset()
        {
            LinesCleared = 0;
            TotalCellsCleared = 0;
            SpecialExtraCells = 0;
            TriggeredSpecials.Clear();
            SpawnedSpecials.Clear();
        }
    }

    /// <summary>
    /// Resolves completed rows/columns, Bomb (3x3) and Lightning (same-color) chain reactions,
    /// and spawns new special blocks onto anchor cells earned from multi-line clears or high combos.
    /// </summary>
    public class SpecialBlockResolver : MonoBehaviour
    {
        private readonly HashSet<Vector2Int> _lineCells = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> _cellsToClear = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> _triggeredCoords = new HashSet<Vector2Int>();
        private readonly Queue<Vector2Int> _specialQueue = new Queue<Vector2Int>(16);
        private readonly List<Vector2Int> _anchorCandidates = new List<Vector2Int>(16);
        private readonly ClearResolutionResult _result = new ClearResolutionResult();

        public ClearResolutionResult ResolveClears(
            GridManager grid,
            List<int> completedRows,
            List<int> completedCols,
            List<Vector2Int> placedCells,
            int placedColorIndex,
            int currentCombo)
        {
            _result.Reset();
            _lineCells.Clear();
            _cellsToClear.Clear();
            _triggeredCoords.Clear();
            _specialQueue.Clear();
            _anchorCandidates.Clear();

            int totalLines = completedRows.Count + completedCols.Count;
            _result.LinesCleared = totalLines;
            if (totalLines == 0 || grid == null)
            {
                return _result;
            }

            // 1. Collect all cells from completed rows & columns
            for (int i = 0; i < completedRows.Count; i++)
            {
                int r = completedRows[i];
                for (int c = 0; c < GridManager.GridSize; c++)
                {
                    if (grid.IsOccupied(c, r))
                    {
                        Vector2Int pos = new Vector2Int(c, r);
                        _lineCells.Add(pos);
                        _cellsToClear.Add(pos);
                    }
                }
            }

            for (int i = 0; i < completedCols.Count; i++)
            {
                int c = completedCols[i];
                for (int r = 0; r < GridManager.GridSize; r++)
                {
                    if (grid.IsOccupied(c, r))
                    {
                        Vector2Int pos = new Vector2Int(c, r);
                        _lineCells.Add(pos);
                        _cellsToClear.Add(pos);
                    }
                }
            }

            // 2. Seed chain-reaction queue with any special blocks inside the cleared lines
            foreach (Vector2Int pos in _lineCells)
            {
                CellState state = grid.GetCell(pos.x, pos.y);
                if (state.SpecialType != SpecialBlockType.None && _triggeredCoords.Add(pos))
                {
                    _specialQueue.Enqueue(pos);
                }
            }

            // 3. Process Bomb & Lightning chain reactions cleanly without cycles
            while (_specialQueue.Count > 0)
            {
                Vector2Int specialPos = _specialQueue.Dequeue();
                CellState specialCell = grid.GetCell(specialPos.x, specialPos.y);

                _result.TriggeredSpecials.Add(new SpecialEventInfo
                {
                    Type = specialCell.SpecialType,
                    Cell = specialPos,
                    ColorIndex = specialCell.ColorIndex
                });

                if (specialCell.SpecialType == SpecialBlockType.Bomb)
                {
                    // Explode 3x3 area around Bomb
                    for (int dr = -1; dr <= 1; dr++)
                    {
                        for (int dc = -1; dc <= 1; dc++)
                        {
                            int nx = specialPos.x + dc;
                            int ny = specialPos.y + dr;
                            TryAddTargetCell(grid, nx, ny);
                        }
                    }
                }
                else if (specialCell.SpecialType == SpecialBlockType.Lightning)
                {
                    // Destroy every occupied block sharing the Lightning block's color
                    int targetColor = specialCell.ColorIndex;
                    for (int r = 0; r < GridManager.GridSize; r++)
                    {
                        for (int c = 0; c < GridManager.GridSize; c++)
                        {
                            if (grid.IsOccupied(c, r) && grid.GetCell(c, r).ColorIndex == targetColor)
                            {
                                TryAddTargetCell(grid, c, r);
                            }
                        }
                    }
                }
            }

            _result.TotalCellsCleared = _cellsToClear.Count;
            _result.SpecialExtraCells = Mathf.Max(0, _cellsToClear.Count - _lineCells.Count);

            // 4. Pick anchor cell(s) before clearing (prefer cells from the just-placed piece that were cleared)
            for (int i = 0; i < placedCells.Count; i++)
            {
                if (_cellsToClear.Contains(placedCells[i]))
                {
                    _anchorCandidates.Add(placedCells[i]);
                }
            }
            if (_anchorCandidates.Count == 0)
            {
                foreach (Vector2Int pos in _lineCells)
                {
                    _anchorCandidates.Add(pos);
                    if (_anchorCandidates.Count >= 4)
                    {
                        break;
                    }
                }
            }

            // 5. Clear all targeted cells (extra burst particles on multi-line clears)
            int extraBurst = totalLines >= 2 ? Mathf.Min(6, totalLines * 2) : 0;
            grid.ClearCells(_cellsToClear, extraBurst);

            // 6. Spawn earned special blocks directly onto the cleared anchor cells
            bool spawnBomb = totalLines >= 2;
            bool spawnLightning = currentCombo >= 4;

            int anchorIdx = 0;
            if (spawnLightning && anchorIdx < _anchorCandidates.Count)
            {
                Vector2Int anchor = _anchorCandidates[anchorIdx++];
                grid.SpawnSpecialBlock(anchor.x, anchor.y, placedColorIndex, SpecialBlockType.Lightning);
                _result.SpawnedSpecials.Add(new SpecialEventInfo
                {
                    Type = SpecialBlockType.Lightning,
                    Cell = anchor,
                    ColorIndex = placedColorIndex
                });
            }

            if (spawnBomb)
            {
                Vector2Int anchor;
                if (anchorIdx < _anchorCandidates.Count)
                {
                    anchor = _anchorCandidates[anchorIdx++];
                }
                else
                {
                    // Find another cleared cell distinct from already used anchors
                    anchor = FindAlternateClearedCell(_anchorCandidates);
                }

                if (anchor.x >= 0)
                {
                    grid.SpawnSpecialBlock(anchor.x, anchor.y, placedColorIndex, SpecialBlockType.Bomb);
                    _result.SpawnedSpecials.Add(new SpecialEventInfo
                    {
                        Type = SpecialBlockType.Bomb,
                        Cell = anchor,
                        ColorIndex = placedColorIndex
                    });
                }
            }

            return _result;
        }

        private void TryAddTargetCell(GridManager grid, int col, int row)
        {
            if (!grid.IsInBounds(col, row) || !grid.IsOccupied(col, row))
            {
                return;
            }

            Vector2Int pos = new Vector2Int(col, row);
            _cellsToClear.Add(pos);

            CellState state = grid.GetCell(col, row);
            if (state.SpecialType != SpecialBlockType.None && _triggeredCoords.Add(pos))
            {
                _specialQueue.Enqueue(pos);
            }
        }

        private Vector2Int FindAlternateClearedCell(List<Vector2Int> usedAnchors)
        {
            foreach (Vector2Int pos in _lineCells)
            {
                if (!usedAnchors.Contains(pos))
                {
                    return pos;
                }
            }
            return new Vector2Int(-1, -1);
        }
    }
}
