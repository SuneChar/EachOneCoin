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
        [SerializeField] private bool applySafeArea;

        private RectTransform rectTransform;
        private Vector2 lastParentSize = Vector2.zero;
        private Rect lastSafeArea = Rect.zero;
        private Vector2Int lastScreenSize = Vector2Int.zero;

        public float CurrentScale { get; private set; } = 1f;
        public bool ApplySafeArea => applySafeArea;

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
            bool dirty = size != lastParentSize;
            if (applySafeArea)
            {
                Rect safeArea = Screen.safeArea;
                Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
                if (safeArea != lastSafeArea || screenSize != lastScreenSize)
                {
                    dirty = true;
                }
            }
            if (dirty)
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

        public void ConfigureSafeArea(bool enable)
        {
            applySafeArea = enable;
            Apply();
        }

        public static void ComputeSafeAreaInsets(
            Vector2 parentSize,
            Rect safeArea,
            float screenWidth,
            float screenHeight,
            out float insetLeft,
            out float insetRight,
            out float insetBottom,
            out float insetTop)
        {
            insetLeft = 0f;
            insetRight = 0f;
            insetBottom = 0f;
            insetTop = 0f;

            if (screenWidth <= 0f || screenHeight <= 0f || safeArea.width <= 0f || safeArea.height <= 0f)
            {
                return;
            }

            float minX = Mathf.Clamp01(safeArea.xMin / screenWidth);
            float maxX = Mathf.Clamp01(safeArea.xMax / screenWidth);
            float minY = Mathf.Clamp01(safeArea.yMin / screenHeight);
            float maxY = Mathf.Clamp01(safeArea.yMax / screenHeight);

            if (maxX <= minX || maxY <= minY)
            {
                return;
            }

            insetLeft = minX * parentSize.x;
            insetRight = (1f - maxX) * parentSize.x;
            insetBottom = minY * parentSize.y;
            insetTop = (1f - maxY) * parentSize.y;
        }

        public void Apply()
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            var parentRt = transform.parent as RectTransform;
            if (rectTransform == null || parentRt == null) return;

            Vector2 parentSize = parentRt.rect.size;
            if (parentSize.x <= 1f || parentSize.y <= 1f) return;
            lastParentSize = parentSize;

            float insetLeft = 0f;
            float insetRight = 0f;
            float insetBottom = 0f;
            float insetTop = 0f;
            if (applySafeArea)
            {
                Rect safeArea = Screen.safeArea;
                int screenWidth = Screen.width;
                int screenHeight = Screen.height;
                lastSafeArea = safeArea;
                lastScreenSize = new Vector2Int(screenWidth, screenHeight);
                ComputeSafeAreaInsets(
                    parentSize,
                    safeArea,
                    screenWidth,
                    screenHeight,
                    out insetLeft,
                    out insetRight,
                    out insetBottom,
                    out insetTop);
            }
            else
            {
                lastSafeArea = Rect.zero;
                lastScreenSize = Vector2Int.zero;
            }

            float availW = Mathf.Max(1f, parentSize.x - padding.x * 2f - insetLeft - insetRight);
            float availH = Mathf.Max(1f, parentSize.y - padding.y * 2f - insetBottom - insetTop);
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
                rectTransform.anchoredPosition = applySafeArea
                    ? new Vector2((insetLeft - insetRight) * 0.5f, (insetBottom - insetTop) * 0.5f)
                    : Vector2.zero;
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
