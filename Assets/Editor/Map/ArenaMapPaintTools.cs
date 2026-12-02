using System;
using System.Collections.Generic;
using EachOneCoin.Gameplay;
using UnityEditor;
using UnityEngine;

namespace EachOneCoin.Editor
{
    internal static class ArenaMapPaintTools
    {
        internal const string PaperTilePath = "Assets/Prefabs/World/BoardPieces/PaperArenaTile.prefab";
        internal const string BoardPieceFolder = "Assets/Data/Maps/BoardPieces";
        private const string ObstacleFolder = "Assets/Prefabs/Gameplay/Obstacles/";
        private static readonly Vector2Int[] Directions = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        internal static Vector2Int Axis(int direction) => Directions[direction];

        internal static bool Contains(ArenaMapDefinition map, Vector2Int point) =>
            point.x >= 0 && point.y >= 0 && point.x < map.Width && point.y < map.Height;

        internal static ArenaMapCell Cell(ArenaMapDefinition map, Vector2Int point) => map.Cells[point.x * map.Height + point.y];

        internal static Vector2Int ObjectCell(ArenaMapDefinition map, ArenaMapObject item)
        {
            var cell = ArenaMapTopology.WorldToCell(map, item.position);
            return new Vector2Int(cell.X, cell.Y);
        }

        internal static int FindPiece(ArenaMapDefinition map, Vector2Int point)
        {
            var pieces = map.BoardPieces;
            for (int i = 0; i < pieces.Length; i++)
                if (pieces[i].origin == point || pieces[i].Footprint.Contains(point)) return i;
            return -1;
        }

        internal static int FindObject(ArenaMapDefinition map, Vector2Int point)
        {
            if (map.Objects == null) return -1;
            return Array.FindIndex(map.Objects, item => ObjectCell(map, item) == point);
        }

        internal static int FindPoint(Vector2Int[] points, Vector2Int point) => points == null ? -1 : Array.IndexOf(points, point);

        internal static bool TryPaintTile(ArenaMapDefinition map, ArenaBoardPieceDefinition piece, bool hole, Vector2Int point,
            int direction, int height, bool apply, out string error)
        {
            error = null;
            var placement = new ArenaBoardPiecePlacement { piece = piece, origin = point, direction = direction };
            if (!Contains(map, point) || (piece != null && (!placement.Fits(map.Width, map.Height) || direction < 0 || direction > 3)))
                return Reject("板块超出地图范围。", out error);
            if (piece != null && (piece.Prefab == null || piece.Mount == ArenaBoardPieceMount.Mine))
                return Reject("请选择可铺设的纸质板块。金币托盘在矿点面板中设置。", out error);

            int existing = FindPiece(map, point);
            if (existing >= 0 && (piece == null || map.BoardPieces[existing].origin != point))
                return Reject("此格已有板块，可先选中整块再修改或擦除。", out error);
            var edit = new TileEdit(map);
            if (existing >= 0) edit.RemovePiece(existing);
            var area = piece == null ? new RectInt(point, Vector2Int.one) : placement.Footprint;
            if (piece != null)
                foreach (var other in edit.Pieces)
                    if (other.Footprint.Overlaps(area)) return Reject("与其他板块的占格重叠。", out error);

            var terrain = piece == null ? (hole ? ArenaTerrain.Hole : ArenaTerrain.Ground) : PieceTerrain(piece);
            foreach (var target in area.allPositionsWithin)
            {
                bool protectedPoint = FindPoint(map.Spawns, target) >= 0 || FindPoint(map.Mines, target) >= 0;
                if (protectedPoint && (piece != null || hole)) return Reject($"({target.x}, {target.y}) 有出生点或矿点。", out error);
                if ((piece != null || hole) && FindObject(map, target) >= 0)
                    return Reject($"({target.x}, {target.y}) 有障碍物。", out error);
                if (terrain.HasValue)
                {
                    if (!ValidHeight(map, terrain.Value, height)) return Reject("高度超出可用范围。", out error);
                    edit.SetTerrain(target, terrain.Value, height, terrain == ArenaTerrain.Ramp ? direction : 0);
                }
            }
            if (piece != null) edit.InsertPiece(existing, placement);
            if (!edit.ValidateTerrainConnections(existing, out error)) return false;
            if (apply) edit.Commit(piece == null ? (hole ? "裁出空洞" : "铺普通纸地") : "放置或旋转纸质板块");
            return true;
        }

