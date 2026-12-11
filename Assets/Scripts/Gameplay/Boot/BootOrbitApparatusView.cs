using EachOneCoin.Networking;
using Mirror;
using UnityEngine;

namespace EachOneCoin.Gameplay.Boot
{
    public sealed class BootOrbitApparatusView : MonoBehaviour
    {
        private enum ClickFxKind
        {
            None = 0,
            StartSolo = 1,
            StartLan = 2,
            Replay = 3,
            Settings = 4,
            Exit = 5
        }

        // 四个圆环等距 32px：金币外缘 ~66 -> 内轨 98 -> 中轨 130 -> 外轨 162
        [SerializeField] private BootOrbitLinesGraphic orbitGraphic;
        [SerializeField] private BootOrbitDiamondTagView[] nodeTags = new BootOrbitDiamondTagView[4];
        [SerializeField] private float[] nodeBaseRadii = { 98f, 130f, 130f, 162f };
        [SerializeField] private float[] nodeBaseAnglesDeg = { 25.8f, 123.2f, 297.9f, 213.1f };
        [SerializeField] private float[] nodeAngularSpeedsDeg = { 19.5f, -14.3f, -14.3f, 10.9f };
        [SerializeField] private float rosterRefreshInterval = 0.5f;

        private readonly Vector2[] nodePositions = new Vector2[4];
        private readonly float[] currentAnglesDeg = new float[4];
        private readonly BootOrbitNodeInfo[] rosterBuffer = new BootOrbitNodeInfo[4];

        private BootMenuThemeConfig themeConfig;
        private BootPlayMode currentMode = BootPlayMode.Solo;
        private BootHoverAction hoverAction = BootHoverAction.None;
        private Vector2 pointerParallax;
        private bool paused;

        private float currentOrbitScale = 1f;
        private float currentSpeedMult = 1f;
        private float currentPull;
        private float currentModeBlend;
        private float currentLanAlpha;
        private float currentLanBoost;
        private float currentSwatchReveal;
        private float currentReplayTicks;
        private float currentSettingsDial;
        private float targetSettingsDial;
        private float currentSettingsActive;
        private bool settingsStep2Pending;
        private float settingsStep2Timer;
        private float currentRewindOffset;
        private float targetRewindOffset;
        private float currentExitFade;
        private ClickFxKind clickFxKind = ClickFxKind.None;
        private float clickFxTimer;
        private float clickFxDuration = 0.6f;
        private float rosterTimer;
        private float pulseTime;

        private void Awake()
        {
            ResetDefaultAngles();
        }

        private void ResetDefaultAngles()
        {
            for (int i = 0; i < 4; i++)
            {
                currentAnglesDeg[i] = i < nodeBaseAnglesDeg.Length ? nodeBaseAnglesDeg[i] : i * 90f;
            }
        }

        public void Configure(BootMenuThemeConfig theme)
        {
            themeConfig = theme;
            RefreshRosterImmediate(true);
            SyncDefaultVisualsOnce();
        }

        public void SetPointerParallax(Vector2 normalizedPointer)
        {
            pointerParallax = normalizedPointer;
        }

        public void SetPlayMode(BootPlayMode mode)
        {
            bool changed = currentMode != mode;
            currentMode = mode;
            if (changed)
            {
                if (orbitGraphic != null)
                {
                    if (mode == BootPlayMode.Lan) orbitGraphic.SpawnRadarPulse();
                    else orbitGraphic.SpawnGoldRipple();
                }
                RefreshRosterImmediate(false);
            }
        }

        public void SetHoverAction(BootHoverAction action)
        {
            if (hoverAction != BootHoverAction.Settings && action == BootHoverAction.Settings && clickFxKind != ClickFxKind.Settings)
            {
                targetSettingsDial = currentSettingsDial + 24f;
            }
            hoverAction = action;
        }

        public void SetPaused(bool isPaused)
        {
            paused = isPaused;
            if (orbitGraphic != null) orbitGraphic.SetPaused(isPaused);
        }

        public void TriggerStartBurst(BootPlayMode mode)
        {
            clickFxKind = mode == BootPlayMode.Lan ? ClickFxKind.StartLan : ClickFxKind.StartSolo;
            clickFxDuration = 0.92f;
            clickFxTimer = clickFxDuration;
            if (orbitGraphic == null) return;
            if (mode == BootPlayMode.Lan)
            {
                orbitGraphic.SpawnRadarPulse();
                orbitGraphic.SpawnRadarPulse();
            }
            else
            {
                orbitGraphic.SpawnGoldRipple();
            }
        }

        public void TriggerReplayClickFx(float duration = 0.58f)
        {
            clickFxKind = ClickFxKind.Replay;
            clickFxDuration = Mathf.Max(0.2f, duration);
            clickFxTimer = clickFxDuration;
            targetRewindOffset -= 180f;
        }

        public void TriggerSettingsClickFx(float duration = 0.52f)
        {
            clickFxKind = ClickFxKind.Settings;
            clickFxDuration = Mathf.Max(0.2f, duration);
            clickFxTimer = clickFxDuration;
            targetSettingsDial = currentSettingsDial + 22.5f;
            settingsStep2Pending = true;
            settingsStep2Timer = 0.18f;
        }

