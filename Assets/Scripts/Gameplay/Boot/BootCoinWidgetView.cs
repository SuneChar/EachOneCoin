using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Boot
{
    public sealed class BootCoinWidgetView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Button coinButton;
        [SerializeField] private RectTransform coinTiltRoot;
        [SerializeField] private RectTransform coinSpinShell;
        [SerializeField] private RectTransform crownWrap;
        [SerializeField] private CanvasGroup crownCanvasGroup;
        [SerializeField] private BootCoinSheenGraphic coinSheenGraphic;

        private Coroutine spinCoroutine;
        private bool hovered;
        private bool crownVisible;
        private float crownAlpha;
        private float sheenTimer;
        private float crownFloatTime;
        private float baseCrownY;
        private Vector2 baseTiltPos;
        private bool baseCaptured;
        private Vector2 pointerParallax;

        public event Action CoinClicked;

        public Vector3 ScreenCenterPosition
        {
            get
            {
                var rt = coinSpinShell != null ? coinSpinShell : (transform as RectTransform);
                return rt != null ? rt.position : transform.position;
            }
        }

        private void Awake()
        {
            if (coinButton == null) coinButton = GetComponent<Button>();
            if (coinTiltRoot == null) coinTiltRoot = transform as RectTransform;
            if (coinButton != null) coinButton.onClick.AddListener(HandleClick);
            if (crownWrap != null) baseCrownY = crownWrap.anchoredPosition.y;
            if (crownCanvasGroup != null) crownCanvasGroup.alpha = 0f;
            CaptureBase();
        }

        private void OnDestroy()
        {
            if (coinButton != null) coinButton.onClick.RemoveListener(HandleClick);
        }

        private void OnDisable()
        {
            ResetVisualState();
        }

        public void ResetVisualState()
        {
            if (spinCoroutine != null)
            {
                StopCoroutine(spinCoroutine);
                spinCoroutine = null;
            }
            hovered = false;
            crownVisible = false;
            crownAlpha = 0f;
            if (coinSpinShell != null)
            {
                coinSpinShell.localRotation = Quaternion.identity;
                coinSpinShell.anchoredPosition = Vector2.zero;
                coinSpinShell.localScale = Vector3.one;
            }
            if (coinTiltRoot != null)
            {
                CaptureBase();
                coinTiltRoot.anchoredPosition = baseTiltPos;
                coinTiltRoot.localRotation = Quaternion.identity;
            }
            if (crownCanvasGroup != null)
            {
                crownCanvasGroup.alpha = 0f;
            }
        }

        private void CaptureBase()
        {
            if (baseCaptured || coinTiltRoot == null) return;
            baseTiltPos = coinTiltRoot.anchoredPosition;
            baseCaptured = true;
        }

        public void SetPointerParallax(Vector2 normalizedPointer)
        {
            pointerParallax = normalizedPointer;
            CaptureBase();
            if (coinTiltRoot != null)
            {
                coinTiltRoot.anchoredPosition = baseTiltPos + new Vector2(pointerParallax.x * 8f, -pointerParallax.y * 8f);
                coinTiltRoot.localRotation = Quaternion.Euler(-pointerParallax.y * 9f, pointerParallax.x * 9f, 0f);
            }
        }

        private void Update()
        {
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);

            if (coinSpinShell != null && spinCoroutine == null)
            {
                float targetScale = hovered ? 1.055f : 1f;
                float s = Mathf.Lerp(coinSpinShell.localScale.x, targetScale, 1f - Mathf.Exp(-12f * dt));
                coinSpinShell.localScale = new Vector3(s, s, 1f);
            }

            if (crownCanvasGroup != null && crownWrap != null)
            {
                float targetAlpha = crownVisible ? 1f : 0f;
                crownAlpha = Mathf.Lerp(crownAlpha, targetAlpha, 1f - Mathf.Exp(-11f * dt));
                crownCanvasGroup.alpha = crownAlpha;

                crownFloatTime += dt * 2.6f;
                float yOff = crownVisible ? Mathf.Sin(crownFloatTime) * 4.5f : -8f;
                float crownScale = Mathf.Lerp(0.84f, 1f, crownAlpha);
                crownWrap.anchoredPosition = new Vector2(crownWrap.anchoredPosition.x, baseCrownY + yOff);
                crownWrap.localScale = new Vector3(crownScale, crownScale, 1f);
            }

            // 两重光照实时驱动：第一重鼠标视差柔光 + 第二重每 4 秒斜掠高光扫面
            if (coinSheenGraphic != null)
            {
                sheenTimer = (sheenTimer + dt) % 4f;
                float autoSweep = (sheenTimer >= 2.64f && sheenTimer <= 3.76f)
                    ? (sheenTimer - 2.64f) / 1.12f
                    : -1f;
                coinSheenGraphic.SetLightingState(pointerParallax, autoSweep);
            }
        }

        public void SetCrownVisible(bool visible) => crownVisible = visible;
        public void PlaySingleSpin() => StartSpin(360f, 0.68f, 14f, 1.09f);
        public void PlayStartFastSpin() => StartSpin(720f, 0.86f, 11f, 1.13f);

        public void OnPointerEnter(PointerEventData eventData) => hovered = true;
        public void OnPointerExit(PointerEventData eventData) => hovered = false;

        private void HandleClick()
        {
            PlaySingleSpin();
            CoinClicked?.Invoke();
        }

        private void StartSpin(float totalDegrees, float duration, float jumpHeight, float peakScale)
        {
            if (coinSpinShell == null || !gameObject.activeInHierarchy) return;
            if (spinCoroutine != null) StopCoroutine(spinCoroutine);
            spinCoroutine = StartCoroutine(SpinRoutine(totalDegrees, duration, jumpHeight, peakScale));
        }

        private IEnumerator SpinRoutine(float totalDegrees, float duration, float jumpHeight, float peakScale)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                float angle = totalDegrees * eased;
                float jump = Mathf.Sin(t * Mathf.PI) * jumpHeight;
                float sc = 1f + Mathf.Sin(t * Mathf.PI) * (peakScale - 1f);

                coinSpinShell.localRotation = Quaternion.Euler(0f, angle, 0f);
                coinSpinShell.anchoredPosition = new Vector2(0f, jump);
                coinSpinShell.localScale = new Vector3(sc, sc, 1f);
                yield return null;
            }

            coinSpinShell.localRotation = Quaternion.identity;
            coinSpinShell.anchoredPosition = Vector2.zero;
            coinSpinShell.localScale = Vector3.one;
            spinCoroutine = null;
        }
    }
}
