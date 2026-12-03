using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EachOneCoin.Tests
{
    public sealed class MatchIntroRevealPlayModeTests
    {
        private const string ScenePath = "Assets/Scenes/ArenaScene.unity";
        private Type overlayType;
        private bool ownsScene;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            TestSessionGuard.EnsureAvailable(GameArchitecture.Interface.GetModel<MatchSessionModel>());
            Assert.That(SceneManager.GetSceneByPath(ScenePath).isLoaded, Is.False);
            overlayType = Type.GetType("EachOneCoin.Gameplay.SceneTransitionOverlay, Assembly-CSharp", true);
            overlayType.GetMethod("BeginNetwork").Invoke(null, new object[] { "ArenaScene", false });
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Additive);
            ownsScene = true;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            overlayType?.GetMethod("Cancel").Invoke(null, null);
            if (ownsScene && SceneManager.GetSceneByPath(ScenePath).isLoaded)
                yield return SceneManager.UnloadSceneAsync(ScenePath);
        }

        [UnityTest]
        public IEnumerator CoveredReveal_PreparesFirstShotBeforeScrollOpens()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            var matchType = Type.GetType("EachOneCoin.Gameplay.MatchCoordinator, Assembly-CSharp", true);
            var match = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren(matchType, true)).Single();
            var active = matchType.GetProperty("SinglePlayerCountdownActive");
            float deadline = Time.realtimeSinceStartup + 10f;
            while (!(bool)active.GetValue(match) && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(active.GetValue(match), Is.EqualTo(true));
            var remaining = matchType.GetProperty("SinglePlayerCountdownRemaining");
            Assert.That((float)remaining.GetValue(match), Is.EqualTo(6f).Within(0.01f));
            yield return (IEnumerator)overlayType.GetMethod("PrepareNetworkReveal").Invoke(null, null);
            var characters = (Array)matchType.GetProperty("Characters").GetValue(match);
            var player = (Component)characters.GetValue(0);
            var camera = player.GetComponentsInChildren<Camera>(true).First(c => c.gameObject.activeInHierarchy);
            var map = matchType.GetProperty("MapDefinition").GetValue(match);
            var shot = map.GetType().GetProperty("IntroShot3").GetValue(map);
            var position = (Vector3)shot.GetType().GetField("position").GetValue(shot);
            Assert.That(Vector3.Distance(camera.transform.position, position), Is.LessThan(0.01f), "Camera must already be at the map shot under the loading scroll.");
            Assert.That(player.GetComponentsInChildren<Renderer>(true).All(r => r.forceRenderingOff), Is.True);
            bool completed = false;
            overlayType.GetMethod("RevealNetwork").Invoke(null, new object[] { new Action(() => completed = true) });
            while (!completed && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(completed, Is.True);
            yield return null;
            Assert.That((float)remaining.GetValue(match), Is.GreaterThan(5f));
            var textType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro", true);
            var label = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren(textType, true))
                .Single(t => t.name == "MatchStartCountdown");
            Assert.That(textType.GetProperty("text").GetValue(label), Is.EqualTo("3"));
            Assert.That(Vector3.Distance(camera.transform.position, position), Is.LessThan(1f));
        }
    }
}
