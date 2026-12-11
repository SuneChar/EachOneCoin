using System;
using System.Collections.Generic;
using System.Text;
using EachOneCoin.Gameplay.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay
{
    [DefaultExecutionOrder(-100)]
    public sealed class ArenaGameUI : MonoBehaviour
    {
        private static readonly string[] FallbackMineNames = { "矿点1", "矿点2", "矿点3", "矿点4" };
        private static readonly Color ResultVictoryAccentColor = new Color(0.8980392f, 0.6039216f, 0.07058824f, 1f);
        private static readonly Color ResultDefeatAccentColor = new Color(0.8784314f, 0.19607843f, 0.27450982f, 1f);
        private static readonly Color ResultLanAccentColor = new Color(0.10980392f, 0.36862746f, 0.8901961f, 1f);
        private const float MinimapStripGap = 8f;
        private const float LanWaitingExitCooldownSeconds = 0.6f;

        [SerializeField] private MatchCoordinator match;
        [SerializeField] private GameAudio gameAudio;
        [SerializeField] private GameObject hudPanel, pausePanel, settingsPanel, resultPanel;
        [SerializeField] private GameObject singlePlayerVictoryPanel;
        [SerializeField] private Button victoryExitButton, victorySpectateButton;
        [SerializeField] private TMP_Text victoryExitText;
        [SerializeField, Min(0f)] private float victoryExitDelay = 5f;
        [SerializeField] private TMP_Text resultText, resultCoinsText, volumeValueText;
        [SerializeField] private HealthHeartsView healthHeartsView;
        [SerializeField] private ArcStaminaBarView arcStaminaBarView;
        [SerializeField] private ArenaMinimapView minimapView;
        [SerializeField] private ParticipantHudStripView participantStripView;
        [SerializeField] private LocalCoinCounterView localCoinCounterView;
        [SerializeField] private CenterBannerPromptView centerBannerView;
        [SerializeField] private MatchClockAndMineView clockAndMineView;
        [SerializeField] private MatchEventFeedView eventFeedView;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Toggle promptsToggle;
        [SerializeField] private Toggle joystickModeToggle;
        [SerializeField] private Button keyboardBindingsButton;
        [SerializeField] private KeyboardBindingsPanel keyboardBindingsPanel;
        [SerializeField] private Button touchLayoutButton;
        [SerializeField] private TouchLayoutEditorPanel touchLayoutPanel;
        [SerializeField] private ControlPromptImages promptImages;
        [SerializeField] private CritNumberView critNumberView;
        [SerializeField, Min(0.05f)] private float hitFlashDuration = 0.25f;
        [SerializeField, Range(0f, 1f)] private float hitFrameOpacity = 0.65f;
        [SerializeField, Min(1f)] private float hitFrameThickness = 24f;
        [SerializeField] private Image[] hitFrame = new Image[4];
        [SerializeField] private bool enableGamepadMinimapToggle = true;
        private readonly ParticipantHudSnapshot[] snapshotBuffer = new ParticipantHudSnapshot[4];
        private IAvatarAppearanceProvider avatarProvider = new DefaultAvatarAppearanceProvider();
        private MatchAvatarAppearanceProvider ownedMatchAvatarProvider;
        private bool externalAvatarProviderAssigned;
        private Func<int, string> participantNameResolver;
        private Func<int, Color> participantColorResolver;
        private Func<int, string> mineNameResolver;
        [SerializeField] private bool showTouchControlsInEditor = true;
        private TMP_Text joystickModeLabel;
        private float hitFlashRemaining;
        private InputDeviceTracker inputDevice;
        [SerializeField] private TouchGameplayControls touchControls;
        private bool usingGamepad, showPrompts, settingsOpen, resultShown;
        private bool keyboardBindingsOpen;
        private bool singlePlayerVictoryShown, singlePlayerSpectating, victoryExitRequested;
        private float victoryExitRemaining;
        private int lastVictoryExitSeconds = -1;
        private bool touchLayoutOpen;
        private readonly ArenaModalNavigationState modalState = new ArenaModalNavigationState();
        private ArenaPausePaperViewRefs pausePaperRefs;
        private ArenaResultPaperViewRefs resultPaperRefs;
        private ArenaVictoryBarPaperViewRefs victoryBarRefs;
        private int lastWaitingReturnedMask = -1;
        private int lastWaitingOccupiedMask = -1;
        private bool lanWaitingViewApplied;
        private float lanExitCooldownUntil;
        private Tutorial.TutorialController tutorialController;
        private bool suppressingSubModalCloseRefresh;
        private readonly StringBuilder waitingBuilder = new StringBuilder(128);
        private readonly List<int> rankingSlotBuffer = new List<int>(4);
        private int lastTime = -1;
        private readonly int[] lastCoins = { -1, -1, -1, -1 };
        private readonly int[] lastFinishOrder = { -1, -1, -1, -1 };
        private readonly int[] lastHealth = { -1, -1, -1, -1 };
        private readonly int[] lastMaxHealth = { -1, -1, -1, -1 };
        private readonly bool[] lastParticipating = new bool[4];
        private readonly ParticipantStatus[] lastStatus = new ParticipantStatus[4];
        private int lastLocalSlot = -1;
        private int lastObservedHealthSlot = -1;
        private int lastPortraitSlot = -1;
        private int lastNetworkSyncedHealth = -1;
        private int lastNetworkSyncedMaxHealth = -1;
        private bool firstRefresh = true;
        private bool avatarAppearanceDirty;
        private bool lastUpcomingWarning;
        private int lastUpcomingMine = int.MaxValue;
        private bool networkMenuOpen;
        private float nextNetworkLatencyUpdate;
        private bool heartsInitialized;
        private bool staminaBarInitialized;
        private bool minimapInitialized;
        private MinimapSizeMode minimapSizeMode = MinimapSizeMode.Compact;
        private bool minimapHoldActive;
        private bool participantStripInitialized;
        private bool localCoinCounterInitialized;
        private bool centerBannerInitialized;
        private bool clockAndMineInitialized;
        private bool eventFeedInitialized;
        private bool networkStatusBannerInitialized;
        private bool replayUiAdjusted;
        private bool networkHealthSynced;
        private bool networkStaminaSynced;
        [SerializeField] private GameObject networkStatusBannerRoot;
        [SerializeField] private TMP_Text networkStatusBannerText;
        private HudProceduralIcons statusBannerIcons;
        private bool networkStatusStateInitialized;
        private bool lastBannerResuming;
        private bool networkSpectatingInitialized, networkSpectating;
        private bool lastBannerSpectating;
        private int lastBannerSpectateSlot = -2;
        private ParticipantStatus lastBannerLocalStatus;
        private MatchStatus lastBannerMatchStatus;
        private bool lastBannerResultShown;
        private string lastNetworkStatusMessage = string.Empty;
        private Camera cachedMainCamera;
        public TMPro.TMP_FontAsset NameplateFont
        {
            get
            {
                if (resultText != null && resultText.font != null) return resultText.font;
                return null;
            }
        }
        public bool NetworkMenuOpen => networkMenuOpen || settingsOpen;
        public MinimapSizeMode CurrentMinimapSizeMode => minimapSizeMode;

        public void SetMinimapSizeMode(MinimapSizeMode mode)
        {
            minimapSizeMode = mode;
            SyncMinimapAndParticipantStripLayout();
        }

        public bool ToggleMinimapSize()
        {
            if (IsMinimapToggleBlocked())
            {
                return false;
            }

            if (minimapView == null && participantStripView == null)
            {
                return false;
            }

            MinimapSizeMode nextMode = minimapSizeMode == MinimapSizeMode.Expanded
                ? MinimapSizeMode.Compact
                : MinimapSizeMode.Expanded;
            SetMinimapSizeMode(nextMode);
            return true;
        }

        private void EnsurePaperViewRefs()
        {
            if (pausePaperRefs == null && pausePanel != null)
            {
                pausePaperRefs = pausePanel.GetComponent<ArenaPausePaperViewRefs>();
            }
            if (resultPaperRefs == null && resultPanel != null)
            {
                resultPaperRefs = resultPanel.GetComponent<ArenaResultPaperViewRefs>();
            }
            if (victoryBarRefs == null && singlePlayerVictoryPanel != null)
            {
                victoryBarRefs = singlePlayerVictoryPanel.GetComponent<ArenaVictoryBarPaperViewRefs>();
            }
        }

        private void SyncModalStateFromFields()
        {
            modalState.SyncExternalFlags(
                networkMenuOpen,
                settingsOpen,
                keyboardBindingsOpen,
                touchLayoutOpen,
                resultShown,
                singlePlayerVictoryShown);
        }

        private void MirrorFieldsFromModalState()
        {
            networkMenuOpen = modalState.IsNetworkMenuOpen;
            settingsOpen = modalState.IsSettingsOpen;
            keyboardBindingsOpen = modalState.IsKeyboardBindingsOpen;
            touchLayoutOpen = modalState.IsTouchLayoutOpen;
            resultShown = modalState.IsResultShown;
            singlePlayerVictoryShown = modalState.IsSinglePlayerVictoryShown;
        }

        private void EnterResultAndCloseSubModals()
        {
            SyncModalStateFromFields();
            modalState.EnterResult();
            MirrorFieldsFromModalState();

            suppressingSubModalCloseRefresh = true;
            try
            {
                if (keyboardBindingsPanel != null && keyboardBindingsPanel.gameObject.activeSelf)
                {
                    keyboardBindingsPanel.Close();
                }
                if (touchLayoutPanel != null && touchLayoutPanel.IsOpen)
                {
                    touchLayoutPanel.Cancel();
                }
            }
            finally
            {
                suppressingSubModalCloseRefresh = false;
            }

            modalState.EnterResult();
            MirrorFieldsFromModalState();
        }

        private void ExecuteCancelAction(ArenaCancelAction action)
        {
            switch (action)
            {
                case ArenaCancelAction.CancelTouchLayout:
                    if (touchLayoutPanel != null) touchLayoutPanel.Cancel();
                    break;
                case ArenaCancelAction.CancelKeyboardBindings:
                    if (keyboardBindingsPanel != null) keyboardBindingsPanel.Back();
                    break;
                case ArenaCancelAction.CloseSettings:
                    CloseSettings();
                    break;
                case ArenaCancelAction.ResumeMatch:
                    Resume();
                    break;
                case ArenaCancelAction.OpenPause:
                    Pause();
                    break;
            }
        }

        private void SetResultTitleText(string title)
        {
            if (resultText != null) resultText.text = title;
            if (resultPaperRefs != null && resultPaperRefs.ResultTitleText != null && resultPaperRefs.ResultTitleText != resultText)
            {
                resultPaperRefs.ResultTitleText.text = title;
            }
        }

        private void SetResultSummaryText(string summary, bool visible)
        {
            if (resultCoinsText != null)
            {
                resultCoinsText.text = summary;
                if (resultCoinsText.gameObject.activeSelf != visible)
                {
                    resultCoinsText.gameObject.SetActive(visible);
                }
            }
            if (resultPaperRefs != null && resultPaperRefs.ResultSummaryText != null)
            {
                if (resultPaperRefs.ResultSummaryText != resultCoinsText)
                {
                    resultPaperRefs.ResultSummaryText.text = summary;
                }
                if (resultPaperRefs.ResultSummaryText.gameObject.activeSelf != visible)
                {
                    resultPaperRefs.ResultSummaryText.gameObject.SetActive(visible);
                }
            }
        }

        private void SetResultAccentColor(Color color)
        {
            if (resultPaperRefs != null && resultPaperRefs.ModalRefs != null && resultPaperRefs.ModalRefs.TopAccentStrip != null)
            {
                resultPaperRefs.ModalRefs.TopAccentStrip.color = color;
            }
        }

        private void SetResultMainMenuInteractable(bool interactable)
        {
            Button button = resultPaperRefs != null ? resultPaperRefs.MainMenuButton : null;
            if (button == null && resultPanel != null)
            {
                var tr = resultPanel.transform.Find("MainMenuButton");
                if (tr != null) button = tr.GetComponent<Button>();
            }
            if (button != null && button.interactable != interactable)
            {
                button.interactable = interactable;
            }
        }

        private bool IsTutorialModalOpen()
        {
            if (match == null || !match.IsTutorial) return false;
            if (tutorialController == null) tutorialController = FindObjectOfType<Tutorial.TutorialController>();
            return tutorialController != null && tutorialController.IsModalOpen;
        }

        private void SetResultMainMenuLabel(string labelText)
        {
            if (resultPaperRefs != null)
            {
                if (resultPaperRefs.MainMenuButtonLabel != null)
                {
                    resultPaperRefs.MainMenuButtonLabel.text = labelText;
                }
                return;
            }
            var resultMenu = resultPanel != null ? resultPanel.transform.Find("MainMenuButton") : null;
            if (resultMenu != null)
            {
                var label = resultMenu.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = labelText;
            }
        }

        private void PopulateLanRankingRows(EachOneCoin.Networking.NetworkMatchController state, int localSlot)
        {
            EnsurePaperViewRefs();
            if (resultPaperRefs == null || resultPaperRefs.LanRankingContainer == null) return;

            rankingSlotBuffer.Clear();
            for (int i = 0; i < 4; i++)
            {
                if (state.IsParticipant(i)) rankingSlotBuffer.Add(i);
            }
            rankingSlotBuffer.Sort((a, b) =>
            {
                int ao = state.FinishOrderAt(a), bo = state.FinishOrderAt(b);
                if (ao > 0 && bo > 0) return ao.CompareTo(bo);
                if (ao > 0) return -1;
                if (bo > 0) return 1;
                int score = state.ScoreAt(b).CompareTo(state.ScoreAt(a));
                return score != 0 ? score : a.CompareTo(b);
            });

            resultPaperRefs.LanRankingContainer.SetActive(true);
            var rows = resultPaperRefs.LanRankingRows;
            if (rows == null) return;

            int rank = 0;
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                if (row == null) continue;
                if (i < rankingSlotBuffer.Count)
                {
                    int id = rankingSlotBuffer[i];
                    if (i == 0 || state.FinishOrderAt(id) > 0 || state.FinishOrderAt(rankingSlotBuffer[i - 1]) > 0 || state.ScoreAt(id) != state.ScoreAt(rankingSlotBuffer[i - 1]))
                    {
                        rank = i + 1;
                    }
                    string displayName = id == localSlot ? "你" : state.IsHuman(id) ? "席位 " + (id + 1) : "NPC " + (id + 1);
                    row.gameObject.SetActive(true);
                    row.Bind(ResolveParticipantColor(id), rank, displayName, state.ScoreAt(id), StatusText(state.StatusAt(id)), id == localSlot);
                }
                else
                {
                    row.gameObject.SetActive(false);
                }
            }
        }

        private bool IsMinimapToggleBlocked()
        {
            SyncModalStateFromFields();
            return modalState.BlocksMinimapToggle(match != null && match.IsPaused);
        }

        private void HandleMinimapToggleInput()
        {
            bool available = Application.isFocused && !SceneTransitionOverlay.BlocksGameplay && !IsMinimapToggleBlocked();
            bool toggle = available && (Input.GetKeyDown(GameplayKeyBindings.GetKey(KeyboardAction.MinimapToggle))
                || (enableGamepadMinimapToggle && Input.GetKeyDown(GameplayGamepadBindings.GetButton(GamepadAction.MinimapToggle))));
            bool hold = available && (Input.GetKey(GameplayKeyBindings.GetKey(KeyboardAction.MinimapHold))
                || (enableGamepadMinimapToggle && GameplayGamepadBindings.IsMinimapHoldPressed()));
            ProcessMinimapInput(available, toggle, hold);
        }

        private void ProcessMinimapInput(bool available, bool toggle, bool hold)
        {
            if (!available)
            {
                if (minimapHoldActive)
                {
                    minimapHoldActive = false;
                    SetMinimapSizeMode(MinimapSizeMode.Compact);
                }
                return;
            }

            if (hold)
            {
                if (!minimapHoldActive || minimapSizeMode != MinimapSizeMode.Expanded)
                    SetMinimapSizeMode(MinimapSizeMode.Expanded);
                minimapHoldActive = true;
                return;
            }

            if (minimapHoldActive)
            {
                minimapHoldActive = false;
                SetMinimapSizeMode(MinimapSizeMode.Compact);
                return;
            }

            if (toggle) ToggleMinimapSize();
        }

        private void SyncMinimapAndParticipantStripLayout()
        {
            if (minimapView != null)
            {
                minimapView.SetSizeMode(minimapSizeMode);
            }

            if (participantStripView != null)
            {
                float currentMapSize = minimapView != null
                    ? minimapView.MapSize
                    : (minimapSizeMode == MinimapSizeMode.Compact ? 210f : 368f);
                float expandedMapSize = minimapView != null ? minimapView.ExpandedMapSize : 368f;
                Vector2 mapOffset = minimapView != null ? minimapView.TopLeftOffset : new Vector2(12f, -12f);
                Vector2 stripOffset = new Vector2(mapOffset.x + currentMapSize + MinimapStripGap, mapOffset.y);
                participantStripView.SetTopLeftAnchor(true);
                participantStripView.SetLayoutMode(ParticipantHudLayoutMode.Horizontal, expandedMapSize, stripOffset);
            }
        }

        public void SetAvatarAppearanceProvider(IAvatarAppearanceProvider provider)
        {
            externalAvatarProviderAssigned = provider != null;
            IAvatarAppearanceProvider next = provider ?? new DefaultAvatarAppearanceProvider();
            if (ownedMatchAvatarProvider != null && !ReferenceEquals(ownedMatchAvatarProvider, next))
            {
                ownedMatchAvatarProvider.Dispose();
                ownedMatchAvatarProvider = null;
            }
            BindAvatarAppearanceProvider(next);
        }

        private void BindAvatarAppearanceProvider(IAvatarAppearanceProvider next)
        {
            if (ReferenceEquals(avatarProvider, next)) return;
            if (avatarProvider != null) avatarProvider.AppearanceChanged -= OnAvatarAppearanceChanged;
            avatarProvider = next;
            if (isActiveAndEnabled && avatarProvider != null) avatarProvider.AppearanceChanged += OnAvatarAppearanceChanged;
            avatarAppearanceDirty = true;
        }

        private void EnsureMatchAvatarProvider()
        {
            if (externalAvatarProviderAssigned || ownedMatchAvatarProvider != null || match == null)
            {
                return;
            }

            ownedMatchAvatarProvider = new MatchAvatarAppearanceProvider(match);
            BindAvatarAppearanceProvider(ownedMatchAvatarProvider);
        }

        private void Awake()
        {
            inputDevice = GetComponent<InputDeviceTracker>();
            if (WantsTouchControls() && match != null && match.LocalInput != null && touchControls != null)
            {
                touchControls.Initialize(match, this, hudPanel.transform, NameplateFont);
                InitializeJoystickModeOption();
            }
            else if (joystickModeToggle != null) joystickModeToggle.gameObject.SetActive(false);
            if (victoryExitButton != null) victoryExitButton.onClick.AddListener(ExitAfterVictory);
            if (victorySpectateButton != null) victorySpectateButton.onClick.AddListener(SwitchVictoryView);
            if (keyboardBindingsButton != null) keyboardBindingsButton.onClick.AddListener(OpenKeyboardBindings);
            if (keyboardBindingsPanel != null) keyboardBindingsPanel.Closed += OnKeyboardBindingsClosed;
            if (touchLayoutButton != null) { touchLayoutButton.gameObject.SetActive(TouchSettings.TouchControlsAvailable); touchLayoutButton.onClick.AddListener(OpenTouchLayout); }
            if (touchLayoutPanel != null) touchLayoutPanel.Closed += OnTouchLayoutClosed;
            if (inputDevice != null) { usingGamepad = inputDevice.UsingGamepad; inputDevice.InputModeChanged += OnInputModeChanged; }
            showPrompts = PlayerPrefs.GetInt("GameUI.ShowPrompts", 1) != 0;
            if (promptsToggle != null) promptsToggle.SetIsOnWithoutNotify(showPrompts);
            EnsurePaperViewRefs();
            CreateHitFrame();
            AdjustPauseButtonLayout();
            if (touchControls != null) touchControls.CapturePauseBaselineAndRefresh();
            RefreshPanels();
        }

        private void OnEnable()
        {
            if (match != null)
            {
                match.ObstacleHit += OnObstacleHit;
                match.AttackHit += OnAttackHit;
                match.AttackLanded += OnAttackLanded;
                match.KnockoutBegan += OnKnockoutBegan;
                match.FeedEventRaised += OnFeedEventRaised;
            }
            if (avatarProvider != null)
            {
                avatarProvider.AppearanceChanged += OnAvatarAppearanceChanged;
            }
        }

        private void OnDisable()
        {
            ProcessMinimapInput(false, false, false);
            if (match != null)
            {
                match.ObstacleHit -= OnObstacleHit;
                match.AttackHit -= OnAttackHit;
                match.AttackLanded -= OnAttackLanded;
                match.KnockoutBegan -= OnKnockoutBegan;
                match.FeedEventRaised -= OnFeedEventRaised;
            }
            if (avatarProvider != null)
            {
                avatarProvider.AppearanceChanged -= OnAvatarAppearanceChanged;
            }
        }

        private void OnDestroy()
        {
            if (inputDevice != null) inputDevice.InputModeChanged -= OnInputModeChanged;
            if (victoryExitButton != null) victoryExitButton.onClick.RemoveListener(ExitAfterVictory);
            if (victorySpectateButton != null) victorySpectateButton.onClick.RemoveListener(SwitchVictoryView);
            if (keyboardBindingsButton != null) keyboardBindingsButton.onClick.RemoveListener(OpenKeyboardBindings);
            if (keyboardBindingsPanel != null) keyboardBindingsPanel.Closed -= OnKeyboardBindingsClosed;
            if (touchLayoutButton != null) touchLayoutButton.onClick.RemoveListener(OpenTouchLayout);
            if (touchLayoutPanel != null) touchLayoutPanel.Closed -= OnTouchLayoutClosed;
            if (avatarProvider != null) avatarProvider.AppearanceChanged -= OnAvatarAppearanceChanged;
            if (ownedMatchAvatarProvider != null)
            {
                ownedMatchAvatarProvider.Dispose();
                ownedMatchAvatarProvider = null;
            }
            if (statusBannerIcons != null)
            {
                statusBannerIcons.Dispose();
                statusBannerIcons = null;
            }
        }

        private void OnAvatarAppearanceChanged(int slotId)
        {
            avatarAppearanceDirty = true;
        }
        // The real device uses Application.platform. Play Mode in the Editor always reports the
        // host platform, so the Android build target is used as the preview switch instead.
        private bool WantsTouchControls()
        {
            if (Application.platform == RuntimePlatform.Android) return true;
#if UNITY_EDITOR
            return showTouchControlsInEditor &&
                UnityEditor.EditorUserBuildSettings.activeBuildTarget == UnityEditor.BuildTarget.Android;
#else
            return false;
#endif
        }

        // The row is authored in the settings panel; only its initial state and label are handled here.
        private void InitializeJoystickModeOption()
        {
            if (touchControls == null || joystickModeToggle == null) return;
            joystickModeToggle.gameObject.SetActive(false);
            joystickModeLabel = joystickModeToggle.GetComponentInChildren<TMP_Text>(true);
            joystickModeToggle.SetIsOnWithoutNotify(touchControls.JoystickMode == TouchJoystickMode.Floating);
            RefreshJoystickModeLabel();
        }

        // Bound as a persistent scene listener, matching the prompts toggle next to it.
        public void OnJoystickModeChanged(bool floating)
        {
            if (touchControls != null)
                touchControls.SetJoystickMode(floating ? TouchJoystickMode.Floating : TouchJoystickMode.Fixed);
            RefreshJoystickModeLabel();
        }

        private void RefreshJoystickModeLabel()
        {
            if (joystickModeLabel == null || touchControls == null) return;
            joystickModeLabel.text = TouchSettings.JoystickModeLabel(touchControls.JoystickMode);
        }


        private void OnObstacleHit(int id)
        {
            if (!IsLocalParticipant(id)) return;
            hitFlashRemaining = Mathf.Max(0.05f, hitFlashDuration);
            UpdateHitFrame();
        }

        private void OnAttackHit(int id)
        {
            if (!IsLocalParticipant(id)) return;
            hitFlashRemaining = Mathf.Max(0.05f, hitFlashDuration);
            UpdateHitFrame();
        }

        // Only the local player's own connects punch the red charge number.
        private void OnAttackLanded(int attackerId, int targetId, float charge)
        {
            if (critNumberView == null || attackerId < 0 || !IsLocalParticipant(attackerId)) return;
            critNumberView.Show(charge);
        }

        // The death message takes over the same slot; a local knockout never shows a crit number.
        private void OnKnockoutBegan(int victimId, KnockoutReason reason)
        {
            if (critNumberView == null || victimId < 0 || !IsLocalParticipant(victimId)) return;
            critNumberView.ShowDeath(KnockoutReasonText.Describe(reason));
        }

        internal void ResetReplayPresentation()
        {
            if (match == null || !match.IsReplay) return;
            if (eventFeedView != null) eventFeedView.Clear();
            if (centerBannerView != null) centerBannerView.Clear();
            hitFlashRemaining = 0f;
            UpdateHitFrame();
            firstRefresh = true;
            if (match.Model != null) lastTime = Mathf.CeilToInt(match.Model.RemainingTime);
        }

        internal void RestoreReplayFeed(MatchFeedEvent evt) => OnFeedEventRaised(evt);

        internal void AdvanceReplayFeed(float seconds)
        {
            if (seconds <= 0f) return;
            if (eventFeedView != null) eventFeedView.Tick(seconds);
            if (centerBannerView != null) centerBannerView.Tick(seconds);
        }

        private void OnFeedEventRaised(MatchFeedEvent evt)
        {
            if (resultShown) return;
            if (match != null && match.IsNetworkMovementTest)
            {
                var network = Mirror.NetworkManager.singleton as EachOneCoin.Networking.LanNetworkManager;
                if (network != null && network.ClientResuming) return;
            }

            EnsureEventFeed();
            EnsureCenterBanner();

            if (eventFeedView != null)
            {
                string formatted = MatchFeedEvent.Format(
                    evt,
                    GetParticipantNameResolver(),
                    GetParticipantColorResolver(),
                    GetMineNameResolver());
                Color accentColor = MatchFeedEvent.ResolveAccentColor(evt, GetParticipantColorResolver());
                eventFeedView.PushFormatted(formatted, accentColor);
            }

            if (centerBannerView != null)
            {
                switch (evt.Type)
                {
                    case MatchFeedEventType.CoinSpawned:
                        centerBannerView.ShowCoinsSpawnedPop(ResolveMineName(evt.MineIndex), evt.Value);
                        break;

                    case MatchFeedEventType.NearVictory:
                        int coinsToWin = match != null && match.Model != null ? match.Model.CoinsToWin : 10;
                        centerBannerView.ShowPlayerNearVictory(
                            ResolveParticipantName(evt.PrimarySlot),
                            evt.Value,
                            coinsToWin,
                            ResolveParticipantColor(evt.PrimarySlot));
                        break;

                    case MatchFeedEventType.PlayerWon:
                        centerBannerView.ShowPlayerFinished(
                            ResolveParticipantName(evt.PrimarySlot),
                            evt.Value,
                            ResolveParticipantColor(evt.PrimarySlot));
                        break;
                }
            }
        }

        private bool IsLocalParticipant(int id)
        {
            if (match == null || !match.IsNetworkMovementTest) return id == 0;
            var network = Mirror.NetworkManager.singleton as EachOneCoin.Networking.LanNetworkManager;
            return network != null && id == network.LocalSlot;
        }

        private void CreateHitFrame()
        {
            for (int i = 0; i < hitFrame.Length; i++)
            {
                if (hitFrame[i] == null) continue;
                var edgeRect = hitFrame[i].rectTransform;
                var size = edgeRect.sizeDelta;
                if (i < 2) size.y = hitFrameThickness;
                else size.x = hitFrameThickness;
                edgeRect.sizeDelta = size;
            }
            UpdateHitFrame();
        }

        private void UpdateHitFrame()
        {
            float alpha = hitFrameOpacity * Mathf.Clamp01(hitFlashRemaining / Mathf.Max(0.05f, hitFlashDuration));
            foreach (var edge in hitFrame) if (edge != null) edge.color = new Color(1f, 0f, 0f, alpha);
        }
        private void OnInputModeChanged(InputDeviceKind device) { usingGamepad = device == InputDeviceKind.Gamepad; RefreshPanels(); }

        private void Update()
        {
            if (match == null || match.Model == null) return;
            SyncModalStateFromFields();
            bool transitionBlocked = SceneTransitionOverlay.BlocksGameplay;
            bool tutorialModalOpen = IsTutorialModalOpen();
            bool focused = Application.isFocused && !transitionBlocked;
            bool escapeOrBack = focused && !tutorialModalOpen && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1));
            bool pausePressed = focused && !tutorialModalOpen && (Input.GetKeyDown(GameplayKeyBindings.GetKey(KeyboardAction.Pause))
                || Input.GetKeyDown(GameplayGamepadBindings.GetButton(GamepadAction.Pause)));
            if (modalState.IsSettingsSubModalOpen)
            {
                bool lanFinishedWhileSubModalOpen = match.IsNetworkMovementTest
                    && !modalState.IsResultShown
                    && match.NetworkController != null
                    && match.NetworkController.CurrentMatchStatus == MatchStatus.Finished;
                if (!lanFinishedWhileSubModalOpen)
                {
                    if (!transitionBlocked)
                    {
                        ExecuteCancelAction(modalState.ResolveCancelAction(
                            match.IsPaused,
                            match.IsNetworkMovementTest,
                            match.IsReplay,
                            pausePressed,
                            escapeOrBack));
                    }
                    return;
                }
            }
            if (match.IsReplay && !replayUiAdjusted)
            {
                var pauseButton = hudPanel != null ? hudPanel.transform.Find("PauseButton") : null;
                if (pauseButton != null) pauseButton.gameObject.SetActive(false);
                if (promptImages != null) promptImages.gameObject.SetActive(false);
                replayUiAdjusted = true;
            }
            if (match.IsNetworkMovementTest)
            {
                if (hitFlashRemaining > 0f) { hitFlashRemaining = Mathf.Max(0f, hitFlashRemaining - Time.deltaTime); UpdateHitFrame(); }
                UpdateNetworkUI();
                return;
            }
            if (!transitionBlocked && !tutorialModalOpen)
            {
                ExecuteCancelAction(modalState.ResolveCancelAction(
                    match.IsPaused,
                    false,
                    match.IsReplay,
                    pausePressed,
                    escapeOrBack));
            }
            var model = match.Model;
            int focusSlot = match.IsReplay ? Mathf.Clamp(match.CurrentViewSlot, 0, model.Participants.Count - 1) : 0;
            bool focusChanged = lastLocalSlot != focusSlot;
            EnsureHudViews(false);
            HandleMinimapToggleInput();
            if (minimapView != null && (!match.IsPaused || firstRefresh))
            {
                byte visibleMask = 0;
                for (int i = 0; i < model.Participants.Count; i++)
                {
                    var participant = model.Participants[i];
                    if (participant.IsParticipating && participant.Status == ParticipantStatus.Active)
                        visibleMask |= (byte)(1 << i);
                }
                minimapView.Refresh(focusSlot, visibleMask, Time.unscaledTime);
            }
            if (arcStaminaBarView != null && match.StaminaAt(focusSlot) != null)
            {
                var observedStamina = match.StaminaAt(focusSlot);
                Transform localTarget = match.Characters != null && match.Characters.Length > focusSlot && match.Characters[focusSlot] != null
                    ? match.Characters[focusSlot].transform
                    : null;
                arcStaminaBarView.SetTarget(localTarget);
                bool canShowStamina = !match.IsPaused && model.Status == MatchStatus.Playing && model.Participants[focusSlot].Status == ParticipantStatus.Active;
                arcStaminaBarView.SetGameplayVisible(canShowStamina);
                arcStaminaBarView.SetStamina(observedStamina.Current, observedStamina.Maximum, observedStamina.IsExhausted, false, firstRefresh || focusChanged);
                if (!match.IsPaused) arcStaminaBarView.TickVisual(Time.deltaTime, Time.unscaledTime);
            }
            if (!match.IsPaused)
            {
                if (hitFlashRemaining > 0f) { hitFlashRemaining = Mathf.Max(0f, hitFlashRemaining - Time.deltaTime); UpdateHitFrame(); }
                if (healthHeartsView != null) healthHeartsView.Tick(Time.deltaTime);
                TickHudViews(Time.deltaTime);
            }
            if (!match.IsReplay && model.Status == MatchStatus.Finished && !resultShown)
            {
                EnterResultAndCloseSubModals();
                EnsurePaperViewRefs();
                if (centerBannerView != null) centerBannerView.Clear();
                var local = model.Participants[0];
                bool won = local.Status == ParticipantStatus.Won;
                SetResultTitleText(won ? "游戏胜利" : "游戏结束");
                string scoreHex = won ? "#B67406" : "#B52033";
                SetResultSummaryText($"<size=16>金币： </size><size=32><color={scoreHex}>{local.Coins} / {model.CoinsToWin}</color></size>", true);
                SetResultAccentColor(won ? ResultVictoryAccentColor : ResultDefeatAccentColor);
                if (resultPaperRefs != null)
                {
                    if (resultPaperRefs.LanRankingContainer != null) resultPaperRefs.LanRankingContainer.SetActive(false);
                    if (resultPaperRefs.LanWaitingContainer != null) resultPaperRefs.LanWaitingContainer.SetActive(false);
                    resultPaperRefs.ApplyFooterMode(ArenaResultPaperViewRefs.FooterModeSinglePlayer);
                }
                lanExitCooldownUntil = 0f;
                SetResultMainMenuInteractable(true);
                if (gameAudio != null) { if (won) gameAudio.PlayWin(); else gameAudio.PlayLose(); }
                RefreshPanels();
            }
            int time = Mathf.CeilToInt(model.RemainingTime);
            if (time != lastTime)
            {
                if (lastTime > time && time > 0 && time <= 10 && gameAudio != null) gameAudio.PlayCountdown();
                lastTime = time;
            }
            if (clockAndMineView != null) clockAndMineView.SetTime(time);

            int participantCount = Mathf.Min(snapshotBuffer.Length, model.Participants.Count);
            bool changed = firstRefresh || avatarAppearanceDirty || focusChanged;
            for (int i = 0; i < snapshotBuffer.Length; i++)
            {
                bool participating = i < participantCount && model.Participants[i].IsParticipating;
                int coins = i < participantCount ? model.Participants[i].Coins : 0;
                int finishOrder = i < participantCount ? model.Participants[i].FinishOrder : 0;
                int health = i < participantCount ? model.Participants[i].Health : 0;
                int maxHealth = i < participantCount ? model.Participants[i].MaxHealth : 0;
                ParticipantStatus status = i < participantCount ? model.Participants[i].Status : ParticipantStatus.Lost;

                if (lastParticipating[i] != participating ||
                    lastCoins[i] != coins ||
                    lastFinishOrder[i] != finishOrder ||
                    lastHealth[i] != health ||
                    lastMaxHealth[i] != maxHealth ||
                    lastStatus[i] != status)
                {
                    changed = true;
                }

                lastParticipating[i] = participating;
                lastCoins[i] = coins;
                lastFinishOrder[i] = finishOrder;
                lastHealth[i] = health;
                lastMaxHealth[i] = maxHealth;
                lastStatus[i] = status;
            }

            if (changed)
            {
                int initialMaxHealth = match.InitialHealth;
                for (int i = 0; i < snapshotBuffer.Length; i++)
                {
                    if (i < participantCount)
                    {
                        var player = model.Participants[i];
                        Color color = ResolveParticipantColor(i);
                        snapshotBuffer[i] = new ParticipantHudSnapshot
                        {
                            SlotId = i,
                            DisplayName = ResolveParticipantName(i),
                            IsParticipating = player.IsParticipating,
                            IsLocal = i == focusSlot,
                            Coins = player.Coins,
                            FinishOrder = player.FinishOrder,
                            Health = player.Health,
                            MaxHealth = player.MaxHealth,
                            InitialMaxHealth = initialMaxHealth,
                            Status = player.Status,
                            Color = color,
                            Appearance = ResolveAvatarAppearance(i, color)
                        };
                    }
                    else
                    {
                        snapshotBuffer[i] = new ParticipantHudSnapshot
                        {
                            SlotId = i,
                            IsParticipating = false
                        };
                    }
                }

                if (participantStripView != null) participantStripView.Refresh(snapshotBuffer);
                if (participantCount > 0)
                {
                    var localSnapshot = snapshotBuffer[focusSlot];
                    if (healthHeartsView != null) healthHeartsView.SetHealth(localSnapshot.Health, localSnapshot.MaxHealth, !firstRefresh && !focusChanged);
                    if (localCoinCounterView != null) localCoinCounterView.SetCoins(localSnapshot.Coins, model.CoinsToWin, !firstRefresh && !focusChanged);
                }

                lastLocalSlot = focusSlot;
                lastPortraitSlot = focusSlot;
                avatarAppearanceDirty = false;
            }

            UpdateMineScheduleAndWarning(focusSlot, firstRefresh);
            firstRefresh = false;
        }

        private static int ResolveObservedHudSlot(int localSlot, bool isSpectating, int spectateSlot)
        {
            if (isSpectating && spectateSlot >= 0 && spectateSlot < 4)
            {
                return spectateSlot;
            }

            return localSlot;
        }

        private void SyncObservedNetworkHealth(
            int observedSlot,
            int observedHealth,
            int observedMaxHealth,
            bool hasCombatState,
            bool clientResuming)
        {
            if (!hasCombatState)
            {
                return;
            }

            bool isInitialSync = !networkHealthSynced;
            bool slotSwitched = lastObservedHealthSlot != observedSlot;
            bool healthChanged = isInitialSync || slotSwitched || lastNetworkSyncedHealth != observedHealth || lastNetworkSyncedMaxHealth != observedMaxHealth;
            lastObservedHealthSlot = observedSlot;
            lastNetworkSyncedHealth = observedHealth;
            lastNetworkSyncedMaxHealth = observedMaxHealth;
            networkHealthSynced = true;
            if (healthChanged && healthHeartsView != null)
            {
                bool animate = !isInitialSync && !slotSwitched && !clientResuming;
                healthHeartsView.SetHealth(observedHealth, observedMaxHealth, animate);
            }
        }

        private static void ResolveNetworkParticipantHealth(
            bool hasCombatState,
            int initialMaxHealth,
            ref int health,
            ref int maxHealth)
        {
            if (!hasCombatState)
            {
                health = initialMaxHealth;
                maxHealth = initialMaxHealth;
            }
        }

        private void UpdateNetworkUI()
        {
            var network = Mirror.NetworkManager.singleton as EachOneCoin.Networking.LanNetworkManager;
            var state = match.NetworkController;
            if (network == null || state == null || network.LocalSlot < 0 || network.LocalSlot >= 4)
            {
                if (clockAndMineView != null) clockAndMineView.SetNetworkLatency(false, false, false, 0d);
                return;
            }
            bool transitionBlocked = SceneTransitionOverlay.BlocksGameplay;
            bool focused = Application.isFocused && !transitionBlocked;
            bool escapeOrBack = focused && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1));
            bool pausePressed = focused && (Input.GetKeyDown(GameplayKeyBindings.GetKey(KeyboardAction.Pause))
                || Input.GetKeyDown(GameplayGamepadBindings.GetButton(GamepadAction.Pause)));
            if (!transitionBlocked)
            {
                ExecuteCancelAction(modalState.ResolveCancelAction(
                    match.IsPaused,
                    true,
                    match.IsReplay,
                    pausePressed,
                    escapeOrBack));
            }

            int slot = network.LocalSlot;
            if (!networkSpectatingInitialized || networkSpectating != state.IsSpectating)
            {
                networkSpectatingInitialized = true;
                networkSpectating = state.IsSpectating;
                var pauseButton = hudPanel != null ? hudPanel.transform.Find("PauseButton") : null;
                if (pauseButton != null) pauseButton.gameObject.SetActive(!networkSpectating || WantsTouchControls());
                RefreshPanels();
            }
            EnsureHudViews(true);
            if (clockAndMineView != null && Time.unscaledTime >= nextNetworkLatencyUpdate)
            {
                nextNetworkLatencyUpdate = Time.unscaledTime + 0.5f;
                clockAndMineView.SetNetworkLatency(Mirror.NetworkServer.active, Mirror.NetworkClient.isConnected, network.ClientResuming, Mirror.NetworkTime.rtt);
            }
            HandleMinimapToggleInput();

            int focusSlot = ResolveObservedHudSlot(slot, state.IsSpectating, state.SpectateSlot);

            int time = Mathf.CeilToInt(state.RemainingTime);
            if (time != lastTime)
            {
                if (lastTime > time && time > 0 && time <= 10 && gameAudio != null) gameAudio.PlayCountdown();
                lastTime = time;
            }
            if (clockAndMineView != null) clockAndMineView.SetTime(time);

            int localCoins = state.ScoreAt(slot);
            ParticipantStatus localStatus = state.StatusAt(slot);
            if (localCoinCounterView != null)
                localCoinCounterView.SetCoins(localCoins, match.Model.CoinsToWin, !firstRefresh && !network.ClientResuming);

            int observedHealth = state.HealthAt(focusSlot);
            int observedMaxHealth = state.MaxHealthAt(focusSlot);
            bool hasCombatState = state.HasCombatState;
            SyncObservedNetworkHealth(
                focusSlot,
                observedHealth,
                observedMaxHealth,
                hasCombatState,
                network.ClientResuming);

            if (minimapView != null)
            {
                byte visibleMask = 0;
                for (int i = 0; i < 4; i++)
                    if (state.IsSlotActive(i) && state.StatusAt(i) == ParticipantStatus.Active)
                        visibleMask |= (byte)(1 << i);
                minimapView.Refresh(focusSlot, visibleMask, Time.unscaledTime);
            }

            if (arcStaminaBarView != null)
            {
                Transform localTarget = match.Characters != null && slot < match.Characters.Length && match.Characters[slot] != null
                    ? match.Characters[slot].transform
                    : null;
                arcStaminaBarView.SetTarget(localTarget);
                bool canShowStamina = !NetworkMenuOpen && !network.ClientResuming && !state.IsSpectating &&
                                      state.CurrentMatchStatus == MatchStatus.Playing &&
                                      localStatus == ParticipantStatus.Active;
                arcStaminaBarView.SetGameplayVisible(canShowStamina);
                if (hasCombatState)
                {
                    float stamina = state.StaminaAt(slot);
                    float maxStamina = match.StaminaAt(slot).Maximum;
                    bool exhausted = Mirror.NetworkServer.active
                        ? match.StaminaAt(slot).IsExhausted
                        : stamina <= 0.01f;
                    bool immediateSync = !networkStaminaSynced || network.ClientResuming;
                    networkStaminaSynced = true;
                    arcStaminaBarView.SetStamina(stamina, maxStamina, exhausted, !Mirror.NetworkServer.active, immediateSync);
                }
                arcStaminaBarView.TickVisual(Time.deltaTime, Time.unscaledTime);
            }

            int initialMaxHealth = match.InitialHealth;
            bool participantsChanged = firstRefresh || avatarAppearanceDirty || lastLocalSlot != slot || lastPortraitSlot != focusSlot;
            for (int i = 0; i < snapshotBuffer.Length; i++)
            {
                bool participating = state.IsParticipant(i);
                int pCoins = state.ScoreAt(i);
                int pOrder = state.FinishOrderAt(i);
                ParticipantStatus pStatus = state.StatusAt(i);
                int pHealth = state.HealthAt(i);
                int pMaxHealth = state.MaxHealthAt(i);
                ResolveNetworkParticipantHealth(hasCombatState, initialMaxHealth, ref pHealth, ref pMaxHealth);

                if (lastParticipating[i] != participating ||
                    lastCoins[i] != pCoins ||
                    lastFinishOrder[i] != pOrder ||
                    lastHealth[i] != pHealth ||
                    lastMaxHealth[i] != pMaxHealth ||
                    lastStatus[i] != pStatus)
                {
                    participantsChanged = true;
                }

                lastParticipating[i] = participating;
                lastCoins[i] = pCoins;
                lastFinishOrder[i] = pOrder;
                lastHealth[i] = pHealth;
                lastMaxHealth[i] = pMaxHealth;
                lastStatus[i] = pStatus;
            }

            if (participantsChanged)
            {
                for (int i = 0; i < snapshotBuffer.Length; i++)
                {
                    Color color = ResolveParticipantColor(i);
                    snapshotBuffer[i] = new ParticipantHudSnapshot
                    {
                        SlotId = i,
                        DisplayName = ResolveParticipantName(i),
                        IsParticipating = lastParticipating[i],
                        IsLocal = i == slot,
                        Coins = lastCoins[i],
                        FinishOrder = lastFinishOrder[i],
                        Health = lastHealth[i],
                        MaxHealth = lastMaxHealth[i],
                        InitialMaxHealth = initialMaxHealth,
                        Status = lastStatus[i],
                        Color = color,
                        Appearance = ResolveAvatarAppearance(i, color)
                    };
                }

                if (participantStripView != null) participantStripView.Refresh(snapshotBuffer);

                lastLocalSlot = slot;
                lastPortraitSlot = focusSlot;
                avatarAppearanceDirty = false;
            }

            UpdateMineScheduleAndWarning(slot, firstRefresh || network.ClientResuming);

            if (!resultShown && state.CurrentMatchStatus == MatchStatus.Finished)
            {
                EnterResultAndCloseSubModals();
                EnsurePaperViewRefs();
                lastWaitingReturnedMask = -1;
                lastWaitingOccupiedMask = -1;
                lanWaitingViewApplied = false;
                lanExitCooldownUntil = 0f;
                SetResultMainMenuInteractable(true);
                if (centerBannerView != null) centerBannerView.Clear();
                SetResultTitleText(localStatus == ParticipantStatus.Won ? "游戏胜利" : "游戏结束");
                string rankingText = BuildNetworkRanking(state, slot);
                bool hasLanRankingContainer = resultPaperRefs != null && resultPaperRefs.LanRankingContainer != null;
                SetResultSummaryText(rankingText, !hasLanRankingContainer);
                SetResultAccentColor(ResultLanAccentColor);
                if (resultPaperRefs != null)
                {
                    if (resultPaperRefs.LanWaitingContainer != null) resultPaperRefs.LanWaitingContainer.SetActive(false);
                    resultPaperRefs.ApplyFooterMode(ArenaResultPaperViewRefs.FooterModeLanRanking);
                }
                if (hasLanRankingContainer)
                {
                    PopulateLanRankingRows(state, slot);
                }
                if (gameAudio != null) { if (localStatus == ParticipantStatus.Won) gameAudio.PlayWin(); else gameAudio.PlayLose(); }
                RefreshPanels();
            }

            UpdateNetworkStatusBanner(network, state, slot);

            if (!match.IsPaused)
            {
                if (healthHeartsView != null) healthHeartsView.Tick(Time.deltaTime);
                TickHudViews(Time.deltaTime);
            }

            if (resultShown && network.LocalReturned)
            {
                int returnedMask = network.ReturnedMask;
                int occupiedMask = network.Snapshot.occupiedMask;
                if (!lanWaitingViewApplied || lastWaitingReturnedMask != returnedMask || lastWaitingOccupiedMask != occupiedMask)
                {
                    bool enteringLanWaiting = !lanWaitingViewApplied;
                    EnsurePaperViewRefs();
                    lanWaitingViewApplied = true;
                    lastWaitingReturnedMask = returnedMask;
                    lastWaitingOccupiedMask = occupiedMask;
                    SetResultTitleText("已返回房间，等待其他玩家");
                    SetResultAccentColor(ResultLanAccentColor);
                    if (resultPaperRefs != null && resultPaperRefs.LanRankingContainer != null)
                    {
                        resultPaperRefs.LanRankingContainer.SetActive(false);
                    }
                    if (resultPaperRefs != null && resultPaperRefs.HasStructuredWaitingList)
                    {
                        resultPaperRefs.LanWaitingContainer.SetActive(true);
                        for (int i = 0; i < 4; i++)
                        {
                            bool occ = (occupiedMask & (1 << i)) != 0;
                            bool ret = (returnedMask & (1 << i)) != 0;
                            string label = i == slot ? "你（席位 " + (i + 1) + "）" : "席位 " + (i + 1);
                            resultPaperRefs.SetLanWaitingRow(i, occ, ResolveParticipantColor(i), label, ret);
                        }
                        SetResultSummaryText(string.Empty, false);
                        resultPaperRefs.ApplyFooterMode(ArenaResultPaperViewRefs.FooterModeLanWaiting);
                    }
                    else
                    {
                        SetResultMainMenuLabel("退出房间");
                        waitingBuilder.Clear();
                        for (int i = 0; i < 4; i++)
                        {
                            if ((occupiedMask & (1 << i)) != 0)
                            {
                                waitingBuilder.Append("席位 ").Append(i + 1)
                                    .Append((returnedMask & (1 << i)) != 0 ? "：已返回\n" : "：查看结算中\n");
                            }
                        }
                        SetResultSummaryText(waitingBuilder.ToString(), true);
                    }
                    if (enteringLanWaiting)
                    {
                        lanExitCooldownUntil = Time.unscaledTime + LanWaitingExitCooldownSeconds;
                        SetResultMainMenuInteractable(false);
                    }
                }
                if (lanExitCooldownUntil > 0f)
                {
                    if (Time.unscaledTime >= lanExitCooldownUntil)
                    {
                        lanExitCooldownUntil = 0f;
                        SetResultMainMenuInteractable(true);
                    }
                    else
                    {
                        SetResultMainMenuInteractable(false);
                    }
                }
            }
            firstRefresh = false;
        }

        private void UpdateMineScheduleAndWarning(int localSlot, bool suppressBanner)
        {
            int upcomingMine = -1;
            float upcomingSeconds = 0f;
            bool upcomingWarning = false;
            bool hasUpcoming = match != null && match.Coins != null &&
                match.Coins.TryDescribeNextEvent(out upcomingMine, out upcomingSeconds, out upcomingWarning);
            bool upcomingConnected = hasUpcoming && upcomingMine >= 0 && localSlot >= 0 &&
                match.Coins.IsMineConnected(upcomingMine, localSlot);
            string mineName = hasUpcoming && upcomingMine >= 0 ? ResolveMineName(upcomingMine) : null;

            if (clockAndMineView != null)
            {
                clockAndMineView.SetMineSchedule(hasUpcoming, upcomingMine, mineName, upcomingSeconds, upcomingWarning, upcomingConnected);
            }

            bool mineRevealed = hasUpcoming && upcomingWarning && upcomingMine >= 0 &&
                (!lastUpcomingWarning || lastUpcomingMine != upcomingMine);
            if (!suppressBanner && !resultShown && mineRevealed && centerBannerView != null)
            {
                centerBannerView.ShowMineWarning(mineName);
            }

            lastUpcomingWarning = hasUpcoming && upcomingWarning;
            lastUpcomingMine = hasUpcoming ? upcomingMine : -1;
        }

        private void UpdateNetworkStatusBanner(
            EachOneCoin.Networking.LanNetworkManager network,
            EachOneCoin.Networking.NetworkMatchController state,
            int localSlot)
        {
            if (networkStatusBannerRoot == null || networkStatusBannerText == null) return;

            bool resuming = network.ClientResuming;
            bool spectating = state.IsSpectating;
            int spectateSlot = spectating ? state.SpectateSlot : -1;
            ParticipantStatus localStatus = state.StatusAt(localSlot);
            MatchStatus matchStatus = state.CurrentMatchStatus;

            if (networkStatusStateInitialized &&
                lastBannerResuming == resuming &&
                lastBannerSpectating == spectating &&
                lastBannerSpectateSlot == spectateSlot &&
                lastBannerLocalStatus == localStatus &&
                lastBannerMatchStatus == matchStatus &&
                lastBannerResultShown == resultShown)
            {
                return;
            }

            networkStatusStateInitialized = true;
            lastBannerResuming = resuming;
            lastBannerSpectating = spectating;
            lastBannerSpectateSlot = spectateSlot;
            lastBannerLocalStatus = localStatus;
            lastBannerMatchStatus = matchStatus;
            lastBannerResultShown = resultShown;

            string message = null;
            if (!resultShown && matchStatus != MatchStatus.Finished)
            {
                if (resuming)
                {
                    message = "正在恢复对局";
                }
                else if (spectating)
                {
                    message = spectateSlot < 0
                        ? "已淘汰，等待其他参与者结束"
                        : "已淘汰 · 观战 " + ResolveParticipantName(spectateSlot);
                }
                else if (matchStatus == MatchStatus.Playing &&
                         (localStatus == ParticipantStatus.Won || localStatus == ParticipantStatus.Lost))
                {
                    message = localStatus == ParticipantStatus.Won
                        ? "已获胜，其他玩家继续对局"
                        : "已淘汰，其他玩家继续对局";
                }
            }

            bool visible = !string.IsNullOrEmpty(message);
            if (visible && !string.Equals(lastNetworkStatusMessage, message, StringComparison.Ordinal))
            {
                lastNetworkStatusMessage = message;
                networkStatusBannerText.text = message;
            }
            if (networkStatusBannerRoot.activeSelf != visible)
            {
                networkStatusBannerRoot.SetActive(visible);
            }
        }

        private void TickHudViews(float deltaTime)
        {
            if (participantStripView != null) participantStripView.Tick(deltaTime);
            if (localCoinCounterView != null) localCoinCounterView.Tick(deltaTime);
            if (centerBannerView != null) centerBannerView.Tick(deltaTime);
            if (clockAndMineView != null) clockAndMineView.Tick(deltaTime);
            if (eventFeedView != null) eventFeedView.Tick(deltaTime);
        }

        private AvatarAppearanceData ResolveAvatarAppearance(int slot, Color fallbackColor)
        {
            if (avatarProvider == null) avatarProvider = new DefaultAvatarAppearanceProvider();
            return avatarProvider.GetAppearance(slot, fallbackColor);
        }

        private string ResolveParticipantName(int slot)
        {
            if (match != null) return match.GetParticipantDisplayName(slot);
            return slot >= 0 ? "玩家" + (slot + 1) : "未知玩家";
        }

        private Color ResolveParticipantColor(int slot)
        {
            if (match != null && match.Grid != null && slot >= 0 && slot < 4)
                return match.Grid.PlayerColor(slot);
            return Color.white;
        }

        private string ResolveMineName(int mineIndex)
        {
            if (mineIndex >= 0 && mineIndex < FallbackMineNames.Length)
            {
                if (match != null && match.Coins != null) return match.Coins.MineName(mineIndex);
                return FallbackMineNames[mineIndex];
            }
            return "矿点";
        }

        private Func<int, string> GetParticipantNameResolver()
        {
            if (participantNameResolver == null) participantNameResolver = ResolveParticipantName;
            return participantNameResolver;
        }

        private Func<int, Color> GetParticipantColorResolver()
        {
            if (participantColorResolver == null) participantColorResolver = ResolveParticipantColor;
            return participantColorResolver;
        }

        private Func<int, string> GetMineNameResolver()
        {
            if (mineNameResolver == null) mineNameResolver = ResolveMineName;
            return mineNameResolver;
        }

        private static string BuildNetworkRanking(EachOneCoin.Networking.NetworkMatchController state, int localSlot)
        {
            var slots = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 4; i++) if (state.IsParticipant(i)) slots.Add(i);
            slots.Sort((a, b) =>
            {
                int ao = state.FinishOrderAt(a), bo = state.FinishOrderAt(b);
                if (ao > 0 && bo > 0) return ao.CompareTo(bo);
                if (ao > 0) return -1;
                if (bo > 0) return 1;
                int score = state.ScoreAt(b).CompareTo(state.ScoreAt(a));
                return score != 0 ? score : a.CompareTo(b);
            });
            var text = new System.Text.StringBuilder("最终排名\n");
            int rank = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                int id = slots[i];
                if (i == 0 || state.FinishOrderAt(id) > 0 || state.FinishOrderAt(slots[i - 1]) > 0 || state.ScoreAt(id) != state.ScoreAt(slots[i - 1])) rank = i + 1;
                text.Append(rank).Append(". ").Append(id == localSlot ? "你" : state.IsHuman(id) ? "席位 " + (id + 1) : "NPC " + (id + 1));
                text.Append("  金币 ").Append(state.ScoreAt(id)).Append("  ").Append(StatusText(state.StatusAt(id))).Append('\n');
            }
            return text.ToString();
        }

        private static string StatusText(ParticipantStatus status)
        {
            switch (status)
            {
                case ParticipantStatus.Respawning: return "复活中";
                case ParticipantStatus.Won: return "已获胜";
                case ParticipantStatus.Lost: return "已失败";
                default: return "比赛中";
            }
        }

        private void EnsureHealthHearts(int initialMaxHealth)
        {
            if (heartsInitialized && healthHeartsView != null && healthHeartsView.Capacity == Mathf.Max(1, initialMaxHealth)) return;
            if (healthHeartsView == null && hudPanel != null)
            {
                var container = new GameObject("HealthHearts", typeof(RectTransform));
                var rt = (RectTransform)container.transform;
                rt.SetParent(hudPanel.transform, false);
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                healthHeartsView = container.AddComponent<HealthHeartsView>();
                rt.anchoredPosition = healthHeartsView.TopLeftPosition;
            }
            if (healthHeartsView != null)
            {
                healthHeartsView.Initialize(initialMaxHealth);
                heartsInitialized = true;
            }
        }

        private void EnsureHudViews(bool includeNetworkBanner)
        {
            int initialHealth = match != null ? match.InitialHealth : 3;
            EnsureHealthHearts(initialHealth);
            EnsureArcStaminaBar();
            EnsureMinimap();
            EnsureMatchAvatarProvider();
            EnsureParticipantStrip();
            EnsureLocalCoinCounter();
            EnsureClockAndMine();
            EnsureEventFeed();
            if (includeNetworkBanner)
            {
                EnsureNetworkStatusBanner();
            }
            EnsureCenterBanner();
            if (centerBannerView != null && hudPanel != null && centerBannerView.transform.parent == hudPanel.transform)
            {
                int lastIndex = hudPanel.transform.childCount - 1;
                if (centerBannerView.transform.GetSiblingIndex() != lastIndex)
                {
                    centerBannerView.transform.SetAsLastSibling();
                }
            }
        }

        private void AdjustPauseButtonLayout()
        {
            var pauseButton = hudPanel != null ? hudPanel.transform.Find("PauseButton") : null;
            if (pauseButton == null) return;
            var selectable = pauseButton.GetComponent<Selectable>();
            if (selectable != null)
            {
                var navigation = selectable.navigation;
                navigation.mode = Navigation.Mode.None;
                selectable.navigation = navigation;
            }
            if (pauseButton is RectTransform pauseRect)
            {
                pauseRect.anchoredPosition = new Vector2(-376f, -65f);
            }
        }

        private void EnsureArcStaminaBar()
        {
            if (staminaBarInitialized && arcStaminaBarView != null) return;
            if (arcStaminaBarView == null && hudPanel != null)
            {
                var container = new GameObject("ArcStaminaBar", typeof(RectTransform));
                var rt = (RectTransform)container.transform;
                rt.SetParent(hudPanel.transform, false);
                arcStaminaBarView = container.AddComponent<ArcStaminaBarView>();
            }
            if (arcStaminaBarView != null)
            {
                arcStaminaBarView.Initialize();
                staminaBarInitialized = true;
            }
        }

        private void EnsureMinimap()
        {
            if (minimapInitialized && minimapView != null) return;
            if (minimapView == null && hudPanel != null)
            {
                var container = new GameObject("ArenaMinimap", typeof(RectTransform));
                var rt = (RectTransform)container.transform;
                rt.SetParent(hudPanel.transform, false);
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                minimapView = container.AddComponent<ArenaMinimapView>();
                rt.anchoredPosition = minimapView.TopLeftOffset;
            }
            if (minimapView != null && match != null && match.Model != null)
            {
                minimapView.Initialize(match);
                minimapView.SetSizeMode(minimapSizeMode);
                minimapInitialized = true;
            }
        }

        private void EnsureParticipantStrip()
        {
            if (participantStripInitialized && participantStripView != null) return;
            float mapSize = minimapView != null ? minimapView.ExpandedMapSize : 368f;
            Vector2 mapOffset = minimapView != null ? minimapView.TopLeftOffset : new Vector2(12f, -12f);
            Vector2 stripOffset = new Vector2(mapOffset.x + mapSize + MinimapStripGap, mapOffset.y);
            if (participantStripView == null && hudPanel != null)
            {
                var container = new GameObject("ParticipantHudStrip", typeof(RectTransform));
                var rt = (RectTransform)container.transform;
                rt.SetParent(hudPanel.transform, false);
                participantStripView = container.AddComponent<ParticipantHudStripView>();
            }
            if (participantStripView != null)
            {
                participantStripView.SetTopLeftAnchor(true);
                participantStripView.Initialize(4, mapSize, stripOffset, NameplateFont);
                participantStripInitialized = true;
                SyncMinimapAndParticipantStripLayout();
            }
        }

        private void EnsureLocalCoinCounter()
        {
            if (localCoinCounterInitialized && localCoinCounterView != null) return;
            if (localCoinCounterView == null && hudPanel != null)
            {
                var container = new GameObject("LocalCoinCounter", typeof(RectTransform));
                var rt = (RectTransform)container.transform;
                rt.SetParent(hudPanel.transform, false);
                localCoinCounterView = container.AddComponent<LocalCoinCounterView>();
            }
            if (localCoinCounterView != null)
            {
                localCoinCounterView.Initialize(NameplateFont);
                localCoinCounterInitialized = true;
            }
        }

        private void EnsureClockAndMine()
        {
            if (clockAndMineInitialized && clockAndMineView != null) return;
            if (clockAndMineView == null && hudPanel != null)
            {
                var container = new GameObject("MatchClockAndMine", typeof(RectTransform));
                var rt = (RectTransform)container.transform;
                rt.SetParent(hudPanel.transform, false);
                clockAndMineView = container.AddComponent<MatchClockAndMineView>();
            }
            if (clockAndMineView != null)
            {
                clockAndMineView.Initialize(NameplateFont);
                clockAndMineInitialized = true;
            }
        }

        private void EnsureEventFeed()
        {
            if (eventFeedInitialized && eventFeedView != null) return;
            if (eventFeedView == null && hudPanel != null)
            {
                var container = new GameObject("MatchEventFeed", typeof(RectTransform));
                var rt = (RectTransform)container.transform;
                rt.SetParent(hudPanel.transform, false);
                eventFeedView = container.AddComponent<MatchEventFeedView>();
            }
            if (eventFeedView != null)
            {
                eventFeedView.Initialize(NameplateFont);
                eventFeedInitialized = true;
            }
        }

        private void EnsureCenterBanner()
        {
            if (centerBannerInitialized && centerBannerView != null) return;
            if (centerBannerView == null && hudPanel != null)
            {
                var container = new GameObject("CenterBannerPrompt", typeof(RectTransform));
                var rt = (RectTransform)container.transform;
                rt.SetParent(hudPanel.transform, false);
                centerBannerView = container.AddComponent<CenterBannerPromptView>();
            }
            if (centerBannerView != null)
            {
                centerBannerView.Initialize(NameplateFont);
                if (hudPanel != null && centerBannerView.transform.parent == hudPanel.transform)
                {
                    centerBannerView.transform.SetAsLastSibling();
                }
                centerBannerInitialized = true;
            }
        }

        private void EnsureNetworkStatusBanner()
        {
            if (networkStatusBannerInitialized && networkStatusBannerRoot != null && networkStatusBannerText != null) return;
            if (networkStatusBannerRoot != null && networkStatusBannerText != null)
            {
                networkStatusBannerInitialized = true;
                return;
            }
            if (hudPanel == null) return;

            var bannerObj = new GameObject("NetworkStatusBanner", typeof(RectTransform));
            var rt = (RectTransform)bannerObj.transform;
            rt.SetParent(hudPanel.transform, false);
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 128f);
            rt.sizeDelta = new Vector2(560f, 44f);

            if (statusBannerIcons == null) statusBannerIcons = new HudProceduralIcons();
            Sprite panelSprite = statusBannerIcons.GetRoundedPanelSprite();

            var bgObj = new GameObject("Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var bgRect = (RectTransform)bgObj.transform;
            bgRect.SetParent(rt, false);
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            var bgImage = bgObj.GetComponent<Image>();
            bgImage.sprite = panelSprite;
            bgImage.type = panelSprite != null && panelSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            bgImage.color = new Color(0.075f, 0.098f, 0.141f, 0.84f);
            bgImage.raycastTarget = false;

            var textObj = new GameObject("StatusText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            var textRect = (RectTransform)textObj.transform;
            textRect.SetParent(rt, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(18f, 4f);
            textRect.offsetMax = new Vector2(-18f, -4f);

            var tmp = textObj.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset font = NameplateFont;
            if (font != null)
            {
                tmp.font = font;
                if (font.material != null) tmp.fontSharedMaterial = font.material;
            }
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Normal;
            tmp.fontWeight = FontWeight.Regular;
            tmp.fontSize = 20f;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 13f;
            tmp.fontSizeMax = 20f;
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.color = new Color(0.95f, 0.97f, 1f, 1f);
            tmp.raycastTarget = false;
            tmp.text = string.Empty;

            bannerObj.SetActive(false);
            networkStatusBannerRoot = bannerObj;
            networkStatusBannerText = tmp;
            networkStatusBannerInitialized = true;
        }

        private Camera ResolveActiveCamera()
        {
            if (cachedMainCamera != null && cachedMainCamera.isActiveAndEnabled) return cachedMainCamera;
            cachedMainCamera = Camera.main;
            return cachedMainCamera;
        }

        private void LateUpdate()
        {
            TickSinglePlayerVictory();
            GamepadNavigation.EnsureFocus(CurrentNavigationPanel(), usingGamepad);
            if (arcStaminaBarView != null)
            {
                arcStaminaBarView.UpdateScreenPosition(ResolveActiveCamera());
            }
        }

        private void TickSinglePlayerVictory()
        {
            if (match == null || match.Model == null || match.IsReplay || match.IsNetworkMovementTest || match.IsTutorial || victoryExitRequested) return;
            SyncModalStateFromFields();
            var model = match.Model;
            if (model.Status == MatchStatus.Finished)
            {
                if (modalState.IsSinglePlayerVictoryShown)
                {
                    modalState.SetSinglePlayerVictoryShown(false);
                    MirrorFieldsFromModalState();
                    RefreshPanels();
                }
                return;
            }
            if (model.Status != MatchStatus.Playing || model.Participants.Count == 0) return;
            var localStatus = model.Participants[0].Status;
            if (localStatus != ParticipantStatus.Won && localStatus != ParticipantStatus.Lost) return;
            if (!modalState.IsSinglePlayerVictoryShown)
            {
                modalState.SetSinglePlayerVictoryShown(true);
                MirrorFieldsFromModalState();
                EnsurePaperViewRefs();
                if (victoryBarRefs != null && victoryBarRefs.TitleText != null)
                {
                    victoryBarRefs.TitleText.text = localStatus == ParticipantStatus.Lost
                        ? "游戏失败 · 对局继续"
                        : $"已达成 {model.CoinsToWin} 币获胜";
                }
                if (victoryBarRefs != null && victoryBarRefs.SubtitleText != null)
                {
                    victoryBarRefs.SubtitleText.text = localStatus == ParticipantStatus.Lost
                        ? "其他玩家仍在激战 · 可继续观战或直接退出"
                        : "其他玩家仍在激战 · 可切观战或提前离场";
                }
                victoryExitRemaining = victoryExitDelay;
                lastVictoryExitSeconds = -1;
                if (singlePlayerVictoryPanel != null)
                {
                    var title = singlePlayerVictoryPanel.transform.Find("Title");
                    var titleText = title != null ? title.GetComponent<TMP_Text>() : null;
                    if (titleText != null)
                    {
                        if (localStatus == ParticipantStatus.Lost)
                            titleText.text = "游戏失败 · 对局继续";
                        else if (victoryBarRefs == null || titleText != victoryBarRefs.TitleText)
                            titleText.text = "游戏胜利 · 对局继续";
                    }
                }
                var spectateLabel = victorySpectateButton != null ? victorySpectateButton.GetComponentInChildren<TMP_Text>(true) : null;
                if (spectateLabel != null) spectateLabel.text = "继续观战";
                if (localStatus == ParticipantStatus.Lost)
                {
                    if (victoryExitText != null) victoryExitText.text = "退出";
                }
                RefreshPanels();
            }
            if (singlePlayerSpectating)
            {
                if (!IsVictoryViewEligible(match.CurrentViewSlot))
                {
                    SelectNextVictoryView();
                    EnsurePaperViewRefs();
                    if (victoryBarRefs != null && victoryBarRefs.TitleText != null)
                    {
                        victoryBarRefs.TitleText.text = "观战中 · " + ResolveParticipantName(match.CurrentViewSlot);
                    }
                }
                return;
            }
            if (localStatus == ParticipantStatus.Lost) return;
            if (!modalState.BlocksVictoryCountdown(match.IsPaused))
                victoryExitRemaining = Mathf.Max(0f, victoryExitRemaining - Time.deltaTime);
            int seconds = Mathf.CeilToInt(victoryExitRemaining);
            if (seconds != lastVictoryExitSeconds)
            {
                lastVictoryExitSeconds = seconds;
                if (victoryExitText != null) victoryExitText.text = $"立即退出 ({seconds}s)";
            }
            if (victoryExitRemaining <= 0f) ExitAfterVictory();
        }

        private bool IsVictoryViewEligible(int slot)
        {
            var model = match.Model;
            return slot > 0 && slot < model.Participants.Count && match.Characters != null && slot < match.Characters.Length &&
                match.Characters[slot] != null && model.Participants[slot].IsParticipating && model.Participants[slot].Status == ParticipantStatus.Active;
        }

        private void SelectNextVictoryView()
        {
            int count = match.Model.Participants.Count;
            int start = Mathf.Clamp(match.CurrentViewSlot, 0, count - 1);
            for (int i = 1; i <= count; i++)
            {
                int slot = (start + i) % count;
                if (!IsVictoryViewEligible(slot)) continue;
                if (slot != match.CurrentViewSlot) match.SetViewTarget(slot);
                return;
            }
        }

        public void SwitchVictoryView()
        {
            if (!singlePlayerVictoryShown || match == null || match.Model.Status != MatchStatus.Playing || victoryExitRequested) return;
            singlePlayerSpectating = true;
            if (victoryExitText != null) victoryExitText.text = "退出";
            var spectateLabel = victorySpectateButton != null ? victorySpectateButton.GetComponentInChildren<TMP_Text>(true) : null;
            if (spectateLabel != null) spectateLabel.text = "切换跟随视角";
            SelectNextVictoryView();
            EnsurePaperViewRefs();
            if (victoryBarRefs != null && victoryBarRefs.TitleText != null)
            {
                victoryBarRefs.TitleText.text = "观战中 · " + ResolveParticipantName(match.CurrentViewSlot);
            }
            if (victoryBarRefs != null && victoryBarRefs.SubtitleText != null)
            {
                victoryBarRefs.SubtitleText.text = "点击切换跟随视角 · 随时可退出";
            }
        }

        public void ExitAfterVictory()
        {
            if (SceneTransitionOverlay.BlocksGameplay || !singlePlayerVictoryShown || victoryExitRequested || match == null || match.Model.Status != MatchStatus.Playing) return;
            victoryExitRequested = true;
            MainMenu();
        }

        private GameObject CurrentNavigationPanel()
        {
            SyncModalStateFromFields();
            switch (modalState.ResolveActivePanel(match != null && match.IsPaused && !IsTutorialModalOpen()))
            {
                case ArenaActivePanel.TouchLayout:
                    return touchLayoutPanel != null ? touchLayoutPanel.gameObject : null;
                case ArenaActivePanel.KeyboardBindings:
                    return keyboardBindingsPanel != null ? keyboardBindingsPanel.gameObject : null;
                case ArenaActivePanel.Settings:
                    return settingsPanel;
                case ArenaActivePanel.Result:
                    return resultPanel;
                case ArenaActivePanel.Pause:
                    return pausePanel;
                case ArenaActivePanel.SinglePlayerVictory:
                    return singlePlayerVictoryPanel;
                default:
                    return null;
            }
        }

        private void RefreshPanels()
        {
            SyncModalStateFromFields();
            EnsurePaperViewRefs();
            bool tutorialModalOpen = IsTutorialModalOpen();
            bool paused = match != null && ((match.IsPaused && !tutorialModalOpen) || modalState.IsNetworkMenuOpen);
            bool network = match != null && match.IsNetworkMovementTest;
            if (pausePaperRefs != null)
            {
                if (pausePaperRefs.RestartButton != null) pausePaperRefs.RestartButton.gameObject.SetActive(!network);
                if (pausePaperRefs.TitleText != null) pausePaperRefs.TitleText.text = network ? "对局菜单" : "游戏暂停";
                if (pausePaperRefs.MainMenuButtonLabel != null) pausePaperRefs.MainMenuButtonLabel.text = network ? "退出联机对局" : "返回主菜单";
                if (pausePaperRefs.NoSaveWarningText != null)
                {
                    pausePaperRefs.NoSaveWarningText.text = network
                        ? "联机对局持续进行中 · 离开后当前进度不会保存"
                        : "当前进度不会保存";
                }
            }
            else if (pausePanel != null)
            {
                var pauseRestart = pausePanel.transform.Find("RestartButton");
                if (pauseRestart != null) pauseRestart.gameObject.SetActive(!network);
            }

            if (resultPaperRefs != null)
            {
                if (resultPaperRefs.RestartButton != null) resultPaperRefs.RestartButton.gameObject.SetActive(!network);
                if (!network)
                {
                    if (resultPaperRefs.LanRankingContainer != null) resultPaperRefs.LanRankingContainer.SetActive(false);
                    if (resultPaperRefs.LanWaitingContainer != null) resultPaperRefs.LanWaitingContainer.SetActive(false);
                    resultPaperRefs.ApplyFooterMode(ArenaResultPaperViewRefs.FooterModeSinglePlayer);
                }
                else if (!lanWaitingViewApplied)
                {
                    resultPaperRefs.ApplyFooterMode(ArenaResultPaperViewRefs.FooterModeLanRanking);
                }
                else
                {
                    resultPaperRefs.ApplyFooterMode(ArenaResultPaperViewRefs.FooterModeLanWaiting);
                    if (lanExitCooldownUntil > 0f && Time.unscaledTime < lanExitCooldownUntil)
                        SetResultMainMenuInteractable(false);
                }
            }
            else if (resultPanel != null)
            {
                var resultRestart = resultPanel.transform.Find("RestartButton");
                if (resultRestart != null) resultRestart.gameObject.SetActive(!network);
                if (network && !lanWaitingViewApplied)
                {
                    var resultMenu = resultPanel.transform.Find("MainMenuButton");
                    if (resultMenu != null)
                    {
                        var label = resultMenu.GetComponentInChildren<TMP_Text>(true);
                        if (label != null) label.text = "返回房间";
                    }
                }
            }

            if (hudPanel != null) hudPanel.SetActive(!modalState.IsResultShown);
            if (pausePanel != null) pausePanel.SetActive(paused && !modalState.IsSettingsOpen);
            if (settingsPanel != null) settingsPanel.SetActive(modalState.IsSettingsOpen && !modalState.IsSettingsSubModalOpen);
            if (resultPanel != null) resultPanel.SetActive(modalState.IsResultShown && !modalState.IsSettingsOpen);
            if (singlePlayerVictoryPanel != null)
            {
                singlePlayerVictoryPanel.SetActive(modalState.IsSinglePlayerVictoryShown && !modalState.IsResultShown && !paused && !modalState.IsSettingsOpen);
            }
            if (EventSystem.current != null)
            {
                EventSystem.current.sendNavigationEvents = usingGamepad && Application.isFocused;
                EventSystem.current.SetSelectedGameObject(null);
                GamepadNavigation.Configure(CurrentNavigationPanel());
                GamepadNavigation.EnsureFocus(CurrentNavigationPanel(), usingGamepad);
            }
            if (promptImages != null) promptImages.Refresh(showPrompts && !networkSpectating && (match == null || !match.IsReplay) && (inputDevice == null || !inputDevice.UsingTouch), usingGamepad, !paused && !modalState.IsResultShown, paused || modalState.IsSettingsOpen);
        }

        public void Pause()
        {
            if (SceneTransitionOverlay.BlocksGameplay || IsTutorialModalOpen()) return;
            SyncModalStateFromFields();
            if (match == null || modalState.IsResultShown) return;
            if (touchControls != null) touchControls.Cancel();
            if (match.IsReplay) { var replay = match.GetComponent<Replay.ReplayPlayer>(); if (replay != null) replay.TogglePause(); return; }
            if (match.IsNetworkMovementTest)
            {
                modalState.OpenNetworkMenu();
                MirrorFieldsFromModalState();
            }
            else
            {
                match.Pause();
            }
            RefreshPanels();
        }

        public void Resume()
        {
            if (match == null || SceneTransitionOverlay.BlocksGameplay || IsTutorialModalOpen()) return;
            match.SuppressGamepadActionsUntilReleased();
            SyncModalStateFromFields();
            modalState.CloseSettings();
            modalState.CloseNetworkMenu();
            MirrorFieldsFromModalState();
            match.Resume();
            RefreshPanels();
        }

        public void OpenSettings()
        {
            SyncModalStateFromFields();
            if (match == null || !modalState.TryOpenSettings(match.IsPaused || modalState.IsNetworkMenuOpen)) return;
            MirrorFieldsFromModalState();
            if (volumeSlider != null && gameAudio != null)
            {
                volumeSlider.SetValueWithoutNotify(gameAudio.Volume);
                UpdateVolumeLabel(gameAudio.Volume);
            }
            if (joystickModeToggle != null && touchControls != null)
                joystickModeToggle.SetIsOnWithoutNotify(touchControls.JoystickMode == TouchJoystickMode.Floating);
            RefreshJoystickModeLabel();
            RefreshPanels();
        }

        public void OpenKeyboardBindings()
        {
            SyncModalStateFromFields();
            if (keyboardBindingsPanel == null || !modalState.TryOpenKeyboardBindings()) return;
            MirrorFieldsFromModalState();
            keyboardBindingsPanel.Open();
            RefreshPanels();
        }

        private void OnKeyboardBindingsClosed()
        {
            SyncModalStateFromFields();
            modalState.CloseKeyboardBindings();
            MirrorFieldsFromModalState();
            if (!suppressingSubModalCloseRefresh) RefreshPanels();
        }

        public void OpenTouchLayout()
        {
            SyncModalStateFromFields();
            if (touchLayoutPanel == null || !modalState.TryOpenTouchLayout()) return;
            MirrorFieldsFromModalState();
            touchLayoutPanel.Open();
            RefreshPanels();
        }

        private void OnTouchLayoutClosed(bool saved)
        {
            SyncModalStateFromFields();
            modalState.CloseTouchLayout();
            MirrorFieldsFromModalState();
            if (saved && touchControls != null) touchControls.SetJoystickMode(TouchSettings.JoystickMode);
            if (!suppressingSubModalCloseRefresh) RefreshPanels();
        }

        public void CloseSettings()
        {
            SyncModalStateFromFields();
            modalState.CloseSettings();
            MirrorFieldsFromModalState();
            RefreshPanels();
        }
        public void SetVolume(float value)
        {
            if (gameAudio == null) return;
            gameAudio.SetVolume(value);
            UpdateVolumeLabel(gameAudio.Volume);
        }
        private void UpdateVolumeLabel(float value)
        {
            if (volumeValueText != null) volumeValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
        }
        public void SetPromptsVisible(bool value)
        {
            showPrompts = value;
            PlayerPrefs.SetInt("GameUI.ShowPrompts", value ? 1 : 0);
            PlayerPrefs.Save();
            RefreshPanels();
        }
        public void Restart()
        {
            if (SceneTransitionOverlay.BlocksGameplay) return;
            if (match != null && match.IsNetworkMovementTest) { MainMenu(); return; }
            bool wasTutorial = match != null && match.IsTutorial;
            if (match != null)
            {
                var progression = match.GetComponent<MatchProgressionTracker>();
                if (progression != null) progression.ReportSinglePlayerOutcomeBeforeExit();
                match.FlushReplayBeforeExit();
                if (wasTutorial) Tutorial.TutorialSession.Pending = true;
            }
            if (gameAudio != null) gameAudio.PlayRestart();
            if (!SceneTransitionOverlay.Load(SceneManager.GetActiveScene().name))
            {
                if (wasTutorial) Tutorial.TutorialSession.Pending = false;
                return;
            }
            if (pausePanel != null) pausePanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
        }
        public void MainMenu()
        {
            if (SceneTransitionOverlay.BlocksGameplay) return;
            if (match != null && match.IsNetworkMovementTest)
            {
                var network = Mirror.NetworkManager.singleton as EachOneCoin.Networking.LanNetworkManager;
                if (network != null)
                {
                    if (resultShown && !network.LocalReturned) { network.RequestReturnToRoom(); return; }
                    if (resultShown && network.LocalReturned && Time.unscaledTime < lanExitCooldownUntil) return;
                    network.ExitMovementTest();
                    return;
                }
            }
            if (match != null)
            {
                var progression = match.GetComponent<MatchProgressionTracker>();
                if (progression != null) progression.ReportSinglePlayerOutcomeBeforeExit();
                match.FlushReplayBeforeExit();
            }
            if (SceneTransitionOverlay.Load("BootScene"))
            {
                if (pausePanel != null) pausePanel.SetActive(false);
                if (settingsPanel != null) settingsPanel.SetActive(false);
            }
        }
    }
}
