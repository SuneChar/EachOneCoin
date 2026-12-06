using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay
{
    public sealed class KeyboardBindingsPaperViewRefs : MonoBehaviour
    {
        [SerializeField] private Image[] bindingRowBackgrounds;
        [SerializeField] private TMP_Text[] bindingRowLabels;
        [SerializeField] private TMP_Text[] bindingActionLabels;
        [SerializeField] private Button keyboardTabButton;
        [SerializeField] private TMP_Text keyboardTabLabel;
        [SerializeField] private Image keyboardTabUnderline;
        [SerializeField] private TMP_Text gamepadTabLabel;
        [SerializeField] private Image deviceTabUnderline;
        [SerializeField] private Color normalKeycapColor = new Color(0.925f, 0.910f, 0.863f, 1f);
        [SerializeField] private Color capturingKeycapColor = new Color(0.878f, 0.196f, 0.275f, 1f);
        [SerializeField] private Color normalTextColor = new Color(0.122f, 0.133f, 0.157f, 1f);
        [SerializeField] private Color capturingTextColor = new Color(1f, 0.992f, 0.973f, 1f);
        [SerializeField] private Color normalMessageColor = new Color(0.122f, 0.133f, 0.157f, 0.46f);
        [SerializeField] private Color successMessageColor = new Color(0.078f, 0.651f, 0.451f, 1f);
        [SerializeField] private Color errorMessageColor = new Color(0.710f, 0.125f, 0.200f, 1f);
        [SerializeField] private Color activeTabColor = new Color(0.110f, 0.369f, 0.890f, 1f);
        [SerializeField] private Color inactiveTabColor = new Color(0.122f, 0.133f, 0.157f, 0.46f);

        public Image[] BindingRowBackgrounds => bindingRowBackgrounds;
        public TMP_Text[] BindingRowLabels => bindingRowLabels;
        public TMP_Text[] BindingActionLabels => bindingActionLabels;
        public Button KeyboardTabButton => keyboardTabButton;
        public Image DeviceTabUnderline => deviceTabUnderline;
        public Color NormalKeycapColor => normalKeycapColor;
        public Color CapturingKeycapColor => capturingKeycapColor;
        public Color NormalTextColor => normalTextColor;
        public Color CapturingTextColor => capturingTextColor;
        public Color NormalMessageColor => normalMessageColor;
        public Color SuccessMessageColor => successMessageColor;
        public Color ErrorMessageColor => errorMessageColor;

        public bool HasDualDeviceTabs => keyboardTabButton != null;
        public bool HasSeparateActionLabels => bindingActionLabels != null && bindingActionLabels.Length > 0 && bindingActionLabels[0] != null;

        public void SetActionLabel(int index, string actionName)
        {
            if (bindingActionLabels == null || index < 0 || index >= bindingActionLabels.Length) return;
            TMP_Text lbl = bindingActionLabels[index];
            if (lbl != null)
            {
                lbl.text = actionName ?? string.Empty;
            }
        }

        public void ApplyDeviceTabState(bool gamepadMode)
        {
            if (keyboardTabLabel != null)
            {
                keyboardTabLabel.color = gamepadMode ? inactiveTabColor : activeTabColor;
            }
            if (keyboardTabUnderline != null)
            {
                keyboardTabUnderline.enabled = !gamepadMode;
            }
            if (gamepadTabLabel != null)
            {
                gamepadTabLabel.color = gamepadMode ? activeTabColor : inactiveTabColor;
            }
            if (deviceTabUnderline != null)
            {
                deviceTabUnderline.enabled = gamepadMode;
            }
        }

        public void ApplyRowStates(int waitingForIndex, int visibleCount)
        {
            if (bindingRowBackgrounds != null)
            {
                for (int i = 0; i < bindingRowBackgrounds.Length; i++)
                {
                    Image bg = bindingRowBackgrounds[i];
                    if (bg == null) continue;
                    bool isCapturing = waitingForIndex >= 0 && i == waitingForIndex && i < visibleCount;
                    bg.color = isCapturing ? capturingKeycapColor : normalKeycapColor;
                }
            }

            if (bindingRowLabels != null)
            {
                for (int i = 0; i < bindingRowLabels.Length; i++)
                {
                    TMP_Text label = bindingRowLabels[i];
                    if (label == null) continue;
                    bool isCapturing = waitingForIndex >= 0 && i == waitingForIndex && i < visibleCount;
                    label.color = isCapturing ? capturingTextColor : normalTextColor;
                }
            }
        }

        public void ApplyMessageTone(TMP_Text messageText, bool isError, bool isSuccess)
        {
            if (messageText == null) return;
            if (isError)
            {
                messageText.color = errorMessageColor;
            }
            else if (isSuccess)
            {
                messageText.color = successMessageColor;
            }
            else
            {
                messageText.color = normalMessageColor;
            }
        }
    }
}
