using System;
using UnityEngine;

namespace EachOneCoin.Gameplay.Boot
{
    /// <summary>
    /// 主界面纸艺舞台动效协调器（纯 C# 协作者）：
    /// 集中调度背景沙盘、星轨、金币、全屏粒子、翻页遮罩、视差与双折角视觉，不依赖任何具体业务页面控制器。
    /// </summary>
    public sealed class BootMainStageFxCoordinator
    {
        private readonly BootMenuThemeConfig themeConfig;
        private readonly BootSandboardBackgroundView sandboardBackground;
        private readonly BootDynamicBackdropExtrasGraphic dynamicBackdropExtras;
        private readonly BootPointerParallaxController parallaxController;
        private readonly BootScreenFxGraphic screenFx;
        private readonly BootOrbitApparatusView orbitApparatus;
        private readonly BootCoinWidgetView coinWidget;
        private readonly BootPageFlipTransition pageFlipTransition;
        private readonly BootStartModeToggleView startModeToggle;
        private readonly BootCornerFoldView wardrobeCornerFold;
        private readonly BootCornerFoldView codexCornerFold;
        private readonly GameObject versionStampObject;

        private IBootUiAudioService audioService;
        private BootHoverAction lastHoverAction = BootHoverAction.None;
        private bool bound;
        private bool mainVisible = true;
        private bool flipFrozen;

        public event Action WardrobeFoldClicked;
        public event Action CodexFoldClicked;

        public BootPlayMode CurrentPlayMode => startModeToggle != null ? startModeToggle.CurrentMode : BootPlayMode.Solo;

        public BootMainStageFxCoordinator(
            BootMenuThemeConfig themeConfig,
            IBootUiAudioService audioService,
            BootSandboardBackgroundView sandboardBackground,
            BootDynamicBackdropExtrasGraphic dynamicBackdropExtras,
            BootPointerParallaxController parallaxController,
            BootScreenFxGraphic screenFx,
            BootOrbitApparatusView orbitApparatus,
            BootCoinWidgetView coinWidget,
            BootPageFlipTransition pageFlipTransition,
            BootStartModeToggleView startModeToggle,
            BootCornerFoldView wardrobeCornerFold,
            BootCornerFoldView codexCornerFold,
            GameObject versionStampObject)
        {
            this.themeConfig = themeConfig;
            this.audioService = audioService;
            this.sandboardBackground = sandboardBackground;
            this.dynamicBackdropExtras = dynamicBackdropExtras;
            this.parallaxController = parallaxController;
            this.screenFx = screenFx;
            this.orbitApparatus = orbitApparatus;
            this.coinWidget = coinWidget;
            this.pageFlipTransition = pageFlipTransition;
            this.startModeToggle = startModeToggle;
            this.wardrobeCornerFold = wardrobeCornerFold;
            this.codexCornerFold = codexCornerFold;
            this.versionStampObject = versionStampObject;
        }

        public void SetAudioService(IBootUiAudioService service)
        {
            audioService = service;
            if (parallaxController != null)
            {
                parallaxController.ConfigureAudio(service);
            }
        }

        public void Initialize()
        {
            if (bound) return;
            bound = true;

            if (parallaxController != null) parallaxController.ConfigureAudio(audioService);
            if (orbitApparatus != null) orbitApparatus.Configure(themeConfig);
            if (coinWidget != null) coinWidget.CoinClicked += HandleCoinClicked;

            if (startModeToggle != null)
            {
                startModeToggle.ApplyTheme(themeConfig);
                startModeToggle.ModeChanged += HandlePlayModeChanged;
            }

            if (wardrobeCornerFold != null)
            {
                wardrobeCornerFold.Clicked += HandleWardrobeFoldClicked;
                wardrobeCornerFold.HoverChanged += HandleWardrobeHover;
            }

            if (codexCornerFold != null)
            {
                codexCornerFold.Clicked += HandleCodexFoldClicked;
                codexCornerFold.HoverChanged += HandleCodexHover;
            }
        }

        public void Dispose()
        {
            if (!bound) return;
            bound = false;

            if (startModeToggle != null) startModeToggle.ModeChanged -= HandlePlayModeChanged;
            if (coinWidget != null) coinWidget.CoinClicked -= HandleCoinClicked;
            if (wardrobeCornerFold != null)
            {
                wardrobeCornerFold.Clicked -= HandleWardrobeFoldClicked;
                wardrobeCornerFold.HoverChanged -= HandleWardrobeHover;
            }
            if (codexCornerFold != null)
            {
                codexCornerFold.Clicked -= HandleCodexFoldClicked;
                codexCornerFold.HoverChanged -= HandleCodexHover;
            }
        }

