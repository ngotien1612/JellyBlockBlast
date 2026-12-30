using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using JellyBlockBlast.Data;
using JellyBlockBlast.UI;

namespace JellyBlockBlast.Core
{
    public struct CellState
    {
        public bool Occupied;
        public int ColorIndex;
        public SpecialBlockType SpecialType;
        public int IceHits;
        public bool HasGem;
        public int CountdownMoves;
        public int BossHp;
        public BlockCellVisual Visual;

        public bool IsBoss => BossHp > 0;
        public bool IsObstacle => IsBoss || IceHits > 0 || HasGem || CountdownMoves > 0;
    }

    public struct CellClearSummary
    {
        public int BlocksDestroyed;
        public int IceCracked;
        public int IceBroken;
        public int GemsCollected;
        public int CountdownBombsDefused;
        public int BossHits;
        public bool BossDefeated;
        public Vector2Int LastBossHitCell;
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
        private readonly Image[,] _hConnectors = new Image[GridSize - 1, GridSize];
        private readonly Image[,] _vConnectors = new Image[GridSize, GridSize - 1];
        private readonly Image[,] _quadConnectors = new Image[GridSize - 1, GridSize - 1];
        private readonly Image[] _ghostImages = new Image[MaxPieceCells];
        private readonly Image[] _rowHighlights = new Image[GridSize];
        private readonly Image[] _colHighlights = new Image[GridSize];

        private readonly List<BlockCellVisual> _animatingVisuals = new List<BlockCellVisual>(64);
        private readonly List<int> _previewRows = new List<int>(GridSize);
        private readonly List<int> _previewCols = new List<int>(GridSize);
        private readonly List<Vector2Int> _splashCandidates = new List<Vector2Int>(64);
        private readonly List<Vector2Int> _splashChosen = new List<Vector2Int>(4);
        private readonly List<Vector2Int> _bossHopCandidates = new List<Vector2Int>(4);

        private RectTransform _jellyConnectorsLayer;
        private Canvas _cachedCanvas;
        private Image _laserRowOuterBeam;
        private Image _laserRowCoreBeam;
        private Image _laserColOuterBeam;
        private Image _laserColCoreBeam;
        private RectTransform _laserCrosshairRect;
        private Image _laserCrosshairFill;
        private readonly Image[] _laserCrosshairEdges = new Image[4];
        private ObstacleSpriteSet _obstacleSprites;
        private readonly List<Texture2D> _proceduralTextures = new List<Texture2D>(8);
        private readonly List<Sprite> _proceduralSprites = new List<Sprite>(8);
        private int _bossMoveCounter;

        private ObjectPool<BlockCellVisual> _cellVisualPool;
        private BlockSkinSO _skin;
        private BoardThemeSO _theme;
        private bool _isBuilt;

        private bool _isLaserPreviewActive;
        private int _laserPreviewCol = -1;
        private int _laserPreviewRow = -1;
        private bool _isHintPreviewActive;
        private BlockPieceInstance _hintPiece;
        private int _hintOriginCol = -1;
        private int _hintOriginRow = -1;
        private float _overlayPulseTimer;

        public float CellSize { get; private set; } = 80f;
        public float CellGap { get; private set; } = 6f;
        public float CellStep => CellSize + CellGap;
        public RectTransform GridAreaRect => gridAreaRect;
        public RectTransform BoardFrameRect => boardFrameRect;
        public bool IsLaserPreviewActive => _isLaserPreviewActive;
        public Vector2Int LaserPreviewCell => new Vector2Int(_laserPreviewCol, _laserPreviewRow);
        public bool IsHintPreviewActive => _isHintPreviewActive;
        public Vector2Int HintOriginCell => new Vector2Int(_hintOriginCol, _hintOriginRow);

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
            if (_obstacleSprites.BossSprite == null)
            {
                BuildProceduralObstacleSprites();
            }

