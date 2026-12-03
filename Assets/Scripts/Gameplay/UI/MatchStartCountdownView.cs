using TMPro;
using UnityEngine;

namespace EachOneCoin.Gameplay
{
    public sealed class MatchStartCountdownView : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        private MatchCoordinator match;
        private string displayed;

        private void Awake()
        {
            match = FindObjectOfType<MatchCoordinator>();
            SetText(string.Empty);
        }

        private void Update()
        {
            if (match == null || match.Model == null || match.IsReplay || SceneTransitionOverlay.BlocksGameplay) { SetText(string.Empty); return; }
            if (match.IsNetworkMovementTest)
            {
                var controller = match.NetworkController;
                if (controller == null || !controller.HasScheduledStart)
                {
                    // Waiting for other participants is shown on the expanded loading scroll.
                    SetText(string.Empty);
                    return;
                }
                double remaining = controller.ScheduledStartTime - Mirror.NetworkTime.time;
                if (remaining > MatchCoordinator.StartCountdownSeconds) SetText(string.Empty);
                else if (remaining > 0d) SetText(remaining > 2d * MatchCoordinator.CountdownNumberSeconds ? "3" : remaining > MatchCoordinator.CountdownNumberSeconds ? "2" : "1");
                else SetText(remaining > -0.8d && !controller.IsRunning ? string.Empty : remaining > -0.8d ? "开始" : string.Empty);
                return;
            }
            if (match.SinglePlayerCountdownActive)
            {
                float remaining = match.SinglePlayerCountdownRemaining;
                SetText(remaining > 2f * MatchCoordinator.CountdownNumberSeconds ? "3" : remaining > MatchCoordinator.CountdownNumberSeconds ? "2" : "1");
            }
            else SetText(match.StartAnnouncementRemaining > 0f ? "开始" : string.Empty);
        }

        private void SetText(string text)
        {
            if (displayed == text) return;
            displayed = text;
            if (label != null) label.text = text;
            if (match == null || match.IsReplay || match.IsTutorial || match.ReplayAudio == null) return;
            if (text == "3" || text == "2" || text == "1") match.ReplayAudio.PlayMatchStartTick();
            else if (text == "开始") match.ReplayAudio.PlayMatchStartSignal();
        }
    }
}
