using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EachOneCoin.Tests
{
    public class AudioDefinitionTests
    {
        [Test]
        public void AudioAssets_HaveUniqueKeysAndExpectedVolumes()
        {
            var type = Type.GetType("AudioDefinition, Assembly-CSharp", true);
            var keys = new HashSet<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioDefinition", new[] { "Assets/Data/Audio" }))
            {
                var asset = AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(guid), type);
                var data = new SerializedObject(asset);
                var key = data.FindProperty("key").stringValue;
                Assert.That(key, Is.Not.Empty);
                Assert.That(keys.Add(key), Is.True, key);
                var clip = data.FindProperty("clip").objectReferenceValue;
                var volume = data.FindProperty("volume").floatValue;
                if (key == "BgmPlaceholder") Assert.That(clip, Is.Null);
                else Assert.That(clip, Is.Not.Null, key);
                Assert.That(volume, Is.EqualTo(key.StartsWith("Footstep") ? 0.45f : key == "ObstacleHit" ? 0.8f : 1f).Within(0.001f), key);
            }
            Assert.That(keys.Count, Is.EqualTo(10));
        }

        [Test]
        public void CharacterCamera_ListenerIsAtCharacterOrigin()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/ArenaCharacter.prefab");
            var camera = prefab.GetComponentInChildren<Camera>(true);
            Assert.That(camera.GetComponent<AudioListener>(), Is.Null);
            var listener = camera.GetComponentInChildren<AudioListener>(true);
            Assert.That(listener, Is.Not.Null);
            Assert.That(Vector3.Distance(listener.transform.position, prefab.transform.position), Is.LessThan(0.001f));
            Assert.That(listener.transform.parent, Is.EqualTo(camera.transform));
        }

        [TestCase("Assets/Scenes/BootScene.unity", false)]
        [TestCase("Assets/Scenes/ArenaScene.unity", true)]
        public void Scene_HasAudioDefinitionsAndSeparateBgmSource(string path, bool hasObstacle)
        {
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var type = Type.GetType("GameAudio, Assembly-CSharp", true);
                Component audio = null;
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var item in root.GetComponentsInChildren(type, true)) audio = item;
                Assert.That(audio, Is.Not.Null);
                var data = new SerializedObject(audio);
                foreach (var field in new[] { "confirm", "coin", "win", "lose", "countdown" })
                    Assert.That(data.FindProperty(field).objectReferenceValue, Is.Not.Null, field);
                Assert.That(data.FindProperty("obstacleHit").objectReferenceValue != null, Is.EqualTo(hasObstacle));
                var steps = data.FindProperty("footsteps");
                Assert.That(steps.arraySize, Is.EqualTo(3));
                for (int i = 0; i < 3; i++) Assert.That(steps.GetArrayElementAtIndex(i).objectReferenceValue.name, Is.EqualTo("Footstep" + (i + 1)));
                var bgmSource = data.FindProperty("musicSource").objectReferenceValue as AudioSource;
                Assert.That(bgmSource, Is.Not.Null);
                Assert.That(bgmSource, Is.Not.EqualTo(data.FindProperty("source").objectReferenceValue));
                Assert.That(bgmSource.playOnAwake, Is.False);
                Assert.That(data.FindProperty("music").GetArrayElementAtIndex(0).objectReferenceValue.name, Is.EqualTo("BgmPlaceholder"));
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
