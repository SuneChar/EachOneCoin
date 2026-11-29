using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Replay
{
    // The Slider is authored in the replay controls prefab.
    [RequireComponent(typeof(Slider))]
    public sealed class ReplaySeekSlider : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private ReplayControlsView owner;
        private int pointerId = int.MinValue;
        public bool IsDragging => pointerId != int.MinValue;
        public void Bind(ReplayControlsView view) { owner = view; }
        public void OnPointerDown(PointerEventData eventData) { if (pointerId == int.MinValue) pointerId = eventData.pointerId; }
        public void OnPointerUp(PointerEventData eventData)
        {
            if (pointerId != eventData.pointerId) return;
            pointerId = int.MinValue;
            if (owner != null) owner.CommitSeek();
        }
        private void OnDisable() { pointerId = int.MinValue; }
    }
}
