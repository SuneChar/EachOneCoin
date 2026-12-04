using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EachOneCoin.Tests
{
    public class BackgroundMusicTests
    {
        [UnityTest]
        public IEnumerator Music_UsesDefinitionVolumeAndStopsWhenUnconfigured()
        {
            var go = new GameObject("Background Music Test");
            go.SetActive(false);
            var clip = AudioClip.Create("Test Music", 44100, 1, 44100, false);
            var definitionType = Type.GetType("AudioDefinition, Assembly-CSharp", true);
            var definition = ScriptableObject.CreateInstance(definitionType);
            var audioType = Type.GetType("GameAudio, Assembly-CSharp", true);
            try
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                definitionType.GetField("clip", flags).SetValue(definition, clip);
                definitionType.GetField("volume", flags).SetValue(definition, 0.4f);
                var audio = go.AddComponent(audioType);
                var musicSource = go.AddComponent<AudioSource>();
                musicSource.mute = true;
                audioType.GetField("musicSource", flags).SetValue(audio, musicSource);
                go.SetActive(true);
                yield return null;

                var play = audioType.GetMethod("PlayMusicDefinition");
                Assert.That(play.Invoke(audio, new object[] { definition }), Is.EqualTo(true));
                Assert.That(musicSource.clip, Is.SameAs(clip));
                Assert.That(musicSource.loop, Is.True);
                float volume = (float)audioType.GetProperty("MusicVolume").GetValue(audio);
                Assert.That(musicSource.volume, Is.EqualTo(volume * 0.4f).Within(0.001f));
                Assert.That(musicSource.isPlaying, Is.True);
                audioType.GetMethod("PauseMusic").Invoke(audio, null);
                Assert.That(musicSource.isPlaying, Is.False);
                audioType.GetMethod("ResumeMusic").Invoke(audio, null);
                Assert.That(musicSource.isPlaying, Is.True);
                var segment = audioType.GetMethod("PlayMusicSegment");
                Assert.That(segment.Invoke(audio, new object[] { definition, false }), Is.EqualTo(true));
                Assert.That(musicSource.loop, Is.False);
                Assert.That(segment.Invoke(audio, new object[] { definition, true }), Is.EqualTo(true));
                Assert.That(musicSource.loop, Is.True);
                Assert.That(play.Invoke(audio, new object[] { null }), Is.EqualTo(false));
                Assert.That(musicSource.isPlaying, Is.False);
                Assert.That(musicSource.clip, Is.Null);
            }
            finally
            {
                UnityEngine.Object.Destroy(go);
                UnityEngine.Object.Destroy(definition);
                UnityEngine.Object.Destroy(clip);
            }
        }
    }
}
