using System;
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
    public void TearDown() => UnityEngine.Object.DestroyImmediate(map);

    private bool IsValid(out string error)
    {
        object[] arguments = { map, null };
        bool result = (bool)validate.Invoke(null, arguments);
        error = (string)arguments[1];
        return result;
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
            type.GetField("boardBrush", flags).SetValue(window, brush);
            var facing = type.GetField("boardDirection", flags);
            var mode = type.GetField("paintMode", flags);
            mode.SetValue(window, Enum.Parse(mode.FieldType, "BoardPiece"));
            var paint = type.GetMethod("PaintCell", flags);
            void Click(int x, int y) => paint.Invoke(window, new object[] { x, y });

            Click(7, 7);
            facing.SetValue(window, 1);
            Click(7, 7);
            Click(7, 8);
            serialized.Update();
            var entries = serialized.FindProperty("boardPieces");
            Assert.That(entries.arraySize, Is.EqualTo(1));
            Assert.That(entries.GetArrayElementAtIndex(0).FindPropertyRelative("direction").intValue, Is.EqualTo(1));
            Assert.That(IsValid(out var error), Is.True, error);

            mode.SetValue(window, Enum.Parse(mode.FieldType, "EraseBoardPiece"));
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
        Assert.That(fingerprints.GetMethod("IsFixedProtocolCompatible").Invoke(null, new object[] { shipped }), Is.False);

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
    public void NetworkCompatibility_SupportsShippedHolesButRejectsElevatedTerrain()
    {
        var compatibility = Type.GetType("EachOneCoin.Gameplay.ArenaMapFingerprint, Assembly-CSharp", true).GetMethod("IsFixedProtocolCompatible");
        var shipped = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Maps/ArenaMap2.asset");
        Assert.That(compatibility.Invoke(null, new object[] { shipped }), Is.True);
        var clone = UnityEngine.Object.Instantiate(shipped);
        try
        {
            var data = new SerializedObject(clone);
            var cells = data.FindProperty("cells");
            cells.GetArrayElementAtIndex(0).FindPropertyRelative("height").intValue = 1;
            data.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(compatibility.Invoke(null, new object[] { clone }), Is.False);
        }
        finally { UnityEngine.Object.DestroyImmediate(clone); }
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
            var mode = type.GetField("paintMode", flags);
            var paint = type.GetMethod("PaintCell", flags);
            mode.SetValue(window, Enum.Parse(mode.FieldType, "Spawn"));
            paint.Invoke(window, new object[] { 3, 3 });
            serialized.Update();
            Assert.That(serialized.FindProperty("spawns").GetArrayElementAtIndex(0).vector2IntValue, Is.EqualTo(new Vector2Int(3, 3)));
            mode.SetValue(window, Enum.Parse(mode.FieldType, "Moving"));
            paint.Invoke(window, new object[] { 4, 4 });
            serialized.Update();
            Assert.That(serialized.FindProperty("objects").arraySize, Is.EqualTo(1));
            var item = serialized.FindProperty("objects").GetArrayElementAtIndex(0);
            Assert.That(item.FindPropertyRelative("group").enumValueIndex, Is.EqualTo(1));
            Assert.That(item.FindPropertyRelative("prefab").objectReferenceValue, Is.Not.Null);
            Assert.That(IsValid(out var error), Is.True, error);
            mode.SetValue(window, Enum.Parse(mode.FieldType, "Spawn"));
            paint.Invoke(window, new object[] { 4, 4 });
            Assert.That(IsValid(out _), Is.False, "出生点和障碍重叠必须被拒绝");
            paint.Invoke(window, new object[] { 3, 3 });
            mode.SetValue(window, Enum.Parse(mode.FieldType, "Moving"));
            paint.Invoke(window, new object[] { 4, 4 });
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
            mode.SetValue(window, Enum.Parse(mode.FieldType, "EraseObject"));
            paint.Invoke(window, new object[] { 4, 4 });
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
            var mode = type.GetField("paintMode", flags);
            mode.SetValue(window, Enum.Parse(mode.FieldType, "Moving"));
            type.GetMethod("PaintCell", flags).Invoke(window, new object[] { 4, 4 });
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
            var mode = type.GetField("paintMode", flags);
            var paint = type.GetMethod("PaintCell", flags);
            mode.SetValue(window, Enum.Parse(mode.FieldType, "StaticHazard"));
            paint.Invoke(window, new object[] { 4, 4 });
            Assert.That(IsValid(out var error), Is.True, error);
            serialized.Update();
            Assert.That(serialized.FindProperty("objects").GetArrayElementAtIndex(0).FindPropertyRelative("prefab").objectReferenceValue.name, Is.EqualTo("StaticHazard"));
            mode.SetValue(window, Enum.Parse(mode.FieldType, "Moving"));
            paint.Invoke(window, new object[] { 5, 5 });
            serialized.Update();
            var patrol = serialized.FindProperty("objects").GetArrayElementAtIndex(1);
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
            var mode = type.GetField("paintMode", flags);
            var paint = type.GetMethod("PaintCell", flags);
            mode.SetValue(window, Enum.Parse(mode.FieldType, "StaticHazard"));
            paint.Invoke(window, new object[] { 5, 4 });
            Assert.That(IsValid(out var error), Is.True, error);
            var labels = (System.Collections.Generic.Dictionary<int, string>)type.GetMethod("BuildCellLabels", flags).Invoke(window, null);
            Assert.That(labels[4 * 21 + 4], Is.EqualTo("W"));
            Assert.That(labels[5 * 21 + 4], Is.EqualTo("H"));
            mode.SetValue(window, Enum.Parse(mode.FieldType, "EraseObject"));
            paint.Invoke(window, new object[] { 4, 4 });
            paint.Invoke(window, new object[] { 5, 4 });
            serialized.Update();
            Assert.That(serialized.FindProperty("objects").arraySize, Is.Zero);
        }
        finally { Undo.ClearUndo(map); UnityEngine.Object.DestroyImmediate(window); }
    }

    [Test]
    public void EditorModes_RemoveStaticWallBrush_AndPreserveTerrainEnumMapping()
    {
        var type = Type.GetType("EachOneCoin.Editor.ArenaMapEditorWindow, Assembly-CSharp-Editor", true);
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var labels = (string[])type.GetField("PaintModeLabels", flags).GetValue(null);
        var mode = type.GetNestedType("PaintMode", BindingFlags.NonPublic);
        Assert.That(labels.Length, Is.EqualTo(Enum.GetValues(mode).Length));
        Assert.That(labels, Does.Not.Contain("静态墙"));
        Assert.That(labels, Does.Contain("静止危险障碍"));
        var terrainLabels = (string[])type.GetField("TerrainLabels", flags).GetValue(null);
        var terrain = Type.GetType("EachOneCoin.Gameplay.ArenaTerrain, Assembly-CSharp", true);
        Assert.That(terrainLabels.Length, Is.EqualTo(Enum.GetValues(terrain).Length));
        Assert.That(terrainLabels[Convert.ToInt32(Enum.Parse(terrain, "Wall"))], Is.EqualTo("墙"));
        Assert.That(terrainLabels[Convert.ToInt32(Enum.Parse(terrain, "Ramp"))], Is.EqualTo("斜坡"));
        Assert.That(terrainLabels[Convert.ToInt32(Enum.Parse(terrain, "Step"))], Is.EqualTo("台阶"));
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
