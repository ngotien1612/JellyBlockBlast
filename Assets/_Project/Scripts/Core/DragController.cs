using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using JellyBlockBlast.Data;

namespace JellyBlockBlast.Core
{
    public class DragController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private RectTransform dragLayerRect;
        [SerializeField] private PiecePreviewView dragPieceView;
        [SerializeField] private Camera uiCamera;

        [Header("Drag Feel")]
        [SerializeField] private float touchOffsetCells = 1.95f;
        [SerializeField] private float dragFollowSpeed = 28f;
        [SerializeField] private float dragScaleSpeed = 22f;

        private GridManager _grid;
        private BlockSpawner _spawner;
        private HoldSlotManager _holdSlot;
        private BlockSkinSO _skin;

        private bool _isEnabled = true;
        private bool _isDragging;
        private int _activePointerId = int.MinValue;
        private bool _isTouchDrag;
        private DragSourceType _sourceType;
        private int _sourceSlotIndex;
        private BlockPieceInstance _draggedPiece;

        private Vector2 _targetLocalPos;
        private Vector2 _currentLocalPos;
        private float _currentScale = 0.65f;
        private bool _hasValidSnap;
        private int _snappedCol;
        private int _snappedRow;
        private bool _isOverHoldSlot;
        private float _dragSparkleTimer;
        private Vector2 _lastSparkleScreenPos;

        public bool IsEnabled => _isEnabled;
        public bool IsDragging => _isDragging;

        public event Action<Vector3, Color> OnDragSparkleRequested;
        public event Action OnUserPointerDown;

        public event Action<BlockPieceInstance, int, int, DragSourceType, int> OnPieceDroppedOnBoard;
        public event Action<int> OnTrayPieceDroppedOnHold;
        public event Action OnPiecePickedUp;
        public Func<DragSourceType, int, bool> OnSlotTapIntercept;

        public void SetReferences(RectTransform dragLayer, PiecePreviewView pieceView, Camera cam)
        {
            dragLayerRect = dragLayer;
            dragPieceView = pieceView;
            uiCamera = cam;
        }

        public void Initialize(GridManager grid, BlockSpawner spawner, HoldSlotManager holdSlot, BlockSkinSO skin, Camera cam)
        {
            _grid = grid;
            _spawner = spawner;
            _holdSlot = holdSlot;
            _skin = skin;
            if (cam != null)
            {
                uiCamera = cam;
            }

            if (dragPieceView != null)
            {
                dragPieceView.EnsureBuilt();
                dragPieceView.gameObject.SetActive(false);
            }
        }

        public void SetEnabled(bool enabledState)
        {
            _isEnabled = enabledState;
            if (!enabledState && _isDragging)
            {
                CancelDrag();
            }
        }

        public void SetSkin(BlockSkinSO skin)
        {
            _skin = skin;
        }

        public void BeginPointerDrag(DragSourceType sourceType, int slotIndex, PointerEventData eventData)
        {
            if (!_isEnabled || _isDragging || _grid == null)
            {
                return;
            }

            OnUserPointerDown?.Invoke();

            // Allow active booster targeting (e.g. Rotate Booster) to intercept slot taps cleanly
            if (OnSlotTapIntercept != null && OnSlotTapIntercept(sourceType, slotIndex))
            {
                return;
            }

            BlockPieceInstance piece = sourceType == DragSourceType.TraySlot
                ? _spawner?.GetPiece(slotIndex)
                : _holdSlot?.HeldPiece;

            if (piece == null)
            {
                return;
            }

            _isDragging = true;
            OnPiecePickedUp?.Invoke();
            _activePointerId = eventData.pointerId;
            _sourceType = sourceType;
            _sourceSlotIndex = slotIndex;
            _draggedPiece = piece;
            _hasValidSnap = false;
            _isOverHoldSlot = false;
            _isTouchDrag = IsTouchPointer(eventData);

            // Hide original preview while lifting
            if (sourceType == DragSourceType.TraySlot)
            {
                _spawner.SetSlotHidden(slotIndex, true);
            }
            else
            {
                _holdSlot.SetHidden(true);
            }

            // Render dragged piece at 1:1 board cell dimensions
            dragPieceView.gameObject.SetActive(true);
            dragPieceView.Render(piece, _skin, _grid.CellSize, _grid.CellGap);

            // Start at pointer position and scale smoothly from tray scale to full board scale
            _targetLocalPos = ScreenToDragLocal(eventData.position, _isTouchDrag);
            _currentLocalPos = _targetLocalPos;
            _currentScale = 0.68f;
            _dragSparkleTimer = 0f;
            _lastSparkleScreenPos = eventData.position;
            dragPieceView.RectTransform.anchoredPosition = _currentLocalPos;
            dragPieceView.RectTransform.localScale = Vector3.one * _currentScale;

            EvaluateDropTarget(eventData.position);
        }

