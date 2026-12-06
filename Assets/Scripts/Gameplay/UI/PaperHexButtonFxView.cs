using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.UI
{
    /// <summary>
    /// 1:1 复刻 HTML .btn-hex 六边形主按钮交互质感：
    /// 悬停平滑微抬 +2px & scale(1.025) + 420ms 斜向高光扫过；按下 scale(0.97)；禁用时降至 0.34 透明度。
    /// 静止时零开销。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaperHexButtonFxView : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler,
        ISelectHandler,
        IDeselectHandler
    {
        [SerializeField] private Selectable selectable;
        [SerializeField] private RectTransform visualRoot;
        [SerializeField] private RectTransform sheenRect;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text zhLabel;
        [SerializeField] private TMP_Text enLabel;
        [SerializeField] private RectTransform contentRowRect;
        [SerializeField] private float hoverLiftY = 2f;
        [SerializeField] private float hoverScale = 1.025f;
        [SerializeField] private float pressedScale = 0.97f;
        [SerializeField] private float disabledAlpha = 0.34f;
        [SerializeField] private float sheenDuration = 0.42f;

        private bool hovered;
        private bool pressed;
        private bool lastInteractable = true;
        private float currentScale = 1f;
        private float currentLiftY;
        private float sheenTimer = -1f;
        private Vector2 baseVisualPos;
        private bool basePosCaptured;
        private bool dirty;

        public TMP_Text ZhLabel => zhLabel;
        public TMP_Text EnLabel => enLabel;

        private void Awake()
        {
            if (selectable == null) selectable = GetComponent<Selectable>();
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            CaptureBasePos();
        }

        private void OnEnable()
        {
            if (selectable == null) selectable = GetComponent<Selectable>();
            CaptureBasePos();
            hovered = false;
            pressed = false;
            currentScale = 1f;
            currentLiftY = 0f;
            sheenTimer = -1f;
            ApplyImmediate();
            RebuildContentLayout();
        }

        private void OnDisable()
        {
            hovered = false;
            pressed = false;
            sheenTimer = -1f;
            dirty = false;
            ApplyImmediate();
        }

        public void SetLabels(string zhText, string enText)
        {
            if (zhLabel != null)
            {
                zhLabel.text = zhText ?? string.Empty;
            }
            if (enLabel != null)
            {
                bool hasEn = !string.IsNullOrEmpty(enText);
                enLabel.text = hasEn ? enText : string.Empty;
                if (enLabel.gameObject.activeSelf != hasEn)
                {
                    enLabel.gameObject.SetActive(hasEn);
                }
            }
            RebuildContentLayout();
        }

        private void RebuildContentLayout()
        {
            RectTransform row = contentRowRect;
            if (row == null && zhLabel != null)
            {
                row = zhLabel.transform.parent as RectTransform;
            }
            if (row == null) return;

            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            if (hlg != null)
            {
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;
            }

            PrepareLabelForLayout(zhLabel);
            PrepareLabelForLayout(enLabel);
            LayoutRebuilder.ForceRebuildLayoutImmediate(row);
        }

        private static void PrepareLabelForLayout(TMP_Text label)
        {
            if (label == null) return;
            var fitter = label.GetComponent<ContentSizeFitter>();
            if (fitter != null && fitter.enabled)
            {
                fitter.enabled = false;
            }
            if (label.enableWordWrapping)
            {
                label.enableWordWrapping = false;
            }
            if (label.gameObject.activeInHierarchy)
            {
                label.ForceMeshUpdate(false, true);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            SetHovered(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pressed = false;
            SetHovered(false);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!IsInteractable()) return;
            pressed = true;
            dirty = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!pressed) return;
            pressed = false;
            dirty = true;
        }

        public void OnSelect(BaseEventData eventData)
        {
            SetHovered(true);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            pressed = false;
            SetHovered(false);
        }

        private void SetHovered(bool value)
        {
            if (!IsInteractable()) value = false;
            if (hovered == value) return;
            hovered = value;
            if (hovered && sheenRect != null)
            {
                sheenTimer = 0f;
            }
            dirty = true;
        }

        private bool IsInteractable()
        {
            return selectable == null || selectable.interactable;
        }

        private void CaptureBasePos()
        {
            if (!basePosCaptured && visualRoot != null)
            {
                baseVisualPos = visualRoot.anchoredPosition;
                basePosCaptured = true;
            }
        }

        private void ApplyImmediate()
        {
            lastInteractable = IsInteractable();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = lastInteractable ? 1f : disabledAlpha;
            }
            if (visualRoot != null && basePosCaptured)
            {
                visualRoot.anchoredPosition = baseVisualPos;
                visualRoot.localScale = Vector3.one;
            }
            PositionSheen(0f, false);
        }

        private void Update()
        {
            bool interactable = IsInteractable();
            if (interactable != lastInteractable)
            {
                lastInteractable = interactable;
                if (!interactable)
                {
                    hovered = false;
                    pressed = false;
                    sheenTimer = -1f;
                }
                if (canvasGroup != null)
                {
                    canvasGroup.alpha = interactable ? 1f : disabledAlpha;
                }
                dirty = true;
            }

            if (!dirty && sheenTimer < 0f) return;

            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            float targetScale = 1f;
            float targetLift = 0f;
            if (interactable)
            {
                if (pressed)
                {
                    targetScale = pressedScale;
                    targetLift = 0f;
                }
                else if (hovered)
                {
                    targetScale = hoverScale;
                    targetLift = hoverLiftY;
                }
            }

            float k = 1f - Mathf.Exp(-22f * dt);
            currentScale = Mathf.Lerp(currentScale, targetScale, k);
            currentLiftY = Mathf.Lerp(currentLiftY, targetLift, k);

            bool transformSettled = Mathf.Abs(currentScale - targetScale) < 0.0008f
                && Mathf.Abs(currentLiftY - targetLift) < 0.02f;
            if (transformSettled)
            {
                currentScale = targetScale;
                currentLiftY = targetLift;
            }

            if (visualRoot != null && basePosCaptured)
            {
                visualRoot.localScale = new Vector3(currentScale, currentScale, 1f);
                visualRoot.anchoredPosition = new Vector2(baseVisualPos.x, baseVisualPos.y + currentLiftY);
            }

            if (sheenTimer >= 0f)
            {
                sheenTimer += dt;
                float t = sheenDuration > 0.01f ? Mathf.Clamp01(sheenTimer / sheenDuration) : 1f;
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                PositionSheen(eased, t < 1f);
                if (t >= 1f)
                {
                    sheenTimer = -1f;
                }
            }

            if (transformSettled && sheenTimer < 0f)
            {
                dirty = false;
            }
        }

        private void PositionSheen(float normalizedT, bool visible)
        {
            if (sheenRect == null) return;
            if (sheenRect.gameObject.activeSelf != visible)
            {
                sheenRect.gameObject.SetActive(visible);
            }
            if (!visible) return;

            var parentRt = sheenRect.parent as RectTransform;
            float parentW = parentRt != null ? Mathf.Max(64f, parentRt.rect.width) : 240f;
            float startX = -parentW * 0.72f;
            float endX = parentW * 0.72f;
            sheenRect.anchoredPosition = new Vector2(Mathf.Lerp(startX, endX, normalizedT), 0f);
        }
    }
}
