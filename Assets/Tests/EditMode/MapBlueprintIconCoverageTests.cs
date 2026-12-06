using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Tests.EditMode
{
    public sealed class MapBlueprintIconCoverageTests
    {
        private const string IconCatalogAssetPath = "Assets/Data/Maps/ArenaMapBlueprintIconCatalog.asset";
        private const string MapCatalogAssetPath = "Assets/Data/Maps/ArenaMapCatalog.asset";
        private const string BoardPiecesFolder = "Assets/Data/Maps/BoardPieces";
        private const string BlueprintPreviewPrefabPath = "Assets/Prefabs/UI/Common/MapBlueprintPreview.prefab";
        private const string SinglePlayerPrefabPath = "Assets/Prefabs/UI/Boot/SinglePlayerPanel.prefab";
        private const string ReplayPrefabPath = "Assets/Prefabs/UI/Boot/ReplayPanel.prefab";
        private const string ExpectedPhase3MenuPath = "EachOneCoin/Setup/MainMenu/Apply Phase 3 (Map Blueprint + SinglePlayer + Replay)";

        private static Type ResolveRuntimeType(string fullName)
        {
            return Type.GetType(fullName + ", Assembly-CSharp", true);
        }

        private static Type ResolveEditorType(string fullName)
        {
            return Type.GetType(fullName + ", Assembly-CSharp-Editor", true);
        }

        [Test]
        public void ArenaMapBlueprintLayout_ColumnMajorNorthUpAndBoardPieceRotation_AreConsistent()
        {
            Type mapDefType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaMapDefinition");
            Type cellType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaMapCell");
            Type terrainType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaTerrain");
            Type pieceDefType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaBoardPieceDefinition");
            Type piecePlacementType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaBoardPiecePlacement");
            Type mountType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaBoardPieceMount");
            Type iconCatalogType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaMapBlueprintIconCatalog");
            Type layoutType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaMapBlueprintLayout");

            var disposables = new List<UnityEngine.Object>();
            try
            {
                Sprite holeSprite = CreateTrackedSprite(disposables);
                Sprite rampSprite = CreateTrackedSprite(disposables);
                Sprite stepSprite = CreateTrackedSprite(disposables);
                Sprite bridgeSprite = CreateTrackedSprite(disposables);
                Sprite screensSprite = CreateTrackedSprite(disposables);
                Sprite spawnSprite = CreateTrackedSprite(disposables);
                Sprite mineSprite = CreateTrackedSprite(disposables);
                Sprite fallbackSprite = CreateTrackedSprite(disposables);

                ScriptableObject narrowBridge = CreateTrackedSo(pieceDefType, disposables);
                SetField(narrowBridge, "displayName", "窄桥");
                SetField(narrowBridge, "mount", Enum.Parse(mountType, "Bridge"));
                SetField(narrowBridge, "size", new Vector2Int(1, 2));

                ScriptableObject staggeredScreens = CreateTrackedSo(pieceDefType, disposables);
                SetField(staggeredScreens, "displayName", "错位挡板");
                SetField(staggeredScreens, "mount", Enum.Parse(mountType, "Obstacle"));
                SetField(staggeredScreens, "size", new Vector2Int(2, 1));

                ScriptableObject catalog = CreateTrackedSo(iconCatalogType, disposables);
                PopulateIconCatalog(
                    catalog,
                    new[]
                    {
                        new TerrainEntrySpec("Hole", holeSprite, "深坑", true),
                        new TerrainEntrySpec("Ramp", rampSprite, "坡道", true),
                        new TerrainEntrySpec("Step", stepSprite, "台阶", true)
                    },
                    Array.Empty<ObjectEntrySpec>(),
                    new[]
                    {
                        new PieceEntrySpec(narrowBridge, bridgeSprite, "窄桥", true),
                        new PieceEntrySpec(staggeredScreens, screensSprite, "错位挡板", true)
                    },
                    spawnSprite,
                    mineSprite,
                    fallbackSprite);

                const int width = 6;
                const int height = 4;
                ScriptableObject map = CreateTrackedSo(mapDefType, disposables);
                SetField(map, "width", width);
                SetField(map, "height", height);
                SetField(map, "spawns", Array.Empty<Vector2Int>());
                SetField(map, "mines", Array.Empty<Vector2Int>());

                Array cells = Array.CreateInstance(cellType, width * height);
                object groundEnum = Enum.Parse(terrainType, "Ground");
                for (int i = 0; i < cells.Length; i++)
                {
                    object c = Activator.CreateInstance(cellType);
                    cellType.GetField("terrain").SetValue(c, groundEnum);
                    cells.SetValue(c, i);
                }

                // 列主序 gx * height + gy：分别在 (1,0)、(1,3)、(0,2) 布置地形
                SetCell(cells, cellType, width, height, 1, 0, Enum.Parse(terrainType, "Ramp"), 0, 1);
                SetCell(cells, cellType, width, height, 1, 3, Enum.Parse(terrainType, "Step"), 0, 0);
                SetCell(cells, cellType, width, height, 0, 2, Enum.Parse(terrainType, "Hole"), 0, 0);
                SetField(map, "cells", cells);

                Array pieces = Array.CreateInstance(piecePlacementType, 2);
                object p0 = Activator.CreateInstance(piecePlacementType);
                piecePlacementType.GetField("piece").SetValue(p0, narrowBridge);
                piecePlacementType.GetField("origin").SetValue(p0, new Vector2Int(2, 1));
                piecePlacementType.GetField("direction").SetValue(p0, 1);
                pieces.SetValue(p0, 0);

                object p1 = Activator.CreateInstance(piecePlacementType);
                piecePlacementType.GetField("piece").SetValue(p1, staggeredScreens);
                piecePlacementType.GetField("origin").SetValue(p1, new Vector2Int(3, 2));
                piecePlacementType.GetField("direction").SetValue(p1, 1);
                pieces.SetValue(p1, 1);
                SetField(map, "boardPieces", pieces);

                MethodInfo buildMethod = layoutType.GetMethod("Build", BindingFlags.Public | BindingFlags.Static);
                Assert.That(buildMethod, Is.Not.Null);

                object result = buildMethod.Invoke(null, new object[] { map, catalog, new Vector2(240f, 160f), 22f });
                Assert.That(GetMember<int>(result, "Width"), Is.EqualTo(width));
                Assert.That(GetMember<int>(result, "Height"), Is.EqualTo(height));

                float cellSize = GetMember<float>(result, "CellSize");
                Vector2 boardSize = GetMember<Vector2>(result, "BoardSize");
                Assert.That(cellSize, Is.EqualTo(22f).Within(0.01f));
                Assert.That(boardSize, Is.EqualTo(new Vector2(width * cellSize, height * cellSize)));

                IList placements = GetMember<IList>(result, "Placements");
                Assert.That(placements.Count, Is.EqualTo(5));

                object rampPlacement = FindPlacementByIcon(placements, rampSprite);
                object stepPlacement = FindPlacementByIcon(placements, stepSprite);
                object holePlacement = FindPlacementByIcon(placements, holeSprite);
                object bridgePlacement = FindPlacementByIcon(placements, bridgeSprite);
                object screensPlacement = FindPlacementByIcon(placements, screensSprite);

                Assert.That(rampPlacement, Is.Not.Null);
                Assert.That(stepPlacement, Is.Not.Null);
                Assert.That(holePlacement, Is.Not.Null);
                Assert.That(bridgePlacement, Is.Not.Null);
                Assert.That(screensPlacement, Is.Not.Null);

                // Unity UI +Y 朝北：同列 gx=1 中 gy=3 的 localY 必须严格大于 gy=0
                Vector2 rampPos = GetMember<Vector2>(rampPlacement, "LocalPosition");
                Vector2 stepPos = GetMember<Vector2>(stepPlacement, "LocalPosition");
                Vector2 holePos = GetMember<Vector2>(holePlacement, "LocalPosition");

                Assert.That(stepPos.y, Is.GreaterThan(rampPos.y), "Unity UI +Y 朝北，gy=3 必须位于 gy=0 上方");
                Assert.That(rampPos.x, Is.EqualTo(CellLocalX(1, cellSize, boardSize.x)).Within(0.01f));
                Assert.That(rampPos.y, Is.EqualTo(CellLocalY(0, cellSize, boardSize.y)).Within(0.01f));
                Assert.That(GetMember<float>(rampPlacement, "RotationZ"), Is.EqualTo(-90f).Within(0.01f));

                Assert.That(holePos.x, Is.EqualTo(CellLocalX(0, cellSize, boardSize.x)).Within(0.01f));
                Assert.That(holePos.y, Is.EqualTo(CellLocalY(2, cellSize, boardSize.y)).Within(0.01f));

                // NarrowBridge (1x2) @ origin=(2,1), dir=1 -> Footprint=(2,1,2,1), center=(3.0, 1.5)
                Vector2 bridgePos = GetMember<Vector2>(bridgePlacement, "LocalPosition");
                Vector2 bridgeSize = GetMember<Vector2>(bridgePlacement, "Size");
                Assert.That(bridgePos.x, Is.EqualTo(3.0f * cellSize - boardSize.x * 0.5f).Within(0.01f));
                Assert.That(bridgePos.y, Is.EqualTo(1.5f * cellSize - boardSize.y * 0.5f).Within(0.01f));
                Assert.That(bridgeSize, Is.EqualTo(new Vector2(1f * cellSize, 2f * cellSize)));
                Assert.That(GetMember<float>(bridgePlacement, "RotationZ"), Is.EqualTo(-90f).Within(0.01f));

                // StaggeredScreens (2x1) @ origin=(3,2), dir=1 -> Footprint=(3,2,1,2), center=(3.5, 3.0)
                Vector2 screensPos = GetMember<Vector2>(screensPlacement, "LocalPosition");
                Vector2 screensSize = GetMember<Vector2>(screensPlacement, "Size");
                Assert.That(screensPos.x, Is.EqualTo(3.5f * cellSize - boardSize.x * 0.5f).Within(0.01f));
                Assert.That(screensPos.y, Is.EqualTo(3.0f * cellSize - boardSize.y * 0.5f).Within(0.01f));
                Assert.That(screensSize, Is.EqualTo(new Vector2(2f * cellSize, 1f * cellSize)));
                Assert.That(GetMember<float>(screensPlacement, "RotationZ"), Is.EqualTo(-90f).Within(0.01f));
            }
            finally
            {
                DestroyTrackedObjects(disposables);
            }
        }

        [Test]
        public void ArenaMapBlueprintLayout_PatrolTracksRectangularAspectDynamicLegendAndFallback_WorkCorrectly()
        {
            Type mapDefType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaMapDefinition");
            Type cellType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaMapCell");
            Type terrainType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaTerrain");
            Type mapObjType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaMapObject");
            Type objGroupType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaMapObjectGroup");
            Type iconCatalogType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaMapBlueprintIconCatalog");
            Type layoutType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaMapBlueprintLayout");

            var disposables = new List<UnityEngine.Object>();
            try
            {
                Sprite groundSprite = CreateTrackedSprite(disposables);
                Sprite holeSprite = CreateTrackedSprite(disposables);
                Sprite slowSprite = CreateTrackedSprite(disposables);
                Sprite movingSprite = CreateTrackedSprite(disposables);
                Sprite spawnSprite = CreateTrackedSprite(disposables);
                Sprite mineSprite = CreateTrackedSprite(disposables);
                Sprite fallbackSprite = CreateTrackedSprite(disposables);

                // 故意省略 Wall 图标以验证 UnknownPlacement 兜底
                ScriptableObject catalog = CreateTrackedSo(iconCatalogType, disposables);
                PopulateIconCatalog(
                    catalog,
                    new[]
                    {
                        new TerrainEntrySpec("Ground", groundSprite, "平地", false),
                        new TerrainEntrySpec("Hole", holeSprite, "深坑", true),
                        new TerrainEntrySpec("Slow", slowSprite, "减速", true)
                    },
                    new[]
                    {
                        new ObjectEntrySpec("MovingObstacle", movingSprite, "巡逻滑块", true)
                    },
                    Array.Empty<PieceEntrySpec>(),
                    spawnSprite,
                    mineSprite,
                    fallbackSprite);

                const int width = 21;
                const int height = 13;
                ScriptableObject map = CreateTrackedSo(mapDefType, disposables);
                SetField(map, "width", width);
                SetField(map, "height", height);
                SetField(map, "spawns", new[] { new Vector2Int(1, 1), new Vector2Int(19, 11) });
                SetField(map, "mines", new[] { new Vector2Int(10, 6) });

                Array cells = Array.CreateInstance(cellType, width * height);
                object groundEnum = Enum.Parse(terrainType, "Ground");
                for (int i = 0; i < cells.Length; i++)
                {
                    object c = Activator.CreateInstance(cellType);
                    cellType.GetField("terrain").SetValue(c, groundEnum);
                    cells.SetValue(c, i);
                }

                // 2 个深坑（测试动态去重图例）、1 个高程平地（不入图例）、1 个未注册 Wall（触发兜底）
                SetCell(cells, cellType, width, height, 2, 2, Enum.Parse(terrainType, "Hole"), 0, 0);
                SetCell(cells, cellType, width, height, 3, 2, Enum.Parse(terrainType, "Hole"), 0, 0);
                SetCell(cells, cellType, width, height, 4, 2, groundEnum, 1, 0);
                SetCell(cells, cellType, width, height, 5, 2, Enum.Parse(terrainType, "Wall"), 0, 0);
                SetField(map, "cells", cells);

                Array objects = Array.CreateInstance(mapObjType, 1);
                object patrolObj = Activator.CreateInstance(mapObjType);
                mapObjType.GetField("id").SetValue(patrolObj, "patrol_test");
                mapObjType.GetField("group").SetValue(patrolObj, Enum.Parse(objGroupType, "Moving"));
                mapObjType.GetField("position").SetValue(patrolObj, new Vector3(-2f, 0f, 1f));
                mapObjType.GetField("overridePatrolEndOffset").SetValue(patrolObj, true);
                mapObjType.GetField("patrolEndOffset").SetValue(patrolObj, new Vector3(4f, 0f, 2f));
                objects.SetValue(patrolObj, 0);
                SetField(map, "objects", objects);

                MethodInfo buildMethod = layoutType.GetMethod("Build", BindingFlags.Public | BindingFlags.Static);
                object result = buildMethod.Invoke(null, new object[] { map, catalog, new Vector2(560f, 440f), 24f });

                float cellSize = GetMember<float>(result, "CellSize");
                Vector2 boardSize = GetMember<Vector2>(result, "BoardSize");
                Assert.That(boardSize.x, Is.GreaterThan(boardSize.y), "21x13 横向矩形图必须保持 BoardSize.x > BoardSize.y");
                Assert.That(boardSize.x / boardSize.y, Is.EqualTo(21f / 13f).Within(0.01f));

                IList tracks = GetMember<IList>(result, "PatrolTracks");
                Assert.That(tracks.Count, Is.EqualTo(1));
                Vector2 expectedStart = new Vector2(-2f * cellSize, 1f * cellSize);
                Vector2 expectedEnd = new Vector2(2f * cellSize, 3f * cellSize);
                Assert.That(GetMember<Vector2>(tracks[0], "StartLocal").x, Is.EqualTo(expectedStart.x).Within(0.01f));
                Assert.That(GetMember<Vector2>(tracks[0], "StartLocal").y, Is.EqualTo(expectedStart.y).Within(0.01f));
                Assert.That(GetMember<Vector2>(tracks[0], "EndLocal").x, Is.EqualTo(expectedEnd.x).Within(0.01f));
                Assert.That(GetMember<Vector2>(tracks[0], "EndLocal").y, Is.EqualTo(expectedEnd.y).Within(0.01f));

                IList placements = GetMember<IList>(result, "Placements");
                object movingPlacement = FindPlacementByIcon(placements, movingSprite);
                Assert.That(movingPlacement, Is.Not.Null);
                float expectedAngle = Mathf.Atan2(expectedEnd.y - expectedStart.y, expectedEnd.x - expectedStart.x) * Mathf.Rad2Deg;
                Assert.That(GetMember<float>(movingPlacement, "RotationZ"), Is.EqualTo(expectedAngle).Within(0.1f));

                bool hasFallback = false;
                for (int i = 0; i < placements.Count; i++)
                {
                    if (GetMember<bool>(placements[i], "IsFallback"))
                    {
                        hasFallback = true;
                        Assert.That(GetMember<Sprite>(placements[i], "Icon"), Is.EqualTo(fallbackSprite));
                    }
                }
                Assert.That(hasFallback, Is.True, "未映射地形 Wall 必须生成 UnknownPlacement 兜底槽");

                IList legend = GetMember<IList>(result, "LegendItems");
                var keys = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < legend.Count; i++)
                {
                    string key = GetMember<string>(legend[i], "Key");
                    Assert.That(keys.Add(key), Is.True, "图例存在重复 Key: " + key);
                    Assert.That(key, Is.Not.EqualTo("Terrain_Ground"), "图例不得包含 Terrain_Ground");
                }
                Assert.That(keys.Count, Is.GreaterThanOrEqualTo(4), "应包含深坑、出生点、金矿、巡逻滑块等去重图例");
            }
            finally
            {
                DestroyTrackedObjects(disposables);
            }
        }

        [Test]
        public void SinglePlayerAndReplayHosts_AreDecoupledFromBootMenu_WithSingleInitializeOverload()
        {
            Type bootMenuType = ResolveRuntimeType("BootMenu");
            Type spHostType = ResolveRuntimeType("EachOneCoin.Gameplay.Boot.IBootSinglePlayerHost");
            Type replayHostType = ResolveRuntimeType("EachOneCoin.Gameplay.Boot.IBootReplayHost");
            Type transitionHostType = ResolveRuntimeType("EachOneCoin.Gameplay.Boot.IBootTransitionHost");
            Type spMenuType = ResolveRuntimeType("SinglePlayerMenuUI");
            Type replayBrowserType = ResolveRuntimeType("EachOneCoin.Gameplay.Replay.ReplayBrowser");
            Type catalogType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaMapCatalog");

            Assert.That(spHostType.IsInterface, Is.True);
            Assert.That(replayHostType.IsInterface, Is.True);
            Assert.That(spHostType.IsAssignableFrom(bootMenuType), Is.True, "BootMenu 必须实现 IBootSinglePlayerHost");
            Assert.That(replayHostType.IsAssignableFrom(bootMenuType), Is.True, "BootMenu 必须实现 IBootReplayHost");

            Assert.That(transitionHostType.GetMethod("RequestCloseSinglePlayer", new[] { typeof(Action) }), Is.Not.Null);
            Assert.That(transitionHostType.GetMethod("RequestCloseReplay", new[] { typeof(Action) }), Is.Not.Null);

            const BindingFlags allInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            FieldInfo[] spFields = spMenuType.GetFields(allInstance);
            for (int i = 0; i < spFields.Length; i++)
            {
                Assert.That(spFields[i].FieldType, Is.Not.EqualTo(bootMenuType),
                    "SinglePlayerMenuUI 不得直接持有 BootMenu 字段: " + spFields[i].Name);
            }
            MethodInfo[] spInits = Array.FindAll(
                spMenuType.GetMethods(allInstance | BindingFlags.DeclaredOnly),
                m => m.Name == "Initialize");
            Assert.That(spInits.Length, Is.EqualTo(1), "SinglePlayerMenuUI.Initialize 必须仅保留单一重载");
            ParameterInfo[] spParams = spInits[0].GetParameters();
            Assert.That(spParams.Length, Is.EqualTo(2));
            Assert.That(spParams[0].ParameterType, Is.EqualTo(spHostType));
            Assert.That(spParams[1].ParameterType, Is.EqualTo(catalogType));

            FieldInfo[] replayFields = replayBrowserType.GetFields(allInstance);
            for (int i = 0; i < replayFields.Length; i++)
            {
                Assert.That(replayFields[i].FieldType, Is.Not.EqualTo(bootMenuType),
                    "ReplayBrowser 不得直接持有 BootMenu 字段: " + replayFields[i].Name);
            }
            MethodInfo[] replayInits = Array.FindAll(
                replayBrowserType.GetMethods(allInstance | BindingFlags.DeclaredOnly),
                m => m.Name == "Initialize");
            Assert.That(replayInits.Length, Is.EqualTo(1), "ReplayBrowser.Initialize 必须仅保留单一重载");
            ParameterInfo[] replayParams = replayInits[0].GetParameters();
            Assert.That(replayParams.Length, Is.EqualTo(1));
            Assert.That(replayParams[0].ParameterType, Is.EqualTo(replayHostType));
        }

        [Test]
        public void BootSingleAndReplaySetupUtility_ExposesExpectedMenuPathAndMethods()
        {
            Type utilityType = ResolveEditorType("EachOneCoin.Editor.BootSingleAndReplaySetupUtility");

            MethodInfo applyAll = utilityType.GetMethod("ApplyAllPhase3", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
            Assert.That(applyAll, Is.Not.Null, "缺少公开静态方法 ApplyAllPhase3()");

            MenuItem menuAttr = Attribute.GetCustomAttribute(applyAll, typeof(MenuItem)) as MenuItem;
            Assert.That(menuAttr, Is.Not.Null, "ApplyAllPhase3 必须挂载 [MenuItem]");
            Assert.That(menuAttr.menuItem, Is.EqualTo(ExpectedPhase3MenuPath));

            Assert.That(utilityType.GetMethod("EnsureMapBlueprintAssets", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null), Is.Not.Null);
            Assert.That(utilityType.GetMethod("ApplySinglePlayerPanel", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null), Is.Not.Null);
            Assert.That(utilityType.GetMethod("ApplyReplayPanel", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null), Is.Not.Null);
        }

        [Test]
        public void IconCatalogAnd7ArenaMaps_WhenAssetsExist_HaveFullCoverageAndZeroFallback()
        {
            Type iconCatalogType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaMapBlueprintIconCatalog");
            ScriptableObject iconCatalog = AssetDatabase.LoadAssetAtPath(IconCatalogAssetPath, iconCatalogType) as ScriptableObject;
            if (iconCatalog == null) return;

            Type terrainType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaTerrain");
            Type objectKindType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaMapObjectVisualKind");
            Type pieceDefType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaBoardPieceDefinition");
            Type mapCatalogType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaMapCatalog");
            Type layoutType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaMapBlueprintLayout");

            MethodInfo tryTerrain = iconCatalogType.GetMethod("TryResolveTerrain", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo tryObject = iconCatalogType.GetMethod("TryResolveObject", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo tryPiece = iconCatalogType.GetMethod("TryResolveBoardPiece", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo resolveFallback = iconCatalogType.GetMethod("ResolveFallback", BindingFlags.Public | BindingFlags.Instance);

            var catalogSo = new SerializedObject(iconCatalog);
            Assert.That(catalogSo.FindProperty("spawnIcon")?.objectReferenceValue as Sprite, Is.Not.Null, "spawnIcon 缺失");
            Assert.That(catalogSo.FindProperty("mineIcon")?.objectReferenceValue as Sprite, Is.Not.Null, "mineIcon 缺失");
            Assert.That(catalogSo.FindProperty("unknownPlacementIcon")?.objectReferenceValue as Sprite, Is.Not.Null, "unknownPlacementIcon 缺失");

            object[] fallbackArgs = { null };
            Assert.That(resolveFallback.Invoke(iconCatalog, fallbackArgs) as Sprite, Is.Not.Null, "ResolveFallback 返回空 Sprite");

            Array terrains = Enum.GetValues(terrainType);
            Assert.That(terrains.Length, Is.EqualTo(6));
            for (int i = 0; i < terrains.Length; i++)
            {
                object[] args = { terrains.GetValue(i), null, null, false };
                bool ok = (bool)tryTerrain.Invoke(iconCatalog, args);
                Assert.That(ok, Is.True, "地形图标未注册: " + terrains.GetValue(i));
                Assert.That(args[1] as Sprite, Is.Not.Null, "地形图标 Sprite 为空: " + terrains.GetValue(i));
            }

            Array objectKinds = Enum.GetValues(objectKindType);
            Assert.That(objectKinds.Length, Is.EqualTo(4));
            for (int i = 0; i < objectKinds.Length; i++)
            {
                object[] args = { objectKinds.GetValue(i), null, null, false };
                bool ok = (bool)tryObject.Invoke(iconCatalog, args);
                Assert.That(ok, Is.True, "对象图标未注册: " + objectKinds.GetValue(i));
                Assert.That(args[1] as Sprite, Is.Not.Null, "对象图标 Sprite 为空: " + objectKinds.GetValue(i));
            }

            string[] pieceFiles = Directory.GetFiles(BoardPiecesFolder, "*.asset", SearchOption.TopDirectoryOnly);
            Assert.That(pieceFiles.Length, Is.EqualTo(14), "BoardPieces 资产数量应为 14");
            for (int i = 0; i < pieceFiles.Length; i++)
            {
                string assetPath = pieceFiles[i].Replace('\\', '/');
                UnityEngine.Object piece = AssetDatabase.LoadAssetAtPath(assetPath, pieceDefType);
                Assert.That(piece, Is.Not.Null, "无法加载拼板资产: " + assetPath);
                object[] args = { piece, null, null, false };
                bool ok = (bool)tryPiece.Invoke(iconCatalog, args);
                Assert.That(ok, Is.True, "拼板未在 IconCatalog 注册: " + assetPath);
                Assert.That(args[1] as Sprite, Is.Not.Null, "拼板图标 Sprite 为空: " + assetPath);
            }

            UnityEngine.Object mapCatalog = AssetDatabase.LoadAssetAtPath(MapCatalogAssetPath, mapCatalogType);
            Assert.That(mapCatalog, Is.Not.Null, MapCatalogAssetPath);
            Array maps = mapCatalogType.GetProperty("Maps", BindingFlags.Public | BindingFlags.Instance).GetValue(mapCatalog) as Array;
            Assert.That(maps, Is.Not.Null);
            Assert.That(maps.Length, Is.EqualTo(7), "ArenaMapCatalog 实机地图数量应为 7");

            MethodInfo buildMethod = layoutType.GetMethod("Build", BindingFlags.Public | BindingFlags.Static);
            for (int m = 0; m < maps.Length; m++)
            {
                UnityEngine.Object mapAsset = maps.GetValue(m) as UnityEngine.Object;
                Assert.That(mapAsset, Is.Not.Null, "ArenaMapCatalog[" + m + "] 为空");

                object layout = buildMethod.Invoke(null, new object[] { mapAsset, iconCatalog, new Vector2(560f, 440f), 24f });
                Vector2 boardSize = GetMember<Vector2>(layout, "BoardSize");
                Assert.That(boardSize.x, Is.GreaterThan(0f));
                Assert.That(boardSize.y, Is.GreaterThan(0f));

                IList placements = GetMember<IList>(layout, "Placements");
                Assert.That(placements.Count, Is.GreaterThan(0), mapAsset.name + " 蓝图槽位为空");
                for (int p = 0; p < placements.Count; p++)
                {
                    Assert.That(GetMember<bool>(placements[p], "IsFallback"), Is.False,
                        $"{mapAsset.name} 存在未覆盖的兜底图标: {GetMember<string>(placements[p], "Key")}");
                    Assert.That(GetMember<Sprite>(placements[p], "Icon"), Is.Not.Null,
                        $"{mapAsset.name} 槽位 Sprite 为空: {GetMember<string>(placements[p], "Key")}");
                }
            }
        }

        [Test]
        public void SinglePlayerAndReplayPrefabs_WhenUpgraded_HaveValidViewRefsAndAnchorFollowers()
        {
            Type spRefsType = ResolveRuntimeType("EachOneCoin.Gameplay.UI.SinglePlayerPaperViewRefs");
            Type replayRefsType = ResolveRuntimeType("EachOneCoin.Gameplay.UI.ReplayPaperViewRefs");
            Type blueprintViewType = ResolveRuntimeType("EachOneCoin.Gameplay.UI.ArenaMapBlueprintView");
            Type fitterType = ResolveRuntimeType("EachOneCoin.Gameplay.Boot.BootProportionalStageFitter");
            Type followerType = ResolveRuntimeType("EachOneCoin.Gameplay.Boot.BootAnchorFollower");

            GameObject previewPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlueprintPreviewPrefabPath);
            if (previewPrefab != null)
            {
                AssertNoMissingScripts(previewPrefab, BlueprintPreviewPrefabPath);
                Component previewView = previewPrefab.GetComponent(blueprintViewType);
                Assert.That(previewView, Is.Not.Null, "MapBlueprintPreview.prefab 根缺少 ArenaMapBlueprintView");
                var previewSo = new SerializedObject(previewView);
                AssertSerializedRefNotNull(previewSo, "overlayGraphic", "MapBlueprintPreview.ArenaMapBlueprintView");
            }

            GameObject spPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SinglePlayerPrefabPath);
            Assert.That(spPrefab, Is.Not.Null, SinglePlayerPrefabPath);
            AssertNoMissingScripts(spPrefab, SinglePlayerPrefabPath);
            Component spRefs = spPrefab.GetComponent(spRefsType);
            if (spRefs != null)
            {
                Assert.That(spPrefab.activeSelf, Is.False, "SinglePlayerPanel 根必须保持 inactive");
                Assert.That(spPrefab.GetComponentsInChildren<Text>(true).Length, Is.EqualTo(0));

                var spSo = new SerializedObject(spRefs);
                AssertSerializedRefNotNull(spSo, "stageBox", "SinglePlayerPaperViewRefs");
                Component fitter = AssertSerializedRefNotNull(spSo, "stageFitter", "SinglePlayerPaperViewRefs") as Component;
                Assert.That((bool)fitterType.GetProperty("ApplySafeArea").GetValue(fitter), Is.True);
                AssertSerializedRefNotNull(spSo, "returnCornerFold", "SinglePlayerPaperViewRefs");
                AssertSerializedRefNotNull(spSo, "difficultyTacticTipText", "SinglePlayerPaperViewRefs");
                AssertSerializedArrayNotNull(spSo, "difficultyOptionButtons", 3, "SinglePlayerPaperViewRefs");
                AssertSerializedArrayNotNull(spSo, "difficultyOptionBackgrounds", 3, "SinglePlayerPaperViewRefs");
                AssertSerializedArrayNotNull(spSo, "difficultyOptionAccentBars", 3, "SinglePlayerPaperViewRefs");
                AssertSerializedArrayNotNull(spSo, "difficultyOptionLabels", 3, "SinglePlayerPaperViewRefs");

                Component blueprintView = AssertSerializedRefNotNull(spSo, "blueprintView", "SinglePlayerPaperViewRefs") as Component;
                Assert.That(blueprintViewType.IsInstanceOfType(blueprintView), Is.True);
                var bpSo = new SerializedObject(blueprintView);
                AssertSerializedRefNotNull(bpSo, "iconCatalog", "ArenaMapBlueprintView");
                AssertSerializedRefNotNull(bpSo, "boardPlateRect", "ArenaMapBlueprintView");
                AssertSerializedRefNotNull(bpSo, "overlayGraphic", "ArenaMapBlueprintView");
                AssertSerializedRefNotNull(bpSo, "iconLayer", "ArenaMapBlueprintView");
                Component iconTpl = AssertSerializedRefNotNull(bpSo, "iconSlotTemplate", "ArenaMapBlueprintView") as Component;
                Assert.That(iconTpl.gameObject.activeSelf, Is.False, "iconSlotTemplate 必须默认 inactive");
                AssertSerializedRefNotNull(bpSo, "legendContainer", "ArenaMapBlueprintView");
                Component legendTpl = AssertSerializedRefNotNull(bpSo, "legendItemTemplate", "ArenaMapBlueprintView") as Component;
                Assert.That(legendTpl.gameObject.activeSelf, Is.False, "legendItemTemplate 必须默认 inactive");
            }

            GameObject replayPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ReplayPrefabPath);
            Assert.That(replayPrefab, Is.Not.Null, ReplayPrefabPath);
            AssertNoMissingScripts(replayPrefab, ReplayPrefabPath);
            Component replayRefs = replayPrefab.GetComponent(replayRefsType);
            if (replayRefs != null)
            {
                Assert.That(replayPrefab.activeSelf, Is.False, "ReplayPanel 根必须保持 inactive");
                Assert.That(replayPrefab.GetComponentsInChildren<Text>(true).Length, Is.EqualTo(0));

                var rSo = new SerializedObject(replayRefs);
                AssertSerializedRefNotNull(rSo, "stageBox", "ReplayPaperViewRefs");
                Component fitter = AssertSerializedRefNotNull(rSo, "stageFitter", "ReplayPaperViewRefs") as Component;
                Assert.That((bool)fitterType.GetProperty("ApplySafeArea").GetValue(fitter), Is.True);
                AssertSerializedRefNotNull(rSo, "returnCornerFold", "ReplayPaperViewRefs");
                AssertSerializedRefNotNull(rSo, "messageText", "ReplayPaperViewRefs");
                AssertSerializedArrayNotNull(rSo, "rowLabels", 6, "ReplayPaperViewRefs");
                AssertSerializedArrayNotNull(rSo, "rowFavoriteButtons", 6, "ReplayPaperViewRefs");
                AssertSerializedArrayNotNull(rSo, "rowFavoriteLabels", 6, "ReplayPaperViewRefs");
                AssertSerializedArrayNotNull(rSo, "rowDeleteButtons", 6, "ReplayPaperViewRefs");
                AssertSerializedArrayNotNull(rSo, "rowAccentBars", 6, "ReplayPaperViewRefs");
                GameObject confirmRoot = AssertSerializedRefNotNull(rSo, "deleteConfirmationRoot", "ReplayPaperViewRefs") as GameObject;
                Assert.That(confirmRoot.activeSelf, Is.False, "DeleteConfirmation 必须默认 inactive");
                AssertSerializedRefNotNull(rSo, "deleteConfirmationMessage", "ReplayPaperViewRefs");
                AssertSerializedRefNotNull(rSo, "confirmDeleteButton", "ReplayPaperViewRefs");
                AssertSerializedRefNotNull(rSo, "cancelDeleteButton", "ReplayPaperViewRefs");

                Component[] followers = replayPrefab.GetComponentsInChildren(followerType, true);
                Assert.That(followers.Length, Is.GreaterThanOrEqualTo(13), "ReplayPanel 应为标题/提示/6行/翻页/弹窗控件绑定 BootAnchorFollower");
                for (int i = 0; i < followers.Length; i++)
                {
                    var fSo = new SerializedObject(followers[i]);
                    RectTransform slot = fSo.FindProperty("targetSlot")?.objectReferenceValue as RectTransform;
                    Assert.That(slot, Is.Not.Null, "BootAnchorFollower.targetSlot 为空: " + followers[i].gameObject.name);
                    Assert.That(slot.IsChildOf(replayPrefab.transform), Is.True, "BootAnchorFollower.targetSlot 必须位于 ReplayPanel 内");
                }

                string[] followedPaths =
                {
                    "Title",
                    "Message",
                    "ReplayRow0",
                    "ReplayRow1",
                    "ReplayRow2",
                    "ReplayRow3",
                    "ReplayRow4",
                    "ReplayRow5",
                    "Previous",
                    "Next",
                    "DeleteConfirmation/Message",
                    "DeleteConfirmation/Confirm",
                    "DeleteConfirmation/Cancel"
                };
                for (int i = 0; i < followedPaths.Length; i++)
                {
                    Transform node = replayPrefab.transform.Find(followedPaths[i]);
                    Assert.That(node, Is.Not.Null, "ReplayPanel 缺少节点: " + followedPaths[i]);
                    Component follower = node.GetComponent(followerType);
                    Assert.That(follower, Is.Not.Null, "节点缺少 BootAnchorFollower: " + followedPaths[i]);
                    var fSo = new SerializedObject(follower);
                    Assert.That(fSo.FindProperty("targetSlot")?.objectReferenceValue, Is.Not.Null,
                        "节点 BootAnchorFollower.targetSlot 未绑定: " + followedPaths[i]);
                }
            }
        }

        [Test]
        public void ArenaMapBlueprintView_AdaptiveLegend_Switches3To5ColumnsWithAutoSizingAndNoOverflow()
        {
            Type blueprintViewType = ResolveRuntimeType("EachOneCoin.Gameplay.UI.ArenaMapBlueprintView");
            Type mapCatalogType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaMapCatalog");
            Type tmpTextType = Type.GetType("TMPro.TMP_Text, Unity.TextMeshPro", true);

            MethodInfo resolveCols = blueprintViewType.GetMethod("ResolveLegendColumnCount", BindingFlags.Public | BindingFlags.Static);
            Assert.That(resolveCols, Is.Not.Null, "ArenaMapBlueprintView 缺少静态方法 ResolveLegendColumnCount(int)");

            Assert.That((int)resolveCols.Invoke(null, new object[] { 0 }), Is.EqualTo(0));
            Assert.That((int)resolveCols.Invoke(null, new object[] { 1 }), Is.EqualTo(3));
            Assert.That((int)resolveCols.Invoke(null, new object[] { 4 }), Is.EqualTo(3));
            Assert.That((int)resolveCols.Invoke(null, new object[] { 6 }), Is.EqualTo(3));
            Assert.That((int)resolveCols.Invoke(null, new object[] { 7 }), Is.EqualTo(4));
            Assert.That((int)resolveCols.Invoke(null, new object[] { 9 }), Is.EqualTo(4));
            Assert.That((int)resolveCols.Invoke(null, new object[] { 12 }), Is.EqualTo(4));
            Assert.That((int)resolveCols.Invoke(null, new object[] { 13 }), Is.EqualTo(5));
            Assert.That((int)resolveCols.Invoke(null, new object[] { 20 }), Is.EqualTo(5));

            GameObject previewPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlueprintPreviewPrefabPath);
            UnityEngine.Object mapCatalog = AssetDatabase.LoadAssetAtPath(MapCatalogAssetPath, mapCatalogType);
            if (previewPrefab == null || mapCatalog == null) return;

            Array maps = mapCatalogType.GetProperty("Maps", BindingFlags.Public | BindingFlags.Instance).GetValue(mapCatalog) as Array;
            Assert.That(maps, Is.Not.Null);
            Assert.That(maps.Length, Is.EqualTo(7));

            MethodInfo bindSheetFrame = blueprintViewType.GetMethod("BindSheetFrame", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo renderMethod = blueprintViewType.GetMethod("Render", BindingFlags.Public | BindingFlags.Instance);
            PropertyInfo curColsProp = blueprintViewType.GetProperty("CurrentLegendColumns", BindingFlags.Public | BindingFlags.Instance);
            PropertyInfo curFontMaxProp = blueprintViewType.GetProperty("CurrentLegendFontSizeMax", BindingFlags.Public | BindingFlags.Instance);
            PropertyInfo autoSizingProp = tmpTextType.GetProperty("enableAutoSizing", BindingFlags.Public | BindingFlags.Instance);
            PropertyInfo fontMaxProp = tmpTextType.GetProperty("fontSizeMax", BindingFlags.Public | BindingFlags.Instance);
            PropertyInfo fontMinProp = tmpTextType.GetProperty("fontSizeMin", BindingFlags.Public | BindingFlags.Instance);

            var sheetGo = new GameObject("TestBlueprintSheetFrame", typeof(RectTransform));
            try
            {
                RectTransform sheetRt = sheetGo.GetComponent<RectTransform>();
                GameObject previewInstance = UnityEngine.Object.Instantiate(previewPrefab, sheetRt);
                RectTransform previewRt = previewInstance.GetComponent<RectTransform>();
                Component view = previewInstance.GetComponent(blueprintViewType);
                Assert.That(view, Is.Not.Null);

                bindSheetFrame.Invoke(view, new object[] { sheetRt, null });

                var viewSo = new SerializedObject(view);
                var legendContainer = viewSo.FindProperty("legendContainer").objectReferenceValue as RectTransform;
                Assert.That(legendContainer, Is.Not.Null);
                var grid = legendContainer.GetComponent<GridLayoutGroup>();
                Assert.That(grid, Is.Not.Null);

                bool saw3Cols = false;
                bool saw4Cols = false;
                bool saw5Cols = false;

                for (int m = 0; m < maps.Length; m++)
                {
                    UnityEngine.Object mapAsset = maps.GetValue(m) as UnityEngine.Object;
                    object layout = renderMethod.Invoke(view, new object[] { mapAsset });
                    IList legendItems = GetMember<IList>(layout, "LegendItems");
                    int count = legendItems != null ? legendItems.Count : 0;
                    if (count <= 0) continue;

                    int expectedTier = (int)resolveCols.Invoke(null, new object[] { count });
                    int curCols = (int)curColsProp.GetValue(view);
                    float expectedFontMax = (float)curFontMaxProp.GetValue(view);

                    Assert.That(curCols, Is.EqualTo(expectedTier), mapAsset.name + " 图例列档位不匹配");
                    if (curCols == 3) saw3Cols = true;
                    else if (curCols == 4) saw4Cols = true;
                    else if (curCols == 5) saw5Cols = true;

                    Assert.That(grid.constraint, Is.EqualTo(GridLayoutGroup.Constraint.FixedColumnCount), mapAsset.name + " 图例网格必须使用 FixedColumnCount");
                    int actualCols = grid.constraintCount;
                    Assert.That(actualCols, Is.EqualTo(Mathf.Min(expectedTier, count)), mapAsset.name + " 实际列数不匹配");

                    float contentW = previewRt.sizeDelta.x;
                    float gridTotalW = actualCols * grid.cellSize.x
                        + Mathf.Max(0, actualCols - 1) * grid.spacing.x
                        + grid.padding.left + grid.padding.right;
                    Assert.That(gridTotalW, Is.LessThanOrEqualTo(contentW + 0.01f),
                        $"{mapAsset.name} 图例网格总宽 ({gridTotalW}) 超出纸板内容宽度 ({contentW})");

                    int rows = Mathf.CeilToInt((float)count / actualCols);
                    float gridTotalH = rows * grid.cellSize.y
                        + Mathf.Max(0, rows - 1) * grid.spacing.y
                        + grid.padding.top + grid.padding.bottom;
                    Assert.That(gridTotalH, Is.LessThanOrEqualTo(legendContainer.sizeDelta.y + 0.01f),
                        $"{mapAsset.name} 图例网格总高 ({gridTotalH}) 超出图例容器高度 ({legendContainer.sizeDelta.y})");
                    Assert.That(sheetRt.sizeDelta.y, Is.LessThanOrEqualTo(532.01f),
                        $"{mapAsset.name} 整张蓝图纸高 ({sheetRt.sizeDelta.y}) 超出安全上限 532px");

                    int activeLabels = 0;
                    Component[] labels = legendContainer.GetComponentsInChildren(tmpTextType, false);
                    for (int i = 0; i < labels.Length; i++)
                    {
                        activeLabels++;
                        Assert.That((bool)autoSizingProp.GetValue(labels[i]), Is.True, mapAsset.name + " 图例文字必须开启自适应字号");
                        float fMax = (float)fontMaxProp.GetValue(labels[i]);
                        float fMin = (float)fontMinProp.GetValue(labels[i]);
                        Assert.That(fMax, Is.EqualTo(expectedFontMax).Within(0.01f), mapAsset.name + " 图例最大字号与当前列档位不符");
                        Assert.That(fMin, Is.LessThan(fMax), mapAsset.name + " 图例最小字号必须小于最大字号");
                    }
                    Assert.That(activeLabels, Is.EqualTo(count), mapAsset.name + " 激活图例标签数应与图例数量一致");
                }

                Assert.That(saw3Cols, Is.True, "7 张实机地图中应覆盖 3 列图例档位");
                Assert.That(saw4Cols, Is.True, "7 张实机地图中应覆盖 4 列图例档位");
                Assert.That(saw5Cols, Is.True, "7 张实机地图中应覆盖 5 列图例档位");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(sheetGo);
            }
        }

        private readonly struct TerrainEntrySpec
        {
            public readonly string TerrainName;
            public readonly Sprite Icon;
            public readonly string Label;
            public readonly bool ShowInLegend;

            public TerrainEntrySpec(string terrainName, Sprite icon, string label, bool showInLegend)
            {
                TerrainName = terrainName;
                Icon = icon;
                Label = label;
                ShowInLegend = showInLegend;
            }
        }

        private readonly struct ObjectEntrySpec
        {
            public readonly string KindName;
            public readonly Sprite Icon;
            public readonly string Label;
            public readonly bool ShowInLegend;

            public ObjectEntrySpec(string kindName, Sprite icon, string label, bool showInLegend)
            {
                KindName = kindName;
                Icon = icon;
                Label = label;
                ShowInLegend = showInLegend;
            }
        }

        private readonly struct PieceEntrySpec
        {
            public readonly ScriptableObject Piece;
            public readonly Sprite Icon;
            public readonly string Label;
            public readonly bool ShowInLegend;

            public PieceEntrySpec(ScriptableObject piece, Sprite icon, string label, bool showInLegend)
            {
                Piece = piece;
                Icon = icon;
                Label = label;
                ShowInLegend = showInLegend;
            }
        }

        private static void PopulateIconCatalog(
            ScriptableObject catalog,
            TerrainEntrySpec[] terrains,
            ObjectEntrySpec[] objects,
            PieceEntrySpec[] pieces,
            Sprite spawnSprite,
            Sprite mineSprite,
            Sprite fallbackSprite)
        {
            Type terrainType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaTerrain");
            Type objectKindType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaMapObjectVisualKind");

            var so = new SerializedObject(catalog);

            SerializedProperty terrainArr = so.FindProperty("terrainIcons");
            terrainArr.arraySize = terrains.Length;
            for (int i = 0; i < terrains.Length; i++)
            {
                SerializedProperty elem = terrainArr.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("terrain").intValue = Convert.ToInt32(Enum.Parse(terrainType, terrains[i].TerrainName));
                elem.FindPropertyRelative("icon").objectReferenceValue = terrains[i].Icon;
                elem.FindPropertyRelative("legendLabel").stringValue = terrains[i].Label;
                elem.FindPropertyRelative("showInLegend").boolValue = terrains[i].ShowInLegend;
            }

            SerializedProperty objArr = so.FindProperty("objectIcons");
            objArr.arraySize = objects.Length;
            for (int i = 0; i < objects.Length; i++)
            {
                SerializedProperty elem = objArr.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("kind").intValue = Convert.ToInt32(Enum.Parse(objectKindType, objects[i].KindName));
                elem.FindPropertyRelative("icon").objectReferenceValue = objects[i].Icon;
                elem.FindPropertyRelative("legendLabel").stringValue = objects[i].Label;
                elem.FindPropertyRelative("showInLegend").boolValue = objects[i].ShowInLegend;
            }

            SerializedProperty pieceArr = so.FindProperty("boardPieceIcons");
            pieceArr.arraySize = pieces.Length;
            for (int i = 0; i < pieces.Length; i++)
            {
                SerializedProperty elem = pieceArr.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("piece").objectReferenceValue = pieces[i].Piece;
                elem.FindPropertyRelative("icon").objectReferenceValue = pieces[i].Icon;
                elem.FindPropertyRelative("legendLabel").stringValue = pieces[i].Label;
                elem.FindPropertyRelative("showInLegend").boolValue = pieces[i].ShowInLegend;
            }

            so.FindProperty("spawnIcon").objectReferenceValue = spawnSprite;
            so.FindProperty("mineIcon").objectReferenceValue = mineSprite;
            so.FindProperty("unknownPlacementIcon").objectReferenceValue = fallbackSprite;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetCell(Array cells, Type cellType, int width, int height, int gx, int gy, object terrainEnum, int cellHeight, int direction)
        {
            int idx = gx * height + gy;
            object c = Activator.CreateInstance(cellType);
            cellType.GetField("terrain").SetValue(c, terrainEnum);
            cellType.GetField("height").SetValue(c, cellHeight);
            cellType.GetField("direction").SetValue(c, direction);
            cells.SetValue(c, idx);
        }

        private static float CellLocalX(int gx, float cellSize, float boardW)
        {
            return (gx + 0.5f) * cellSize - boardW * 0.5f;
        }

        private static float CellLocalY(int gy, float cellSize, float boardH)
        {
            return (gy + 0.5f) * cellSize - boardH * 0.5f;
        }

        private static object FindPlacementByIcon(IList placements, Sprite icon)
        {
            for (int i = 0; i < placements.Count; i++)
            {
                if (GetMember<Sprite>(placements[i], "Icon") == icon)
                {
                    return placements[i];
                }
            }
            return null;
        }

        private static T GetMember<T>(object instance, string memberName)
        {
            Type type = instance.GetType();
            FieldInfo field = type.GetField(memberName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (field != null) return (T)field.GetValue(instance);
            PropertyInfo prop = type.GetProperty(memberName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (prop != null) return (T)prop.GetValue(instance);
            Assert.Fail($"类型 {type.FullName} 缺少成员 {memberName}");
            return default;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"{target.GetType().Name} 缺少字段 {fieldName}");
            field.SetValue(target, value);
        }

        private static void AssertNoMissingScripts(GameObject root, string assetContext)
        {
            Transform[] nodes = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < nodes.Length; i++)
            {
                int missingCount = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(nodes[i].gameObject);
                Assert.That(missingCount, Is.EqualTo(0),
                    $"{assetContext} 节点 {nodes[i].name} 存在 {missingCount} 个缺失脚本 (Missing Script)");
            }
        }

        private static UnityEngine.Object AssertSerializedRefNotNull(SerializedObject so, string propName, string context)
        {
            SerializedProperty prop = so.FindProperty(propName);
            Assert.That(prop, Is.Not.Null, $"{context} 缺少序列化字段 {propName}");
            Assert.That(prop.objectReferenceValue, Is.Not.Null, $"{context}.{propName} 不得为空");
            return prop.objectReferenceValue;
        }

        private static void AssertSerializedArrayNotNull(SerializedObject so, string propName, int expectedSize, string context)
        {
            SerializedProperty prop = so.FindProperty(propName);
            Assert.That(prop, Is.Not.Null, $"{context} 缺少序列化数组 {propName}");
            Assert.That(prop.arraySize, Is.EqualTo(expectedSize), $"{context}.{propName} 长度应为 {expectedSize}");
            for (int i = 0; i < expectedSize; i++)
            {
                Assert.That(prop.GetArrayElementAtIndex(i).objectReferenceValue, Is.Not.Null,
                    $"{context}.{propName}[{i}] 不得为空");
            }
        }

        private static ScriptableObject CreateTrackedSo(Type type, List<UnityEngine.Object> disposables)
        {
            ScriptableObject so = ScriptableObject.CreateInstance(type);
            disposables.Add(so);
            return so;
        }

        private static Sprite CreateTrackedSprite(List<UnityEngine.Object> disposables)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            disposables.Add(tex);
            var sprite = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 100f);
            disposables.Add(sprite);
            return sprite;
        }

        private static void DestroyTrackedObjects(List<UnityEngine.Object> disposables)
        {
            for (int i = disposables.Count - 1; i >= 0; i--)
            {
                if (disposables[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(disposables[i]);
                }
            }
            disposables.Clear();
        }
    }
}