        public void SetMainVisible(bool isMainVisible)
        {
            lastHoverAction = BootHoverAction.None;
            mainVisible = isMainVisible;
            if (isMainVisible && (pageFlipTransition == null || !pageFlipTransition.IsPlaying))
            {
                flipFrozen = false;
            }
            ApplyAnimationPauseState();
            if (wardrobeCornerFold != null) wardrobeCornerFold.gameObject.SetActive(isMainVisible);
            if (codexCornerFold != null) codexCornerFold.gameObject.SetActive(isMainVisible);
            if (versionStampObject != null) versionStampObject.SetActive(isMainVisible);

            if (isMainVisible)
            {
                if (coinWidget != null) coinWidget.ResetVisualState();
                SetCornerFoldsClosed(false);
                if (orbitApparatus != null)
                {
                    orbitApparatus.ResetClickFx();
                    orbitApparatus.RefreshRosterImmediate(false);
                }
            }
        }

        public void SetFlipPerformanceFreeze(bool frozen)
        {
            if (flipFrozen == frozen) return;
            flipFrozen = frozen;
            ApplyAnimationPauseState();
        }

        private void ApplyAnimationPauseState()
        {
            bool pauseStage = !mainVisible || flipFrozen;
            if (sandboardBackground != null) sandboardBackground.SetPaused(pauseStage);
            if (dynamicBackdropExtras != null) dynamicBackdropExtras.SetPaused(pauseStage);
            if (parallaxController != null) parallaxController.SetMainVisible(!pauseStage);
            if (orbitApparatus != null) orbitApparatus.SetPaused(pauseStage);
        }

        public void SetHoverAction(BootHoverAction action)
        {
            if (action != BootHoverAction.None && action != lastHoverAction)
            {
                string soundKey = (action == BootHoverAction.Wardrobe || action == BootHoverAction.Codex)
                    ? BootAudioKeys.FoldHop
                    : BootAudioKeys.PaperRustle;
                PlaySound(soundKey);
            }
            lastHoverAction = action;
            if (orbitApparatus != null) orbitApparatus.SetHoverAction(action);
            if (coinWidget != null) coinWidget.SetCrownVisible(action == BootHoverAction.Wardrobe);
            if (dynamicBackdropExtras != null) dynamicBackdropExtras.SetSlowdown(action == BootHoverAction.Quit);
            // 悬停时不触发沙盘倒转或静默，避免来回滑过按钮造成 4 个移动单位轨迹抽搐
        }

        public void PlayStartBurst(BootPlayMode mode)
        {
            PlaySound(mode == BootPlayMode.Lan ? BootAudioKeys.StartLan : BootAudioKeys.StartSolo);

            if (coinWidget != null) coinWidget.PlayStartFastSpin();
            if (orbitApparatus != null) orbitApparatus.TriggerStartBurst(mode);
            if (screenFx != null)
            {
                screenFx.SpawnMenuClickRing(
                    Input.mousePosition,
                    mode == BootPlayMode.Lan ? new Color32(28, 94, 227, 200) : new Color32(232, 166, 34, 210));
                if (mode == BootPlayMode.Solo)
                {
                    Vector3 pos = coinWidget != null
                        ? coinWidget.ScreenCenterPosition
                        : new Vector3(Screen.width * 0.35f, Screen.height * 0.45f, 0f);
                    screenFx.SpawnStartGoldShockwave(pos);
                }
            }
            if (sandboardBackground != null)
            {
                sandboardBackground.SilenceRunners(1.68f);
                sandboardBackground.TriggerWave(mode == BootPlayMode.Lan, new Vector2(0.5f, 0.5f));
            }
        }

        public void PlayReplayClickFx(float duration)
        {
            PlaySound(BootAudioKeys.Replay);
            if (screenFx != null) screenFx.SpawnMenuClickRing(Input.mousePosition, new Color32(31, 34, 40, 128));
            if (orbitApparatus != null) orbitApparatus.TriggerReplayClickFx(duration);
            if (sandboardBackground != null)
            {
                sandboardBackground.TriggerRewindFlash();
                sandboardBackground.SilenceRunners(0.75f);
            }
        }

        public void PlaySettingsClickFx(float duration)
        {
            PlaySound(BootAudioKeys.Settings);
            if (screenFx != null) screenFx.SpawnMenuClickRing(Input.mousePosition, new Color32(31, 34, 40, 128));
            if (orbitApparatus != null) orbitApparatus.TriggerSettingsClickFx(duration);
        }

        public void PlayExitClickFx(float duration)
        {
            PlaySound(BootAudioKeys.Exit);
            if (screenFx != null) screenFx.SpawnMenuClickRing(Input.mousePosition, new Color32(31, 34, 40, 128));
            if (orbitApparatus != null) orbitApparatus.TriggerExitClickFx(duration);
            if (sandboardBackground != null) sandboardBackground.SilenceRunners(0.60f);
            SetCornerFoldsClosed(true);
        }

        public void SetCornerFoldsClosed(bool closed)
        {
            if (wardrobeCornerFold != null) wardrobeCornerFold.SetClosedVisual(closed);
            if (codexCornerFold != null) codexCornerFold.SetClosedVisual(closed);
        }

        public void ResetCoinVisual()
        {
            if (coinWidget != null) coinWidget.ResetVisualState();
        }

