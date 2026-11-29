using UnityEngine;

namespace EachOneCoin.Gameplay.Boot
{
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public sealed class BootAnchorFollower : MonoBehaviour
    {
        [SerializeField] private RectTransform targetSlot;

        private RectTransform selfRect;

        public void SetTarget(RectTransform target)
        {
            targetSlot = target;
            SyncNow();
        }

        private void Awake()
        {
            selfRect = GetComponent<RectTransform>();
        }

        private void OnEnable()
        {
            SyncNow();
        }

        private void LateUpdate()
        {
            SyncNow();
        }

        public void SyncNow()
        {
            if (targetSlot == null) return;
            if (selfRect == null) selfRect = GetComponent<RectTransform>();
            if (selfRect == null) return;

            selfRect.position = targetSlot.position;
            selfRect.sizeDelta = targetSlot.rect.size;

            Vector3 targetLossy = targetSlot.lossyScale;
            Vector3 parentLossy = selfRect.parent != null ? selfRect.parent.lossyScale : Vector3.one;
            float sx = Mathf.Abs(parentLossy.x) > 0.0001f ? targetLossy.x / parentLossy.x : 1f;
            float sy = Mathf.Abs(parentLossy.y) > 0.0001f ? targetLossy.y / parentLossy.y : 1f;
            selfRect.localScale = new Vector3(sx, sy, 1f);
        }
    }
}
