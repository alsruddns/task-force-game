using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TaskForce.Rts
{
    internal sealed class InventoryDragSource : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal Action Begin { get; set; }
        internal Action<Vector2> Move { get; set; }
        internal Action<Vector2> End { get; set; }
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) Begin?.Invoke();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) Move?.Invoke(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) End?.Invoke(eventData.position);
        }
    }
}
