using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.UI
{
    /// <summary>
    /// 1:1 复刻 HTML .flat-toggle 紧凑纸艺平推机械开关：
    /// 40x20 3px 圆角矩形槽 + 14x14 方块滑块水平移动 20px + 右侧状态字。
    /// 支持 Toggle.onValueChanged 与外部 SetIsOnWithoutNotify 同步，静止时零开销。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaperRockerToggleView : MonoBehaviour
    {
        [SerializeField] private Toggle toggle;
        [SerializeField] private Image railFillImage;
        [SerializeField] private Image railBorderImage;
        [SerializeField] private RectTransform pegRect;
        [SerializeField] private Image pegImage;
        [SerializeField] private TMP_Text stateText;
        [SerializeField] private string onText = "开启";
        [SerializeField] private string offText = "关闭";
        [SerializeField] private float pegOffX = -10f;
        [SerializeField] private float pegOnX = 10f;
        [SerializeField] private Color offRailColor = new Color(0.925f, 0.910f, 0.863f, 1f);
        [SerializeField] private Color onRailColor = new Color(0.898f, 0.604f, 0.071f, 0.22f);
        [SerializeField] private Color offBorderColor = new Color(0.122f, 0.133f, 0.157f, 0.22f);
        [SerializeField] private Color onBorderColor = new Color(0.714f, 0.455f, 0.024f, 1f);
        [SerializeField] private Color offPegColor = new Color(0.122f, 0.133f, 0.157f, 0.46f);
        [SerializeField] private Color onPegColor = new Color(0.714f, 0.455f, 0.024f, 1f);

        private bool lastObservedIsOn;
        private bool initialized;
        private float currentProgress;
        private float startProgress;
        private float targetProgress;
        private float animElapsed;
        private bool animating;

        private const float AnimDuration = 0.18f;

        public Toggle Toggle => toggle;
        public TMP_Text StateText => stateText;

        private void Awake()
        {
            if (toggle == null) toggle = GetComponent<Toggle>();
        }

        private void OnEnable()
        {
            if (toggle == null) toggle = GetComponent<Toggle>();
            if (toggle != null)
            {
                toggle.onValueChanged.AddListener(HandleToggleValueChanged);
            }
            RefreshImmediate();
        }

        private void OnDisable()
        {
            if (toggle != null)
            {
                toggle.onValueChanged.RemoveListener(HandleToggleValueChanged);
            }
            animating = false;
        }

        public void SetStateTexts(string onLabel, string offLabel)
        {
            onText = onLabel ?? string.Empty;
            offText = offLabel ?? string.Empty;
            UpdateStateLabel(toggle != null && toggle.isOn);
        }

        public void RefreshImmediate()
        {
            bool isOn = toggle != null && toggle.isOn;
            lastObservedIsOn = isOn;
            initialized = true;
            currentProgress = isOn ? 1f : 0f;
            startProgress = currentProgress;
            targetProgress = currentProgress;
            animating = false;
            ApplyVisual(currentProgress, isOn);
        }

        private void HandleToggleValueChanged(bool isOn)
        {
            BeginTransition(isOn);
        }

        private void BeginTransition(bool isOn)
        {
            lastObservedIsOn = isOn;
            initialized = true;
            UpdateStateLabel(isOn);

            if (!Application.isPlaying || !isActiveAndEnabled)
            {
                currentProgress = isOn ? 1f : 0f;
                animating = false;
                ApplyVisual(currentProgress, isOn);
                return;
            }

            startProgress = currentProgress;
            targetProgress = isOn ? 1f : 0f;
            animElapsed = 0f;
            animating = true;
        }

        private void LateUpdate()
        {
            if (toggle != null)
            {
                bool cur = toggle.isOn;
                if (!initialized)
                {
                    RefreshImmediate();
                }
                else if (cur != lastObservedIsOn)
                {
                    BeginTransition(cur);
                }
            }

            if (!animating) return;

            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            animElapsed += dt;
            float t = Mathf.Clamp01(animElapsed / AnimDuration);

            // 模拟 CSS cubic-bezier(0.34, 1.48, 0.64, 1) 轻弹簧阻尼回弹
            float eased = EvaluateSpringEase(t);
            currentProgress = Mathf.LerpUnclamped(startProgress, targetProgress, eased);
            ApplyVisual(currentProgress, lastObservedIsOn);

            if (t >= 1f)
            {
                currentProgress = targetProgress;
                animating = false;
                ApplyVisual(currentProgress, lastObservedIsOn);
            }
        }

        private static float EvaluateSpringEase(float t)
        {
            float inv = 1f - t;
            // 3 次贝塞尔缓动，峰值轻微过冲约 1.06 后精准归位 1.0
            float c1 = 3f * inv * inv * t * 1.42f;
            float c2 = 3f * inv * t * t * 1.04f;
            float c3 = t * t * t;
            return c1 + c2 + c3;
        }

        private void ApplyVisual(float progress, bool isOn)
        {
            float colorT = Mathf.Clamp01(progress);

            if (pegRect != null)
            {
                Vector2 pos = pegRect.anchoredPosition;
                pos.x = Mathf.LerpUnclamped(pegOffX, pegOnX, progress);
                pegRect.anchoredPosition = pos;
            }

            if (railFillImage != null)
            {
                railFillImage.color = Color.Lerp(offRailColor, onRailColor, colorT);
            }

            if (railBorderImage != null)
            {
                railBorderImage.color = Color.Lerp(offBorderColor, onBorderColor, colorT);
            }

            if (pegImage != null)
            {
                pegImage.color = Color.Lerp(offPegColor, onPegColor, colorT);
            }

            UpdateStateLabel(isOn);
        }

        private void UpdateStateLabel(bool isOn)
        {
            if (stateText == null) return;
            string desired = isOn ? onText : offText;
            if (!string.Equals(stateText.text, desired, System.StringComparison.Ordinal))
            {
                stateText.text = desired;
            }
        }
    }
}
