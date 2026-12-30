using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JellyBlockBlast.Gameplay
{
    /// <summary>
    /// Almost-invisible (alpha = 0.01) full-board raycast overlay over the 8x8 GridArea enabled ONLY
    /// during Cross Laser ('+') targeting. Supports smooth mouse hover, touch-drag-to-aim, and tap/release-to-fire.
    /// </summary>
    public class HammerBoardTarget : MonoBehaviour,
        IPointerDownHandler,
        IDragHandler,
        IPointerMoveHandler,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerUpHandler
    {
        public Action<Vector2> OnBoardTapped;
        public Action<Vector2> OnBoardHovered;
        public Action OnBoardExited;

        private void Awake()
        {
            EnsureSubtleRaycastSurface();
        }

        public void EnsureSubtleRaycastSurface()
        {
            if (TryGetComponent<CanvasRenderer>(out var cr))
            {
                cr.cullTransparentMesh = false;
            }
            Image img = GetComponent<Image>();
            if (img != null)
            {
                img.sprite = null;
                img.color = new Color(0.25f, 0.92f, 1.00f, 0.01f);
                img.raycastTarget = true;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (eventData != null)
            {
                OnBoardHovered?.Invoke(eventData.position);
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            OnBoardExited?.Invoke();
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            if (eventData != null)
            {
                OnBoardHovered?.Invoke(eventData.position);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData != null)
            {
                OnBoardHovered?.Invoke(eventData.position);
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData != null)
            {
                OnBoardHovered?.Invoke(eventData.position);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData != null)
            {
                OnBoardHovered?.Invoke(eventData.position);
                OnBoardTapped?.Invoke(eventData.position);
            }
        }
    }
}