        internal static bool TryErase(ArenaMapDefinition map, Vector2Int point, bool apply, out string error)
        {
            error = null;
            if (!Contains(map, point)) return Reject("超出地图范围。", out error);
            if (FindPoint(map.Spawns, point) >= 0 || FindPoint(map.Mines, point) >= 0)
                return Reject("点位可用点位工具移动。托盘可在矿点面板移除。", out error);
            int piece = FindPiece(map, point);
            if (piece >= 0)
            {
                var edit = new TileEdit(map);
                edit.RemovePiece(piece);
                if (!edit.ValidateTerrainConnections(-1, out error)) return false;
                if (apply) edit.Commit("擦除纸质板块");
                return true;
            }

            int obstacle = FindObject(map, point);
            if (obstacle >= 0)
            {
                if (apply)
                {
                    var data = new SerializedObject(map);
                    data.FindProperty("objects").DeleteArrayElementAtIndex(obstacle);
                    Apply(data, "擦除障碍物");
                }
                return true;
            }
            return TryPaintTile(map, null, false, point, 0, Cell(map, point).height, apply, out error);
        }

        internal static bool TryMovePoint(ArenaMapDefinition map, bool mine, int slot, Vector2Int target, bool apply, out string error)
        {
            error = null;
            var points = mine ? map.Mines : map.Spawns;
            if (points == null || slot < 0 || slot >= points.Length || !Contains(map, target))
                return Reject("点位或目标格无效。", out error);
            Vector2Int previous = points[slot];
            if (previous == target) return true;
            var terrain = Cell(map, target).terrain;
            if (terrain != ArenaTerrain.Ground && terrain != ArenaTerrain.Slow)
                return Reject("出生点和矿点需要平地。", out error);
            if (FindPoint(map.Mines, target) >= 0 || FindPoint(map.Spawns, target) >= 0 ||
                FindObject(map, target) >= 0 || FindPiece(map, target) >= 0)
                return Reject("目标格已被点位、障碍物或板块占用。", out error);
            if (!apply) return true;

            var data = new SerializedObject(map);
            data.FindProperty(mine ? "mines" : "spawns").GetArrayElementAtIndex(slot).vector2IntValue = target;
            int tray = mine ? FindMineTray(map, previous) : -1;
            if (tray >= 0)
                data.FindProperty("boardPieces").GetArrayElementAtIndex(tray).FindPropertyRelative("origin").vector2IntValue = target;
            Apply(data, mine ? "移动矿点" : "移动出生点");
            return true;
        }

        internal static int FindMineTray(ArenaMapDefinition map, Vector2Int point) =>
            Array.FindIndex(map.BoardPieces, placement => placement.origin == point && placement.piece != null && placement.piece.Mount == ArenaBoardPieceMount.Mine);

        internal static bool TrySetMineTray(ArenaMapDefinition map, int slot, ArenaBoardPieceDefinition tray, bool enable, out string error)
        {
            error = null;
            if (map.Mines == null || slot < 0 || slot >= map.Mines.Length || !Contains(map, map.Mines[slot]))
                return Reject("矿点无效。", out error);
            var point = map.Mines[slot];
            int existing = FindMineTray(map, point);
            if (enable == (existing >= 0)) return true;
            if (enable && (tray == null || tray.Prefab == null || tray.Mount != ArenaBoardPieceMount.Mine || tray.Size != Vector2Int.one ||
                           FindPiece(map, point) >= 0 || FindObject(map, point) >= 0 ||
                           (Cell(map, point).terrain != ArenaTerrain.Ground && Cell(map, point).terrain != ArenaTerrain.Slow)))
                return Reject("这里无法放置金币托盘。", out error);
            var data = new SerializedObject(map);
            var entries = data.FindProperty("boardPieces");
            if (enable)
            {
                int index = entries.arraySize;
                entries.InsertArrayElementAtIndex(index);
                WritePiece(entries.GetArrayElementAtIndex(index), new ArenaBoardPiecePlacement { piece = tray, origin = point });
            }
            else entries.DeleteArrayElementAtIndex(existing);
            Apply(data, "设置金币托盘");
            return true;
        }

