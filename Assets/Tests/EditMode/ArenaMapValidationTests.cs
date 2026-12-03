using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using EachOneCoin;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class ArenaMapValidationTests
{
    private ScriptableObject map;
    private SerializedObject serialized;
    private MethodInfo validate;

    [SetUp]
    public void SetUp()
    {
        var type = Type.GetType("EachOneCoin.Gameplay.ArenaMapDefinition, Assembly-CSharp", true);
        map = ScriptableObject.CreateInstance(type);
        validate = Type.GetType("EachOneCoin.Gameplay.ArenaMapValidator, Assembly-CSharp", true).GetMethod("TryValidate");
        serialized = new SerializedObject(map);
        serialized.FindProperty("mapId").stringValue = "test-map";
        serialized.FindProperty("defaultTilePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/ArenaTile.prefab");
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    [TearDown]
    public void TearDown()
    {
        Undo.ClearUndo(map);
        UnityEngine.Object.DestroyImmediate(map);
    }

    private bool IsValid(out string error)
    {
        object[] arguments = { map, null };
        bool result = (bool)validate.Invoke(null, arguments);
        error = (string)arguments[1];
        return result;
    }

    private const BindingFlags WindowField = BindingFlags.Instance | BindingFlags.NonPublic;

    private static void SelectTool(ScriptableObject window, string field, string value)
    {
        var option = window.GetType().GetField(field, WindowField);
        option.SetValue(window, Enum.Parse(option.FieldType, value));
    }

    private static void PressCell(ScriptableObject window, int x, int y) =>
        window.GetType().GetMethod("PressCell", WindowField).Invoke(window, new object[] { new Vector2Int(x, y) });

    private static bool PaintTool(string method, out string error, params object[] values)
    {
        var type = Type.GetType("EachOneCoin.Editor.ArenaMapPaintTools, Assembly-CSharp-Editor", true);
        var args = values.Concat(new object[] { null }).ToArray();
        var result = (bool)type.GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
        error = (string)args[args.Length - 1];
        return result;
    }

    private static ScriptableObject BoardPiece(string name)
    {
        var piece = AssetDatabase.LoadAssetAtPath<ScriptableObject>($"Assets/Data/Maps/BoardPieces/{name}.asset");
        Assert.That(piece, Is.Not.Null, name);
        return piece;
    }

    private int TerrainAt(int x, int y)
    {
        serialized.Update();
        return serialized.FindProperty("cells").GetArrayElementAtIndex(x * 21 + y).FindPropertyRelative("terrain").enumValueIndex;
    }

    [Test]
    public void PaperRampBrush_WritesTerrainAndModelTogether_AndOneUndoRevertsBoth()
    {
        var origin = new Vector2Int(9, 9);
        var ramp = BoardPiece("FoldedRamp");
        Assert.That(PaintTool("TryPaintTile", out var error, map, ramp, false, origin, 1, 0, true), Is.False);
        Assert.That(error, Does.Contain("两端"));
        Assert.That(TerrainAt(9, 9), Is.Zero);
        Assert.That(PaintTool("TryPaintTile", out error, map, null, false, new Vector2Int(10, 9), 0, 1, true), Is.True, error);

        Undo.IncrementCurrentGroup();
        Assert.That(PaintTool("TryPaintTile", out error, map, ramp, false, origin, 1, 0, false), Is.True, error);
        Assert.That(TerrainAt(9, 9), Is.Zero, "hover preview must not change the terrain");
        Assert.That(PaintTool("TryPaintTile", out error, map, ramp, false, origin, 1, 0, true), Is.True, error);
        Assert.That(TerrainAt(9, 9), Is.EqualTo(4));
        Assert.That(serialized.FindProperty("cells").GetArrayElementAtIndex(9 * 21 + 9).FindPropertyRelative("direction").intValue, Is.EqualTo(1));
        Assert.That(serialized.FindProperty("boardPieces").arraySize, Is.EqualTo(1));
        Assert.That(IsValid(out error), Is.True, error);
        Assert.That(PaintTool("TryPaintTile", out error, map, null, false, new Vector2Int(10, 9), 0, 0, true), Is.False);

        Undo.FlushUndoRecordObjects();
        Undo.PerformUndo();
        Assert.That(TerrainAt(9, 9), Is.Zero);
        Assert.That(serialized.FindProperty("boardPieces").arraySize, Is.Zero);
    }

    [Test]
    public void NarrowBridgeBrush_RejectsBlockedRotationAndErasesTheWholeSpan()
    {
        foreach (int x in new[] { 7, 8 })
        foreach (int y in new[] { 9, 10, 11 })
            Assert.That(PaintTool("TryPaintTile", out var cutError, map, null, true, new Vector2Int(x, y), 0, 0, true), Is.True, cutError);

        var bridge = BoardPiece("NarrowBridge");
        var anchor = new Vector2Int(7, 10);
        Assert.That(PaintTool("TryPaintTile", out var error, map, bridge, false, anchor, 1, 0, true), Is.True, error);
        Assert.That(TerrainAt(7, 10), Is.Zero);
        Assert.That(TerrainAt(8, 10), Is.Zero);
        Assert.That(PaintTool("TryPaintTile", out error, map, bridge, false, anchor, 0, 0, true), Is.False);
        Assert.That(error, Does.Contain("两侧"));
        Assert.That(PaintTool("TryPaintTile", out error, map, bridge, false, anchor, 3, 0, true), Is.True, error);
        serialized.Update();
        Assert.That(serialized.FindProperty("boardPieces").GetArrayElementAtIndex(0).FindPropertyRelative("direction").intValue, Is.EqualTo(3));
        Assert.That(IsValid(out error), Is.True, error);

        Undo.IncrementCurrentGroup();
        Assert.That(PaintTool("TryErase", out error, map, new Vector2Int(8, 10), true), Is.True, error);
        Assert.That(TerrainAt(7, 10), Is.EqualTo(1));
        Assert.That(TerrainAt(8, 10), Is.EqualTo(1));
        Assert.That(serialized.FindProperty("boardPieces").arraySize, Is.Zero);
        Undo.FlushUndoRecordObjects();
        Undo.PerformUndo();
        Assert.That(TerrainAt(7, 10), Is.Zero);
        Assert.That(TerrainAt(8, 10), Is.Zero);
        Assert.That(serialized.FindProperty("boardPieces").arraySize, Is.EqualTo(1));
    }

    [Test]
    public void MovingMine_CarriesItsTrayAndUndoRestoresBoth()
    {
        Vector2Int start = serialized.FindProperty("mines").GetArrayElementAtIndex(0).vector2IntValue;
        var destination = start + Vector2Int.right;
        Assert.That(PaintTool("TrySetMineTray", out var error, map, 0, BoardPiece("CoinTray"), true), Is.True, error);

        Undo.IncrementCurrentGroup();
        Assert.That(PaintTool("TryMovePoint", out error, map, true, 0, destination, true), Is.True, error);
        void CheckLocation(Vector2Int wanted)
        {
            serialized.Update();
            Assert.That(serialized.FindProperty("mines").GetArrayElementAtIndex(0).vector2IntValue, Is.EqualTo(wanted));
            Assert.That(serialized.FindProperty("boardPieces").GetArrayElementAtIndex(0).FindPropertyRelative("origin").vector2IntValue, Is.EqualTo(wanted));
        }
        CheckLocation(destination);
        Assert.That(IsValid(out error), Is.True, error);
        Undo.FlushUndoRecordObjects();
        Undo.PerformUndo();
        CheckLocation(start);
    }

    private void SetBoardPiece(int index, string id, Vector2Int origin, int direction)
    {
        var placements = serialized.FindProperty("boardPieces");
        if (placements.arraySize <= index) placements.arraySize = index + 1;
        var definition = AssetDatabase.LoadAssetAtPath<ScriptableObject>($"Assets/Data/Maps/BoardPieces/{id}.asset");
        Assert.That(definition, Is.Not.Null, id);
        var entry = placements.GetArrayElementAtIndex(index);
        entry.FindPropertyRelative("piece").objectReferenceValue = definition;
        entry.FindPropertyRelative("origin").vector2IntValue = origin;
        entry.FindPropertyRelative("direction").intValue = direction;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    [Test]
    public void RotatedBoardPiece_ReservesBothCellsAndCannotCoverAMineOrMapEdge()
    {
        SetBoardPiece(0, "StaggeredScreens", new Vector2Int(5, 9), 1);
        Assert.That(IsValid(out var error), Is.False);
        Assert.That(error, Does.Contain("重叠"));

        SetBoardPiece(0, "StaggeredScreens", new Vector2Int(6, 9), 1);
        Assert.That(IsValid(out error), Is.True, error);
        SetBoardPiece(1, "CollageFloor", new Vector2Int(6, 10), 0);
        Assert.That(IsValid(out error), Is.False);
        Assert.That(error, Does.Contain("重叠"));

        SetBoardPiece(0, "StaggeredScreens", new Vector2Int(6, 20), 1);
        Assert.That(IsValid(out error), Is.False);
        Assert.That(error, Does.Contain("占格"));
    }

    [Test]
    public void NarrowBridge_UsesWalkableCellsAndRequiresHolesBesideTheSpan()
    {
        var cells = serialized.FindProperty("cells");
        foreach (int x in new[] { 7, 8 })
        foreach (int y in new[] { 9, 11 })
            cells.GetArrayElementAtIndex(x * 21 + y).FindPropertyRelative("terrain").enumValueIndex = 1;
        SetBoardPiece(0, "NarrowBridge", new Vector2Int(7, 10), 1);
        Assert.That(IsValid(out var error), Is.True, error);

        var traverse = Type.GetType("EachOneCoin.Gameplay.ArenaMapTopology, Assembly-CSharp", true).GetMethod("CanTraverse");
        bool Can(GridPosition from, GridPosition to, bool allowHole = false) => (bool)traverse.Invoke(null, new object[] { map, from, to, allowHole });
        Assert.That(Can(new GridPosition(7, 10), new GridPosition(8, 10)), Is.True);
        Assert.That(Can(new GridPosition(8, 10), new GridPosition(9, 10)), Is.True);
        Assert.That(Can(new GridPosition(7, 10), new GridPosition(7, 9)), Is.False);
        Assert.That(Can(new GridPosition(7, 10), new GridPosition(7, 9), true), Is.True);

        cells.GetArrayElementAtIndex(8 * 21 + 11).FindPropertyRelative("terrain").enumValueIndex = 0;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Assert.That(IsValid(out error), Is.False);
        Assert.That(error, Does.Contain("两侧必须是空洞"));
    }

    [Test]
    public void BoardPieceBrush_RotatesAndErasesFromEitherOccupiedCell()
    {
        var type = Type.GetType("EachOneCoin.Editor.ArenaMapEditorWindow, Assembly-CSharp-Editor", true);
        var window = ScriptableObject.CreateInstance(type);
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        try
        {
            var brush = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Maps/BoardPieces/StaggeredScreens.asset");
            Assert.That(brush, Is.Not.Null);
            type.GetField("map", flags).SetValue(window, map);
            type.GetField("brushPiece", flags).SetValue(window, brush);
            var facing = type.GetField("direction", flags);
            SelectTool(window, "brush", "Piece");
            void Click(int x, int y) => PressCell(window, x, y);

            Click(7, 7);
            facing.SetValue(window, 1);
            Click(7, 7);
            Click(7, 8);
            serialized.Update();
            var entries = serialized.FindProperty("boardPieces");
            Assert.That(entries.arraySize, Is.EqualTo(1));
            Assert.That(entries.GetArrayElementAtIndex(0).FindPropertyRelative("direction").intValue, Is.EqualTo(1));
            Assert.That(IsValid(out var error), Is.True, error);

            SelectTool(window, "tool", "Erase");
            Click(7, 8);
            serialized.Update();
            Assert.That(serialized.FindProperty("boardPieces").arraySize, Is.Zero);
        }
        finally { Undo.ClearUndo(map); UnityEngine.Object.DestroyImmediate(window); }
    }

    [Test]
    public void PaperWorkshop_UsesAllFourteenPieces_AndTracksPlacementChangesForReplay()
    {
        var shipped = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Maps/PaperWorkshopMap.asset");
        var catalog = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Maps/ArenaMapCatalog.asset");
        Assert.That(shipped, Is.Not.Null);
        Assert.That((Array)catalog.GetType().GetProperty("Maps").GetValue(catalog), Does.Contain(shipped));
        object[] args = { shipped, null };
        Assert.That(validate.Invoke(null, args), Is.True, args[1] as string);
        var fingerprints = Type.GetType("EachOneCoin.Gameplay.ArenaMapFingerprint, Assembly-CSharp", true);
        Assert.That(fingerprints.GetMethod("IsFixedProtocolCompatible").Invoke(null, new object[] { shipped }), Is.True);

        var clone = UnityEngine.Object.Instantiate(shipped);
        try
        {
            var data = new SerializedObject(clone);
            var entries = data.FindProperty("boardPieces");
            var placements = Enumerable.Range(0, entries.arraySize).Select(entries.GetArrayElementAtIndex).ToArray();
            Assert.That(placements.Select(p => p.FindPropertyRelative("piece").objectReferenceValue).Distinct().Count(), Is.EqualTo(14));
            var sign = placements.First(p => p.FindPropertyRelative("piece").objectReferenceValue.name == "FoldedWaymarker");
            var compute = fingerprints.GetMethod("Compute");
            string original = (string)compute.Invoke(null, new object[] { shipped });
            Assert.That(compute.Invoke(null, new object[] { clone }), Is.EqualTo(original));
            var direction = sign.FindPropertyRelative("direction");
            direction.intValue = (direction.intValue + 1) % 4;
            data.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(compute.Invoke(null, new object[] { clone }), Is.Not.EqualTo(original));
        }
        finally { UnityEngine.Object.DestroyImmediate(clone); }
    }

    [Test]
    public void DefaultLayout_WithId_IsValid()
    {
        Assert.That(IsValid(out var error), Is.True, error);
    }

    [TestCase("PaperWorkshopMap", true)]
    [TestCase("TidalHarborMap", true)]
    [TestCase("OchreQuarryMap", true)]
    [TestCase("NightPrintworksMap", true)]
    [TestCase("MailSortingMap", true)]
    public void ThemedMap_IsInCatalog_WithConnectedSpawnsAndMines(string assetName, bool supportsLan)
    {
        const string mapsPath = "Assets/Data/Maps/";
        var shipped = AssetDatabase.LoadAssetAtPath<ScriptableObject>(mapsPath + assetName + ".asset");
        var catalog = AssetDatabase.LoadAssetAtPath<ScriptableObject>(mapsPath + "ArenaMapCatalog.asset");
        Assert.That(shipped, Is.Not.Null, assetName);
        Assert.That(catalog, Is.Not.Null);
        var entries = ((Array)catalog.GetType().GetProperty("Maps").GetValue(catalog)).Cast<ScriptableObject>().ToArray();
        Assert.That(entries, Does.Contain(shipped));
        Assert.That(entries, Does.Not.Contain(null));
        Type mapType = shipped.GetType();
        var id = mapType.GetProperty("MapId");
        Assert.That(entries.Select(entry => id.GetValue(entry)), Is.Unique);

        object[] validation = { shipped, null };
        Assert.That(validate.Invoke(null, validation), Is.True, validation[1] as string);
        var replay = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayStorage, Assembly-CSharp", true);
        Assert.That(replay.GetMethod("IsMapSupported").Invoke(null, validation), Is.True, validation[1] as string);
        var fingerprint = Type.GetType("EachOneCoin.Gameplay.ArenaMapFingerprint, Assembly-CSharp", true);
        Assert.That(fingerprint.GetMethod("IsFixedProtocolCompatible").Invoke(null, new object[] { shipped }), Is.EqualTo(supportsLan));
        var room = Type.GetType("LanRoomUI, Assembly-CSharp", true);
        var lanMaps = ((Array)room.GetMethod("CollectCompatibleMaps").Invoke(null, new object[] { catalog })).Cast<ScriptableObject>();
        Assert.That(lanMaps.Contains(shipped), Is.EqualTo(supportsLan));
        if (supportsLan)
        {
            string hash = (string)fingerprint.GetMethod("Compute").Invoke(null, new object[] { shipped });
            object[] selection = { id.GetValue(shipped), hash, null };
            Assert.That(catalog.GetType().GetMethod("TryResolveNetworkMap").Invoke(catalog, selection), Is.True);
            Assert.That(selection[2], Is.SameAs(shipped));
        }

        AssertSpawnAndMineConnectivity(shipped);
    }

    private static void AssertSpawnAndMineConnectivity(ScriptableObject shipped)
    {
        Type mapType = shipped.GetType();
        int width = (int)mapType.GetProperty("Width").GetValue(shipped);
        int height = (int)mapType.GetProperty("Height").GetValue(shipped);
        var spawns = (Vector2Int[])mapType.GetProperty("Spawns").GetValue(shipped);
        var mines = (Vector2Int[])mapType.GetProperty("Mines").GetValue(shipped);
        var topology = Type.GetType("EachOneCoin.Gameplay.ArenaMapTopology, Assembly-CSharp", true);
        var canTraverse = topology.GetMethod("CanTraverse");
        var blocked = new HashSet<Vector2Int>();
        foreach (object placement in (Array)mapType.GetProperty("BoardPieces").GetValue(shipped))
        {
            Type placementType = placement.GetType();
            object piece = placementType.GetField("piece").GetValue(placement);
            if (piece.GetType().GetProperty("Mount").GetValue(piece).ToString() != "Obstacle") continue;
            var footprint = (RectInt)placementType.GetProperty("Footprint").GetValue(placement);
            foreach (var cell in footprint.allPositionsWithin) blocked.Add(cell);
        }

        // Non-hole terrain traversal is bidirectional, so a single search verifies all eight points.
        var directions = new[] { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        var visited = new HashSet<Vector2Int> { spawns[0] };
        var pending = new Queue<Vector2Int>();
        pending.Enqueue(spawns[0]);
        while (pending.Count > 0)
        {
            Vector2Int from = pending.Dequeue();
            foreach (var direction in directions)
            {
                Vector2Int to = from + direction;
                if (to.x < 0 || to.y < 0 || to.x >= width || to.y >= height || visited.Contains(to) || blocked.Contains(to))
                    continue;
                if (!(bool)canTraverse.Invoke(null, new object[] { shipped, new GridPosition(from.x, from.y), new GridPosition(to.x, to.y), false }))
                    continue;
                visited.Add(to);
                pending.Enqueue(to);
            }
        }
        foreach (var point in spawns.Concat(mines))
            Assert.That(visited, Does.Contain(point), $"点位 {point} 无法从 {spawns[0]} 到达。");
    }

    [Test]
    public void DuplicateSpawn_IsRejected()
    {
        var spawns = serialized.FindProperty("spawns");
        spawns.GetArrayElementAtIndex(1).vector2IntValue = spawns.GetArrayElementAtIndex(0).vector2IntValue;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Assert.That(IsValid(out _), Is.False);
    }

    [Test]
    public void SpawnOnHole_IsRejected()
    {
        var spawns = serialized.FindProperty("spawns");
        Vector2Int spawn = spawns.GetArrayElementAtIndex(0).vector2IntValue;
        int index = spawn.x * serialized.FindProperty("height").intValue + spawn.y;
        var cell = serialized.FindProperty("cells").GetArrayElementAtIndex(index);
        cell.FindPropertyRelative("terrain").enumValueIndex = 1;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Assert.That(IsValid(out _), Is.False);
    }

    [Test]
    public void MineOnSpawn_IsRejected()
    {
        var point = serialized.FindProperty("spawns").GetArrayElementAtIndex(0).vector2IntValue;
        serialized.FindProperty("mines").GetArrayElementAtIndex(0).vector2IntValue = point;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Assert.That(IsValid(out _), Is.False);
    }

    [Test]
    public void Ramp_ConnectsAlignedLevelsAndRejectsSideEntry()
    {
        var cells = serialized.FindProperty("cells");
        var ramp = cells.GetArrayElementAtIndex(11 * 21 + 10);
        ramp.FindPropertyRelative("terrain").enumValueIndex = 4;
        ramp.FindPropertyRelative("direction").intValue = 1;
        cells.GetArrayElementAtIndex(12 * 21 + 10).FindPropertyRelative("height").intValue = 1;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Assert.That(IsValid(out var error), Is.True, error);
        var topology = Type.GetType("EachOneCoin.Gameplay.ArenaMapTopology, Assembly-CSharp", true);
        var traverse = topology.GetMethod("CanTraverse");
        bool Can(GridPosition a, GridPosition b) => (bool)traverse.Invoke(null, new object[] { map, a, b, false });
        Assert.That(Can(new GridPosition(10, 10), new GridPosition(11, 10)), Is.True);
        Assert.That(Can(new GridPosition(11, 10), new GridPosition(12, 10)), Is.True);
        Assert.That(Can(new GridPosition(11, 9), new GridPosition(11, 10)), Is.False);
        float height = (float)topology.GetMethod("SurfaceHeight").Invoke(null, new object[] { map, new Vector3(1f, 0f, 0f) });
        Assert.That(height, Is.EqualTo(0.125f).Within(0.001f));
        serialized.FindProperty("heightUnit").floatValue = 0.5f;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        height = (float)topology.GetMethod("SurfaceHeight").Invoke(null, new object[] { map, new Vector3(1f, 0f, 0f) });
        Assert.That(height, Is.EqualTo(0.25f).Within(0.001f));
    }

    [Test]
    public void Step_ConnectsOneLevelButOrdinaryCliffDoesNot()
    {
        var cells = serialized.FindProperty("cells");
        var step = cells.GetArrayElementAtIndex(11 * 21 + 10);
        step.FindPropertyRelative("terrain").enumValueIndex = 5;
        step.FindPropertyRelative("height").intValue = 1;
        cells.GetArrayElementAtIndex(12 * 21 + 10).FindPropertyRelative("height").intValue = 1;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var topology = Type.GetType("EachOneCoin.Gameplay.ArenaMapTopology, Assembly-CSharp", true);
        var traverse = topology.GetMethod("CanTraverse");
        bool Can(GridPosition a, GridPosition b) => (bool)traverse.Invoke(null, new object[] { map, a, b, false });
        Assert.That(Can(new GridPosition(10, 10), new GridPosition(11, 10)), Is.True);
        Assert.That(Can(new GridPosition(11, 10), new GridPosition(12, 10)), Is.True);
        Assert.That(Can(new GridPosition(12, 10), new GridPosition(13, 10)), Is.False);
    }

    [Test]
    public void Ramp_WithMissingHighConnection_IsRejected()
    {
        var ramp = serialized.FindProperty("cells").GetArrayElementAtIndex(11 * 21 + 10);
        ramp.FindPropertyRelative("terrain").enumValueIndex = 4;
        ramp.FindPropertyRelative("direction").intValue = 1;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Assert.That(IsValid(out _), Is.False);
    }

    [Test]
    public void NetworkCompatibility_SupportsShippedHolesAndValidElevatedTerrain()
    {
        var compatibility = Type.GetType("EachOneCoin.Gameplay.ArenaMapFingerprint, Assembly-CSharp", true).GetMethod("IsFixedProtocolCompatible");
        var shipped = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Maps/ArenaMap2.asset");
        Assert.That(compatibility.Invoke(null, new object[] { shipped }), Is.True);
        var cells = serialized.FindProperty("cells");
        var ramp = cells.GetArrayElementAtIndex(11 * 21 + 10);
        ramp.FindPropertyRelative("terrain").enumValueIndex = 4;
        ramp.FindPropertyRelative("direction").intValue = 1;
        cells.GetArrayElementAtIndex(12 * 21 + 10).FindPropertyRelative("height").intValue = 1;
        cells.GetArrayElementAtIndex(10 * 21 + 10).FindPropertyRelative("terrain").enumValueIndex = 2;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Assert.That(IsValid(out var error), Is.True, error);
        Assert.That(compatibility.Invoke(null, new object[] { map }), Is.True);
        ramp.FindPropertyRelative("direction").intValue = 0;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Assert.That(IsValid(out _), Is.False);
        Assert.That(compatibility.Invoke(null, new object[] { map }), Is.False, "Invalid ramps must still be rejected.");
    }

    [Test]
    public void NetworkCompatibility_RejectsMapsLargerThanExistingProtocolBudget()
    {
        var compatibility = Type.GetType("EachOneCoin.Gameplay.ArenaMapFingerprint, Assembly-CSharp", true).GetMethod("IsFixedProtocolCompatible");
        serialized.FindProperty("width").intValue = 22;
        serialized.FindProperty("cells").arraySize = 22 * 21;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Assert.That(IsValid(out var error), Is.True, error);
        Assert.That(compatibility.Invoke(null, new object[] { map }), Is.False);
    }

    [Test]
    public void NetworkCatalog_RequiresUniqueKnownIdAndMatchingFingerprint()
    {
        var catalogType = Type.GetType("EachOneCoin.Gameplay.ArenaMapCatalog, Assembly-CSharp", true);
        var fingerprint = Type.GetType("EachOneCoin.Gameplay.ArenaMapFingerprint, Assembly-CSharp", true).GetMethod("Compute");
        var original = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Maps/DefaultArenaMap.asset");
        var clone = UnityEngine.Object.Instantiate(original);
        var catalog = ScriptableObject.CreateInstance(catalogType);
        try
        {
            var data = new SerializedObject(catalog);
            var maps = data.FindProperty("maps");
            maps.arraySize = 1;
            maps.GetArrayElementAtIndex(0).objectReferenceValue = original;
            data.ApplyModifiedPropertiesWithoutUndo();
            string id = (string)original.GetType().GetProperty("MapId").GetValue(original);
            string hash = (string)fingerprint.Invoke(null, new object[] { original });
            var resolve = catalogType.GetMethod("TryResolveNetworkMap");
            object[] args = { id, hash, null };
            Assert.That(resolve.Invoke(catalog, args), Is.True);
            Assert.That(args[2], Is.SameAs(original));
            Assert.That(resolve.Invoke(catalog, new object[] { "missing", hash, null }), Is.False);
            Assert.That(resolve.Invoke(catalog, new object[] { id, new string('0', 64), null }), Is.False);
            maps.arraySize = 2;
            maps.GetArrayElementAtIndex(1).objectReferenceValue = clone;
            data.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(resolve.Invoke(catalog, new object[] { id, hash, null }), Is.False);
        }
        finally { UnityEngine.Object.DestroyImmediate(catalog); UnityEngine.Object.DestroyImmediate(clone); }
    }

    [Test]
    public void Fingerprint_DoesNotChangeForIntroShots()
    {
        var fingerprint = Type.GetType("EachOneCoin.Gameplay.ArenaMapFingerprint, Assembly-CSharp", true).GetMethod("Compute");
        string original = (string)fingerprint.Invoke(null, new object[] { map });
        serialized.FindProperty("enableIntroShots").boolValue = true;
        serialized.FindProperty("introShot3").FindPropertyRelative("position").vector3Value = new Vector3(1f, 2f, 3f);
        serialized.FindProperty("introShot2").FindPropertyRelative("travel").vector3Value = new Vector3(4f, 5f, 6f);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Assert.That((string)fingerprint.Invoke(null, new object[] { map }), Is.EqualTo(original));
    }

    [Test]
    public void Fingerprint_DoesNotChangeForVisualEnvironment()
    {
        var fingerprint = Type.GetType("EachOneCoin.Gameplay.ArenaMapFingerprint, Assembly-CSharp", true).GetMethod("Compute");
        string original = (string)fingerprint.Invoke(null, new object[] { map });
        var visual = new GameObject("Visual Environment");
        try
        {
            serialized.FindProperty("environmentPrefab").objectReferenceValue = visual;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.That((string)fingerprint.Invoke(null, new object[] { map }), Is.EqualTo(original));
        }
        finally { UnityEngine.Object.DestroyImmediate(visual); }
    }

    [Test]
    public void Fingerprint_DoesNotChangeForBackgroundMusic()
    {
        var fingerprint = Type.GetType("EachOneCoin.Gameplay.ArenaMapFingerprint, Assembly-CSharp", true).GetMethod("Compute");
        string original = (string)fingerprint.Invoke(null, new object[] { map });
        var music = ScriptableObject.CreateInstance(Type.GetType("AudioDefinition, Assembly-CSharp", true));
        try
        {
            serialized.FindProperty("backgroundMusic").objectReferenceValue = music;
            serialized.FindProperty("countdownMusic").objectReferenceValue = music;
            serialized.FindProperty("matchMusic").objectReferenceValue = music;
            serialized.FindProperty("resultMusic").objectReferenceValue = music;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.That((string)fingerprint.Invoke(null, new object[] { map }), Is.EqualTo(original));
        }
        finally { UnityEngine.Object.DestroyImmediate(music); }
    }

    [Test]
    public void MatchMusic_UsesLegacyBackgroundWhenNewFieldIsEmpty()
    {
        var type = Type.GetType("AudioDefinition, Assembly-CSharp", true);
        var legacy = ScriptableObject.CreateInstance(type);
        var replacement = ScriptableObject.CreateInstance(type);
        try
        {
            serialized.FindProperty("backgroundMusic").objectReferenceValue = legacy;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var property = map.GetType().GetProperty("MatchMusic");
            Assert.That(property.GetValue(map), Is.SameAs(legacy));
            serialized.FindProperty("matchMusic").objectReferenceValue = replacement;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(property.GetValue(map), Is.SameAs(replacement));
        }
        finally { UnityEngine.Object.DestroyImmediate(legacy); UnityEngine.Object.DestroyImmediate(replacement); }
    }

    [Test]
    public void Fingerprint_IsStableForCloneAndChangesWithTerrain()
    {
        var fingerprint = Type.GetType("EachOneCoin.Gameplay.ArenaMapFingerprint, Assembly-CSharp", true).GetMethod("Compute");
        string first = (string)fingerprint.Invoke(null, new object[] { map });
        var clone = UnityEngine.Object.Instantiate(map);
        try
        {
            Assert.That((string)fingerprint.Invoke(null, new object[] { clone }), Is.EqualTo(first));
            var data = new SerializedObject(clone);
            data.FindProperty("cells").GetArrayElementAtIndex(0).FindPropertyRelative("terrain").enumValueIndex = 2;
            data.ApplyModifiedPropertiesWithoutUndo();
            Assert.That((string)fingerprint.Invoke(null, new object[] { clone }), Is.Not.EqualTo(first));
        }
        finally { UnityEngine.Object.DestroyImmediate(clone); }
    }

    [Test]
    public void EditorBrush_PlacesPointsAndAddsThenErasesObstacle()
    {
        var type = Type.GetType("EachOneCoin.Editor.ArenaMapEditorWindow, Assembly-CSharp-Editor", true);
        var window = ScriptableObject.CreateInstance(type);
        try
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            type.GetField("map", flags).SetValue(window, map);
            SelectTool(window, "brush", "Spawn");
            PressCell(window, 3, 3);
            serialized.Update();
            Assert.That(serialized.FindProperty("spawns").GetArrayElementAtIndex(0).vector2IntValue, Is.EqualTo(new Vector2Int(3, 3)));
            SelectTool(window, "brush", "Moving");
            PressCell(window, 4, 4);
            serialized.Update();
            Assert.That(serialized.FindProperty("objects").arraySize, Is.EqualTo(1));
            var item = serialized.FindProperty("objects").GetArrayElementAtIndex(0);
            Assert.That(item.FindPropertyRelative("group").enumValueIndex, Is.EqualTo(1));
            Assert.That(item.FindPropertyRelative("prefab").objectReferenceValue, Is.Not.Null);
            Assert.That(IsValid(out var error), Is.True, error);
            SelectTool(window, "brush", "Spawn");
            PressCell(window, 4, 4);
            Assert.That(IsValid(out _), Is.True, "出生点和障碍重叠必须被拒绝");
            serialized.Update();
            Assert.That(serialized.FindProperty("spawns").GetArrayElementAtIndex(0).vector2IntValue, Is.EqualTo(new Vector2Int(3, 3)));
            SelectTool(window, "brush", "Moving");
            PressCell(window, 4, 4);
            serialized.Update();
            Assert.That(serialized.FindProperty("objects").arraySize, Is.EqualTo(1));
            var patrol = serialized.FindProperty("objects").GetArrayElementAtIndex(0);
            patrol.FindPropertyRelative("overridePatrolEndOffset").boolValue = true;
            patrol.FindPropertyRelative("patrolEndOffset").vector3Value = Vector3.right * 100f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(IsValid(out _), Is.False, "越界巡逻终点必须被拒绝");
            patrol = serialized.FindProperty("objects").GetArrayElementAtIndex(0);
            patrol.FindPropertyRelative("patrolEndOffset").vector3Value = Vector3.right * 2f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(IsValid(out _), Is.True);
            SelectTool(window, "tool", "Erase");
            PressCell(window, 4, 4);
            serialized.Update();
            Assert.That(serialized.FindProperty("objects").arraySize, Is.Zero);
        }
        finally { Undo.ClearUndo(map); UnityEngine.Object.DestroyImmediate(window); }
    }

    [Test]
    public void EditorResize_PreservesExistingCellsAndChangesDimensions()
    {
        var type = Type.GetType("EachOneCoin.Editor.ArenaMapEditorWindow, Assembly-CSharp-Editor", true);
        var window = ScriptableObject.CreateInstance(type);
        try
        {
            var cells = serialized.FindProperty("cells");
            cells.GetArrayElementAtIndex(1).FindPropertyRelative("height").intValue = 7;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            type.GetField("map", flags).SetValue(window, map);
            SelectTool(window, "brush", "Moving");
            PressCell(window, 4, 4);
            type.GetField("requestedWidth", flags).SetValue(window, 23);
            type.GetField("requestedHeight", flags).SetValue(window, 20);
            type.GetMethod("ResizeMap", flags).Invoke(window, null);
            serialized.Update();
            Assert.That(serialized.FindProperty("width").intValue, Is.EqualTo(23));
            Assert.That(serialized.FindProperty("height").intValue, Is.EqualTo(20));
            Assert.That(serialized.FindProperty("cells").arraySize, Is.EqualTo(460));
            Assert.That(serialized.FindProperty("cells").GetArrayElementAtIndex(1).FindPropertyRelative("height").intValue, Is.EqualTo(7));
            Vector3 position = serialized.FindProperty("objects").GetArrayElementAtIndex(0).FindPropertyRelative("position").vector3Value;
            var topology = Type.GetType("EachOneCoin.Gameplay.ArenaMapTopology, Assembly-CSharp", true);
            var cell = (GridPosition)topology.GetMethod("WorldToCell").Invoke(null, new object[] { map, position });
            Assert.That(cell, Is.EqualTo(new GridPosition(4, 4)));
        }
        finally { Undo.ClearUndo(map); UnityEngine.Object.DestroyImmediate(window); }
    }

    [Test]
    public void MineNames_DefaultIndependentlyAndChangeFingerprintWhenConfigured()
    {
        var type = map.GetType();
        var display = type.GetMethod("MineDisplayName");
        var announcement = type.GetMethod("MineAnnouncementName");
        var fingerprint = Type.GetType("EachOneCoin.Gameplay.ArenaMapFingerprint, Assembly-CSharp", true).GetMethod("Compute");
        string original = (string)fingerprint.Invoke(null, new object[] { map });
        Assert.That(display.Invoke(map, new object[] { 0 }), Is.EqualTo("矿点1"));
        Assert.That(announcement.Invoke(map, new object[] { 0 }), Is.EqualTo("矿点1"));
        var names = serialized.FindProperty("mineDisplayNames");
        names.arraySize = 4;
        names.GetArrayElementAtIndex(0).stringValue = "水晶";
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Assert.That(display.Invoke(map, new object[] { 0 }), Is.EqualTo("水晶"));
        Assert.That(announcement.Invoke(map, new object[] { 0 }), Is.EqualTo("矿点1"));
        Assert.That((string)fingerprint.Invoke(null, new object[] { map }), Is.Not.EqualTo(original));
        serialized.Update();
        serialized.FindProperty("mineAnnouncementNames").GetArrayElementAtIndex(0).stringValue = "水晶矿";
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Assert.That(announcement.Invoke(map, new object[] { 0 }), Is.EqualTo("水晶矿"));
    }

    [Test]
    public void EditorBrush_StaticHazardAndPatrolPhaseAreValidated()
    {
        var type = Type.GetType("EachOneCoin.Editor.ArenaMapEditorWindow, Assembly-CSharp-Editor", true);
        var window = ScriptableObject.CreateInstance(type);
        try
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            type.GetField("map", flags).SetValue(window, map);
            SelectTool(window, "brush", "StaticHazard");
            PressCell(window, 4, 4);
            Assert.That(IsValid(out var error), Is.True, error);
            serialized.Update();
            Assert.That(serialized.FindProperty("objects").GetArrayElementAtIndex(0).FindPropertyRelative("prefab").objectReferenceValue.name, Is.EqualTo("StaticHazard"));
            SelectTool(window, "brush", "Moving");
            PressCell(window, 5, 5);
            serialized.Update();
            var patrol = serialized.FindProperty("objects").GetArrayElementAtIndex(1);
            Assert.That(patrol.FindPropertyRelative("overridePatrolSpeed").boolValue, Is.False);
            Assert.That(patrol.FindPropertyRelative("overridePatrolPhase").boolValue, Is.False);
            patrol.FindPropertyRelative("overridePatrolPhase").boolValue = true;
            patrol.FindPropertyRelative("patrolPhase").floatValue = 1.1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(IsValid(out _), Is.False);
            serialized.Update();
            patrol.FindPropertyRelative("patrolPhase").floatValue = 0.75f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(IsValid(out error), Is.True, error);
        }
        finally { Undo.ClearUndo(map); UnityEngine.Object.DestroyImmediate(window); }
    }

    [Test]
    public void EditorLegend_DistinguishesLegacyWallAndStaticHazard_AndCanEraseBoth()
    {
        var type = Type.GetType("EachOneCoin.Editor.ArenaMapEditorWindow, Assembly-CSharp-Editor", true);
        var window = ScriptableObject.CreateInstance(type);
        try
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            type.GetField("map", flags).SetValue(window, map);
            var objects = serialized.FindProperty("objects");
            objects.arraySize = 1;
            var wall = objects.GetArrayElementAtIndex(0);
            wall.FindPropertyRelative("id").stringValue = "legacy-wall";
            wall.FindPropertyRelative("group").enumValueIndex = 0;
            wall.FindPropertyRelative("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gameplay/Obstacles/StaticObstacle.prefab");
            wall.FindPropertyRelative("position").vector3Value = new Vector3(-6f, 0.5f, -6f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            SelectTool(window, "brush", "StaticHazard");
            PressCell(window, 5, 4);
            Assert.That(IsValid(out var error), Is.True, error);
            type.GetMethod("RebuildGrid", flags).Invoke(window, null);
            var labels = (System.Collections.Generic.Dictionary<Vector2Int, string>)type.GetField("marks", flags).GetValue(window);
            Assert.That(labels[new Vector2Int(4, 4)], Is.EqualTo("W"));
            Assert.That(labels[new Vector2Int(5, 4)], Is.EqualTo("H"));
            SelectTool(window, "tool", "Erase");
            PressCell(window, 4, 4);
            PressCell(window, 5, 4);
            serialized.Update();
            Assert.That(serialized.FindProperty("objects").arraySize, Is.Zero);
        }
        finally { Undo.ClearUndo(map); UnityEngine.Object.DestroyImmediate(window); }
    }

    [Test]
    public void EditorCreatesPaperMaps_AndPreservesSerializedLegacyTerrainValues()
    {
        var type = Type.GetType("EachOneCoin.Editor.ArenaMapEditorWindow, Assembly-CSharp-Editor", true);
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var labels = (string[])type.GetField("PaletteLabels", flags).GetValue(null);
        Assert.That(labels, Is.EqualTo(new[] { "地块", "点位", "障碍" }));
        var created = (ScriptableObject)type.GetMethod("MakeNewMap", flags).Invoke(null, new object[] { "纸质测试图" });
        Assert.That(created, Is.Not.Null);
        try
        {
            var tile = (GameObject)created.GetType().GetProperty("DefaultTilePrefab").GetValue(created);
            Assert.That(tile, Is.Not.Null);
            Assert.That(tile.GetComponent<MeshFilter>().sharedMesh.name, Is.EqualTo("PaperArenaGround"));
            Assert.That(tile.GetComponent<MeshRenderer>().sharedMaterial.name, Is.EqualTo("PaperArenaFloor"));
            object[] arguments = { created, null };
            Assert.That(validate.Invoke(null, arguments), Is.True, arguments[1] as string);
        }
        finally { UnityEngine.Object.DestroyImmediate(created); }
        var terrain = Type.GetType("EachOneCoin.Gameplay.ArenaTerrain, Assembly-CSharp", true);
        Assert.That(Convert.ToInt32(Enum.Parse(terrain, "Wall")), Is.EqualTo(3));
        Assert.That(Convert.ToInt32(Enum.Parse(terrain, "Ramp")), Is.EqualTo(4));
        Assert.That(Convert.ToInt32(Enum.Parse(terrain, "Step")), Is.EqualTo(5));
    }

    [Test]
    public void ShippedMaps_LegacyWallDataRemainsValid()
    {
        foreach (string path in new[] { "Assets/Data/Maps/DefaultArenaMap.asset", "Assets/Data/Maps/ArenaMap2.asset" })
        {
            var shipped = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
            Assert.That(shipped, Is.Not.Null, path);
            object[] args = { shipped, null };
            Assert.That(validate.Invoke(null, args), Is.True, path + ": " + args[1]);
        }
    }

    [Test]
    public void MismatchedCellCount_IsRejected()
    {
        serialized.FindProperty("width").intValue = 22;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Assert.That(IsValid(out _), Is.False);
    }
}