        public void PlayWardrobeOpenFlip(Color factionColor, bool isGold, Action onMidpoint)
        {
            PlaySound(BootAudioKeys.PageTurnOpen);
            if (screenFx != null) screenFx.SpawnFoldBurst(Input.mousePosition, false);
            if (pageFlipTransition != null)
            {
                Color dotCol = isGold ? new Color(0.122f, 0.133f, 0.157f, 0.12f) : new Color(1f, 0.93f, 0.94f, 0.16f);
                float dur = themeConfig != null ? themeConfig.pageFlipDuration : 0.62f;
                // 点击左上角 -> 严格从左上向右下翻开
                SetFlipPerformanceFreeze(true);
                pageFlipTransition.PlayFlip(
                    BootPageFlipGraphic.FlipCorner.TopLeft,
                    factionColor,
                    dotCol,
                    true,
                    onMidpoint,
                    () => SetFlipPerformanceFreeze(false),
                    dur);
            }
            else
            {
                onMidpoint?.Invoke();
            }
        }

        public void PlayWardrobeCloseFlip(Action onMidpoint)
        {
            PlaySound(BootAudioKeys.PageTurnClose);
            if (pageFlipTransition != null)
            {
                Color paper = themeConfig != null ? themeConfig.paperBackground : new Color(0.937f, 0.925f, 0.886f, 1f);
                float dur = themeConfig != null ? themeConfig.pageFlipDuration : 0.62f;
                // 点击换装页右下角返回 -> 严格从右下向左上翻回主界面
                SetFlipPerformanceFreeze(true);
                pageFlipTransition.PlayFlip(
                    BootPageFlipGraphic.FlipCorner.BottomRight,
                    paper,
                    Color.clear,
                    false,
                    onMidpoint,
                    () => SetFlipPerformanceFreeze(false),
                    dur);
            }
            else
            {
                onMidpoint?.Invoke();
            }
        }

        public void PlayCodexOpenFlip(Action onMidpoint)
        {
            PlaySound(BootAudioKeys.PageTurnOpen);
            if (screenFx != null) screenFx.SpawnFoldBurst(Input.mousePosition, true);
            if (pageFlipTransition != null)
            {
                Color cobalt = themeConfig != null ? themeConfig.factionBlue : new Color(0.110f, 0.369f, 0.890f, 1f);
                float dur = themeConfig != null ? themeConfig.pageFlipDuration : 0.62f;
                // 点击右下角 -> 严格从右下向左上翻开
                SetFlipPerformanceFreeze(true);
                pageFlipTransition.PlayFlip(
                    BootPageFlipGraphic.FlipCorner.BottomRight,
                    cobalt,
                    new Color(1f, 1f, 1f, 0.16f),
                    true,
                    onMidpoint,
                    () => SetFlipPerformanceFreeze(false),
                    dur);
            }
            else
            {
                onMidpoint?.Invoke();
            }
        }

        public void PlayCodexCloseFlip(Action onMidpoint)
        {
            PlaySound(BootAudioKeys.PageTurnClose);
            if (pageFlipTransition != null)
            {
                Color paper = themeConfig != null ? themeConfig.paperBackground : new Color(0.937f, 0.925f, 0.886f, 1f);
                float dur = themeConfig != null ? themeConfig.pageFlipDuration : 0.62f;
                // 点击图鉴页左上角返回 -> 严格从左上向右下翻回主界面
                SetFlipPerformanceFreeze(true);
                pageFlipTransition.PlayFlip(
                    BootPageFlipGraphic.FlipCorner.TopLeft,
                    paper,
                    Color.clear,
                    false,
                    onMidpoint,
                    () => SetFlipPerformanceFreeze(false),
                    dur);
            }
            else
            {
                onMidpoint?.Invoke();
            }
        }

        private void HandleCoinClicked()
        {
            PlaySound(BootAudioKeys.Coin);
            if (orbitApparatus != null) orbitApparatus.TriggerGoldRipple();
            if (screenFx != null && coinWidget != null) screenFx.SpawnStartGoldShockwave(coinWidget.ScreenCenterPosition);
            if (sandboardBackground != null) sandboardBackground.TriggerCheerAt(new Vector2(0.5f, 0.5f));
        }

        private void HandlePlayModeChanged(BootPlayMode mode)
        {
            PlaySound(mode == BootPlayMode.Lan ? BootAudioKeys.ModeToLan : BootAudioKeys.ModeToSolo);
            if (orbitApparatus != null) orbitApparatus.SetPlayMode(mode);
            if (sandboardBackground != null) sandboardBackground.TriggerWave(mode == BootPlayMode.Lan, new Vector2(0.5f, 0.5f));
        }

        private void HandleWardrobeFoldClicked() => WardrobeFoldClicked?.Invoke();
        private void HandleCodexFoldClicked() => CodexFoldClicked?.Invoke();
        private void HandleWardrobeHover(bool hovering) => SetHoverAction(hovering ? BootHoverAction.Wardrobe : BootHoverAction.None);
        private void HandleCodexHover(bool hovering) => SetHoverAction(hovering ? BootHoverAction.Codex : BootHoverAction.None);

        private void PlaySound(string key)
        {
            audioService?.PlayUiSound(key);
        }
    }
}
