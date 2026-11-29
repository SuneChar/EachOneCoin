using UnityEngine;

namespace EachOneCoin.Gameplay.Boot
{
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public sealed class BootProportionalStageFitter : MonoBehaviour
    {
        public enum FitMode
        {
            StageBox = 0,
            CornerProportional = 1
        }

        [SerializeField] private FitMode mode = FitMode.StageBox;
        [SerializeField] private Vector2 referenceSize = new Vector2(1600f, 900f);
        [SerializeField] private float minScale = 0.55f;
        [SerializeField] private float maxScale = 2.0f;
        [SerializeField] private Vector2 padding = Vector2.zero;

        private RectTransform rectTransform;
        private Vector2 lastParentSize = Vector2.zero;

        public float CurrentScale { get; private set; } = 1f;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            Apply();
        }

        private void OnEnable()
        {
            Apply();
        }

        private void OnRectTransformDimensionsChange()
        {
            Apply();
        }

        private void Update()
        {
            var parentRt = transform.parent as RectTransform;
            if (parentRt == null) return;
            Vector2 size = parentRt.rect.size;
            if (size != lastParentSize)
            {
                Apply();
            }
        }

        public void Configure(FitMode fitMode, Vector2 refSize, float minS, float maxS)
        {
            mode = fitMode;
            referenceSize = refSize;
            minScale = minS;
            maxScale = maxS;
            Apply();
        }

        public void Apply()
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            var parentRt = transform.parent as RectTransform;
            if (rectTransform == null || parentRt == null) return;

            Vector2 parentSize = parentRt.rect.size;
            if (parentSize.x <= 1f || parentSize.y <= 1f) return;
            lastParentSize = parentSize;

            float availW = Mathf.Max(1f, parentSize.x - padding.x * 2f);
            float availH = Mathf.Max(1f, parentSize.y - padding.y * 2f);
            float refW = Mathf.Max(1f, referenceSize.x);
            float refH = Mathf.Max(1f, referenceSize.y);

            float scale = Mathf.Min(availW / refW, availH / refH);
            scale = Mathf.Clamp(scale, minScale, maxScale);
            CurrentScale = scale;

            if (mode == FitMode.StageBox)
            {
                rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                rectTransform.pivot = new Vector2(0.5f, 0.5f);
                rectTransform.anchoredPosition = Vector2.zero;
                rectTransform.sizeDelta = referenceSize;
                rectTransform.localScale = new Vector3(scale, scale, 1f);
            }
            else
            {
                rectTransform.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }
}
