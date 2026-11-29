using UnityEngine;
using UnityEngine.EventSystems;

namespace EachOneCoin.Gameplay.Replay
{
    // Authored on the replay controls prefab; no UI is created during playback.
    public sealed class ReplayPanButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private Vector2 direction;
        private int pointerId = int.MinValue;
        public Vector2 Movement => pointerId == int.MinValue ? Vector2.zero : direction;
        public void OnPointerDown(PointerEventData eventData) { if (pointerId == int.MinValue) pointerId = eventData.pointerId; }
        public void OnPointerUp(PointerEventData eventData) { if (pointerId == eventData.pointerId) pointerId = int.MinValue; }
        private void OnDisable() { pointerId = int.MinValue; }
    }
}
