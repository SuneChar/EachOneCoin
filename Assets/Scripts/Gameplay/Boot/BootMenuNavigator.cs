// 主菜单 UI 解耦架构、接口契约与协作交接详见：Docs/主菜单UI解耦与架构交接报告.md
using System;
using System.Collections;
using EachOneCoin.Gameplay.Codex;
using QFramework;
using UnityEngine;

namespace EachOneCoin.Gameplay.Boot
{
    public sealed class BootMenuNavigator : MonoBehaviour, IBootTransitionHost
    {
        [Header("核心配置")]
        [SerializeField] private BootMenuThemeConfig themeConfig;
        [SerializeField] private AchievementCatalog achievementCatalog;
        [SerializeField] private CodexCatalog codexCatalog;

        [Header("场景与控制器引用")]
        [SerializeField] private BootMenu bootMenu;
        [SerializeField] private WardrobeUI wardrobeUi;
        [SerializeField] private CodexUI codexUi;
        [SerializeField] private LanRoomUI lanRoomUi;

        [Header("纸艺动效与子控件")]
        [SerializeField] private BootSandboardBackgroundView sandboardBackground;
        [SerializeField] private BootDynamicBackdropExtrasGraphic dynamicBackdropExtras;
        [SerializeField] private BootPointerParallaxController parallaxController;
        [SerializeField] private BootScreenFxGraphic screenFx;
        [SerializeField] private BootOrbitApparatusView orbitApparatus;
        [SerializeField] private BootCoinWidgetView coinWidget;
        [SerializeField] private BootPageFlipTransition pageFlipTransition;
        [SerializeField] private BootTransitionGate transitionGate;
        [SerializeField] private BootStartModeToggleView startModeToggle;
        [SerializeField] private BootCornerFoldView wardrobeCornerFold;
        [SerializeField] private BootCornerFoldView codexCornerFold;
        [SerializeField] private GameObject versionStampObject;

        private BootMainStageFxCoordinator stageFx;
        private BootMenuHostBindings hostBindings;
        private Coroutine modeLaunchCoroutine;
        private Coroutine menuTransitionCoroutine;
        private bool initialized;

        public BootMenuThemeConfig ThemeConfig => themeConfig;
        public BootPlayMode CurrentPlayMode => stageFx != null
            ? stageFx.CurrentPlayMode
            : (startModeToggle != null ? startModeToggle.CurrentMode : BootPlayMode.Solo);
        public bool IsTransitionLocked => transitionGate != null && transitionGate.IsLocked;
        private bool HasActiveTransition => modeLaunchCoroutine != null
            || menuTransitionCoroutine != null
            || (pageFlipTransition != null && pageFlipTransition.IsPlaying);

        private void Awake()
        {
            InitializeIfNeeded();
        }

        private void OnDestroy()
        {
            if (stageFx != null)
            {
                stageFx.WardrobeFoldClicked -= RequestOpenWardrobe;
                stageFx.CodexFoldClicked -= RequestOpenCodex;
                stageFx.Dispose();
            }
        }

        public void BindHost(BootMenuHostBindings bindings)
        {
            hostBindings = bindings;
            IBootUiAudioService audio = ResolveAudioService();
            if (stageFx != null)
            {
                stageFx.SetAudioService(audio);
            }
            if (initialized)
            {
                BindSubPages(audio);
            }
        }

        public void InitializeIfNeeded()
        {
            if (initialized) return;
            initialized = true;

            EnsureFallbackHostBindings();
            InitializeProgressionSystem();

            IBootUiAudioService audio = ResolveAudioService();
            stageFx = new BootMainStageFxCoordinator(
                themeConfig,
                audio,
                sandboardBackground,
                dynamicBackdropExtras,
                parallaxController,
                screenFx,
                orbitApparatus,
                coinWidget,
                pageFlipTransition,
                startModeToggle,
                wardrobeCornerFold,
                codexCornerFold,
                versionStampObject);
            stageFx.WardrobeFoldClicked += RequestOpenWardrobe;
            stageFx.CodexFoldClicked += RequestOpenCodex;
            stageFx.Initialize();

            BindSubPages(audio);
        }

        public void NotifyMainMenuVisibility(bool isMainVisible)
        {
            if (isMainVisible && transitionGate != null && !HasActiveTransition)
            {
                transitionGate.ForceUnlock();
            }
            stageFx?.SetMainVisible(isMainVisible);
        }

        public void SetHoverAction(BootHoverAction action)
        {
            stageFx?.SetHoverAction(action);
        }

