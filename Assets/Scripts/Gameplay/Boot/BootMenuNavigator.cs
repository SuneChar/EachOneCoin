using System.Collections;
using EachOneCoin.Gameplay.Codex;
using QFramework;
using UnityEngine;

namespace EachOneCoin.Gameplay.Boot
{
    public sealed class BootMenuNavigator : MonoBehaviour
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

        private Coroutine modeLaunchCoroutine;
        private Coroutine menuTransitionCoroutine;
        private BootHoverAction lastHoverAction = BootHoverAction.None;
        private bool initialized;

        public BootMenuThemeConfig ThemeConfig => themeConfig;
        public BootPlayMode CurrentPlayMode => startModeToggle != null ? startModeToggle.CurrentMode : BootPlayMode.Solo;
        public bool IsTransitionLocked => transitionGate != null && transitionGate.IsLocked;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        private void OnDestroy()
        {
            if (startModeToggle != null) startModeToggle.ModeChanged -= HandlePlayModeChanged;
            if (coinWidget != null) coinWidget.CoinClicked -= HandleCoinClicked;
            if (wardrobeCornerFold != null)
            {
                wardrobeCornerFold.Clicked -= RequestOpenWardrobe;
                wardrobeCornerFold.HoverChanged -= HandleWardrobeHover;
            }
            if (codexCornerFold != null)
            {
                codexCornerFold.Clicked -= RequestOpenCodex;
                codexCornerFold.HoverChanged -= HandleCodexHover;
            }
        }

        public void InitializeIfNeeded()
        {
            if (initialized) return;
            initialized = true;

            var progression = GameArchitecture.Interface.GetSystem<ProgressionSystem>();
            if (progression != null)
            {
                var rules = achievementCatalog != null ? achievementCatalog.Achievements : AchievementCatalog.CreateDefaultSpecs();
                progression.Configure(new JsonProgressionStorage(), rules);
            }

            if (orbitApparatus != null) orbitApparatus.Configure(themeConfig);
            if (coinWidget != null) coinWidget.CoinClicked += HandleCoinClicked;

            if (startModeToggle != null)
            {
                startModeToggle.ApplyTheme(themeConfig);
                startModeToggle.ModeChanged += HandlePlayModeChanged;
            }

            if (wardrobeCornerFold != null)
            {
                wardrobeCornerFold.Clicked += RequestOpenWardrobe;
                wardrobeCornerFold.HoverChanged += HandleWardrobeHover;
            }

            if (codexCornerFold != null)
            {
                codexCornerFold.Clicked += RequestOpenCodex;
                codexCornerFold.HoverChanged += HandleCodexHover;
            }

            if (codexUi != null)
            {
                codexUi.Initialize(bootMenu, this, codexCatalog, themeConfig);
            }

            if (wardrobeUi != null)
            {
                wardrobeUi.ConfigureVisualTheme(themeConfig, this);
            }
        }

        public void NotifyMainMenuVisibility(bool isMainVisible)
        {
            lastHoverAction = BootHoverAction.None;
            if (sandboardBackground != null) sandboardBackground.SetPaused(!isMainVisible);
            if (dynamicBackdropExtras != null) dynamicBackdropExtras.SetPaused(!isMainVisible);
            if (parallaxController != null) parallaxController.SetMainVisible(isMainVisible);
            if (orbitApparatus != null) orbitApparatus.SetPaused(!isMainVisible);
            if (wardrobeCornerFold != null) wardrobeCornerFold.gameObject.SetActive(isMainVisible);
            if (codexCornerFold != null) codexCornerFold.gameObject.SetActive(isMainVisible);
            if (versionStampObject != null) versionStampObject.SetActive(isMainVisible);
            if (isMainVisible)
            {
                if (transitionGate != null) transitionGate.ForceUnlock();
                if (coinWidget != null) coinWidget.ResetVisualState();
                if (wardrobeCornerFold != null) wardrobeCornerFold.SetClosedVisual(false);
                if (codexCornerFold != null) codexCornerFold.SetClosedVisual(false);
                if (orbitApparatus != null)
                {
                    orbitApparatus.ResetClickFx();
                    orbitApparatus.RefreshRosterImmediate(false);
                }
            }
        }

        public void SetHoverAction(BootHoverAction action)
        {
            if (action != BootHoverAction.None && action != lastHoverAction && bootMenu != null)
            {
                string soundKey = (action == BootHoverAction.Wardrobe || action == BootHoverAction.Codex)
                    ? BootAudioKeys.FoldHop
                    : BootAudioKeys.PaperRustle;
                bootMenu.PlayUiSound(soundKey);
            }
            lastHoverAction = action;
            if (orbitApparatus != null) orbitApparatus.SetHoverAction(action);
            if (coinWidget != null) coinWidget.SetCrownVisible(action == BootHoverAction.Wardrobe);
            if (dynamicBackdropExtras != null) dynamicBackdropExtras.SetSlowdown(action == BootHoverAction.Quit);
            // 悬停时不触发沙盘倒转或静默，避免来回滑过按钮造成 4 个移动单位轨迹抽搐
        }

