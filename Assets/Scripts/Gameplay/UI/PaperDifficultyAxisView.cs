using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.UI
{
    /// <summary>
    /// 纸艺难度选择视图：支持单人页“横向直选印章行”（DirectOptions）与联机页“点击循环切换按钮”（CycleButton），
    /// 双向同步隐藏的后备 TMP_Dropdown，统一驱动 1/2横/3三角/4菱形阵列及 3 档/4 档配色。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaperDifficultyAxisView : MonoBehaviour
    {
        public enum DisplayMode
        {
            DirectOptions = 0,
            CycleButton = 1
        }

        public static readonly Color EmeraldColor = new Color(0.078f, 0.651f, 0.451f, 1f);        // #14A673 绿
        public static readonly Color Amber3Color = new Color(0.898f, 0.604f, 0.071f, 1f);         // #E59A12 黄（偏橙，3档用）
        public static readonly Color Yellow4Color = new Color(0.851f, 0.698f, 0.086f, 1f);        // #D9B216 黄（4档用）
        public static readonly Color Orange4Color = new Color(0.918f, 0.416f, 0.086f, 1f);        // #EA6A16 橙（4档用）
        public static readonly Color VermilionColor = new Color(0.878f, 0.196f, 0.275f, 1f);      // #E03246 红

        private static readonly Color InkPrimaryColor = new Color(0.122f, 0.133f, 0.157f, 1f);
        private static readonly Color InkMutedColor = new Color(0.122f, 0.133f, 0.157f, 0.66f);
        private static readonly Color InkSubSelectedColor = new Color(0.122f, 0.133f, 0.157f, 0.72f);
        private static readonly Color InkSubUnselectedColor = new Color(0.122f, 0.133f, 0.157f, 0.48f);
        private static readonly Color InkDisabledColor = new Color(0.122f, 0.133f, 0.157f, 0.42f);
        private static readonly Color SelectedStampBgColor = new Color(0.980f, 0.973f, 0.949f, 1f);
        private static readonly Color DisabledCardBgColor = new Color(0.953f, 0.941f, 0.906f, 0.62f);
        private static readonly Color UnselectedStampBgColor = new Color(1f, 1f, 1f, 0f);
        private static readonly Color UnselectedOutlineColor = new Color(0.122f, 0.133f, 0.157f, 0.14f);
        private const float DisabledAccentAlpha = 0.42f;

        [SerializeField] private DisplayMode mode = DisplayMode.DirectOptions;
        [SerializeField] private TMP_Dropdown backingDropdown;
        [SerializeField] private bool compactLayout;
        [SerializeField] private string valuePrefix = string.Empty;

        // DirectOptions 模式字段（单人 3/4/3/4 左对齐印章行）
        [SerializeField] private Button[] optionButtons;
        [SerializeField] private Image[] optionBackgrounds;
        [SerializeField] private Image[] optionOutlines;
        [SerializeField] private Image[] optionAccentBars;
        [SerializeField] private TMP_Text[] optionLabels;
        [SerializeField] private TMP_Text[] optionSubLabels;

        // CycleButton 模式字段（联机点击切换控件）
        [SerializeField] private Button cycleButton;
        [SerializeField] private Image cycleBackground;
        [SerializeField] private Image cycleOutline;
        [SerializeField] private Image cycleAccentBar;
        [SerializeField] private TMP_Text cycleTitleLabel;
        [SerializeField] private TMP_Text cycleValueLabel;
        [SerializeField] private Image[] diamondImages;

        private readonly Vector2[] diamondPosBuffer = new Vector2[4];
        private bool listenersBound;
        private UnityAction[] optionCallbacks;
        private UnityAction cycleCallback;
        private bool hasSynced;
        private int lastSyncedValue = -1;
        private int lastSyncedCount = -1;
        private bool lastSyncedInteractable = true;

        public DisplayMode Mode => mode;
        public TMP_Dropdown BackingDropdown => backingDropdown;
        public int OptionButtonCount => optionButtons != null ? optionButtons.Length : 0;

        public static Color ResolveTierColor(int index, int optionCount)
        {
            if (optionCount >= 4)
            {
                switch (index)
                {
                    case 0: return EmeraldColor;
                    case 1: return Yellow4Color;
                    case 2: return Orange4Color;
                    default: return VermilionColor;
                }
            }

            switch (index)
            {
                case 0: return EmeraldColor;
                case 1: return Amber3Color;
                default: return VermilionColor;
            }
        }

        public static int GetDiamondFormation(int diamondCount, bool compact, Vector2[] outPositions, out float iconSize)
        {
            int count = Mathf.Clamp(diamondCount, 1, 4);
            if (outPositions == null || outPositions.Length < 4)
            {
                iconSize = compact ? 13f : 15f;
                return count;
            }

            if (compact)
            {
                switch (count)
                {
                    case 1:
                        iconSize = 15f;
                        outPositions[0] = Vector2.zero;
                        break;
                    case 2:
                        iconSize = 13.5f;
                        outPositions[0] = new Vector2(-8f, 0f);
                        outPositions[1] = new Vector2(8f, 0f);
                        break;
                    case 3:
                        iconSize = 12f;
                        outPositions[0] = new Vector2(0f, 5.5f);
                        outPositions[1] = new Vector2(-7.5f, -5.5f);
                        outPositions[2] = new Vector2(7.5f, -5.5f);
                        break;
                    default:
                        iconSize = 11f;
                        outPositions[0] = new Vector2(0f, 7.5f);
                        outPositions[1] = new Vector2(-8f, 0f);
                        outPositions[2] = new Vector2(8f, 0f);
                        outPositions[3] = new Vector2(0f, -7.5f);
                        break;
                }
            }
            else
            {
                switch (count)
                {
                    case 1:
                        iconSize = 17.5f;
                        outPositions[0] = Vector2.zero;
                        break;
                    case 2:
                        iconSize = 16f;
                        outPositions[0] = new Vector2(-9.5f, 0f);
                        outPositions[1] = new Vector2(9.5f, 0f);
                        break;
                    case 3:
                        iconSize = 14f;
                        outPositions[0] = new Vector2(0f, 6.5f);
                        outPositions[1] = new Vector2(-9f, -6.5f);
                        outPositions[2] = new Vector2(9f, -6.5f);
                        break;
                    default:
                        iconSize = 12.5f;
                        outPositions[0] = new Vector2(0f, 9.5f);
                        outPositions[1] = new Vector2(-10f, 0f);
                        outPositions[2] = new Vector2(10f, 0f);
                        outPositions[3] = new Vector2(0f, -9.5f);
                        break;
                }
            }

            return count;
        }

        private void Awake()
        {
            BindListeners();
        }

        private void OnEnable()
        {
            BindListeners();
            SyncFromBacking(true);
        }

        private void OnDestroy()
        {
            UnbindListeners();
        }

        public void SelectOption(int index)
        {
            if (backingDropdown == null || !backingDropdown.interactable || backingDropdown.options == null || backingDropdown.options.Count == 0)
            {
                return;
            }

            int clamped = Mathf.Clamp(index, 0, backingDropdown.options.Count - 1);
            if (backingDropdown.value != clamped)
            {
                backingDropdown.value = clamped;
            }
            SyncFromBacking(true);
        }

        public void CycleNext()
        {
            if (backingDropdown == null || !backingDropdown.interactable || backingDropdown.options == null || backingDropdown.options.Count == 0)
            {
                return;
            }

            int next = (backingDropdown.value + 1) % backingDropdown.options.Count;
            backingDropdown.value = next;
            SyncFromBacking(true);
        }

        public void SyncFromBacking(bool force = false)
        {
            if (backingDropdown == null || backingDropdown.options == null || backingDropdown.options.Count == 0)
            {
                return;
            }

            int optionCount = backingDropdown.options.Count;
            int selectedIndex = Mathf.Clamp(backingDropdown.value, 0, optionCount - 1);
            bool interactable = backingDropdown.interactable;

            if (!force && hasSynced
                && lastSyncedValue == selectedIndex
                && lastSyncedCount == optionCount
                && lastSyncedInteractable == interactable)
            {
                return;
            }

            hasSynced = true;
            lastSyncedValue = selectedIndex;
            lastSyncedCount = optionCount;
            lastSyncedInteractable = interactable;

            if (mode == DisplayMode.DirectOptions)
            {
                ApplyDirectOptionsVisual(selectedIndex, optionCount, interactable);
            }
            else
            {
                ApplyCycleButtonVisual(selectedIndex, optionCount, interactable);
            }
        }

        private void ApplyDirectOptionsVisual(int selectedIndex, int optionCount, bool interactable)
        {
            int count = optionButtons != null ? optionButtons.Length : 0;
            for (int i = 0; i < count; i++)
            {
                bool isSelected = i == selectedIndex;
                Color tierColor = ResolveTierColor(i, optionCount);
                Color activeAccent = interactable
                    ? tierColor
                    : new Color(tierColor.r, tierColor.g, tierColor.b, DisabledAccentAlpha);

                Button btn = optionButtons[i];
                if (btn != null)
                {
                    btn.interactable = interactable;
                    btn.transform.localRotation = Quaternion.Euler(0f, 0f, isSelected ? 1f : 0f);
                    RectTransform btnRt = btn.transform as RectTransform;
                    if (btnRt != null)
                    {
                        Vector2 pos = btnRt.anchoredPosition;
                        pos.y = isSelected ? 2f : 0f;
                        btnRt.anchoredPosition = pos;
                    }
                }

                if (optionBackgrounds != null && i < optionBackgrounds.Length && optionBackgrounds[i] != null)
                {
                    optionBackgrounds[i].color = isSelected
                        ? (interactable ? SelectedStampBgColor : DisabledCardBgColor)
                        : UnselectedStampBgColor;
                }

                if (optionOutlines != null && i < optionOutlines.Length && optionOutlines[i] != null)
                {
                    optionOutlines[i].color = isSelected ? activeAccent : UnselectedOutlineColor;
                }

                if (optionAccentBars != null && i < optionAccentBars.Length && optionAccentBars[i] != null)
                {
                    Image bar = optionAccentBars[i];
                    bar.enabled = isSelected;
                    bar.color = isSelected ? activeAccent : Color.clear;
                }

                if (optionLabels != null && i < optionLabels.Length && optionLabels[i] != null)
                {
                    optionLabels[i].color = !interactable
                        ? InkDisabledColor
                        : (isSelected ? InkPrimaryColor : InkMutedColor);
                }

                if (optionSubLabels != null && i < optionSubLabels.Length && optionSubLabels[i] != null)
                {
                    optionSubLabels[i].color = !interactable
                        ? InkDisabledColor
                        : (isSelected ? InkSubSelectedColor : InkSubUnselectedColor);
                }
            }
        }

        private void ApplyCycleButtonVisual(int selectedIndex, int optionCount, bool interactable)
        {
            if (cycleButton != null)
            {
                cycleButton.interactable = interactable;
            }

            Color tierColor = ResolveTierColor(selectedIndex, optionCount);
            Color visualTint = interactable
                ? tierColor
                : new Color(tierColor.r, tierColor.g, tierColor.b, DisabledAccentAlpha);

            if (cycleBackground != null)
            {
                cycleBackground.color = interactable ? SelectedStampBgColor : DisabledCardBgColor;
            }

            if (cycleOutline != null)
            {
                cycleOutline.color = interactable
                    ? new Color(tierColor.r, tierColor.g, tierColor.b, 0.72f)
                    : UnselectedOutlineColor;
            }

            if (cycleAccentBar != null)
            {
                cycleAccentBar.color = visualTint;
            }

            if (cycleTitleLabel != null)
            {
                cycleTitleLabel.color = interactable ? InkMutedColor : InkDisabledColor;
            }

            if (cycleValueLabel != null)
            {
                string optionText = backingDropdown.options[selectedIndex].text;
                cycleValueLabel.text = string.IsNullOrEmpty(valuePrefix)
                    ? optionText
                    : valuePrefix + optionText;
                cycleValueLabel.color = interactable ? InkPrimaryColor : InkDisabledColor;
            }

            if (diamondImages != null && diamondImages.Length > 0)
            {
                int litCount = GetDiamondFormation(selectedIndex + 1, compactLayout, diamondPosBuffer, out float iconSize);
                int slotCount = Mathf.Min(4, diamondImages.Length);
                for (int i = 0; i < slotCount; i++)
                {
                    Image dImg = diamondImages[i];
                    if (dImg == null) continue;

                    bool active = i < litCount;
                    if (dImg.gameObject.activeSelf != active)
                    {
                        dImg.gameObject.SetActive(active);
                    }

                    if (active)
                    {
                        RectTransform rt = dImg.rectTransform;
                        rt.anchoredPosition = diamondPosBuffer[i];
                        rt.sizeDelta = new Vector2(iconSize, iconSize);
                        dImg.color = visualTint;
                    }
                }
            }
        }

        private void BindListeners()
        {
            if (listenersBound) return;
            listenersBound = true;

            if (mode == DisplayMode.DirectOptions)
            {
                if (optionButtons == null || optionButtons.Length == 0) return;
                optionCallbacks = new UnityAction[optionButtons.Length];
                for (int i = 0; i < optionButtons.Length; i++)
                {
                    if (optionButtons[i] == null) continue;
                    int targetIndex = i;
                    UnityAction cb = () => SelectOption(targetIndex);
                    optionCallbacks[i] = cb;
                    optionButtons[i].onClick.AddListener(cb);
                }
            }
            else if (cycleButton != null)
            {
                cycleCallback = CycleNext;
                cycleButton.onClick.AddListener(cycleCallback);
            }
        }

        private void UnbindListeners()
        {
            if (!listenersBound) return;
            listenersBound = false;

            if (optionButtons != null && optionCallbacks != null)
            {
                int count = Mathf.Min(optionButtons.Length, optionCallbacks.Length);
                for (int i = 0; i < count; i++)
                {
                    if (optionButtons[i] != null && optionCallbacks[i] != null)
                    {
                        optionButtons[i].onClick.RemoveListener(optionCallbacks[i]);
                    }
                }
            }
            optionCallbacks = null;

            if (cycleButton != null && cycleCallback != null)
            {
                cycleButton.onClick.RemoveListener(cycleCallback);
            }
            cycleCallback = null;
        }
    }
}
