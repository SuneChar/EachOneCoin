using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Tests
{
    public class DisplaySettingsTests
    {
        private static Type Settings => Type.GetType("EachOneCoin.Gameplay.DisplaySettings, Assembly-CSharp", true);

        [TestCase(true, new[] { 30, 60 })]
        [TestCase(false, new[] { 30, 60, 90, 120, 144, 180 })]
        public void FrameRates_ReturnPlatformOptions(bool mobile, int[] expected)
        {
            var actual = (int[])Settings.GetMethod("FrameRates").Invoke(null, new object[] { mobile });
            Assert.That(actual, Is.EqualTo(expected));
        }

        [TestCase(true, 180, 60)]
        [TestCase(true, 30, 30)]
        [TestCase(false, 180, 180)]
        [TestCase(false, -1, 60)]
        public void ValidFrameRate_InvalidValuesFallBackTo60(bool mobile, int value, int expected)
        {
            Assert.That(Settings.GetMethod("ValidFrameRate").Invoke(null, new object[] { value, mobile }), Is.EqualTo(expected));
        }

        [Test]
        public void SetFrameRate_PersistsValidatedValueAndAppliesIt()
        {
            const string key = "Display.FrameRate";
            bool existed = PlayerPrefs.HasKey(key);
            int previous = PlayerPrefs.GetInt(key, 60);
            int previousTarget = Application.targetFrameRate;
            int previousVsync = QualitySettings.vSyncCount;
            try
            {
                Settings.GetMethod("SetFrameRate").Invoke(null, new object[] { 120 });
                Assert.That(PlayerPrefs.GetInt(key), Is.EqualTo(120));
                Assert.That(Application.targetFrameRate, Is.EqualTo(120));
                Assert.That(QualitySettings.vSyncCount, Is.Zero);
                Settings.GetMethod("SetFrameRate").Invoke(null, new object[] { 999 });
                Assert.That(PlayerPrefs.GetInt(key), Is.EqualTo(60));
            }
            finally
            {
                if (existed) PlayerPrefs.SetInt(key, previous);
                else PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                Application.targetFrameRate = previousTarget;
                QualitySettings.vSyncCount = previousVsync;
            }
        }

        [TestCase("Assets/Prefabs/UI/Boot/SettingsPanel.prefab")]
        [TestCase("Assets/Prefabs/UI/Arena/SettingsPanel.prefab")]
        public void FrameRateDropdown_SelectingOptionPersistsAndApplies(string path)
        {
            const string key = "Display.FrameRate";
            bool existed = PlayerPrefs.HasKey(key);
            int previous = PlayerPrefs.GetInt(key, 60);
            int previousTarget = Application.targetFrameRate;
            int previousVsync = QualitySettings.vSyncCount;
            var root = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var type = Type.GetType("EachOneCoin.Gameplay.DisplaySettingsView, Assembly-CSharp", true);
            var view = root.GetComponent(type);
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            try
            {
                Settings.GetMethod("SetFrameRate").Invoke(null, new object[] { 60 });
                type.GetMethod("OnEnable", flags).Invoke(view, null);
                var dropdown = new SerializedObject(view).FindProperty("frameRateDropdown").objectReferenceValue;
                var value = dropdown.GetType().GetProperty("value");
                Assert.That(value.GetValue(dropdown), Is.EqualTo(1));
                value.SetValue(dropdown, 3);
                Assert.That(PlayerPrefs.GetInt(key), Is.EqualTo(120));
                Assert.That(Application.targetFrameRate, Is.EqualTo(120));
            }
            finally
            {
                type.GetMethod("OnDisable", flags).Invoke(view, null);
                UnityEngine.Object.DestroyImmediate(root);
                if (existed) PlayerPrefs.SetInt(key, previous);
                else PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                Application.targetFrameRate = previousTarget;
                QualitySettings.vSyncCount = previousVsync;
            }
        }

        [TestCase("Assets/Prefabs/UI/Boot/SettingsPanel.prefab")]
        [TestCase("Assets/Prefabs/UI/Arena/SettingsPanel.prefab")]
        public void SettingsPrefab_HasAllDisplayControlsBound(string path)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var type = Type.GetType("EachOneCoin.Gameplay.DisplaySettingsView, Assembly-CSharp", true);
            var view = root.GetComponent(type);
            Assert.That(view, Is.Not.Null);
            var serialized = new SerializedObject(view);
            foreach (var name in new[] { "frameRateDropdown", "resolutionDropdown", "fullScreenToggle" })
                Assert.That(serialized.FindProperty(name).objectReferenceValue, Is.Not.Null, name);
            foreach (var name in new[] { "frameRateDropdown", "resolutionDropdown" })
            {
                var dropdown = serialized.FindProperty(name).objectReferenceValue;
                Assert.That(dropdown.GetType().FullName, Is.EqualTo("TMPro.TMP_Dropdown"));
                var dropdownData = new SerializedObject(dropdown);
                Assert.That(dropdownData.FindProperty("m_Template").objectReferenceValue, Is.Not.Null, name);
                Assert.That(dropdownData.FindProperty("m_CaptionText").objectReferenceValue, Is.Not.Null, name);
                Assert.That(dropdownData.FindProperty("m_ItemText").objectReferenceValue, Is.Not.Null, name);
            }
            Assert.That(serialized.FindProperty("fullScreenToggle").objectReferenceValue, Is.InstanceOf<Toggle>());
        }
    }
}
