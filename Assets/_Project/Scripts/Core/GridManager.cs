using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using JellyBlockBlast.Data;

namespace JellyBlockBlast.Core
{
    public struct CellState
    {
        public bool Occupied;
        public int ColorIndex;
        public SpecialBlockType SpecialType;
        public BlockCellVisual Visual;
    }

    public class GridManager : MonoBehaviour
    {
        public const int GridSize = 8;
        private const float CellGapRatio = 0.085f;
        private const int MaxPieceCells = 9;

        [Header("Scene References")]
        [SerializeField] private RectTransform boardFrameRect;
        [SerializeField] private RectTransform gridAreaRect;
        [SerializeField] private RectTransform emptyCellsLayer;
        [SerializeField] private RectTransform lineHighlightLayer;
        [SerializeField] private RectTransform ghostPreviewLayer;
        [SerializeField] private RectTransform blocksLayer;
        [SerializeField] private RectTransform poolRoot;
        [SerializeField] private Image boardFrameImage;
        [SerializeField] private Image boardInnerImage;

        private readonly CellState[,] _cells = new CellState[GridSize, GridSize];
        private readonly Image[,] _emptyCellImages = new Image[GridSize, GridSize];
        private readonly Image[] _ghostImages = new Image[MaxPieceCells];
        private readonly Image[] _rowHighlights = new Image[GridSize];
        private readonly Image[] _colHighlights = new Image[GridSize];

        private readonly List<BlockCellVisual> _animatingVisuals = new List<BlockCellVisual>(64);
        private readonly List<int> _previewRows = new List<int>(GridSize);
        private readonly List<int> _previewCols = new List<int>(GridSize);

        private ObjectPool<BlockCellVisual> _cellVisualPool;
        private BlockSkinSO _skin;
        private BoardThemeSO _theme;
        private bool _isBuilt;

        public float CellSize { get; private set; } = 80f;
        public float CellGap { get; private set; } = 6f;
        public float CellStep => CellSize + CellGap;
        public RectTransform GridAreaRect => gridAreaRect;
        public RectTransform BoardFrameRect => boardFrameRect;

        public event Action<Vector2, Color, int> OnCellBurstRequested;

        public void Initialize(BlockSkinSO skin, BoardThemeSO theme)
        {
            _skin = skin;
            _theme = theme;

            if (!_isBuilt)
            {
                BuildGridVisuals();
                _isBuilt = true;
            }

            ApplyThemeAndSkin(skin, theme);
            RefreshLayout();
        }

        public void SetSceneReferences(
            RectTransform frameRect,
            RectTransform areaRect,
            RectTransform emptyLayer,
            RectTransform highlightLayer,
            RectTransform ghostLayer,
            RectTransform blockLayer,
            RectTransform poolContainer,
            Image frameImg,
            Image innerImg)
        {
            boardFrameRect = frameRect;
            gridAreaRect = areaRect;
            emptyCellsLayer = emptyLayer;
            lineHighlightLayer = highlightLayer;
            ghostPreviewLayer = ghostLayer;
            blocksLayer = blockLayer;
            poolRoot = poolContainer;
            boardFrameImage = frameImg;
            boardInnerImage = innerImg;
        }

        private void BuildGridVisuals()
        {
            Sprite badgeSprite = _theme != null ? _theme.circleParticleSprite : null;
            _cellVisualPool = new ObjectPool<BlockCellVisual>(
                () => BlockCellVisual.CreateInstance(poolRoot, badgeSprite),
                poolRoot,
                initialCapacity: 80);

            // Empty 8x8 background cells
            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    var go = new GameObject($"Cell_{c}_{r}", typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(emptyCellsLayer, false);
                    var rt = go.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    var img = go.GetComponent<Image>();
                    img.raycastTarget = false;
                    _emptyCellImages[c, r] = img;
                }
            }

