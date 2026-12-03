using TMPro;
using UnityEngine;

namespace EachOneCoin.Gameplay
{
    [RequireComponent(typeof(TMP_Dropdown))]
    public sealed class AimAssistSettingsView : MonoBehaviour
    {
        private TMP_Dropdown dropdown;

        private void OnEnable()
        {
            if (dropdown == null) dropdown = GetComponent<TMP_Dropdown>();
            dropdown.SetValueWithoutNotify((int)AimAssistSettings.Strength);
            dropdown.RefreshShownValue();
            dropdown.onValueChanged.AddListener(OnChanged);
        }

        private void OnDisable()
        {
            if (dropdown != null) dropdown.onValueChanged.RemoveListener(OnChanged);
        }

        private void OnChanged(int value) => AimAssistSettings.Strength = (AimAssistStrength)value;
    }
}