            Sprite badgeSprite = _theme != null ? _theme.circleParticleSprite : null;
            Font font = UIFontProvider.DisplayFont;
            _cellVisualPool = new ObjectPool<BlockCellVisual>(
                () => BlockCellVisual.CreateInstance(poolRoot, badgeSprite, font),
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

            // Dedicated sleek Cross Laser '+' beams (76% outer glow + 26% bright core) & target crosshair frame
            _laserRowOuterBeam = CreateOverlayImage(lineHighlightLayer, "LaserRowOuterBeam");
            _laserColOuterBeam = CreateOverlayImage(lineHighlightLayer, "LaserColOuterBeam");
            _laserRowCoreBeam = CreateOverlayImage(lineHighlightLayer, "LaserRowCoreBeam");
            _laserColCoreBeam = CreateOverlayImage(lineHighlightLayer, "LaserColCoreBeam");
            BuildLaserCrosshairVisual(ghostPreviewLayer != null ? ghostPreviewLayer : lineHighlightLayer);

            // Pooled Jelly Merge connectors layer directly behind BlocksLayer (zero runtime allocation)
            var connGo = new GameObject("JellyConnectorsLayer", typeof(RectTransform));
            connGo.transform.SetParent(gridAreaRect, false);
            _jellyConnectorsLayer = connGo.GetComponent<RectTransform>();
            _jellyConnectorsLayer.anchorMin = Vector2.zero;
            _jellyConnectorsLayer.anchorMax = Vector2.one;
            _jellyConnectorsLayer.offsetMin = Vector2.zero;
            _jellyConnectorsLayer.offsetMax = Vector2.zero;
            if (blocksLayer != null)
            {
                _jellyConnectorsLayer.SetSiblingIndex(blocksLayer.GetSiblingIndex());
            }

            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize - 1; c++)
                {
                    _hConnectors[c, r] = CreateOverlayImage(_jellyConnectorsLayer, $"HConn_{c}_{r}");
                }
            }
            for (int r = 0; r < GridSize - 1; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    _vConnectors[c, r] = CreateOverlayImage(_jellyConnectorsLayer, $"VConn_{c}_{r}");
                }
            }
            for (int r = 0; r < GridSize - 1; r++)
            {
                for (int c = 0; c < GridSize - 1; c++)
                {
                    _quadConnectors[c, r] = CreateOverlayImage(_jellyConnectorsLayer, $"QConn_{c}_{r}");
                }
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

        private void BuildLaserCrosshairVisual(Transform parent)
        {
            var go = new GameObject("LaserCrosshairTarget", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            _laserCrosshairRect = go.GetComponent<RectTransform>();
            _laserCrosshairRect.anchorMin = new Vector2(0.5f, 0.5f);
            _laserCrosshairRect.anchorMax = new Vector2(0.5f, 0.5f);
            _laserCrosshairRect.pivot = new Vector2(0.5f, 0.5f);

            _laserCrosshairFill = go.GetComponent<Image>();
            _laserCrosshairFill.raycastTarget = false;
            _laserCrosshairFill.color = new Color(0.32f, 0.96f, 1.00f, 0.24f);

            const float edgeThick = 4.5f;
            _laserCrosshairEdges[0] = CreateCrosshairEdge(_laserCrosshairRect, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -edgeThick), Vector2.zero);
            _laserCrosshairEdges[1] = CreateCrosshairEdge(_laserCrosshairRect, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, edgeThick));
            _laserCrosshairEdges[2] = CreateCrosshairEdge(_laserCrosshairRect, "Left", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(edgeThick, 0f));
            _laserCrosshairEdges[3] = CreateCrosshairEdge(_laserCrosshairRect, "Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-edgeThick, 0f), Vector2.zero);
            go.SetActive(false);
        }

        private static Image CreateCrosshairEdge(Transform parent, string name, Vector2 minA, Vector2 maxA, Vector2 offMin, Vector2 offMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = minA;
            rt.anchorMax = maxA;
            rt.offsetMin = offMin;
            rt.offsetMax = offMax;
            var img = go.GetComponent<Image>();
            img.color = Color.white;
            img.raycastTarget = false;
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
                        CellState st = _cells[c, r];
                        st.Visual.ApplyAppearance(skin, theme, st.ColorIndex, st.SpecialType, st.IceHits, st.HasGem, st.CountdownMoves, st.BossHp, _obstacleSprites);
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

            RefreshJellyConnectors();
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

            if (_isLaserPreviewActive && IsInBounds(_laserPreviewCol, _laserPreviewRow))
            {
                PositionCrossLaserBeams(_laserPreviewCol, _laserPreviewRow);
            }

            // Layout Jelly Merge bridge connectors seamlessly between adjacent cells
            float bridgeLen = CellGap + CellSize * 0.42f;
            float bridgeThick = CellSize * 0.78f;
            float quadSize = CellGap + CellSize * 0.42f;

            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize - 1; c++)
                {
                    if (_hConnectors[c, r] != null)
                    {
                        _hConnectors[c, r].rectTransform.anchoredPosition = new Vector2((c + 0.5f - 3.5f) * step, (r - 3.5f) * step);
                        _hConnectors[c, r].rectTransform.sizeDelta = new Vector2(bridgeLen, bridgeThick);
                    }
                }
            }
            for (int r = 0; r < GridSize - 1; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    if (_vConnectors[c, r] != null)
                    {
                        _vConnectors[c, r].rectTransform.anchoredPosition = new Vector2((c - 3.5f) * step, (r + 0.5f - 3.5f) * step);
                        _vConnectors[c, r].rectTransform.sizeDelta = new Vector2(bridgeThick, bridgeLen);
                    }
                }
            }
            for (int r = 0; r < GridSize - 1; r++)
            {
                for (int c = 0; c < GridSize - 1; c++)
                {
                    if (_quadConnectors[c, r] != null)
                    {
                        _quadConnectors[c, r].rectTransform.anchoredPosition = new Vector2((c + 0.5f - 3.5f) * step, (r + 0.5f - 3.5f) * step);
                        _quadConnectors[c, r].rectTransform.sizeDelta = new Vector2(quadSize, quadSize);
                    }
                }
            }
        }

        /// <summary>
        /// Updates visual bridges connecting adjacent occupied cells of the same colorIndex
        /// so same-color clusters merge into soft, unified jelly blobs (zero runtime allocation).
        /// </summary>
        public void RefreshJellyConnectors()
        {
            if (!_isBuilt) return;

            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize - 1; c++)
                {
                    Image conn = _hConnectors[c, r];
                    if (conn == null) continue;
                    bool merge = _cells[c, r].Occupied && _cells[c + 1, r].Occupied
                        && !_cells[c, r].IsObstacle && !_cells[c + 1, r].IsObstacle
                        && _cells[c, r].ColorIndex == _cells[c + 1, r].ColorIndex;
                    if (merge)
                    {
                        Color col = _skin != null ? _skin.GetColor(_cells[c, r].ColorIndex) : Color.white;
                        conn.color = new Color(col.r * 0.90f, col.g * 0.90f, col.b * 0.90f, 0.96f);
                        if (!conn.gameObject.activeSelf) conn.gameObject.SetActive(true);
                    }
                    else if (conn.gameObject.activeSelf)
                    {
                        conn.gameObject.SetActive(false);
                    }
                }
            }

            for (int r = 0; r < GridSize - 1; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    Image conn = _vConnectors[c, r];
                    if (conn == null) continue;
                    bool merge = _cells[c, r].Occupied && _cells[c, r + 1].Occupied
                        && !_cells[c, r].IsObstacle && !_cells[c, r + 1].IsObstacle
                        && _cells[c, r].ColorIndex == _cells[c, r + 1].ColorIndex;
                    if (merge)
                    {
                        Color col = _skin != null ? _skin.GetColor(_cells[c, r].ColorIndex) : Color.white;
                        conn.color = new Color(col.r * 0.90f, col.g * 0.90f, col.b * 0.90f, 0.96f);
                        if (!conn.gameObject.activeSelf) conn.gameObject.SetActive(true);
                    }
                    else if (conn.gameObject.activeSelf)
                    {
                        conn.gameObject.SetActive(false);
                    }
                }
            }

            for (int r = 0; r < GridSize - 1; r++)
            {
                for (int c = 0; c < GridSize - 1; c++)
                {
                    Image conn = _quadConnectors[c, r];
                    if (conn == null) continue;
                    int ci = _cells[c, r].ColorIndex;
                    bool merge = _cells[c, r].Occupied && _cells[c + 1, r].Occupied
                        && _cells[c, r + 1].Occupied && _cells[c + 1, r + 1].Occupied
                        && !_cells[c, r].IsObstacle && !_cells[c + 1, r].IsObstacle
                        && !_cells[c, r + 1].IsObstacle && !_cells[c + 1, r + 1].IsObstacle
                        && _cells[c + 1, r].ColorIndex == ci
                        && _cells[c, r + 1].ColorIndex == ci
                        && _cells[c + 1, r + 1].ColorIndex == ci;
                    if (merge)
                    {
                        Color col = _skin != null ? _skin.GetColor(ci) : Color.white;
                        conn.color = new Color(col.r * 0.90f, col.g * 0.90f, col.b * 0.90f, 0.96f);
                        if (!conn.gameObject.activeSelf) conn.gameObject.SetActive(true);
                    }
                    else if (conn.gameObject.activeSelf)
                    {
                        conn.gameObject.SetActive(false);
                    }
                }
            }
        }

        public int ActiveJellyConnectorCount()
        {
            if (!_isBuilt) return 0;
            int total = 0;
            for (int r = 0; r < GridSize; r++)
                for (int c = 0; c < GridSize - 1; c++)
                    if (_hConnectors[c, r] != null && _hConnectors[c, r].gameObject.activeSelf) total++;
            for (int r = 0; r < GridSize - 1; r++)
                for (int c = 0; c < GridSize; c++)
                    if (_vConnectors[c, r] != null && _vConnectors[c, r].gameObject.activeSelf) total++;
            return total;
        }

        /// <summary>
        /// Fever Mode mini-splash: clears up to 'maxTargets' random occupied cells adjacent to cleared cells
        /// (falling back to any remaining occupied board cells if none adjacent).
        /// Supports an optional deterministic System.Random for Daily Challenge runs.
        /// </summary>
        public int TriggerFeverMiniSplash(
            List<Vector2Int> anchorCells,
            int maxTargets,
            out CellClearSummary summary,
            System.Random deterministicRng = null)
        {
            summary = default;
            _splashCandidates.Clear();
            _splashChosen.Clear();

            // Prefer occupied cells adjacent to recent anchor cells
            if (anchorCells != null)
            {
                for (int i = 0; i < anchorCells.Count; i++)
                {
                    Vector2Int a = anchorCells[i];
                    TryAddSplashCandidate(a.x + 1, a.y);
                    TryAddSplashCandidate(a.x - 1, a.y);
                    TryAddSplashCandidate(a.x, a.y + 1);
                    TryAddSplashCandidate(a.x, a.y - 1);
                }
            }

            // Fallback: any remaining occupied cell on the board
            if (_splashCandidates.Count < maxTargets)
            {
                for (int r = 0; r < GridSize; r++)
                {
                    for (int c = 0; c < GridSize; c++)
                    {
                        if (_cells[c, r].Occupied)
                        {
                            TryAddSplashCandidate(c, r);
                        }
                    }
                }
            }

            int pickCount = Mathf.Min(maxTargets, _splashCandidates.Count);
            for (int i = 0; i < pickCount; i++)
            {
                int randIdx = deterministicRng != null
                    ? deterministicRng.Next(i, _splashCandidates.Count)
                    : UnityEngine.Random.Range(i, _splashCandidates.Count);
                Vector2Int chosen = _splashCandidates[randIdx];
                _splashCandidates[randIdx] = _splashCandidates[i];
                _splashCandidates[i] = chosen;
                _splashChosen.Add(chosen);
            }

            if (_splashChosen.Count > 0)
            {
                ClearCells(_splashChosen, extraBurstPerCell: 4, out summary);
            }

            return _splashChosen.Count;
        }

        private void TryAddSplashCandidate(int col, int row)
        {
            if (!IsInBounds(col, row) || !_cells[col, row].Occupied) return;
            Vector2Int pos = new Vector2Int(col, row);
            if (!_splashCandidates.Contains(pos))
            {
                _splashCandidates.Add(pos);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_isLaserPreviewActive || _isHintPreviewActive)
            {
                _overlayPulseTimer += Time.unscaledDeltaTime;
                TickOverlayPreviewPulse();
            }

            if (_animatingVisuals.Count == 0)
            {
                return;
            }

            for (int i = _animatingVisuals.Count - 1; i >= 0; i--)
            {
                BlockCellVisual visual = _animatingVisuals[i];
                if (visual == null || visual.TickAnimation(dt))
                {
                    _animatingVisuals.RemoveAt(i);
                }
            }
        }

        private void TickOverlayPreviewPulse()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(_overlayPulseTimer * 6.2f);

            if (_isLaserPreviewActive && IsInBounds(_laserPreviewCol, _laserPreviewRow))
            {
                Color outerCol = Color.Lerp(
                    new Color(0.18f, 0.90f, 1.00f, 0.34f),
                    new Color(0.32f, 0.96f, 1.00f, 0.48f),
                    pulse);
                Color coreCol = Color.Lerp(
                    new Color(0.88f, 0.99f, 1.00f, 0.80f),
                    new Color(1.00f, 0.92f, 0.48f, 0.96f),
                    pulse);

                if (_laserRowOuterBeam != null) _laserRowOuterBeam.color = outerCol;
                if (_laserColOuterBeam != null) _laserColOuterBeam.color = outerCol;
                if (_laserRowCoreBeam != null) _laserRowCoreBeam.color = coreCol;
                if (_laserColCoreBeam != null) _laserColCoreBeam.color = coreCol;

                if (_laserCrosshairRect != null)
                {
                    float s = CellSize * Mathf.Lerp(1.03f, 1.11f, pulse);
                    _laserCrosshairRect.sizeDelta = new Vector2(s, s);
                    if (_laserCrosshairFill != null)
                    {
                        _laserCrosshairFill.color = Color.Lerp(
                            new Color(0.28f, 0.95f, 1.00f, 0.22f),
                            new Color(1.00f, 0.88f, 0.32f, 0.38f),
                            pulse);
                    }
                    Color rimCol = Color.Lerp(
                        new Color(0.70f, 0.98f, 1.00f, 0.96f),
                        new Color(1.00f, 0.88f, 0.32f, 1.00f),
                        pulse);
                    for (int e = 0; e < _laserCrosshairEdges.Length; e++)
                    {
                        if (_laserCrosshairEdges[e] != null) _laserCrosshairEdges[e].color = rimCol;
                    }
                }

                if (boardFrameImage != null)
                {
                    Color baseFrame = _theme != null ? _theme.boardFrameColor : new Color(0.22f, 0.26f, 0.45f, 1f);
                    boardFrameImage.color = Color.Lerp(baseFrame, new Color(0.28f, 0.92f, 1.00f, 1f), 0.36f + 0.26f * pulse);
                }
            }
            else if (_isHintPreviewActive && _hintPiece != null && _hintPiece.Shape != null)
            {
                Color baseCol = _skin != null ? _skin.GetColor(_hintPiece.ColorIndex) : new Color(0.45f, 0.95f, 1f, 1f);
                Color ghostCol = Color.Lerp(baseCol, new Color(1.00f, 0.94f, 0.48f, 1f), 0.32f * pulse);
                ghostCol.a = Mathf.Lerp(0.22f, 0.56f, pulse);
                float cellScale = Mathf.Lerp(0.95f, 1.03f, pulse) * CellSize;

                int count = Mathf.Min(_hintPiece.Shape.Cells.Length, MaxPieceCells);
                for (int i = 0; i < count; i++)
                {
                    if (_ghostImages[i] != null && _ghostImages[i].gameObject.activeSelf)
                    {
                        _ghostImages[i].color = ghostCol;
                        _ghostImages[i].rectTransform.sizeDelta = new Vector2(cellScale, cellScale);
                    }
                }

                Color lineCol = new Color(1.00f, 0.90f, 0.36f, Mathf.Lerp(0.18f, 0.42f, pulse));
                for (int i = 0; i < _previewRows.Count; i++)
                {
                    int r = _previewRows[i];
                    if (_rowHighlights[r] != null) _rowHighlights[r].color = lineCol;
                }
                for (int i = 0; i < _previewCols.Count; i++)
                {
                    int c = _previewCols[i];
                    if (_colHighlights[c] != null) _colHighlights[c].color = lineCol;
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

        public int GetOccupiedCellCount()
        {
            int count = 0;
            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    if (_cells[c, r].Occupied) count++;
                }
            }
            return count;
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
            ClearCrossLaserPreview();
            ClearHintPreview();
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
            Color defaultHighlight = _theme != null ? _theme.lineClearHighlightColor : new Color(1f, 0.9f, 0.4f, 0.4f);

            for (int i = 0; i < MaxPieceCells; i++)
            {
                if (_ghostImages[i] != null)
                {
                    _ghostImages[i].rectTransform.sizeDelta = new Vector2(CellSize, CellSize);
                    if (_ghostImages[i].gameObject.activeSelf)
                    {
                        _ghostImages[i].gameObject.SetActive(false);
                    }
                }
            }

            for (int i = 0; i < GridSize; i++)
            {
                if (_rowHighlights[i] != null)
                {
                    _rowHighlights[i].color = defaultHighlight;
                    if (_rowHighlights[i].gameObject.activeSelf)
                    {
                        _rowHighlights[i].gameObject.SetActive(false);
                    }
                }
                if (_colHighlights[i] != null)
                {
                    _colHighlights[i].color = defaultHighlight;
                    if (_colHighlights[i].gameObject.activeSelf)
                    {
                        _colHighlights[i].gameObject.SetActive(false);
                    }
                }
            }
        }

        /// <summary>
        /// Returns true if row 'row' OR column 'col' contains at least 1 occupied cell for Cross Laser ('+').
        /// </summary>
        public bool HasAnyOccupiedInCross(int col, int row)
        {
            if (!IsInBounds(col, row))
            {
                return false;
            }

            for (int c = 0; c < GridSize; c++)
            {
                if (_cells[c, row].Occupied) return true;
            }
            for (int r = 0; r < GridSize; r++)
            {
                if (_cells[col, r].Occupied) return true;
            }
            return false;
        }

        /// <summary>
        /// Finds the highest-value (col, row) target cell for Cross Laser ('+'),
        /// prioritizing rows+columns containing Boss, Countdown Bombs, Ice/Gems, and dense occupied blocks.
        /// </summary>
        public bool TryFindBestCrossLaserCell(out int bestCol, out int bestRow)
        {
            bestCol = 3;
            bestRow = 4;
            float bestScore = 0f;
            bool anyOccupied = false;

            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    int crossWeight = 0;
                    for (int x = 0; x < GridSize; x++)
                    {
                        if (_cells[x, r].Occupied)
                        {
                            anyOccupied = true;
                            crossWeight += ScoreCellForLaser(_cells[x, r]);
                        }
                    }
                    for (int y = 0; y < GridSize; y++)
                    {
                        if (y == r) continue;
                        if (_cells[c, y].Occupied)
                        {
                            anyOccupied = true;
                            crossWeight += ScoreCellForLaser(_cells[c, y]);
                        }
                    }

                    if (crossWeight <= 0)
                    {
                        continue;
                    }

                    float centerBias = 1.0f - (Mathf.Abs(c - 3.5f) + Mathf.Abs(r - 3.5f)) * 0.03f;
                    float occupiedSelfBonus = _cells[c, r].Occupied ? 0.5f : 0f;
                    float total = crossWeight + centerBias + occupiedSelfBonus;
                    if (total > bestScore)
                    {
                        bestScore = total;
                        bestCol = c;
                        bestRow = r;
                    }
                }
            }

            return anyOccupied;
        }

        private static int ScoreCellForLaser(CellState cell)
        {
            if (!cell.Occupied) return 0;
            if (cell.BossHp > 0) return 10;
            if (cell.CountdownMoves > 0) return 8;
            if (cell.IceHits > 0 && cell.HasGem) return 6;
            if (cell.IceHits > 0 || cell.HasGem) return 5;
            if (cell.SpecialType != SpecialBlockType.None) return 5;
            return 2;
        }

        public void ShowCrossLaserPreview(int col, int row)
        {
            if (!_isBuilt || !IsInBounds(col, row))
            {
                return;
            }

            ClearHintPreview();
            ClearPreview();

            _isLaserPreviewActive = true;
            _laserPreviewCol = col;
            _laserPreviewRow = row;

            PositionCrossLaserBeams(col, row);

            if (_laserRowOuterBeam != null) _laserRowOuterBeam.gameObject.SetActive(true);
            if (_laserColOuterBeam != null) _laserColOuterBeam.gameObject.SetActive(true);
            if (_laserRowCoreBeam != null) _laserRowCoreBeam.gameObject.SetActive(true);
            if (_laserColCoreBeam != null) _laserColCoreBeam.gameObject.SetActive(true);
            if (_laserCrosshairRect != null) _laserCrosshairRect.gameObject.SetActive(true);

            TickOverlayPreviewPulse();
        }

        private void PositionCrossLaserBeams(int col, int row)
        {
            float span = GridSize * CellSize + (GridSize - 1) * CellGap + CellGap * 0.4f;
            float outerThick = CellSize * 0.76f;
            float coreThick = CellSize * 0.24f;
            Vector2 cellPos = GetCellLocalPosition(col, row);

            if (_laserRowOuterBeam != null)
            {
                _laserRowOuterBeam.rectTransform.anchoredPosition = new Vector2(0f, cellPos.y);
                _laserRowOuterBeam.rectTransform.sizeDelta = new Vector2(span, outerThick);
            }
            if (_laserColOuterBeam != null)
            {
                _laserColOuterBeam.rectTransform.anchoredPosition = new Vector2(cellPos.x, 0f);
                _laserColOuterBeam.rectTransform.sizeDelta = new Vector2(outerThick, span);
            }
            if (_laserRowCoreBeam != null)
            {
                _laserRowCoreBeam.rectTransform.anchoredPosition = new Vector2(0f, cellPos.y);
                _laserRowCoreBeam.rectTransform.sizeDelta = new Vector2(span, coreThick);
            }
            if (_laserColCoreBeam != null)
            {
                _laserColCoreBeam.rectTransform.anchoredPosition = new Vector2(cellPos.x, 0f);
                _laserColCoreBeam.rectTransform.sizeDelta = new Vector2(coreThick, span);
            }
            if (_laserCrosshairRect != null)
            {
                _laserCrosshairRect.anchoredPosition = cellPos;
                _laserCrosshairRect.sizeDelta = new Vector2(CellSize * 1.06f, CellSize * 1.06f);
            }
        }

        public void ClearCrossLaserPreview()
        {
            if (!_isLaserPreviewActive)
            {
                return;
            }

            _isLaserPreviewActive = false;
            _laserPreviewCol = -1;
            _laserPreviewRow = -1;

            if (_laserRowOuterBeam != null) _laserRowOuterBeam.gameObject.SetActive(false);
            if (_laserColOuterBeam != null) _laserColOuterBeam.gameObject.SetActive(false);
            if (_laserRowCoreBeam != null) _laserRowCoreBeam.gameObject.SetActive(false);
            if (_laserColCoreBeam != null) _laserColCoreBeam.gameObject.SetActive(false);
            if (_laserCrosshairRect != null) _laserCrosshairRect.gameObject.SetActive(false);

            if (boardFrameImage != null && _theme != null)
            {
                boardFrameImage.color = _theme.boardFrameColor;
            }

            ClearPreview();
        }

        /// <summary>
        /// Zero-GC smart placement search across Tray + Hold pieces for the 6-second Idle Auto-Hint.
        /// Prioritizes placements that clear 1+ lines (especially hitting obstacles), then same-color Jelly Merge & tight adjacency.
        /// </summary>
        public bool TryFindBestHintMove(
            BlockSpawner spawner,
            HoldSlotManager holdSlot,
            out DragSourceType bestSource,
            out int bestSlotIndex,
            out BlockPieceInstance bestPiece,
            out int bestCol,
            out int bestRow,
            out int bestLinesCleared)
        {
            bestSource = DragSourceType.TraySlot;
            bestSlotIndex = -1;
            bestPiece = null;
            bestCol = -1;
            bestRow = -1;
            bestLinesCleared = 0;

            ulong boardMask = GetOccupancyBitmask();
            int bestScore = int.MinValue;

            if (spawner != null)
            {
                for (int i = 0; i < BlockSpawner.TraySlotCount; i++)
                {
                    BlockPieceInstance piece = spawner.GetPiece(i);
                    if (piece != null && piece.Shape != null)
                    {
                        EvaluateHintCandidatePiece(
                            boardMask,
                            piece,
                            DragSourceType.TraySlot,
                            i,
                            trayPreferenceBonus: 4,
                            ref bestScore,
                            ref bestSource,
                            ref bestSlotIndex,
                            ref bestPiece,
                            ref bestCol,
                            ref bestRow,
                            ref bestLinesCleared);
                    }
                }
            }

            if (holdSlot != null && holdSlot.HeldPiece != null && holdSlot.HeldPiece.Shape != null)
            {
                EvaluateHintCandidatePiece(
                    boardMask,
                    holdSlot.HeldPiece,
                    DragSourceType.HoldSlot,
                    0,
                    trayPreferenceBonus: 0,
                    ref bestScore,
                    ref bestSource,
                    ref bestSlotIndex,
                    ref bestPiece,
                    ref bestCol,
                    ref bestRow,
                    ref bestLinesCleared);
            }

            return bestPiece != null && bestCol >= 0 && bestRow >= 0;
        }

        private void EvaluateHintCandidatePiece(
            ulong boardMask,
            BlockPieceInstance piece,
            DragSourceType sourceType,
            int slotIndex,
            int trayPreferenceBonus,
            ref int bestScore,
            ref DragSourceType bestSource,
            ref int bestSlotIndex,
            ref BlockPieceInstance bestPiece,
            ref int bestCol,
            ref int bestRow,
            ref int bestLinesCleared)
        {
            BlockShapeData shape = piece.Shape;
            int colsCount = GridSize - shape.Width + 1;
            int rowsCount = GridSize - shape.Height + 1;
            if (colsCount <= 0 || rowsCount <= 0)
            {
                return;
            }

            ulong[] masks = shape.PlacementMasks;
            Vector2Int[] cells = shape.Cells;

            for (int r = 0; r < rowsCount; r++)
            {
                for (int c = 0; c < colsCount; c++)
                {
                    ulong pMask = masks[r * colsCount + c];
                    if ((boardMask & pMask) != 0UL)
                    {
                        continue;
                    }

                    BlockShapeLibrary.SimulatePlaceAndClear(boardMask, pMask, out int linesCleared);
                    int score = linesCleared * 10000 + cells.Length * 10 + trayPreferenceBonus;

                    if (linesCleared > 0)
                    {
                        ulong merged = boardMask | pMask;
                        for (int rr = 0; rr < GridSize; rr++)
                        {
                            if ((merged & BlockShapeLibrary.RowMasks[rr]) == BlockShapeLibrary.RowMasks[rr])
                            {
                                for (int xx = 0; xx < GridSize; xx++)
                                {
                                    if (_cells[xx, rr].IsObstacle) score += 450;
                                }
                            }
                        }
                        for (int cc = 0; cc < GridSize; cc++)
                        {
                            if ((merged & BlockShapeLibrary.ColMasks[cc]) == BlockShapeLibrary.ColMasks[cc])
                            {
                                for (int yy = 0; yy < GridSize; yy++)
                                {
                                    if (_cells[cc, yy].IsObstacle) score += 450;
                                }
                            }
                        }
                    }

                    for (int k = 0; k < cells.Length; k++)
                    {
                        int cx = c + cells[k].x;
                        int cy = r + cells[k].y;
                        score += ScoreHintNeighbor(cx + 1, cy, piece.ColorIndex);
                        score += ScoreHintNeighbor(cx - 1, cy, piece.ColorIndex);
                        score += ScoreHintNeighbor(cx, cy + 1, piece.ColorIndex);
                        score += ScoreHintNeighbor(cx, cy - 1, piece.ColorIndex);
                    }

                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestSource = sourceType;
                        bestSlotIndex = slotIndex;
                        bestPiece = piece;
                        bestCol = c;
                        bestRow = r;
                        bestLinesCleared = linesCleared;
                    }
                }
            }
        }

        private int ScoreHintNeighbor(int nx, int ny, int pieceColorIndex)
        {
            if (!IsInBounds(nx, ny))
            {
                return 4;
            }
            if (!_cells[nx, ny].Occupied)
            {
                return 0;
            }
            if (!_cells[nx, ny].IsObstacle && _cells[nx, ny].ColorIndex == pieceColorIndex)
            {
                return 38;
            }
            if (_cells[nx, ny].IsObstacle)
            {
                return 28;
            }
            return 18;
        }

        public void ShowHintPreview(BlockPieceInstance piece, int originCol, int originRow)
        {
            if (!_isBuilt || _isLaserPreviewActive || piece == null || piece.Shape == null || !CanPlace(piece.Shape, originCol, originRow))
            {
                return;
            }

            ClearPreview();

            _isHintPreviewActive = true;
            _hintPiece = piece;
            _hintOriginCol = originCol;
            _hintOriginRow = originRow;
            _overlayPulseTimer = 0f;

            Vector2Int[] cells = piece.Shape.Cells;
            for (int i = 0; i < cells.Length && i < MaxPieceCells; i++)
            {
                int c = originCol + cells[i].x;
                int r = originRow + cells[i].y;
                Image img = _ghostImages[i];
                if (img != null)
                {
                    img.rectTransform.anchoredPosition = GetCellLocalPosition(c, r);
                    img.rectTransform.sizeDelta = new Vector2(CellSize, CellSize);
                    img.gameObject.SetActive(true);
                }
            }

            FindPotentialCompletedLines(piece.Shape, originCol, originRow, _previewRows, _previewCols);
            for (int i = 0; i < _previewRows.Count; i++)
            {
                if (_rowHighlights[_previewRows[i]] != null)
                {
                    _rowHighlights[_previewRows[i]].gameObject.SetActive(true);
                }
            }
            for (int i = 0; i < _previewCols.Count; i++)
            {
                if (_colHighlights[_previewCols[i]] != null)
                {
                    _colHighlights[_previewCols[i]].gameObject.SetActive(true);
                }
            }

            TickOverlayPreviewPulse();
        }

        public void ClearHintPreview()
        {
            if (!_isHintPreviewActive)
            {
                return;
            }

            _isHintPreviewActive = false;
            _hintPiece = null;
            _hintOriginCol = -1;
            _hintOriginRow = -1;
            ClearPreview();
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

            Vector2Int[] cells = piece.Shape.Cells;

            for (int i = 0; i < cells.Length; i++)
            {
                int c = originCol + cells[i].x;
                int r = originRow + cells[i].y;

                BlockCellVisual visual = _cellVisualPool.Get(blocksLayer);
                visual.Configure(_skin, _theme, piece.ColorIndex, SpecialBlockType.None, 0, false, 0, GetCellLocalPosition(c, r), CellSize);
                visual.PlayPlaceBounce(_skin);
                TrackAnimation(visual);

                _cells[c, r] = new CellState
                {
                    Occupied = true,
                    ColorIndex = piece.ColorIndex,
                    SpecialType = SpecialBlockType.None,
                    IceHits = 0,
                    HasGem = false,
                    CountdownMoves = 0,
                    Visual = visual
                };

                outPlacedCells.Add(new Vector2Int(c, r));
            }

            RefreshJellyConnectors();
        }

        public void PlacePresetCell(int col, int row, int colorIndex, bool hasGem, int iceHits, int countdownMoves, int bossHp = 0)
        {
            if (!IsInBounds(col, row))
            {
                return;
            }

            if (_cells[col, row].Occupied && _cells[col, row].Visual != null)
            {
                _cells[col, row].Visual.CancelAnimation();
                ReleaseVisualToPool(_cells[col, row].Visual);
            }

            int clampedBossHp = Mathf.Max(0, bossHp);
            int clampedIce = clampedBossHp > 0 ? 0 : Mathf.Clamp(iceHits, 0, 2);
            int clampedCd = clampedBossHp > 0 ? 0 : Mathf.Max(0, countdownMoves);
            bool effectiveGem = clampedBossHp > 0 ? false : hasGem;

            BlockCellVisual visual = _cellVisualPool.Get(blocksLayer);
            visual.Configure(
                _skin,
                _theme,
                colorIndex,
                SpecialBlockType.None,
                clampedIce,
                effectiveGem,
                clampedCd,
                GetCellLocalPosition(col, row),
                CellSize,
                clampedBossHp,
                _obstacleSprites);

            _cells[col, row] = new CellState
            {
                Occupied = true,
                ColorIndex = colorIndex,
                SpecialType = SpecialBlockType.None,
                IceHits = clampedIce,
                HasGem = effectiveGem,
                CountdownMoves = clampedCd,
                BossHp = clampedBossHp,
                Visual = visual
            };

            RefreshJellyConnectors();
        }

        public bool HasAliveBoss()
        {
            return GetBossHp() > 0;
        }

        public int GetBossHp()
        {
            int totalHp = 0;
            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    if (_cells[c, r].Occupied && _cells[c, r].BossHp > 0)
                    {
                        totalHp += _cells[c, r].BossHp;
                    }
                }
            }
            return totalHp;
        }

        public bool TryFindBossCell(out Vector2Int bossCell)
        {
            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    if (_cells[c, r].Occupied && _cells[c, r].BossHp > 0)
                    {
                        bossCell = new Vector2Int(c, r);
                        return true;
                    }
                }
            }
            bossCell = new Vector2Int(-1, -1);
            return false;
        }

        /// <summary>
        /// Advances the Mischievous Jelly Cat Mini-Boss after a player move where it wasn't hit:
        /// hops 1 cell orthogonally into an adjacent empty cell with a bounce tween, and every 3rd move
        /// lightly frosts (1-hit Ice) the vacated cell behind it.
        /// </summary>
        public bool TryAdvanceBossAfterMove(out Vector2Int fromCell, out Vector2Int toCell, out bool leftFrost)
        {
            fromCell = new Vector2Int(-1, -1);
            toCell = new Vector2Int(-1, -1);
            leftFrost = false;

            if (!TryFindBossCell(out Vector2Int cur))
            {
                return false;
            }

            _bossHopCandidates.Clear();
            TryAddEmptyBossNeighbor(cur.x + 1, cur.y);
            TryAddEmptyBossNeighbor(cur.x - 1, cur.y);
            TryAddEmptyBossNeighbor(cur.x, cur.y + 1);
            TryAddEmptyBossNeighbor(cur.x, cur.y - 1);

            if (_bossHopCandidates.Count == 0)
            {
                return false;
            }

            Vector2Int dest = _bossHopCandidates[UnityEngine.Random.Range(0, _bossHopCandidates.Count)];
            CellState bossState = _cells[cur.x, cur.y];
            _cells[cur.x, cur.y] = default;
            _cells[dest.x, dest.y] = bossState;

            if (bossState.Visual != null)
            {
                Vector2 fromLocal = GetCellLocalPosition(cur.x, cur.y);
                Vector2 toLocal = GetCellLocalPosition(dest.x, dest.y);
                bossState.Visual.PlayMoveTween(fromLocal, toLocal, 0.22f, CellSize * 0.34f, _skin, gravityEase: false);
                TrackAnimation(bossState.Visual);
            }

            _bossMoveCounter++;
            if (_bossMoveCounter % 3 == 0 && !_cells[cur.x, cur.y].Occupied)
            {
                PlacePresetCell(cur.x, cur.y, colorIndex: 4, hasGem: false, iceHits: 1, countdownMoves: 0, bossHp: 0);
                leftFrost = true;
            }
            else
            {
                RefreshJellyConnectors();
            }

            fromCell = cur;
            toCell = dest;
            return true;
        }

        private void TryAddEmptyBossNeighbor(int col, int row)
        {
            if (IsInBounds(col, row) && !_cells[col, row].Occupied)
            {
                _bossHopCandidates.Add(new Vector2Int(col, row));
            }
        }

        /// <summary>
        /// Gravity Cascade Mode: drops every occupied block downward into empty spaces below
        /// with smooth gravity-accelerated tweens. Returns total number of blocks that fell.
        /// </summary>
        public int ApplyGravityDownward()
        {
            int movedCount = 0;

            for (int c = 0; c < GridSize; c++)
            {
                int writeRow = 0;
                for (int r = 0; r < GridSize; r++)
                {
                    if (!_cells[c, r].Occupied)
                    {
                        continue;
                    }

                    if (r != writeRow)
                    {
                        CellState st = _cells[c, r];
                        _cells[c, r] = default;
                        _cells[c, writeRow] = st;

                        if (st.Visual != null)
                        {
                            Vector2 fromLocal = GetCellLocalPosition(c, r);
                            Vector2 toLocal = GetCellLocalPosition(c, writeRow);
                            float dur = Mathf.Clamp(0.13f + (r - writeRow) * 0.024f, 0.13f, 0.28f);
                            st.Visual.PlayMoveTween(fromLocal, toLocal, dur, 0f, _skin, gravityEase: true);
                            TrackAnimation(st.Visual);
                        }

                        movedCount++;
                    }

                    writeRow++;
                }
            }

            if (movedCount > 0)
            {
                RefreshJellyConnectors();
            }

            return movedCount;
        }

        public int CountRemainingIce()
        {
            int count = 0;
            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    if (_cells[c, r].Occupied && _cells[c, r].IceHits > 0)
                    {
                        count++;
                    }
                }
            }
            return count;
        }

        public int CountRemainingGems()
        {
            int count = 0;
            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    if (_cells[c, r].Occupied && _cells[c, r].HasGem)
                    {
                        count++;
                    }
                }
            }
            return count;
        }

        /// <summary>
        /// Decrements all active Countdown Bombs by 1 move; returns true if any bomb reached 0 (exploded).
        /// </summary>
        public bool TickCountdownBombs(List<Vector2Int> outExplodedCells)
        {
            outExplodedCells?.Clear();
            bool anyExploded = false;

            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    if (!_cells[c, r].Occupied || _cells[c, r].CountdownMoves <= 0)
                    {
                        continue;
                    }

                    CellState st = _cells[c, r];
                    st.CountdownMoves--;
                    _cells[c, r] = st;

                    if (st.Visual != null)
                    {
                        st.Visual.ApplyAppearance(_skin, _theme, st.ColorIndex, st.SpecialType, st.IceHits, st.HasGem, Mathf.Max(0, st.CountdownMoves), st.BossHp, _obstacleSprites);
                        if (st.CountdownMoves <= 3)
                        {
                            st.Visual.PlayPlaceBounce(_skin);
                            TrackAnimation(st.Visual);
                        }
                    }

                    if (st.CountdownMoves <= 0)
                    {
                        anyExploded = true;
                        outExplodedCells?.Add(new Vector2Int(c, r));
                    }
                }
            }

            return anyExploded;
        }

        public bool TryScreenPointToCell(Vector2 screenPosition, Camera uiCamera, out int col, out int row)
        {
            col = -1;
            row = -1;
            if (gridAreaRect == null || CellStep <= 0.01f)
            {
                return false;
            }

            if (_cachedCanvas == null)
            {
                _cachedCanvas = gridAreaRect.GetComponentInParent<Canvas>();
            }

            Camera effectiveCam = (_cachedCanvas != null && _cachedCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
                ? null
                : (uiCamera != null ? uiCamera : (_cachedCanvas != null ? _cachedCanvas.worldCamera : null));

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(gridAreaRect, screenPosition, effectiveCam, out Vector2 localPt))
            {
                return false;
            }

            if (!gridAreaRect.rect.Contains(localPt))
            {
                return false;
            }

            int c = Mathf.RoundToInt(localPt.x / CellStep + 3.5f);
            int r = Mathf.RoundToInt(localPt.y / CellStep + 3.5f);
            if (!IsInBounds(c, r))
            {
                return false;
            }

            col = c;
            row = r;
            return true;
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
            ClearCells(cellsToClear, extraBurstPerCell, out _);
        }

        public void ClearCells(IReadOnlyCollection<Vector2Int> cellsToClear, int extraBurstPerCell, out CellClearSummary summary)
        {
            summary = default;

            foreach (Vector2Int pos in cellsToClear)
            {
                if (!IsInBounds(pos.x, pos.y) || !_cells[pos.x, pos.y].Occupied)
                {
                    continue;
                }

                CellState state = _cells[pos.x, pos.y];
                Vector2 worldPos = GetCellWorldPosition(pos.x, pos.y);

                // Mischievous Jelly Cat Mini-Boss: takes 1 damage per clear hit; defeated when HP reaches 0
                if (state.BossHp > 0)
                {
                    state.BossHp--;
                    summary.BossHits++;
                    summary.LastBossHitCell = pos;

                    if (state.BossHp > 0)
                    {
                        _cells[pos.x, pos.y] = state;
                        if (state.Visual != null)
                        {
                            state.Visual.ApplyAppearance(_skin, _theme, state.ColorIndex, state.SpecialType, state.IceHits, state.HasGem, state.CountdownMoves, state.BossHp, _obstacleSprites);
                            state.Visual.PlayPlaceBounce(_skin);
                            TrackAnimation(state.Visual);
                        }
                        OnCellBurstRequested?.Invoke(worldPos, new Color(1.00f, 0.36f, 0.78f, 1f), 10);
                        continue;
                    }

                    summary.BossDefeated = true;
                    OnCellBurstRequested?.Invoke(worldPos, new Color(1.00f, 0.84f, 0.25f, 1f), 18);
                }

                // 2-hit Ice: first clear cracks the ice; block remains until cleared a 2nd time
                if (state.IceHits >= 2)
                {
                    state.IceHits = 1;
                    _cells[pos.x, pos.y] = state;
                    summary.IceCracked++;

                    if (state.Visual != null)
                    {
                        state.Visual.ApplyAppearance(_skin, _theme, state.ColorIndex, state.SpecialType, state.IceHits, state.HasGem, state.CountdownMoves, state.BossHp, _obstacleSprites);
                        state.Visual.PlayPlaceBounce(_skin);
                        TrackAnimation(state.Visual);
                    }

                    OnCellBurstRequested?.Invoke(worldPos, new Color(0.76f, 0.94f, 1.00f, 1f), 7);
                    continue;
                }

                // Destroy cell cleanly
                _cells[pos.x, pos.y] = default;
                summary.BlocksDestroyed++;
                if (state.IceHits == 1) summary.IceBroken++;
                if (state.HasGem) summary.GemsCollected++;
                if (state.CountdownMoves > 0) summary.CountdownBombsDefused++;

                Color color = _skin != null ? _skin.GetColor(state.ColorIndex) : Color.white;
                int burstCount = (state.SpecialType != SpecialBlockType.None ? 10 : 4) + Mathf.Max(0, extraBurstPerCell);
                OnCellBurstRequested?.Invoke(worldPos, color, burstCount);

                if (state.HasGem)
                {
                    OnCellBurstRequested?.Invoke(worldPos, new Color(0.50f, 0.96f, 1.00f, 1f), 6);
                }

                if (state.Visual != null)
                {
                    state.Visual.PlayClearPop(_skin, ReleaseVisualToPool);
                    TrackAnimation(state.Visual);
                }
            }

            RefreshJellyConnectors();
        }

        public void SpawnSpecialBlock(int col, int row, int colorIndex, SpecialBlockType specialType)
        {
            if (!IsInBounds(col, row) || specialType == SpecialBlockType.None)
            {
                return;
            }

            // Do not overwrite an intact cracked Ice block that survived this clear
            if (_cells[col, row].Occupied && _cells[col, row].IceHits > 0)
            {
                return;
            }

            if (_cells[col, row].Occupied && _cells[col, row].Visual != null)
            {
                ReleaseVisualToPool(_cells[col, row].Visual);
            }

            BlockCellVisual visual = _cellVisualPool.Get(blocksLayer);
            visual.Configure(_skin, _theme, colorIndex, specialType, 0, false, 0, GetCellLocalPosition(col, row), CellSize);
            visual.PlayPlaceBounce(_skin);
            TrackAnimation(visual);

            _cells[col, row] = new CellState
            {
                Occupied = true,
                ColorIndex = colorIndex,
                SpecialType = specialType,
                IceHits = 0,
                HasGem = false,
                CountdownMoves = 0,
                Visual = visual
            };

            Color burstColor = specialType == SpecialBlockType.Bomb
                ? (_skin != null ? _skin.bombGlowColor : new Color(1f, 0.45f, 0.2f, 1f))
                : (_skin != null ? _skin.lightningGlowColor : new Color(0.45f, 0.92f, 1f, 1f));
            OnCellBurstRequested?.Invoke(GetCellWorldPosition(col, row), burstColor, 10);
            RefreshJellyConnectors();
        }

        public void ResetBoard()
        {
            _bossMoveCounter = 0;
            ClearCrossLaserPreview();
            ClearHintPreview();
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

            RefreshJellyConnectors();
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

        private void OnDestroy()
        {
            for (int i = 0; i < _proceduralSprites.Count; i++)
            {
                if (_proceduralSprites[i] != null) Destroy(_proceduralSprites[i]);
            }
            for (int i = 0; i < _proceduralTextures.Count; i++)
            {
                if (_proceduralTextures[i] != null) Destroy(_proceduralTextures[i]);
            }
            _proceduralSprites.Clear();
            _proceduralTextures.Clear();
        }

        private Sprite RegisterProceduralSprite(Texture2D tex)
        {
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            _proceduralTextures.Add(tex);
            _proceduralSprites.Add(sp);
            return sp;
        }

        private static float RoundedBoxSdf(float nx, float ny, float halfExtent, float radius)
        {
            float bx = Mathf.Abs(nx - 0.5f) - (halfExtent - radius);
            float by = Mathf.Abs(ny - 0.5f) - (halfExtent - radius);
            return Mathf.Sqrt(Mathf.Max(bx, 0f) * Mathf.Max(bx, 0f) + Mathf.Max(by, 0f) * Mathf.Max(by, 0f)) - radius;
        }

        private static float SegmentDist(float px, float py, float ax, float ay, float bx, float by)
        {
            float vx = bx - ax, vy = by - ay;
            float wx = px - ax, wy = py - ay;
            float lenSq = vx * vx + vy * vy;
            float t = lenSq > 1e-6f ? Mathf.Clamp01((wx * vx + wy * vy) / lenSq) : 0f;
            float cx = ax + vx * t, cy = ay + vy * t;
            return Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
        }

        /// <summary>
        /// Synthesizes all universal 128x128 procedural obstacle sprites once at startup
        /// (Ice 2-hit & 1-hit, Ice+Gem frost frames, Obsidian Gem Pedestal, Hazard-Steel Bomb, and Cat-Boss).
        /// </summary>
        private void BuildProceduralObstacleSprites()
        {
            _obstacleSprites = new ObstacleSpriteSet
            {
                BossSprite = BuildProceduralCatBossSprite(),
                IceIntactSprite = BuildIceCrystalSprite(cracked: false),
                IceCrackedSprite = BuildIceCrystalSprite(cracked: true),
                IceComboFrameIntactSprite = BuildIceComboFrameSprite(cracked: false),
                IceComboFrameCrackedSprite = BuildIceComboFrameSprite(cracked: true),
                GemPedestalSprite = BuildGemPedestalSprite(),
                CountdownBombSprite = BuildCountdownBombSprite(urgent: false),
                CountdownBombUrgentSprite = BuildCountdownBombSprite(urgent: true)
            };
        }

        private Sprite BuildIceCrystalSprite(bool cracked)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            Color topCol = cracked ? new Color(0.28f, 0.58f, 0.78f, 1f) : new Color(0.56f, 0.93f, 1.00f, 1f);
            Color botCol = cracked ? new Color(0.14f, 0.34f, 0.52f, 1f) : new Color(0.24f, 0.70f, 0.94f, 1f);
            Color rimCol = cracked ? new Color(0.72f, 0.90f, 0.98f, 1f) : new Color(0.95f, 0.99f, 1.00f, 1f);
            Color darkEdge = cracked ? new Color(0.08f, 0.18f, 0.30f, 1f) : new Color(0.14f, 0.44f, 0.68f, 1f);
            Color crackDark = new Color(0.07f, 0.17f, 0.28f, 1f);
            Color crackGleam = new Color(0.84f, 0.96f, 1.00f, 0.85f);

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size;
                    float sdf = RoundedBoxSdf(nx, ny, 0.46f, 0.12f);
                    if (sdf > 0.012f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float aa = Mathf.Clamp01((0.012f - sdf) / 0.018f);
                    Color c = Color.Lerp(botCol, topCol, ny);

                    // Crisp faceted diagonal crystal bands
                    float diag = nx + ny;
                    if (!cracked)
                    {
                        if (diag > 1.08f && diag < 1.24f) c = Color.Lerp(c, Color.white, 0.48f);
                        else if (diag > 1.30f && diag < 1.36f) c = Color.Lerp(c, Color.white, 0.36f);
                        else if (diag < 0.78f) c = Color.Lerp(c, darkEdge, 0.20f);
                    }
                    else
                    {
                        if (diag > 1.15f && diag < 1.26f) c = Color.Lerp(c, rimCol, 0.22f);
                    }

                    // Thick snow-white crystal bevel rim (brighter top/left, deeper bottom/right)
                    if (sdf > -0.065f)
                    {
                        float rimT = Mathf.Clamp01((sdf + 0.065f) / 0.055f);
                        bool topLeft = (ny > 0.5f || nx < 0.5f) && (ny - nx > -0.35f);
                        c = Color.Lerp(c, topLeft ? rimCol : darkEdge, rimT * (cracked ? 0.65f : 0.85f));
                    }

                    // Sharp inner crystal outline
                    if (sdf > -0.018f)
                    {
                        c = Color.Lerp(c, darkEdge, 0.55f);
                    }

                    // Sharp branching fracture lines for 1-hit Cracked Ice
                    if (cracked)
                    {
                        float dCrack = Mathf.Min(
                            SegmentDist(nx, ny, 0.14f, 0.84f, 0.44f, 0.54f),
                            Mathf.Min(
                                SegmentDist(nx, ny, 0.44f, 0.54f, 0.58f, 0.48f),
                                Mathf.Min(
                                    SegmentDist(nx, ny, 0.58f, 0.48f, 0.86f, 0.18f),
                                    Mathf.Min(
                                        SegmentDist(nx, ny, 0.44f, 0.54f, 0.26f, 0.24f),
                                        Mathf.Min(
                                            SegmentDist(nx, ny, 0.58f, 0.48f, 0.78f, 0.72f),
                                            SegmentDist(nx, ny, 0.34f, 0.64f, 0.52f, 0.82f))))));
                        if (dCrack < 0.020f)
                        {
                            c = Color.Lerp(crackDark, c, Mathf.Clamp01((dCrack - 0.008f) / 0.012f));
                        }
                        else if (dCrack < 0.032f && ny > 0.2f)
                        {
                            c = Color.Lerp(c, crackGleam, 0.45f);
                        }
                    }

                    c.a = aa;
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            return RegisterProceduralSprite(tex);
        }

        private Sprite BuildIceComboFrameSprite(bool cracked)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            Color frostBorder = cracked ? new Color(0.56f, 0.84f, 0.96f, 0.88f) : new Color(0.84f, 0.97f, 1.00f, 0.92f);
            Color frostTint = cracked ? new Color(0.45f, 0.78f, 0.94f, 0.20f) : new Color(0.68f, 0.95f, 1.00f, 0.28f);
            Color crackDark = new Color(0.08f, 0.20f, 0.34f, 0.95f);

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size;
                    float sdf = RoundedBoxSdf(nx, ny, 0.46f, 0.12f);
                    if (sdf > 0.010f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float aa = Mathf.Clamp01((0.010f - sdf) / 0.016f);
                    Color c = frostTint;

                    // Crisp frost frame rim keeping center clear so the Gem shines brightly
                    if (sdf > -0.090f)
                    {
                        float rim = Mathf.Clamp01((sdf + 0.090f) / 0.060f);
                        c = Color.Lerp(frostTint, frostBorder, rim);
                    }

                    // Diagonal frost glint across corner
                    float diag = nx + ny;
                    if (!cracked && diag > 1.24f && diag < 1.34f)
                    {
                        c = Color.Lerp(c, new Color(1f, 1f, 1f, 0.72f), 0.65f);
                    }

                    if (cracked)
                    {
                        float dCrack = Mathf.Min(
                            SegmentDist(nx, ny, 0.12f, 0.86f, 0.36f, 0.64f),
                            Mathf.Min(
                                SegmentDist(nx, ny, 0.88f, 0.16f, 0.66f, 0.38f),
                                Mathf.Min(
                                    SegmentDist(nx, ny, 0.16f, 0.22f, 0.34f, 0.38f),
                                    SegmentDist(nx, ny, 0.82f, 0.78f, 0.64f, 0.64f))));
                        if (dCrack < 0.019f)
                        {
                            c = crackDark;
                        }
                    }

                    c.a *= aa;
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            return RegisterProceduralSprite(tex);
        }

        private Sprite BuildGemPedestalSprite()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            Color obsidianTop = new Color(0.18f, 0.23f, 0.38f, 1f);   // ~#2E3B61
            Color obsidianMid = new Color(0.137f, 0.176f, 0.294f, 1f); // #232D4B
            Color obsidianDeep = new Color(0.08f, 0.11f, 0.20f, 1f);
            Color goldBright = new Color(1.00f, 0.84f, 0.30f, 1f);
            Color goldAmber = new Color(0.84f, 0.56f, 0.14f, 1f);

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size;
                    float sdf = RoundedBoxSdf(nx, ny, 0.46f, 0.12f);
                    if (sdf > 0.012f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float aa = Mathf.Clamp01((0.012f - sdf) / 0.018f);
                    Color c = Color.Lerp(obsidianDeep, obsidianTop, ny);

                    // Dark central recess so the glowing Gem pops with maximum contrast
                    float innerSdf = RoundedBoxSdf(nx, ny, 0.33f, 0.07f);
                    if (innerSdf < 0f)
                    {
                        c = Color.Lerp(obsidianDeep, obsidianMid, 0.55f * ny);
                    }
                    // Crisp gold/amber inner bezel frame surrounding the recess
                    else if (innerSdf < 0.052f)
                    {
                        float goldGrad = Mathf.Clamp01((ny + (1f - nx)) * 0.5f);
                        c = Color.Lerp(goldAmber, goldBright, goldGrad);
                    }
                    // Outer dark slate bevel
                    else if (sdf > -0.028f)
                    {
                        c = Color.Lerp(c, obsidianDeep, 0.65f);
                    }

                    c.a = aa;
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            return RegisterProceduralSprite(tex);
        }

        private Sprite BuildCountdownBombSprite(bool urgent)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            Color steelTop = urgent ? new Color(0.28f, 0.13f, 0.18f, 1f) : new Color(0.19f, 0.15f, 0.24f, 1f);
            Color steelBot = new Color(0.11f, 0.08f, 0.15f, 1f); // ~#1C1426 / #241C2E charcoal
            Color trimWarn = urgent ? new Color(1.00f, 0.18f, 0.24f, 1f) : new Color(1.00f, 0.40f, 0.16f, 1f);
            Color trimDark = new Color(0.08f, 0.06f, 0.11f, 1f);
            Color steelRim = urgent ? new Color(1.00f, 0.34f, 0.36f, 1f) : new Color(0.42f, 0.36f, 0.50f, 1f);

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size;
                    float sdf = RoundedBoxSdf(nx, ny, 0.46f, 0.12f);
                    if (sdf > 0.012f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float aa = Mathf.Clamp01((0.012f - sdf) / 0.018f);
                    Color c = Color.Lerp(steelBot, steelTop, ny);

                    // Diagonal hazard warning trim along the outer frame corners
                    if (sdf > -0.095f)
                    {
                        bool inCorner = (Mathf.Abs(nx - 0.5f) > 0.22f && Mathf.Abs(ny - 0.5f) > 0.22f);
                        if (inCorner)
                        {
                            float stripe = Mathf.Repeat((nx + ny) * 9.5f, 1f);
                            c = stripe < 0.52f ? trimWarn : trimDark;
                        }
                        else if (sdf > -0.042f)
                        {
                            c = Color.Lerp(c, urgent ? trimWarn : steelRim, 0.65f);
                        }
                    }

                    // Subtle metallic ring framing the center countdown badge
                    float centerDist = Mathf.Sqrt((nx - 0.5f) * (nx - 0.5f) + (ny - 0.5f) * (ny - 0.5f));
                    if (centerDist > 0.29f && centerDist < 0.34f)
                    {
                        c = Color.Lerp(c, trimWarn, urgent ? 0.85f : 0.55f);
                    }

                    c.a = aa;
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            return RegisterProceduralSprite(tex);
        }

        /// <summary>
        /// Synthesizes an expressive 128x128 procedural Mischievous Jelly Cat Mini-Boss sprite once at startup.
        /// </summary>
        private Sprite BuildProceduralCatBossSprite()
        {
            const int size = 128;
            var bossTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            Color bodyMain = new Color(0.76f, 0.20f, 0.64f, 1f);
            Color bodyLight = new Color(0.95f, 0.44f, 0.84f, 1f);
            Color bodyDark = new Color(0.46f, 0.09f, 0.42f, 1f);
            Color earInner = new Color(1.00f, 0.64f, 0.82f, 1f);
            Color crownGold = new Color(1.00f, 0.84f, 0.18f, 1f);
            Color eyeGold = new Color(1.00f, 0.90f, 0.28f, 1f);
            Color darkInk = new Color(0.14f, 0.06f, 0.20f, 1f);
            Color cheekPink = new Color(1.00f, 0.48f, 0.68f, 0.85f);

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size; // 0 bottom .. 1 top
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size; // 0 left .. 1 right
                    Color c = Color.clear;

                    // Rounded square jelly base
                    float bx = Mathf.Abs(nx - 0.5f) - 0.34f;
                    float by = Mathf.Abs(ny - 0.44f) - 0.29f;
                    float roundedDist = Mathf.Sqrt(Mathf.Max(bx, 0f) * Mathf.Max(bx, 0f) + Mathf.Max(by, 0f) * Mathf.Max(by, 0f)) - 0.12f;

                    // Pointy cat ears (left & right triangles above head)
                    bool inLeftEar = PointInTriangle(nx, ny, 0.11f, 0.62f, 0.20f, 0.94f, 0.40f, 0.72f);
                    bool inRightEar = PointInTriangle(nx, ny, 0.89f, 0.62f, 0.80f, 0.94f, 0.60f, 0.72f);
                    bool inLeftInner = PointInTriangle(nx, ny, 0.17f, 0.68f, 0.22f, 0.87f, 0.34f, 0.73f);
                    bool inRightInner = PointInTriangle(nx, ny, 0.83f, 0.68f, 0.78f, 0.87f, 0.66f, 0.73f);

                    if (roundedDist <= 0f || inLeftEar || inRightEar)
                    {
                        float grad = Mathf.Clamp01((ny - 0.15f) / 0.70f);
                        c = Color.Lerp(bodyDark, bodyMain, grad);
                        if (roundedDist > -0.045f && !inLeftEar && !inRightEar)
                        {
                            c = Color.Lerp(c, bodyDark, 0.45f);
                        }
                        // Glossy top-left jelly highlight
                        float hdx = (nx - 0.34f) / 0.18f;
                        float hdy = (ny - 0.66f) / 0.08f;
                        if (hdx * hdx + hdy * hdy < 1f)
                        {
                            c = Color.Lerp(c, bodyLight, 0.65f);
                        }
                    }

                    if (inLeftInner || inRightInner)
                    {
                        c = earInner;
                    }

                    // Mini royal gold crown between ears
                    bool inCrown = (ny >= 0.74f && ny <= 0.88f && nx >= 0.38f && nx <= 0.62f)
                        && (ny <= 0.79f
                            || PointInTriangle(nx, ny, 0.38f, 0.79f, 0.41f, 0.89f, 0.46f, 0.79f)
                            || PointInTriangle(nx, ny, 0.45f, 0.79f, 0.50f, 0.92f, 0.55f, 0.79f)
                            || PointInTriangle(nx, ny, 0.54f, 0.79f, 0.59f, 0.89f, 0.62f, 0.79f));
                    if (inCrown)
                    {
                        c = crownGold;
                    }

                    // Rosy cheeks
                    if (DistSq(nx, ny, 0.24f, 0.36f) < 0.0042f || DistSq(nx, ny, 0.76f, 0.36f) < 0.0042f)
                    {
                        c = Color.Lerp(c, cheekPink, 0.65f);
                    }

                    // Expressive mischievous eyes (golden irises + dark vertical slit pupils + shine)
                    bool inLeftEye = DistSq((nx - 0.33f) * 1.0f, (ny - 0.48f) * 1.05f, 0f, 0f) < 0.0090f;
                    bool inRightEye = DistSq((nx - 0.67f) * 1.0f, (ny - 0.48f) * 1.05f, 0f, 0f) < 0.0090f;
                    if (inLeftEye || inRightEye)
                    {
                        // Mischievous angled brow clipping top of eyes
                        bool leftBrow = nx < 0.5f && ny > 0.54f - (nx - 0.25f) * 0.32f;
                        bool rightBrow = nx > 0.5f && ny > 0.54f - (0.75f - nx) * 0.32f;
                        if (leftBrow || rightBrow)
                        {
                            c = darkInk;
                        }
                        else
                        {
                            c = eyeGold;
                            float ex = inLeftEye ? 0.34f : 0.66f;
                            if (Mathf.Abs(nx - ex) < 0.026f && Mathf.Abs(ny - 0.47f) < 0.068f)
                            {
                                c = darkInk;
                            }
                            if (DistSq(nx, ny, ex - 0.025f, 0.505f) < 0.00055f)
                            {
                                c = Color.white;
                            }
                        }
                    }

                    // Cute pink triangle nose
                    if (PointInTriangle(nx, ny, 0.46f, 0.39f, 0.54f, 0.39f, 0.50f, 0.34f))
                    {
                        c = earInner;
                    }

                    // Mischievous cat 'w' grin
                    float m1 = Mathf.Abs(Mathf.Sqrt(DistSq(nx, ny, 0.44f, 0.32f)) - 0.055f);
                    float m2 = Mathf.Abs(Mathf.Sqrt(DistSq(nx, ny, 0.56f, 0.32f)) - 0.055f);
                    if (ny < 0.33f && ((nx >= 0.38f && nx <= 0.505f && m1 < 0.014f) || (nx >= 0.495f && nx <= 0.62f && m2 < 0.014f)))
                    {
                        c = darkInk;
                    }

                    // Cute white whiskers on both sides
                    bool whiskerL = nx >= 0.09f && nx <= 0.23f && (Mathf.Abs(ny - 0.40f) < 0.011f || Mathf.Abs(ny - 0.32f) < 0.011f);
                    bool whiskerR = nx >= 0.77f && nx <= 0.91f && (Mathf.Abs(ny - 0.40f) < 0.011f || Mathf.Abs(ny - 0.32f) < 0.011f);
                    if ((whiskerL || whiskerR) && c.a > 0.2f)
                    {
                        c = new Color(1f, 0.95f, 1f, 0.92f);
                    }

                    pixels[y * size + x] = c;
                }
            }

            bossTexture.SetPixels(pixels);
            return RegisterProceduralSprite(bossTexture);
        }

        private static float DistSq(float x1, float y1, float x2, float y2)
        {
            float dx = x1 - x2;
            float dy = y1 - y2;
            return dx * dx + dy * dy;
        }

        private static bool PointInTriangle(float px, float py, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float d1 = (px - bx) * (ay - by) - (ax - bx) * (py - by);
            float d2 = (px - cx) * (by - cy) - (bx - cx) * (py - cy);
            float d3 = (px - ax) * (cy - ay) - (cx - ax) * (py - ay);
            bool hasNeg = (d1 < 0f) || (d2 < 0f) || (d3 < 0f);
            bool hasPos = (d1 > 0f) || (d2 > 0f) || (d3 > 0f);
            return !(hasNeg && hasPos);
        }
    }
}
