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
        public void AudioAssets_HaveUniqueKeysAndValidVolumes()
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
                if (key == "ChargeLoop") Assert.That(clip, Is.Null, key);
                else Assert.That(clip, Is.Not.Null, key);
                Assert.That(volume, Is.InRange(0f, 1f), key);
            }
            Assert.That(keys.Count, Is.EqualTo(34));
        }

        [Test]
        public void MusicVolume_MigratesAndRemainsIndependentFromSoundVolume()
        {
            const string soundKey = "GameAudio.Volume", musicKey = "GameAudio.MusicVolume";
            bool hadSound = PlayerPrefs.HasKey(soundKey), hadMusic = PlayerPrefs.HasKey(musicKey);
            float oldSound = PlayerPrefs.GetFloat(soundKey), oldMusic = PlayerPrefs.GetFloat(musicKey);
            var go = new GameObject("Music Volume Test");
            go.SetActive(false);
            var clip = AudioClip.Create("Music Volume Clip", 128, 1, 44100, false);
            try
            {
                PlayerPrefs.SetFloat(soundKey, 0.35f);
                PlayerPrefs.DeleteKey(musicKey);
                var type = Type.GetType("GameAudio, Assembly-CSharp", true);
                var audio = go.AddComponent(type);
                var source = go.AddComponent<AudioSource>();
                source.clip = clip;
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                type.GetField("musicSource", flags).SetValue(audio, source);
                type.GetField("currentMusicVolume", flags).SetValue(audio, 0.5f);
                type.GetMethod("Awake", flags).Invoke(audio, null);
                Assert.That((float)type.GetProperty("MusicVolume").GetValue(audio), Is.EqualTo(0.35f).Within(0.001f));
                type.GetMethod("SetMusicVolume").Invoke(audio, new object[] { 0.8f });
                Assert.That(source.volume, Is.EqualTo(0.4f).Within(0.001f));
                type.GetMethod("SetVolume").Invoke(audio, new object[] { 0.1f });
                Assert.That(source.volume, Is.EqualTo(0.4f).Within(0.001f));
                Assert.That(PlayerPrefs.GetFloat(musicKey), Is.EqualTo(0.8f).Within(0.001f));
            }
            finally
            {
                if (hadSound) PlayerPrefs.SetFloat(soundKey, oldSound); else PlayerPrefs.DeleteKey(soundKey);
                if (hadMusic) PlayerPrefs.SetFloat(musicKey, oldMusic); else PlayerPrefs.DeleteKey(musicKey);
                PlayerPrefs.Save();
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void ChargeAudio_FullCueIsLatchedUntilStopped()
        {
            var go = new GameObject("Charge Audio Test");
            go.SetActive(false);
            try
            {
                var type = Type.GetType("GameAudio, Assembly-CSharp", true);
                var audio = go.AddComponent(type);
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var active = type.GetField("chargeActive", flags);
                var full = type.GetField("chargeFullPlayed", flags);
                var begin = type.GetMethod("BeginCharge");
                var update = type.GetMethod("UpdateCharge");
                var stop = type.GetMethod("StopCharge");
                begin.Invoke(audio, null);
                update.Invoke(audio, new object[] { 0.5f });
                Assert.That(active.GetValue(audio), Is.EqualTo(true));
                Assert.That(full.GetValue(audio), Is.EqualTo(false));
                update.Invoke(audio, new object[] { 1f });
                Assert.That(full.GetValue(audio), Is.EqualTo(true));
                begin.Invoke(audio, null);
                Assert.That(full.GetValue(audio), Is.EqualTo(true));
                stop.Invoke(audio, null);
                Assert.That(active.GetValue(audio), Is.EqualTo(false));
                Assert.That(full.GetValue(audio), Is.EqualTo(false));
                begin.Invoke(audio, null);
                Assert.That(full.GetValue(audio), Is.EqualTo(false));
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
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

        [Test]
        public void BootScene_HasBootUiAudioDefinitionsAssigned()
        {
            var keysType = Type.GetType("BootAudioKeys, Assembly-CSharp", true);
            var expectedKeys = (string[])keysType.GetField("All").GetValue(null);
            var scene = SceneManager.GetSceneByPath("Assets/Scenes/BootScene.unity");
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene("Assets/Scenes/BootScene.unity", OpenSceneMode.Additive);
            try
            {
                var audioType = Type.GetType("GameAudio, Assembly-CSharp", true);
                Component audio = null;
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var item in root.GetComponentsInChildren(audioType, true)) audio = item;
                Assert.That(audio, Is.Not.Null);
                var uiSounds = new SerializedObject(audio).FindProperty("uiSounds");
                Assert.That(uiSounds, Is.Not.Null);
                Assert.That(uiSounds.arraySize, Is.EqualTo(expectedKeys.Length));
                var assignedKeys = new HashSet<string>();
                for (int i = 0; i < uiSounds.arraySize; i++)
                {
                    var asset = uiSounds.GetArrayElementAtIndex(i).objectReferenceValue;
                    Assert.That(asset, Is.Not.Null, "uiSounds[" + i + "]");
                    var data = new SerializedObject(asset);
                    var key = data.FindProperty("key").stringValue;
                    Assert.That(key, Is.Not.Empty);
                    Assert.That(assignedKeys.Add(key), Is.True, key);
                    Assert.That(data.FindProperty("clip").objectReferenceValue, Is.Not.Null, key);
                }
                foreach (var expected in expectedKeys)
                    Assert.That(assignedKeys.Contains(expected), Is.True, expected);
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void GameAudio_PlaySoundUsesRegisteredUiSounds()
        {
            var go = new GameObject("UI Sound Test");
            ScriptableObject definition = null;
            AudioClip clip = null;
            try
            {
                var audioType = Type.GetType("GameAudio, Assembly-CSharp", true);
                var defType = Type.GetType("AudioDefinition, Assembly-CSharp", true);
                var audio = go.AddComponent(audioType);
                var source = go.GetComponent<AudioSource>();
                if (source != null) source.mute = true;
                clip = AudioClip.Create("BootTestClip", 128, 1, 44100, false);
                definition = ScriptableObject.CreateInstance(defType);

                var defData = new SerializedObject(definition);
                defData.FindProperty("key").stringValue = "BootTestCue";
                defData.FindProperty("clip").objectReferenceValue = clip;
                defData.FindProperty("volume").floatValue = 0.8f;
                defData.ApplyModifiedPropertiesWithoutUndo();

                var audioData = new SerializedObject(audio);
                var uiSounds = audioData.FindProperty("uiSounds");
                uiSounds.arraySize = 1;
                uiSounds.GetArrayElementAtIndex(0).objectReferenceValue = definition;
                audioData.ApplyModifiedPropertiesWithoutUndo();

                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                audioType.GetMethod("Awake", flags).Invoke(audio, null);

                var playSound = audioType.GetMethod("PlaySound");
                Assert.That(playSound.Invoke(audio, new object[] { "BootTestCue" }), Is.EqualTo(true));
                Assert.That(playSound.Invoke(audio, new object[] { "BootMissingCue" }), Is.EqualTo(false));
            }
            finally
            {
                if (definition != null) UnityEngine.Object.DestroyImmediate(definition);
                if (clip != null) UnityEngine.Object.DestroyImmediate(clip);
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
