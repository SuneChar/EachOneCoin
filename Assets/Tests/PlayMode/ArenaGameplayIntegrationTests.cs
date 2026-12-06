using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EachOneCoin.Tests
{
    public class ArenaGameplayIntegrationTests
    {
        private const string ScenePath = "Assets/Scenes/ArenaScene.unity";
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private Scene arena;
        private Component match;
        private MatchModel model;
        private MatchSystem rules;
        private Component grid;
        private Component coins;
        private Transform coinRoot;
        private Transform warningRoot;
        private Component combat;
        private Component npcs;
        private Array characters;
        private float originalTimeScale;
        private UnityEngine.Random.State originalRandomState;
        private FieldInfo trackerInstanceField;
        private object originalTracker;
        private EventSystem originalEventSystem;
        private GameObject originalSelection;
        private bool originalNavigation;
        private bool ownsScene;
        private bool stateCaptured;

        private static object Get(object target, string property) => target.GetType().GetProperty(property).GetValue(target);
        private static object Call(object target, string method, params object[] args) => target.GetType().GetMethod(method).Invoke(target, args);
        private Component Character(int id) => (Component)characters.GetValue(id);
        private Vector3 CellToWorld(GridPosition cell) => (Vector3)Call(grid, "CellToWorld", cell);
        private int LastMineIndex() => (int)coins.GetType().GetField("lastMineIndex", Private).GetValue(coins);
        private System.Collections.Generic.IEnumerable<Transform> WarningMarkers() => warningRoot.Cast<Transform>().Where(t => t.name == "Coin Warning");
        private System.Collections.Generic.IEnumerable<Transform> MineCoins() => coinRoot.Cast<Transform>().Where(t => t.name == "Mine Coin");
        private GridPosition[] MineCoinCells() => MineCoins().Select(t => (GridPosition)Call(grid, "WorldToCell", t.position)).ToArray();
        private static int Manhattan(GridPosition a, GridPosition b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            stateCaptured = false;
            ownsScene = false;
            TestSessionGuard.EnsureAvailable(GameArchitecture.Interface.GetModel<MatchSessionModel>());
            originalTimeScale = Time.timeScale;
            originalRandomState = UnityEngine.Random.state;
            var trackerType = Type.GetType("InputDeviceTracker, Assembly-CSharp", true);
            trackerInstanceField = trackerType.GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            originalTracker = trackerInstanceField.GetValue(null);
            originalEventSystem = EventSystem.current;
            if (originalEventSystem != null)
            {
                originalSelection = originalEventSystem.currentSelectedGameObject;
                originalNavigation = originalEventSystem.sendNavigationEvents;
            }
            stateCaptured = true;
            Assert.That(SceneManager.GetSceneByPath(ScenePath).isLoaded, Is.False, "Arena test requires an isolated scene.");
            Time.timeScale = 1f;
            var load = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Additive);
            Assert.That(load, Is.Not.Null);
            yield return load;
            arena = SceneManager.GetSceneByPath(ScenePath);
            ownsScene = true;
            var matchType = Type.GetType("EachOneCoin.Gameplay.MatchCoordinator, Assembly-CSharp", true);
            match = arena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren(matchType, true)).Single();
            float deadline = Time.realtimeSinceStartup + 5f;
            while (Get(match, "Model") == null && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(Get(match, "Model"), Is.Not.Null, "Arena match did not initialize within five seconds.");
            ((Behaviour)match).enabled = false;
            model = (MatchModel)Get(match, "Model");
            rules = (MatchSystem)Get(match, "Rules");
            // This fixture drives gameplay manually with the coordinator disabled.
            // Skip the scene's real-time opening countdown for these simulation tests.
            if (model.Status == MatchStatus.Waiting) rules.StartMatch();
            grid = (Component)Get(match, "Grid");
            coins = (Component)Get(match, "Coins");
            coinRoot = (Transform)coins.GetType().GetField("coinRoot", Private).GetValue(coins);
            warningRoot = (Transform)coins.GetType().GetField("warningRoot", Private).GetValue(coins);
            Assert.That(coinRoot, Is.Not.Null, "CoinSpawner coinRoot is not configured.");
            Assert.That(warningRoot, Is.Not.Null, "CoinSpawner warningRoot is not configured.");
            combat = (Component)Get(match, "Combat");
            npcs = (Component)Get(match, "Npcs");
            characters = (Array)Get(match, "Characters");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (!stateCaptured) yield break;
            if (ownsScene && arena.IsValid() && arena.isLoaded) yield return SceneManager.UnloadSceneAsync(arena);
            if (trackerInstanceField != null) trackerInstanceField.SetValue(null, originalTracker);
            if (originalEventSystem != null)
            {
                originalEventSystem.sendNavigationEvents = originalNavigation;
                originalEventSystem.SetSelectedGameObject(originalSelection);
            }
            Time.timeScale = originalTimeScale;
            UnityEngine.Random.state = originalRandomState;
        }

        [UnityTest]
        public IEnumerator DelayedPaint_StationaryCharacterCompletesAfterConfiguredTime()
        {
            typeof(MatchModel).GetProperty("PaintRule").SetValue(model, PaintDifficulty.Easy);
            GridPosition? target = null;
            for (int x = 0; x < model.Grid.Width && !target.HasValue; x++)
                for (int y = 0; y < model.Grid.Height; y++)
                {
                    var candidate = new GridPosition(x, y);
                    if (rules.CanPaint(0, candidate) && !model.Grid.HasConnectedNeighbor(0, candidate) &&
                        !(bool)Call(match, "IsHole", candidate) && !(bool)Call(match, "IsObstructed", candidate))
                    {
                        target = candidate;
                        break;
                    }
                }
            Assert.That(target.HasValue, Is.True, "需要一个安全且未连通的测试格。");
            var cell = target.Value;
            Call(Character(0), "Teleport", CellToWorld(cell));
            Assert.That(model.Grid.OwnerAt(cell), Is.Not.EqualTo(0));
            Call(Character(0), "TickPaintProgress", 0.4f);
            Assert.That(model.Grid.OwnerAt(cell), Is.Not.EqualTo(0));
            yield return null;
            var visualRoot = Character(0).transform.Find("Paint Progress");
            Assert.That(visualRoot, Is.Not.Null, "角色预制体应静态配置涂色进度框。");
            var outline = visualRoot.Find("Outline").GetComponent<LineRenderer>();
            var fill = visualRoot.Find("Fill").GetComponent<LineRenderer>();
            Assert.That(outline.enabled, Is.True);
            Assert.That(outline.positionCount, Is.EqualTo(5));
            Assert.That(fill.enabled, Is.True);
            Assert.That(fill.positionCount, Is.GreaterThanOrEqualTo(2));
            Call(Character(0), "TickPaintProgress", 0.1f);
            Assert.That(model.Grid.OwnerAt(cell), Is.EqualTo(0));
            yield return null;
            Assert.That(outline.enabled, Is.False);
            Assert.That(fill.enabled, Is.False);
        }

        [UnityTest]
        public IEnumerator ReplayPaintProgress_ShowsIndependentNestedRectanglesAndClears()
        {
            match.GetType().GetField("<IsReplay>k__BackingField", Private).SetValue(match, true);
            var cell = new GridPosition(10, 10);
            Call(Character(0), "ApplyPaintProgressReplica", true, cell, (byte)25);
            Call(Character(1), "ApplyPaintProgressReplica", true, cell, (byte)75);
            yield return null;
            var firstOutline = Character(0).transform.Find("Paint Progress/Outline").GetComponent<LineRenderer>();
            var secondOutline = Character(1).transform.Find("Paint Progress/Outline").GetComponent<LineRenderer>();
            var firstFill = Character(0).transform.Find("Paint Progress/Fill").GetComponent<LineRenderer>();
            var secondFill = Character(1).transform.Find("Paint Progress/Fill").GetComponent<LineRenderer>();
            Assert.That(firstOutline.enabled, Is.True);
            Assert.That(secondOutline.enabled, Is.True);
            Assert.That(firstFill.positionCount, Is.EqualTo(3));
            Assert.That(secondFill.positionCount, Is.EqualTo(5));
            Assert.That(firstOutline.GetPosition(0).x, Is.LessThan(secondOutline.GetPosition(0).x));
            Call(Character(0), "ApplyPaintProgressReplica", false, cell, (byte)0);
            yield return null;
            Assert.That(firstOutline.enabled, Is.False);
            Assert.That(secondOutline.enabled, Is.True);
        }

        [UnityTest]
        public IEnumerator SinglePlayerVictory_OffersSpectatingAndFollowsNextAvailableParticipant()
        {
            var uiType = Type.GetType("EachOneCoin.Gameplay.ArenaGameUI, Assembly-CSharp", true);
            var ui = arena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren(uiType, true)).Single();
            var panel = (GameObject)uiType.GetField("singlePlayerVictoryPanel", Private).GetValue(ui);
            var spectate = (UnityEngine.UI.Button)uiType.GetField("victorySpectateButton", Private).GetValue(ui);
            for (int i = 0; i < model.CoinsToWin; i++) Assert.That(rules.TryCollectCoin(0, model.Participants[0].Spawn), Is.True);
            yield return null;
            Assert.That(panel.activeInHierarchy, Is.True);
            Assert.That((float)uiType.GetField("victoryExitRemaining", Private).GetValue(ui), Is.GreaterThan(0f));
            spectate.onClick.Invoke();
            Assert.That((int)Get(match, "CurrentViewSlot"), Is.EqualTo(1));
            uiType.GetField("victoryExitRemaining", Private).SetValue(ui, 0f);
            yield return null;
            Assert.That((bool)uiType.GetField("victoryExitRequested", Private).GetValue(ui), Is.False, "Spectating must cancel automatic exit.");
            spectate.onClick.Invoke();
            Assert.That((int)Get(match, "CurrentViewSlot"), Is.EqualTo(2));
            Assert.That(rules.Forfeit(2), Is.True);
            yield return null;
            Assert.That((int)Get(match, "CurrentViewSlot"), Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator SinglePlayerLoss_OffersSpectatingWithoutAutomaticExit()
        {
            var uiType = Type.GetType("EachOneCoin.Gameplay.ArenaGameUI, Assembly-CSharp", true);
            var ui = arena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren(uiType, true)).Single();
            var panel = (GameObject)uiType.GetField("singlePlayerVictoryPanel", Private).GetValue(ui);
            var spectate = (UnityEngine.UI.Button)uiType.GetField("victorySpectateButton", Private).GetValue(ui);
            var textType = Type.GetType("TMPro.TMP_Text, Unity.TextMeshPro", true);
            var exitText = (Component)uiType.GetField("victoryExitText", Private).GetValue(ui);
            while (model.Participants[0].Status == ParticipantStatus.Active)
                Assert.That(rules.TryObstacleContact(0), Is.True);
            Assert.That(model.Participants[0].Status, Is.EqualTo(ParticipantStatus.Lost));
            yield return null;
            Assert.That(panel.activeInHierarchy, Is.True);
            Assert.That((string)Get(panel.transform.Find("Title").GetComponent(textType), "text"), Does.Contain("失败"));
            Assert.That((string)Get(spectate.GetComponentInChildren(textType, true), "text"), Is.EqualTo("继续观战"));
            Assert.That((string)Get(exitText, "text"), Is.EqualTo("退出"));
            uiType.GetField("victoryExitRemaining", Private).SetValue(ui, 0f);
            yield return null;
            Assert.That((bool)uiType.GetField("victoryExitRequested", Private).GetValue(ui), Is.False);
            spectate.onClick.Invoke();
            Assert.That((int)Get(match, "CurrentViewSlot"), Is.EqualTo(1));
            Assert.That((string)Get(spectate.GetComponentInChildren(textType, true), "text"), Is.EqualTo("切换跟随视角"));
            for (int i = 1; i < model.Participants.Count; i++)
                if (model.Participants[i].IsParticipating) Assert.That(rules.Forfeit(i), Is.True);
            yield return null;
            yield return null;
            Assert.That(panel.activeInHierarchy, Is.False);
            Assert.That(((GameObject)uiType.GetField("resultPanel", Private).GetValue(ui)).activeInHierarchy, Is.True);
        }

        [UnityTest]
        public IEnumerator SinglePlayerVictory_MatchEndReplacesVictoryPanelWithFinalResult()
        {
            var uiType = Type.GetType("EachOneCoin.Gameplay.ArenaGameUI, Assembly-CSharp", true);
            var ui = arena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren(uiType, true)).Single();
            var panel = (GameObject)uiType.GetField("singlePlayerVictoryPanel", Private).GetValue(ui);
            var result = (GameObject)uiType.GetField("resultPanel", Private).GetValue(ui);
            for (int i = 0; i < model.CoinsToWin; i++) Assert.That(rules.TryCollectCoin(0, model.Participants[0].Spawn), Is.True);
            yield return null;
            Assert.That(panel.activeInHierarchy, Is.True);
            uiType.GetField("victoryExitRemaining", Private).SetValue(ui, 0f);
            rules.AdvanceTime(model.RemainingTime);
            yield return null;
            yield return null;
            Assert.That(panel.activeInHierarchy, Is.False);
            Assert.That(result.activeInHierarchy, Is.True);
            Assert.That((bool)uiType.GetField("victoryExitRequested", Private).GetValue(ui), Is.False);
        }

        [UnityTest]
        public IEnumerator SinglePlayerVictory_AllOtherParticipantsFinished_ShowsFinalResult()
        {
            var uiType = Type.GetType("EachOneCoin.Gameplay.ArenaGameUI, Assembly-CSharp", true);
            var ui = arena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren(uiType, true)).Single();
            var panel = (GameObject)uiType.GetField("singlePlayerVictoryPanel", Private).GetValue(ui);
            var result = (GameObject)uiType.GetField("resultPanel", Private).GetValue(ui);
            for (int i = 0; i < model.CoinsToWin; i++) Assert.That(rules.TryCollectCoin(0, model.Participants[0].Spawn), Is.True);
            yield return null;
            for (int i = 1; i < model.Participants.Count; i++)
                if (model.Participants[i].IsParticipating) Assert.That(rules.Forfeit(i), Is.True);
            Assert.That(model.Status, Is.EqualTo(MatchStatus.Finished));
            yield return null;
            yield return null;
            Assert.That(panel.activeInHierarchy, Is.False);
            Assert.That(result.activeInHierarchy, Is.True);
        }

        [UnityTest]
        public IEnumerator DefaultMap_BuildsTilesAndPreservesObstacleOverrides()
        {
            var world = arena.GetRootGameObjects().Single(r => r.name == "---World---").transform;
            var tiles = world.Find("Arena Models");
            Assert.That(tiles.childCount, Is.EqualTo(441));
            var floorMeshes = tiles.Cast<Transform>().Select(t => t.GetComponentInChildren<MeshFilter>().sharedMesh.name).ToArray();
            Assert.That(floorMeshes.Count(name => name == "PaperArenaMineGround"), Is.EqualTo(5));
            Assert.That(floorMeshes.Count(name => name == "PaperArenaGround"), Is.EqualTo(436));
            var boundary = world.Find("Arena Boundary");
            Assert.That(boundary.GetComponentsInChildren<MeshFilter>().Select(filter => filter.sharedMesh.name),
                Is.All.EqualTo("PaperArenaFence"));
            Assert.That(boundary.GetComponentsInChildren<MeshRenderer>().Select(renderer => renderer.sharedMaterial.name),
                Is.All.EqualTo("PaperArenaFence"));
            Assert.That(boundary.GetComponentsInChildren<BoxCollider>(), Has.Length.EqualTo(4));
            Assert.That(world.Find("Static Obstacles").childCount, Is.EqualTo(4));
            var moving = world.Find("Moving Obstacles");
            Assert.That(moving.childCount, Is.EqualTo(2));
            var patrolType = Type.GetType("LinearPatrolObstacle, Assembly-CSharp", true);
            var patrol = moving.Find("Moving Obstacle 02").GetComponent(patrolType);
            Assert.That((float)patrolType.GetField("speed", Private).GetValue(patrol), Is.EqualTo(1.2f).Within(0.001f));
            var trap = world.Find("Spike Traps/Spike Trap 02").GetComponent(Type.GetType("TimedSpikeTrap, Assembly-CSharp", true));
            yield return null;
            Assert.That((bool)trap.GetType().GetProperty("IsActive").GetValue(trap), Is.False);
        }

        [UnityTest]
        public IEnumerator Boundary_AnchorsFollowTileEdgesOnDefaultAndRectangularMaps()
        {
            var boundary = arena.GetRootGameObjects().Single(r => r.name == "---World---").transform.Find("Arena Boundary");
            void AssertBoundary(int width, int height)
            {
                var fences = boundary.Cast<Transform>().Where(t => t.GetComponent<MeshRenderer>() != null).ToArray();
                Assert.That(fences, Has.Length.EqualTo(2 * (width + height)));
                foreach (var fence in fences)
                {
                    Vector3 position = fence.position;
                    bool onXEdge = Mathf.Abs(Mathf.Abs(position.x) - width * 0.5f) < 0.001f;
                    bool onZEdge = Mathf.Abs(Mathf.Abs(position.z) - height * 0.5f) < 0.001f;
                    Assert.That(onXEdge || onZEdge, Is.True, $"Fence is not on an edge: {position}");
                    Assert.That(fence.GetComponent<MeshFilter>().sharedMesh.bounds.center.magnitude, Is.LessThan(0.001f));
                }
                Assert.That(boundary.Find("Boundary Collider 0").position.z, Is.EqualTo(-height * 0.5f).Within(0.001f));
                Assert.That(boundary.Find("Boundary Collider 1").position.z, Is.EqualTo(height * 0.5f).Within(0.001f));
                Assert.That(boundary.Find("Boundary Collider 2").position.x, Is.EqualTo(-width * 0.5f).Within(0.001f));
                Assert.That(boundary.Find("Boundary Collider 3").position.x, Is.EqualTo(width * 0.5f).Within(0.001f));
            }

            AssertBoundary(21, 21);
            Assert.That(boundary.Cast<Transform>().Where(t => t.GetComponent<MeshRenderer>() != null)
                .All(t => Mathf.Abs(t.position.y - 0.2f) < 0.001f), Is.True);
            var original = (ScriptableObject)match.GetType().GetField("mapDefinition", Private).GetValue(match);
            var custom = UnityEngine.Object.Instantiate(original);
            try
            {
                var type = custom.GetType();
                type.GetField("width", Private).SetValue(custom, 4);
                type.GetField("height", Private).SetValue(custom, 3);
                var cellsField = type.GetField("cells", Private);
                var cells = Array.CreateInstance(cellsField.FieldType.GetElementType(), 12);
                object elevated = cells.GetValue(0);
                elevated.GetType().GetField("height").SetValue(elevated, 1);
                cells.SetValue(elevated, 0);
                cellsField.SetValue(custom, cells);
                var builder = Type.GetType("EachOneCoin.Gameplay.ArenaMapBuilder, Assembly-CSharp", true);
                builder.GetMethod("ResizeBoundary").Invoke(null, new object[] { custom, arena });
                AssertBoundary(4, 3);
                float heightUnit = (float)type.GetProperty("HeightUnit").GetValue(custom);
                var southWest = boundary.Cast<Transform>().Single(t => t.GetComponent<MeshRenderer>() != null &&
                    Mathf.Abs(t.position.x + 1.5f) < 0.001f && Mathf.Abs(t.position.z + 1.5f) < 0.001f);
                Assert.That(southWest.position.y, Is.EqualTo(heightUnit + 0.2f).Within(0.001f));
            }
            finally { UnityEngine.Object.DestroyImmediate(custom); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Boundary_HoleEdgesFollowNearestSolidHeight_AndEmptyEdgesKeepTheirOwnHeight()
        {
#if UNITY_EDITOR
            var quarry = UnityEditor.AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Maps/OchreQuarryMap.asset");
            Assert.That(quarry, Is.Not.Null);
            var builder = Type.GetType("EachOneCoin.Gameplay.ArenaMapBuilder, Assembly-CSharp", true);
            var boundary = arena.GetRootGameObjects().Single(r => r.name == "---World---").transform.Find("Arena Boundary");
            var resize = builder.GetMethod("ResizeBoundary");
            resize.Invoke(null, new object[] { quarry, arena });
            var fences = boundary.Cast<Transform>().Where(t => t.GetComponent<MeshRenderer>() != null).ToArray();
            Assert.That(fences, Has.Length.EqualTo(84));
            foreach (var fence in fences)
                Assert.That(fence.position.y, Is.EqualTo(0.88f).Within(0.001f), $"Incorrect fence height at {fence.position}");

            var emptyEdge = UnityEngine.Object.Instantiate(quarry);
            try
            {
                var type = emptyEdge.GetType();
                var cells = (Array)type.GetField("cells", Private).GetValue(emptyEdge);
                var cellType = cells.GetType().GetElementType();
                var terrain = cellType.GetField("terrain");
                var height = cellType.GetField("height");
                for (int x = 0; x < 21; x++)
                {
                    object cell = cells.GetValue(x * 21);
                    terrain.SetValue(cell, Enum.Parse(terrain.FieldType, "Hole"));
                    height.SetValue(cell, 1);
                    cells.SetValue(cell, x * 21);
                }
                resize.Invoke(null, new object[] { emptyEdge, arena });
                var south = boundary.Cast<Transform>().Where(t => t.GetComponent<MeshRenderer>() != null && Mathf.Abs(t.position.z + 10.5f) < 0.001f).ToArray();
                Assert.That(south, Has.Length.EqualTo(21));
                foreach (var fence in south) Assert.That(fence.position.y, Is.EqualTo(0.54f).Within(0.001f));

                foreach (int x in new[] { 0, 20 })
                {
                    object cell = cells.GetValue(x * 21);
                    terrain.SetValue(cell, Enum.Parse(terrain.FieldType, "Ground"));
                    height.SetValue(cell, x == 0 ? 1 : 2);
                    cells.SetValue(cell, x * 21);
                }
                resize.Invoke(null, new object[] { emptyEdge, arena });
                south = boundary.Cast<Transform>().Where(t => t.GetComponent<MeshRenderer>() != null && Mathf.Abs(t.position.z + 10.5f) < 0.001f).OrderBy(t => t.position.x).ToArray();
                Assert.That(south[10].position.y, Is.EqualTo(0.54f).Within(0.001f), "Equal-distance ties use the lower edge index.");
                Assert.That(south[11].position.y, Is.EqualTo(0.88f).Within(0.001f), "A hole uses the closest solid edge cell.");
            }
            finally { UnityEngine.Object.DestroyImmediate(emptyEdge); }
#endif
            yield return null;
        }

        [UnityTest]
        public IEnumerator Fall_DropsOneCoinKeepsCameraHeightAndRespawnsAtCurrentMaximum()
        {
            var character = Character(0);
            var camera = character.GetComponentInChildren<Camera>(true);
            float cameraHeight = camera.transform.position.y;
            Assert.That(rules.TryCollectCoin(0, model.Participants[0].Spawn), Is.True);
            Assert.That(rules.TryCollectCoin(0, model.Participants[0].Spawn), Is.True);
            Assert.That(rules.TryObstacleContact(0), Is.True);
            var lastSafe = new GridPosition(2, 1);
            Assert.That((bool)Call(combat, "TryStartFall", 0, lastSafe), Is.True);
            Assert.That(model.Participants[0].Health, Is.Zero);
            Assert.That(model.Participants[0].Coins, Is.EqualTo(1));
            Assert.That(model.Participants[0].Status, Is.EqualTo(ParticipantStatus.Respawning));
            var coinsOnGround = new System.Collections.Generic.List<GridPosition>();
            Call(coins, "CopyActiveCoins", coinsOnGround);
            Assert.That(coinsOnGround.Count, Is.EqualTo(1));
            Assert.That(coinsOnGround.All(cell => model.Grid.Contains(cell) && !model.Grid.IsBlocked(cell)), Is.True);
            Call(combat, "Tick", 0.3f);
            yield return null;
            Assert.That(camera.transform.position.y, Is.EqualTo(cameraHeight).Within(0.001f));
            Assert.That(character.transform.Find("Root").localPosition.y, Is.LessThan(0f));
            Call(combat, "Tick", 0.4f);
            Call(combat, "Tick", 2f);
            Assert.That(model.Participants[0].Status, Is.EqualTo(ParticipantStatus.Active));
            Assert.That(model.Participants[0].Health, Is.EqualTo(2));
            Assert.That(character.transform.Find("Root").localPosition.y, Is.EqualTo(0f).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator HeightTerrain_AllowsRampAndStepButRejectsCliff()
        {
            var mapField = match.GetType().GetField("mapDefinition", Private);
            var original = (ScriptableObject)mapField.GetValue(match);
            var custom = UnityEngine.Object.Instantiate(original);
            try
            {
                var mapType = custom.GetType();
                var cellArray = (Array)mapType.GetField("cells", Private).GetValue(custom);
                var cellType = cellArray.GetType().GetElementType();
                var terrainField = cellType.GetField("terrain");
                var heightField = cellType.GetField("height");
                var directionField = cellType.GetField("direction");
                void SetCell(int x, int y, int terrain, int height, int direction = 0)
                {
                    int index = x * 21 + y;
                    object cell = cellArray.GetValue(index);
                    terrainField.SetValue(cell, Enum.ToObject(terrainField.FieldType, terrain));
                    heightField.SetValue(cell, height);
                    directionField.SetValue(cell, direction);
                    cellArray.SetValue(cell, index);
                }
                SetCell(11, 10, 4, 0, 1);
                SetCell(12, 10, 0, 1);
                SetCell(7, 7, 5, 1);
                SetCell(8, 7, 0, 1);
                mapField.SetValue(match, custom);
                Call(grid, "ConfigureMap", custom);
                var character = Character(0);
                Call(character, "Teleport", CellToWorld(new GridPosition(10, 10)));
                Physics.SyncTransforms();
                float baseY = character.transform.position.y;
                Call(character, "Move", Vector3.right);
                Assert.That(character.transform.position.y, Is.EqualTo(baseY + 0.125f).Within(0.02f));
                Call(character, "Move", Vector3.right);
                Assert.That(character.transform.position.y, Is.EqualTo(baseY + 0.25f).Within(0.02f));
                Call(character, "Teleport", CellToWorld(new GridPosition(6, 7)));
                Physics.SyncTransforms();
                Call(character, "Move", Vector3.right);
                Assert.That(character.transform.position.y, Is.EqualTo(baseY + 0.25f).Within(0.02f));
                Call(character, "Move", Vector3.right);
                Vector3 before = character.transform.position;
                Call(character, "Move", Vector3.right);
                Assert.That(character.transform.position.x - before.x, Is.LessThan(0.6f));
                yield return null;
            }
            finally
            {
                mapField.SetValue(match, original);
                Call(grid, "ConfigureMap", original);
                UnityEngine.Object.DestroyImmediate(custom);
            }
        }

        [UnityTest]
        public IEnumerator KnockbackIntoHole_DropsAtLastSafeCellWithoutPaintingPath()
        {
            var mapField = match.GetType().GetField("mapDefinition", Private);
            var original = (ScriptableObject)mapField.GetValue(match);
            var custom = UnityEngine.Object.Instantiate(original);
            try
            {
                var cells = (Array)custom.GetType().GetField("cells", Private).GetValue(custom);
                var cellType = cells.GetType().GetElementType();
                var terrainField = cellType.GetField("terrain");
                int index = 13 * 21 + 10;
                object hole = cells.GetValue(index);
                terrainField.SetValue(hole, Enum.ToObject(terrainField.FieldType, 1));
                cells.SetValue(hole, index);
                mapField.SetValue(match, custom);
                Call(grid, "ConfigureMap", custom);
                var character = Character(1);
                Call(character, "Teleport", CellToWorld(new GridPosition(10, 10)));
                Assert.That(rules.TryCollectCoin(1, model.Participants[1].Spawn), Is.True);
                Physics.SyncTransforms();
                Call(character, "StartAttackKnockback", Vector3.right * 4f, 0.4f);
                Call(character, "TickAttackKnockback", 0.4f);
                Assert.That(model.Participants[1].Status, Is.EqualTo(ParticipantStatus.Respawning));
                Assert.That(model.Grid.OwnerAt(new GridPosition(11, 10)), Is.Null);
                var dropped = new System.Collections.Generic.List<GridPosition>();
                Call(coins, "CopyActiveCoins", dropped);
                Assert.That(dropped, Has.Count.EqualTo(1));
                Assert.That(dropped[0], Is.EqualTo(new GridPosition(12, 10)));
                yield return null;
            }
            finally
            {
                mapField.SetValue(match, original);
                Call(grid, "ConfigureMap", original);
                UnityEngine.Object.DestroyImmediate(custom);
            }
        }

        [UnityTest]
        public IEnumerator NetworkHost_FallDropsOnSafeCellAndRespawns()
        {
            var root = new GameObject("network-fall-test");
            root.SetActive(false);
            var server = Type.GetType("Mirror.NetworkServer, Mirror", true);
            var active = server.GetProperty("active", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(active.GetValue(null), Is.EqualTo(false));
            try
            {
                var controllerType = Type.GetType("EachOneCoin.Networking.NetworkMatchController, Assembly-CSharp", true);
                var managerType = Type.GetType("EachOneCoin.Networking.LanNetworkManager, Assembly-CSharp", true);
                var net = root.AddComponent(controllerType);
                var manager = root.AddComponent(managerType);
                controllerType.GetField("match", Private).SetValue(net, match);
                controllerType.GetField("network", Private).SetValue(net, manager);
                controllerType.GetField("started", Private).SetValue(net, true);
                controllerType.GetField("visible", Private).SetValue(net, (byte)15);
                match.GetType().GetField("<IsNetworkMovementTest>k__BackingField", Private).SetValue(match, true);
                match.GetType().GetField("<NetworkController>k__BackingField", Private).SetValue(match, net);
                Assert.That(rules.TryCollectCoin(1, model.Participants[1].Spawn), Is.True);
                active.SetValue(null, true);
                var safe = new GridPosition(10, 10);
                Assert.That((bool)Call(combat, "TryStartFall", 1, safe), Is.True);
                Assert.That(model.Participants[1].Status, Is.EqualTo(ParticipantStatus.Respawning));
                Assert.That((bool)Call(combat, "IsFalling", 1), Is.True);
                var dropped = new System.Collections.Generic.List<GridPosition>();
                Call(coins, "CopyActiveCoins", dropped);
                Assert.That(dropped, Does.Contain(safe));
                Call(combat, "Tick", 3f);
                Assert.That(model.Participants[1].Status, Is.EqualTo(ParticipantStatus.Active));
                Assert.That((bool)Call(combat, "IsHoleKnockout", 1), Is.False);
            }
            finally
            {
                active.SetValue(null, false);
                match.GetType().GetField("<IsNetworkMovementTest>k__BackingField", Private).SetValue(match, false);
                match.GetType().GetField("<NetworkController>k__BackingField", Private).SetValue(match, null);
                UnityEngine.Object.DestroyImmediate(root);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator NetworkClient_CannotAuthoritativelyStartFall()
        {
            var original = match.GetType().GetField("<IsNetworkMovementTest>k__BackingField", Private).GetValue(match);
            try
            {
                match.GetType().GetField("<IsNetworkMovementTest>k__BackingField", Private).SetValue(match, true);
                Assert.That((bool)Call(combat, "TryStartFall", 1, new GridPosition(10, 10)), Is.False);
                Assert.That(model.Participants[1].Status, Is.EqualTo(ParticipantStatus.Active));
                Assert.That((bool)Call(combat, "IsFalling", 1), Is.False);
            }
            finally { match.GetType().GetField("<IsNetworkMovementTest>k__BackingField", Private).SetValue(match, original); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator GroundShadows_FollowAndRespectOwnerLifetime()
        {
            var character = Character(0);
            var shadow = character.transform.parent.Find("Ground Shadow");
            Assert.That(shadow, Is.Not.Null);
            Call(character, "Teleport", CellToWorld(new GridPosition(10, 2)));
            yield return null;
            Assert.That(Vector2.Distance(new Vector2(shadow.position.x, shadow.position.z),
                new Vector2(character.transform.position.x, character.transform.position.z)), Is.LessThan(0.01f));
            Call(character, "SetActiveState", false);
            Assert.That(shadow.gameObject.activeSelf, Is.False);
            Call(character, "SetActiveState", true);
            Assert.That(shadow.gameObject.activeSelf, Is.True);

            Call(coins, "AdvanceMatch", 5f);
            yield return null;
            var coin = coinRoot.Cast<Transform>().FirstOrDefault(t => t.name == "Mine Coin");
            Assert.That(coin, Is.Not.Null);
            var shadowType = Type.GetType("EachOneCoin.Gameplay.GroundShadow, Assembly-CSharp", true);
            var component = coin.GetComponent(shadowType);
            Assert.That(component, Is.Not.Null);
            var coinShadow = (Transform)shadowType.GetField("shadow", Private).GetValue(component);
            Assert.That(coinShadow, Is.Not.Null);
            var rotation = coinShadow.rotation;
            coin.Rotate(Vector3.up, 90f, Space.World);
            yield return null;
            Assert.That(Quaternion.Angle(rotation, coinShadow.rotation), Is.LessThan(0.01f));
            UnityEngine.Object.Destroy(coin.gameObject);
            yield return null;
            yield return null;
            Assert.That(coinShadow == null, Is.True);
        }

        [UnityTest]
        public IEnumerator Aim_PauseCancelsAndHidesIndicator()
        {
            var character = Character(0);
            Call(character, "SetAttackAim", true, Vector3.forward, 1.1f, 100f, 0f);
            match.GetType().GetField("aiming", Private).SetValue(match, true);
            var visual = character.GetType().GetField("attackVisual", Private).GetValue(character);
            var aim = (Transform)visual.GetType().GetField("aim", Private).GetValue(visual);
            Assert.That(aim.gameObject.activeSelf, Is.True);
            Call(match, "Pause");
            try
            {
                Assert.That(match.GetType().GetField("aiming", Private).GetValue(match), Is.EqualTo(false));
                Assert.That(aim.gameObject.activeSelf, Is.False);
            }
            finally { Call(match, "Resume"); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator RemoteAim_InterpolatesAcrossZeroAndStopsImmediately()
        {
            var root = new GameObject("remote-aim-smoothing-test");
            root.SetActive(false);
            try
            {
                var type = Type.GetType("EachOneCoin.Networking.NetworkMatchController, Assembly-CSharp", true);
                var visualType = Type.GetType("EachOneCoin.Gameplay.AttackVisual, Assembly-CSharp", true);
                var net = root.AddComponent(type);
                type.GetField("match", Private).SetValue(net, match);
                var setTarget = type.GetMethod("SetRemoteAimTarget", Private);
                var tick = type.GetMethod("TickRemoteAimVisuals", Private);
                Vector3 before = Quaternion.Euler(0f, 350f, 0f) * Vector3.forward;
                Vector3 after = Quaternion.Euler(0f, 10f, 0f) * Vector3.forward;
                setTarget.Invoke(net, new object[] { 1, true, before, 0.1f });
                setTarget.Invoke(net, new object[] { 1, true, after, 0.9f });
                tick.Invoke(net, new object[] { 0.05f });
                var states = (Array)type.GetField("remoteAimVisuals", Private).GetValue(net);
                object state = states.GetValue(1);
                float yaw = (float)state.GetType().GetField("yaw").GetValue(state);
                float charge = (float)state.GetType().GetField("charge").GetValue(state);
                Assert.That(Mathf.DeltaAngle(350f, yaw), Is.GreaterThan(0f).And.LessThan(20f), "Rotation must follow the short arc across zero.");
                Assert.That(charge, Is.GreaterThan(0.1f).And.LessThan(0.9f));
                Vector3 reversal = Quaternion.Euler(0f, yaw + 179f, 0f) * Vector3.forward;
                setTarget.Invoke(net, new object[] { 1, true, reversal, 0.9f });
                tick.Invoke(net, new object[] { 0.05f });
                object reversedState = states.GetValue(1);
                float reversedYaw = (float)reversedState.GetType().GetField("yaw").GetValue(reversedState);
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(yaw, reversedYaw)), Is.GreaterThan(0f).And.LessThan(179f), "Large reversals must interpolate rather than jump.");
                var visual = Character(1).GetComponent(visualType);
                var aim = (Transform)visualType.GetField("aim", Private).GetValue(visual);
                Assert.That(aim.gameObject.activeSelf, Is.True);
                setTarget.Invoke(net, new object[] { 1, false, Vector3.zero, 0f });
                Assert.That(aim.gameObject.activeSelf, Is.False, "Release or cancellation must hide immediately.");
                tick.Invoke(net, new object[] { 0.05f });
                Assert.That(aim.gameObject.activeSelf, Is.False, "A later tick must not resurrect stale aim.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator ClientKnockout_FirstReplicaSnapshotEnablesGrayAndRespawnClearsIt()
        {
            var root = new GameObject("client-knockout-test");
            root.SetActive(false);
            try
            {
                var controllerType = Type.GetType("EachOneCoin.Networking.NetworkMatchController, Assembly-CSharp", true);
                var managerType = Type.GetType("EachOneCoin.Networking.LanNetworkManager, Assembly-CSharp", true);
                var messageType = Type.GetType("EachOneCoin.Networking.CombatStateMessage, Assembly-CSharp", true);
                var participantType = Type.GetType("EachOneCoin.Networking.CombatParticipant, Assembly-CSharp", true);
                var net = root.AddComponent(controllerType);
                var manager = root.AddComponent(managerType);
                var roomType = Type.GetType("EachOneCoin.Networking.RoomSnapshot, Assembly-CSharp", true);
                var room = Activator.CreateInstance(roomType);
                roomType.GetField("ownSlot").SetValue(room, (byte)1);
                managerType.GetProperty("Snapshot").SetValue(manager, room);
                managerType.GetProperty("HasSnapshot").SetValue(manager, true);
                controllerType.GetField("match", Private).SetValue(net, match);
                controllerType.GetField("network", Private).SetValue(net, manager);
                controllerType.GetField("started", Private).SetValue(net, true);
                controllerType.GetField("humans", Private).SetValue(net, (byte)3);
                controllerType.GetField("visible", Private).SetValue(net, (byte)15);
                match.GetType().GetField("<IsNetworkMovementTest>k__BackingField", Private).SetValue(match, true);
                match.GetType().GetField("<NetworkController>k__BackingField", Private).SetValue(match, net);
                Call(match, "SetViewTarget", 1);
                var followType = Type.GetType("EachOneCoin.Gameplay.KnockoutCameraFollow, Assembly-CSharp", true);
                var localFollow = Character(1).GetComponentInChildren(followType, true);
                Assert.That(localFollow, Is.Not.Null);
                Assert.That(model.Participants[1].Status, Is.EqualTo(ParticipantStatus.Active), "Local model remains active in this replica scenario.");
                var grayTarget = match.GetType().GetField("grayTarget", Private);
                var tick = match.GetType().GetMethod("TickKnockoutGray", Private);
                grayTarget.SetValue(match, 1f);
                tick.Invoke(match, null);
                Assert.That((float)grayTarget.GetValue(match), Is.EqualTo(1f), "Unknown replica status must not clear gray from the local model.");
                grayTarget.SetValue(match, 0f);
                object Participant(ParticipantStatus status)
                {
                    var value = Activator.CreateInstance(participantType);
                    participantType.GetField("status").SetValue(value, (byte)status);
                    participantType.GetField("health").SetValue(value, status == ParticipantStatus.Active ? 3 : 0);
                    participantType.GetField("maxHealth").SetValue(value, 3);
                    return value;
                }
                var message = Activator.CreateInstance(messageType);
                messageType.GetField("sequence").SetValue(message, 1u);
                messageType.GetField("serverTime").SetValue(message, 1d);
                for (int i = 0; i < 4; i++) messageType.GetField("p" + i).SetValue(message, Participant(i == 1 ? ParticipantStatus.Respawning : ParticipantStatus.Active));
                var falling = messageType.GetField("p1").GetValue(message);
                participantType.GetField("holeKnockout").SetValue(falling, true);
                participantType.GetField("falling").SetValue(falling, true);
                participantType.GetField("fallProgress").SetValue(falling, (byte)50);
                messageType.GetField("p1").SetValue(message, falling);
                controllerType.GetMethod("ReceiveCombatState").Invoke(net, new[] { message });
                Assert.That(Character(1).GetComponent<CharacterController>().enabled, Is.False, "Falling replicas must not simulate movement.");
                var characterVisual = (Transform)Character(1).GetType().GetField("visual", Private).GetValue(Character(1));
                var rest = (Vector3)Character(1).GetType().GetField("visualRestPosition", Private).GetValue(Character(1));
                Assert.That(characterVisual.localPosition.y, Is.EqualTo(rest.y - 1f).Within(0.01f));
                Assert.That((float)grayTarget.GetValue(match), Is.EqualTo(1f), "A first snapshot received while dead must enable gray.");
                Assert.That(match.GetType().GetField("activeKnockoutCamera", Private).GetValue(match), Is.SameAs(localFollow), "Non-host must follow using its own active camera.");
                tick.Invoke(match, null);
                Assert.That((float)grayTarget.GetValue(match), Is.EqualTo(1f), "Stale local model must not clear replica gray.");
                yield return null;
                tick.Invoke(match, null);
                Assert.That((float)Get(match, "KnockoutGrayWeight"), Is.GreaterThan(0f));
                Call(match, "SetViewTarget", 0);
                Assert.That((float)grayTarget.GetValue(match), Is.Zero, "Switching to a spectator target must clear the old gray view.");
                Assert.That(Character(0).GetComponentInChildren<Camera>(true).gameObject.activeSelf, Is.True);
                Assert.That(Character(1).GetComponentInChildren<Camera>(true).gameObject.activeSelf, Is.False);
                Call(match, "SetViewTarget", 1);
                Call(match, "SyncKnockoutViewFromReplica", 1, true);
                Assert.That((float)grayTarget.GetValue(match), Is.EqualTo(1f));
                messageType.GetField("sequence").SetValue(message, 2u);
                messageType.GetField("serverTime").SetValue(message, 2d);
                messageType.GetField("p1").SetValue(message, Participant(ParticipantStatus.Active));
                float weightBeforeRespawn = (float)Get(match, "KnockoutGrayWeight");
                controllerType.GetMethod("ReceiveCombatState").Invoke(net, new[] { message });
                Assert.That((float)grayTarget.GetValue(match), Is.Zero, "Server respawn must clear gray target.");
                Assert.That(Character(1).GetComponent<CharacterController>().enabled, Is.True, "Respawn restores the controller after falling.");
                Assert.That(characterVisual.localPosition.y, Is.EqualTo(rest.y).Within(0.01f));
                yield return null;
                tick.Invoke(match, null);
                Assert.That((float)Get(match, "KnockoutGrayWeight"), Is.LessThan(weightBeforeRespawn), "Gray should fade out after respawn.");
            }
            finally
            {
                match.GetType().GetField("<IsNetworkMovementTest>k__BackingField", Private).SetValue(match, false);
                match.GetType().GetField("<NetworkController>k__BackingField", Private).SetValue(match, null);
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [UnityTest]
        public IEnumerator HumanAim_ServerValidatesSequenceShowsChargeAndClearsStaleState()
        {
            var root = new GameObject("human-aim-server-test");
            root.SetActive(false);
            var server = Type.GetType("Mirror.NetworkServer, Mirror", true);
            var active = server.GetProperty("active", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(active.GetValue(null), Is.EqualTo(false));
            try
            {
                var controllerType = Type.GetType("EachOneCoin.Networking.NetworkMatchController, Assembly-CSharp", true);
                var managerType = Type.GetType("EachOneCoin.Networking.LanNetworkManager, Assembly-CSharp", true);
                var inputType = Type.GetType("EachOneCoin.Networking.HumanAimInput, Assembly-CSharp", true);
                var visualType = Type.GetType("EachOneCoin.Gameplay.AttackVisual, Assembly-CSharp", true);
                var net = root.AddComponent(controllerType);
                var manager = root.AddComponent(managerType);
                controllerType.GetField("match", Private).SetValue(net, match);
                controllerType.GetField("network", Private).SetValue(net, manager);
                controllerType.GetField("started", Private).SetValue(net, true);
                controllerType.GetField("humans", Private).SetValue(net, (byte)3);
                controllerType.GetField("connectedHumans", Private).SetValue(net, (byte)3);
                controllerType.GetField("visible", Private).SetValue(net, (byte)15);
                var input = Activator.CreateInstance(inputType);
                inputType.GetField("sequence").SetValue(input, 1u);
                inputType.GetField("aiming").SetValue(input, true);
                inputType.GetField("direction").SetValue(input, Vector3.right);
                inputType.GetField("charge").SetValue(input, (byte)40);
                active.SetValue(null, true);
                var receive = controllerType.GetMethod("ReceiveHumanAim");
                receive.Invoke(net, new[] { (object)1, input });
                var flags = (bool[])controllerType.GetField("humanAimActive", Private).GetValue(net);
                var charges = (byte[])controllerType.GetField("humanAimCharge", Private).GetValue(net);
                Assert.That(flags[1], Is.True);
                Assert.That(charges[1], Is.EqualTo(40));
                var visual = Character(1).GetComponent(visualType);
                var aim = (Transform)visualType.GetField("aim", Private).GetValue(visual);
                Assert.That(aim.gameObject.activeSelf, Is.True, "Host must see a remote player's windup.");
                inputType.GetField("charge").SetValue(input, (byte)99);
                receive.Invoke(net, new[] { (object)1, input });
                Assert.That(charges[1], Is.EqualTo(40), "Stale sequence must not overwrite state.");
                var captured = controllerType.GetMethod("CaptureCombatParticipant", Private).Invoke(net, new object[] { 1 });
                Assert.That(captured.GetType().GetField("humanAiming").GetValue(captured), Is.EqualTo(true));
                Assert.That(captured.GetType().GetField("humanAimCharge").GetValue(captured), Is.EqualTo((byte)40));
                inputType.GetField("sequence").SetValue(input, 2u);
                inputType.GetField("aiming").SetValue(input, false);
                inputType.GetField("direction").SetValue(input, Vector3.zero);
                inputType.GetField("charge").SetValue(input, (byte)0);
                receive.Invoke(net, new[] { (object)1, input });
                Assert.That(flags[1], Is.False, "Release must clear the server state.");
                Assert.That(aim.gameObject.activeSelf, Is.False);
                inputType.GetField("sequence").SetValue(input, 3u);
                inputType.GetField("aiming").SetValue(input, true);
                inputType.GetField("direction").SetValue(input, Vector3.right);
                receive.Invoke(net, new[] { (object)1, input });
                Assert.That(controllerType.GetMethod("PruneHumanAims", Private).Invoke(net, new object[] { Time.unscaledTime + 1f }), Is.EqualTo(true));
                Assert.That(flags[1], Is.False);
                Assert.That(aim.gameObject.activeSelf, Is.False);
                inputType.GetField("sequence").SetValue(input, 4u);
                receive.Invoke(net, new[] { (object)1, input });
                Assert.That(flags[1], Is.True);
                controllerType.GetMethod("SuspendPlayer").Invoke(net, new object[] { 1 });
                Assert.That(flags[1], Is.False, "Disconnect must clear visible windup.");
                controllerType.GetMethod("RestorePlayer").Invoke(net, new object[] { 1 });
                inputType.GetField("sequence").SetValue(input, 1u);
                receive.Invoke(net, new[] { (object)1, input });
                Assert.That(flags[1], Is.True, "Reconnected input starts with a fresh server sequence.");
            }
            finally { active.SetValue(null, false); UnityEngine.Object.DestroyImmediate(root); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator AttackSectors_FollowRampAndPresentationOffsetIncludingScaledCharge()
        {
            var mapField = grid.GetType().GetField("map", Private);
            var originalMap = (ScriptableObject)mapField.GetValue(grid);
            Assert.That(originalMap, Is.Not.Null);
            var testMap = UnityEngine.Object.Instantiate(originalMap);
            var cells = (Array)testMap.GetType().GetProperty("Cells").GetValue(testMap);
            var cellType = cells.GetType().GetElementType();
            var terrain = cellType.GetField("terrain");
            var height = cellType.GetField("height");
            var direction = cellType.GetField("direction");
            for (int i = 0; i < cells.Length; i++)
            {
                object cell = cells.GetValue(i);
                terrain.SetValue(cell, Enum.Parse(terrain.FieldType, "Ramp"));
                height.SetValue(cell, 1);
                direction.SetValue(cell, 0);
                cells.SetValue(cell, i);
            }
            var character = Character(0);
            var visualType = Type.GetType("EachOneCoin.Gameplay.AttackVisual, Assembly-CSharp", true);
            var visual = character.GetComponent(visualType);
            var offsetField = character.GetType().GetField("networkPresentationOffset", Private);
            var originalPosition = character.transform.position;
            var originalOffset = (Vector3)offsetField.GetValue(character);
            try
            {
                Call(grid, "ConfigureMap", testMap);
                character.transform.position = new Vector3(0f, 1f, 0f);
                offsetField.SetValue(character, new Vector3(0.2f, 0f, 0.15f));
                Call(character, "SetAttackAim", true, Vector3.forward, 1.5f, 100f, 0.5f);
                void AssertSector(string field, float offset)
                {
                    var sector = (Transform)visualType.GetField(field, Private).GetValue(visual);
                    Assert.That(sector.gameObject.activeSelf, Is.True, field);
                    Assert.That(sector.position.x, Is.EqualTo(0.2f).Within(0.0001f));
                    Assert.That(sector.position.z, Is.EqualTo(0.15f).Within(0.0001f));
                    foreach (var vertex in sector.GetComponent<MeshFilter>().sharedMesh.vertices)
                    {
                        Vector3 world = sector.TransformPoint(vertex);
                        float surface = (float)Call(grid, "SurfaceHeightAt", world);
                        Assert.That(world.y, Is.EqualTo(surface + offset).Within(0.0001f), field);
                    }
                }
                AssertSector("aim", 0.06f);
                AssertSector("chargeFill", 0.065f);
                var aimSector = (Transform)visualType.GetField("aim", Private).GetValue(visual);
                float minimumZ = aimSector.GetComponent<MeshFilter>().sharedMesh.vertices.Min(v => aimSector.TransformPoint(v).z);
                Assert.That(minimumZ, Is.EqualTo(0.15f - 0.7f).Within(0.01f), "The aim mesh must show the close radius behind the attacker.");
                Call(character, "PlayAttack", Vector3.forward, 1.5f, 100f, 0.5f);
                AssertSector("swing", 0.07f);
            }
            finally
            {
                Call(grid, "ConfigureMap", originalMap);
                offsetField.SetValue(character, originalOffset);
                character.transform.position = originalPosition;
                UnityEngine.Object.DestroyImmediate(testMap);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator HumanAim_ReplicaShowsOtherPlayerAndNpcButDoesNotOverwriteOwner()
        {
            var root = new GameObject("human-aim-replica-test");
            root.SetActive(false);
            try
            {
                var controllerType = Type.GetType("EachOneCoin.Networking.NetworkMatchController, Assembly-CSharp", true);
                var managerType = Type.GetType("EachOneCoin.Networking.LanNetworkManager, Assembly-CSharp", true);
                var messageType = Type.GetType("EachOneCoin.Networking.CombatStateMessage, Assembly-CSharp", true);
                var participantType = Type.GetType("EachOneCoin.Networking.CombatParticipant, Assembly-CSharp", true);
                var visualType = Type.GetType("EachOneCoin.Gameplay.AttackVisual, Assembly-CSharp", true);
                var net = root.AddComponent(controllerType);
                var manager = root.AddComponent(managerType);
                controllerType.GetField("match", Private).SetValue(net, match);
                controllerType.GetField("network", Private).SetValue(net, manager);
                controllerType.GetField("started", Private).SetValue(net, true);
                controllerType.GetField("humans", Private).SetValue(net, (byte)3);
                controllerType.GetField("visible", Private).SetValue(net, (byte)15);
                Call(Character(0), "SetAttackAim", true, Vector3.forward, 2f, 100f, 0.2f);
                object Participant(bool human, bool npc)
                {
                    var value = Activator.CreateInstance(participantType);
                    participantType.GetField("status").SetValue(value, (byte)ParticipantStatus.Active);
                    participantType.GetField("humanAiming").SetValue(value, human);
                    participantType.GetField("humanAimDirection").SetValue(value, human ? Vector3.right : Vector3.zero);
                    participantType.GetField("humanAimCharge").SetValue(value, human ? (byte)60 : (byte)0);
                    participantType.GetField("npcWindup").SetValue(value, npc);
                    participantType.GetField("npcWindupDirection").SetValue(value, npc ? Vector3.forward : Vector3.zero);
                    participantType.GetField("npcWindupCharge").SetValue(value, npc ? (byte)50 : (byte)0);
                    return value;
                }
                var message = Activator.CreateInstance(messageType);
                messageType.GetField("sequence").SetValue(message, 1u);
                messageType.GetField("serverTime").SetValue(message, 1d);
                messageType.GetField("p0").SetValue(message, Participant(false, false));
                messageType.GetField("p1").SetValue(message, Participant(true, false));
                messageType.GetField("p2").SetValue(message, Participant(false, true));
                messageType.GetField("p3").SetValue(message, Participant(false, false));
                controllerType.GetMethod("ReceiveCombatState").Invoke(net, new[] { message });
                for (int i = 0; i < 3; i++)
                {
                    var visual = Character(i).GetComponent(visualType);
                    var aim = (Transform)visualType.GetField("aim", Private).GetValue(visual);
                    Assert.That(aim.gameObject.activeSelf, Is.True, i == 0 ? "Owner aim must not be overwritten." : "Remote human and NPC windups must be visible.");
                }
                messageType.GetField("sequence").SetValue(message, 2u);
                messageType.GetField("serverTime").SetValue(message, 2d);
                messageType.GetField("p1").SetValue(message, Participant(false, false));
                controllerType.GetMethod("ReceiveCombatState").Invoke(net, new[] { message });
                var remoteAim = (Transform)visualType.GetField("aim", Private).GetValue(Character(1).GetComponent(visualType));
                Assert.That(remoteAim.gameObject.activeSelf, Is.False, "Remote release must hide the windup.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator NetworkAttack_PredictedEventIsNotReplayed_AndRemoteEventStillPlays()
        {
            var root = new GameObject("attack-prediction-test");
            root.SetActive(false);
            try
            {
                var controllerType = Type.GetType("EachOneCoin.Networking.NetworkMatchController, Assembly-CSharp", true);
                var managerType = Type.GetType("EachOneCoin.Networking.LanNetworkManager, Assembly-CSharp", true);
                var eventType = Type.GetType("EachOneCoin.Networking.AttackEvent, Assembly-CSharp", true);
                var responseType = Type.GetType("EachOneCoin.Networking.AttackResponse, Assembly-CSharp", true);
                var attackVisualType = Type.GetType("EachOneCoin.Gameplay.AttackVisual, Assembly-CSharp", true);
                var net = root.AddComponent(controllerType);
                var manager = root.AddComponent(managerType);
                controllerType.GetField("network", Private).SetValue(net, manager);
                controllerType.GetField("match", Private).SetValue(net, match);
                var tracker = controllerType.GetField("predictedAttacks", Private).GetValue(net);
                tracker.GetType().GetMethod("TryPredict").Invoke(tracker, new object[] { 1u });
                var local = Character(0);
                Call(local, "PlayAttack", Vector3.right, 2f, 90f, 0.5f);
                var localVisual = local.GetComponent(attackVisualType);
                var remaining = attackVisualType.GetField("swingRemaining", Private);
                remaining.SetValue(localVisual, 0.05f);
                var attackEvent = Activator.CreateInstance(eventType);
                eventType.GetField("slot").SetValue(attackEvent, (byte)0);
                eventType.GetField("requestSequence").SetValue(attackEvent, 1u);
                eventType.GetField("direction").SetValue(attackEvent, Vector3.right);
                eventType.GetField("charge").SetValue(attackEvent, 0.5f);
                controllerType.GetMethod("ReceiveAttackEvent").Invoke(net, new[] { attackEvent });
                controllerType.GetMethod("ReceiveAttackEvent").Invoke(net, new[] { attackEvent });
                Assert.That((float)remaining.GetValue(localVisual), Is.EqualTo(0.05f).Within(0.0001f));
                tracker.GetType().GetMethod("TryPredict").Invoke(tracker, new object[] { 2u });
                var rejected = Activator.CreateInstance(responseType);
                responseType.GetField("sequence").SetValue(rejected, 2u);
                responseType.GetField("accepted").SetValue(rejected, false);
                controllerType.GetMethod("ReceiveAttackResponse").Invoke(net, new[] { rejected });
                eventType.GetField("slot").SetValue(attackEvent, (byte)1);
                eventType.GetField("requestSequence").SetValue(attackEvent, 0u);
                var remoteVisual = Character(1).GetComponent(attackVisualType);
                remaining.SetValue(remoteVisual, 0f);
                controllerType.GetMethod("ReceiveAttackEvent").Invoke(net, new[] { attackEvent });
                Assert.That((float)remaining.GetValue(remoteVisual), Is.GreaterThan(0f), "Uncorrelated remote/NPC events must play.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator AttackDiagnostics_RecordsCorrelatedClientAndServerTargetOnlyWhenEnabled()
        {
            var root = new GameObject("attack-diagnostics-test");
            root.SetActive(false);
            var captured = new System.Collections.Generic.List<string>();
            Application.LogCallback callback = (condition, trace, type) => { if (condition.StartsWith("[LAN Attack]")) captured.Add(condition); };
            Application.logMessageReceived += callback;
            try
            {
                var controllerType = Type.GetType("EachOneCoin.Networking.NetworkMatchController, Assembly-CSharp", true);
                var managerType = Type.GetType("EachOneCoin.Networking.LanNetworkManager, Assembly-CSharp", true);
                var net = root.AddComponent(controllerType);
                var manager = root.AddComponent(managerType);
                controllerType.GetField("network", Private).SetValue(net, manager);
                controllerType.GetField("match", Private).SetValue(net, match);
                var serverLog = controllerType.GetMethod("LogServerAttackTarget");
                object[] serverArgs = { 0, 7u, 1, Vector3.zero, Vector3.right, Vector3.right, "light_hit_no_damage" };
                serverLog.Invoke(net, serverArgs);
                Assert.That(captured, Is.Empty);
                controllerType.GetField("attackDiagnostics", Private).SetValue(net, true);
                controllerType.GetMethod("LogClientAttack", Private).Invoke(net, new object[] { 0, 7u, Vector3.right, 0.5f });
                serverLog.Invoke(net, serverArgs);
                Assert.That(captured.Exists(s => s.Contains("side=client phase=release") && s.Contains("seq=7")), Is.True);
                Assert.That(captured.Exists(s => s.Contains("side=client phase=target") && s.Contains("target=1")), Is.True);
                Assert.That(captured.Exists(s => s.Contains("side=server phase=target") && s.Contains("seq=7") && s.Contains("outcome=light_hit_no_damage")), Is.True);
            }
            finally { Application.logMessageReceived -= callback; UnityEngine.Object.DestroyImmediate(root); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator NetworkSwing_CooldownRejectsSecondRequestWithoutApplyingMoreDamage()
        {
            Call(Character(0), "Teleport", CellToWorld(new GridPosition(10, 2)));
            Call(Character(1), "Teleport", CellToWorld(new GridPosition(11, 2)));
            Physics.SyncTransforms();
            var swing = combat.GetType().GetMethod("TryNetworkSwing");
            Assert.That(swing.Invoke(combat, new object[] { 0, Vector3.right, 1f, 1u }), Is.EqualTo(true));
            int healthAfterFirst = model.Participants[1].Health;
            Assert.That(swing.Invoke(combat, new object[] { 0, Vector3.right, 1f, 2u }), Is.EqualTo(false));
            Assert.That(Call(combat, "AttackUnavailableReason", 0), Is.EqualTo("cooldown"));
            Assert.That(model.Participants[1].Health, Is.EqualTo(healthAfterFirst));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Attack_SectorHitsAllTargetsInsideButNotBehind()
        {
            var origin = CellToWorld(new GridPosition(10, 2));
            Call(Character(0), "Teleport", origin);
            Call(Character(1), "Teleport", origin + Quaternion.Euler(0f, 30f, 0f) * Vector3.right * 0.9f);
            Call(Character(2), "Teleport", origin + Quaternion.Euler(0f, -30f, 0f) * Vector3.right * 0.9f);
            Call(Character(3), "Teleport", origin + Vector3.left * 0.9f);
            Physics.SyncTransforms();
            Call(combat, "Attack", 0, Vector3.right);
            Assert.That(model.Participants[1].Health, Is.EqualTo(2));
            Assert.That(model.Participants[2].Health, Is.EqualTo(2));
            Assert.That(model.Participants[3].Health, Is.EqualTo(3));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Attack_CloseCircleHitsBehindAndDoesNotDoubleHitInSector()
        {
            var origin = CellToWorld(new GridPosition(10, 2));
            Call(Character(0), "Teleport", origin);
            Call(Character(1), "Teleport", origin + Vector3.left * 0.6f);
            Call(Character(2), "Teleport", origin + Vector3.right * 0.6f);
            Call(Character(3), "Teleport", origin + Vector3.left * 0.9f);
            Physics.SyncTransforms();
            Call(combat, "Attack", 0, Vector3.right);
            Assert.That(model.Participants[1].Health, Is.EqualTo(2), "Close targets behind the attacker are hit.");
            Assert.That(model.Participants[2].Health, Is.EqualTo(2), "Overlapping circle and sector hit only once.");
            Assert.That(model.Participants[3].Health, Is.EqualTo(3), "Targets outside both shapes are not hit.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Attack_WallBlocksLightAndFullSwingsIncludingCloseRadius()
        {
            var origin = CellToWorld(new GridPosition(10, 2));
            var attacker = Character(0);
            var target = Character(1);
            Call(attacker, "Teleport", origin);
            Call(target, "Teleport", origin + Vector3.right * 0.6f);
            var wall = new GameObject("Attack test wall");
            wall.AddComponent(Type.GetType("EachOneCoin.Gameplay.ArenaWall, Assembly-CSharp", true));
            var collider = wall.AddComponent<BoxCollider>();
            collider.size = new Vector3(0.05f, 0.4f, 1f);
            wall.transform.position = origin + new Vector3(0.3f, 0.2f, 0f);
            try
            {
                Physics.SyncTransforms();
                int health = model.Participants[1].Health;
                var cooldowns = (float[])combat.GetType().GetField("cooldowns", Private).GetValue(combat);
                foreach (float charge in new[] { 0.25f, 1f })
                {
                    cooldowns[0] = 0f;
                    Assert.That(Call(combat, "TrySwing", 0, Vector3.left, charge), Is.EqualTo(true));
                    Assert.That(model.Participants[1].Health, Is.EqualTo(health));
                    Assert.That(Get(target, "IsAttackKnockbackFlying"), Is.EqualTo(false));
                }
                Assert.That(Call(combat, "IsAttackBlockedByWall", attacker, target), Is.EqualTo(true));
            }
            finally { UnityEngine.Object.DestroyImmediate(wall); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Attack_OnlySolidWallsBlockAndClearTargetStillTakesDamage()
        {
            var origin = CellToWorld(new GridPosition(10, 2));
            var attacker = Character(0);
            var target = Character(1);
            Call(attacker, "Teleport", origin);
            Call(target, "Teleport", origin + Vector3.right);
            var obstacle = new GameObject("Non-wall attack test obstacle");
            var collider = obstacle.AddComponent<BoxCollider>();
            collider.size = new Vector3(0.1f, 0.4f, 1f);
            obstacle.transform.position = origin + new Vector3(0.5f, 0.2f, 0f);
            try
            {
                Physics.SyncTransforms();
                Assert.That(Call(combat, "IsAttackBlockedByWall", attacker, target), Is.EqualTo(false));
                obstacle.AddComponent(Type.GetType("EachOneCoin.Gameplay.ArenaWall, Assembly-CSharp", true));
                collider.isTrigger = true;
                Physics.SyncTransforms();
                Assert.That(Call(combat, "IsAttackBlockedByWall", attacker, target), Is.EqualTo(false));
                int health = model.Participants[1].Health;
                Assert.That(Call(combat, "TrySwing", 0, Vector3.right, 1f), Is.EqualTo(true));
                Assert.That(model.Participants[1].Health, Is.EqualTo(health - 1));
            }
            finally { UnityEngine.Object.DestroyImmediate(obstacle); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Attack_SectorBoundaryMatchesRangeAndAngle()
        {
            var method = combat.GetType().GetMethod("IsWithinAttack");
            Vector3 direction = Vector3.forward;
            Assert.That(method.Invoke(null, new object[] { Quaternion.Euler(0, 50f, 0) * direction * 2f, direction, 2f, 100f }), Is.EqualTo(true));
            Assert.That(method.Invoke(null, new object[] { Quaternion.Euler(0, 51f, 0) * direction, direction, 2f, 100f }), Is.EqualTo(false));
            Assert.That(method.Invoke(null, new object[] { direction * 2.01f, direction, 2f, 100f }), Is.EqualTo(false));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Attack_ShortChargeShovesTwoToThreeCellsWithoutDamage()
        {
            var attacker = Character(0);
            var target = Character(1);
            Call(attacker, "Teleport", CellToWorld(new GridPosition(2, 2)));
            Call(target, "Teleport", CellToWorld(new GridPosition(3, 2)));
            Physics.SyncTransforms();
            var start = target.transform.position;
            int health = model.Participants[1].Health;
            int coins = model.Participants[1].Coins;
            var swing = combat.GetType().GetMethod("TrySwing");
            Assert.That((bool)swing.Invoke(combat, new object[] { 0, Vector3.right, 0.25f }), Is.True);
            Assert.That(model.Participants[1].Health, Is.EqualTo(health), "a partial charge must not deal damage");
            Assert.That(model.Participants[1].Coins, Is.EqualTo(coins), "a partial charge must not drop coins");
            Call(target, "TickAttackKnockback", 1f);
            Assert.That(target.transform.position.x - start.x, Is.EqualTo(3f).Within(0.1f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Attack_KnocksTargetSixCellsWithoutPaintingThePath()
        {
            var attacker = Character(0);
            var target = Character(1);
            Call(attacker, "Teleport", CellToWorld(new GridPosition(2, 2)));
            Call(target, "Teleport", CellToWorld(new GridPosition(3, 2)));
            Physics.SyncTransforms();
            var start = target.transform.position;
            var intermediate = new GridPosition(5, 2);
            var ownerBefore = model.Grid.OwnerAt(intermediate);
            Call(combat, "Attack", 0, Vector3.right);
            Assert.That(model.Participants[1].Health, Is.EqualTo(2));
            Call(target, "TickAttackKnockback", 0.18f);
            Assert.That(model.Grid.OwnerAt(intermediate), Is.EqualTo(ownerBefore));
            Call(target, "TickAttackKnockback", 1f);
            Assert.That(target.transform.position.x - start.x, Is.EqualTo(6f).Within(0.05f));
            Assert.That(model.Grid.OwnerAt(intermediate), Is.EqualTo(ownerBefore));
            Assert.That(model.Grid.OwnerAt(new GridPosition(9, 2)), Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Attack_WallStopsKnockbackAndPaintsLandingCell()
        {
            var attacker = Character(0);
            var target = Character(1);
            Call(attacker, "Teleport", CellToWorld(new GridPosition(2, 2)));
            Call(target, "Teleport", CellToWorld(new GridPosition(3, 2)));
            var wall = new GameObject("Test knockback wall", typeof(BoxCollider));
            wall.transform.position = CellToWorld(new GridPosition(6, 2)) + Vector3.up * 0.5f;
            wall.transform.localScale = new Vector3(0.2f, 1f, 2f);
            try
            {
                Physics.SyncTransforms();
                var start = target.transform.position;
                Call(combat, "Attack", 0, Vector3.right);
                Call(target, "TickAttackKnockback", 1f);
                Assert.That(target.transform.position.x - start.x, Is.GreaterThan(0.1f).And.LessThan(3f));
                var landing = (GridPosition)Call(grid, "WorldToCell", target.transform.position);
                Assert.That(model.Grid.OwnerAt(landing), Is.EqualTo(1));
                Assert.That(Get(target, "IsKnockedBack"), Is.EqualTo(true));
            }
            finally { UnityEngine.Object.Destroy(wall); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Attack_FullChargeKnockoutLeavesABodyAndLaunchesIt()
        {
            var attacker = Character(0);
            var target = Character(1);
            Call(attacker, "Teleport", CellToWorld(new GridPosition(2, 2)));
            Call(target, "Teleport", CellToWorld(new GridPosition(3, 2)));
            Physics.SyncTransforms();
            var units = arena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).First(t => t.name == "Units");
            var corpses = units.Find("Corpses");
            Assert.That(corpses, Is.Not.Null, "ArenaScene needs a Corpses container for bodies.");
            int before = corpses.childCount;
            // Drop the target to one health so the full swing knocks it out.
            Assert.That(rules.TryDamage(1, model.Participants[1].MaxHealth - 1, 0, out _), Is.True);
            var swing = combat.GetType().GetMethod("TrySwing");
            Assert.That((bool)swing.Invoke(combat, new object[] { 0, Vector3.right, 1f }), Is.True);
            Assert.That(model.Participants[1].Status, Is.EqualTo(ParticipantStatus.Respawning));
            Assert.That(corpses.childCount, Is.EqualTo(before + 1), "a knockout must leave a body behind.");
            var corpse = corpses.GetChild(corpses.childCount - 1);
            var corpseView = corpse.GetComponent(Type.GetType("EachOneCoin.Gameplay.CharacterCorpseView, Assembly-CSharp", true));
            Assert.That(corpseView, Is.Not.Null);
            var startPosition = corpse.position;
            yield return null;
            yield return null;
            Assert.That(corpse.position.x, Is.GreaterThan(startPosition.x - 0.001f), "a charged knockout launches the body forward.");
        }

        [UnityTest]
        public IEnumerator Attack_HazardHitWhileFlyingCostsCurrentHealthNotMaximum()
        {
            var target = Character(1);
            Call(target, "Teleport", CellToWorld(new GridPosition(10, 10)));
            Physics.SyncTransforms();
            int maxHealth = model.Participants[1].MaxHealth;
            int health = model.Participants[1].Health;
            // Simulate an attack shove so the character is airborne from a swing.
            Call(target, "StartAttackKnockback", Vector3.right * 2f, 0.5f);
            Assert.That((bool)Get(target, "IsAttackKnockbackFlying"), Is.True);
            Assert.That((bool)match.GetType().GetMethod("HitObstacleWhileKnockedBack").Invoke(match, new object[] { 1, null }), Is.True);
            Assert.That(model.Participants[1].MaxHealth, Is.EqualTo(maxHealth), "the flying rule must not touch the maximum health.");
            Assert.That(model.Participants[1].Health, Is.EqualTo(health - 1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator TimeoutFrame_CollectsWinningCoinBeforeSettlement()
        {
            match.GetType().GetProperty("SinglePlayerCountdownActive").SetValue(match, false);
            Assert.That((bool)Get(match, "SinglePlayerCountdownActive"), Is.False);
            Assert.That(model.Status, Is.EqualTo(MatchStatus.Playing));
            var spawn = model.Participants[0].Spawn;
            for (int i = 0; i < model.CoinsToWin - 1; i++) Assert.That(rules.TryCollectCoin(0, spawn), Is.True);
            var next = new GridPosition(spawn.X + 1, spawn.Y);
            Assert.That((bool)Call(match, "IsBlocked", next), Is.False);
            Assert.That(rules.TryPaint(0, next), Is.True);
            Call(Character(0), "Teleport", CellToWorld(next));
            Call(coins, "Drop", next, 1);
            typeof(MatchModel).GetProperty("RemainingTime").SetValue(model, 0.000001f);
            match.GetType().GetMethod("Update", Private).Invoke(match, null);
            Assert.That(model.Participants[0].Status, Is.EqualTo(ParticipantStatus.Won));
            Assert.That(model.Status, Is.EqualTo(MatchStatus.Finished));
            Assert.That(model.Participants[1].Status, Is.EqualTo(ParticipantStatus.Lost));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Attack_DropsCoinAndRespawnsTargetAtOwnSpawn()
        {
            var spawn = model.Participants[1].Spawn;
            Assert.That(rules.TryCollectCoin(1, spawn), Is.True);
            var location = CellToWorld(new GridPosition(10, 2));
            Call(Character(0), "Teleport", location);
            Call(Character(1), "Teleport", location + Vector3.right * 0.5f);
            Physics.SyncTransforms();
            for (int i = 0; i < 3; i++)
            {
                Call(combat, "Attack", 0, Vector3.right);
                if (i < 2) Call(combat, "Tick", 1f);
            }
            Assert.That(model.Participants[1].Status, Is.EqualTo(ParticipantStatus.Respawning));
            Assert.That(model.Participants[1].Coins, Is.Zero);
            Assert.That(coinRoot.Cast<Transform>().Any(t => t.name == "Dropped Coin"), Is.True);
            Call(combat, "Tick", 3f);
            Assert.That(model.Participants[1].Status, Is.EqualTo(ParticipantStatus.Active));
            var actual = Character(1).transform.position;
            var expected = CellToWorld(spawn);
            Assert.That(Vector2.Distance(new Vector2(actual.x, actual.z), new Vector2(expected.x, expected.z)), Is.LessThan(0.01f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator MineSchedule_WarnsThenDropsTwoDispersedCoins()
        {
            Assert.That(model.Mines.Count, Is.EqualTo(4));
            Call(coins, "AdvanceMatch", 3.5f);
            Assert.That(MineCoinCells().Length, Is.Zero, "Coins must not appear before the scheduled event.");
            Assert.That(WarningMarkers().Count(), Is.EqualTo(2), "Both coins of an event are announced in advance.");
            var warnedCells = WarningMarkers().Select(m => (GridPosition)Call(grid, "WorldToCell", m.position)).ToArray();
            int warnedMine = LastMineIndex();
            Assert.That(warnedMine, Is.InRange(0, 3));
            Assert.That(WarningMarkers().All(m => Manhattan((GridPosition)Call(grid, "WorldToCell", m.position), model.Mines[warnedMine]) <= 5), Is.True);
            Call(coins, "AdvanceMatch", 1.375f);
            Assert.That(MineCoinCells().Length, Is.Zero, "Coins must not spawn before the event boundary.");
            Call(coins, "AdvanceMatch", 0.125f);
            var cells = MineCoinCells();
            Assert.That(cells.Length, Is.EqualTo(2));
            Assert.That(cells, Is.EquivalentTo(warnedCells), "Coins must appear in the announced cells.");
            Assert.That(cells[0], Is.Not.EqualTo(cells[1]));
            Assert.That(Manhattan(cells[0], cells[1]), Is.GreaterThanOrEqualTo(2), "Coins of one event must not be neighbours.");
            Assert.That(cells.All(c => Manhattan(c, model.Mines[warnedMine]) >= 2), Is.True, "Coins must stay off the cells next to the mine.");
            yield return null;
            Assert.That(WarningMarkers().Count(), Is.Zero, "Warnings clear once the coins spawn.");
        }

        [UnityTest]
        public IEnumerator MineSchedule_PlayerAndNpcEnteringWarnings_DoesNotMoveEitherCoin()
        {
            Call(coins, "AdvanceMatch", 3.5f);
            var warnedCells = WarningMarkers().Select(m => (GridPosition)Call(grid, "WorldToCell", m.position)).ToArray();
            Assert.That(warnedCells.Length, Is.EqualTo(2));
            Call(Character(0), "Teleport", CellToWorld(warnedCells[0]));
            Call(Character(1), "Teleport", CellToWorld(warnedCells[1]));
            Physics.SyncTransforms();
            Assert.That((bool)Call(match, "IsObstructed", warnedCells[0]), Is.True, "The player must occupy the first warned cell.");
            Assert.That((bool)Call(match, "IsObstructed", warnedCells[1]), Is.True, "The NPC must occupy the second warned cell.");
            Call(coins, "AdvanceMatch", 1.5f);
            Assert.That(MineCoinCells(), Is.EquivalentTo(warnedCells));
            yield return null;
        }

        [UnityTest]
        public IEnumerator MineSchedule_ObstacleEnteringWarning_DoesNotMoveEitherCoin()
        {
            Call(coins, "AdvanceMatch", 3.5f);
            var warnedCells = WarningMarkers().Select(m => (GridPosition)Call(grid, "WorldToCell", m.position)).ToArray();
            Assert.That(warnedCells.Length, Is.EqualTo(2));
            var obstacle = new GameObject("Test coin warning obstruction", typeof(BoxCollider));
            try
            {
                obstacle.transform.position = CellToWorld(warnedCells[0]) + Vector3.up * 0.5f;
                Physics.SyncTransforms();
                Assert.That((bool)Call(match, "IsObstructed", warnedCells[0]), Is.True, "The obstacle must occupy the warned cell.");
                Call(coins, "AdvanceMatch", 1.5f);
                Assert.That(MineCoinCells(), Is.EquivalentTo(warnedCells));
            }
            finally { UnityEngine.Object.Destroy(obstacle); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator MineSchedule_DeliversSixteenCoinsBeforeFortyAndTwentySixInTotal()
        {
            Call(coins, "AdvanceMatch", 40f);
            Assert.That(MineCoinCells().Length, Is.EqualTo(16));
            Call(coins, "AdvanceMatch", 20f);
            Assert.That(MineCoinCells().Length, Is.EqualTo(26));
            yield return null;
        }

        [UnityTest]
        public IEnumerator MineCoin_RequiresConnectedPaint()
        {
            Call(coins, "AdvanceMatch", 5f);
            var coin = MineCoins().First();
            var cell = (GridPosition)Call(grid, "WorldToCell", coin.position);
            Assert.That(model.Grid.IsConnected(0, cell), Is.False);
            var character = Character(0);
            var controller = character.GetComponent<CharacterController>();
            controller.enabled = false;
            var position = coin.position;
            position.y = character.transform.position.y;
            character.transform.position = position;
            controller.enabled = true;
            Call(coins, "TryCollect", character);
            Assert.That(model.Participants[0].Coins, Is.Zero, "A coin outside the connected region cannot be collected.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator CoinSchedule_ReplicaRestoresWarningAndRejectsInvalidState()
        {
            var statusType = Type.GetType("EachOneCoin.Networking.MineStatusMessage, Assembly-CSharp", true);
            object Status(int mine, ushort[] xs, ushort[] ys)
            {
                var value = Activator.CreateInstance(statusType);
                statusType.GetField("elapsed").SetValue(value, 3.5d);
                statusType.GetField("nextEvent").SetValue(value, 0);
                statusType.GetField("warningMine").SetValue(value, mine);
                statusType.GetField("warningX").SetValue(value, xs);
                statusType.GetField("warningY").SetValue(value, ys);
                return value;
            }
            var empty = Status(-1, Array.Empty<ushort>(), Array.Empty<ushort>());
            var warning = Status(2, new ushort[] { 4, 6 }, new ushort[] { 5, 5 });
            Assert.That((bool)Call(coins, "ApplyReplicaSchedule", warning), Is.True);
            Assert.That(WarningMarkers().Count(), Is.EqualTo(2));
            Assert.That((bool)Call(coins, "ApplyReplicaSchedule", Status(4, new ushort[] { 2 }, new ushort[] { 2 })), Is.False);
            Assert.That(WarningMarkers().Count(), Is.EqualTo(2), "Invalid snapshots must not modify the current warning.");
            Assert.That((bool)Call(coins, "ApplyReplicaSchedule", empty), Is.True);
            yield return null;
            Assert.That(WarningMarkers().Count(), Is.Zero);
            Assert.That((bool)Call(coins, "ApplyReplicaSchedule", warning), Is.True);
            Assert.That(WarningMarkers().Count(), Is.EqualTo(2), "A reconnect snapshot must restore the active warning.");
        }

        [UnityTest]
        public IEnumerator MineCoin_MagnetCollectsInSameCellAndWithinRadiusButNotBeyond()
        {
            var character = Character(0);
            var cell = model.Participants[0].Spawn;
            Assert.That(model.Grid.IsConnected(0, cell), Is.True);
            var kind = Enum.Parse(coins.GetType().GetNestedType("CoinKind", BindingFlags.NonPublic), "Mine");
            var spawn = coins.GetType().GetMethod("Spawn", Private);
            var controller = character.GetComponent<CharacterController>();
            int before = model.Participants[0].Coins;

            void Place(Vector3 offset)
            {
                controller.enabled = false;
                var position = CellToWorld(cell) + offset;
                position.y = character.transform.position.y;
                character.transform.position = position;
                controller.enabled = true;
                Physics.SyncTransforms();
            }

            spawn.Invoke(coins, new[] { (object)cell, kind });
            Place(new Vector3(0.45f, 0f, 0.45f));
            Call(coins, "TryCollect", character);
            Assert.That(model.Participants[0].Coins, Is.EqualTo(before + 1), "Same-cell corner must collect.");

            spawn.Invoke(coins, new[] { (object)cell, kind });
            Place(new Vector3(0.7f, 0f, 0f));
            Call(coins, "TryCollect", character);
            Assert.That(model.Participants[0].Coins, Is.EqualTo(before + 2), "A coin within the 0.8-unit radius must collect.");

            spawn.Invoke(coins, new[] { (object)cell, kind });
            Place(new Vector3(0.9f, 0f, 0f));
            Call(coins, "TryCollect", character);
            Assert.That(model.Participants[0].Coins, Is.EqualTo(before + 2), "A coin outside the radius must remain.");
            Assert.That((bool)Call(coins, "HasCoin", cell), Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FixedMine_BlocksMovementAndKnockbackWithoutDamage()
        {
            var character = Character(0);
            var mine = model.Mines[0];
            Assert.That((bool)Call(match, "IsBlocked", mine), Is.True);
            Call(character, "Teleport", CellToWorld(new GridPosition(mine.X, mine.Y - 2)));
            Physics.SyncTransforms();
            var start = character.transform.position;
            Call(character, "Move", Vector3.forward * 4f);
            var afterMove = character.transform.position;
            Assert.That(afterMove.z, Is.GreaterThan(start.z));
            Assert.That(afterMove.z, Is.LessThan(CellToWorld(mine).z - 0.5f));
            Assert.That(model.Participants[0].Health, Is.EqualTo(3));
            Assert.That(model.Participants[0].MaxHealth, Is.EqualTo(3));
            Call(character, "Teleport", CellToWorld(new GridPosition(mine.X, mine.Y - 2)));
            Physics.SyncTransforms();
            Call(character, "StartAttackKnockback", Vector3.forward * 6f, 0.35f);
            Call(character, "TickAttackKnockback", 1f);
            Assert.That(character.transform.position.z, Is.LessThan(CellToWorld(mine).z - 0.5f));
            Assert.That(model.Participants[0].MaxHealth, Is.EqualTo(3));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Mines_KeepFourFixedPositionsAndNeverRepeatConsecutively()
        {
            Assert.That(model.Mines.Count, Is.EqualTo(4));
            var positions = model.Mines.ToArray();
            Assert.That(positions.Distinct().Count(), Is.EqualTo(4));
            Assert.That(LastMineIndex(), Is.EqualTo(-1));
            var chosen = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 5; i++)
            {
                Call(coins, "AdvanceMatch", 5f);
                chosen.Add(LastMineIndex());
                Assert.That(model.Mines.ToArray(), Is.EqualTo(positions));
            }
            for (int i = 1; i < chosen.Count; i++)
                Assert.That(chosen[i], Is.Not.EqualTo(chosen[i - 1]), "Consecutive events must use different mines.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator DisconnectedPaint_DarkensAndRestoresAfterReconnect()
        {
            var spawn = model.Participants[0].Spawn;
            int dx = spawn.X < 10 ? 1 : -1;
            var first = new GridPosition(spawn.X + dx, spawn.Y);
            var second = new GridPosition(spawn.X + 2 * dx, spawn.Y);
            Assert.That(rules.TryPaint(0, first), Is.True);
            Assert.That(rules.TryPaint(0, second), Is.True);
            Call(grid, "Refresh", model.Grid);
            var renderers = (Renderer[,])grid.GetType().GetField("tiles", Private).GetValue(grid);
            var tile = renderers[second.X, second.Y];
            Assert.That(tile, Is.Not.Null);
            var block = new MaterialPropertyBlock();
            tile.GetPropertyBlock(block);
            var connected = block.GetColor("_BaseColor");
            Assert.That(rules.TryPaint(1, first), Is.True);
            Call(grid, "Refresh", model.Grid);
            tile.GetPropertyBlock(block);
            var disconnected = block.GetColor("_BaseColor");
            Assert.That(disconnected.r, Is.LessThan(connected.r));
            Assert.That(rules.TryPaint(0, first), Is.True);
            Call(grid, "Refresh", model.Grid);
            tile.GetPropertyBlock(block);
            Assert.That(block.GetColor("_BaseColor"), Is.EqualTo(connected));
            yield return null;
        }

        [UnityTest]
        public IEnumerator NormalMovement_UsesOnlyOneAxisWhenStartingAndTurning()
        {
            var character = Character(0);
            Call(character, "Teleport", CellToWorld(new GridPosition(2, 2)));
            Physics.SyncTransforms();
            var start = character.transform.position;
            Call(character, "MoveWithVelocity", new Vector3(2f, 0f, 2f), 0.1f);
            var afterFirst = character.transform.position;
            Assert.That(afterFirst.x, Is.GreaterThan(start.x));
            Assert.That(afterFirst.z, Is.EqualTo(start.z).Within(0.001f));
            Call(character, "MoveWithVelocity", Vector3.forward * 2f, 0.1f);
            var afterTurn = character.transform.position;
            Assert.That(afterTurn.x, Is.EqualTo(afterFirst.x).Within(0.001f));
            Assert.That(afterTurn.z, Is.GreaterThan(afterFirst.z));
            yield return null;
        }

        [UnityTest]
        public IEnumerator NetworkCorrection_SmoothsPresentationWithoutMovingSimulation()
        {
            var character = Character(0);
            var visual = character.transform.Find("Root");
            var camera = character.transform.Find("Main Camera");
            Vector3 visualBefore = visual.position;
            Vector3 cameraBefore = camera.position;
            Vector3 correction = Vector3.right * 0.2f;
            character.transform.position += correction;
            Vector3 simulation = character.transform.position;
            Call(character, "OffsetNetworkPresentation", correction, false);
            Assert.That(Vector3.Distance(visual.position, visualBefore), Is.LessThan(0.0001f));
            Assert.That(Vector3.Distance(camera.position, cameraBefore), Is.LessThan(0.0001f));
            Assert.That(character.transform.position, Is.EqualTo(simulation));
            var attack = character.GetComponent(Type.GetType("EachOneCoin.Gameplay.AttackVisual, Assembly-CSharp", true));
            Call(attack, "Clear");
            Assert.That(Vector3.Distance(visual.position, visualBefore), Is.LessThan(0.0001f));
            yield return null;
            Assert.That(((Vector3)Get(character, "NetworkPresentationOffset")).magnitude, Is.LessThan(0.2f));
            Assert.That(character.transform.position, Is.EqualTo(simulation));
            Call(character, "ResetNetworkPresentation");
            Assert.That((Vector3)Get(character, "NetworkPresentationOffset"), Is.EqualTo(Vector3.zero));
            Assert.That(Vector3.Distance(visual.localPosition, Vector3.zero), Is.LessThan(0.0001f));
        }

        [UnityTest]
        public IEnumerator NetworkCorrection_LargeOrExplicitSnapClearsVisualOffset()
        {
            var character = Character(0);
            Call(character, "OffsetNetworkPresentation", Vector3.right * 0.2f, false);
            Assert.That(((Vector3)Get(character, "NetworkPresentationOffset")).magnitude, Is.GreaterThan(0f));
            Call(character, "OffsetNetworkPresentation", Vector3.right * 2f, false);
            Assert.That((Vector3)Get(character, "NetworkPresentationOffset"), Is.EqualTo(Vector3.zero));
            Call(character, "OffsetNetworkPresentation", Vector3.right * 0.2f, false);
            Call(character, "OffsetNetworkPresentation", Vector3.zero, true);
            Assert.That((Vector3)Get(character, "NetworkPresentationOffset"), Is.EqualTo(Vector3.zero));
            yield return null;
        }

        [UnityTest]
        public IEnumerator NetworkCorrection_AlternatingCorrectionsDoNotAccumulateAndDeactivateResets()
        {
            var character = Character(0);
            var visual = character.transform.Find("Root");
            Vector3 start = visual.position;
            for (int i = 0; i < 20; i++)
            {
                Vector3 correction = Vector3.right * (i % 2 == 0 ? 0.1f : -0.1f);
                character.transform.position += correction;
                Call(character, "OffsetNetworkPresentation", correction, false);
            }
            Assert.That(Vector3.Distance(visual.position, start), Is.LessThan(0.0001f));
            Assert.That(((Vector3)Get(character, "NetworkPresentationOffset")).magnitude, Is.LessThan(0.0001f));
            Call(character, "OffsetNetworkPresentation", Vector3.right * 0.2f, false);
            Call(character, "SetActiveState", false);
            Assert.That((Vector3)Get(character, "NetworkPresentationOffset"), Is.EqualTo(Vector3.zero));
            Call(character, "SetActiveState", true);
            yield return null;
        }

        [UnityTest]
        public IEnumerator MovementQueue_ProcessesWithinBudgetAndAcknowledgesOnlyProcessedCommands()
        {
            var root = new GameObject("movement-budget-test");
            Call(Character(1), "Teleport", CellToWorld(new GridPosition(4, 2)));
            Physics.SyncTransforms();
            root.SetActive(false);
            try
            {
                var controllerType = Type.GetType("EachOneCoin.Networking.NetworkMatchController, Assembly-CSharp", true);
                var managerType = Type.GetType("EachOneCoin.Networking.LanNetworkManager, Assembly-CSharp", true);
                var inputType = Type.GetType("EachOneCoin.Networking.MovementInput, Assembly-CSharp", true);
                var net = root.AddComponent(controllerType);
                var manager = root.AddComponent(managerType);
                controllerType.GetField("match", Private).SetValue(net, match);
                controllerType.GetField("network", Private).SetValue(net, manager);
                controllerType.GetField("started", Private).SetValue(net, true);
                controllerType.GetField("humans", Private).SetValue(net, (byte)2);
                controllerType.GetField("connectedHumans", Private).SetValue(net, (byte)2);
                object Input(uint seq, Vector2 direction)
                {
                    var value = Activator.CreateInstance(inputType);
                    inputType.GetField("sequence").SetValue(value, seq);
                    inputType.GetField("direction").SetValue(value, direction);
                    inputType.GetField("deltaTime").SetValue(value, 0.02f);
                    return value;
                }
                var receive = controllerType.GetMethod("ReceiveInput");
                receive.Invoke(net, new[] { (object)1, Input(1u, Vector2.right) });
                receive.Invoke(net, new[] { (object)1, Input(2u, Vector2.zero) });
                var tick = controllerType.GetMethod("TickServerInputQueue", Private);
                var processed = (uint[])controllerType.GetField("processedInputSequence", Private).GetValue(net);
                tick.Invoke(net, new object[] { 1, true, 0.01f });
                Assert.That(processed[1], Is.Zero, "Incomplete time budget must not acknowledge an input.");
                tick.Invoke(net, new object[] { 1, true, 0.01f });
                Assert.That(processed[1], Is.EqualTo(1u));
                float movingSpeed = ((Vector3)Get(Character(1), "MovementVelocity")).magnitude;
                Assert.That(movingSpeed, Is.GreaterThan(0f));
                tick.Invoke(net, new object[] { 1, true, 0.02f });
                Assert.That(processed[1], Is.EqualTo(2u));
                Assert.That(((Vector3)Get(Character(1), "MovementVelocity")).magnitude, Is.LessThan(movingSpeed), "Release should decelerate, not necessarily stop instantly.");
                for (uint seq = 3; seq <= 8; seq++)
                {
                    receive.Invoke(net, new[] { (object)1, Input(seq, Vector2.zero) });
                    tick.Invoke(net, new object[] { 1, true, 0.02f });
                }
                Assert.That(((Vector3)Get(Character(1), "MovementVelocity")).magnitude, Is.LessThan(0.001f), "Sustained release must eventually stop the character.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator MovementQueue_InputTimeoutClearsPendingAndStopsMovement()
        {
            var root = new GameObject("movement-timeout-test");
            Call(Character(1), "Teleport", CellToWorld(new GridPosition(4, 2)));
            Physics.SyncTransforms();
            root.SetActive(false);
            try
            {
                var controllerType = Type.GetType("EachOneCoin.Networking.NetworkMatchController, Assembly-CSharp", true);
                var managerType = Type.GetType("EachOneCoin.Networking.LanNetworkManager, Assembly-CSharp", true);
                var inputType = Type.GetType("EachOneCoin.Networking.MovementInput, Assembly-CSharp", true);
                var net = root.AddComponent(controllerType);
                var manager = root.AddComponent(managerType);
                controllerType.GetField("match", Private).SetValue(net, match);
                controllerType.GetField("network", Private).SetValue(net, manager);
                controllerType.GetField("started", Private).SetValue(net, true);
                controllerType.GetField("humans", Private).SetValue(net, (byte)2);
                controllerType.GetField("connectedHumans", Private).SetValue(net, (byte)2);
                var input = Activator.CreateInstance(inputType);
                inputType.GetField("sequence").SetValue(input, 1u);
                inputType.GetField("direction").SetValue(input, Vector2.right);
                inputType.GetField("deltaTime").SetValue(input, 0.05f);
                controllerType.GetMethod("ReceiveInput").Invoke(net, new[] { (object)1, input });
                var tick = controllerType.GetMethod("TickServerInputQueue", Private);
                tick.Invoke(net, new object[] { 1, true, 0.05f });
                Assert.That(((Vector3)Get(Character(1), "MovementVelocity")).magnitude, Is.GreaterThan(0f));
                inputType.GetField("sequence").SetValue(input, 2u);
                controllerType.GetMethod("ReceiveInput").Invoke(net, new[] { (object)1, input });
                ((float[])controllerType.GetField("inputTimes", Private).GetValue(net))[1] = Time.unscaledTime - 1f;
                tick.Invoke(net, new object[] { 1, true, 0.1f });
                var queues = (Array)controllerType.GetField("serverInputQueues", Private).GetValue(net);
                Assert.That(((ICollection)queues.GetValue(1)).Count, Is.Zero);
                Assert.That(((Vector3)Get(Character(1), "MovementVelocity")).magnitude, Is.LessThan(0.001f));
                Assert.That(((uint[])controllerType.GetField("processedInputSequence", Private).GetValue(net))[1], Is.EqualTo(1u));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator PredictedMovement_ReplayMatchesMovementWithoutPainting()
        {
            var character = Character(0);
            var cell = new GridPosition(4, 2);
            var controller = character.GetComponent<CharacterController>();
            controller.enabled = false;
            Vector3 start = CellToWorld(cell);
            start.y = character.transform.position.y;
            character.transform.position = start;
            controller.enabled = true;
            Call(character, "StopNetworkInput");
            Physics.SyncTransforms();
            Assert.That(model.Grid.OwnerAt(cell), Is.Null);
            Call(character, "PredictNetworkMovement", Vector3.right * 2f, 0.05f, true);
            Vector3 predicted = character.transform.position;
            Vector3 velocity = (Vector3)Get(character, "MovementVelocity");
            Assert.That(predicted.x, Is.GreaterThan(start.x));
            Assert.That(model.Grid.OwnerAt(cell), Is.Null, "Prediction must not paint cells.");
            Call(character, "RestoreNetworkMovement", start, Vector3.zero);
            Physics.SyncTransforms();
            Call(character, "MoveWithVelocity", Vector3.right * 2f, 0.05f);
            Assert.That(character.transform.position.x, Is.EqualTo(predicted.x).Within(0.001f));
            Assert.That(((Vector3)Get(character, "MovementVelocity")).x, Is.EqualTo(velocity.x).Within(0.001f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PredictedMovement_OnSlowTerrainAndRamp_MatchesAuthoritativeMovement()
        {
            var mapField = match.GetType().GetField("mapDefinition", Private);
            var original = (ScriptableObject)mapField.GetValue(match);
            var custom = UnityEngine.Object.Instantiate(original);
            try
            {
                var cells = (Array)custom.GetType().GetField("cells", Private).GetValue(custom);
                var cellType = cells.GetType().GetElementType();
                var terrain = cellType.GetField("terrain");
                var height = cellType.GetField("height");
                var direction = cellType.GetField("direction");
                void SetCell(int x, int y, string kind, int level, int facing)
                {
                    int index = x * 21 + y;
                    object cell = cells.GetValue(index);
                    terrain.SetValue(cell, Enum.Parse(terrain.FieldType, kind));
                    height.SetValue(cell, level);
                    direction.SetValue(cell, facing);
                    cells.SetValue(cell, index);
                }
                SetCell(4, 2, "Slow", 0, 0);
                SetCell(5, 2, "Ramp", 0, 1);
                SetCell(6, 2, "Ground", 1, 0);
                mapField.SetValue(match, custom);
                Call(grid, "ConfigureMap", custom);
                var character = Character(0);
                var controller = character.GetComponent<CharacterController>();
                float offset = controller.height * 0.5f - controller.center.y + controller.skinWidth;
                foreach (var cell in new[] { new GridPosition(4, 2), new GridPosition(5, 2), new GridPosition(6, 2) })
                {
                    Vector3 start = CellToWorld(cell) + Vector3.up * offset;
                    Call(character, "RestoreNetworkMovement", start, Vector3.zero);
                    Physics.SyncTransforms();
                    if (cell.X == 4)
                        Assert.That((float)Get(character, "RegionSpeedMultiplier"), Is.EqualTo((float)custom.GetType().GetProperty("SlowMultiplier").GetValue(custom)).Within(0.001f));
                    Call(character, "PredictNetworkMovement", Vector3.right * 2f, 0.05f, true);
                    Vector3 predicted = character.transform.position;
                    Vector3 velocity = (Vector3)Get(character, "MovementVelocity");
                    Assert.That(predicted.x, Is.GreaterThan(start.x), $"No movement on cell {cell.X}.");
                    if (cell.X == 5) Assert.That(predicted.y, Is.GreaterThan(start.y), "Ramp movement must climb.");
                    Call(character, "RestoreNetworkMovement", start, Vector3.zero);
                    Physics.SyncTransforms();
                    Call(character, "MoveWithVelocity", Vector3.right * 2f, 0.05f);
                    Assert.That(Vector3.Distance(character.transform.position, predicted), Is.LessThan(0.001f), $"Movement diverged on cell {cell.X}.");
                    Assert.That(Vector3.Distance((Vector3)Get(character, "MovementVelocity"), velocity), Is.LessThan(0.001f));
                }
            }
            finally
            {
                mapField.SetValue(match, original);
                Call(grid, "ConfigureMap", original);
                UnityEngine.Object.DestroyImmediate(custom);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Reconcile_ReplaysOnlyInputsAfterAcknowledgement()
        {
            var root = new GameObject("prediction-reconcile-test");
            root.SetActive(false);
            try
            {
                var controllerType = Type.GetType("EachOneCoin.Networking.NetworkMatchController, Assembly-CSharp", true);
                var managerType = Type.GetType("EachOneCoin.Networking.LanNetworkManager, Assembly-CSharp", true);
                var snapshotType = Type.GetType("EachOneCoin.Networking.MovementSnapshot, Assembly-CSharp", true);
                var authorityType = Type.GetType("EachOneCoin.Networking.MovementAuthority, Assembly-CSharp", true);
                var predictedType = controllerType.GetNestedType("PredictedInput", BindingFlags.NonPublic);
                var net = root.AddComponent(controllerType);
                var manager = root.AddComponent(managerType);
                controllerType.GetField("network", Private).SetValue(net, manager);
                controllerType.GetField("match", Private).SetValue(net, match);
                controllerType.GetField("predictionReady", Private).SetValue(net, true);
                controllerType.GetField("nextMovementSequence", Private).SetValue(net, 2u);
                var pending = (IList)controllerType.GetField("pendingInputs", Private).GetValue(net);
                for (uint sequence = 1; sequence <= 2; sequence++)
                {
                    var input = Activator.CreateInstance(predictedType);
                    predictedType.GetField("sequence").SetValue(input, sequence);
                    predictedType.GetField("direction").SetValue(input, Vector3.right);
                    predictedType.GetField("deltaTime").SetValue(input, 0.05f);
                    pending.Add(input);
                }
                var character = Character(0);
                var cc = character.GetComponent<CharacterController>();
                cc.enabled = false;
                var start = CellToWorld(new GridPosition(4, 2));
                start.y = character.transform.position.y;
                character.transform.position = start;
                cc.enabled = true;
                Physics.SyncTransforms();
                var authority = Activator.CreateInstance(authorityType);
                authorityType.GetField("processedInput").SetValue(authority, 1u);
                authorityType.GetField("stamina").SetValue(authority, ((StaminaModel)Get(match, "Stamina")).Maximum);
                var snapshot = Activator.CreateInstance(snapshotType);
                snapshotType.GetField("visible").SetValue(snapshot, (byte)1);
                snapshotType.GetField("p0").SetValue(snapshot, start);
                snapshotType.GetField("a0").SetValue(snapshot, authority);
                controllerType.GetMethod("ReconcileLocalMovement", Private).Invoke(net, new[] { snapshot });
                Assert.That(pending.Count, Is.EqualTo(1));
                Assert.That((uint)predictedType.GetField("sequence").GetValue(pending[0]), Is.EqualTo(2u));
                Assert.That(character.transform.position.x, Is.GreaterThan(start.x));
                Assert.That(model.Grid.OwnerAt(new GridPosition(4, 2)), Is.Null);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator RegionSpeed_TracksCurrentOwnershipAndMultipliesSprint()
        {
            var character = Character(0);
            var cell = new GridPosition(2, 2);
            Call(character, "Teleport", CellToWorld(cell));
            Physics.SyncTransforms();
            Assert.That((float)Get(character, "RegionSpeedMultiplier"), Is.EqualTo(1.05f).Within(0.001f));
            Assert.That(rules.TryPaint(1, cell), Is.True);
            Assert.That((float)Get(character, "RegionSpeedMultiplier"), Is.EqualTo(0.95f).Within(0.001f));
            Call(character, "MoveWithVelocity", Vector3.right * 3f, 0.1f);
            Assert.That(((Vector3)Get(character, "MovementVelocity")).x, Is.EqualTo(2.85f).Within(0.001f));
            Assert.That(rules.TryPaint(0, cell), Is.True);
            Assert.That((float)Get(character, "RegionSpeedMultiplier"), Is.EqualTo(1.05f).Within(0.001f));

            var neutral = new GridPosition(4, 2);
            var controller = character.GetComponent<CharacterController>();
            controller.enabled = false;
            var position = CellToWorld(neutral);
            position.y = character.transform.position.y;
            character.transform.position = position;
            controller.enabled = true;
            Assert.That(model.Grid.OwnerAt(neutral), Is.Null);
            Assert.That((float)Get(character, "RegionSpeedMultiplier"), Is.EqualTo(1f).Within(0.001f));
            Physics.SyncTransforms();
            Call(character, "MoveWithVelocity", Vector3.right * 2f, 0.05f);
            Assert.That(model.Grid.OwnerAt(neutral), Is.EqualTo(0));
            Assert.That((float)Get(character, "RegionSpeedMultiplier"), Is.EqualTo(1.05f).Within(0.001f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_StraightPathDoesNotBrakeAtIntermediateCells()
        {
            var spawn = model.Participants[1].Spawn;
            int dx = spawn.X < 10 ? 1 : -1;
            var npc = Character(1);
            // Reproduce the small cross-axis offset left by a previous corner.
            Call(npc, "Teleport", CellToWorld(spawn) + Vector3.forward * 0.14f);
            var target = new GridPosition(spawn.X + dx * 4, spawn.Y);
            for (int step = 1; step <= 4; step++)
                Assert.That((bool)Call(match, "IsBlocked", new GridPosition(spawn.X + dx * step, spawn.Y)), Is.False, "Test corridor must be clear.");
            Call(coins, "Drop", target, 1);
            Physics.SyncTransforms();
            Call(npcs, "ResetPath", 1);
            var paths = (System.Collections.IList[])npcs.GetType().GetField("paths", Private).GetValue(npcs);
            ((GridPosition[])npcs.GetType().GetField("pathOrigins", Private).GetValue(npcs))[1] = spawn;
            for (int step = 1; step <= 4; step++) paths[1].Add(new GridPosition(spawn.X + dx * step, spawn.Y));
            var indices = (int[])npcs.GetType().GetField("pathIndices", Private).GetValue(npcs);
            int crossings = 0;
            for (int frame = 0; frame < 200 && indices[1] < 3; frame++)
            {
                int before = indices[1];
                Call(npcs, "Tick", 1, 0.01f);
                if (indices[1] > before && indices[1] <= 2)
                {
                    float speed = ((Vector3)Get(npc, "MovementVelocity")).magnitude;
                    Assert.That(speed, Is.GreaterThan(5f), "NPC braked at an intermediate straight waypoint.");
                    crossings++;
                }
            }
            Assert.That(crossings, Is.EqualTo(2), "NPC did not cross two straight intermediate waypoints.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_OffCenterWaypointCommitsToAxisAndMakesProgress()
        {
            var spawn = model.Participants[1].Spawn;
            int dx = spawn.X < 10 ? 1 : -1;
            var npc = Character(1);
            var waypoint = new GridPosition(spawn.X + dx, spawn.Y);
            var target = new GridPosition(spawn.X + dx * 3, spawn.Y);
            Assert.That((bool)Call(match, "IsBlocked", waypoint), Is.False);
            Assert.That((bool)Call(match, "IsBlocked", target), Is.False);
            Call(npc, "Teleport", CellToWorld(spawn) + new Vector3(dx * 0.8f, 0f, 0.2f));
            Call(coins, "Drop", target, 1);
            Physics.SyncTransforms();
            Call(npcs, "ResetPath", 1);
            var paths = (System.Collections.IList[])npcs.GetType().GetField("paths", Private).GetValue(npcs);
            ((GridPosition[])npcs.GetType().GetField("pathOrigins", Private).GetValue(npcs))[1] = spawn;
            for (int step = 1; step <= 3; step++) paths[1].Add(new GridPosition(spawn.X + dx * step, spawn.Y));
            var indices = (int[])npcs.GetType().GetField("pathIndices", Private).GetValue(npcs);
            int lastAxis = 0, changes = 0;
            for (int frame = 0; frame < 150 && indices[1] == 0; frame++)
            {
                Call(npcs, "Tick", 1, 0.01f);
                var velocity = (Vector3)Get(npc, "MovementVelocity");
                int axis = Mathf.Abs(velocity.x) > 0.001f ? 1 : Mathf.Abs(velocity.z) > 0.001f ? 2 : 0;
                if (axis != 0 && lastAxis != 0 && axis != lastAxis) changes++;
                if (axis != 0) lastAxis = axis;
            }
            Assert.That(indices[1], Is.GreaterThan(0), "NPC did not reach the off-center waypoint.");
            Assert.That(changes, Is.LessThanOrEqualTo(1), "NPC oscillated between movement axes near the waypoint.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_NoProgressAgainstColliderTriggersRetry()
        {
            var spawn = model.Participants[1].Spawn;
            int dx = spawn.X < 10 ? 1 : -1;
            var npc = Character(1);
            Call(npc, "Teleport", CellToWorld(spawn));
            var target = new GridPosition(spawn.X + dx * 3, spawn.Y);
            Call(coins, "Drop", target, 1);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                wall.transform.position = CellToWorld(spawn) + new Vector3(dx * 0.7f, 0.5f, 0f);
                wall.transform.localScale = new Vector3(0.3f, 1f, 1f);
                Physics.SyncTransforms();
                Call(npcs, "ResetPath", 1);
                var paths = (System.Collections.IList[])npcs.GetType().GetField("paths", Private).GetValue(npcs);
                ((GridPosition[])npcs.GetType().GetField("pathOrigins", Private).GetValue(npcs))[1] = spawn;
                for (int step = 1; step <= 3; step++) paths[1].Add(new GridPosition(spawn.X + dx * step, spawn.Y));
                var retries = (float[])npcs.GetType().GetField("retries", Private).GetValue(npcs);
                for (int frame = 0; frame < 200 && retries[1] <= 0f; frame++) Call(npcs, "Tick", 1, 0.01f);
                Assert.That(retries[1], Is.GreaterThan(0f), "NPC did not retry after failing to make progress.");
            }
            finally { UnityEngine.Object.Destroy(wall); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_EscapesRealStaggeredScreensInsteadOfRepeatingBlockedRoute()
        {
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/BoardPieces/PaperBoardStaggeredScreens.prefab");
            Assert.That(prefab, Is.Not.Null);
            var spawn = model.Participants[1].Spawn;
            int dx = spawn.X < 10 ? 1 : -1;
            var target = new GridPosition(spawn.X + dx * 3, spawn.Y);
            var screen = UnityEngine.Object.Instantiate(prefab);
            SceneManager.MoveGameObjectToScene(screen, arena);
            try
            {
                var personalities = (Array)npcs.GetType().GetField("personalities", Private).GetValue(npcs);
                personalities.SetValue(Enum.Parse(personalities.GetType().GetElementType(), "TreasureHunter"), 1);
                for (int rotation = 0; rotation < 4; rotation++)
                for (int sample = 0; sample < 5; sample++)
                {
                    if (!(bool)Call(coins, "HasCoin", target)) Call(coins, "Drop", target, 1);
                    model.Participants[1].GetType().GetProperty("Coins").SetValue(model.Participants[1], 0);
                    screen.transform.SetPositionAndRotation(CellToWorld(spawn), Quaternion.Euler(0f, rotation * 90f, 0f));
                    Vector3 local = new Vector3((sample - 2) * 0.18f, 0f, (sample % 2 == 0 ? 0.16f : -0.16f));
                    Vector3 start = CellToWorld(spawn) + screen.transform.rotation * local;
                    Call(Character(1), "Teleport", start);
                    Call(npcs, "ResetPath", 1);
                    Physics.SyncTransforms();
                    Vector3 end = Character(1).transform.position;
                    Vector3 center = CellToWorld(spawn);
                    float maxDistance = 0f;
                    for (int i = 0; i < 400 && maxDistance <= 1.2f; i++)
                    {
                        Call(npcs, "Tick", 1, 0.02f);
                        end = Character(1).transform.position; end.y = center.y;
                        maxDistance = Mathf.Max(maxDistance, Vector3.Distance(center, end));
                    }
                    Assert.That(maxDistance, Is.GreaterThan(1.2f), $"NPC never left screens: rotation={rotation * 90}, sample={sample}, start={start}, end={end}.");
                }
            }
            finally { UnityEngine.Object.Destroy(screen); }
#endif
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_BlockedEdgeMemoryExpiresAndDoesNotPreventFutureTravel()
        {
            var type = npcs.GetType();
            var from = model.Participants[1].Spawn;
            int dx = from.X < 10 ? 1 : -1;
            var to = new GridPosition(from.X + dx, from.Y);
            ((GridPosition[])type.GetField("avoidedFrom", Private).GetValue(npcs))[1] = from;
            ((GridPosition[])type.GetField("avoidedTo", Private).GetValue(npcs))[1] = to;
            var timers = (float[])type.GetField("avoidRemaining", Private).GetValue(npcs);
            timers[1] = 0.1f;
            var canPlan = type.GetMethod("CanPlanStep", Private);
            Assert.That((bool)canPlan.Invoke(npcs, new object[] { 1, from, to }), Is.False);
            Call(npcs, "Tick", 1, 0.11f);
            Assert.That((bool)canPlan.Invoke(npcs, new object[] { 1, from, to }), Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_ResumesTravelAfterBlockingColliderIsRemoved()
        {
            var spawn = model.Participants[1].Spawn;
            int dx = spawn.X < 10 ? 1 : -1;
            var target = new GridPosition(spawn.X + dx * 3, spawn.Y);
            var npc = Character(1);
            var personalities = (Array)npcs.GetType().GetField("personalities", Private).GetValue(npcs);
            personalities.SetValue(Enum.Parse(personalities.GetType().GetElementType(), "TreasureHunter"), 1);
            Call(npc, "Teleport", CellToWorld(spawn));
            Call(coins, "Drop", target, 1);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                wall.transform.position = CellToWorld(spawn) + new Vector3(dx * 0.7f, 0.5f, 0f);
                wall.transform.localScale = new Vector3(0.3f, 1f, 3f);
                Physics.SyncTransforms();
                for (int i = 0; i < 100; i++) Call(npcs, "Tick", 1, 0.02f);
                wall.SetActive(false);
                Physics.SyncTransforms();
                for (int i = 0; i < 400 && model.Grid.OwnerAt(target) != 1; i++) Call(npcs, "Tick", 1, 0.02f);
                Assert.That(model.Grid.OwnerAt(target), Is.EqualTo(1), "NPC failed to resume travel after the obstacle was removed.");
            }
            finally { UnityEngine.Object.Destroy(wall); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_EscapeDoesNotStepIntoAdjacentHole()
        {
            var mapField = match.GetType().GetField("mapDefinition", Private);
            var original = (ScriptableObject)mapField.GetValue(match);
            var custom = UnityEngine.Object.Instantiate(original);
            try
            {
                var cells = (Array)custom.GetType().GetField("cells", Private).GetValue(custom);
                var terrain = cells.GetType().GetElementType().GetField("terrain");
                var holeCell = new GridPosition(9, 10);
                int index = holeCell.X * 21 + holeCell.Y;
                object hole = cells.GetValue(index);
                terrain.SetValue(hole, Enum.ToObject(terrain.FieldType, 1)); cells.SetValue(hole, index);
                mapField.SetValue(match, custom); Call(grid, "ConfigureMap", custom);
                var npc = Character(1);
                Call(npc, "Teleport", CellToWorld(new GridPosition(10, 10)));
                Physics.SyncTransforms();
                npcs.GetType().GetMethod("BeginEscape", Private).Invoke(npcs, new object[] { 1, Vector3.forward });
                for (int i = 0; i < 40; i++)
                {
                    npcs.GetType().GetMethod("TickEscape", Private).Invoke(npcs, new object[] { 1, 0.02f });
                    Assert.That((GridPosition)Call(grid, "WorldToCell", npc.transform.position), Is.Not.EqualTo(holeCell));
                    Assert.That(model.Participants[1].Status, Is.EqualTo(ParticipantStatus.Active));
                }
                yield return null;
            }
            finally
            {
                mapField.SetValue(match, original); Call(grid, "ConfigureMap", original);
                UnityEngine.Object.DestroyImmediate(custom);
            }
        }

        [UnityTest]
        public IEnumerator Npc_OpenAreaExplorationPrefersMultipleCells()
        {
            var npc = Character(1);
            Call(npc, "Teleport", CellToWorld(model.Participants[1].Spawn));
            Physics.SyncTransforms();
            var path = new System.Collections.Generic.List<GridPosition>();
            bool found = (bool)npcs.GetType().GetMethod("FindAlternativePath", Private).Invoke(npcs, new object[] { 1, path });
            Assert.That(found, Is.True);
            Assert.That(path.Count, Is.GreaterThanOrEqualTo(3), "Open-area exploration should not repeatedly choose the nearest cell.");
            Assert.That(path.All(p => !(bool)Call(match, "IsBlocked", p)), Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_UsesSameRegionSpeedRules()
        {
            var npc = Character(1);
            var cell = new GridPosition(10, 2);
            Call(npc, "Teleport", CellToWorld(cell));
            Assert.That((float)Get(npc, "RegionSpeedMultiplier"), Is.EqualTo(1.05f).Within(0.001f));
            Assert.That(rules.TryPaint(0, cell), Is.True);
            Assert.That((float)Get(npc, "RegionSpeedMultiplier"), Is.EqualTo(0.95f).Within(0.001f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator CoinReplica_SameCellEntriesHaveDistinctIdsAndRemoveIndependently()
        {
            var position = new GridPosition(2, 2);
            Call(coins, "Drop", position, 2);
            var entries = (Array)Call(coins, "CaptureReplicaEntries");
            Assert.That(entries.Length, Is.EqualTo(2));
            var first = entries.GetValue(0);
            var second = entries.GetValue(1);
            var entryType = first.GetType();
            Assert.That(entryType.GetField("id").GetValue(first), Is.Not.EqualTo(entryType.GetField("id").GetValue(second)));
            Assert.That(entryType.GetField("x").GetValue(first), Is.EqualTo(entryType.GetField("x").GetValue(second)));
            Assert.That(entryType.GetField("y").GetValue(first), Is.EqualTo(entryType.GetField("y").GetValue(second)));
            Assert.That((bool)Call(coins, "ApplyReplicaChange", (byte)1, first), Is.True);
            var remaining = (Array)Call(coins, "CaptureReplicaEntries");
            Assert.That(remaining.Length, Is.EqualTo(1));
            Assert.That(entryType.GetField("id").GetValue(remaining.GetValue(0)), Is.EqualTo(entryType.GetField("id").GetValue(second)));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Nameplates_ShowAssignedNamesAndFollowActiveState()
        {
            var npcType = npcs.GetType();
            var codeMethod = npcType.GetMethod("PersonalityCode");
            var nameMethod = npcType.GetMethod("PersonalityName", BindingFlags.Static | BindingFlags.Public);
            var nameStore = Type.GetType("EachOneCoin.Gameplay.PlayerNameStore, Assembly-CSharp", true);
            var localName = (string)nameStore.GetMethod("LoadPlayerName").Invoke(null, new object[] { "玩家1" });
            for (int i = 0; i < 4; i++)
            {
                var character = Character(i);
                var nameplate = character.GetType().GetField("nameplate", Private).GetValue(character);
                Assert.That(nameplate, Is.Not.Null);
                var label = nameplate.GetType().GetField("label", Private).GetValue(nameplate);
                string expected = i == 0 ? localName : (string)nameMethod.Invoke(null, new[] { codeMethod.Invoke(npcs, new object[] { i }) });
                Assert.That(Get(label, "text"), Is.EqualTo(expected));
                var font = Get(label, "font");
                Assert.That(font, Is.Not.Null);
                var hasCharacter = font.GetType().GetMethod("HasCharacter", new[] { typeof(char), typeof(bool), typeof(bool) });
                Assert.That(hasCharacter, Is.Not.Null, "Expected TextMesh Pro character lookup API was not found.");
                foreach (char c in expected) Assert.That((bool)hasCharacter.Invoke(font, new object[] { c, true, false }), Is.True, "Nameplate font is missing " + c);
            }
            var npc = Character(1);
            var plate = npc.GetType().GetField("nameplate", Private).GetValue(npc);
            var canvas = (Canvas)plate.GetType().GetField("canvas", Private).GetValue(plate);
            Call(npc, "SetActiveState", false);
            Assert.That(canvas.gameObject.activeSelf, Is.False);
            Call(npc, "SetActiveState", true);
            Assert.That(canvas.gameObject.activeSelf, Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_AssignsDistinctPersonalitiesAndKeepsThemOnPathReset()
        {
            Call(npcs, "AssignPersonalities", (byte)14);
            var values = (Array)npcs.GetType().GetField("personalities", Private).GetValue(npcs);
            var before = Enumerable.Range(1, 3).Select(i => values.GetValue(i).ToString()).ToArray();
            Assert.That(before.Distinct().Count(), Is.EqualTo(3));
            Call(npcs, "ResetPath", 1);
            Assert.That(values.GetValue(1).ToString(), Is.EqualTo(before[0]));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_WithoutCoinTargetFindsAlternativePath()
        {
            var path = new System.Collections.Generic.List<GridPosition>();
            bool found = (bool)npcs.GetType().GetMethod("FindAlternativePath", Private).Invoke(npcs, new object[] { 1, path });
            Assert.That(found, Is.True);
            Assert.That(path.Count, Is.GreaterThan(0));
            Assert.That(path.All(p => !(bool)Call(match, "IsBlocked", p)), Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_DifficultyControlsReactionAndWindupWithoutChangingPersonality()
        {
            var npc = Character(1);
            Call(npc, "Teleport", CellToWorld(new GridPosition(10, 2)));
            Call(Character(0), "Teleport", CellToWorld(new GridPosition(11, 2)));
            Physics.SyncTransforms();
            var type = npcs.GetType();
            var difficultyField = type.GetField("difficulty", Private);
            var windups = (float[])type.GetField("windup", Private).GetValue(npcs);
            var tickAttack = type.GetMethod("TickAttack", Private);
            type.GetField("windupSeconds", Private).SetValue(npcs, 0.6f);
            byte personality = (byte)Call(npcs, "PersonalityCode", 1);

            difficultyField.SetValue(npcs, Enum.Parse(difficultyField.FieldType, "Easy"));
            Assert.That((bool)tickAttack.Invoke(npcs, new object[] { 1, 0.1f }), Is.False);
            Assert.That((bool)Call(npcs, "IsWindingUp", 1), Is.False);
            Assert.That((bool)tickAttack.Invoke(npcs, new object[] { 1, 0.36f }), Is.True);
            float fullCharge = (float)Get(combat, "FullChargeSeconds");
            Assert.That(windups[1], Is.EqualTo(Mathf.Max(fullCharge, 0.9f)).Within(0.001f));
            Call(npcs, "ResetPath", 1);

            difficultyField.SetValue(npcs, Enum.Parse(difficultyField.FieldType, "Normal"));
            Assert.That((bool)tickAttack.Invoke(npcs, new object[] { 1, 0.23f }), Is.True);
            Assert.That(windups[1], Is.EqualTo(Mathf.Max(fullCharge, 0.6f)).Within(0.001f));
            Call(npcs, "ResetPath", 1);

            difficultyField.SetValue(npcs, Enum.Parse(difficultyField.FieldType, "Hard"));
            Assert.That((bool)tickAttack.Invoke(npcs, new object[] { 1, 0.09f }), Is.True);
            Assert.That(windups[1], Is.EqualTo(Mathf.Max(fullCharge, 0.42f)).Within(0.001f));
            Assert.That((byte)Call(npcs, "PersonalityCode", 1), Is.EqualTo(personality));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_EasyReactionRestartsWhenTargetLeavesRange()
        {
            Call(Character(1), "Teleport", CellToWorld(new GridPosition(10, 2)));
            Call(Character(0), "Teleport", CellToWorld(new GridPosition(11, 2)));
            Physics.SyncTransforms();
            var type = npcs.GetType();
            var difficulty = type.GetField("difficulty", Private);
            difficulty.SetValue(npcs, Enum.Parse(difficulty.FieldType, "Easy"));
            var tick = type.GetMethod("TickAttack", Private);
            Assert.That((bool)tick.Invoke(npcs, new object[] { 1, 0.2f }), Is.False);
            Call(Character(0), "Teleport", CellToWorld(new GridPosition(14, 2)));
            Physics.SyncTransforms();
            Assert.That((bool)tick.Invoke(npcs, new object[] { 1, 0.1f }), Is.False);
            Call(Character(0), "Teleport", CellToWorld(new GridPosition(11, 2)));
            Physics.SyncTransforms();
            Assert.That((bool)tick.Invoke(npcs, new object[] { 1, 0.2f }), Is.False, "Reaction time must restart when a target is reacquired.");
            Assert.That((bool)tick.Invoke(npcs, new object[] { 1, 0.26f }), Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_AttackWaitsForWindupAndCanMissWhenTargetMoves()
        {
            var npc = Character(1);
            var player = Character(0);
            Call(npc, "Teleport", CellToWorld(new GridPosition(10, 2)));
            Call(player, "Teleport", CellToWorld(new GridPosition(11, 2)));
            Physics.SyncTransforms();
            int health = model.Participants[0].Health;
            Call(npcs, "Tick", 1, 0.23f);
            Assert.That((bool)Call(npcs, "IsWindingUp", 1), Is.True);
            Assert.That(model.Participants[0].Health, Is.EqualTo(health));
            Call(player, "Teleport", CellToWorld(new GridPosition(13, 2)));
            Physics.SyncTransforms();
            float windupDuration = (float)npcs.GetType().GetProperty("WindupDuration", Private).GetValue(npcs);
            Call(npcs, "Tick", 1, windupDuration + 0.01f);
            Assert.That((bool)Call(npcs, "IsWindingUp", 1), Is.False);
            Assert.That(model.Participants[0].Health, Is.EqualTo(health));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_LightAttackShovesEscapingTargetWithoutDamage()
        {
            var npc = Character(1); var player = Character(0);
            Call(npc, "Teleport", CellToWorld(new GridPosition(10, 2)));
            Call(player, "Teleport", CellToWorld(new GridPosition(11, 2)));
            Physics.SyncTransforms();
            var tick = npcs.GetType().GetMethod("TickAttack", Private);
            int health = model.Participants[0].Health;
            tick.Invoke(npcs, new object[] { 1, 0.23f });
            tick.Invoke(npcs, new object[] { 1, 0.2f });
            Assert.That((float)Call(npcs, "WindupCharge", 1), Is.GreaterThan(0f).And.LessThan(1f));
            player.transform.position = npc.transform.position + Vector3.right * 1.7f;
            Physics.SyncTransforms();
            tick.Invoke(npcs, new object[] { 1, 0.05f });
            tick.Invoke(npcs, new object[] { 1, 0.23f });
            Assert.That((bool)Call(npcs, "IsWindingUp", 1), Is.False);
            Assert.That(model.Participants[0].Health, Is.EqualTo(health));
            Assert.That((bool)Get(player, "IsKnockedBack"), Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_WindupTracksMovingTargetAndUsesActualChargeTime()
        {
            var npc = Character(1); var player = Character(0);
            Call(npc, "Teleport", CellToWorld(new GridPosition(10, 2)));
            Call(player, "Teleport", CellToWorld(new GridPosition(11, 2)));
            Physics.SyncTransforms();
            var tick = npcs.GetType().GetMethod("TickAttack", Private);
            tick.Invoke(npcs, new object[] { 1, 0.23f });
            player.transform.position = npc.transform.position + Vector3.forward;
            Physics.SyncTransforms();
            tick.Invoke(npcs, new object[] { 1, 0.25f });
            Vector3 aim = (Vector3)Call(npcs, "WindupDirection", 1);
            Assert.That(aim.z, Is.GreaterThan(0.1f));
            Assert.That((float)Call(npcs, "WindupCharge", 1), Is.EqualTo(0.25f / (float)Get(combat, "FullChargeSeconds")).Within(0.001f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_GuardTendencyFollowsCoinsPersonalityAndUrgency()
        {
            var type = npcs.GetType();
            var personalities = (Array)type.GetField("personalities", Private).GetValue(npcs);
            var guard = type.GetMethod("GuardTendency", Private);
            var coinsProperty = model.Participants[1].GetType().GetProperty("Coins");
            personalities.SetValue(Enum.Parse(personalities.GetType().GetElementType(), "TreasureHunter"), 1);
            coinsProperty.SetValue(model.Participants[1], model.CoinsToWin - 1);
            float rich = (float)guard.Invoke(npcs, new object[] { 1 });
            personalities.SetValue(Enum.Parse(personalities.GetType().GetElementType(), "Challenger"), 1);
            Assert.That((float)guard.Invoke(npcs, new object[] { 1 }), Is.LessThan(rich));
            coinsProperty.SetValue(model.Participants[1], 0);
            Assert.That((float)guard.Invoke(npcs, new object[] { 1 }), Is.EqualTo(0f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_ContinuesMovingDuringWindup()
        {
            var npc = Character(1); var player = Character(0);
            Call(npc, "Teleport", CellToWorld(new GridPosition(10, 2)));
            Call(player, "Teleport", CellToWorld(new GridPosition(10, 3)));
            Physics.SyncTransforms();
            var tick = npcs.GetType().GetMethod("TickAttack", Private);
            tick.Invoke(npcs, new object[] { 1, 0.23f });
            Vector3 start = npc.transform.position;
            for (int i = 0; i < 2; i++) Call(npcs, "Tick", 1, 0.05f);
            Assert.That((bool)Call(npcs, "IsWindingUp", 1), Is.True);
            Assert.That(Vector3.Distance(start, npc.transform.position), Is.GreaterThan(0.01f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_FullChargeDamagesStationaryTarget()
        {
            var npc = Character(1); var player = Character(0);
            Call(npc, "Teleport", CellToWorld(new GridPosition(10, 2)));
            Call(player, "Teleport", CellToWorld(new GridPosition(11, 2)));
            Physics.SyncTransforms();
            var tick = npcs.GetType().GetMethod("TickAttack", Private);
            int health = model.Participants[0].Health;
            tick.Invoke(npcs, new object[] { 1, 0.23f });
            tick.Invoke(npcs, new object[] { 1, (float)npcs.GetType().GetProperty("WindupDuration", Private).GetValue(npcs) + 0.01f });
            tick.Invoke(npcs, new object[] { 1, 0.23f });
            Assert.That(model.Participants[0].Health, Is.LessThan(health));
            Assert.That((bool)Call(npcs, "IsWindingUp", 1), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_ChallengerChasesAndStopsWhenReturning()
        {
            var npc = Character(1); var player = Character(0);
            Call(npc, "Teleport", CellToWorld(new GridPosition(10, 2)));
            Call(player, "Teleport", CellToWorld(new GridPosition(13, 2)));
            Physics.SyncTransforms();
            var type = npcs.GetType();
            var personalities = (Array)type.GetField("personalities", Private).GetValue(npcs);
            personalities.SetValue(Enum.Parse(personalities.GetType().GetElementType(), "Challenger"), 1);
            var update = type.GetMethod("UpdateChase", Private);
            update.Invoke(npcs, new object[] { 1, false, 0.23f });
            var chasing = (bool[])type.GetField("chasing", Private).GetValue(npcs);
            Assert.That(chasing[1], Is.True);
            Assert.That((bool)type.GetMethod("HasWaypoint", Private).Invoke(npcs, new object[] { 1 }), Is.True);
            update.Invoke(npcs, new object[] { 1, true, 0.1f });
            Assert.That(chasing[1], Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_GuardingPrefersCoinAwayFromOpponentButStillPursuesCoins()
        {
            var npc = Character(1);
            Call(npc, "Teleport", CellToWorld(new GridPosition(10, 2)));
            Call(Character(0), "Teleport", CellToWorld(new GridPosition(13, 2)));
            Call(Character(2), "Teleport", CellToWorld(new GridPosition(18, 18)));
            Call(Character(3), "Teleport", CellToWorld(new GridPosition(2, 18)));
            var safeCoin = new GridPosition(8, 2);
            var contestedCoin = new GridPosition(12, 2);
            Call(coins, "Drop", safeCoin, 1);
            Call(coins, "Drop", contestedCoin, 1);
            Physics.SyncTransforms();
            var type = npcs.GetType();
            var personalities = (Array)type.GetField("personalities", Private).GetValue(npcs);
            personalities.SetValue(Enum.Parse(personalities.GetType().GetElementType(), "TreasureHunter"), 1);
            model.Participants[1].GetType().GetProperty("Coins").SetValue(model.Participants[1], model.CoinsToWin - 1);
            var path = new System.Collections.Generic.List<GridPosition>();
            Assert.That((bool)type.GetMethod("FindPath", Private).Invoke(npcs, new object[] { 1, false, path }), Is.True);
            Assert.That(path.Last(), Is.EqualTo(safeCoin));
            Assert.That(path.All(p => !(bool)Call(match, "IsBlocked", p)), Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_GuardingRelaxesAsTimeExpires()
        {
            var type = npcs.GetType();
            var personalities = (Array)type.GetField("personalities", Private).GetValue(npcs);
            personalities.SetValue(Enum.Parse(personalities.GetType().GetElementType(), "TreasureHunter"), 1);
            model.Participants[1].GetType().GetProperty("Coins").SetValue(model.Participants[1], model.CoinsToWin - 1);
            var guard = type.GetMethod("GuardTendency", Private);
            float before = (float)guard.Invoke(npcs, new object[] { 1 });
            model.GetType().GetProperty("RemainingTime").SetValue(model, 0.1f);
            Assert.That((float)guard.Invoke(npcs, new object[] { 1 }), Is.LessThan(before));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_CommittedSwingKeepsDirectionAndCanMissTargetWhoDodges()
        {
            var npc = Character(1); var player = Character(0);
            Call(npc, "Teleport", CellToWorld(new GridPosition(10, 2)));
            Call(player, "Teleport", CellToWorld(new GridPosition(11, 2)));
            Physics.SyncTransforms();
            var tick = npcs.GetType().GetMethod("TickAttack", Private);
            tick.Invoke(npcs, new object[] { 1, 0.23f });
            float duration = (float)npcs.GetType().GetProperty("WindupDuration", Private).GetValue(npcs);
            tick.Invoke(npcs, new object[] { 1, duration + 0.01f });
            Vector3 locked = (Vector3)Call(npcs, "WindupDirection", 1);
            int health = model.Participants[0].Health;
            player.transform.position = npc.transform.position + Vector3.forward;
            Physics.SyncTransforms();
            tick.Invoke(npcs, new object[] { 1, 0.1f });
            Assert.That(Vector3.Angle(locked, (Vector3)Call(npcs, "WindupDirection", 1)), Is.LessThan(0.01f));
            tick.Invoke(npcs, new object[] { 1, 0.2f });
            Assert.That((bool)Call(npcs, "IsWindingUp", 1), Is.False);
            Assert.That(model.Participants[0].Health, Is.EqualTo(health));
            Assert.That((float[])npcs.GetType().GetField("decisionRecovery", Private).GetValue(npcs), Has.Some.GreaterThan(0f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_CoinFocusDelaysCombatButAllowsCloseDefence()
        {
            var npc = Character(1); var player = Character(0);
            Call(npc, "Teleport", CellToWorld(new GridPosition(10, 2)));
            Call(player, "Teleport", CellToWorld(new GridPosition(11, 2)));
            Physics.SyncTransforms();
            var type = npcs.GetType();
            ((float[])type.GetField("coinFocusRemaining", Private).GetValue(npcs))[1] = 1f;
            var tick = type.GetMethod("TickAttack", Private);
            player.transform.position = npc.transform.position + Vector3.right * 1.5f;
            Physics.SyncTransforms();
            Assert.That((bool)tick.Invoke(npcs, new object[] { 1, 0.3f }), Is.False);
            player.transform.position = npc.transform.position + Vector3.right * 0.8f;
            Physics.SyncTransforms();
            Assert.That((bool)tick.Invoke(npcs, new object[] { 1, 0.3f }), Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_WindupIsCancelledWhenPathIsReset()
        {
            Call(Character(1), "Teleport", CellToWorld(new GridPosition(10, 2)));
            Call(Character(0), "Teleport", CellToWorld(new GridPosition(11, 2)));
            Physics.SyncTransforms();
            Call(npcs, "Tick", 1, 0.23f);
            Assert.That((bool)Call(npcs, "IsWindingUp", 1), Is.True);
            Call(npcs, "ResetPath", 1);
            Assert.That((bool)Call(npcs, "IsWindingUp", 1), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_RoutesAroundFixedMineToCoin()
        {
            var start = new GridPosition(5, 7);
            var target = new GridPosition(5, 13);
            Call(Character(1), "Teleport", CellToWorld(start));
            Call(coins, "Drop", target, 1);
            Physics.SyncTransforms();
            var path = new System.Collections.Generic.List<GridPosition>();
            bool found = (bool)npcs.GetType().GetMethod("FindPath", Private).Invoke(npcs, new object[] { 1, false, path });
            Assert.That(found, Is.True);
            Assert.That(path.Count, Is.GreaterThan(6), "The west mine at (5,10) forces a detour around its cell.");
            Assert.That(path.Last(), Is.EqualTo(target));
            Assert.That(path.All(p => !model.Grid.IsBlocked(p)), Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_TurnsAtWaypointWithoutDiagonalMovement()
        {
            var spawn = model.Participants[1].Spawn;
            int dx = spawn.X < 10 ? 1 : -1;
            int dy = spawn.Y < 10 ? 1 : -1;
            var corner = new GridPosition(spawn.X + dx, spawn.Y);
            var target = new GridPosition(spawn.X + dx, spawn.Y + dy);
            Assert.That((bool)Call(match, "IsBlocked", corner), Is.False);
            Assert.That((bool)Call(match, "IsBlocked", target), Is.False);
            Call(coins, "Drop", target, 1);
            var paths = (System.Collections.IList[])npcs.GetType().GetField("paths", Private).GetValue(npcs);
            paths[1].Clear();
            ((GridPosition[])npcs.GetType().GetField("pathOrigins", Private).GetValue(npcs))[1] = spawn;
            paths[1].Add(corner);
            paths[1].Add(target);
            var npc = Character(1);
            float deadline = Time.realtimeSinceStartup + 5f;
            while (model.Grid.OwnerAt(target) != 1 && Time.realtimeSinceStartup < deadline)
            {
                Vector3 before = npc.transform.position;
                Call(npcs, "Tick", 1, 0.05f);
                Vector3 delta = npc.transform.position - before;
                Assert.That(Mathf.Abs(delta.x) < 0.001f || Mathf.Abs(delta.z) < 0.001f, Is.True, "NPC moved diagonally.");
                yield return null;
            }
            Assert.That(model.Grid.OwnerAt(target), Is.EqualTo(1), "NPC did not reach the cell after turning.");
        }

        [UnityTest]
        public IEnumerator Npc_MovesTowardCoinAndPaintsNewCell()
        {
            var spawn = model.Participants[1].Spawn;
            int dx = spawn.X < 10 ? 1 : -1;
            var next = new GridPosition(spawn.X + dx, spawn.Y);
            var target = new GridPosition(spawn.X + 2 * dx, spawn.Y);
            Assert.That((bool)Call(match, "IsBlocked", next), Is.False, "Chosen NPC intermediate cell is blocked.");
            Assert.That((bool)Call(match, "IsBlocked", target), Is.False, "Chosen NPC target is blocked.");
            Call(coins, "Drop", target, 1);
            Assert.That((bool)Call(coins, "HasCoin", target), Is.True);
            var character = Character(1);
            // This test asserts coin pursuit rather than the Explorer's random exploration choice.
            var personalities = (Array)npcs.GetType().GetField("personalities", Private).GetValue(npcs);
            personalities.SetValue(Enum.Parse(personalities.GetType().GetElementType(), "TreasureHunter"), 1);
            var start = character.transform.position;
            Physics.SyncTransforms();
            float deadline = Time.realtimeSinceStartup + 5f;
            while (model.Grid.OwnerAt(next) != 1 && Time.realtimeSinceStartup < deadline)
            {
                Call(npcs, "Tick", 1, 0.05f);
                yield return null;
            }
            Assert.That(Vector3.Distance(start, character.transform.position), Is.GreaterThan(0.1f), "NPC did not move toward the coin.");
            Assert.That(model.Grid.OwnerAt(next), Is.EqualTo(1), $"NPC did not paint the intermediate cell within five seconds. position={character.transform.position}, target={CellToWorld(target)}, personality={Call(npcs, "PersonalityCode", 1)}, retries={((float[])npcs.GetType().GetField("retries", Private).GetValue(npcs))[1]}, escape={((float[])npcs.GetType().GetField("escapeRemaining", Private).GetValue(npcs))[1]}.");
        }

        [UnityTest]
        public IEnumerator StaticObstacle_BlocksWithoutDamage()
        {
            var obstacle = arena.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .SingleOrDefault(t => t.name == "Static Obstacle 01");
            Assert.That(obstacle, Is.Not.Null);
            var wallType = Type.GetType("EachOneCoin.Gameplay.ArenaWall, Assembly-CSharp", true);
            Assert.That(obstacle.GetComponent(wallType), Is.Not.Null);
            var collider = obstacle.GetComponent<BoxCollider>();
            Assert.That(collider, Is.Not.Null);
            Assert.That(collider.enabled && !collider.isTrigger, Is.True);
            var character = Character(0);
            var start = obstacle.position + Vector3.left * 1.2f;
            start.y = 0f;
            Call(character, "Teleport", start);
            Physics.SyncTransforms();
            var beforeHealth = model.Participants[0].Health;
            var beforeMaxHealth = model.Participants[0].MaxHealth;
            Call(character, "Move", Vector3.right * 1.2f);
            yield return null;
            Assert.That(character.transform.position.x, Is.LessThan(obstacle.position.x - 0.4f));
            Assert.That(model.Participants[0].Health, Is.EqualTo(beforeHealth));
            Assert.That(model.Participants[0].MaxHealth, Is.EqualTo(beforeMaxHealth));
            Assert.That((bool)Get(character, "IsKnockedBack"), Is.False);
        }

        [UnityTest]
        public IEnumerator MovingObstacle_ContactReducesMaxHealth()
        {
            var obstacle = arena.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .SingleOrDefault(t => t.name == "Moving Obstacle 01");
            Assert.That(obstacle, Is.Not.Null, "Moving Obstacle 01 must exist in ArenaScene.");
            var patrolType = Type.GetType("LinearPatrolObstacle, Assembly-CSharp", true);
            var lethalObstacleType = Type.GetType("LethalObstacle, Assembly-CSharp", true);
            Assert.That(obstacle.GetComponent(patrolType), Is.Not.Null, "Moving Obstacle 01 must have LinearPatrolObstacle.");
            Assert.That(obstacle.GetComponent(lethalObstacleType), Is.Not.Null, "Moving Obstacle 01 must have LethalObstacle.");
            var boxCollider = obstacle.GetComponent<BoxCollider>();
            Assert.That(boxCollider, Is.Not.Null, "Moving Obstacle 01 must have BoxCollider.");
            Assert.That(boxCollider.enabled, Is.True, "Moving Obstacle 01 BoxCollider must be enabled.");

            var character = Character(0);
            int hits = 0;
            var obstacleHitEvent = match.GetType().GetEvent("ObstacleHit");
            Assert.That(obstacleHitEvent, Is.Not.Null, "MatchCoordinator must expose ObstacleHit.");
            Action<int> handler = id => { if (id == 0) hits++; };
            obstacleHitEvent.AddEventHandler(match, handler);
            try
            {
                var startPosition = obstacle.position + Vector3.back * 1.2f;
                startPosition.y = 0f;
                Call(character, "Teleport", startPosition);
                Physics.SyncTransforms();

                Call(character, "Move", Vector3.forward * 1.2f);
                Assert.That(model.Participants[0].MaxHealth, Is.EqualTo(2));
                Assert.That(model.Participants[0].Health, Is.EqualTo(2));
                Assert.That(hits, Is.EqualTo(1));
            }
            finally { obstacleHitEvent.RemoveEventHandler(match, handler); }
            yield return null;
        }
    }
}