        public void RequestStartCurrentMode()
        {
            if (IsTransitionLocked) return;
            BootPlayMode mode = CurrentPlayMode;
            if (!Application.isPlaying || !gameObject.activeInHierarchy)
            {
                if (mode == BootPlayMode.Lan)
                {
                    hostBindings?.OpenLanRoom?.Invoke();
                }
                else
                {
                    hostBindings?.OpenSinglePlayerMenu?.Invoke();
                }
                return;
            }

            stageFx?.PlayStartBurst(mode);

            if (modeLaunchCoroutine != null)
            {
                StopCoroutine(modeLaunchCoroutine);
                modeLaunchCoroutine = null;
                if (transitionGate != null) transitionGate.Release();
            }
            modeLaunchCoroutine = StartCoroutine(LaunchModeAfterBriefBeat(mode));
        }

        public void RequestCloseSinglePlayer(Action closeAction)
        {
            if (IsTransitionLocked || closeAction == null) return;
            PlayPaperTurnClose(closeAction);
        }

        public void RequestCloseLanRoom(Action closeAction)
        {
            if (IsTransitionLocked || closeAction == null) return;
            PlayPaperTurnClose(closeAction);
        }

        public void RequestOpenReplay(Action openAction)
        {
            if (IsTransitionLocked || openAction == null) return;
            if (!Application.isPlaying || !gameObject.activeInHierarchy || pageFlipTransition == null)
            {
                openAction();
                return;
            }

            const float delay = 0.58f;
            stageFx?.PlayReplayClickFx(delay);
            StartMenuTransition(delay, () => PlayPaperTurnOpen(openAction), false);
        }

        public void RequestCloseReplay(Action closeAction)
        {
            if (IsTransitionLocked || closeAction == null) return;
            PlayPaperTurnClose(closeAction);
        }

        public void RequestOpenSettings(Action openAction)
        {
            if (IsTransitionLocked || openAction == null) return;
            const float delay = 0.52f;
            stageFx?.PlaySettingsClickFx(delay);
            StartMenuTransition(delay, openAction, false);
        }

        public void RequestOpenQuitConfirmation(Action openAction)
        {
            if (IsTransitionLocked || openAction == null) return;
            const float delay = 0.50f;
            stageFx?.PlayExitClickFx(delay);
            StartMenuTransition(delay, openAction, true);
        }

        public void RequestOpenWardrobe()
        {
            Action openWardrobe = hostBindings?.OpenWardrobeImmediate;
            if (IsTransitionLocked || openWardrobe == null) return;

            Color factionCol = hostBindings.ResolveWardrobeFactionColor != null
                ? hostBindings.ResolveWardrobeFactionColor()
                : new Color(0.878f, 0.196f, 0.275f, 1f);
            bool isGold = hostBindings.ResolveWardrobeIsGold != null && hostBindings.ResolveWardrobeIsGold();

            if (stageFx != null)
            {
                stageFx.PlayWardrobeOpenFlip(factionCol, isGold, openWardrobe);
            }
            else
            {
                openWardrobe();
            }
        }

        public void RequestCloseWardrobe(Action closeAction)
        {
            if (IsTransitionLocked || closeAction == null) return;
            if (stageFx != null)
            {
                stageFx.PlayWardrobeCloseFlip(closeAction);
            }
            else
            {
                closeAction();
            }
        }

        public void RequestOpenCodex()
        {
            Action openCodex = hostBindings?.OpenCodexImmediate;
            if (IsTransitionLocked || openCodex == null) return;

            if (stageFx != null)
            {
                stageFx.PlayCodexOpenFlip(openCodex);
            }
            else
            {
                openCodex();
            }
        }

        public void RequestCloseCodex(Action closeAction)
        {
            if (IsTransitionLocked || closeAction == null) return;
            if (stageFx != null)
            {
                stageFx.PlayCodexCloseFlip(closeAction);
            }
            else
            {
                closeAction();
            }
        }

        private void StartMenuTransition(float delaySeconds, Action openAction, bool resetFoldsAfter)
        {
            if (menuTransitionCoroutine != null)
            {
                StopCoroutine(menuTransitionCoroutine);
                menuTransitionCoroutine = null;
                if (transitionGate != null) transitionGate.Release();
            }
            menuTransitionCoroutine = StartCoroutine(RunMenuTransitionAfterBeat(delaySeconds, openAction, resetFoldsAfter));
        }

