using System;
using NUnit.Framework;
using UnityEngine;

namespace EachOneCoin.Tests
{
    public class TouchLayoutSettingsTests
    {
        private const string Key = "Touch.Layout.v1";
        private bool existed;
        private string previous;
        private Type settings, dataType;

        [SetUp]
        public void SetUp()
        {
            existed = PlayerPrefs.HasKey(Key);
            previous = PlayerPrefs.GetString(Key, "");
            settings = Type.GetType("EachOneCoin.Gameplay.TouchLayoutSettings, Assembly-CSharp", true);
            dataType = Type.GetType("EachOneCoin.Gameplay.TouchLayoutData, Assembly-CSharp", true);
            PlayerPrefs.DeleteKey(Key);
        }

        [TearDown]
        public void TearDown()
        {
            if (existed) PlayerPrefs.SetString(Key, previous);
            else PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        [Test]
        public void Layout_SaveAndLoadPreservesConfiguredPositionAndScale()
        {
            var data = Activator.CreateInstance(dataType);
            var controls = (Array)dataType.GetField("controls").GetValue(data);
            var entry = controls.GetValue(0);
            entry.GetType().GetField("configured").SetValue(entry, true);
            entry.GetType().GetField("normalizedPosition").SetValue(entry, new Vector2(0.2f, 0.3f));
            entry.GetType().GetField("scale").SetValue(entry, 1.2f);
            controls.SetValue(entry, 0);
            Assert.That(settings.GetMethod("Save").Invoke(null, new[] { data }), Is.EqualTo(true));
            var loaded = settings.GetMethod("Load").Invoke(null, null);
            var actual = ((Array)dataType.GetField("controls").GetValue(loaded)).GetValue(0);
            Assert.That(actual.GetType().GetField("configured").GetValue(actual), Is.EqualTo(true));
            Assert.That(actual.GetType().GetField("normalizedPosition").GetValue(actual), Is.EqualTo(new Vector2(0.2f, 0.3f)));
            Assert.That(actual.GetType().GetField("scale").GetValue(actual), Is.EqualTo(1.2f));
        }

        [Test]
        public void ClampToSafeArea_AccountsForControlDimensionsAndOversizedControls()
        {
            var clamp = settings.GetMethod("ClampToSafeArea");
            var safeArea = new Rect(100f, 50f, 1000f, 500f);
            var result = (Vector2)clamp.Invoke(null, new object[] { new Vector2(0f, 1f), safeArea, new Vector2(200f, 100f) });
            Assert.That(result.x, Is.EqualTo(0.1f).Within(0.0001f));
            Assert.That(result.y, Is.EqualTo(0.9f).Within(0.0001f));
            result = (Vector2)clamp.Invoke(null, new object[] { Vector2.zero, safeArea, new Vector2(2000f, 1000f) });
            Assert.That(result, Is.EqualTo(new Vector2(0.5f, 0.5f)));
        }

        [Test]
        public void InvalidOrCorruptData_DoesNotProduceConfiguredLayout()
        {
            PlayerPrefs.SetString(Key, "invalid json");
            var loaded = settings.GetMethod("Load").Invoke(null, null);
            var controls = (Array)dataType.GetField("controls").GetValue(loaded);
            foreach (var entry in controls) Assert.That(entry.GetType().GetField("configured").GetValue(entry), Is.EqualTo(false));
            var invalid = Activator.CreateInstance(dataType);
            controls = (Array)dataType.GetField("controls").GetValue(invalid);
            var first = controls.GetValue(0);
            first.GetType().GetField("configured").SetValue(first, true);
            first.GetType().GetField("normalizedPosition").SetValue(first, new Vector2(2f, 0.5f));
            first.GetType().GetField("scale").SetValue(first, 1f);
            controls.SetValue(first, 0);
            Assert.That(settings.GetMethod("Save").Invoke(null, new[] { invalid }), Is.EqualTo(false));
        }
    }
}
