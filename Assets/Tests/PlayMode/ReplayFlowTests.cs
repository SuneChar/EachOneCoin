using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EachOneCoin.Tests
{
    public class ReplayFlowTests
    {
        private const string ArenaPath = "Assets/Scenes/ArenaScene.unity";
        private Scene arena;
        private string generatedPath;
        private float oldTimeScale;
        private Type selectionType, mapSelectionType;
        private object previousMapSelection;
        private UnityEngine.Object testMap;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            oldTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            TestSessionGuard.EnsureAvailable(GameArchitecture.Interface.GetModel<MatchSessionModel>());
            Assert.That(SceneManager.GetSceneByPath(ArenaPath).isLoaded, Is.False);
            selectionType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplaySelection, Assembly-CSharp", true);
            mapSelectionType = Type.GetType("EachOneCoin.Gameplay.ArenaMapSelection, Assembly-CSharp", true);
            previousMapSelection = mapSelectionType.GetProperty("Selected").GetValue(null);
            mapSelectionType.GetProperty("Selected").SetValue(null, null);
            yield return SceneManager.LoadSceneAsync(ArenaPath, LoadSceneMode.Additive);
            arena = SceneManager.GetSceneByPath(ArenaPath);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (selectionType != null) { selectionType.GetProperty("Pending").SetValue(null, null); selectionType.GetProperty("PendingMap").SetValue(null, null); }
            if (arena.IsValid() && arena.isLoaded) yield return SceneManager.UnloadSceneAsync(arena);
            if (mapSelectionType != null) mapSelectionType.GetProperty("Selected").SetValue(null, previousMapSelection);
            if (testMap != null) UnityEngine.Object.Destroy(testMap);
            Time.timeScale = oldTimeScale;
            if (!string.IsNullOrEmpty(generatedPath) && File.Exists(generatedPath)) File.Delete(generatedPath);
        }

        [UnityTest]
        public IEnumerator NonFlatSingleMatch_IsSavedAndReplayedOnItsMap()
        {
            Type matchType = Type.GetType("EachOneCoin.Gameplay.MatchCoordinator, Assembly-CSharp", true);
            Type recorderType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayRecorder, Assembly-CSharp", true);
            Type storageType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayStorage, Assembly-CSharp", true);
            Type playerType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayPlayer, Assembly-CSharp", true);
            var match = arena.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren(matchType, true)).Single();
            var original = (UnityEngine.Object)matchType.GetProperty("MapDefinition").GetValue(match);
            testMap = UnityEngine.Object.Instantiate(original);
            var mapType = testMap.GetType();
            var cells = (Array)mapType.GetProperty("Cells").GetValue(testMap);
            var terrain = cells.GetValue(0).GetType().GetField("terrain");
            var validator = Type.GetType("EachOneCoin.Gameplay.ArenaMapValidator, Assembly-CSharp", true).GetMethod("TryValidate");
            bool changed = false;
            for (int i = 0; i < cells.Length; i++)
            {
                object cell = cells.GetValue(i); object prior = terrain.GetValue(cell);
                terrain.SetValue(cell, Enum.ToObject(terrain.FieldType, 1)); cells.SetValue(cell, i);
                if ((bool)validator.Invoke(null, new object[] { testMap, null })) { changed = true; break; }
                terrain.SetValue(cell, prior); cells.SetValue(cell, i);
            }
            Assert.That(changed, Is.True, "未找到可放置空洞的测试地块");
            yield return SceneManager.UnloadSceneAsync(arena);
            mapSelectionType.GetProperty("Selected").SetValue(null, testMap);
            yield return SceneManager.LoadSceneAsync(ArenaPath, LoadSceneMode.Additive);
            arena = SceneManager.GetSceneByPath(ArenaPath);
            yield return null;
            match = arena.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren(matchType, true)).Single();
            Assert.That(matchType.GetProperty("MapDefinition").GetValue(match), Is.EqualTo(testMap));
            var recorder = match.GetComponent(recorderType);
            Assert.That(recorder, Is.Not.Null);
            var model = (MatchModel)matchType.GetProperty("Model").GetValue(match);
            ((MatchSystem)matchType.GetProperty("Rules").GetValue(match)).AdvanceTime(model.RemainingTime);
            yield return null;
            float deadline = Time.realtimeSinceStartup + 15f;
            while (string.IsNullOrEmpty((string)recorderType.GetProperty("SavedPath").GetValue(recorder)) && Time.realtimeSinceStartup < deadline) yield return null;
            generatedPath = (string)recorderType.GetProperty("SavedPath").GetValue(recorder);
            Assert.That(generatedPath, Is.Not.Null.And.Not.Empty, "录像异步保存未在超时前完成");
            object[] args = { generatedPath, null, null };
            Assert.That(storageType.GetMethod("TryLoad").Invoke(null, args), Is.EqualTo(true), args[2] as string);
            object data = args[1];
            yield return SceneManager.UnloadSceneAsync(arena);
            mapSelectionType.GetProperty("Selected").SetValue(null, null);
            selectionType.GetProperty("Pending").SetValue(null, data);
            selectionType.GetProperty("PendingMap").SetValue(null, testMap);
            yield return SceneManager.LoadSceneAsync(ArenaPath, LoadSceneMode.Additive);
            arena = SceneManager.GetSceneByPath(ArenaPath);
            yield return null;
            match = arena.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren(matchType, true)).Single();
            Assert.That(matchType.GetProperty("MapDefinition").GetValue(match), Is.EqualTo(testMap));
            var player = match.GetComponent(playerType);
            Assert.That(player, Is.Not.Null);
            Assert.That(playerType.GetField("failed", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(player), Is.EqualTo(false));
        }

        [UnityTest]
        public IEnumerator FinishedSingleMatch_IsSavedAndCanBePlayedOffline()
        {
            Type matchType = Type.GetType("EachOneCoin.Gameplay.MatchCoordinator, Assembly-CSharp", true);
            Type recorderType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayRecorder, Assembly-CSharp", true);
            Type storageType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayStorage, Assembly-CSharp", true);
            Type playerType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayPlayer, Assembly-CSharp", true);
            var match = arena.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren(matchType, true)).Single();
            var model = (MatchModel)matchType.GetProperty("Model").GetValue(match);
            var rules = (MatchSystem)matchType.GetProperty("Rules").GetValue(match);
            var recorder = match.GetComponent(recorderType);
            Assert.That(recorder, Is.Not.Null);
            var reasonType = Type.GetType("EachOneCoin.Gameplay.KnockoutReason, Assembly-CSharp", true);
            matchType.GetMethod("SpawnCorpse").Invoke(match, new object[] { 0, new GridPosition(10, 10), Vector3.right, 2f, Enum.Parse(reasonType, "Swing") });
            rules.AdvanceTime(model.RemainingTime);
            yield return null;
            float deadline = Time.realtimeSinceStartup + 15f;
            while (string.IsNullOrEmpty((string)recorderType.GetProperty("SavedPath").GetValue(recorder)) && Time.realtimeSinceStartup < deadline) yield return null;
            generatedPath = (string)recorderType.GetProperty("SavedPath").GetValue(recorder);
            Assert.That(generatedPath, Is.Not.Null.And.Not.Empty, "录像异步保存未在超时前完成");
            object[] args = { generatedPath, null, null };
            Assert.That((bool)storageType.GetMethod("TryLoad").Invoke(null, args), Is.True, args[2] as string);
            object data = args[1];
            var recordedMap = matchType.GetProperty("MapDefinition").GetValue(match);
            yield return SceneManager.UnloadSceneAsync(arena);
            selectionType.GetProperty("PendingMap").SetValue(null, recordedMap);
            selectionType.GetProperty("Pending").SetValue(null, data);
            yield return SceneManager.LoadSceneAsync(ArenaPath, LoadSceneMode.Additive);
            arena = SceneManager.GetSceneByPath(ArenaPath);
            yield return null;
            match = arena.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren(matchType, true)).Single();
            Assert.That((bool)matchType.GetProperty("IsReplay").GetValue(match), Is.True);
            var player = match.GetComponent(playerType);
            Assert.That(player, Is.Not.Null);
            Assert.That((bool)playerType.GetField("failed", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(player), Is.False);
            yield return new WaitForSecondsRealtime(0.2f);
            var corpseType = Type.GetType("EachOneCoin.Gameplay.CharacterCorpseView, Assembly-CSharp", true);
            Assert.That(arena.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren(corpseType, true)).Any(), Is.True,
                "录像应还原尸体事件");
            playerType.GetMethod("TogglePause").Invoke(player, null);
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            playerType.GetMethod("TogglePause").Invoke(player, null);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }
    }
}
