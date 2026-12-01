using QFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Codex
{
    // One scene-owned, non-interactive view consumes the architecture's persistent queue.
    public sealed class AchievementToastView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private Sprite missingArtImage;
        [SerializeField] private RectTransform panel;
        [SerializeField, Min(0.1f)] private float displaySeconds = 3f;
        [SerializeField, Min(0f)] private float enterSeconds = 0.4f;
        [SerializeField, Min(0f)] private float fadeOutSeconds = 0.3f;
        [SerializeField, Min(0f)] private float riseDistance = 32f;
        [SerializeField, Range(0f, 1f)] private float visibleAlpha = 0.85f;
        private ProgressionModel model;
        private string currentId;
        private float elapsed;
        private Vector2 restingPosition;

        private void OnEnable()
        {
            model = GameArchitecture.Interface.GetModel<ProgressionModel>();
            if (panel != null) restingPosition = panel.anchoredPosition;
            if (group != null) { group.alpha = 0f; group.interactable = false; group.blocksRaycasts = false; }
        }

        private void Update()
        {
            if (model == null || group == null) return;
            if (currentId != null && !model.IsAchievementUnlocked(currentId))
            {
                currentId = null;
                ResetVisual();
            }
            if (currentId != null)
            {
                elapsed += Time.unscaledDeltaTime;
                if (elapsed < Mathf.Max(0.1f, displaySeconds))
                {
                    ApplyVisual(elapsed);
                    return;
                }
                currentId = null;
                ResetVisual();
            }
            while (model.TryTakeNotification(out var id))
            {
                AchievementRuleSpec rule = null;
                foreach (var candidate in model.Rules)
                    if (candidate.id == id) { rule = candidate; break; }
                if (rule == null) continue;
                currentId = id;
                elapsed = 0f;
                if (title != null) title.text = rule.title;
                if (icon != null) { icon.sprite = rule.image != null ? rule.image : missingArtImage; icon.enabled = icon.sprite != null; }
                ApplyVisual(0f);
                break;
            }
        }

        private void ApplyVisual(float time)
        {
            EvaluateAnimation(time, displaySeconds, enterSeconds, fadeOutSeconds, riseDistance, visibleAlpha, out float offset, out float alpha);
            group.alpha = alpha;
            if (panel != null) panel.anchoredPosition = restingPosition + Vector2.up * offset;
        }

        // Normalized log easing starts quickly and slows as the panel reaches its final position.
        internal static void EvaluateAnimation(float time, float duration, float enter, float exit, float distance, float peakAlpha, out float offset, out float alpha)
        {
            duration = Mathf.Max(0.1f, duration);
            enter = Mathf.Clamp(enter, 0f, duration);
            exit = Mathf.Clamp(exit, 0f, duration - enter);
            time = Mathf.Clamp(time, 0f, duration);
            float progress = enter > 0f ? Mathf.Clamp01(time / enter) : 1f;
            float eased = Mathf.Log(1f + 9f * progress) / Mathf.Log(10f);
            offset = -Mathf.Max(0f, distance) * (1f - eased);
            alpha = Mathf.Clamp01(peakAlpha) * progress;
            if (exit > 0f && time > duration - exit)
                alpha *= Mathf.Clamp01((duration - time) / exit);
        }

        private void ResetVisual()
        {
            if (group != null) group.alpha = 0f;
            if (panel != null) panel.anchoredPosition = restingPosition;
        }

        private void OnDisable()
        {
            if (model != null && currentId != null && model.IsAchievementUnlocked(currentId)) model.RestoreNotification(currentId);
            currentId = null;
            ResetVisual();
            model = null;
        }
    }
}
