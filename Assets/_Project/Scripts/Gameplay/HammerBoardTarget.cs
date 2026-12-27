using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace JellyBlockBlast.Gameplay
{
    /// <summary>
    /// Transparent overlay over the 8x8 GridArea enabled ONLY during Hammer 3x3 booster targeting.
    /// </summary>
    public class HammerBoardTarget : MonoBehaviour, IPointerDownHandler
    {
        public Action<Vector2> OnBoardTapped;

        public void OnPointerDown(PointerEventData eventData)
        {
            OnBoardTapped?.Invoke(eventData.position);
        }
    }
}
