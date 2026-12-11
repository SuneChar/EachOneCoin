using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Tutorial
{
    public sealed class TutorialController : MonoBehaviour
    {
        [SerializeField] private MatchCoordinator match;
        [SerializeField] private TutorialTextConfig textConfig;
        [SerializeField] private GameObject introduction;
        [SerializeField] private TMP_Text introductionText;
        [SerializeField] private Button continueButton;
        [SerializeField] private TMP_Text continueLabel;
        [SerializeField] private GameObject prompt;
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private GameObject normalMatchClock;
        [SerializeField] private GameObject normalParticipantStrip;
        private readonly TutorialProgress progress = new TutorialProgress();
        private Vector3 startPosition;
        private bool ready;
        private InputDeviceKind lastDevice;
        public bool IsModalOpen => isActiveAndEnabled && ((introduction != null && introduction.activeInHierarchy) || (!ready && match != null && match.IsTutorial));

        private IEnumerator Start()
        {
            if (match == null) { gameObject.SetActive(false); yield break; }
            while (match.Model == null && match.enabled) yield return null;
            if (!match.IsTutorial || match.Model == null) { gameObject.SetActive(false); yield break; }
            if (textConfig == null)
            {
                Debug.LogError("教程文案配置未绑定，无法显示教程。", this);
                match.Resume();
                gameObject.SetActive(false);
                yield break;
            }
            if (normalMatchClock != null) normalMatchClock.SetActive(false);
            if (normalParticipantStrip != null) normalParticipantStrip.SetActive(false);
            for (int i = 1; i < match.Characters.Length; i++) match.Characters[i].gameObject.SetActive(false);
            match.CellPainted += OnPainted;
            match.FeedEventRaised += OnFeed;
            match.AttackLanded += OnAttack;
            continueButton.onClick.AddListener(Continue);
            introduction.SetActive(true);
            prompt.SetActive(false);
            introductionText.text = textConfig.introduction;
            continueLabel.text = textConfig.startButton;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(continueButton.gameObject);
            ready = true;
        }

        private void OnDestroy()
        {
            if (continueButton != null) continueButton.onClick.RemoveListener(Continue);
            if (match == null) return;
            match.CellPainted -= OnPainted;
            match.FeedEventRaised -= OnFeed;
            match.AttackLanded -= OnAttack;
        }

        public void Continue()
        {
            if (!ready) return;
            if (progress.Step == TutorialStep.Complete)
            {
                if (SceneTransitionOverlay.BlocksGameplay) return;
                TutorialSession.MarkCompleted();
                if (!SceneTransitionOverlay.Load("BootScene")) match.Resume();
                return;
            }
            if (!progress.Complete(TutorialStep.Introduction)) return;
            introduction.SetActive(false);
            prompt.SetActive(true);
            startPosition = match.Characters[0].transform.position;
            match.Resume();
            RefreshPrompt();
        }

        private void Update()
        {
            if (!ready || match.IsPaused) return;
            if (progress.Step == TutorialStep.Movement && Vector3.Distance(startPosition, match.Characters[0].transform.position) >= 1.5f)
            {
                progress.Complete(TutorialStep.Movement);
                RefreshPrompt();
            }
            var device = InputDeviceTracker.Instance != null ? InputDeviceTracker.Instance.CurrentDevice : InputDeviceKind.KeyboardMouse;
            if (device != lastDevice) RefreshPrompt();
        }

        private void OnPainted(int id)
        {
            if (id != 0 || !progress.Complete(TutorialStep.Paint)) return;
            var position = match.Grid.WorldToCell(match.Characters[0].transform.position);
            // Place the coin several cells away so the player must extend the connected territory
            // and deliberately walk to it, rather than collecting it in the paint callback.
            var directions = new[] { new GridPosition(1, 0), new GridPosition(-1, 0), new GridPosition(0, 1), new GridPosition(0, -1) };
            var drop = position;
            foreach (var direction in directions)
            {
                bool clear = true;
                for (int distance = 1; distance <= 3; distance++)
                {
                    var cell = new GridPosition(position.X + direction.X * distance, position.Y + direction.Y * distance);
                    if (!match.Model.Grid.Contains(cell) || match.Model.Grid.IsBlocked(cell) || match.IsSpawn(cell) || match.IsObstructed(cell)) { clear = false; break; }
                    drop = cell;
                }
                if (clear) break;
                drop = position;
            }
            match.Coins.Drop(drop, 1);
            RefreshPrompt();
        }

        private void OnFeed(MatchFeedEvent evt)
        {
            if (evt.Type != MatchFeedEventType.CoinCollected || evt.PrimarySlot != 0 || !progress.Complete(TutorialStep.Pickup)) return;
            var player = match.Characters[0];
            var cell = match.Grid.WorldToCell(player.transform.position);
            GridPosition target = cell;
            var offsets = new[] { new GridPosition(3, 0), new GridPosition(-3, 0), new GridPosition(0, 3), new GridPosition(0, -3) };
            foreach (var offset in offsets)
            {
                var candidate = new GridPosition(cell.X + offset.X, cell.Y + offset.Y);
                if (match.Model.Grid.Contains(candidate) && !match.Model.Grid.IsBlocked(candidate) && !match.IsObstructed(candidate)) { target = candidate; break; }
            }
            var dummy = match.Characters[1];
            dummy.gameObject.SetActive(true);
            dummy.Teleport(match.Grid.CellToWorld(target));
            dummy.SetDisplayName(textConfig.targetName);
            RefreshPrompt();
        }

        private void OnAttack(int attacker, int target, float charge)
        {
            if (attacker != 0 || target != 1 || !progress.Complete(TutorialStep.Attack)) return;
            prompt.SetActive(false);
            introduction.SetActive(true);
            introductionText.text = textConfig.completion;
            continueLabel.text = textConfig.returnButton;
            match.Pause();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(continueButton.gameObject);
        }

        private void RefreshPrompt()
        {
            lastDevice = InputDeviceTracker.Instance != null ? InputDeviceTracker.Instance.CurrentDevice : InputDeviceKind.KeyboardMouse;
            string keys = GameplayKeyBindings.FormatKey(GameplayKeyBindings.GetKey(KeyboardAction.MoveUp)) + " / " + GameplayKeyBindings.FormatKey(GameplayKeyBindings.GetKey(KeyboardAction.MoveLeft)) + " / " + GameplayKeyBindings.FormatKey(GameplayKeyBindings.GetKey(KeyboardAction.MoveDown)) + " / " + GameplayKeyBindings.FormatKey(GameplayKeyBindings.GetKey(KeyboardAction.MoveRight));
            string move = lastDevice == InputDeviceKind.Touch ? textConfig.touchMovement : lastDevice == InputDeviceKind.Gamepad ? textConfig.gamepadMovement : textConfig.keyboardMovement.Replace("{keys}", keys);
            string attack = lastDevice == InputDeviceKind.Touch ? textConfig.touchAttack : lastDevice == InputDeviceKind.Gamepad ? textConfig.gamepadAttack : textConfig.keyboardAttack.Replace("{key}", GameplayKeyBindings.FormatKey(GameplayKeyBindings.GetKey(KeyboardAction.Attack)));
            switch (progress.Step)
            {
                case TutorialStep.Movement: promptText.text = textConfig.movement.Replace("{control}", move); break;
                case TutorialStep.Paint: promptText.text = textConfig.paint; break;
                case TutorialStep.Pickup: promptText.text = textConfig.pickup; break;
                case TutorialStep.Attack: promptText.text = textConfig.attack.Replace("{control}", attack); break;
            }
        }
    }
}