        public void TriggerExitClickFx(float duration = 0.50f)
        {
            clickFxKind = ClickFxKind.Exit;
            clickFxDuration = Mathf.Max(0.2f, duration);
            clickFxTimer = clickFxDuration;
        }

        public void ResetClickFx()
        {
            clickFxKind = ClickFxKind.None;
            clickFxTimer = 0f;
            settingsStep2Pending = false;
            settingsStep2Timer = 0f;
            currentExitFade = 0f;
        }

        public void TriggerGoldRipple()
        {
            if (orbitGraphic != null) orbitGraphic.SpawnGoldRipple();
        }

        public void RefreshRosterImmediate(bool immediateAlpha = false)
        {
            rosterTimer = 0f;
            var network = NetworkManager.singleton as LanNetworkManager;
            BootOrbitRosterService.BuildRoster(currentMode, network, rosterBuffer);
            if (nodeTags == null) return;
            int count = Mathf.Min(nodeTags.Length, rosterBuffer.Length);
            for (int i = 0; i < count; i++)
            {
                if (nodeTags[i] != null)
                {
                    nodeTags[i].SetNodeInfo(rosterBuffer[i], currentMode, themeConfig, immediateAlpha);
                }
            }
        }

        public void SyncDefaultVisualsOnce()
        {
            ResetDefaultAngles();
            for (int i = 0; i < 4; i++)
            {
                float r = i < nodeBaseRadii.Length ? nodeBaseRadii[i] : 132f;
                float rad = currentAnglesDeg[i] * Mathf.Deg2Rad;
                Vector2 pos = new Vector2(Mathf.Cos(rad) * r, Mathf.Sin(rad) * r);
                nodePositions[i] = pos;
                if (nodeTags != null && i < nodeTags.Length && nodeTags[i] != null)
                {
                    nodeTags[i].SetAnchoredPositionOutward(pos);
                }
            }
            if (orbitGraphic != null)
            {
                float initLanAlpha = currentMode == BootPlayMode.Lan ? 1f : 0f;
                orbitGraphic.SetDisplayContext(1f - initLanAlpha, 0f, Vector2.zero, Vector2.zero);
                orbitGraphic.SetExtendedVisualState(0f, 0f);
                orbitGraphic.SetState(1f, 1f, initLanAlpha, 0f, 0f, 0f, 0f, 0f, nodePositions);
            }
        }

        private void OnEnable()
        {
            if (orbitGraphic != null) orbitGraphic.SetPaused(paused);
            ResetClickFx();
            RefreshRosterImmediate(true);
            SyncDefaultVisualsOnce();
        }

