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
        public IEnumerator SinglePlayer_WaitsThenStartsWithoutConsumingMatchTime()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            var type = Type.GetType("EachOneCoin.Gameplay.MatchCoordinator, Assembly-CSharp", true);
            var match = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren(type, true)).Single();
            var modelProperty = type.GetProperty("Model");
            float deadline = Time.realtimeSinceStartup + 6f;
            while (modelProperty.GetValue(match) == null && Time.realtimeSinceStartup < deadline) yield return null;
            var model = (MatchModel)modelProperty.GetValue(match);
            Assert.That(model, Is.Not.Null);
            Assert.That(model.Status, Is.EqualTo(MatchStatus.Waiting));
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