            // Row & column clear-preview highlight strips
            for (int i = 0; i < GridSize; i++)
            {
                _rowHighlights[i] = CreateOverlayImage(lineHighlightLayer, $"RowHighlight_{i}");
                _colHighlights[i] = CreateOverlayImage(lineHighlightLayer, $"ColHighlight_{i}");
            }

            // Pre-allocated ghost preview cell images
            for (int i = 0; i < MaxPieceCells; i++)
            {
                _ghostImages[i] = CreateOverlayImage(ghostPreviewLayer, $"GhostCell_{i}");
            }
        }

        private static Image CreateOverlayImage(Transform parent, string objectName)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            go.SetActive(false);
            return img;
        }

        public void ApplyThemeAndSkin(BlockSkinSO skin, BoardThemeSO theme)
        {
            _skin = skin;
            _theme = theme;

            if (boardFrameImage != null && theme != null)
            {
                boardFrameImage.color = theme.boardFrameColor;
                if (theme.roundedPanelSprite != null)
                {
                    boardFrameImage.sprite = theme.roundedPanelSprite;
                    boardFrameImage.type = Image.Type.Sliced;
                }
            }

            if (boardInnerImage != null && theme != null)
            {
                boardInnerImage.color = theme.boardInnerColor;
                if (theme.roundedPanelSprite != null)
                {
                    boardInnerImage.sprite = theme.roundedPanelSprite;
                    boardInnerImage.type = Image.Type.Sliced;
                }
            }

            Color emptyColor = theme != null ? theme.emptyCellColor : new Color(0.18f, 0.2f, 0.35f, 1f);
            Sprite emptySprite = theme != null ? theme.emptyCellSprite : null;
            Color highlightColor = theme != null ? theme.lineClearHighlightColor : new Color(1f, 0.9f, 0.4f, 0.4f);
            Sprite panelSprite = theme != null ? theme.roundedPanelSprite : null;

            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    Image img = _emptyCellImages[c, r];
                    if (img != null)
                    {
                        img.color = emptyColor;
                        img.sprite = emptySprite;
                    }

                    if (_cells[c, r].Occupied && _cells[c, r].Visual != null && skin != null)
                    {
                        _cells[c, r].Visual.BodyImage.sprite = skin.cellSprite;
                        _cells[c, r].Visual.BodyImage.color = skin.GetColor(_cells[c, r].ColorIndex);
                        _cells[c, r].Visual.ApplySpecialVisual(skin, _cells[c, r].SpecialType);
                    }
                }
            }

            for (int i = 0; i < GridSize; i++)
            {
                if (_rowHighlights[i] != null)
                {
                    _rowHighlights[i].color = highlightColor;
                    _rowHighlights[i].sprite = panelSprite;
                }
                if (_colHighlights[i] != null)
                {
                    _colHighlights[i].color = highlightColor;
                    _colHighlights[i].sprite = panelSprite;
                }
            }

            Sprite ghostSprite = skin != null ? (skin.ghostSprite != null ? skin.ghostSprite : skin.cellSprite) : null;
            for (int i = 0; i < MaxPieceCells; i++)
            {
                if (_ghostImages[i] != null)
                {
                    _ghostImages[i].sprite = ghostSprite;
                }
            }
        }

        public void RefreshLayout()
        {
            if (!_isBuilt || gridAreaRect == null)
            {
                return;
            }

            Rect rect = gridAreaRect.rect;
            float boardExtent = Mathf.Min(rect.width, rect.height);
            if (boardExtent <= 10f)
            {
                return;
            }

            // 8 cells + 7 gaps = boardExtent
            float totalUnits = GridSize + (GridSize - 1) * CellGapRatio;
            CellSize = boardExtent / totalUnits;
            CellGap = CellSize * CellGapRatio;
            float step = CellStep;

            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    Vector2 pos = GetCellLocalPosition(c, r);
                    Image emptyImg = _emptyCellImages[c, r];
                    if (emptyImg != null)
                    {
                        emptyImg.rectTransform.anchoredPosition = pos;
                        emptyImg.rectTransform.sizeDelta = new Vector2(CellSize, CellSize);
                    }

                    if (_cells[c, r].Occupied && _cells[c, r].Visual != null)
                    {
                        _cells[c, r].Visual.SetLayout(pos, CellSize);
                    }
                }
            }

            float stripLength = GridSize * CellSize + (GridSize - 1) * CellGap + CellGap * 0.5f;
            float stripThickness = CellSize + CellGap * 0.5f;
            for (int i = 0; i < GridSize; i++)
            {
                float coord = (i - 3.5f) * step;
                if (_rowHighlights[i] != null)
                {
                    _rowHighlights[i].rectTransform.anchoredPosition = new Vector2(0f, coord);
                    _rowHighlights[i].rectTransform.sizeDelta = new Vector2(stripLength, stripThickness);
                }
                if (_colHighlights[i] != null)
                {
                    _colHighlights[i].rectTransform.anchoredPosition = new Vector2(coord, 0f);
                    _colHighlights[i].rectTransform.sizeDelta = new Vector2(stripThickness, stripLength);
                }
            }

            for (int i = 0; i < MaxPieceCells; i++)
            {
                if (_ghostImages[i] != null)
                {
                    _ghostImages[i].rectTransform.sizeDelta = new Vector2(CellSize, CellSize);
                }
            }
        }

        private void Update()
        {
            if (_animatingVisuals.Count == 0)
            {
                return;
            }

            float dt = Time.deltaTime;
            for (int i = _animatingVisuals.Count - 1; i >= 0; i--)
            {
                BlockCellVisual visual = _animatingVisuals[i];
                if (visual == null || visual.TickAnimation(dt))
                {
                    _animatingVisuals.RemoveAt(i);
                }
            }
        }

        public Vector2 GetCellLocalPosition(int col, int row)
        {
            float step = CellStep;
            return new Vector2((col - 3.5f) * step, (row - 3.5f) * step);
        }

        public Vector3 GetCellWorldPosition(int col, int row)
        {
            Vector2 localPos = GetCellLocalPosition(col, row);
            return gridAreaRect != null ? gridAreaRect.TransformPoint(localPos) : (Vector3)localPos;
        }

        public bool IsInBounds(int col, int row)
        {
            return col >= 0 && col < GridSize && row >= 0 && row < GridSize;
        }

        public bool IsOccupied(int col, int row)
        {
            return IsInBounds(col, row) && _cells[col, row].Occupied;
        }

        public CellState GetCell(int col, int row)
        {
            return _cells[col, row];
        }

        /// <summary>
        /// Encodes the 8x8 board occupancy into a single 64-bit bitmask (bit = row * 8 + col).
        /// </summary>
        public ulong GetOccupancyBitmask()
        {
            ulong mask = 0UL;
            for (int r = 0; r < GridSize; r++)
            {
                int rowBase = r * GridSize;
                for (int c = 0; c < GridSize; c++)
                {
                    if (_cells[c, r].Occupied)
                    {
                        mask |= 1UL << (rowBase + c);
                    }
                }
            }
            return mask;
        }

        public bool CanPlace(BlockShapeData shape, int originCol, int originRow)
        {
            if (shape == null || shape.Cells == null)
            {
                return false;
            }

            Vector2Int[] cells = shape.Cells;
            for (int i = 0; i < cells.Length; i++)
            {
                int c = originCol + cells[i].x;
                int r = originRow + cells[i].y;
                if (!IsInBounds(c, r) || _cells[c, r].Occupied)
                {
                    return false;
                }
            }

            return true;
        }

        public bool CanPlaceAnywhere(BlockShapeData shape)
        {
            if (shape == null)
            {
                return false;
            }

            int maxCol = GridSize - shape.Width;
            int maxRow = GridSize - shape.Height;
            for (int r = 0; r <= maxRow; r++)
            {
                for (int c = 0; c <= maxCol; c++)
                {
                    if (CanPlace(shape, c, r))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Converts the dragged piece's center in gridAreaRect local space into a snapped valid (col, row) origin.
        /// Includes subtle nearest-neighbor tolerance for effortless mobile placement.
        /// </summary>
        public bool TryFindBestSnapOrigin(Vector2 pieceCenterLocal, BlockShapeData shape, out int originCol, out int originRow)
        {
            originCol = -1;
            originRow = -1;
            if (shape == null || CellStep <= 0.01f)
            {
                return false;
            }

            float step = CellStep;
            Vector2 originOffset = new Vector2(-(shape.Width - 1) * 0.5f * step, -(shape.Height - 1) * 0.5f * step);
            Vector2 cell00Local = pieceCenterLocal + originOffset;

            float fCol = cell00Local.x / step + 3.5f;
            float fRow = cell00Local.y / step + 3.5f;

            // Reject if far outside board
            if (fCol < -1.1f || fCol > GridSize - shape.Width + 1.1f ||
                fRow < -1.1f || fRow > GridSize - shape.Height + 1.1f)
            {
                return false;
            }

            int roundedCol = Mathf.RoundToInt(fCol);
            int roundedRow = Mathf.RoundToInt(fRow);

            if (CanPlace(shape, roundedCol, roundedRow))
            {
                originCol = roundedCol;
                originRow = roundedRow;
                return true;
            }

            // Gentle magnetic snap within 0.65 cells for forgiving touch feel
            float bestDistSq = 0.65f * 0.65f;
            bool found = false;
            for (int dr = -1; dr <= 1; dr++)
            {
                for (int dc = -1; dc <= 1; dc++)
                {
                    if (dc == 0 && dr == 0)
                    {
                        continue;
                    }

                    int testCol = roundedCol + dc;
                    int testRow = roundedRow + dr;
                    if (!CanPlace(shape, testCol, testRow))
                    {
                        continue;
                    }

                    float dx = testCol - fCol;
                    float dy = testRow - fRow;
                    float distSq = dx * dx + dy * dy;
                    if (distSq < bestDistSq)
                    {
                        bestDistSq = distSq;
                        originCol = testCol;
                        originRow = testRow;
                        found = true;
                    }
                }
            }

            return found;
        }

        public void ShowPreview(BlockPieceInstance piece, int originCol, int originRow)
        {
            ClearPreview();
            if (piece == null || piece.Shape == null || !CanPlace(piece.Shape, originCol, originRow))
            {
                return;
            }

            Color ghostColor = _skin != null ? _skin.GetColor(piece.ColorIndex) : Color.white;
            ghostColor.a = 0.42f;

            Vector2Int[] cells = piece.Shape.Cells;
            for (int i = 0; i < cells.Length && i < MaxPieceCells; i++)
            {
                int c = originCol + cells[i].x;
                int r = originRow + cells[i].y;
                Image img = _ghostImages[i];
                img.rectTransform.anchoredPosition = GetCellLocalPosition(c, r);
                img.rectTransform.sizeDelta = new Vector2(CellSize, CellSize);
                img.color = ghostColor;
                img.gameObject.SetActive(true);
            }

            // Highlight every row and column that would be cleared by this placement
            FindPotentialCompletedLines(piece.Shape, originCol, originRow, _previewRows, _previewCols);
            for (int i = 0; i < _previewRows.Count; i++)
            {
                _rowHighlights[_previewRows[i]].gameObject.SetActive(true);
            }
            for (int i = 0; i < _previewCols.Count; i++)
            {
                _colHighlights[_previewCols[i]].gameObject.SetActive(true);
            }
        }

        public void ClearPreview()
        {
            for (int i = 0; i < MaxPieceCells; i++)
            {
                if (_ghostImages[i] != null && _ghostImages[i].gameObject.activeSelf)
                {
                    _ghostImages[i].gameObject.SetActive(false);
                }
            }

            for (int i = 0; i < GridSize; i++)
            {
                if (_rowHighlights[i] != null && _rowHighlights[i].gameObject.activeSelf)
                {
                    _rowHighlights[i].gameObject.SetActive(false);
                }
                if (_colHighlights[i] != null && _colHighlights[i].gameObject.activeSelf)
                {
                    _colHighlights[i].gameObject.SetActive(false);
                }
            }
        }

        private void FindPotentialCompletedLines(
            BlockShapeData shape,
            int originCol,
            int originRow,
            List<int> outRows,
            List<int> outCols)
        {
            outRows.Clear();
            outCols.Clear();

            for (int r = 0; r < GridSize; r++)
            {
                bool rowFull = true;
                for (int c = 0; c < GridSize; c++)
                {
                    if (!_cells[c, r].Occupied && !ShapeCoversCell(shape, originCol, originRow, c, r))
                    {
                        rowFull = false;
                        break;
                    }
                }
                if (rowFull)
                {
                    outRows.Add(r);
                }
            }

            for (int c = 0; c < GridSize; c++)
            {
                bool colFull = true;
                for (int r = 0; r < GridSize; r++)
                {
                    if (!_cells[c, r].Occupied && !ShapeCoversCell(shape, originCol, originRow, c, r))
                    {
                        colFull = false;
                        break;
                    }
                }
                if (colFull)
                {
                    outCols.Add(c);
                }
            }
        }

        private static bool ShapeCoversCell(BlockShapeData shape, int originCol, int originRow, int col, int row)
        {
            Vector2Int[] cells = shape.Cells;
            for (int i = 0; i < cells.Length; i++)
            {
                if (originCol + cells[i].x == col && originRow + cells[i].y == row)
                {
                    return true;
                }
            }
            return false;
        }

        public void PlacePiece(BlockPieceInstance piece, int originCol, int originRow, List<Vector2Int> outPlacedCells)
        {
            outPlacedCells.Clear();
            if (piece == null || piece.Shape == null)
            {
                return;
            }

            Color blockColor = _skin != null ? _skin.GetColor(piece.ColorIndex) : Color.white;
            Vector2Int[] cells = piece.Shape.Cells;

            for (int i = 0; i < cells.Length; i++)
            {
                int c = originCol + cells[i].x;
                int r = originRow + cells[i].y;

                BlockCellVisual visual = _cellVisualPool.Get(blocksLayer);
                visual.Configure(_skin, blockColor, SpecialBlockType.None, GetCellLocalPosition(c, r), CellSize);
                visual.PlayPlaceBounce(_skin);
                TrackAnimation(visual);

                _cells[c, r] = new CellState
                {
                    Occupied = true,
                    ColorIndex = piece.ColorIndex,
                    SpecialType = SpecialBlockType.None,
                    Visual = visual
                };

                outPlacedCells.Add(new Vector2Int(c, r));
            }
        }

        public void FindCompletedLines(List<int> outRows, List<int> outCols)
        {
            outRows.Clear();
            outCols.Clear();

            for (int r = 0; r < GridSize; r++)
            {
                bool full = true;
                for (int c = 0; c < GridSize; c++)
                {
                    if (!_cells[c, r].Occupied)
                    {
                        full = false;
                        break;
                    }
                }
                if (full)
                {
                    outRows.Add(r);
                }
            }

            for (int c = 0; c < GridSize; c++)
            {
                bool full = true;
                for (int r = 0; r < GridSize; r++)
                {
                    if (!_cells[c, r].Occupied)
                    {
                        full = false;
                        break;
                    }
                }
                if (full)
                {
                    outCols.Add(c);
                }
            }
        }

        public void ClearCells(IReadOnlyCollection<Vector2Int> cellsToClear, int extraBurstPerCell = 0)
        {
            foreach (Vector2Int pos in cellsToClear)
            {
                if (!IsInBounds(pos.x, pos.y) || !_cells[pos.x, pos.y].Occupied)
                {
                    continue;
                }

                CellState state = _cells[pos.x, pos.y];
                _cells[pos.x, pos.y] = default;

                Color color = _skin != null ? _skin.GetColor(state.ColorIndex) : Color.white;
                Vector2 worldPos = GetCellWorldPosition(pos.x, pos.y);
                int burstCount = (state.SpecialType != SpecialBlockType.None ? 10 : 4) + Mathf.Max(0, extraBurstPerCell);
                OnCellBurstRequested?.Invoke(worldPos, color, burstCount);

                if (state.Visual != null)
                {
                    state.Visual.PlayClearPop(_skin, ReleaseVisualToPool);
                    TrackAnimation(state.Visual);
                }
            }
        }

        public void SpawnSpecialBlock(int col, int row, int colorIndex, SpecialBlockType specialType)
        {
            if (!IsInBounds(col, row) || specialType == SpecialBlockType.None)
            {
                return;
            }

            // Release any existing visual cleanly if cell was somehow occupied
            if (_cells[col, row].Occupied && _cells[col, row].Visual != null)
            {
                ReleaseVisualToPool(_cells[col, row].Visual);
            }

            Color blockColor = _skin != null ? _skin.GetColor(colorIndex) : Color.white;
            BlockCellVisual visual = _cellVisualPool.Get(blocksLayer);
            visual.Configure(_skin, blockColor, specialType, GetCellLocalPosition(col, row), CellSize);
            visual.PlayPlaceBounce(_skin);
            TrackAnimation(visual);

            _cells[col, row] = new CellState
            {
                Occupied = true,
                ColorIndex = colorIndex,
                SpecialType = specialType,
                Visual = visual
            };

            Color burstColor = specialType == SpecialBlockType.Bomb
                ? (_skin != null ? _skin.bombGlowColor : new Color(1f, 0.45f, 0.2f, 1f))
                : (_skin != null ? _skin.lightningGlowColor : new Color(0.45f, 0.92f, 1f, 1f));
            OnCellBurstRequested?.Invoke(GetCellWorldPosition(col, row), burstColor, 10);
        }

        public void ResetBoard()
        {
            ClearPreview();

            // Release any in-flight clearing visuals that are no longer referenced by _cells[,]
            for (int i = _animatingVisuals.Count - 1; i >= 0; i--)
            {
                BlockCellVisual animVisual = _animatingVisuals[i];
                if (animVisual != null)
                {
                    animVisual.CancelAnimation();
                    if (!IsVisualOwnedByGrid(animVisual))
                    {
                        _cellVisualPool.Release(animVisual);
                    }
                }
            }
            _animatingVisuals.Clear();

            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    if (_cells[c, r].Visual != null)
                    {
                        _cells[c, r].Visual.CancelAnimation();
                        _cellVisualPool.Release(_cells[c, r].Visual);
                    }
                    _cells[c, r] = default;
                }
            }
        }

        public void FlushActiveAnimations()
        {
            for (int i = _animatingVisuals.Count - 1; i >= 0; i--)
            {
                BlockCellVisual animVisual = _animatingVisuals[i];
                if (animVisual == null)
                {
                    continue;
                }

                bool wasInGrid = IsVisualOwnedByGrid(animVisual);
                animVisual.CancelAnimation();
                if (!wasInGrid)
                {
                    _cellVisualPool.Release(animVisual);
                }
            }
            _animatingVisuals.Clear();
        }

        private bool IsVisualOwnedByGrid(BlockCellVisual visual)
        {
            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    if (_cells[c, r].Visual == visual)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private void TrackAnimation(BlockCellVisual visual)
        {
            if (visual != null && !_animatingVisuals.Contains(visual))
            {
                _animatingVisuals.Add(visual);
            }
        }

        private void ReleaseVisualToPool(BlockCellVisual visual)
        {
            _cellVisualPool.Release(visual);
        }
    }
}
