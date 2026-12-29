using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace JellyBlockBlast.Gameplay
{
    /// <summary>
    /// Transparent overlay over the 8x8 GridArea enabled ONLY during Cross Laser ('+') booster targeting.
    /// Supports both live hover/drag '+' preview updates and tap-to-fire execution.
    /// </summary>
    public class HammerBoardTarget : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerMoveHandler, IDragHandler
    {
        public Action<Vector2> OnBoardTapped;
        public Action<Vector2> OnBoardHovered;

        public void OnPointerEnter(PointerEventData eventData)
        {
            OnBoardHovered?.Invoke(eventData.position);
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            OnBoardHovered?.Invoke(eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            OnBoardHovered?.Invoke(eventData.position);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            OnBoardHovered?.Invoke(eventData.position);
            OnBoardTapped?.Invoke(eventData.position);
        }
    }
}
