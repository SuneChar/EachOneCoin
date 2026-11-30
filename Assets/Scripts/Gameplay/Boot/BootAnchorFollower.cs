using UnityEngine;

namespace EachOneCoin.Gameplay.Boot
{
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public sealed class BootAnchorFollower : MonoBehaviour
    {
        [SerializeField] private RectTransform targetSlot;

        private RectTransform selfRect;
        private float scaleMultiplier = 1f;
        private Vector3 lastTargetPosition;
        private Vector2 lastTargetSize;
        private Vector3 lastLocalScale;
        private bool synced;

        public void SetTarget(RectTransform target)
        {
            targetSlot = target;
            synced = false;
            SyncNow();
        }

        public void SetScaleMultiplier(float multiplier)
        {
            float clamped = Mathf.Max(0.01f, multiplier);
            if (Mathf.Abs(scaleMultiplier - clamped) < 1e-5f) return;
            scaleMultiplier = clamped;
            SyncNow();
        }

        private void Awake()
        {
            selfRect = GetComponent<RectTransform>();
        }

        private void OnEnable()
        {
            synced = false;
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

            Vector3 targetPos = targetSlot.position;
            Vector2 targetSize = targetSlot.rect.size;
            Vector3 targetLossy = targetSlot.lossyScale;
            Vector3 parentLossy = selfRect.parent != null ? selfRect.parent.lossyScale : Vector3.one;
            float sx = Mathf.Abs(parentLossy.x) > 0.0001f ? targetLossy.x / parentLossy.x : 1f;
            float sy = Mathf.Abs(parentLossy.y) > 0.0001f ? targetLossy.y / parentLossy.y : 1f;
            Vector3 nextScale = new Vector3(sx * scaleMultiplier, sy * scaleMultiplier, 1f);

            if (synced
                && (targetPos - lastTargetPosition).sqrMagnitude < 1e-6f
                && (targetSize - lastTargetSize).sqrMagnitude < 1e-6f
                && (nextScale - lastLocalScale).sqrMagnitude < 1e-6f
                && (selfRect.position - targetPos).sqrMagnitude < 1e-6f
                && (selfRect.sizeDelta - targetSize).sqrMagnitude < 1e-6f
                && (selfRect.localScale - nextScale).sqrMagnitude < 1e-6f)
            {
                return;
            }

            lastTargetPosition = targetPos;
            lastTargetSize = targetSize;
            lastLocalScale = nextScale;
            synced = true;

            selfRect.position = targetPos;
            selfRect.sizeDelta = targetSize;
            selfRect.localScale = nextScale;
        }
    }
}
