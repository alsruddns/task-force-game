using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TaskForce.Rts
{
    internal sealed class InventoryDragSource : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal Action Begin { get; set; }
        internal Action<Vector2> End { get; set; }
        public void OnBeginDrag(PointerEventData eventData) => Begin?.Invoke();
        public void OnDrag(PointerEventData eventData) { }
        public void OnEndDrag(PointerEventData eventData) => End?.Invoke(eventData.position);
    }
}
