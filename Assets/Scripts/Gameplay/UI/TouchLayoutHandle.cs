using UnityEngine;
using UnityEngine.EventSystems;

namespace EachOneCoin.Gameplay
{
    // Editor handles exist in the prefab; they never forward touches to gameplay controls.
    public sealed class TouchLayoutHandle : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        [SerializeField] private TouchLayoutControl control;
        private TouchLayoutEditorPanel owner;
        private Vector2 pointerOffset;

        public TouchLayoutControl Control => control;
        public void Initialize(TouchLayoutEditorPanel panel) { owner = panel; }
        public void OnPointerDown(PointerEventData eventData)
        {
            pointerOffset = RectTransformUtility.WorldToScreenPoint(eventData.pressEventCamera, transform.position) - eventData.position;
            if (owner != null) owner.MoveHandle(control, eventData.position + pointerOffset);
        }
        public void OnDrag(PointerEventData eventData) { if (owner != null) owner.MoveHandle(control, eventData.position + pointerOffset); }
    }
}
