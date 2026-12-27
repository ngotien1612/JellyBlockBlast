using UnityEngine;
using UnityEngine.UI;
using JellyBlockBlast.Data;

namespace JellyBlockBlast.Core
{
    /// <summary>
    /// Zero-GC reusable view that displays any polyomino piece (up to 9 cells) in tray, hold slot, or drag layer.
    /// </summary>
    public class PiecePreviewView : MonoBehaviour
    {
        private const int MaxCells = 9;

        public RectTransform RectTransform;
        private readonly Image[] _cellImages = new Image[MaxCells];
        private bool _built;

        public void EnsureBuilt()
        {
            if (_built)
            {
                return;
            }

            RectTransform = GetComponent<RectTransform>();
            if (RectTransform == null)
            {
                RectTransform = gameObject.AddComponent<RectTransform>();
            }

            for (int i = 0; i < MaxCells; i++)
            {
                var go = new GameObject($"PieceCell_{i}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(transform, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                go.SetActive(false);
                _cellImages[i] = img;
            }

            _built = true;
        }

        public void Clear()
        {
            EnsureBuilt();
            for (int i = 0; i < MaxCells; i++)
            {
                if (_cellImages[i] != null)
                {
                    _cellImages[i].gameObject.SetActive(false);
                }
            }
        }

        public void RenderFitInBox(
            BlockPieceInstance piece,
            BlockSkinSO skin,
            Vector2 boxSize,
            float maxCellSize = 46f,
            float gapRatio = 0.085f,
            bool dimmed = false)
        {
            EnsureBuilt();
            if (piece == null || piece.Shape == null)
            {
                Clear();
                return;
            }

            float usableW = Mathf.Max(24f, boxSize.x * 0.78f);
            float usableH = Mathf.Max(24f, boxSize.y * 0.76f);

            float unitW = piece.Shape.Width + (piece.Shape.Width - 1) * gapRatio;
            float unitH = piece.Shape.Height + (piece.Shape.Height - 1) * gapRatio;

            float cellSize = Mathf.Min(usableW / unitW, usableH / unitH, maxCellSize);
            cellSize = Mathf.Max(12f, cellSize);
            float cellGap = cellSize * gapRatio;

            Render(piece, skin, cellSize, cellGap, dimmed);
        }

        public void Render(BlockPieceInstance piece, BlockSkinSO skin, float cellSize, float cellGap, bool dimmed = false)
        {
            EnsureBuilt();
            if (piece == null || piece.Shape == null)
            {
                Clear();
                return;
            }

            Color color = skin != null ? skin.GetTileTint(piece.ColorIndex) : Color.white;
            if (dimmed)
            {
                color = Color.Lerp(color, new Color(0.28f, 0.30f, 0.40f, 1f), 0.55f);
                color.a = 0.65f;
            }

            Sprite sprite = skin != null ? skin.GetCellSprite(piece.ColorIndex) : null;
            float step = cellSize + cellGap;
            Vector2Int[] cells = piece.Shape.Cells;

            for (int i = 0; i < MaxCells; i++)
            {
                Image img = _cellImages[i];
                if (i < cells.Length)
                {
                    Vector2Int c = cells[i];
                    float px = (c.x - (piece.Shape.Width - 1) * 0.5f) * step;
                    float py = (c.y - (piece.Shape.Height - 1) * 0.5f) * step;
                    img.rectTransform.anchoredPosition = new Vector2(px, py);
                    img.rectTransform.sizeDelta = new Vector2(cellSize, cellSize);
                    img.sprite = sprite;
                    img.color = color;
                    img.gameObject.SetActive(true);
                }
                else
                {
                    img.gameObject.SetActive(false);
                }
            }
        }
    }
}
