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

        private static IEnumerator WaitForRecording(Component match, Type recorderType)
        {
            var matchType = Type.GetType("EachOneCoin.Gameplay.MatchCoordinator, Assembly-CSharp", true);
            float countdown = (float)matchType.GetField("StartCountdownSeconds", BindingFlags.Public | BindingFlags.Static).GetRawConstantValue();
            // Allow scene setup and frame scheduling in addition to the actual countdown.
            float deadline = Time.realtimeSinceStartup + countdown + 4f;
            while (match.GetComponent(recorderType) == null && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(match.GetComponent(recorderType), Is.Not.Null, "开局倒计时结束后录像未开始。");
        }

        [UnityTest]
        public IEnumerator NonFlatSingleMatch_IsSavedAndReplayedOnItsMap()
        {
            Type matchType = Type.GetType("EachOneCoin.Gameplay.MatchCoordinator, Assembly-CSharp", true);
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
            yield return RecordAndReplayMap(testMap);
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator PaperWorkshop_ReplayResolvesFromCatalogAndRebuildsThePlacedBoard()
        {
            var workshop = UnityEditor.AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Maps/PaperWorkshopMap.asset");
            var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Maps/ArenaMapCatalog.asset");
            Assert.That(workshop, Is.Not.Null);
            Assert.That(catalog, Is.Not.Null);
            var maps = catalog.GetType().GetProperty("Maps").GetValue(catalog);
            var storageType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayStorage, Assembly-CSharp", true);
            void CheckBoard(Scene scene)
            {
                var tiles = scene.GetRootGameObjects().Single(root => root.name == "---World---").transform.Find("Arena Models");
                var pieces = tiles.GetComponentsInChildren<Transform>().Where(part => part.name.StartsWith("PaperBoard", StringComparison.Ordinal)).ToArray();
                Assert.That(pieces.Select(part => part.name).Distinct().Count(), Is.EqualTo(14));
                Assert.That(pieces.Count(part => part.name == "PaperBoardNarrowBridge"), Is.EqualTo(2));
            }

            yield return RecordAndReplayMap(workshop, data =>
            {
                object[] resolve = { data, maps, null, null };
                Assert.That(storageType.GetMethod("TryResolveMap").Invoke(null, resolve), Is.True, resolve[3] as string);
                return (UnityEngine.Object)resolve[2];
            }, CheckBoard);
        }
#endif

        private IEnumerator RecordAndReplayMap(UnityEngine.Object expectedMap, Func<object, UnityEngine.Object> resolveMap = null, Action<Scene> checkBoard = null)
        {
            Type matchType = Type.GetType("EachOneCoin.Gameplay.MatchCoordinator, Assembly-CSharp", true);
            Type recorderType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayRecorder, Assembly-CSharp", true);
            Type storageType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayStorage, Assembly-CSharp", true);
            Type playerType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayPlayer, Assembly-CSharp", true);
            yield return SceneManager.UnloadSceneAsync(arena);
            mapSelectionType.GetProperty("Selected").SetValue(null, expectedMap);
            yield return SceneManager.LoadSceneAsync(ArenaPath, LoadSceneMode.Additive);
            arena = SceneManager.GetSceneByPath(ArenaPath);
            yield return null;
            var match = arena.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren(matchType, true)).Single();
            Assert.That(matchType.GetProperty("MapDefinition").GetValue(match), Is.EqualTo(expectedMap));
            checkBoard?.Invoke(arena);
            yield return WaitForRecording(match, recorderType);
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
            var replayMap = resolveMap != null ? resolveMap(data) : expectedMap;
            Assert.That(replayMap, Is.SameAs(expectedMap));
            yield return SceneManager.UnloadSceneAsync(arena);
            mapSelectionType.GetProperty("Selected").SetValue(null, null);
            selectionType.GetProperty("Pending").SetValue(null, data);
            selectionType.GetProperty("PendingMap").SetValue(null, replayMap);
            yield return SceneManager.LoadSceneAsync(ArenaPath, LoadSceneMode.Additive);
            arena = SceneManager.GetSceneByPath(ArenaPath);
            yield return null;
            match = arena.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren(matchType, true)).Single();
            Assert.That(matchType.GetProperty("MapDefinition").GetValue(match), Is.EqualTo(expectedMap));
            checkBoard?.Invoke(arena);
            var player = match.GetComponent(playerType);
            Assert.That(player, Is.Not.Null);
            Assert.That(playerType.GetField("failed", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(player), Is.EqualTo(false));
        }

        [UnityTest]
        public IEnumerator RectangularMap_RecordFrameAndReplayEdgeCoinAndWarning()
        {
            Type matchType = Type.GetType("EachOneCoin.Gameplay.MatchCoordinator, Assembly-CSharp", true);
            Type recorderType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayRecorder, Assembly-CSharp", true);
            Type playerType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayPlayer, Assembly-CSharp", true);
            var match = arena.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren(matchType, true)).Single();
            testMap = UnityEngine.Object.Instantiate((UnityEngine.Object)matchType.GetProperty("MapDefinition").GetValue(match));
            Type mapType = testMap.GetType();
            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            mapType.GetField("width", hidden).SetValue(testMap, 27);
            mapType.GetField("height", hidden).SetValue(testMap, 23);
            var cellsField = mapType.GetField("cells", hidden);
            var cells = Array.CreateInstance(cellsField.FieldType.GetElementType(), 27 * 23);
            object cell = cells.GetValue(0);
            var terrainField = cell.GetType().GetField("terrain");
            terrainField.SetValue(cell, Enum.ToObject(terrainField.FieldType, 1));
            cells.SetValue(cell, 0);
            cellsField.SetValue(testMap, cells);
            mapType.GetField("spawns", hidden).SetValue(testMap, new[] { new Vector2Int(1, 1), new Vector2Int(25, 1), new Vector2Int(1, 21), new Vector2Int(25, 21) });
            mapType.GetField("mines", hidden).SetValue(testMap, new[] { new Vector2Int(13, 5), new Vector2Int(13, 17), new Vector2Int(5, 11), new Vector2Int(21, 11) });
            var objects = mapType.GetField("objects", hidden);
            objects.SetValue(testMap, Array.CreateInstance(objects.FieldType.GetElementType(), 0));
            yield return SceneManager.UnloadSceneAsync(arena);
            mapSelectionType.GetProperty("Selected").SetValue(null, testMap);
            yield return SceneManager.LoadSceneAsync(ArenaPath, LoadSceneMode.Additive);
            arena = SceneManager.GetSceneByPath(ArenaPath);
            yield return null;
            match = arena.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren(matchType, true)).Single();
            yield return WaitForRecording(match, recorderType);
            var recorder = match.GetComponent(recorderType);
            Assert.That(recorder, Is.Not.Null);
            var frames = (System.Collections.IList)recorderType.GetField("frames", hidden).GetValue(recorder);
            Assert.That(frames.Count, Is.GreaterThan(0));
            object frame = frames[0];
            recorderType.GetField("closed", hidden).SetValue(recorder, true);
            var frameType = frame.GetType();
            var coinType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayCoin, Assembly-CSharp", true);
            object coin = Activator.CreateInstance(coinType);
            coinType.GetField("id").SetValue(coin, 100u);
            coinType.GetField("x").SetValue(coin, 26);
            coinType.GetField("y").SetValue(coin, 22);
            var coins = Array.CreateInstance(coinType, 1); coins.SetValue(coin, 0);
            frameType.GetField("coins").SetValue(frame, coins);
            frameType.GetField("warningMine").SetValue(frame, 0);
            frameType.GetField("warningX").SetValue(frame, new ushort[] { 26 });
            frameType.GetField("warningY").SetValue(frame, new ushort[] { 22 });
            var dataType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayData, Assembly-CSharp", true);
            object data = Activator.CreateInstance(dataType);
            dataType.GetField("formatVersion").SetValue(data, (int)dataType.GetField("CurrentFormat").GetRawConstantValue());
            dataType.GetField("mapWidth").SetValue(data, 27);
            dataType.GetField("mapHeight").SetValue(data, 23);
            var fingerprint = Type.GetType("EachOneCoin.Gameplay.ArenaMapFingerprint, Assembly-CSharp", true).GetMethod("Compute");
            dataType.GetField("mapFingerprint").SetValue(data, fingerprint.Invoke(null, new object[] { testMap }));
            dataType.GetField("duration").SetValue(data, matchType.GetProperty("InitialDurationSeconds").GetValue(match));
            dataType.GetField("coinsToWin").SetValue(data, ((MatchModel)matchType.GetProperty("Model").GetValue(match)).CoinsToWin);
            var replayFrames = Array.CreateInstance(frameType, 1); replayFrames.SetValue(frame, 0);
            dataType.GetField("frames").SetValue(data, replayFrames);
            dataType.GetField("events").SetValue(data, Array.CreateInstance(dataType.GetField("events").FieldType.GetElementType(), 0));
            yield return SceneManager.UnloadSceneAsync(arena);
            mapSelectionType.GetProperty("Selected").SetValue(null, null);
            selectionType.GetProperty("Pending").SetValue(null, data);
            selectionType.GetProperty("PendingMap").SetValue(null, testMap);
            yield return SceneManager.LoadSceneAsync(ArenaPath, LoadSceneMode.Additive);
            arena = SceneManager.GetSceneByPath(ArenaPath);
            yield return null;
            match = arena.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren(matchType, true)).Single();
            var player = match.GetComponent(playerType);
            Assert.That(player, Is.Not.Null);
            Assert.That(playerType.GetField("failed", hidden).GetValue(player), Is.EqualTo(false));
            var spawner = matchType.GetProperty("Coins").GetValue(match);
            var restoredCoins = (Array)spawner.GetType().GetMethod("CaptureReplicaEntries").Invoke(spawner, null);
            Assert.That(restoredCoins.Length, Is.EqualTo(1));
            Assert.That(restoredCoins.GetValue(0).GetType().GetField("x").GetValue(restoredCoins.GetValue(0)), Is.EqualTo((ushort)26));
            object status = spawner.GetType().GetMethod("CaptureSchedule").Invoke(spawner, null);
            Assert.That(((ushort[])status.GetType().GetField("warningX").GetValue(status))[0], Is.EqualTo((ushort)26));
            playerType.GetMethod("Seek").Invoke(player, new object[] { 0f });
            Assert.That(playerType.GetField("failed", hidden).GetValue(player), Is.EqualTo(false));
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
            yield return WaitForRecording(match, recorderType);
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
            var frameArray = (Array)data.GetType().GetField("frames").GetValue(data);
            var frame = frameArray.GetValue(0);
            Assert.That(frame.GetType().GetField("matchStatus").GetValue(frame), Is.EqualTo((int)MatchStatus.Playing), "录制首帧应处于进行中。");
            var paintType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayPaintProgress, Assembly-CSharp", true);
            var paints = Array.CreateInstance(paintType, 4);
            object paint = Activator.CreateInstance(paintType);
            paintType.GetField("active").SetValue(paint, true);
            paintType.GetField("x").SetValue(paint, 10);
            paintType.GetField("y").SetValue(paint, 10);
            paintType.GetField("percent").SetValue(paint, (byte)50);
            paints.SetValue(paint, 0);
            frame.GetType().GetField("paintProgress").SetValue(frame, paints);
            for (int i = 1; i < frameArray.Length; i++)
            {
                object laterFrame = frameArray.GetValue(i);
                var timeField = laterFrame.GetType().GetField("time");
                timeField.SetValue(laterFrame, Mathf.Max(0.1f, (float)timeField.GetValue(laterFrame)));
            }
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
            Assert.That((bool)playerType.GetField("paused", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(player), Is.True);
            yield return null;
            var replayCharacters = (Array)matchType.GetProperty("Characters").GetValue(match);
            var firstCharacter = (Component)replayCharacters.GetValue(0);
            var progressFill = firstCharacter.transform.Find("Paint Progress/Fill").GetComponent<LineRenderer>();
            var paintView = firstCharacter.transform.Find("Paint Progress").GetComponent(Type.GetType("EachOneCoin.Gameplay.PaintProgressView, Assembly-CSharp", true));
            var replayModel = (MatchModel)matchType.GetProperty("Model").GetValue(match);
            Assert.That(replayModel.Status, Is.EqualTo(MatchStatus.Playing), "首帧应处于进行中。");
            Assert.That(paintView.GetType().GetField("replicaActive", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(paintView), Is.EqualTo(true), "首帧进度应传入表现层。");
            Assert.That(progressFill.enabled, Is.True, "播放首帧应还原涂色进度框。");
            Assert.That(progressFill.positionCount, Is.EqualTo(4), "50% 的进度应走过两条边。");
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That((float)playerType.GetProperty("Elapsed").GetValue(player), Is.Zero);
            playerType.GetMethod("TogglePause").Invoke(player, null);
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
