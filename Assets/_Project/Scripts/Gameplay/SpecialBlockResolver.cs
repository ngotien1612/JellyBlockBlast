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

    public struct LightningArcInfo
    {
        public Vector2Int FromCell;
        public Vector2Int ToCell;
    }

    public sealed class ClearResolutionResult
    {
        public int LinesCleared;
        public int TotalCellsCleared;
        public int SpecialExtraCells;
        public int JellyBurstClusters;
        public int JellyBurstExtraCells;
        public Vector2Int JellyBurstFocusCell;
        public CellClearSummary ClearSummary;
        public readonly List<SpecialEventInfo> TriggeredSpecials = new List<SpecialEventInfo>(8);
        public readonly List<SpecialEventInfo> SpawnedSpecials = new List<SpecialEventInfo>(4);
        public readonly List<LightningArcInfo> LightningArcs = new List<LightningArcInfo>(16);

        public void Reset()
        {
            LinesCleared = 0;
            TotalCellsCleared = 0;
            SpecialExtraCells = 0;
            JellyBurstClusters = 0;
            JellyBurstExtraCells = 0;
            JellyBurstFocusCell = new Vector2Int(-1, -1);
            ClearSummary = default;
            TriggeredSpecials.Clear();
            SpawnedSpecials.Clear();
            LightningArcs.Clear();
        }
    }

    /// <summary>
    /// Resolves completed rows/columns, Jelly Merge & Burst (>= 5 connected same-color clusters),
    /// Hammer 3x3 smashes, Bomb (3x3) and Lightning (same-color) chain reactions,
    /// Ice/Gem/Countdown Bomb clearing, and spawns new special blocks onto anchor cells.
    /// </summary>
    public class SpecialBlockResolver : MonoBehaviour
    {
        public const int JellyBurstMinClusterSize = 5;

        private readonly HashSet<Vector2Int> _seedCells = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> _cellsToClear = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> _triggeredCoords = new HashSet<Vector2Int>();
        private readonly Queue<Vector2Int> _specialQueue = new Queue<Vector2Int>(16);
        private readonly List<Vector2Int> _anchorCandidates = new List<Vector2Int>(16);

        // Zero-GC BFS buffers for Jelly Burst cluster detection
        private readonly HashSet<Vector2Int> _visitedCluster = new HashSet<Vector2Int>();
        private readonly Queue<Vector2Int> _clusterQueue = new Queue<Vector2Int>(64);
        private readonly List<Vector2Int> _clusterCells = new List<Vector2Int>(64);
        private readonly List<Vector2Int> _seedSnapshot = new List<Vector2Int>(64);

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
            _seedCells.Clear();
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
                        _seedCells.Add(pos);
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
                        _seedCells.Add(pos);
                        _cellsToClear.Add(pos);
                    }
                }
            }

            // 2. Jelly Burst Twist: any connected same-color cluster (>= 5 cells) touching a cleared line bursts completely!
            ExpandJellyBurstClusters(grid);

            // 3. Seed and resolve Bomb & Lightning chain reactions (including specials inside burst jelly clusters)
            ResolveSpecialChainReactions(grid);

            _result.TotalCellsCleared = _cellsToClear.Count;
            int nonLineCells = Mathf.Max(0, _cellsToClear.Count - _seedCells.Count);
            _result.SpecialExtraCells = Mathf.Max(0, nonLineCells - _result.JellyBurstExtraCells);

            // 4. Pick anchor cell(s) before clearing
            for (int i = 0; i < placedCells.Count; i++)
            {
                if (_cellsToClear.Contains(placedCells[i]))
                {
                    _anchorCandidates.Add(placedCells[i]);
                }
            }
            if (_anchorCandidates.Count == 0)
            {
                foreach (Vector2Int pos in _seedCells)
                {
                    _anchorCandidates.Add(pos);
                    if (_anchorCandidates.Count >= 4) break;
                }
            }

            // 5. Clear targeted cells (extra burst particles on multi-line clears or Jelly Burst)
            int extraBurst = (totalLines >= 2 ? Mathf.Min(6, totalLines * 2) : 0) + (_result.JellyBurstClusters > 0 ? 4 : 0);
            grid.ClearCells(_cellsToClear, extraBurst, out CellClearSummary summary);
            _result.ClearSummary = summary;

            // 6. Spawn earned special blocks directly onto cleared open anchor cells
            bool spawnBomb = totalLines >= 2;
            bool spawnLightning = currentCombo >= 4;

            int anchorIdx = 0;
            if (spawnLightning)
            {
                Vector2Int anchor = FindAvailableOpenAnchor(grid, ref anchorIdx);
                if (anchor.x >= 0)
                {
                    grid.SpawnSpecialBlock(anchor.x, anchor.y, placedColorIndex, SpecialBlockType.Lightning);
                    _result.SpawnedSpecials.Add(new SpecialEventInfo
                    {
                        Type = SpecialBlockType.Lightning,
                        Cell = anchor,
                        ColorIndex = placedColorIndex
                    });
                }
            }

            if (spawnBomb)
            {
                Vector2Int anchor = FindAvailableOpenAnchor(grid, ref anchorIdx);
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

        private void ExpandJellyBurstClusters(GridManager grid)
        {
            _visitedCluster.Clear();
            _seedSnapshot.Clear();
            foreach (Vector2Int s in _seedCells)
            {
                _seedSnapshot.Add(s);
            }

            for (int i = 0; i < _seedSnapshot.Count; i++)
            {
                Vector2Int start = _seedSnapshot[i];
                if (_visitedCluster.Contains(start) || !grid.IsOccupied(start.x, start.y) || grid.GetCell(start.x, start.y).IsObstacle)
                {
                    continue;
                }

                int targetColor = grid.GetCell(start.x, start.y).ColorIndex;
                _clusterQueue.Clear();
                _clusterCells.Clear();

                _visitedCluster.Add(start);
                _clusterQueue.Enqueue(start);

                while (_clusterQueue.Count > 0)
                {
                    Vector2Int cur = _clusterQueue.Dequeue();
                    _clusterCells.Add(cur);

                    TryEnqueueClusterNeighbor(grid, cur.x + 1, cur.y, targetColor);
                    TryEnqueueClusterNeighbor(grid, cur.x - 1, cur.y, targetColor);
                    TryEnqueueClusterNeighbor(grid, cur.x, cur.y + 1, targetColor);
                    TryEnqueueClusterNeighbor(grid, cur.x, cur.y - 1, targetColor);
                }

                if (_clusterCells.Count >= JellyBurstMinClusterSize)
                {
                    _result.JellyBurstClusters++;
                    _result.JellyBurstFocusCell = start;

                    for (int k = 0; k < _clusterCells.Count; k++)
                    {
                        Vector2Int cellPos = _clusterCells[k];
                        if (_cellsToClear.Add(cellPos))
                        {
                            _result.JellyBurstExtraCells++;
                        }
                    }
                }
            }
        }

        private void TryEnqueueClusterNeighbor(GridManager grid, int col, int row, int targetColor)
        {
            if (!grid.IsInBounds(col, row) || !grid.IsOccupied(col, row))
            {
                return;
            }

            Vector2Int pos = new Vector2Int(col, row);
            if (_visitedCluster.Contains(pos))
            {
                return;
            }

            CellState cell = grid.GetCell(col, row);
            if (!cell.IsObstacle && cell.ColorIndex == targetColor)
            {
                _visitedCluster.Add(pos);
                _clusterQueue.Enqueue(pos);
            }
        }

        /// <summary>
        /// Resolves a Cross Laser ('+') booster strike centered on (centerCol, centerRow),
        /// clearing the entire row and entire column (up to 15 cells), triggering any Special Blocks
        /// along the cross, and respecting Ice (1 damage), Gem, Countdown Bomb, and Boss rules.
        /// </summary>
        public ClearResolutionResult ResolveCrossLaser(GridManager grid, int centerCol, int centerRow)
        {
            _result.Reset();
            _seedCells.Clear();
            _cellsToClear.Clear();
            _triggeredCoords.Clear();
            _specialQueue.Clear();

            if (grid == null || !grid.IsInBounds(centerCol, centerRow))
            {
                return _result;
            }

            for (int c = 0; c < GridManager.GridSize; c++)
            {
                if (grid.IsOccupied(c, centerRow))
                {
                    Vector2Int pos = new Vector2Int(c, centerRow);
                    _seedCells.Add(pos);
                    _cellsToClear.Add(pos);
                }
            }

            for (int r = 0; r < GridManager.GridSize; r++)
            {
                if (grid.IsOccupied(centerCol, r))
                {
                    Vector2Int pos = new Vector2Int(centerCol, r);
                    _seedCells.Add(pos);
                    _cellsToClear.Add(pos);
                }
            }

            if (_cellsToClear.Count == 0)
            {
                return _result;
            }

            ResolveSpecialChainReactions(grid);

            _result.TotalCellsCleared = _cellsToClear.Count;
            _result.SpecialExtraCells = Mathf.Max(0, _cellsToClear.Count - _seedCells.Count);

            grid.ClearCells(_cellsToClear, extraBurstPerCell: 5, out CellClearSummary summary);
            _result.ClearSummary = summary;
            return _result;
        }

        /// <summary>
        /// Legacy 3x3 smash helper retained for compatibility; active booster now uses ResolveCrossLaser.
        /// </summary>
        public ClearResolutionResult ResolveHammerSmash(GridManager grid, int centerCol, int centerRow)
        {
            _result.Reset();
            _seedCells.Clear();
            _cellsToClear.Clear();
            _triggeredCoords.Clear();
            _specialQueue.Clear();

            if (grid == null)
            {
                return _result;
            }

            for (int dr = -1; dr <= 1; dr++)
            {
                for (int dc = -1; dc <= 1; dc++)
                {
                    int nx = centerCol + dc;
                    int ny = centerRow + dr;
                    if (grid.IsInBounds(nx, ny) && grid.IsOccupied(nx, ny))
                    {
                        Vector2Int pos = new Vector2Int(nx, ny);
                        _seedCells.Add(pos);
                        _cellsToClear.Add(pos);
                    }
                }
            }

            if (_cellsToClear.Count == 0)
            {
                return _result;
            }

            ResolveSpecialChainReactions(grid);

            _result.TotalCellsCleared = _cellsToClear.Count;
            _result.SpecialExtraCells = Mathf.Max(0, _cellsToClear.Count - _seedCells.Count);

            grid.ClearCells(_cellsToClear, extraBurstPerCell: 4, out CellClearSummary summary);
            _result.ClearSummary = summary;
            return _result;
        }

        private void ResolveSpecialChainReactions(GridManager grid)
        {
            foreach (Vector2Int pos in _cellsToClear)
            {
                CellState state = grid.GetCell(pos.x, pos.y);
                if (state.SpecialType != SpecialBlockType.None && _triggeredCoords.Add(pos))
                {
                    _specialQueue.Enqueue(pos);
                }
            }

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
                    for (int dr = -1; dr <= 1; dr++)
                    {
                        for (int dc = -1; dc <= 1; dc++)
                        {
                            TryAddTargetCell(grid, specialPos.x + dc, specialPos.y + dr);
                        }
                    }
                }
                else if (specialCell.SpecialType == SpecialBlockType.Lightning)
                {
                    int targetColor = specialCell.ColorIndex;
                    for (int r = 0; r < GridManager.GridSize; r++)
                    {
                        for (int c = 0; c < GridManager.GridSize; c++)
                        {
                            if (grid.IsOccupied(c, r) && grid.GetCell(c, r).ColorIndex == targetColor)
                            {
                                TryAddTargetCell(grid, c, r);
                                if (c != specialPos.x || r != specialPos.y)
                                {
                                    _result.LightningArcs.Add(new LightningArcInfo
                                    {
                                        FromCell = specialPos,
                                        ToCell = new Vector2Int(c, r)
                                    });
                                }
                            }
                        }
                    }
                }
            }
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

        private Vector2Int FindAvailableOpenAnchor(GridManager grid, ref int candidateIdx)
        {
            while (candidateIdx < _anchorCandidates.Count)
            {
                Vector2Int pos = _anchorCandidates[candidateIdx++];
                if (!grid.IsOccupied(pos.x, pos.y))
                {
                    return pos;
                }
            }

            foreach (Vector2Int pos in _seedCells)
            {
                if (!grid.IsOccupied(pos.x, pos.y))
                {
                    return pos;
                }
            }

            return new Vector2Int(-1, -1);
        }
    }
}
