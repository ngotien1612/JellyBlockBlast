using System;
using UnityEngine;
using UnityEngine.UI;
using JellyBlockBlast.Data;
using JellyBlockBlast.UI;

namespace JellyBlockBlast.Core
{
    public class HoldSlotManager : MonoBehaviour
    {
        [SerializeField] private RectTransform slotRect;
        [SerializeField] private Image slotBackground;
        [SerializeField] private PiecePreviewView piecePreview;
        [SerializeField] private Text hintLabel;
        [SerializeField] private Text headerLabel;

        private BlockSkinSO _skin;
        private BoardThemeSO _theme;
        private GridManager _grid;
        private bool _isHidden;
        private bool _isHighlighted;
        private bool _rotateHighlightActive;
        private bool _hintHighlightActive;
        private float _cueAnimTimer;

        private Texture2D _rotateBadgeTex;
        private Sprite _rotateBadgeSprite;
        private Image _rotateBadgeImage;
        private RectTransform _hintFrameRect;
        private Image[] _hintFrameEdges;
        private bool _subscribedLoc;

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

            if (headerLabel == null && slotRect != null)
            {
                Transform h = slotRect.Find("HoldHeader");
                if (h != null) headerLabel = h.GetComponent<Text>();
            }

            EnsureOverlayCues();

            if (!_subscribedLoc)
            {
                Loc.OnLanguageChanged += RefreshLocalizedTexts;
                _subscribedLoc = true;
            }
            RefreshLocalizedTexts();

            ApplyTheme(theme);
            RefreshVisual();
        }

        private void OnDestroy()
        {
            if (_subscribedLoc)
            {
                Loc.OnLanguageChanged -= RefreshLocalizedTexts;
                _subscribedLoc = false;
            }
            if (_rotateBadgeSprite != null) Destroy(_rotateBadgeSprite);
            if (_rotateBadgeTex != null) Destroy(_rotateBadgeTex);
        }

