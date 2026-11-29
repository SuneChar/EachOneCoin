using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Boot
{
    public sealed class BootStartModeToggleView : MonoBehaviour
    {
        [SerializeField] private Button soloTabButton;
        [SerializeField] private Button lanTabButton;
        [SerializeField] private Image soloTabBackground;
        [SerializeField] private Image lanTabBackground;
        [SerializeField] private TMP_Text soloTabLabel;
        [SerializeField] private TMP_Text lanTabLabel;
        [SerializeField] private Image startButtonBackground;

        [SerializeField] private Color soloAccentColor = new Color(0.878f, 0.196f, 0.275f, 1f);
        [SerializeField] private Color lanAccentColor = new Color(0.110f, 0.369f, 0.890f, 1f);
        [SerializeField] private Color soloStartButtonTint = new Color(0.84f, 0.21f, 0.28f, 1f);
        [SerializeField] private Color lanStartButtonTint = new Color(0.11f, 0.37f, 0.89f, 1f);
        [SerializeField] private Color inactiveTabColor = new Color(0.953f, 0.941f, 0.906f, 0f);
        [SerializeField] private Color activeTextColor = new Color(1f, 0.992f, 0.973f, 1f);
        [SerializeField] private Color inactiveTextColor = new Color(0.122f, 0.133f, 0.157f, 0.65f);

        private BootPlayMode currentMode = BootPlayMode.Solo;
        private bool bound;

        public BootPlayMode CurrentMode => currentMode;
        public event Action<BootPlayMode> ModeChanged;

        private void Awake()
        {
            Bind();
            RefreshVisuals();
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void Update()
        {
            if (!Application.isFocused || !gameObject.activeInHierarchy) return;
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                ToggleMode();
            }
            else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
            {
                SetMode(BootPlayMode.Solo, true);
            }
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
            {
                SetMode(BootPlayMode.Lan, true);
            }
        }

        public void ApplyTheme(BootMenuThemeConfig theme)
        {
            if (theme == null) return;
            soloAccentColor = theme.factionRed;
            lanAccentColor = theme.factionBlue;
            activeTextColor = theme.inkOnDarkAccent;
            RefreshVisuals();
        }

        public void BindStartButtonImage(Image target)
        {
            startButtonBackground = target;
            RefreshVisuals();
        }

        public void SetMode(BootPlayMode mode, bool notify = true)
        {
            if (currentMode == mode)
            {
                RefreshVisuals();
                return;
            }
            currentMode = mode;
            RefreshVisuals();
            if (notify) ModeChanged?.Invoke(currentMode);
        }

        public void ToggleMode()
        {
            SetMode(currentMode == BootPlayMode.Solo ? BootPlayMode.Lan : BootPlayMode.Solo, true);
        }

        private void Bind()
        {
            if (bound) return;
            bound = true;
            if (soloTabButton != null) soloTabButton.onClick.AddListener(SelectSolo);
            if (lanTabButton != null) lanTabButton.onClick.AddListener(SelectLan);
        }

        private void Unbind()
        {
            if (!bound) return;
            bound = false;
            if (soloTabButton != null) soloTabButton.onClick.RemoveListener(SelectSolo);
            if (lanTabButton != null) lanTabButton.onClick.RemoveListener(SelectLan);
        }

        private void SelectSolo() => SetMode(BootPlayMode.Solo, true);
        private void SelectLan() => SetMode(BootPlayMode.Lan, true);

        private void RefreshVisuals()
        {
            bool isSolo = currentMode == BootPlayMode.Solo;
            if (soloTabBackground != null) soloTabBackground.color = isSolo ? soloAccentColor : inactiveTabColor;
            if (lanTabBackground != null) lanTabBackground.color = !isSolo ? lanAccentColor : inactiveTabColor;
            if (soloTabLabel != null) soloTabLabel.color = isSolo ? activeTextColor : inactiveTextColor;
            if (lanTabLabel != null) lanTabLabel.color = !isSolo ? activeTextColor : inactiveTextColor;
            if (startButtonBackground != null) startButtonBackground.color = isSolo ? soloStartButtonTint : lanStartButtonTint;
        }
    }
}
