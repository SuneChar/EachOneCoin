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
    public class TouchLayoutEditorPanelTests
    {
        private const string PanelPath = "Assets/Prefabs/UI/Common/TouchLayoutEditorPanel.prefab";

        [Test]
        public void PanelPrefab_HasFiveConfiguredHandlesSelectorsAndActions()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PanelPath);
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.activeSelf, Is.False);
            var type = Type.GetType("EachOneCoin.Gameplay.TouchLayoutEditorPanel, Assembly-CSharp", true);
            var panel = prefab.GetComponent(type);
            Assert.That(panel, Is.Not.Null);
            var so = new SerializedObject(panel);
            foreach (string name in new[] { "handles", "selectors" })
            {
                var array = so.FindProperty(name);
                Assert.That(array.arraySize, Is.EqualTo(5), name);
                for (int i = 0; i < array.arraySize; i++)
                {
                    var obj = array.GetArrayElementAtIndex(i).objectReferenceValue;
                    Assert.That(obj, Is.Not.Null, name + "[" + i + "]");
                    if (name == "handles") Assert.That(new SerializedObject(obj).FindProperty("control").enumValueIndex, Is.EqualTo(i));
                }
            }
            foreach (string name in new[] { "sizeSlider", "selectedLabel", "statusLabel", "resetButton", "saveButton", "cancelButton", "joystickModeToggle", "joystickModeLabel" })
                Assert.That(so.FindProperty(name).objectReferenceValue, Is.Not.Null, name);
        }

        [Test]
        public void PanelPrefab_HasNonInteractiveHudPreviewAndFadeGroups()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PanelPath);
            var preview = prefab.transform.Find("HUDPreview");
            Assert.That(preview, Is.Not.Null);
            Assert.That(preview.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
            foreach (string name in new[] { "ArenaMinimap", "ParticipantHudStrip", "LocalCoinCounter", "MatchClockAndMine", "HealthHearts" })
                Assert.That(preview.Find(name), Is.Not.Null, name);
            for (int i = 0; i < 5; i++)
                Assert.That(prefab.transform.Find("Handle" + i).GetComponent<CanvasGroup>(), Is.Not.Null);
        }

        [TestCase("Assets/Scenes/BootScene.unity", "BootMenu")]
        [TestCase("Assets/Scenes/ArenaScene.unity", "EachOneCoin.Gameplay.ArenaGameUI")]
        public void SettingsPage_ReferencesTouchLayoutEntryAndPrefab(string path, string controllerName)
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
                Assert.That(so.FindProperty("touchLayoutButton").objectReferenceValue, Is.InstanceOf<Button>());
                var panel = so.FindProperty("touchLayoutPanel").objectReferenceValue as Component;
                Assert.That(panel, Is.Not.Null);
                Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(panel.gameObject), Is.EqualTo(PanelPath));
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
