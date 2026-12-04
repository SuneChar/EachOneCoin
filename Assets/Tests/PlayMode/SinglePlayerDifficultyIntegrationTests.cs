using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EachOneCoin.Tests
{
    public class SinglePlayerDifficultyIntegrationTests
    {
        private const string ScenePath = "Assets/Scenes/ArenaScene.unity";
        private Scene scene;
        private Type selectionType;
        private object previous;
        private bool loaded;

        [UnityTest]
        public IEnumerator SelectedSettings_InitializeSinglePlayerMatch()
        {
            TestSessionGuard.EnsureAvailable(GameArchitecture.Interface.GetModel<MatchSessionModel>());
            Assert.That(SceneManager.GetSceneByPath(ScenePath).isLoaded, Is.False);
            selectionType = Type.GetType("EachOneCoin.Gameplay.MatchDifficultySelection, Assembly-CSharp", true);
            var selection = selectionType.GetProperty("Selected");
            previous = selection.GetValue(null);
            var settings = MatchDifficultySettings.Default;
            settings.health = HealthDifficulty.Relaxed;
            settings.coins = CoinDifficulty.Relaxed;
            selection.SetValue(null, settings);
            var operation = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Additive);
            Assert.That(operation, Is.Not.Null);
            yield return operation;
            scene = SceneManager.GetSceneByPath(ScenePath);
            loaded = true;
            var type = Type.GetType("EachOneCoin.Gameplay.MatchCoordinator, Assembly-CSharp", true);
            var match = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren(type, true)).Single();
            float deadline = Time.realtimeSinceStartup + 5f;
            while (type.GetProperty("Model").GetValue(match) == null && Time.realtimeSinceStartup < deadline) yield return null;
            var model = (MatchModel)type.GetProperty("Model").GetValue(match);
            Assert.That(model, Is.Not.Null);
            Assert.That(model.PaintRule, Is.EqualTo(PaintDifficulty.Easy));
            Assert.That(model.Participants[0].MaxHealth, Is.EqualTo(9));
            Assert.That(model.AttackDamageOverride, Is.EqualTo(3));
            Assert.That(type.GetProperty("InitialHealth").GetValue(match), Is.EqualTo(9));
            var coins = type.GetProperty("Coins").GetValue(match);
            var field = coins.GetType().GetField("coinsPerEvent", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.That(field.GetValue(coins), Is.EqualTo(4));
            ((Behaviour)match).enabled = false;
            var rules = (MatchSystem)type.GetProperty("Rules").GetValue(match);
            Assert.That(rules.StartMatch(), Is.True);
            coins.GetType().GetMethod("AdvanceMatch").Invoke(coins, new object[] { 3.5f });
            var warningCells = new System.Collections.Generic.List<GridPosition>();
            coins.GetType().GetMethod("CopyWarningCells").Invoke(coins, new object[] { warningCells });
            Assert.That(warningCells.Count, Is.EqualTo(4), "首个事件应预告四个安全格。");
            Assert.That(warningCells, Is.Unique);
            coins.GetType().GetMethod("AdvanceMatch").Invoke(coins, new object[] { 1.5f });
            var actualCells = new System.Collections.Generic.List<GridPosition>();
            coins.GetType().GetMethod("CopyActiveCoins").Invoke(coins, new object[] { actualCells });
            Assert.That(actualCells.Count, Is.EqualTo(4));
            CollectionAssert.AreEquivalent(warningCells, actualCells);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (loaded && scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            if (selectionType != null) selectionType.GetProperty("Selected").SetValue(null, previous);
        }
    }
}