        public void RequestStartCurrentMode()
        {
            if (IsTransitionLocked || bootMenu == null) return;
            BootPlayMode mode = CurrentPlayMode;
            bootMenu.PlayUiSound(mode == BootPlayMode.Lan ? BootAudioKeys.StartLan : BootAudioKeys.StartSolo);

            if (coinWidget != null) coinWidget.PlayStartFastSpin();
            if (orbitApparatus != null) orbitApparatus.TriggerStartBurst(mode);
            if (screenFx != null)
            {
                screenFx.SpawnMenuClickRing(
                    Input.mousePosition,
                    mode == BootPlayMode.Lan ? new Color32(28, 94, 227, 200) : new Color32(232, 166, 34, 210));
                if (mode == BootPlayMode.Solo)
                {
                    Vector3 pos = coinWidget != null ? coinWidget.ScreenCenterPosition : new Vector3(Screen.width * 0.35f, Screen.height * 0.45f, 0f);
                    screenFx.SpawnStartGoldShockwave(pos);
                }
            }
            if (sandboardBackground != null)
            {
                sandboardBackground.SilenceRunners(1.68f);
                sandboardBackground.TriggerWave(mode == BootPlayMode.Lan, new Vector2(0.5f, 0.5f));
            }

            if (modeLaunchCoroutine != null) StopCoroutine(modeLaunchCoroutine);
            modeLaunchCoroutine = StartCoroutine(LaunchModeAfterBriefBeat(mode));
        }

        public void RequestOpenReplay(System.Action openAction)
        {
            if (IsTransitionLocked || openAction == null) return;
            const float delay = 0.58f;
            if (bootMenu != null) bootMenu.PlayUiSound(BootAudioKeys.Replay);
            if (screenFx != null) screenFx.SpawnMenuClickRing(Input.mousePosition, new Color32(31, 34, 40, 128));
            if (orbitApparatus != null) orbitApparatus.TriggerReplayClickFx(delay);
            if (sandboardBackground != null)
            {
                sandboardBackground.TriggerRewindFlash();
                sandboardBackground.SilenceRunners(0.75f);
            }
            StartMenuTransition(delay, openAction, false);
        }

        public void RequestOpenSettings(System.Action openAction)
        {
            if (IsTransitionLocked || openAction == null) return;
            const float delay = 0.52f;
            if (bootMenu != null) bootMenu.PlayUiSound(BootAudioKeys.Settings);
            if (screenFx != null) screenFx.SpawnMenuClickRing(Input.mousePosition, new Color32(31, 34, 40, 128));
            if (orbitApparatus != null) orbitApparatus.TriggerSettingsClickFx(delay);
            StartMenuTransition(delay, openAction, false);
        }

        public void RequestOpenQuitConfirmation(System.Action openAction)
        {
            if (IsTransitionLocked || openAction == null) return;
            const float delay = 0.50f;
            if (bootMenu != null) bootMenu.PlayUiSound(BootAudioKeys.Exit);
            if (screenFx != null) screenFx.SpawnMenuClickRing(Input.mousePosition, new Color32(31, 34, 40, 128));
            if (orbitApparatus != null) orbitApparatus.TriggerExitClickFx(delay);
            if (sandboardBackground != null) sandboardBackground.SilenceRunners(0.60f);
            if (wardrobeCornerFold != null) wardrobeCornerFold.SetClosedVisual(true);
            if (codexCornerFold != null) codexCornerFold.SetClosedVisual(true);
            StartMenuTransition(delay, openAction, true);
        }

        private void StartMenuTransition(float delaySeconds, System.Action openAction, bool resetFoldsAfter)
        {
            if (menuTransitionCoroutine != null) StopCoroutine(menuTransitionCoroutine);
            menuTransitionCoroutine = StartCoroutine(RunMenuTransitionAfterBeat(delaySeconds, openAction, resetFoldsAfter));
        }

