using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay
{
    // Punches a red charge number onto the right side of the screen when the local player connects,
    // centred inside a burning impact ring, and reuses the same slot for the death message.
    // One instance is reused; a new hit restarts the animation instead of stacking labels.
    public sealed class CritNumberView : MonoBehaviour
    {
        private static readonly Color CoolColor = new Color(1f, 0.38f, 0.16f);
        private static readonly Color HotColor = new Color(1f, 0.05f, 0.05f);
        private static readonly Color FlameCool = new Color(1f, 0.55f, 0.15f, 1f);
        private static readonly Color FlameHot = new Color(1f, 0.92f, 0.5f, 1f);
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform valueRoot;
        [SerializeField] private TMP_Text valueLabel;
        [SerializeField] private TMP_Text captionLabel;
        [SerializeField] private Image impactRing;
        [SerializeField] private RectTransform shakeRoot;
        [SerializeField] private Image[] flames;
        [SerializeField] private Image[] embers;
        [SerializeField] private RectTransform flameRoot;
        [SerializeField, Min(0.01f)] private float popInSeconds = 0.09f;
        [SerializeField, Min(0.01f)] private float settleSeconds = 0.1f;
        [SerializeField, Min(0f)] private float holdSeconds = 0.5f;
        [SerializeField, Min(0.01f)] private float fadeSeconds = 0.35f;
        [SerializeField, Min(0f)] private float riseDistance = 46f;
        [SerializeField, Min(0f)] private float verticalJitter = 40f;
        [SerializeField, Min(0f)] private float shakeAmplitude = 7f;
        [SerializeField, Min(1f)] private float fullChargeScale = 1.35f;
        [SerializeField, Min(0f)] private float flameRise = 150f;
        [SerializeField, Min(0f)] private float flameSpread = 34f;
        [SerializeField, Min(0f)] private float emberRise = 220f;
        [SerializeField, Min(0f)] private float emberSpread = 74f;
        [SerializeField, Min(0.01f)] private float flameCycleSeconds = 0.55f;
        private readonly Vector2[] flameAnchors = new Vector2[8];
        private readonly Vector2[] emberAnchors = new Vector2[8];
        private readonly float[] flameOffsets = new float[8];
        private readonly float[] emberOffsets = new float[8];
        private readonly float[] flameScale = new float[8];
        private readonly float[] flamePhase = new float[8];
        private readonly float[] emberPhase = new float[8];
        private float elapsed;
        private float totalSeconds;
        private float authoredBaseY;
        private float activeStartY;
        private float currentValue;
        private bool showing;
        private bool deathMessage;
        private float baseFontSize;

        private void Awake()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            if (valueRoot == null && valueLabel != null) valueRoot = valueLabel.rectTransform;
            if (shakeRoot == null) shakeRoot = valueRoot;
            if (valueRoot != null)
            {
                authoredBaseY = valueRoot.anchoredPosition.y;
                activeStartY = authoredBaseY;
            }
            if (valueLabel != null) baseFontSize = valueLabel.fontSize;
            CaptureAnchors(flames, flameAnchors);
            CaptureAnchors(embers, emberAnchors);
            Hide();
        }

        public bool IsShowing => showing;

        private static void CaptureAnchors(Image[] images, Vector2[] anchors)
        {
            if (images == null) return;
            for (int i = 0; i < images.Length && i < anchors.Length; i++)
                if (images[i] != null) anchors[i] = images[i].rectTransform.anchoredPosition;
        }

        public void Show(float charge)
        {
            float ratio = float.IsNaN(charge) ? 0f : Mathf.Clamp01(charge);
            currentValue = Mathf.RoundToInt(ratio * 100f);
            deathMessage = false;
            if (valueLabel != null)
            {
                valueLabel.text = currentValue.ToString("0");
                valueLabel.fontSize = baseFontSize;
                valueLabel.color = Color.Lerp(CoolColor, HotColor, ratio);
            }
            if (captionLabel != null)
            {
                captionLabel.text = currentValue >= 100 ? "满蓄力暴击" : "蓄力命中";
                captionLabel.color = new Color(1f, 0.78f, 0.62f);
            }
            if (impactRing != null)
            {
                var color = Color.Lerp(CoolColor, HotColor, ratio);
                impactRing.color = new Color(color.r, color.g, color.b, 0.85f);
                impactRing.enabled = true;
            }
            SetBurning(true, ratio);
            Restart();
        }

        // The death message replaces the number in the same slot; no ring, no fire.
        public void ShowDeath(string message)
        {
            deathMessage = true;
            currentValue = 0f;
            if (valueLabel != null)
            {
                valueLabel.text = message;
                valueLabel.fontSize = baseFontSize * 0.42f;
                valueLabel.color = new Color(1f, 0.32f, 0.3f);
            }
            if (captionLabel != null)
            {
                captionLabel.text = "等待复活";
                captionLabel.color = new Color(0.85f, 0.85f, 0.85f);
            }
            if (impactRing != null) impactRing.enabled = false;
            SetBurning(false, 0f);
            Restart();
        }

        private void Restart()
        {
            if (valueRoot != null)
            {
                var position = valueRoot.anchoredPosition;
                activeStartY = authoredBaseY + Random.Range(-verticalJitter, verticalJitter);
                position.y = activeStartY;
                valueRoot.anchoredPosition = position;
                valueRoot.localScale = Vector3.one * 0.4f;
            }
            totalSeconds = popInSeconds + settleSeconds + holdSeconds + fadeSeconds;
            elapsed = 0f;
            showing = true;
            if (group != null) { group.alpha = 1f; group.blocksRaycasts = false; group.interactable = false; }
            gameObject.SetActive(true);
        }

        private void SetBurning(bool burning, float ratio)
        {
            if (flames != null)
            {
                for (int i = 0; i < flames.Length; i++)
                {
                    if (flames[i] == null) continue;
                    // The random spread is kept separately; the anchor y is the flame's resting height.
                    flamePhase[i] = Random.Range(0f, 1f);
                    flameOffsets[i] = Random.Range(-flameSpread, flameSpread);
                    flameScale[i] = Random.Range(0.7f, 1.15f);
                    flames[i].rectTransform.anchoredPosition = flameAnchors[i] + new Vector2(flameOffsets[i], 0f);
                    flames[i].color = Color.Lerp(FlameCool, FlameHot, ratio) * new Color(1f, 1f, 1f, burning ? 1f : 0f);
                    flames[i].enabled = burning;
                }
            }
            if (embers != null)
            {
                for (int i = 0; i < embers.Length; i++)
                {
                    if (embers[i] == null) continue;
                    emberPhase[i] = Random.Range(0f, 1f);
                    emberOffsets[i] = Random.Range(-emberSpread, emberSpread);
                    embers[i].rectTransform.anchoredPosition = emberAnchors[i] + new Vector2(emberOffsets[i], 0f);
                    embers[i].color = new Color(1f, 0.72f, 0.28f, burning ? 1f : 0f);
                    embers[i].enabled = burning;
                }
            }
            if (flameRoot != null) flameRoot.gameObject.SetActive(burning);
        }

        public void Hide()
        {
            showing = false;
            elapsed = 0f;
            if (group != null) group.alpha = 0f;
            if (impactRing != null) impactRing.enabled = false;
            if (valueLabel != null) valueLabel.fontSize = baseFontSize;
            if (valueRoot != null)
            {
                valueRoot.localScale = Vector3.one;
                var position = valueRoot.anchoredPosition;
                position.y = authoredBaseY;
                valueRoot.anchoredPosition = position;
            }
            activeStartY = authoredBaseY;
            if (shakeRoot != null) shakeRoot.anchoredPosition = Vector2.zero;
            SetBurning(false, 0f);
        }

        private void Update()
        {
            if (!showing) return;
            elapsed += Time.unscaledDeltaTime;
            AnimateScale();
            AnimateRise();
            AnimateShake();
            AnimateFire();
            if (elapsed >= totalSeconds - fadeSeconds && group != null)
                group.alpha = Mathf.Clamp01((totalSeconds - elapsed) / Mathf.Max(0.01f, fadeSeconds));
            if (impactRing != null && impactRing.enabled)
            {
                float afterPop = Mathf.Max(0f, elapsed - popInSeconds - settleSeconds);
                var ringColor = impactRing.color;
                ringColor.a = Mathf.Clamp01(1f - afterPop / Mathf.Max(0.01f, holdSeconds + fadeSeconds)) * 0.85f;
                impactRing.color = ringColor;
            }
            if (elapsed < totalSeconds) return;
            Hide();
        }

        private void AnimateScale()
        {
            if (valueRoot == null) return;
            float peak = Mathf.Lerp(1.2f, fullChargeScale, currentValue / 100f);
            if (elapsed < popInSeconds)
            {
                float eased = 1f - Mathf.Pow(1f - elapsed / popInSeconds, 3f);
                valueRoot.localScale = Vector3.one * Mathf.Lerp(0.4f, peak, eased);
                return;
            }
            if (elapsed < popInSeconds + settleSeconds)
            {
                float progress = (elapsed - popInSeconds) / settleSeconds;
                valueRoot.localScale = Vector3.one * Mathf.Lerp(peak, 1f, Mathf.SmoothStep(0f, 1f, progress));
                return;
            }
            // A subtle heat wobble keeps the number alive while it burns.
            float wobble = deathMessage ? 0.012f : 0.03f;
            valueRoot.localScale = Vector3.one * (1f + Mathf.Sin(elapsed * 24f) * wobble);
        }

        private void AnimateRise()
        {
            if (valueRoot == null) return;
            float afterPop = Mathf.Max(0f, elapsed - popInSeconds - settleSeconds);
            var position = valueRoot.anchoredPosition;
            position.y = activeStartY + Mathf.Clamp01(afterPop / Mathf.Max(0.01f, holdSeconds + fadeSeconds)) * riseDistance;
            valueRoot.anchoredPosition = position;
        }

        private void AnimateShake()
        {
            if (shakeRoot == null) return;
            float remaining = Mathf.Clamp01(1f - elapsed / Mathf.Max(0.01f, totalSeconds));
            float amount = currentValue >= 100 ? shakeAmplitude * remaining : deathMessage ? shakeAmplitude * 0.35f * remaining : 0f;
            shakeRoot.anchoredPosition = amount > 0f
                ? new Vector2(Mathf.Sin(elapsed * 90f) * amount, Mathf.Cos(elapsed * 70f) * amount * 0.5f)
                : Vector2.zero;
        }

        private void AnimateFire()
        {
            if (flames == null || flames.Length == 0) return;
            float life = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, totalSeconds));
            for (int i = 0; i < flames.Length; i++)
            {
                var flame = flames[i];
                if (flame == null || !flame.enabled) continue;
                float phase = Mathf.Repeat(flamePhase[i] + elapsed / flameCycleSeconds, 1f);
                flame.rectTransform.anchoredPosition = new Vector2(flameOffsets[i] + Mathf.Sin((elapsed + flamePhase[i]) * 7f) * 3f,
                    flameAnchors[i].y + phase * flameRise);
                // Flicker: the tongue pulses in width and height as it rises.
                float flicker = 0.8f + Mathf.Sin((flamePhase[i] + elapsed * 9f) * Mathf.PI * 2f) * 0.22f;
                flame.rectTransform.localScale = new Vector3(flameScale[i] * flicker, flameScale[i] * (1f + phase * 0.45f), 1f);
                var color = flame.color;
                color.a = (1f - phase) * (1f - life * 0.6f);
                flame.color = color;
            }
            if (embers == null) return;
            for (int i = 0; i < embers.Length; i++)
            {
                var ember = embers[i];
                if (ember == null || !ember.enabled) continue;
                float phase = Mathf.Repeat(emberPhase[i] + elapsed / (flameCycleSeconds * 1.6f), 1f);
                ember.rectTransform.anchoredPosition = new Vector2(emberOffsets[i] + Mathf.Sin((elapsed + emberPhase[i] * 7f) * 6f) * 12f,
                    emberAnchors[i].y + phase * emberRise);
                var color = ember.color;
                color.a = (1f - phase) * (1f - life * 0.5f);
                ember.color = color;
            }
        }
    }
}
