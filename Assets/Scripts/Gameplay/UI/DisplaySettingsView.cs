using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay
{
    public sealed class DisplaySettingsView : MonoBehaviour
    {
        [SerializeField] private TMP_Dropdown frameRateDropdown;
        [SerializeField] private TMP_Dropdown resolutionDropdown;
        [SerializeField] private Toggle fullScreenToggle;

        private int[] frameRates = Array.Empty<int>();
        private Vector2Int[] resolutions = Array.Empty<Vector2Int>();

        private void OnEnable()
        {
            Refresh();
            if (frameRateDropdown != null) frameRateDropdown.onValueChanged.AddListener(OnFrameRateChanged);
            if (resolutionDropdown != null) resolutionDropdown.onValueChanged.AddListener(OnResolutionChanged);
            if (fullScreenToggle != null) fullScreenToggle.onValueChanged.AddListener(OnFullScreenChanged);
        }

        private void OnDisable()
        {
            if (frameRateDropdown != null) frameRateDropdown.onValueChanged.RemoveListener(OnFrameRateChanged);
            if (resolutionDropdown != null) resolutionDropdown.onValueChanged.RemoveListener(OnResolutionChanged);
            if (fullScreenToggle != null) fullScreenToggle.onValueChanged.RemoveListener(OnFullScreenChanged);
        }

        private void Refresh()
        {
            bool desktop = DisplaySettings.IsDesktop;
            if (frameRateDropdown != null)
            {
                frameRateDropdown.gameObject.SetActive(desktop || DisplaySettings.IsMobile);
                frameRates = DisplaySettings.FrameRates(DisplaySettings.IsMobile);
                var options = new List<string>(frameRates.Length);
                foreach (int rate in frameRates) options.Add($"帧率：{rate} FPS");
                frameRateDropdown.ClearOptions();
                frameRateDropdown.AddOptions(options);
                frameRateDropdown.SetValueWithoutNotify(Math.Max(0, Array.IndexOf(frameRates, DisplaySettings.FrameRate)));
                frameRateDropdown.RefreshShownValue();
            }
            if (resolutionDropdown != null)
            {
                resolutionDropdown.gameObject.SetActive(desktop);
                if (desktop)
                {
                    resolutions = DisplaySettings.Resolutions();
                    var options = new List<string>(resolutions.Length);
                    foreach (var size in resolutions) options.Add($"分辨率：{size.x} × {size.y}");
                    resolutionDropdown.ClearOptions();
                    resolutionDropdown.AddOptions(options);
                    resolutionDropdown.interactable = resolutions.Length > 0;
                    resolutionDropdown.SetValueWithoutNotify(Math.Max(0, Array.IndexOf(resolutions, DisplaySettings.SelectedResolution())));
                    resolutionDropdown.RefreshShownValue();
                }
            }
            if (fullScreenToggle != null)
            {
                fullScreenToggle.gameObject.SetActive(desktop);
                if (desktop) fullScreenToggle.SetIsOnWithoutNotify(DisplaySettings.FullScreen);
            }
        }

        private void OnFrameRateChanged(int index)
        {
            if (index >= 0 && index < frameRates.Length) DisplaySettings.SetFrameRate(frameRates[index]);
        }

        private void OnResolutionChanged(int index)
        {
            if (index >= 0 && index < resolutions.Length) DisplaySettings.SetResolution(resolutions[index]);
        }

        private void OnFullScreenChanged(bool value)
        {
            DisplaySettings.SetFullScreen(value);
        }
    }
}
