using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Boot
{
    public sealed class BootCornerFoldView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private Button button;
        [SerializeField] private RectTransform foldScaler;
        [SerializeField] private BootDogEarGraphic dogEarGraphic;
        [SerializeField] private BootDogEarGraphic flapGraphic;
        [SerializeField] private RectTransform peekMascot;
        [SerializeField] private CanvasGroup peekMascotGroup;
        [SerializeField] private CanvasGroup hintLabelGroup;
        [SerializeField] private TMP_Text hintLabelText;
        [SerializeField] private Image stampIconImage;
        [SerializeField] private Image stampHighlightImage;
        [SerializeField] private TMP_Text versionText;
        [SerializeField] private bool alwaysShowHint;
        [SerializeField] private float mascotBaseRotDeg;
        [SerializeField] private Vector2 mascotHiddenOffset = new Vector2(-36f, 36f);
        [SerializeField] private float restScale = 1f;
        [SerializeField] private float hoverScale = 1.20f;

        private bool hovered;
        private bool closedVisual;
        private bool visualDirty = true;
        private float hoverProgress;
        private float closedProgress;
        private float swayTime;
        private float hopTimer;
        private Vector2 mascotShownPos;
        private bool mascotCaptured;
        private bool bindingsCaptured;
        private RectTransform stampIconRect;
        private Vector2 stampIconBasePos;
        private Vector3 stampIconBaseScale = Vector3.one;
        private RectTransform stampHighlightRect;
        private Vector2 stampHighlightBasePos;
        private Vector3 stampHighlightBaseScale = Vector3.one;
        private RectTransform hintLabelRect;
        private Vector2 hintLabelBasePos;
        private Vector3 hintLabelBaseScale = Vector3.one;
        private bool hintOnFlap;
        private float lastAppliedExpand = float.NaN;
        private float lastAppliedLift = float.NaN;
        private float lastAppliedHoverProgress = float.NaN;
        private float lastAppliedMascotProgress = float.NaN;
        private float lastAppliedMascotHop = float.NaN;

        public Button Button => button;
        public event Action Clicked;
        public event Action<bool> HoverChanged;

        private void Awake()
        {
            EnsureVisualBindingsCaptured();
            if (versionText != null)
            {
                versionText.text = "v" + Application.version;
            }
            if (button != null) button.onClick.AddListener(HandleClick);
            ApplyImmediate(0f);
        }

        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(HandleClick);
        }

        private void OnDisable()
        {
            hovered = false;
            closedVisual = false;
            hopTimer = 0f;
            hoverProgress = 0f;
            closedProgress = 0f;
            ApplyImmediate(0f);
            visualDirty = false;
        }

        public void SetClosedVisual(bool closed)
        {
            if (closedVisual == closed) return;
            closedVisual = closed;
            visualDirty = true;
        }

        private void Update()
        {
            if (!visualDirty && !hovered && !closedVisual && hoverProgress <= 0f && closedProgress <= 0f && hopTimer <= 0f)
            {
                return;
            }

            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            float target = (hovered && !closedVisual) ? 1f : 0f;
            hoverProgress = Mathf.Lerp(hoverProgress, target, 1f - Mathf.Exp(-14f * dt));
            if (Mathf.Abs(hoverProgress - target) < 0.002f) hoverProgress = target;

            float closedTarget = closedVisual ? 1f : 0f;
            closedProgress = Mathf.Lerp(closedProgress, closedTarget, 1f - Mathf.Exp(-12f * dt));
            if (Mathf.Abs(closedProgress - closedTarget) < 0.002f) closedProgress = closedTarget;

            if (hopTimer > 0f) hopTimer = Mathf.Max(0f, hopTimer - dt);

            float hopBoost = hopTimer > 0f ? Mathf.Sin((hopTimer / 0.38f) * Mathf.PI) * 0.09f : 0f;
            float baseRest = Mathf.Lerp(restScale, restScale * 0.90f, closedProgress);
            float expand = Mathf.Lerp(baseRest, hoverScale, hoverProgress) + hopBoost;
            float lift = Mathf.Clamp01(hoverProgress + hopBoost * 2.2f);
            ApplyPeelVisual(expand, lift);

            if (float.IsNaN(lastAppliedHoverProgress) || Mathf.Abs(hoverProgress - lastAppliedHoverProgress) > 0.0005f)
            {
                lastAppliedHoverProgress = hoverProgress;
                if (hintLabelGroup != null)
                {
                    hintLabelGroup.alpha = alwaysShowHint ? Mathf.Lerp(0.86f, 1f, hoverProgress) : hoverProgress * 0.94f;
                }
                if (stampIconImage != null)
                {
                    Color c = stampIconImage.color;
                    c.a = Mathf.Lerp(0.52f, 0.82f, hoverProgress);
                    stampIconImage.color = c;
                }
                if (peekMascotGroup != null)
                {
                    peekMascotGroup.alpha = hoverProgress;
                }
            }

            if (peekMascot != null && mascotCaptured)
            {
                bool posScaleChanged = float.IsNaN(lastAppliedMascotProgress)
                    || Mathf.Abs(hoverProgress - lastAppliedMascotProgress) > 0.0005f
                    || Mathf.Abs(hopBoost - lastAppliedMascotHop) > 0.0005f;
                if (posScaleChanged)
                {
                    lastAppliedMascotProgress = hoverProgress;
                    lastAppliedMascotHop = hopBoost;
                    peekMascot.anchoredPosition = Vector2.Lerp(mascotShownPos + mascotHiddenOffset, mascotShownPos, hoverProgress);
                    float ms = Mathf.Lerp(0.84f, 1f, hoverProgress) + hopBoost * 1.5f;
                    peekMascot.localScale = new Vector3(ms, ms, 1f);
                }

                if (hovered && !closedVisual)
                {
                    swayTime += dt * 3.6f;
                    float swayDeg = Mathf.Sin(swayTime) * 5.5f;
                    // 严格以设定朝向（左上 -135° / 右下 +45°）为基准轻晃
                    peekMascot.localRotation = Quaternion.Euler(0f, 0f, mascotBaseRotDeg + swayDeg);
                }
                else if (posScaleChanged)
                {
                    peekMascot.localRotation = Quaternion.Euler(0f, 0f, mascotBaseRotDeg);
                }
            }

            if (!hovered && hoverProgress <= 0f && Mathf.Approximately(closedProgress, closedTarget) && hopTimer <= 0f)
            {
                visualDirty = false;
            }
        }

        public void SetLabel(string label)
        {
            if (hintLabelText != null) hintLabelText.text = label ?? string.Empty;
        }

        public void OnPointerEnter(PointerEventData eventData) => SetHover(true);
        public void OnPointerExit(PointerEventData eventData) => SetHover(false);
        public void OnSelect(BaseEventData eventData) => SetHover(true);
        public void OnDeselect(BaseEventData eventData) => SetHover(false);

        private void SetHover(bool value)
        {
            if (hovered == value) return;
            hovered = value;
            visualDirty = true;
            HoverChanged?.Invoke(value);
        }

        private void HandleClick()
        {
            hopTimer = 0.38f;
            visualDirty = true;
            Clicked?.Invoke();
        }

        private void ApplyImmediate(float t)
        {
            EnsureVisualBindingsCaptured();
            lastAppliedExpand = float.NaN;
            lastAppliedLift = float.NaN;
            float clampedT = Mathf.Clamp01(t);
            lastAppliedHoverProgress = clampedT;
            lastAppliedMascotProgress = clampedT;
            lastAppliedMascotHop = 0f;
            float expand = Mathf.Lerp(restScale, hoverScale, clampedT);
            ApplyPeelVisual(expand, clampedT);
            if (hintLabelGroup != null) hintLabelGroup.alpha = alwaysShowHint ? Mathf.Lerp(0.86f, 1f, clampedT) : clampedT * 0.94f;
            if (stampIconImage != null)
            {
                Color c = stampIconImage.color;
                c.a = Mathf.Lerp(0.52f, 0.82f, clampedT);
                stampIconImage.color = c;
            }
            if (peekMascotGroup != null) peekMascotGroup.alpha = clampedT;
            if (peekMascot != null && mascotCaptured)
            {
                peekMascot.anchoredPosition = Vector2.Lerp(mascotShownPos + mascotHiddenOffset, mascotShownPos, clampedT);
                float ms = Mathf.Lerp(0.84f, 1f, clampedT);
                peekMascot.localScale = new Vector3(ms, ms, 1f);
                peekMascot.localRotation = Quaternion.Euler(0f, 0f, mascotBaseRotDeg);
            }
        }

        private void EnsureVisualBindingsCaptured()
        {
            if (bindingsCaptured) return;
            bindingsCaptured = true;

            if (button == null) button = GetComponent<Button>();
            if (foldScaler == null) foldScaler = transform as RectTransform;
            ResolveFlapGraphic();

            if (peekMascot != null)
            {
                mascotShownPos = peekMascot.anchoredPosition;
                mascotCaptured = true;
            }
            if (stampIconImage != null)
            {
                stampIconRect = stampIconImage.rectTransform;
                stampIconBasePos = stampIconRect.anchoredPosition;
                stampIconBaseScale = stampIconRect.localScale;
            }
            if (stampHighlightImage != null)
            {
                stampHighlightRect = stampHighlightImage.rectTransform;
                stampHighlightBasePos = stampHighlightRect.anchoredPosition;
                stampHighlightBaseScale = stampHighlightRect.localScale;
            }
            if (hintLabelGroup != null)
            {
                hintLabelRect = hintLabelGroup.GetComponent<RectTransform>();
                if (hintLabelRect != null)
                {
                    hintLabelBasePos = hintLabelRect.anchoredPosition;
                    hintLabelBaseScale = hintLabelRect.localScale;
                }
                hintOnFlap = flapGraphic != null && hintLabelGroup.transform.IsChildOf(flapGraphic.transform);
            }
        }

        private void ResolveFlapGraphic()
        {
            if (flapGraphic != null) return;
            Transform searchRoot = foldScaler != null ? foldScaler : transform;
            BootDogEarGraphic[] graphics = searchRoot.GetComponentsInChildren<BootDogEarGraphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                BootDogEarGraphic candidate = graphics[i];
                if (candidate == null || candidate == dogEarGraphic) continue;
                if (candidate.LayerMode == BootDogEarGraphic.RenderLayerMode.FlapOnly)
                {
                    flapGraphic = candidate;
                    return;
                }
            }
        }

        private void ApplyPeelVisual(float expand, float lift)
        {
            EnsureVisualBindingsCaptured();
            if (!float.IsNaN(lastAppliedExpand)
                && Mathf.Abs(expand - lastAppliedExpand) < 0.0005f
                && Mathf.Abs(lift - lastAppliedLift) < 0.0005f)
            {
                return;
            }
            lastAppliedExpand = expand;
            lastAppliedLift = lift;

            bool hasDogEar = dogEarGraphic != null || flapGraphic != null;
            if (!hasDogEar)
            {
                if (foldScaler != null)
                {
                    foldScaler.localScale = new Vector3(expand, expand, 1f);
                }
                return;
            }

            // 保持背景容器恒定 1:1 不做几何缩放，改为驱动底页区域扩张 + 纸质页脚放大并同步位移
            if (foldScaler != null && foldScaler.localScale != Vector3.one)
            {
                foldScaler.localScale = Vector3.one;
            }

            if (dogEarGraphic != null)
            {
                dogEarGraphic.SetPeelState(expand, lift);
            }
            if (flapGraphic != null && flapGraphic != dogEarGraphic)
            {
                flapGraphic.SetPeelState(expand, lift);
            }

            // 纸瓣表面附着元素（钢印与折瓣内标签）随纸质页脚同步放大并沿对角线移动；底页文字保持静止不缩放
            if (stampIconRect != null)
            {
                stampIconRect.anchoredPosition = stampIconBasePos * expand;
                stampIconRect.localScale = stampIconBaseScale * expand;
            }
            if (stampHighlightRect != null)
            {
                stampHighlightRect.anchoredPosition = stampHighlightBasePos * expand;
                stampHighlightRect.localScale = stampHighlightBaseScale * expand;
            }
            if (hintOnFlap && hintLabelRect != null)
            {
                hintLabelRect.anchoredPosition = hintLabelBasePos * expand;
                hintLabelRect.localScale = hintLabelBaseScale * expand;
            }
        }
    }
}
