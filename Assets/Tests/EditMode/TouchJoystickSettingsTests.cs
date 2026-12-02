using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EachOneCoin.Tests
{
    public class TouchJoystickSettingsTests
    {
        private const string PreferenceKey = "Touch.JoystickMode";

        [TestCase("Assets/Scenes/BootScene.unity", "BootMenu")]
        [TestCase("Assets/Scenes/ArenaScene.unity", "EachOneCoin.Gameplay.ArenaGameUI")]
        public void JoystickModeToggle_HasDynamicPersistentListenerToSceneController(string path, string controllerName)
        {
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var type = Type.GetType(controllerName + ", Assembly-CSharp", true);
                var controllers = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren(type, true)).ToArray();
                Assert.That(controllers.Length, Is.EqualTo(1));
                var controller = controllers[0];
                var toggle = new SerializedObject(controller).FindProperty("joystickModeToggle").objectReferenceValue as Toggle;
                Assert.That(toggle, Is.Not.Null);

                var calls = new SerializedObject(toggle).FindProperty("onValueChanged.m_PersistentCalls.m_Calls");
                int matches = 0;
                for (int i = 0; i < toggle.onValueChanged.GetPersistentEventCount(); i++)
                {
                    if (toggle.onValueChanged.GetPersistentTarget(i) != controller ||
                        toggle.onValueChanged.GetPersistentMethodName(i) != "OnJoystickModeChanged") continue;
                    matches++;
                    Assert.That(toggle.onValueChanged.GetPersistentListenerState(i), Is.Not.EqualTo(UnityEventCallState.Off));
                    Assert.That(calls.GetArrayElementAtIndex(i).FindPropertyRelative("m_Mode").intValue, Is.EqualTo(0), "Listener must receive the toggle's dynamic bool value.");
                }
                Assert.That(matches, Is.EqualTo(1));
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void TouchSettings_DefaultsToFloatingAndHonorsBothSavedModes()
        {
            bool existed = PlayerPrefs.HasKey(PreferenceKey);
            int previous = PlayerPrefs.GetInt(PreferenceKey, 0);
            try
            {
                var settings = Type.GetType("EachOneCoin.Gameplay.TouchSettings, Assembly-CSharp", true);
                var modeType = Type.GetType("EachOneCoin.Gameplay.TouchJoystickMode, Assembly-CSharp", true);
                var property = settings.GetProperty("JoystickMode");
                var floating = Enum.Parse(modeType, "Floating");
                PlayerPrefs.DeleteKey(PreferenceKey);
                Assert.That(property.GetValue(null), Is.EqualTo(floating));
                PlayerPrefs.SetInt(PreferenceKey, 99);
                Assert.That(property.GetValue(null), Is.EqualTo(floating));
                foreach (string name in new[] { "Floating", "Fixed" })
                {
                    var value = Enum.Parse(modeType, name);
                    property.SetValue(null, value);
                    Assert.That(property.GetValue(null), Is.EqualTo(value));
                    Assert.That(PlayerPrefs.GetInt(PreferenceKey), Is.EqualTo(Convert.ToInt32(value)));
                }
            }
            finally
            {
                if (existed) PlayerPrefs.SetInt(PreferenceKey, previous);
                else PlayerPrefs.DeleteKey(PreferenceKey);
                PlayerPrefs.Save();
            }
        }
    }
}