        internal static bool TryPlaceObstacle(ArenaMapDefinition map, ArenaMapObjectGroup group, Vector2Int point, bool apply, out string error)
        {
            error = null;
            if (!Contains(map, point)) return Reject("超出地图范围。", out error);
            var terrain = Cell(map, point).terrain;
            if (terrain == ArenaTerrain.Hole || terrain == ArenaTerrain.Wall || FindPiece(map, point) >= 0 ||
                FindObject(map, point) >= 0 || FindPoint(map.Spawns, point) >= 0 || FindPoint(map.Mines, point) >= 0)
                return Reject("此格已有地形限制、点位或障碍物。", out error);
            string name = group == ArenaMapObjectGroup.Moving ? "MovingObstacle" :
                          group == ArenaMapObjectGroup.Spike ? "SpikeTrap" : "StaticHazard";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ObstacleFolder + name + ".prefab");
            if (prefab == null) return Reject("缺少 " + name + " 预制体。", out error);

            var position = new Vector3(point.x - map.Width * 0.5f + 0.5f, group == ArenaMapObjectGroup.Static ? 0.5f :
                group == ArenaMapObjectGroup.Spike ? 0.01f : 0f, point.y - map.Height * 0.5f + 0.5f);
            var patrol = prefab.GetComponent<LinearPatrolObstacle>();
            bool shorten = patrol != null && !FitsPatrolEnd(map, position + patrol.ConfiguredEndOffset);
            Vector3 offset = Vector3.zero;
            if (shorten)
            {
                var end = position + patrol.ConfiguredEndOffset;
                end.x = Mathf.Clamp(end.x, (1 - map.Width) * 0.5f, (map.Width - 1) * 0.5f);
                end.z = Mathf.Clamp(end.z, (1 - map.Height) * 0.5f, (map.Height - 1) * 0.5f);
                offset = end - position;
            }
            if (!apply) return true;

            var data = new SerializedObject(map);
            var entries = data.FindProperty("objects");
            int index = entries.arraySize;
            entries.InsertArrayElementAtIndex(index);
            var entry = entries.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("id").stringValue = Guid.NewGuid().ToString("N");
            entry.FindPropertyRelative("group").enumValueIndex = (int)group;
            entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            entry.FindPropertyRelative("position").vector3Value = position;
            entry.FindPropertyRelative("rotation").vector3Value = Vector3.zero;
            entry.FindPropertyRelative("overridePatrolSpeed").boolValue = false;
            entry.FindPropertyRelative("patrolSpeed").floatValue = 0f;
            entry.FindPropertyRelative("overridePatrolEndOffset").boolValue = shorten;
            entry.FindPropertyRelative("patrolEndOffset").vector3Value = offset;
            entry.FindPropertyRelative("overridePatrolPhase").boolValue = false;
            entry.FindPropertyRelative("patrolPhase").floatValue = 0f;
            entry.FindPropertyRelative("overrideInitiallyVisible").boolValue = false;
            entry.FindPropertyRelative("initiallyVisible").boolValue = false;
            Apply(data, "放置纸质障碍物");
            return true;
        }

        internal static bool FitsPatrolEnd(ArenaMapDefinition map, Vector3 end)
        {
            var cell = ArenaMapTopology.WorldToCell(map, end);
            return IsFinite(end.x) && IsFinite(end.y) && IsFinite(end.z) && ArenaMapTopology.Contains(map, cell);
        }

        internal static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        internal static void Apply(SerializedObject data, string operation)
        {
            Undo.SetCurrentGroupName(operation);
            data.ApplyModifiedProperties();
        }

        private static bool Reject(string value, out string error)
        {
            error = value;
            return false;
        }

        private static bool ValidHeight(ArenaMapDefinition map, ArenaTerrain terrain, int height) =>
            height != int.MinValue && IsFinite(height * map.HeightUnit) &&
            (terrain != ArenaTerrain.Ramp || (height != int.MaxValue && IsFinite((height + 1f) * map.HeightUnit)));

        private static ArenaTerrain? PieceTerrain(ArenaBoardPieceDefinition piece)
        {
            switch (piece.Mount)
            {
                case ArenaBoardPieceMount.Ramp: return ArenaTerrain.Ramp;
                case ArenaBoardPieceMount.Bridge: return ArenaTerrain.Ground;
                case ArenaBoardPieceMount.Floor: return piece.FloorTerrain;
                default: return null;
            }
        }