        private void EnsureOverlayCues()
        {
            if (slotRect == null) return;

            if (_rotateBadgeSprite == null)
            {
                _rotateBadgeSprite = BlockSpawner.BuildProceduralRotateBadgeSprite(out _rotateBadgeTex);
            }

            if (_rotateBadgeImage == null)
            {
                Transform existing = slotRect.Find("RotateCueBadge");
                if (existing != null)
                {
                    _rotateBadgeImage = existing.GetComponent<Image>();
                }
                else
                {
                    var go = new GameObject("RotateCueBadge", typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(slotRect, false);
                    var rt = go.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(1f, 1f);
                    rt.anchorMax = new Vector2(1f, 1f);
                    rt.pivot = new Vector2(1f, 1f);
                    rt.anchoredPosition = new Vector2(-6f, -6f);
                    rt.sizeDelta = new Vector2(28f, 28f);
                    var img = go.GetComponent<Image>();
                    img.sprite = _rotateBadgeSprite;
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                    go.SetActive(false);
                    _rotateBadgeImage = img;
                }
            }

            if (_hintFrameRect == null)
            {
                Transform existing = slotRect.Find("HintSlotFrame");
                if (existing != null)
                {
                    _hintFrameRect = existing as RectTransform;
                    _hintFrameEdges = existing.GetComponentsInChildren<Image>(true);
                }
                else
                {
                    _hintFrameRect = BlockSpawner.BuildSlotHollowFrame(slotRect, "HintSlotFrame", 3.5f, out _hintFrameEdges);
                    _hintFrameRect.gameObject.SetActive(false);
                }
            }
        }

        public void RefreshLocalizedTexts()
        {
            if (headerLabel != null)
            {
                UIFontProvider.ApplyToText(headerLabel, isDisplay: true);
                headerLabel.text = Loc.Get("hud.hold");
                headerLabel.color = new Color(1.00f, 0.97f, 0.92f, 0.94f);
                headerLabel.resizeTextForBestFit = true;
                headerLabel.resizeTextMinSize = 11;
                headerLabel.resizeTextMaxSize = 18;
                EnsureContrastOutline(headerLabel.gameObject);
            }
            if (hintLabel != null)
            {
                UIFontProvider.ApplyToText(hintLabel, isDisplay: false);
                hintLabel.text = Loc.Get("hud.drop_here");
                hintLabel.color = new Color(1.00f, 0.96f, 0.90f, 0.90f);
                hintLabel.resizeTextForBestFit = true;
                hintLabel.resizeTextMinSize = 11;
                hintLabel.resizeTextMaxSize = 17;
                EnsureContrastOutline(hintLabel.gameObject);
            }
        }

        private static void EnsureContrastOutline(GameObject textObj)
        {
            if (textObj == null) return;
            Outline ol = textObj.GetComponent<Outline>();
            if (ol == null) ol = textObj.AddComponent<Outline>();
            ol.effectColor = new Color(0.09f, 0.05f, 0.16f, 0.78f);
            ol.effectDistance = new Vector2(1.4f, -1.4f);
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

        public void SetRotateHighlight(bool active)
        {
            _rotateHighlightActive = active;
            _cueAnimTimer = 0f;
            EnsureOverlayCues();

            bool hasRotatable = active && HeldPiece != null && HeldPiece.Shape != null && !HeldPiece.Shape.IsRotationallySymmetric();
            if (_rotateBadgeImage != null)
            {
                _rotateBadgeImage.gameObject.SetActive(hasRotatable);
            }
            if (piecePreview != null && piecePreview.RectTransform != null && !hasRotatable)
            {
                piecePreview.RectTransform.localRotation = Quaternion.identity;
            }
            if (!active && !_isHighlighted && !_hintHighlightActive && slotRect != null)
            {
                slotRect.localScale = Vector3.one;
            }
            if (slotBackground != null && _theme != null && !_isHighlighted)
            {
                slotBackground.color = hasRotatable ? _theme.holdSlotHighlightColor : _theme.holdSlotColor;
            }

            RefreshVisual();
        }

        public void SetHintHighlight(bool active)
        {
            _hintHighlightActive = active && HeldPiece != null;
            EnsureOverlayCues();
            if (_hintFrameRect != null)
            {
                _hintFrameRect.gameObject.SetActive(_hintHighlightActive);
            }
            if (!_hintHighlightActive && !_isHighlighted && !_rotateHighlightActive && slotRect != null)
            {
                slotRect.localScale = Vector3.one;
            }
        }

        private void Update()
        {
            if (!_rotateHighlightActive && !_hintHighlightActive)
            {
                return;
            }

            _cueAnimTimer += Time.unscaledDeltaTime;

            if (_rotateHighlightActive)
            {
                bool hasPiece = HeldPiece != null && HeldPiece.Shape != null && !_isHidden;
                bool rotatable = hasPiece && !HeldPiece.Shape.IsRotationallySymmetric();

                if (slotRect != null)
                {
                    if (rotatable)
                    {
                        float s = 1.04f + 0.04f * Mathf.Sin(_cueAnimTimer * 6.0f);
                        slotRect.localScale = new Vector3(s, s, 1f);
                    }
                    else
                    {
                        slotRect.localScale = hasPiece ? Vector3.one * 0.94f : Vector3.one;
                    }
                }
                if (piecePreview != null && piecePreview.RectTransform != null)
                {
                    piecePreview.RectTransform.localRotation = rotatable
                        ? Quaternion.Euler(0f, 0f, Mathf.Sin(_cueAnimTimer * 8.2f) * 6.5f)
                        : Quaternion.identity;
                }
            }
            else if (_hintHighlightActive)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(_cueAnimTimer * 5.8f);
                if (slotRect != null)
                {
                    float s = Mathf.Lerp(1.00f, 1.06f, pulse);
                    slotRect.localScale = new Vector3(s, s, 1f);
                }
                if (_hintFrameEdges != null)
                {
                    Color c = Color.Lerp(
                        new Color(0.30f, 0.94f, 1.00f, 0.60f),
                        new Color(1.00f, 0.90f, 0.28f, 0.98f),
                        pulse);
                    for (int i = 0; i < _hintFrameEdges.Length; i++)
                    {
                        if (_hintFrameEdges[i] != null) _hintFrameEdges[i].color = c;
                    }
                }
            }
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
            SetHintHighlight(false);
            RefreshVisual();
            OnHoldChanged?.Invoke(null);
        }

        public void ResetHold()
        {
            HeldPiece = null;
            _isHidden = false;
            SetHighlighted(false);
            SetRotateHighlight(false);
            SetHintHighlight(false);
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
                if (_rotateBadgeImage != null) _rotateBadgeImage.gameObject.SetActive(false);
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
            bool dimPiece = _rotateHighlightActive
                ? HeldPiece.Shape.IsRotationallySymmetric()
                : !canFit;

            Vector2 boxSize = slotRect.rect.size;
            if (boxSize.x < 10f || boxSize.y < 10f)
            {
                boxSize = new Vector2(150f, 150f);
            }

            // Reserve top label strip
            Vector2 previewBox = new Vector2(boxSize.x * 0.92f, boxSize.y * 0.72f);
            piecePreview.RenderFitInBox(HeldPiece, _skin, previewBox, maxCellSize: 38f, dimmed: dimPiece);

            if (_rotateBadgeImage != null)
            {
                _rotateBadgeImage.gameObject.SetActive(_rotateHighlightActive && !HeldPiece.Shape.IsRotationallySymmetric());
            }
        }
    }
}
