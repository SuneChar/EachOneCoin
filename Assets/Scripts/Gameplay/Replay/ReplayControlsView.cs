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
            gameObject.SetActive(true);
            GamepadNavigation.Configure(gameObject);
        }

        public void Refresh(float elapsed, bool paused, bool failed)
        {
            statusText.text = failed ? "录像播放出错" : $"录像 {elapsed:0.0} 秒";
            pauseLabel.text = paused ? "继续" : "暂停";
            if (viewText != null && player != null) viewText.text = "视角：" + player.ViewName;
            if (panControls != null && player != null && panControls.activeSelf != player.FreeView)
            {
                panControls.SetActive(player.FreeView);
                GamepadNavigation.Configure(gameObject);
            }
        }

        private void LateUpdate()
        {
            var input = InputDeviceTracker.Instance;
            GamepadNavigation.EnsureFocus(gameObject, input != null && input.UsingGamepad);
        }

        private void ReturnToList()
        {
            ReplaySelection.ReturnToList = true;
            SceneManager.LoadScene("BootScene");
        }

        private void OnDestroy()
        {
            if (pauseButton != null && player != null) pauseButton.onClick.RemoveListener(player.TogglePause);
            if (backButton != null) backButton.onClick.RemoveListener(ReturnToList);
            if (player != null)
            {
                if (previousViewButton != null) previousViewButton.onClick.RemoveListener(player.PreviousView);
                if (nextViewButton != null) nextViewButton.onClick.RemoveListener(player.NextView);
                if (freeViewButton != null) freeViewButton.onClick.RemoveListener(player.ToggleFreeView);
            }
        }
    }
}