        private static void WritePiece(SerializedProperty entry, ArenaBoardPiecePlacement placement)
        {
            entry.FindPropertyRelative("piece").objectReferenceValue = placement.piece;
            entry.FindPropertyRelative("origin").vector2IntValue = placement.origin;
            entry.FindPropertyRelative("direction").intValue = placement.direction;
        }

        private sealed class TileEdit
        {
            private readonly ArenaMapDefinition map;
            private readonly Dictionary<Vector2Int, ArenaMapCell> terrain = new Dictionary<Vector2Int, ArenaMapCell>();
            private List<ArenaBoardPiecePlacement> placements;
            private ArenaBoardPiecePlacement? added;

            internal TileEdit(ArenaMapDefinition map) => this.map = map;

            internal IReadOnlyList<ArenaBoardPiecePlacement> Pieces => placements != null
                ? (IReadOnlyList<ArenaBoardPiecePlacement>)placements : map.BoardPieces;

            private ArenaMapCell Read(Vector2Int point, bool staged = true) =>
                staged && terrain.TryGetValue(point, out var draft) ? draft : Cell(map, point);

            internal void SetTerrain(Vector2Int point, ArenaTerrain type, int height, int direction)
            {
                var original = Cell(map, point);
                if (original.terrain == type && original.height == height && original.direction == direction &&
                    original.tilePrefabOverride == null && original.meshOverride == null)
                    terrain.Remove(point);
                else terrain[point] = new ArenaMapCell { terrain = type, height = height, direction = direction };
            }

            internal void RemovePiece(int index)
            {
                placements = new List<ArenaBoardPiecePlacement>(map.BoardPieces);
                var previous = placements[index];
                placements.RemoveAt(index);
                if (previous.piece == null || !previous.Fits(map.Width, map.Height) || !PieceTerrain(previous.piece).HasValue) return;
                var restored = previous.piece.Mount == ArenaBoardPieceMount.Bridge ? ArenaTerrain.Hole : ArenaTerrain.Ground;
                foreach (var point in previous.Footprint.allPositionsWithin)
                    SetTerrain(point, restored, Cell(map, point).height, 0);
            }

            internal void InsertPiece(int index, ArenaBoardPiecePlacement placement)
            {
                if (placements == null) placements = new List<ArenaBoardPiecePlacement>(map.BoardPieces);
                if (index < 0) placements.Add(placement);
                else placements.Insert(index, placement);
                added = placement;
            }

            internal bool ValidateTerrainConnections(int replaced, out string error)
            {
                error = null;
                var affected = new HashSet<Vector2Int>();
                foreach (var point in terrain.Keys)
                {
                    affected.Add(point);
                    foreach (var axis in Directions)
                        if (Contains(map, point + axis)) affected.Add(point + axis);
                }
                foreach (var point in affected)
                {
                    var tile = Read(point);
                    if (tile.terrain == ArenaTerrain.Ramp && !RampConnected(point))
                    {
                        bool newRamp = added.HasValue && added.Value.piece.Mount == ArenaBoardPieceMount.Ramp && added.Value.Footprint.Contains(point);
                        if (newRamp || terrain.ContainsKey(point) || RampConnected(point, false))
                            return Reject($"斜坡 ({point.x}, {point.y}) 的高低两端需接对应高度的陆地。", out error);
                    }
                }
                for (int i = 0; i < Pieces.Count; i++)
                {
                    var entry = Pieces[i];
                    if (entry.piece == null || !entry.Fits(map.Width, map.Height)) continue;
                    bool justPlaced = added.HasValue && (i == replaced || (replaced < 0 && i == Pieces.Count - 1));
                    var area = entry.Footprint;
                    bool touched = false;
                    foreach (var point in area.allPositionsWithin)
                        if (affected.Contains(point)) { touched = true; break; }
                    if (!justPlaced && !touched) continue;
                    var mount = entry.piece.Mount;
                    int level = Read(entry.origin).height;
                    foreach (var point in area.allPositionsWithin)
                    {
                        var tile = Read(point);
                        var required = PieceTerrain(entry.piece);
                        if (tile.height != level || (required.HasValue ? tile.terrain != required.Value :
                            tile.terrain != ArenaTerrain.Ground && tile.terrain != ArenaTerrain.Slow && tile.terrain != ArenaTerrain.Step))
                            return Reject($"{entry.piece.DisplayName}的占格需要平整且匹配的地形。", out error);
                        if (mount == ArenaBoardPieceMount.Bridge)
                        {
                            var forward = entry.Forward;
                            var side = new Vector2Int(forward.y, -forward.x);
                            if (!IsHole(point + side) || !IsHole(point - side))
                                return Reject("窄纸桥两侧需要空洞。", out error);
                            if ((!area.Contains(point + forward) && !Connects(point, point + forward)) ||
                                (!area.Contains(point - forward) && !Connects(point, point - forward)))
                                return Reject("窄纸桥两端需要接通陆地。", out error);
                        }
                    }
                    if (mount == ArenaBoardPieceMount.Edge && !IsHole(entry.origin + entry.Forward))
                        return Reject("撕纸断边需朝向相邻空洞。", out error);
                    if (justPlaced && mount == ArenaBoardPieceMount.Ramp && (!RampConnected(entry.origin) ||
                        !IsFinite(map.HeightUnit / ArenaMapTopology.DefaultHeightUnit)))
                        return Reject("斜坡需要接通高低两端，并使用有效的每级高度。", out error);
                }
                return true;
            }

