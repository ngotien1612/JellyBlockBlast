using System;
using UnityEngine;
using UnityEngine.UI;
using JellyBlockBlast.Data;

namespace JellyBlockBlast.Core
{
    public class HoldSlotManager : MonoBehaviour
    {
        [SerializeField] private RectTransform slotRect;
        [SerializeField] private Image slotBackground;
        [SerializeField] private PiecePreviewView piecePreview;
        [SerializeField] private Text hintLabel;

        private BlockSkinSO _skin;
        private BoardThemeSO _theme;
        private GridManager _grid;
        private bool _isHidden;
        private bool _isHighlighted;

        public BlockPieceInstance HeldPiece { get; private set; }
        public bool HasPiece => HeldPiece != null;
        public RectTransform SlotRect => slotRect;

        public event Action<BlockPieceInstance> OnHoldChanged;

        public void SetReferences(RectTransform rect, Image background, PiecePreviewView preview, Text hint)
        {
            slotRect = rect;
            slotBackground = background;
            piecePreview = preview;
            hintLabel = hint;
        }

        public void Initialize(BlockSkinSO skin, BoardThemeSO theme, GridManager grid)
        {
            _skin = skin;
            _theme = theme;
            _grid = grid;

            if (piecePreview != null)
            {
                piecePreview.EnsureBuilt();
            }

            ApplyTheme(theme);
            RefreshVisual();
        }

        public void SetSkin(BlockSkinSO skin)
        {
            _skin = skin;
            RefreshVisual();
        }

        public bool RotateHeldPiece()
        {
            if (HeldPiece == null)
            {
                return false;
            }

            HeldPiece = new BlockPieceInstance(HeldPiece.Shape.CreateRotated90CW(), HeldPiece.ColorIndex);
            RefreshVisual();
            OnHoldChanged?.Invoke(HeldPiece);
            return true;
        }

        public void ApplyTheme(BoardThemeSO theme)
        {
            _theme = theme;
            if (slotBackground != null && theme != null)
            {
                slotBackground.color = _isHighlighted ? theme.holdSlotHighlightColor : theme.holdSlotColor;
                if (theme.roundedPanelSprite != null)
                {
                    slotBackground.sprite = theme.roundedPanelSprite;
                    slotBackground.type = Image.Type.Sliced;
                }
            }
        }

        public void SetHighlighted(bool highlighted)
        {
            if (_isHighlighted == highlighted)
            {
                return;
            }

            _isHighlighted = highlighted;
            if (slotBackground != null && _theme != null)
            {
                slotBackground.color = highlighted ? _theme.holdSlotHighlightColor : _theme.holdSlotColor;
            }

            if (slotRect != null)
            {
                slotRect.localScale = highlighted ? Vector3.one * 1.05f : Vector3.one;
            }
        }

        public void SetHidden(bool hidden)
        {
            _isHidden = hidden;
            RefreshVisual();
        }

        public bool IsScreenPointOverSlot(Vector2 screenPosition, Camera uiCamera)
        {
            if (slotRect == null)
            {
                return false;
            }

            if (RectTransformUtility.RectangleContainsScreenPoint(slotRect, screenPosition, uiCamera))
            {
                return true;
            }

            // Slight forgiving margin around Hold Slot for smooth mobile drop
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(slotRect, screenPosition, uiCamera, out Vector2 localPt))
            {
                Rect expanded = slotRect.rect;
                expanded.xMin -= 22f;
                expanded.xMax += 22f;
                expanded.yMin -= 22f;
                expanded.yMax += 22f;
                return expanded.Contains(localPt);
            }

            return false;
        }

        public BlockPieceInstance StoreOrSwap(BlockPieceInstance incomingPiece)
        {
            BlockPieceInstance previous = HeldPiece;
            HeldPiece = incomingPiece;
            _isHidden = false;
            SetHighlighted(false);
            RefreshVisual();
            OnHoldChanged?.Invoke(HeldPiece);
            return previous;
        }

        public void ConsumeHeldPiece()
        {
            HeldPiece = null;
            _isHidden = false;
            SetHighlighted(false);
            RefreshVisual();
            OnHoldChanged?.Invoke(null);
        }

        public void ResetHold()
        {
            HeldPiece = null;
            _isHidden = false;
            SetHighlighted(false);
            RefreshVisual();
            OnHoldChanged?.Invoke(null);
        }

        public bool CanPlaceHeldPiece()
        {
            return HeldPiece != null && (_grid == null || _grid.CanPlaceAnywhere(HeldPiece.Shape));
        }

        public void RefreshVisual()
        {
            if (piecePreview == null || slotRect == null)
            {
                return;
            }

            if (HeldPiece == null || _isHidden)
            {
                piecePreview.Clear();
                if (hintLabel != null)
                {
                    hintLabel.gameObject.SetActive(HeldPiece == null);
                }
                return;
            }

            if (hintLabel != null)
            {
                hintLabel.gameObject.SetActive(false);
            }

            bool canFit = _grid == null || _grid.CanPlaceAnywhere(HeldPiece.Shape);
            Vector2 boxSize = slotRect.rect.size;
            if (boxSize.x < 10f || boxSize.y < 10f)
            {
                boxSize = new Vector2(150f, 150f);
            }

            // Reserve top label strip
            Vector2 previewBox = new Vector2(boxSize.x * 0.92f, boxSize.y * 0.72f);
            piecePreview.RenderFitInBox(HeldPiece, _skin, previewBox, maxCellSize: 38f, dimmed: !canFit);
        }
    }
}
