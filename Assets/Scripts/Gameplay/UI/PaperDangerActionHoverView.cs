using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.UI
{
    /// <summary>
    /// 局内菜单/弹窗危险操作按钮悬停效果（对齐 HTML .lp-action-btn.is-danger）：
    /// 常态纯纸白底 + 炭墨字 + 浅线框，仅悬停或选中时切换为朱红描边与深朱红字，绝不常驻粉红底。
    /// </summary>
    public sealed class PaperDangerActionHoverView : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        ISelectHandler,
        IDeselectHandler
    {
        private static readonly Color NormalBg = new Color(0.980f, 0.973f, 0.949f, 1f);        // #FAF8F2
        private static readonly Color HoverBg = new Color(1.000f, 0.992f, 0.973f, 1f);         // #FFFDF8
        private static readonly Color NormalOutline = new Color(0.122f, 0.133f, 0.157f, 0.15f);
        private static readonly Color HoverOutline = new Color(0.878f, 0.196f, 0.275f, 0.45f);
        private static readonly Color NormalText = new Color(0.122f, 0.133f, 0.157f, 1f);      // #1F2228
        private static readonly Color HoverText = new Color(0.710f, 0.125f, 0.200f, 1f);       // #B52033

        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image outlineImage;
        [SerializeField] private TMP_Text labelText;

        private bool isHovered;
        private bool isSelected;

        private void OnEnable()
        {
            isHovered = false;
            isSelected = false;
            Apply(false);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            isHovered = true;
            Apply(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isHovered = false;
            Apply(isSelected);
        }

        public void OnSelect(BaseEventData eventData)
        {
            isSelected = true;
            Apply(true);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            isSelected = false;
            Apply(isHovered);
        }

        private void Apply(bool highlighted)
        {
            if (backgroundImage != null) backgroundImage.color = highlighted ? HoverBg : NormalBg;
            if (outlineImage != null) outlineImage.color = highlighted ? HoverOutline : NormalOutline;
            if (labelText != null) labelText.color = highlighted ? HoverText : NormalText;
        }
    }
}
