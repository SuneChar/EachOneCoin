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

        public Button Button => button;
        public event Action Clicked;
        public event Action<bool> HoverChanged;

        private void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (foldScaler == null) foldScaler = transform as RectTransform;
            if (peekMascot != null)
            {
                mascotShownPos = peekMascot.anchoredPosition;
                mascotCaptured = true;
            }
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
            float scale = Mathf.Lerp(baseRest, hoverScale, hoverProgress) + hopBoost;
            if (foldScaler != null)
            {
                foldScaler.localScale = new Vector3(scale, scale, 1f);
            }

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

            if (peekMascot != null && mascotCaptured)
            {
                swayTime += dt * 3.6f;
                float swayDeg = (hovered && !closedVisual) ? Mathf.Sin(swayTime) * 5.5f : 0f;
                peekMascot.anchoredPosition = Vector2.Lerp(mascotShownPos + mascotHiddenOffset, mascotShownPos, hoverProgress);
                float ms = Mathf.Lerp(0.84f, 1f, hoverProgress) + hopBoost * 1.5f;
                peekMascot.localScale = new Vector3(ms, ms, 1f);
                // 严格以设定朝向（左上 -135° / 右下 +45°）为基准轻晃
                peekMascot.localRotation = Quaternion.Euler(0f, 0f, mascotBaseRotDeg + swayDeg);
            }
            if (peekMascotGroup != null)
            {
                peekMascotGroup.alpha = hoverProgress;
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
            if (foldScaler != null) foldScaler.localScale = Vector3.one * Mathf.Lerp(restScale, hoverScale, t);
            if (hintLabelGroup != null) hintLabelGroup.alpha = alwaysShowHint ? 0.88f : t;
            if (peekMascotGroup != null) peekMascotGroup.alpha = t;
            if (peekMascot != null && mascotCaptured)
            {
                peekMascot.anchoredPosition = Vector2.Lerp(mascotShownPos + mascotHiddenOffset, mascotShownPos, t);
                peekMascot.localRotation = Quaternion.Euler(0f, 0f, mascotBaseRotDeg);
            }
        }
    }
}
