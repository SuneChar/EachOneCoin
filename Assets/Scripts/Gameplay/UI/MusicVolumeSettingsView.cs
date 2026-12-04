using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay
{
    public sealed class MusicVolumeSettingsView : MonoBehaviour
    {
        [SerializeField] private Slider slider;
        [SerializeField] private TMP_Text valueText;
        private GameAudio audio;

        private void OnEnable()
        {
            audio = FindObjectOfType<GameAudio>();
            if (slider == null || audio == null) return;
            slider.SetValueWithoutNotify(audio.MusicVolume);
            UpdateLabel(audio.MusicVolume);
            slider.onValueChanged.AddListener(SetMusicVolume);
        }

        private void OnDisable()
        {
            if (slider != null) slider.onValueChanged.RemoveListener(SetMusicVolume);
            audio = null;
        }

        private void SetMusicVolume(float value)
        {
            if (audio == null) return;
            audio.SetMusicVolume(value);
            UpdateLabel(audio.MusicVolume);
        }

        private void UpdateLabel(float value)
        {
            if (valueText != null) valueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
        }
    }
}
