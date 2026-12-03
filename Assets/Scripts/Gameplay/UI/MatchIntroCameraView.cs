using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay
{
    // Presentation only: the match coordinator and network clock remain authoritative.
    [DefaultExecutionOrder(500)]
    public sealed class MatchIntroCameraView : MonoBehaviour
    {
        [SerializeField] private Image fadeImage;
        private MatchCoordinator match;
        private Transform cameraTransform;
        private Vector3 cameraLocalPosition;
        private Quaternion cameraLocalRotation;
        private bool cameraCaptured;
        private float cameraDistanceMultiplier;
        private bool hidden;
        private bool finished;
        private readonly List<Renderer> renderers = new List<Renderer>();
        private readonly List<bool> rendererStates = new List<bool>();
        private readonly List<Canvas> canvases = new List<Canvas>();
        private readonly List<bool> canvasStates = new List<bool>();

        private void Awake()
        {
            match = FindObjectOfType<MatchCoordinator>();
            SetFade(0f);
        }

        // Called while the loading scroll still covers the arena, before either reveal path.
        public bool PrepareForReveal()
        {
            if (finished || match == null || match.Model == null || match.IsReplay || match.IsTutorial ||
                match.MapDefinition == null || !match.MapDefinition.EnableIntroShots ||
                match.Characters == null || match.Characters.Length == 0 ||
                (!match.IsNetworkMovementTest && !match.SinglePlayerCountdownActive)) return false;
            if (!CaptureCamera()) return false;
            HideCharacters();
            var shot = match.MapDefinition.IntroShot3;
            cameraTransform.SetPositionAndRotation(shot.position, Quaternion.Euler(shot.rotation));
            SetFade(match.IsNetworkMovementTest ? 1f : 0f);
            return true;
        }

        private void LateUpdate()
        {
            if (finished || match == null || match.Model == null || match.IsReplay || match.IsTutorial ||
                match.MapDefinition == null || !match.MapDefinition.EnableIntroShots) return;
            if (match.Characters == null || match.Characters.Length == 0) return;

            double remaining;
            if (match.IsNetworkMovementTest)
            {
                var network = match.NetworkController;
                if (network == null) return;
                if (!network.HasScheduledStart)
                {
                    PrepareForReveal();
                    return;
                }
                remaining = network.ScheduledStartTime - Mirror.NetworkTime.time;
            }
            else
            {
                if (!match.SinglePlayerCountdownActive) { Finish(); return; }
                remaining = match.SinglePlayerCountdownRemaining;
            }

            if (remaining <= MatchCoordinator.CountdownNumberSeconds)
            {
                RestoreCharacters();
                if (cameraCaptured && cameraTransform != null)
                {
                    float progress = Mathf.Clamp01(1f - (float)(remaining / MatchCoordinator.CountdownNumberSeconds));
                    float eased = Mathf.SmoothStep(0f, 1f, progress);
                    cameraTransform.localPosition = Vector3.Lerp(cameraLocalPosition * cameraDistanceMultiplier, cameraLocalPosition, eased);
                    cameraTransform.localRotation = cameraLocalRotation;
                }
                SetFade(Mathf.Clamp01((float)((remaining - (MatchCoordinator.CountdownNumberSeconds - 0.2d)) / 0.2d)));
                if (remaining <= 0d) Finish();
                return;
            }

            HideCharacters();
            if (SceneTransitionOverlay.BlocksGameplay) return;
            if (!CaptureCamera()) return;
            bool first = remaining > 2d * MatchCoordinator.CountdownNumberSeconds;
            float elapsed = Mathf.Clamp((float)((first ? MatchCoordinator.StartCountdownSeconds : 2d * MatchCoordinator.CountdownNumberSeconds) - remaining), 0f, MatchCoordinator.CountdownNumberSeconds);
            var shot = first ? match.MapDefinition.IntroShot3 : match.MapDefinition.IntroShot2;
            cameraTransform.position = shot.position + shot.travel * (elapsed / MatchCoordinator.CountdownNumberSeconds);
            cameraTransform.rotation = Quaternion.Euler(shot.rotation);
            float fadeIn = !first || match.IsNetworkMovementTest ? 1f - Mathf.Clamp01(elapsed / 0.2f) : 0f;
            float fadeOut = Mathf.Clamp01((elapsed - (MatchCoordinator.CountdownNumberSeconds - 0.5f)) / 0.5f);
            SetFade(Mathf.Max(fadeIn, fadeOut));
        }

        private bool CaptureCamera()
        {
            if (cameraCaptured) return cameraTransform != null;
            int slot = match.CurrentViewSlot;
            if (slot < 0 || slot >= match.Characters.Length || match.Characters[slot] == null) return false;
            foreach (var camera in match.Characters[slot].GetComponentsInChildren<Camera>(true))
            {
                if (!camera.gameObject.activeInHierarchy || !camera.enabled) continue;
                cameraTransform = camera.transform;
                cameraLocalPosition = cameraTransform.localPosition;
                cameraLocalRotation = cameraTransform.localRotation;
                cameraDistanceMultiplier = SceneTransitionOverlay.CameraDistanceMultiplier;
                cameraCaptured = true;
                return true;
            }
            return false;
        }

        private void HideCharacters()
        {
            if (hidden) return;
            hidden = true;
            foreach (var character in match.Characters)
            {
                if (character == null) continue;
                foreach (var renderer in character.GetComponentsInChildren<Renderer>(true)) HideRenderer(renderer);
                var shadow = character.GetComponent<GroundShadow>();
                if (shadow != null && shadow.ShadowTransform != null)
                    foreach (var renderer in shadow.ShadowTransform.GetComponentsInChildren<Renderer>(true)) HideRenderer(renderer);
                foreach (var canvas in character.GetComponentsInChildren<Canvas>(true))
                {
                    canvases.Add(canvas);
                    canvasStates.Add(canvas.enabled);
                    canvas.enabled = false;
                }
            }
        }

        private void HideRenderer(Renderer renderer)
        {
            renderers.Add(renderer);
            rendererStates.Add(renderer.forceRenderingOff);
            renderer.forceRenderingOff = true;
        }

        private void RestoreCameraAndCharacters()
        {
            if (cameraCaptured && cameraTransform != null)
            {
                cameraTransform.localPosition = cameraLocalPosition;
                cameraTransform.localRotation = cameraLocalRotation;
            }
            cameraCaptured = false;
            cameraTransform = null;
            RestoreCharacters();
        }

        private void RestoreCharacters()
        {
            if (!hidden) return;
            for (int i = 0; i < renderers.Count; i++) if (renderers[i] != null) renderers[i].forceRenderingOff = rendererStates[i];
            for (int i = 0; i < canvases.Count; i++) if (canvases[i] != null) canvases[i].enabled = canvasStates[i];
            renderers.Clear(); rendererStates.Clear(); canvases.Clear(); canvasStates.Clear();
            hidden = false;
        }

        private void SetFade(float alpha)
        {
            if (fadeImage == null) return;
            var color = fadeImage.color;
            color.a = alpha;
            fadeImage.color = color;
        }

        private void Finish()
        {
            RestoreCameraAndCharacters();
            SetFade(0f);
            finished = true;
        }

        private void OnDisable() => Finish();
    }
}