        private IEnumerator RunMenuTransitionAfterBeat(float delaySeconds, Action openAction, bool resetFoldsAfter)
        {
            if (transitionGate != null) transitionGate.Acquire();
            float elapsed = 0f;
            while (elapsed < delaySeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            menuTransitionCoroutine = null;
            if (transitionGate != null) transitionGate.Release();
            if (resetFoldsAfter)
            {
                stageFx?.SetCornerFoldsClosed(false);
            }
            openAction?.Invoke();
        }

        private IEnumerator LaunchModeAfterBriefBeat(BootPlayMode mode)
        {
            if (transitionGate != null) transitionGate.Acquire();
            float delay = themeConfig != null ? Mathf.Clamp(themeConfig.modeTransitionDuration, 0.35f, 1.50f) : 0.92f;
            float elapsed = 0f;
            while (elapsed < delay)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            modeLaunchCoroutine = null;
            if (transitionGate != null) transitionGate.Release();

            stageFx?.ResetCoinVisual();

            if (mode == BootPlayMode.Lan)
            {
                Action openLan = hostBindings?.OpenLanRoom;
                if (openLan != null)
                {
                    PlayPaperTurnOpen(openLan);
                }
            }
            else
            {
                Action openSinglePlayer = hostBindings?.OpenSinglePlayerMenu;
                if (openSinglePlayer != null)
                {
                    PlayPaperTurnOpen(openSinglePlayer);
                }
            }
        }

        private void PlayPaperTurnOpen(Action onSwapTargetPage)
        {
            if (onSwapTargetPage == null) return;
            if (!Application.isPlaying || !gameObject.activeInHierarchy || pageFlipTransition == null)
            {
                onSwapTargetPage();
                return;
            }

            ResolveAudioService()?.PlayUiSound(BootAudioKeys.PageTurnOpen);
            Color paper = themeConfig != null ? themeConfig.paperBackground : new Color(0.937f, 0.925f, 0.886f, 1f);
            stageFx?.SetFlipPerformanceFreeze(true);
            pageFlipTransition.PlayFlip(
                BootPageFlipGraphic.FlipCorner.BottomRight,
                paper,
                Color.clear,
                false,
                onSwapTargetPage,
                () => stageFx?.SetFlipPerformanceFreeze(false),
                0.54f);
        }

        private void PlayPaperTurnClose(Action onSwapTargetPage)
        {
            if (onSwapTargetPage == null) return;
            if (!Application.isPlaying || !gameObject.activeInHierarchy || pageFlipTransition == null)
            {
                onSwapTargetPage();
                return;
            }

            ResolveAudioService()?.PlayUiSound(BootAudioKeys.PageTurnClose);
            Color paper = themeConfig != null ? themeConfig.paperBackground : new Color(0.937f, 0.925f, 0.886f, 1f);
            stageFx?.SetFlipPerformanceFreeze(true);
            pageFlipTransition.PlayFlip(
                BootPageFlipGraphic.FlipCorner.TopLeft,
                paper,
                Color.clear,
                false,
                onSwapTargetPage,
                () => stageFx?.SetFlipPerformanceFreeze(false),
                0.50f);
        }

        private void InitializeProgressionSystem()
        {
            var progression = GameArchitecture.Interface.GetSystem<ProgressionSystem>();
            if (progression != null)
            {
                var rules = achievementCatalog != null ? achievementCatalog.Achievements : AchievementCatalog.CreateDefaultSpecs();
                progression.Configure(new JsonProgressionStorage(), rules);
            }
        }

        private void BindSubPages(IBootUiAudioService audio)
        {
            if (codexUi != null)
            {
                codexUi.Initialize(
                    audio,
                    this,
                    codexCatalog,
                    themeConfig,
                    hostBindings?.ResolveMapCatalog?.Invoke(),
                    hostBindings?.OnCodexOpenChanged,
                    hostBindings?.IsUsingGamepad);
            }

            if (wardrobeUi != null)
            {
                wardrobeUi.ConfigureVisualTheme(themeConfig, this, audio);
            }
        }

        private IBootUiAudioService ResolveAudioService()
        {
            if (hostBindings != null && hostBindings.Audio != null) return hostBindings.Audio;
            return bootMenu;
        }

        private void EnsureFallbackHostBindings()
        {
            if (hostBindings != null) return;
            hostBindings = new BootMenuHostBindings
            {
                Audio = bootMenu,
                OpenWardrobeImmediate = () => { if (bootMenu != null) bootMenu.OpenWardrobeImmediate(); },
                OpenSinglePlayerMenu = () => { if (bootMenu != null) bootMenu.OpenSinglePlayerMenu(); },
                OpenLanRoom = () => { if (lanRoomUi != null) lanRoomUi.Open(); },
                OpenCodexImmediate = () => { if (codexUi != null) codexUi.Open(); },
                OnCodexOpenChanged = open => { if (bootMenu != null) bootMenu.SetCodexOpen(open); },
                IsUsingGamepad = () => bootMenu != null && bootMenu.UsingGamepad,
                ResolveMapCatalog = () => bootMenu != null ? bootMenu.MapCatalog : null,
                ResolveWardrobeFactionColor = () => wardrobeUi != null
                    ? wardrobeUi.CurrentFactionBackgroundColor
                    : new Color(0.878f, 0.196f, 0.275f, 1f),
                ResolveWardrobeIsGold = () => wardrobeUi != null && wardrobeUi.PreviewColorIndex == 3
            };
        }
    }
}
