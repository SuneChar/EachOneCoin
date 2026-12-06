using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.UI
{
    /// <summary>
    /// 联机席位本人便利贴右上角“更换装扮”纸艺角标：
    /// 默认收拢为紧凑小衣架纸钮，悬停便利贴或自身时平滑展开“更换装扮 ↗”，悬停自身时切为朱红反白态。
    /// </summary>
    public sealed class LanWardrobeBadgeView : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        ISelectHandler,
        IDeselectHandler
    {
        private static readonly Color PaperBgNormal = new Color(1.000f, 0.992f, 0.973f, 0.84f);
        private static readonly Color PaperBorderNormal = new Color(0.122f, 0.133f, 0.157f, 0.16f);
        private static readonly Color InkSoftColor = new Color(0.122f, 0.133f, 0.157f, 0.72f);
        private static readonly Color VermilionColor = new Color(0.878f, 0.196f, 0.275f, 1f);
        private static readonly Color WarmWhiteColor = new Color(1.000f, 0.992f, 0.973f, 1f);

        [SerializeField] private RectTransform badgeRect;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image outlineImage;
        [SerializeField] private Image hangerIconImage;
        [SerializeField] private TMP_Text expandLabel;
        [SerializeField] private CanvasGroup expandLabelGroup;
        [SerializeField] private float collapsedWidth = 28f;
        [SerializeField] private float expandedWidth = 104f;
        [SerializeField] private float badgeHeight = 24f;

        private bool seatHovered;
        private bool selfHovered;
        private bool selfSelected;
        private float expandProgress;
        private bool visualDirty = true;

        private bool ShouldExpand => seatHovered || selfHovered || selfSelected;
        private bool IsAccentHover => selfHovered || selfSelected;

        private void Awake()
        {
            if (badgeRect == null) badgeRect = transform as RectTransform;
            ApplyVisuals(0f, false);
        }

        private void OnEnable()
        {
            seatHovered = false;
            selfHovered = false;
            selfSelected = false;
            expandProgress = 0f;
            visualDirty = true;
            ApplyVisuals(0f, false);
        }

        public void SetSeatHovered(bool hovered)
        {
            if (seatHovered == hovered) return;
            seatHovered = hovered;
            visualDirty = true;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            selfHovered = true;
            visualDirty = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            selfHovered = false;
            visualDirty = true;
        }

        public void OnSelect(BaseEventData eventData)
        {
            selfSelected = true;
            visualDirty = true;
        }

        public void OnDeselect(BaseEventData eventData)
        {
            selfSelected = false;
            visualDirty = true;
        }

        private void Update()
        {
            float target = ShouldExpand ? 1f : 0f;
            if (!visualDirty && Mathf.Approximately(expandProgress, target)) return;

            float dt = Time.unscaledDeltaTime;
            float speed = 1f - Mathf.Exp(-14f * dt);
            expandProgress = Mathf.Abs(expandProgress - target) < 0.005f
                ? target
                : Mathf.Lerp(expandProgress, target, speed);

            ApplyVisuals(expandProgress, IsAccentHover);
            if (Mathf.Approximately(expandProgress, target))
            {
                visualDirty = false;
            }
        }

        private void ApplyVisuals(float progress, bool accent)
        {
            if (badgeRect != null)
            {
                float w = Mathf.Lerp(collapsedWidth, expandedWidth, progress);
                badgeRect.sizeDelta = new Vector2(w, badgeHeight);
                float s = accent ? 1.04f : 1f;
                badgeRect.localScale = new Vector3(s, s, 1f);
            }

            if (expandLabelGroup != null)
            {
                expandLabelGroup.alpha = Mathf.Clamp01((progress - 0.25f) / 0.75f);
            }

            Color bg = accent ? VermilionColor : PaperBgNormal;
            Color border = accent ? VermilionColor : PaperBorderNormal;
            Color fg = accent ? WarmWhiteColor : InkSoftColor;

            if (backgroundImage != null) backgroundImage.color = bg;
            if (outlineImage != null) outlineImage.color = border;
            if (hangerIconImage != null) hangerIconImage.color = fg;
            if (expandLabel != null) expandLabel.color = fg;
        }
    }
}
