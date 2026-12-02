using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Codex
{
    public sealed class CodexEntryCardView : MonoBehaviour
    {
        [SerializeField] private Button selectButton;
        [SerializeField] private Image cardBackground;
        [SerializeField] private Image accentBar;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text statusBadgeText;

        private string entryId;
        private Action<string> onSelected;

        private void Awake()
        {
            if (selectButton != null) selectButton.onClick.AddListener(HandleClick);
        }

        private void OnDestroy()
        {
            if (selectButton != null) selectButton.onClick.RemoveListener(HandleClick);
        }

        public void Bind(
            string id,
            string title,
            string subtitle,
            string description,
            string statusBadge,
            Color accentColor,
            Sprite icon,
            bool unlocked,
            Action<string> selectedCallback,
            bool pendingReveal = false)
        {
            entryId = id ?? string.Empty;
            onSelected = selectedCallback;

            if (titleText != null) titleText.text = title ?? string.Empty;
            if (subtitleText != null) subtitleText.text = subtitle ?? string.Empty;
            if (descriptionText != null) descriptionText.text = description ?? string.Empty;
            if (statusBadgeText != null)
            {
                statusBadgeText.text = statusBadge ?? string.Empty;
                statusBadgeText.color = unlocked ? accentColor : new Color(0.365f, 0.384f, 0.427f, 1f);
            }
            if (accentBar != null) accentBar.color = unlocked ? accentColor : new Color(0.55f, 0.56f, 0.60f, 0.6f);
            if (cardBackground != null) cardBackground.color = pendingReveal ? new Color(1f, 0.82f, 0.38f, 1f) : unlocked ? new Color(0.980f, 0.973f, 0.949f, 0.96f) : new Color(0.92f, 0.91f, 0.87f, 0.85f);
            if (iconImage != null)
            {
                iconImage.sprite = icon;
                iconImage.enabled = icon != null;
            }
        }

        private void HandleClick()
        {
            if (!string.IsNullOrEmpty(entryId))
            {
                onSelected?.Invoke(entryId);
            }
        }
    }
}
