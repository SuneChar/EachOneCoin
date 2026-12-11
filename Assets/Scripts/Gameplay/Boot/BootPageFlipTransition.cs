using System;
using System.Collections;
using UnityEngine;

namespace EachOneCoin.Gameplay.Boot
{
    public sealed class BootPageFlipTransition : MonoBehaviour
    {
        [SerializeField] private BootPageFlipGraphic flipGraphic;
        [SerializeField] private BootTransitionGate gate;
        [SerializeField] private float defaultDuration = 0.62f;

        private Coroutine runningCoroutine;

        public bool IsPlaying => runningCoroutine != null;

        public void Configure(BootPageFlipGraphic graphic, BootTransitionGate transitionGate, float duration)
        {
            flipGraphic = graphic;
            gate = transitionGate;
            if (duration > 0.05f) defaultDuration = duration;
        }

        public void PlayFlip(
            BootPageFlipGraphic.FlipCorner originCorner,
            Color revealColor,
            Color revealDotColor,
            bool drawRevealDots,
            Action onSwapTargetPage,
            Action onCompleted = null,
            float durationOverride = -1f)
        {
            if (flipGraphic != null)
            {
                flipGraphic.SetRevealStyle(revealColor, revealDotColor, drawRevealDots);
            }
            PlayFlipInternal(originCorner, onSwapTargetPage, onCompleted, durationOverride);
        }

        public void PlayFlip(
            BootPageFlipGraphic.FlipCorner originCorner,
            bool openingSubpage,
            Action onMidpointSwap,
            Action onCompleted = null,
            float durationOverride = -1f)
        {
            PlayFlipInternal(originCorner, onMidpointSwap, onCompleted, durationOverride);
        }

        private void PlayFlipInternal(
            BootPageFlipGraphic.FlipCorner originCorner,
            Action onSwapTargetPage,
            Action onCompleted,
            float durationOverride)
        {
            if (runningCoroutine != null)
            {
                StopCoroutine(runningCoroutine);
                runningCoroutine = null;
                if (gate != null) gate.Release();
            }

            if (flipGraphic == null || !gameObject.activeInHierarchy)
            {
                onSwapTargetPage?.Invoke();
                onCompleted?.Invoke();
                return;
            }

            float duration = durationOverride > 0.05f ? durationOverride : defaultDuration;
            runningCoroutine = StartCoroutine(FlipRoutine(originCorner, duration, onSwapTargetPage, onCompleted));
        }

        public void HideImmediate()
        {
            if (runningCoroutine != null)
            {
                StopCoroutine(runningCoroutine);
                runningCoroutine = null;
                if (gate != null) gate.Release();
            }

            if (flipGraphic != null)
            {
                flipGraphic.SetFlipProgress(BootPageFlipGraphic.FlipCorner.TopLeft, 0f, false);
            }
        }

        private IEnumerator FlipRoutine(
            BootPageFlipGraphic.FlipCorner originCorner,
            float duration,
            Action onSwapTargetPage,
            Action onCompleted)
        {
            if (gate != null) gate.Acquire();
            bool swapped = false;
            float swapT = 0.80f;
            float elapsed = 0f;

            Color initialCol = flipGraphic.color;
            if (Mathf.Abs(initialCol.a - 1f) > 0.001f)
            {
                initialCol.a = 1f;
                flipGraphic.color = initialCol;
            }

            // 永远从点击的角落 0 -> 1 推进到对面角（点左上=左上->右下，点右下=右下->左上）
            while (elapsed < duration)
            {
                // 限制单帧最大步长，避免切页同步尖峰吞掉尾段淡出动画
                elapsed += Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.033f);
                float t = Mathf.Clamp01(elapsed / duration);
                // 柔和阻尼曲线：起手有物理掀起感，后半段舒展平滑
                float eased = 1f - Mathf.Pow(1f - t, 2.65f);

                // 当翻页覆盖达到 98% 时再切换底层面板，彻底隐藏切页帧并避免提前透底
                if (!swapped && eased >= 0.98f)
                {
                    swapped = true;
                    swapT = Mathf.Min(t, 0.92f);
                    onSwapTargetPage?.Invoke();
                }

                // 切页完成后的尾段按线性进度顺滑淡出覆盖层；切页前保持不透明避免重复触发脏标
                float fadeOut = swapped
                    ? Mathf.Clamp01((1f - t) / Mathf.Max(0.05f, 1f - swapT))
                    : 1f;
                Color c = flipGraphic.color;
                if (Mathf.Abs(c.a - fadeOut) > 0.001f)
                {
                    c.a = fadeOut;
                    flipGraphic.color = c;
                }
                flipGraphic.SetFlipProgress(originCorner, eased, true);

                yield return null;
            }

            if (!swapped)
            {
                onSwapTargetPage?.Invoke();
            }

            Color resetCol = flipGraphic.color;
            if (Mathf.Abs(resetCol.a - 1f) > 0.001f)
            {
                resetCol.a = 1f;
                flipGraphic.color = resetCol;
            }
            flipGraphic.SetFlipProgress(originCorner, 1f, false);

            runningCoroutine = null;
            if (gate != null) gate.Release();
            onCompleted?.Invoke();
        }
    }
}
