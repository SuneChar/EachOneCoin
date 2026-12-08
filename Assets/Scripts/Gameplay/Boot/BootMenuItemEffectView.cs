using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Boot
{
    public sealed class BootMenuItemEffectView : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        ISelectHandler, IDeselectHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private BootHoverAction hoverAction = BootHoverAction.None;
        [SerializeField] private bool isStartButton;
        [SerializeField] private RectTransform animRoot;
        [SerializeField] private RectTransform navDot;
        [SerializeField] private Image navDotImage;
        [SerializeField] private RectTransform navDash;
        [SerializeField] private Image navDashImage;
        [SerializeField] private RectTransform textPairRoot;
        [SerializeField] private TMP_Text zhLabel;
        [SerializeField] private TMP_Text enLabel;

        private static readonly Color InkRestZh = new Color(0.122f, 0.133f, 0.157f, 0.80f);
        private static readonly Color InkHoverZh = new Color(0.078f, 0.086f, 0.102f, 1f);
        private static readonly Color InkRestEn = new Color(0.122f, 0.133f, 0.157f, 0.40f);
        private static readonly Color DotRest = new Color(0.122f, 0.133f, 0.157f, 0.42f);
        private static readonly Color DashRest = new Color(0.122f, 0.133f, 0.157f, 0.34f);
        private static readonly Color Vermilion = new Color(0.878f, 0.196f, 0.275f, 1f);

        private IBootHoverSink hoverSink;
        private BootAnchorFollower anchorFollower;
        private bool hovered;
        private bool pressed;
        private float hoverBlend;
        private Vector2 baseTextPos;
        private Vector2 baseAnimPos;
        private float baseNavDashWidth = 14f;
        private Vector3 baseNavDashScale = Vector3.one;
        private bool baseCaptured;

        public void ConfigureHoverSink(IBootHoverSink sink)
        {
            hoverSink = sink;
        }

        private void Awake()
        {
            if (animRoot == null) animRoot = transform as RectTransform;
            anchorFollower = GetComponent<BootAnchorFollower>();
            CaptureBases();
        }

        private void OnEnable()
        {
            hovered = false;
            pressed = false;
            hoverBlend = 0f;
            ApplyVisuals(0f);
        }

        private void OnDisable()
        {
            if (hovered && hoverSink != null)
            {
                hoverSink.SetHoverAction(BootHoverAction.None);
            }
            hovered = false;
            pressed = false;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float target = hovered ? 1f : 0f;
            if (!Mathf.Approximately(hoverBlend, target) || pressed)
            {
                hoverBlend = Mathf.Lerp(hoverBlend, target, 1f - Mathf.Exp(-16f * dt));
                if (Mathf.Abs(hoverBlend - target) < 0.002f) hoverBlend = target;
                ApplyVisuals(hoverBlend);
            }
        }

        public void OnPointerEnter(PointerEventData eventData) => SetHover(true);
        public void OnPointerExit(PointerEventData eventData) { pressed = false; SetHover(false); }
        public void OnSelect(BaseEventData eventData) => SetHover(true);
        public void OnDeselect(BaseEventData eventData) { pressed = false; SetHover(false); }
        public void OnPointerDown(PointerEventData eventData) { pressed = true; ApplyVisuals(hoverBlend); }
        public void OnPointerUp(PointerEventData eventData) { pressed = false; ApplyVisuals(hoverBlend); }

        private void SetHover(bool value)
        {
            if (hovered == value) return;
            hovered = value;
            if (hoverSink == null) hoverSink = GetComponentInParent<IBootHoverSink>();
            if (hoverSink != null)
            {
                BootHoverAction action = hovered ? ResolveHoverAction() : BootHoverAction.None;
                hoverSink.SetHoverAction(action);
            }
        }

        private BootHoverAction ResolveHoverAction()
        {
            if (isStartButton && hoverSink != null)
            {
                return hoverSink.CurrentPlayMode == BootPlayMode.Lan ? BootHoverAction.StartLan : BootHoverAction.StartSolo;
            }
            return hoverAction;
        }

        private void CaptureBases()
        {
            if (baseCaptured) return;
            baseCaptured = true;
            if (anchorFollower == null) anchorFollower = GetComponent<BootAnchorFollower>();
            if (textPairRoot != null) baseTextPos = textPairRoot.anchoredPosition;
            if (animRoot != null) baseAnimPos = animRoot.anchoredPosition;
            if (navDash != null)
            {
                baseNavDashWidth = navDash.sizeDelta.x > 0.1f ? navDash.sizeDelta.x : 14f;
                baseNavDashScale = navDash.localScale;
            }
        }

        private void ApplyVisuals(float t)
        {
            CaptureBases();
            if (isStartButton)
            {
                if (animRoot != null)
                {
                    float scale = pressed ? 0.97f : Mathf.Lerp(1f, 1.035f, t);
                    if (anchorFollower != null) anchorFollower.SetScaleMultiplier(scale);
                    else animRoot.localScale = new Vector3(scale, scale, 1f);
                }
                return;
            }

            if (anchorFollower != null)
            {
                anchorFollower.SetScaleMultiplier(pressed ? 0.97f : 1f);
            }
            else if (animRoot != null)
            {
                float scale = pressed ? 0.97f : 1f;
                animRoot.localScale = new Vector3(scale, scale, 1f);
            }

            if (navDot != null)
            {
                navDot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 45f, t));
                float ds = Mathf.Lerp(1f, 1.25f, t);
                navDot.localScale = new Vector3(ds, ds, 1f);
            }
            if (navDotImage != null) navDotImage.color = Color.Lerp(DotRest, Vermilion, t);

            if (navDash != null)
            {
                float widthScale = Mathf.Lerp(1f, 26f / baseNavDashWidth, t);
                navDash.localScale = new Vector3(baseNavDashScale.x * widthScale, baseNavDashScale.y, baseNavDashScale.z);
            }
            if (navDashImage != null) navDashImage.color = Color.Lerp(DashRest, Vermilion, t);

            if (textPairRoot != null)
            {
                textPairRoot.anchoredPosition = baseTextPos + new Vector2(Mathf.Lerp(0f, 6f, t), 0f);
            }
            if (zhLabel != null) zhLabel.color = Color.Lerp(InkRestZh, InkHoverZh, t);
            if (enLabel != null) enLabel.color = Color.Lerp(InkRestEn, new Color(Vermilion.r, Vermilion.g, Vermilion.b, 0.85f), t);
        }
    }
}
