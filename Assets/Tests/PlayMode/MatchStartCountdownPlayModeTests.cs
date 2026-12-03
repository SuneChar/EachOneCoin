using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EachOneCoin.Tests
{
    public class MatchStartCountdownPlayModeTests
    {
        private const string ScenePath = "Assets/Scenes/ArenaScene.unity";
        private bool ownsScene;
        private float previousTimeScale;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            TestSessionGuard.EnsureAvailable(GameArchitecture.Interface.GetModel<MatchSessionModel>());
            Assert.That(SceneManager.GetSceneByPath(ScenePath).isLoaded, Is.False);
            previousTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Additive);
            ownsScene = true;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = previousTimeScale;
            if (ownsScene && SceneManager.GetSceneByPath(ScenePath).isLoaded)
                yield return SceneManager.UnloadSceneAsync(ScenePath);
        }

        [UnityTest]
        public IEnumerator IntroShots_HideCharactersAndRestorePlayerCameraDuringOne()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            var type = Type.GetType("EachOneCoin.Gameplay.MatchCoordinator, Assembly-CSharp", true);
            var match = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren(type, true)).Single();
            var modelProperty = type.GetProperty("Model");
            var remainingProperty = type.GetProperty("SinglePlayerCountdownRemaining");
            float deadline = Time.realtimeSinceStartup + 12f;
            while (modelProperty.GetValue(match) == null && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(modelProperty.GetValue(match), Is.Not.Null);
            yield return null;
            var characters = (Array)type.GetProperty("Characters").GetValue(match);
            Assert.That(characters.Length, Is.GreaterThan(0));
            var player = (Component)characters.GetValue(0);
            var camera = player.GetComponentsInChildren<Camera>(true).First(c => c.gameObject.activeInHierarchy);
            var sprites = player.GetComponentsInChildren<SpriteRenderer>(true);
            Assert.That(sprites.Length, Is.GreaterThan(0));
            Assert.That(sprites.All(r => r.forceRenderingOff), Is.True, "Characters should be hidden during the map shot.");
            var shadowType = Type.GetType("EachOneCoin.Gameplay.GroundShadow, Assembly-CSharp", true);
            foreach (Component character in characters)
            {
                Assert.That(character.GetComponentsInChildren<Renderer>(true).All(r => r.forceRenderingOff), Is.True, "Every participant renderer should be hidden.");
                Assert.That(character.GetComponentsInChildren<Canvas>(true).All(c => !c.enabled), Is.True, "Participant nameplates should be hidden.");
                var shadow = character.GetComponent(shadowType);
                if (shadow == null) continue;
                var shadowTransform = (Transform)shadowType.GetProperty("ShadowTransform").GetValue(shadow);
                if (shadowTransform != null) Assert.That(shadowTransform.GetComponent<Renderer>().forceRenderingOff, Is.True, "Participant shadows should be hidden.");
            }
            var fade = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                .Single(i => i.name == "Match Intro Fade");
            var textType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro", true);
            var label = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren(textType, true))
                .Single(t => t.name == "MatchStartCountdown");
            var text = textType.GetProperty("text");
            Assert.That(text.GetValue(label), Is.EqualTo("3"));
            while ((float)remainingProperty.GetValue(match) > 4.35f && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(fade.color.a, Is.GreaterThan(0f), "First shot should fade to black.");
            while ((float)remainingProperty.GetValue(match) > 3.7f && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(text.GetValue(label), Is.EqualTo("2"));
            Assert.That(sprites.All(r => r.forceRenderingOff), Is.True);
            while ((float)remainingProperty.GetValue(match) > 1.7f && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That((float)remainingProperty.GetValue(match), Is.LessThanOrEqualTo(1.7f));
            yield return null;
            Assert.That(text.GetValue(label), Is.EqualTo("1"));
            Assert.That(sprites.Any(r => !r.forceRenderingOff), Is.True, "Characters should be restored for the player view.");
            var restingPosition = new Vector3(0f, 8f, -5f);
            float initialDistance = Vector3.Distance(camera.transform.localPosition, restingPosition);
            Assert.That(initialDistance, Is.GreaterThan(2f), "The player camera should start farther away during one.");
            Assert.That(fade.color.a, Is.LessThan(0.1f));
            while ((float)remainingProperty.GetValue(match) > 0.8f && Time.realtimeSinceStartup < deadline) yield return null;
            yield return null;
            float midDistance = Vector3.Distance(camera.transform.localPosition, restingPosition);
            Assert.That(midDistance, Is.GreaterThan(0.01f));
            Assert.That(midDistance, Is.LessThan(initialDistance), "The player camera should move closer during one.");
            while ((bool)type.GetProperty("SinglePlayerCountdownActive").GetValue(match) && Time.realtimeSinceStartup < deadline) yield return null;
            yield return null;
            Assert.That((bool)type.GetProperty("SinglePlayerCountdownActive").GetValue(match), Is.False);
            Assert.That(Vector3.Distance(camera.transform.localPosition, restingPosition), Is.LessThan(0.001f), "The camera must be restored at match start.");
        }

        [UnityTest]
        public IEnumerator SinglePlayer_WaitsThenStartsWithoutConsumingMatchTime()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            var type = Type.GetType("EachOneCoin.Gameplay.MatchCoordinator, Assembly-CSharp", true);
            var match = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren(type, true)).Single();
            var modelProperty = type.GetProperty("Model");
            float deadline = Time.realtimeSinceStartup + 12f;
            while (modelProperty.GetValue(match) == null && Time.realtimeSinceStartup < deadline) yield return null;
            var model = (MatchModel)modelProperty.GetValue(match);
            Assert.That(model, Is.Not.Null);
            Assert.That(model.Status, Is.EqualTo(MatchStatus.Waiting));
            Assert.That((float)type.GetProperty("SinglePlayerCountdownRemaining").GetValue(match), Is.GreaterThan(5f));
            float initialTime = model.RemainingTime;
            var viewType = Type.GetType("EachOneCoin.Gameplay.MatchStartCountdownView, Assembly-CSharp", true);
            var view = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren(viewType, true)).Single();
            yield return null;
            var textType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro", true);
            var label = view.GetComponent(textType);
            Assert.That(textType.GetProperty("text").GetValue(label), Is.EqualTo("3"));
            Assert.That(model.RemainingTime, Is.EqualTo(initialTime));
            type.GetMethod("Pause").Invoke(match, null);
            float countdownBeforePause = (float)type.GetProperty("SinglePlayerCountdownRemaining").GetValue(match);
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That((float)type.GetProperty("SinglePlayerCountdownRemaining").GetValue(match), Is.EqualTo(countdownBeforePause));
            Assert.That(model.Status, Is.EqualTo(MatchStatus.Waiting));
            type.GetMethod("Resume").Invoke(match, null);
            while (model.Status == MatchStatus.Waiting && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(model.Status, Is.EqualTo(MatchStatus.Playing), "Countdown did not start the match in time.");
            Assert.That(model.RemainingTime, Is.EqualTo(initialTime).Within(0.1f));
        }
    }
}