        private void Update()
        {
            if (paused) return;

            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            pulseTime += dt;
            if (currentMode == BootPlayMode.Lan)
            {
                rosterTimer += dt;
                if (rosterTimer >= rosterRefreshInterval)
                {
                    RefreshRosterImmediate(false);
                }
            }

            if (clickFxTimer > 0f)
            {
                clickFxTimer = Mathf.Max(0f, clickFxTimer - dt);
                if (clickFxTimer <= 0f)
                {
                    clickFxKind = ClickFxKind.None;
                }
            }

            if (settingsStep2Pending)
            {
                settingsStep2Timer -= dt;
                if (settingsStep2Timer <= 0f)
                {
                    settingsStep2Pending = false;
                    targetSettingsDial += 22.5f;
                }
            }

            float targetScale = 1f;
            float targetSpeed = 1f;
            float targetLanAlpha = currentMode == BootPlayMode.Lan ? 1f : 0f;
            float targetLanBoost = 0f;
            float targetSwatch = 0f;
            float targetReplay = 0f;
            float targetSettingsActive = 0f;
            float targetExit = 0f;
            float targetPull = 0f;

            switch (hoverAction)
            {
                case BootHoverAction.StartSolo:
                    targetScale = 0.916f;
                    targetSpeed = 2.4f;
                    targetPull = 0.14f;
                    break;
                case BootHoverAction.StartLan:
                    targetScale = 1.0f;
                    targetSpeed = 1.35f;
                    targetLanAlpha = 1f;
                    targetLanBoost = 1f;
                    break;
                case BootHoverAction.Wardrobe:
                    targetScale = 1.02f;
                    targetSpeed = 0.78f;
                    targetSwatch = 1f;
                    break;
                case BootHoverAction.Codex:
                    targetScale = 0.98f;
                    targetSpeed = 0.78f;
                    break;
                case BootHoverAction.Replay:
                    targetScale = 0.97f;
                    targetSpeed = -1.25f;
                    targetReplay = 1f;
                    break;
                case BootHoverAction.Settings:
                    targetScale = 1.018f;
                    targetSpeed = 0.42f;
                    targetSettingsActive = 1f;
                    break;
                case BootHoverAction.Quit:
                    targetScale = 1.04f;
                    targetSpeed = 0.32f;
                    targetExit = 0.72f;
                    break;
            }

            float fxProg = clickFxKind != ClickFxKind.None && clickFxDuration > 0.01f
                ? 1f - (clickFxTimer / clickFxDuration)
                : 0f;

            switch (clickFxKind)
            {
                case ClickFxKind.StartSolo:
                    if (fxProg < 0.48f)
                    {
                        targetScale = 0.80f;
                        targetSpeed = 3.6f;
                        targetPull = 0.82f;
                    }
                    else
                    {
                        targetScale = 1.0f;
                        targetSpeed = 1.3f;
                        targetPull = 0f;
                    }
                    break;
                case ClickFxKind.StartLan:
                    targetLanAlpha = 1f;
                    targetLanBoost = 1f;
                    targetSpeed = 1.6f;
                    break;
                case ClickFxKind.Replay:
                    targetReplay = 1f;
                    targetScale = 0.96f;
                    targetSpeed = -2.2f;
                    break;
                case ClickFxKind.Settings:
                    targetScale = 1.02f;
                    targetSpeed = 0.32f;
                    targetSettingsActive = 1f;
                    break;
                case ClickFxKind.Exit:
                    targetScale = 1.12f;
                    targetSpeed = 0.15f;
                    targetExit = 0.82f;
                    break;
            }

            bool dialControlled = hoverAction == BootHoverAction.Settings || clickFxKind == ClickFxKind.Settings;
            if (dialControlled)
            {
                currentSettingsDial = Mathf.Lerp(currentSettingsDial, targetSettingsDial, 1f - Mathf.Exp(-13f * dt));
            }
            else
            {
                currentSettingsDial += dt * 3.8f * currentSpeedMult;
                if (currentSettingsDial > 3600f || currentSettingsDial < -3600f) currentSettingsDial %= 360f;
                targetSettingsDial = currentSettingsDial;
            }

            float k = 1f - Mathf.Exp(-9f * dt);
            currentOrbitScale = Mathf.Lerp(currentOrbitScale, targetScale, k);
            currentSpeedMult = Mathf.Lerp(currentSpeedMult, targetSpeed, k);
            currentPull = Mathf.Lerp(currentPull, targetPull, 1f - Mathf.Exp(-12f * dt));
            currentModeBlend = Mathf.Lerp(currentModeBlend, currentMode == BootPlayMode.Lan ? 1f : 0f, k);
            currentLanAlpha = Mathf.Lerp(currentLanAlpha, targetLanAlpha, 1f - Mathf.Exp(-10f * dt));
            currentLanBoost = Mathf.Lerp(currentLanBoost, targetLanBoost, 1f - Mathf.Exp(-12f * dt));
            currentSwatchReveal = Mathf.Lerp(currentSwatchReveal, targetSwatch, k);
            currentReplayTicks = Mathf.Lerp(currentReplayTicks, targetReplay, k);
            currentSettingsActive = Mathf.Lerp(currentSettingsActive, targetSettingsActive, 1f - Mathf.Exp(-11f * dt));
            currentRewindOffset = Mathf.Lerp(currentRewindOffset, targetRewindOffset, 1f - Mathf.Exp(-11f * dt));
            currentExitFade = Mathf.Lerp(currentExitFade, targetExit, k);

            Vector2 pMid = new Vector2(pointerParallax.x * 6f, -pointerParallax.y * 6f);
            Vector2 pOut = new Vector2(pointerParallax.x * 3.5f, -pointerParallax.y * 3.5f);

            bool tagsActive = currentMode == BootPlayMode.Lan || currentModeBlend > 0.005f;
            for (int i = 0; i < 4; i++)
            {
                float spd = i < nodeAngularSpeedsDeg.Length ? nodeAngularSpeedsDeg[i] : 14f;
                currentAnglesDeg[i] += spd * currentSpeedMult * dt;
                float baseR = i < nodeBaseRadii.Length ? nodeBaseRadii[i] : 132f;
                float r = Mathf.Max(82f, baseR * currentOrbitScale * (1f - currentPull * 0.78f));
                float rad = (currentAnglesDeg[i] + currentRewindOffset) * Mathf.Deg2Rad;
                Vector2 pos = new Vector2(Mathf.Cos(rad) * r, Mathf.Sin(rad) * r);
                nodePositions[i] = pos;
                if (tagsActive && nodeTags != null && i < nodeTags.Length && nodeTags[i] != null)
                {
                    Vector2 originOff = (i == 3) ? pOut : pMid;
                    nodeTags[i].SetAnchoredPositionOutward(pos + originOff);
                }
            }

            if (orbitGraphic != null)
            {
                orbitGraphic.SetDisplayContext(1f - currentModeBlend, pulseTime, pMid, pOut);
                orbitGraphic.SetExtendedVisualState(currentSettingsActive, currentRewindOffset);
                orbitGraphic.SetState(
                    currentOrbitScale,
                    currentSpeedMult,
                    currentLanAlpha,
                    currentLanBoost,
                    currentSwatchReveal,
                    currentReplayTicks,
                    currentSettingsDial,
                    currentExitFade,
                    nodePositions);
            }
        }
    }
}
