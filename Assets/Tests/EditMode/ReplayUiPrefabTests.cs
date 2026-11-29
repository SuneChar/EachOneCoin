using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Tests
{
    public class ReplayUiPrefabTests
    {
        [Test]
        public void StartPanel_HasReplayEntryButton()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Boot/StartPanel.prefab");
            Assert.That(prefab, Is.Not.Null);
            var entry = prefab.transform.Find("ReplayButton");
            Assert.That(entry, Is.Not.Null);
            Assert.That(entry.GetComponent<Button>(), Is.Not.Null);
        }

        [Test]
        public void ReplayPanel_HasAllConfiguredButtons()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Boot/ReplayPanel.prefab");
            Assert.That(prefab, Is.Not.Null);
            for (int i = 0; i < 6; i++)
            {
                Assert.That(prefab.transform.Find("ReplayRow" + i)?.GetComponent<Button>(), Is.Not.Null);
                Assert.That(prefab.transform.Find("ReplayRow" + i + "/Favorite")?.GetComponent<Button>(), Is.Not.Null);
                Assert.That(prefab.transform.Find("ReplayRow" + i + "/Delete")?.GetComponent<Button>(), Is.Not.Null);
            }
            Assert.That(prefab.transform.Find("DeleteConfirmation/Confirm")?.GetComponent<Button>(), Is.Not.Null);
            Assert.That(prefab.transform.Find("DeleteConfirmation/Cancel")?.GetComponent<Button>(), Is.Not.Null);
            foreach (var name in new[] { "Previous", "Next", "Back" }) Assert.That(prefab.transform.Find(name)?.GetComponent<Button>(), Is.Not.Null);
        }

        [Test]
        public void ReplayViewSelection_CyclesParticipatingSlotsInBothDirections()
        {
            var type = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayPlayer, Assembly-CSharp", true);
            var method = type.GetMethod("NextViewSlot", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            var participants = new[] { true, false, true, false };
            Assert.That(method.Invoke(null, new object[] { participants, -1, 1 }), Is.EqualTo(0));
            Assert.That(method.Invoke(null, new object[] { participants, 0, 1 }), Is.EqualTo(2));
            Assert.That(method.Invoke(null, new object[] { participants, 0, -1 }), Is.EqualTo(2));
            Assert.That(method.Invoke(null, new object[] { new bool[4], -1, 1 }), Is.EqualTo(-1));
        }

        [Test]
        public void ReplayTimeline_LocatesLastFrameAndNextEventAtEqualTimes()
        {
            var player = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayPlayer, Assembly-CSharp", true);
            var frameType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayFrame, Assembly-CSharp", true);
            var eventType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayEvent, Assembly-CSharp", true);
            var frames = Array.CreateInstance(frameType, 3);
            var events = Array.CreateInstance(eventType, 3);
            for (int i = 0; i < 3; i++)
            {
                var f = Activator.CreateInstance(frameType);
                frameType.GetField("time").SetValue(f, (float)i);
                frames.SetValue(f, i);
                var e = Activator.CreateInstance(eventType);
                eventType.GetField("time").SetValue(e, i == 0 ? 0f : 1f);
                events.SetValue(e, i);
            }
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
            var frameAt = player.GetMethod("FrameAt", flags);
            var eventAfter = player.GetMethod("EventAfter", flags);
            Assert.That(frameAt.Invoke(null, new object[] { frames, 0.5f }), Is.EqualTo(0));
            Assert.That(frameAt.Invoke(null, new object[] { frames, 2f }), Is.EqualTo(2));
            Assert.That(eventAfter.Invoke(null, new object[] { events, 1f }), Is.EqualTo(3));
            Assert.That(eventAfter.Invoke(null, new object[] { events, -1f }), Is.EqualTo(0));
        }

        [Test]
        public void ReplayControls_ViewReferencesAreAssigned()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Arena/ReplayControls.prefab");
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.activeSelf, Is.False);
            var type = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayControlsView, Assembly-CSharp", true);
            var view = prefab.GetComponent(type);
            Assert.That(view, Is.Not.Null);
            var serialized = new SerializedObject(view);
            foreach (var field in new[] { "statusText", "pauseLabel", "pauseButton", "backButton", "previousViewButton", "nextViewButton", "freeViewButton", "viewText", "panControls", "progressSlider", "seekSlider", "timeText", "speedText", "speedButton" })
                Assert.That(serialized.FindProperty(field).objectReferenceValue, Is.Not.Null, field);
            var panButtons = serialized.FindProperty("panButtons");
            Assert.That(panButtons.arraySize, Is.EqualTo(4));
            for (int i = 0; i < panButtons.arraySize; i++) Assert.That(panButtons.GetArrayElementAtIndex(i).objectReferenceValue, Is.Not.Null);
        }
    }
}