        private IEnumerator RunMenuTransitionAfterBeat(float delaySeconds, System.Action openAction, bool resetFoldsAfter)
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
                if (wardrobeCornerFold != null) wardrobeCornerFold.SetClosedVisual(false);
                if (codexCornerFold != null) codexCornerFold.SetClosedVisual(false);
            }
            openAction?.Invoke();
        }

        public void RequestOpenWardrobe()
        {
            if (IsTransitionLocked || bootMenu == null || wardrobeUi == null) return;
            bootMenu.PlayUiSound(BootAudioKeys.PageTurnOpen);
            if (screenFx != null) screenFx.SpawnFoldBurst(Input.mousePosition, false);
            if (pageFlipTransition != null)
            {
                Color factionCol = wardrobeUi.CurrentFactionBackgroundColor;
                bool isGold = wardrobeUi.PreviewColorIndex == 3;
                Color dotCol = isGold ? new Color(0.122f, 0.133f, 0.157f, 0.12f) : new Color(1f, 0.93f, 0.94f, 0.16f);
                float dur = themeConfig != null ? themeConfig.pageFlipDuration : 0.62f;
                // 点击左上角 -> 严格从左上向右下翻开
                pageFlipTransition.PlayFlip(
                    BootPageFlipGraphic.FlipCorner.TopLeft,
                    factionCol,
                    dotCol,
                    true,
                    () => bootMenu.OpenWardrobeImmediate(),
                    null,
                    dur);
            }
            else
            {
                bootMenu.OpenWardrobeImmediate();
            }
        }

        public void RequestCloseWardrobe(System.Action closeAction)
        {
            if (closeAction == null) return;
            if (bootMenu != null) bootMenu.PlayUiSound(BootAudioKeys.PageTurnClose);
            if (pageFlipTransition != null)
            {
                Color paper = themeConfig != null ? themeConfig.paperBackground : new Color(0.937f, 0.925f, 0.886f, 1f);
                float dur = themeConfig != null ? themeConfig.pageFlipDuration : 0.62f;
                // 点击换装页右下角返回 -> 严格从右下向左上翻回主界面
                pageFlipTransition.PlayFlip(
                    BootPageFlipGraphic.FlipCorner.BottomRight,
                    paper,
                    Color.clear,
                    false,
                    closeAction,
                    null,
                    dur);
            }
            else
            {
                closeAction();
            }
        }

        public void RequestOpenCodex()
        {
            if (IsTransitionLocked || bootMenu == null || codexUi == null) return;
            bootMenu.PlayUiSound(BootAudioKeys.PageTurnOpen);
            if (screenFx != null) screenFx.SpawnFoldBurst(Input.mousePosition, true);
            if (pageFlipTransition != null)
            {
                Color cobalt = themeConfig != null ? themeConfig.factionBlue : new Color(0.110f, 0.369f, 0.890f, 1f);
                float dur = themeConfig != null ? themeConfig.pageFlipDuration : 0.62f;
                // 点击右下角 -> 严格从右下向左上翻开
                pageFlipTransition.PlayFlip(
                    BootPageFlipGraphic.FlipCorner.BottomRight,
                    cobalt,
                    new Color(1f, 1f, 1f, 0.16f),
                    true,
                    () => codexUi.Open(),
                    null,
                    dur);
            }
            else
            {
                codexUi.Open();
            }
        }

        public void RequestCloseCodex(System.Action closeAction)
        {
            if (closeAction == null) return;
            if (bootMenu != null) bootMenu.PlayUiSound(BootAudioKeys.PageTurnClose);
            if (pageFlipTransition != null)
            {
                Color paper = themeConfig != null ? themeConfig.paperBackground : new Color(0.937f, 0.925f, 0.886f, 1f);
                float dur = themeConfig != null ? themeConfig.pageFlipDuration : 0.62f;
                // 点击图鉴页左上角返回 -> 严格从左上向右下翻回主界面
                pageFlipTransition.PlayFlip(
                    BootPageFlipGraphic.FlipCorner.TopLeft,
                    paper,
                    Color.clear,
                    false,
                    closeAction,
                    null,
                    dur);
            }
            else
            {
                closeAction();
            }
        }

        private void HandleCoinClicked()
        {
            if (bootMenu != null) bootMenu.PlayUiSound(BootAudioKeys.Coin);
            if (orbitApparatus != null) orbitApparatus.TriggerGoldRipple();
            if (screenFx != null && coinWidget != null) screenFx.SpawnStartGoldShockwave(coinWidget.ScreenCenterPosition);
            if (sandboardBackground != null) sandboardBackground.TriggerCheerAt(new Vector2(0.5f, 0.5f));
        }

        private void HandlePlayModeChanged(BootPlayMode mode)
        {
            if (bootMenu != null) bootMenu.PlayUiSound(mode == BootPlayMode.Lan ? BootAudioKeys.ModeToLan : BootAudioKeys.ModeToSolo);
            if (orbitApparatus != null) orbitApparatus.SetPlayMode(mode);
            if (sandboardBackground != null) sandboardBackground.TriggerWave(mode == BootPlayMode.Lan, new Vector2(0.5f, 0.5f));
        }

        private void HandleWardrobeHover(bool hovering) => SetHoverAction(hovering ? BootHoverAction.Wardrobe : BootHoverAction.None);
        private void HandleCodexHover(bool hovering) => SetHoverAction(hovering ? BootHoverAction.Codex : BootHoverAction.None);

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

            if (coinWidget != null) coinWidget.ResetVisualState();

            if (mode == BootPlayMode.Lan && lanRoomUi != null)
            {
                lanRoomUi.Open();
            }
            else if (bootMenu != null)
            {
                bootMenu.OpenSinglePlayerMenu();
            }
        }
    }
}
