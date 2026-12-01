using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Replay
{
    public sealed class ReplayControlsView : MonoBehaviour
    {
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text pauseLabel;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Button previousViewButton, nextViewButton, freeViewButton;
        [SerializeField] private TMP_Text viewText;
        [SerializeField] private GameObject panControls;
        [SerializeField] private ReplayPanButton[] panButtons;
        [SerializeField] private Slider progressSlider;
        [SerializeField] private ReplaySeekSlider seekSlider;
        [SerializeField] private TMP_Text timeText, speedText;
        [SerializeField] private Button speedButton;
        private static readonly float[] Speeds = { 0.25f, 0.5f, 1f, 1.5f, 2f, 3f, 4f };
        private int speedIndex = 2;
        public Vector2 PanInput
        {
            get
            {
                Vector2 movement = Vector2.zero;
                if (panButtons != null) foreach (var button in panButtons) if (button != null) movement += button.Movement;
                return Vector2.ClampMagnitude(movement, 1f);
            }
        }
        private ReplayPlayer player;

        public void Bind(ReplayPlayer replayPlayer)
        {
            player = replayPlayer;
            pauseButton.onClick.AddListener(player.TogglePause);
            backButton.onClick.AddListener(ReturnToList);
            previousViewButton.onClick.AddListener(player.PreviousView);
            nextViewButton.onClick.AddListener(player.NextView);
            freeViewButton.onClick.AddListener(player.ToggleFreeView);
            seekSlider.Bind(this);
            progressSlider.onValueChanged.AddListener(OnProgressChanged);
            speedButton.onClick.AddListener(CycleSpeed);
            gameObject.SetActive(true);
            GamepadNavigation.Configure(gameObject);
        }

        public void Refresh(float elapsed, bool paused, bool failed)
        {
            statusText.text = failed ? "录像播放出错" : $"录像 {elapsed:0.0} 秒";
            pauseLabel.text = paused ? "继续" : "暂停";
            if (player != null)
            {
                if (!seekSlider.IsDragging) progressSlider.SetValueWithoutNotify(player.Duration > 0f ? elapsed / player.Duration : 0f);
                float shown = seekSlider.IsDragging ? progressSlider.value * player.Duration : elapsed;
                timeText.text = $"{FormatTime(shown)} / {FormatTime(player.Duration)}";
                speedText.text = $"{player.PlaybackSpeed:0.##}×";
            }
            if (viewText != null && player != null) viewText.text = "视角：" + player.ViewName;
            if (panControls != null && player != null && panControls.activeSelf != player.FreeView)
            {
                panControls.SetActive(player.FreeView);
                GamepadNavigation.Configure(gameObject);
            }
        }

        private static string FormatTime(float value)
        {
            int seconds = Mathf.FloorToInt(Mathf.Max(0f, value) + 0.01f);
            return $"{seconds / 60:00}:{seconds % 60:00}";
        }

        private void OnProgressChanged(float value)
        {
            if (player == null) return;
            timeText.text = $"{FormatTime(value * player.Duration)} / {FormatTime(player.Duration)}";
            if (!seekSlider.IsDragging && !Input.GetMouseButton(0) && Input.touchCount == 0) CommitSeek();
        }

        public void CommitSeek() { if (player != null) player.Seek(progressSlider.value * player.Duration); }

        private void CycleSpeed()
        {
            speedIndex = (speedIndex + 1) % Speeds.Length;
            if (player != null) player.SetPlaybackSpeed(Speeds[speedIndex]);
        }

        private void LateUpdate()
        {
            var input = InputDeviceTracker.Instance;
            GamepadNavigation.EnsureFocus(gameObject, input != null && input.UsingGamepad);
        }

        private void ReturnToList()
        {
            ReplaySelection.ReturnToList = true;
            SceneTransitionOverlay.Load("BootScene");
        }

        private void OnDestroy()
        {
            if (pauseButton != null && player != null) pauseButton.onClick.RemoveListener(player.TogglePause);
            if (backButton != null) backButton.onClick.RemoveListener(ReturnToList);
            if (progressSlider != null) progressSlider.onValueChanged.RemoveListener(OnProgressChanged);
            if (speedButton != null) speedButton.onClick.RemoveListener(CycleSpeed);
            if (player != null)
            {
                if (previousViewButton != null) previousViewButton.onClick.RemoveListener(player.PreviousView);
                if (nextViewButton != null) nextViewButton.onClick.RemoveListener(player.NextView);
                if (freeViewButton != null) freeViewButton.onClick.RemoveListener(player.ToggleFreeView);
            }
        }
    }
}
