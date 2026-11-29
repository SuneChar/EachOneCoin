using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EachOneCoin.Tests
{
    public class KeyboardBindingsPanelTests
    {
        [Test]
        public void PanelPrefab_HasNineConfiguredRowsAndActions()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Common/KeyboardBindingsPanel.prefab");
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.activeSelf, Is.False);
            var type = Type.GetType("EachOneCoin.Gameplay.KeyboardBindingsPanel, Assembly-CSharp", true);
            var panel = prefab.GetComponent(type);
            Assert.That(panel, Is.Not.Null);
            var serialized = new SerializedObject(panel);
            foreach (var name in new[] { "bindingButtons", "bindingLabels" })
            {
                var array = serialized.FindProperty(name);
                Assert.That(array.arraySize, Is.EqualTo(9), name);
                for (int i = 0; i < array.arraySize; i++)
                    Assert.That(array.GetArrayElementAtIndex(i).objectReferenceValue, Is.Not.Null, name + "[" + i + "]");
            }
            foreach (var name in new[] { "message", "resetButton", "closeButton", "deviceButton", "title" })
                Assert.That(serialized.FindProperty(name).objectReferenceValue, Is.Not.Null, name);
        }

        [TestCase("Assets/Scenes/BootScene.unity", "BootMenu")]
        [TestCase("Assets/Scenes/ArenaScene.unity", "EachOneCoin.Gameplay.ArenaGameUI")]
        public void SettingsPage_ReferencesKeyboardEntryAndPanelPrefab(string path, string controllerName)
        {
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var type = Type.GetType(controllerName + ", Assembly-CSharp", true);
                var controllers = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren(type, true)).ToArray();
                Assert.That(controllers.Length, Is.EqualTo(1));
                var so = new SerializedObject(controllers[0]);
                Assert.That(so.FindProperty("keyboardBindingsButton").objectReferenceValue, Is.InstanceOf<Button>());
                var panel = so.FindProperty("keyboardBindingsPanel").objectReferenceValue as Component;
                Assert.That(panel, Is.Not.Null);
                Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(panel.gameObject), Is.EqualTo("Assets/Prefabs/UI/Common/KeyboardBindingsPanel.prefab"));
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
