using UnityEngine;
using UnityEngine.EventSystems;

namespace EachOneCoin.Gameplay.Boot
{
    public sealed class BootWardrobeOptionHoverView : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        ISelectHandler, IDeselectHandler
    {
        public enum HoverStyle
        {
            CardSlideRight = 0,
            FactionDotScale = 1
        }

        [SerializeField] private HoverStyle style = HoverStyle.CardSlideRight;
        [SerializeField] private float slideOffsetX = 5f;
        [SerializeField] private float hoverScale = 1.14f;
        [SerializeField] private float selectedScale = 1.22f;

        private RectTransform rectTransform;
        private Vector2 baseAnchoredPos;
        private bool baseCaptured;
        private bool hovered;
        private bool selected;
        private float currentSlideX;
        private float currentScale = 1f;
        private bool settled = true;

        public void Configure(HoverStyle hoverStyle)
        {
            style = hoverStyle;
        }

        public void SetSelected(bool isSelected)
        {
            if (selected == isSelected) return;
            selected = isSelected;
            settled = false;
        }

        private void Awake()
        {
            rectTransform = transform as RectTransform;
            CaptureBase();
        }

        private void OnEnable()
        {
            hovered = false;
            CaptureBase();
            ApplyImmediate();
        }

        private void OnDisable()
        {
            hovered = false;
            ApplyImmediate();
        }

        private void CaptureBase()
        {
            if (baseCaptured || rectTransform == null) return;
            baseAnchoredPos = rectTransform.anchoredPosition;
            baseCaptured = true;
        }

        private void ApplyImmediate()
        {
            if (rectTransform == null) rectTransform = transform as RectTransform;
            if (rectTransform == null) return;
            if (style == HoverStyle.CardSlideRight)
            {
                currentSlideX = 0f;
                rectTransform.anchoredPosition = baseAnchoredPos;
            }
            else
            {
                currentScale = selected ? selectedScale : 1f;
                rectTransform.localScale = new Vector3(currentScale, currentScale, 1f);
            }
            settled = true;
        }

        private void Update()
        {
            if (settled || rectTransform == null) return;
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            float k = 1f - Mathf.Exp(-16f * dt);

            if (style == HoverStyle.CardSlideRight)
            {
                float targetX = hovered ? slideOffsetX : 0f;
                currentSlideX = Mathf.Lerp(currentSlideX, targetX, k);
                if (Mathf.Abs(currentSlideX - targetX) < 0.05f)
                {
                    currentSlideX = targetX;
                    settled = true;
                }
                rectTransform.anchoredPosition = new Vector2(baseAnchoredPos.x + currentSlideX, baseAnchoredPos.y);
            }
            else
            {
                float targetScale = selected ? selectedScale : (hovered ? hoverScale : 1f);
                currentScale = Mathf.Lerp(currentScale, targetScale, k);
                if (Mathf.Abs(currentScale - targetScale) < 0.002f)
                {
                    currentScale = targetScale;
                    settled = true;
                }
                rectTransform.localScale = new Vector3(currentScale, currentScale, 1f);
            }
        }

        public void OnPointerEnter(PointerEventData eventData) => SetHovered(true);
        public void OnPointerExit(PointerEventData eventData) => SetHovered(false);
        public void OnSelect(BaseEventData eventData) => SetHovered(true);
        public void OnDeselect(BaseEventData eventData) => SetHovered(false);

        private void SetHovered(bool value)
        {
            if (hovered == value) return;
            hovered = value;
            settled = false;
        }
    }
}