        public void UpdatePointerDrag(PointerEventData eventData)
        {
            if (!_isDragging || eventData.pointerId != _activePointerId)
            {
                return;
            }

            _targetLocalPos = ScreenToDragLocal(eventData.position, _isTouchDrag);
            EvaluateDropTarget(eventData.position);

            if (_dragSparkleTimer >= 0.045f && (eventData.position - _lastSparkleScreenPos).sqrMagnitude > 144f)
            {
                _dragSparkleTimer = 0f;
                _lastSparkleScreenPos = eventData.position;
                if (dragPieceView != null && _draggedPiece != null)
                {
                    Color tint = _skin != null ? _skin.GetColor(_draggedPiece.ColorIndex) : Color.white;
                    OnDragSparkleRequested?.Invoke(dragPieceView.RectTransform.position, tint);
                }
            }
        }

        public void EndPointerDrag(PointerEventData eventData)
        {
            if (!_isDragging || eventData.pointerId != _activePointerId)
            {
                return;
            }

            EvaluateDropTarget(eventData.position);

            BlockPieceInstance piece = _draggedPiece;
            DragSourceType source = _sourceType;
            int slotIndex = _sourceSlotIndex;
            bool validBoardDrop = _hasValidSnap;
            int col = _snappedCol;
            int row = _snappedRow;
            bool holdDrop = _isOverHoldSlot && source == DragSourceType.TraySlot;

            FinishDragVisuals();

            if (holdDrop)
            {
                OnTrayPieceDroppedOnHold?.Invoke(slotIndex);
            }
            else if (validBoardDrop)
            {
                OnPieceDroppedOnBoard?.Invoke(piece, col, row, source, slotIndex);
            }
            else
            {
                // Restore piece to original slot
                if (source == DragSourceType.TraySlot)
                {
                    _spawner?.SetSlotHidden(slotIndex, false);
                }
                else
                {
                    _holdSlot?.SetHidden(false);
                }
            }
        }

        public void CancelDrag()
        {
            if (!_isDragging)
            {
                return;
            }

            DragSourceType source = _sourceType;
            int slotIndex = _sourceSlotIndex;
            FinishDragVisuals();

            if (source == DragSourceType.TraySlot)
            {
                _spawner?.SetSlotHidden(slotIndex, false);
            }
            else
            {
                _holdSlot?.SetHidden(false);
            }
        }

        private void FinishDragVisuals()
        {
            _isDragging = false;
            _activePointerId = int.MinValue;
            _draggedPiece = null;
            _hasValidSnap = false;
            _isOverHoldSlot = false;

            _grid?.ClearPreview();
            _holdSlot?.SetHighlighted(false);

            if (dragPieceView != null)
            {
                dragPieceView.Clear();
                dragPieceView.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (!_isDragging || dragPieceView == null)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            _dragSparkleTimer += dt;
            _currentLocalPos = Vector2.Lerp(_currentLocalPos, _targetLocalPos, 1f - Mathf.Exp(-dragFollowSpeed * dt));
            _currentScale = Mathf.Lerp(_currentScale, 1f, 1f - Mathf.Exp(-dragScaleSpeed * dt));

            dragPieceView.RectTransform.anchoredPosition = _currentLocalPos;
            dragPieceView.RectTransform.localScale = Vector3.one * _currentScale;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && _isDragging)
            {
                CancelDrag();
            }
        }

        private void EvaluateDropTarget(Vector2 rawPointerScreenPos)
        {
            _hasValidSnap = false;
            _isOverHoldSlot = false;

            // Check Hold Slot first when dragging from a Tray Slot
            if (_sourceType == DragSourceType.TraySlot && _holdSlot != null && _holdSlot.IsScreenPointOverSlot(rawPointerScreenPos, uiCamera))
            {
                _isOverHoldSlot = true;
                _holdSlot.SetHighlighted(true);
                _grid.ClearPreview();
                return;
            }

            _holdSlot?.SetHighlighted(false);

            // Convert dragged piece visual center into board grid local space
            Vector3 worldCenter = dragLayerRect.TransformPoint(_targetLocalPos);
            Vector2 boardLocalCenter = _grid.GridAreaRect.InverseTransformPoint(worldCenter);

            if (_grid.TryFindBestSnapOrigin(boardLocalCenter, _draggedPiece.Shape, out int col, out int row))
            {
                _hasValidSnap = true;
                _snappedCol = col;
                _snappedRow = row;
                _grid.ShowPreview(_draggedPiece, col, row);
            }
            else
            {
                _grid.ClearPreview();
            }
        }

        private Vector2 ScreenToDragLocal(Vector2 screenPos, bool applyTouchLift)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(dragLayerRect, screenPos, uiCamera, out Vector2 localPt);
            if (applyTouchLift && _grid != null)
            {
                // Lift piece well above finger so the user always sees the full piece and target cells
                float pieceHalfH = (_draggedPiece != null ? _draggedPiece.Shape.Height * 0.5f : 1f) * _grid.CellStep;
                localPt.y += Mathf.Max(_grid.CellStep * touchOffsetCells, pieceHalfH + _grid.CellStep * 0.85f);
            }
            return localPt;
        }

        private static bool IsTouchPointer(PointerEventData eventData)
        {
            // InputSystemUIInputModule assigns negative IDs (-1/-2/-3) to mouse buttons and >=0 to touches
            if (eventData != null && eventData.pointerId >= 0)
            {
                return true;
            }

            Touchscreen ts = Touchscreen.current;
            return ts != null && ts.primaryTouch.press.isPressed;
        }
    }
}
