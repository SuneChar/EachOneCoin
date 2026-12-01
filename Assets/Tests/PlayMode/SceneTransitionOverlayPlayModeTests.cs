using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EachOneCoin.Tests
{
    public sealed class SceneTransitionOverlayPlayModeTests
    {
        private Type overlayType;

        [SetUp]
        public void SetUp()
        {
            overlayType = Type.GetType("EachOneCoin.Gameplay.SceneTransitionOverlay, Assembly-CSharp", true);
            overlayType.GetMethod("Cancel").Invoke(null, null);
        }

        [TearDown]
        public void TearDown()
        {
            if (overlayType != null) overlayType.GetMethod("Cancel").Invoke(null, null);
        }

        [UnityTest]
        public IEnumerator NetworkPreparation_KeepsPaperFullyExpandedUntilRevealIsRequested()
        {
            overlayType.GetMethod("BeginNetwork").Invoke(null, new object[] { "ArenaScene", false });
            overlayType.GetMethod("NotifyArenaInitialized").Invoke(null, null);
            var overlay = UnityEngine.Object.FindObjectOfType(overlayType);
            var viewport = (RectTransform)overlayType.GetField("scrollViewport", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(overlay);
            float initialHeight = viewport.sizeDelta.y;
            Assert.That(initialHeight, Is.GreaterThan(1f));
            yield return (IEnumerator)overlayType.GetMethod("PrepareNetworkReveal").Invoke(null, null);
            for (int i = 0; i < 5; i++) yield return null;
            Assert.That(overlayType.GetProperty("BlocksGameplay").GetValue(null), Is.EqualTo(true));
            Assert.That(viewport.sizeDelta.y, Is.EqualTo(initialHeight).Within(0.1f));
        }

        [UnityTest]
        public IEnumerator NetworkReveal_WaitsForInitializationBeforeReleasingOverlay()
        {
            var blocks = overlayType.GetProperty("BlocksGameplay", BindingFlags.Public | BindingFlags.Static);
            overlayType.GetMethod("BeginNetwork").Invoke(null, new object[] { "ArenaScene", false });
            Assert.That(blocks.GetValue(null), Is.EqualTo(true));
            var overlay = UnityEngine.Object.FindObjectOfType(overlayType);
            var roller = (RectTransform)overlayType.GetField("scrollRoller", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(overlay);
            float rollerBottomAtCompletion = float.NegativeInfinity;
            bool completed = false;
            overlayType.GetMethod("RevealNetwork").Invoke(null, new object[] { new Action(() =>
            {
                rollerBottomAtCompletion = roller.anchoredPosition.y - roller.rect.height * roller.pivot.y;
                completed = true;
            }) });
            yield return null;
            Assert.That(completed, Is.False);
            Assert.That(blocks.GetValue(null), Is.EqualTo(true));
            overlayType.GetMethod("NotifyArenaInitialized").Invoke(null, null);
            float deadline = Time.realtimeSinceStartup + 5f;
            while (!completed && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(completed, Is.True, "Reveal did not complete in time.");
            Assert.That(rollerBottomAtCompletion, Is.GreaterThan(0f), "The roller must be fully off-screen before reveal completes.");
            Assert.That(blocks.GetValue(null), Is.EqualTo(false));
        }

        [Test]
        public void Scroll_ClipsPaperAndMovesRollerTogether()
        {
            overlayType.GetMethod("BeginNetwork").Invoke(null, new object[] { "ArenaScene", false });
            var overlay = UnityEngine.Object.FindObjectOfType(overlayType);
            const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
            var viewport = (RectTransform)overlayType.GetField("scrollViewport", hidden).GetValue(overlay);
            var paper = (RectTransform)overlayType.GetField("paper", hidden).GetValue(overlay);
            var roller = (RectTransform)overlayType.GetField("scrollRoller", hidden).GetValue(overlay);
            var set = overlayType.GetMethod("SetUnrolled", hidden);
            set.Invoke(overlay, new object[] { 1f });
            float fullHeight = viewport.sizeDelta.y;
            Assert.That(fullHeight, Is.GreaterThan(1f));
            Assert.That(paper.sizeDelta.y, Is.EqualTo(fullHeight).Within(0.1f));
            Assert.That(roller.anchoredPosition.y, Is.EqualTo(-fullHeight).Within(0.1f));
            set.Invoke(overlay, new object[] { 0.5f });
            Assert.That(viewport.sizeDelta.y, Is.EqualTo(fullHeight * 0.5f).Within(0.1f));
            Assert.That(roller.anchoredPosition.y, Is.EqualTo(-fullHeight * 0.5f).Within(0.1f));
            Assert.That(paper.sizeDelta.y, Is.EqualTo(fullHeight).Within(0.1f));
            set.Invoke(overlay, new object[] { 0f });
            Assert.That(viewport.sizeDelta.y, Is.Zero.Within(0.1f));
        }

        [Test]
        public void Load_RejectsUnknownSceneWithoutCreatingOverlay()
        {
            LogAssert.Expect(LogType.Error, "无法加载场景：__missing_transition_test_scene__");
            var result = overlayType.GetMethod("Load").Invoke(null, new object[] { "__missing_transition_test_scene__" });
            Assert.That(result, Is.EqualTo(false));
            Assert.That(overlayType.GetProperty("BlocksGameplay").GetValue(null), Is.EqualTo(false));
        }
    }
}
