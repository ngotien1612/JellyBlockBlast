using UnityEngine;
using UnityEngine.EventSystems;

namespace JellyBlockBlast.Core
{
    public enum DragSourceType
    {
        TraySlot = 0,
        HoldSlot = 1
    }

    /// <summary>
    /// Attached to each Tray Slot and Hold Slot so pointer down/drag/up events route cleanly to DragController.
    /// </summary>
    public class DragSlotInteractable : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerUpHandler
    {
        public DragSourceType SourceType;
        public int SlotIndex;
        public DragController Controller;

        public void OnPointerDown(PointerEventData eventData)
        {
            Controller?.BeginPointerDrag(SourceType, SlotIndex, eventData);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            // Pickup already started in OnPointerDown for instant response
        }

        public void OnDrag(PointerEventData eventData)
        {
            Controller?.UpdatePointerDrag(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            Controller?.EndPointerDrag(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Controller?.EndPointerDrag(eventData);
        }
    }
}
