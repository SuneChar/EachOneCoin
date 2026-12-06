using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.UI
{
    /// <summary>
    /// 1:1 复刻 HTML .replay-slip 电影票条悬停/选中微动效：
    /// 平滑右移 +6px、淡入 #FAF8F2 纸白卡片与柔和投影、隐去底部分割细线。
    /// 仅平移内部子节点（不篡改被 BootAnchorFollower 驱动的根节点位置），静止时零开销。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ReplayRowHoverView : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        ISelectHandler,
        IDeselectHandler
    {
        [SerializeField] private RectTransform[] shiftTargets;
        [SerializeField] private Image hoverBgImage;
        [SerializeField] private Image hoverShadowImage;
        [SerializeField] private Image bottomRuleImage;
        [SerializeField] private float hoverOffsetX = 6f;
        [SerializeField] private Color liftedBgColor = new Color(0.980f, 0.973f, 0.949f, 1f);
        [SerializeField] private Color normalRuleColor = new Color(0.122f, 0.133f, 0.157f, 0.07f);

        private float[] baseTargetXs;
        private bool hovered;
        private bool selected;
        private float progress;
        private bool animating;

        private void Awake()
        {
            CaptureBasePositions();
            ApplyVisual(0f);
        }

        private void OnDisable()
        {
            hovered = false;
            selected = false;
            progress = 0f;
            animating = false;
            ApplyVisual(0f);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            animating = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            animating = true;
        }

        public void OnSelect(BaseEventData eventData)
        {
            selected = true;
            animating = true;
        }

        public void OnDeselect(BaseEventData eventData)
        {
            selected = false;
            animating = true;
        }

        private void Update()
        {
            if (!animating) return;

            float target = (hovered || selected) ? 1f : 0f;
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            progress = Mathf.Lerp(progress, target, 1f - Mathf.Exp(-18f * dt));
            if (Mathf.Abs(progress - target) < 0.002f)
            {
                progress = target;
                animating = false;
            }
            ApplyVisual(progress);
        }

        private void CaptureBasePositions()
        {
            if (shiftTargets == null) return;
            if (baseTargetXs != null && baseTargetXs.Length == shiftTargets.Length) return;
            baseTargetXs = new float[shiftTargets.Length];
            for (int i = 0; i < shiftTargets.Length; i++)
            {
                if (shiftTargets[i] != null)
                {
                    baseTargetXs[i] = shiftTargets[i].anchoredPosition.x;
                }
            }
        }

        private void ApplyVisual(float t)
        {
            CaptureBasePositions();

            float dx = hoverOffsetX * t;
            if (shiftTargets != null && baseTargetXs != null)
            {
                int count = Mathf.Min(shiftTargets.Length, baseTargetXs.Length);
                for (int i = 0; i < count; i++)
                {
                    RectTransform rt = shiftTargets[i];
                    if (rt == null) continue;
                    Vector2 pos = rt.anchoredPosition;
                    pos.x = baseTargetXs[i] + dx;
                    rt.anchoredPosition = pos;
                }
            }

            if (hoverBgImage != null)
            {
                Color bg = liftedBgColor;
                bg.a = liftedBgColor.a * t;
                hoverBgImage.color = bg;
                hoverBgImage.enabled = t > 0.005f;
            }

            if (hoverShadowImage != null)
            {
                Color sh = Color.white;
                sh.a = 0.65f * t;
                hoverShadowImage.color = sh;
                hoverShadowImage.enabled = t > 0.005f;
            }

            if (bottomRuleImage != null)
            {
                Color rc = normalRuleColor;
                rc.a = normalRuleColor.a * (1f - t);
                bottomRuleImage.color = rc;
            }
        }
    }
}
