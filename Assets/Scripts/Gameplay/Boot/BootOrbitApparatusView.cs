using EachOneCoin.Networking;
using Mirror;
using UnityEngine;

namespace EachOneCoin.Gameplay.Boot
{
    public sealed class BootOrbitApparatusView : MonoBehaviour
    {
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
        private float currentExitFade;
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

        public void SetHoverAction(BootHoverAction action) => hoverAction = action;
        public void SetPaused(bool isPaused) => paused = isPaused;

        public void TriggerStartBurst(BootPlayMode mode)
        {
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
                orbitGraphic.SetDisplayContext(1f, 0f, Vector2.zero, Vector2.zero);
                orbitGraphic.SetState(1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, nodePositions);
            }
        }

        private void OnEnable()
        {
            RefreshRosterImmediate(true);
            SyncDefaultVisualsOnce();
        }

        private void Update()
        {
            if (paused) return;

            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            pulseTime += dt;
            rosterTimer += dt;
            if (rosterTimer >= rosterRefreshInterval)
            {
                RefreshRosterImmediate(false);
            }

            float targetScale = 1f;
            float targetSpeed = 1f;
            float targetLanAlpha = 0f;
            float targetLanBoost = 0f;
            float targetSwatch = 0f;
            float targetReplay = 0f;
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
                    targetLanBoost = 0.45f;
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
                    targetScale = 0.99f;
                    targetSpeed = 0.65f;
                    currentSettingsDial = Mathf.Lerp(currentSettingsDial, 10f, 1f - Mathf.Exp(-10f * dt));
                    break;
                case BootHoverAction.Quit:
                    targetScale = 1.04f;
                    targetSpeed = 0.32f;
                    targetExit = 0.72f;
                    break;
            }

            if (hoverAction != BootHoverAction.Settings)
            {
                currentSettingsDial = Mathf.Lerp(currentSettingsDial, 0f, 1f - Mathf.Exp(-8f * dt));
            }

            float k = 1f - Mathf.Exp(-9f * dt);
            currentOrbitScale = Mathf.Lerp(currentOrbitScale, targetScale, k);
            currentSpeedMult = Mathf.Lerp(currentSpeedMult, targetSpeed, k);
            currentPull = Mathf.Lerp(currentPull, targetPull, k);
            currentModeBlend = Mathf.Lerp(currentModeBlend, currentMode == BootPlayMode.Lan ? 1f : 0f, k);
            currentLanAlpha = Mathf.Lerp(currentLanAlpha, targetLanAlpha, k);
            currentLanBoost = Mathf.Lerp(currentLanBoost, targetLanBoost, k);
            currentSwatchReveal = Mathf.Lerp(currentSwatchReveal, targetSwatch, k);
            currentReplayTicks = Mathf.Lerp(currentReplayTicks, targetReplay, k);
            currentExitFade = Mathf.Lerp(currentExitFade, targetExit, k);

            Vector2 pMid = new Vector2(pointerParallax.x * 6f, -pointerParallax.y * 6f);
            Vector2 pOut = new Vector2(pointerParallax.x * 3.5f, -pointerParallax.y * 3.5f);

            for (int i = 0; i < 4; i++)
            {
                float spd = i < nodeAngularSpeedsDeg.Length ? nodeAngularSpeedsDeg[i] : 14f;
                currentAnglesDeg[i] += spd * currentSpeedMult * dt;
                float baseR = i < nodeBaseRadii.Length ? nodeBaseRadii[i] : 132f;
                float r = Mathf.Max(82f, baseR * currentOrbitScale * (1f - currentPull * 0.78f));
                float rad = currentAnglesDeg[i] * Mathf.Deg2Rad;
                Vector2 pos = new Vector2(Mathf.Cos(rad) * r, Mathf.Sin(rad) * r);
                nodePositions[i] = pos;
                if (nodeTags != null && i < nodeTags.Length && nodeTags[i] != null)
                {
                    Vector2 originOff = (i == 3) ? pOut : pMid;
                    nodeTags[i].SetAnchoredPositionOutward(pos + originOff);
                }
            }

            if (orbitGraphic != null)
            {
                orbitGraphic.SetDisplayContext(1f - currentModeBlend, pulseTime, pMid, pOut);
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