            private bool RampConnected(Vector2Int point, bool staged = true)
            {
                var cell = Read(point, staged);
                if (cell.terrain != ArenaTerrain.Ramp || cell.direction < 0 || cell.direction > 3) return false;
                Vector2Int forward = Axis(cell.direction);
                return Connects(point - forward, point, staged) && Connects(point, point + forward, staged);
            }

            private bool IsHole(Vector2Int point) => Contains(map, point) && Read(point).terrain == ArenaTerrain.Hole;

            // Evaluate the same edge rules as ArenaMapTopology against the proposed cells.
            private bool Connects(Vector2Int from, Vector2Int to, bool staged = true)
            {
                if (!Contains(map, from) || !Contains(map, to)) return false;
                var a = Read(from, staged);
                var b = Read(to, staged);
                if (a.terrain == ArenaTerrain.Hole || b.terrain == ArenaTerrain.Hole ||
                    a.terrain == ArenaTerrain.Wall || b.terrain == ArenaTerrain.Wall) return false;
                Vector2Int delta = to - from;
                int? aHeight = EdgeHeight(a, delta);
                int? bHeight = EdgeHeight(b, -delta);
                if (!aHeight.HasValue || !bHeight.HasValue) return false;
                return aHeight == bHeight ||
                    (a.terrain != ArenaTerrain.Ramp && b.terrain != ArenaTerrain.Ramp &&
                    (a.terrain == ArenaTerrain.Step || b.terrain == ArenaTerrain.Step) &&
                    Math.Abs((long)aHeight.Value - bHeight.Value) == 1);
            }

            private static int? EdgeHeight(ArenaMapCell cell, Vector2Int delta)
            {
                if (cell.terrain != ArenaTerrain.Ramp) return cell.height;
                if (cell.direction < 0 || cell.direction > 3 || cell.height == int.MaxValue) return null;
                var slope = Axis(cell.direction);
                int projection = delta.x * slope.x + delta.y * slope.y;
                if (projection == 0) return null;
                return cell.height + (projection > 0 ? 1 : 0);
            }

            internal void Commit(string operation)
            {
                if (terrain.Count == 0 && placements == null) return;
                var data = new SerializedObject(map);
                var cells = data.FindProperty("cells");
                foreach (var change in terrain)
                    WriteCell(cells.GetArrayElementAtIndex(change.Key.x * map.Height + change.Key.y), change.Value);
                if (placements != null)
                {
                    var entries = data.FindProperty("boardPieces");
                    entries.arraySize = placements.Count;
                    for (int i = 0; i < placements.Count; i++) WritePiece(entries.GetArrayElementAtIndex(i), placements[i]);
                }
                Apply(data, operation);
            }
        }

        internal static void WriteCell(SerializedProperty target, ArenaMapCell cell)
        {
            target.FindPropertyRelative("terrain").enumValueIndex = (int)cell.terrain;
            target.FindPropertyRelative("height").intValue = cell.height;
            target.FindPropertyRelative("direction").intValue = cell.direction;
            target.FindPropertyRelative("tilePrefabOverride").objectReferenceValue = cell.tilePrefabOverride;
            target.FindPropertyRelative("meshOverride").objectReferenceValue = cell.meshOverride;
        }
    }
}
