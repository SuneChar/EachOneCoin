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
        [SerializeField, Min(0.1f)] private float displaySeconds = 3f;
        private ProgressionModel model;
        private string currentId;
        private float remaining;

        private void OnEnable()
        {
            model = GameArchitecture.Interface.GetModel<ProgressionModel>();
            if (group != null) { group.alpha = 0f; group.interactable = false; group.blocksRaycasts = false; }
        }

        private void Update()
        {
            if (model == null || group == null) return;
            if (currentId != null && !model.IsAchievementUnlocked(currentId))
            {
                currentId = null;
                group.alpha = 0f;
            }
            if (currentId != null)
            {
                remaining -= Time.unscaledDeltaTime;
                if (remaining > 0f) return;
                currentId = null;
                group.alpha = 0f;
            }
            while (model.TryTakeNotification(out var id))
            {
                AchievementRuleSpec rule = null;
                foreach (var candidate in model.Rules)
                    if (candidate.id == id) { rule = candidate; break; }
                if (rule == null) continue;
                currentId = id;
                remaining = Mathf.Max(0.1f, displaySeconds);
                if (title != null) title.text = rule.title;
                if (icon != null) { icon.sprite = rule.image != null ? rule.image : missingArtImage; icon.enabled = icon.sprite != null; }
                group.alpha = 1f;
                break;
            }
        }

        private void OnDisable()
        {
            if (model != null && currentId != null && model.IsAchievementUnlocked(currentId)) model.RestoreNotification(currentId);
            currentId = null;
            model = null;
        }
    }
}
