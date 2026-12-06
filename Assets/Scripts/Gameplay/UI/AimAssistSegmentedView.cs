using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.UI
{
    /// <summary>
    /// 1:1 复刻 HTML .aim-seg 4 段纸艺直选（关 / 低 / 中 / 高），
    /// 直接同步 AimAssistSettings.Strength 与隐藏的 AimAssistDropdown，兼顾既有测试与持久化契约。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AimAssistSegmentedView : MonoBehaviour
    {
        [SerializeField] private TMP_Dropdown backingDropdown;
        [SerializeField] private Button[] segmentButtons;
        [SerializeField] private Image[] segmentBackgrounds;
        [SerializeField] private Image[] segmentBorders;
        [SerializeField] private Image[] segmentBottomBars;
        [SerializeField] private TMP_Text[] segmentLabels;

        [SerializeField] private Color unselectedBackgroundColor = new Color(1f, 1f, 1f, 0f);
        [SerializeField] private Color selectedBackgroundColor = new Color(0.980f, 0.973f, 0.949f, 1f);
        [SerializeField] private Color unselectedBorderColor = new Color(0.122f, 0.133f, 0.157f, 0.14f);
        [SerializeField] private Color selectedBorderColor = new Color(0.714f, 0.455f, 0.024f, 1f);
        [SerializeField] private Color unselectedLabelColor = new Color(0.122f, 0.133f, 0.157f, 0.72f);
        [SerializeField] private Color selectedLabelColor = new Color(0.122f, 0.133f, 0.157f, 1f);

        private bool listenersBound;

        private void Awake()
        {
            BindListeners();
        }

        private void OnEnable()
        {
            BindListeners();
            RefreshFromSettings();
        }

        private void OnDestroy()
        {
            if (segmentButtons == null || !listenersBound) return;
            for (int i = 0; i < segmentButtons.Length; i++)
            {
                if (segmentButtons[i] != null)
                {
                    segmentButtons[i].onClick.RemoveAllListeners();
                }
            }
            listenersBound = false;
        }

        private void BindListeners()
        {
            if (listenersBound || segmentButtons == null) return;
            listenersBound = true;
            for (int i = 0; i < segmentButtons.Length; i++)
            {
                int index = i;
                if (segmentButtons[i] != null)
                {
                    segmentButtons[i].onClick.AddListener(() => SelectIndex(index));
                }
            }
        }

        public void SelectIndex(int index)
        {
            int clamped = Mathf.Clamp(index, 0, 3);
            AimAssistSettings.Strength = (AimAssistStrength)clamped;
            if (backingDropdown != null)
            {
                backingDropdown.SetValueWithoutNotify(clamped);
                backingDropdown.RefreshShownValue();
            }
            ApplySelectionVisual(clamped);
        }

        public void RefreshFromSettings()
        {
            int selected = Mathf.Clamp((int)AimAssistSettings.Strength, 0, 3);
            if (backingDropdown != null)
            {
                backingDropdown.SetValueWithoutNotify(selected);
                backingDropdown.RefreshShownValue();
            }
            ApplySelectionVisual(selected);
        }

        private void ApplySelectionVisual(int selectedIndex)
        {
            int count = segmentButtons != null ? segmentButtons.Length : 0;
            for (int i = 0; i < count; i++)
            {
                bool active = i == selectedIndex;
                if (segmentBackgrounds != null && i < segmentBackgrounds.Length && segmentBackgrounds[i] != null)
                {
                    segmentBackgrounds[i].color = active ? selectedBackgroundColor : unselectedBackgroundColor;
                }
                if (segmentBorders != null && i < segmentBorders.Length && segmentBorders[i] != null)
                {
                    segmentBorders[i].color = active ? selectedBorderColor : unselectedBorderColor;
                }
                if (segmentBottomBars != null && i < segmentBottomBars.Length && segmentBottomBars[i] != null)
                {
                    segmentBottomBars[i].gameObject.SetActive(active);
                }
                if (segmentLabels != null && i < segmentLabels.Length && segmentLabels[i] != null)
                {
                    segmentLabels[i].color = active ? selectedLabelColor : unselectedLabelColor;
                }
            }
        }
    }
}
