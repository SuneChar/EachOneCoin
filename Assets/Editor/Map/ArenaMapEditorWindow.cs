using EachOneCoin.Gameplay;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace EachOneCoin.Editor
{
    public sealed class ArenaMapEditorWindow : EditorWindow
    {
        private enum PaintMode { Terrain, Spawn, Mine, Moving, Spike, EraseObject, StaticHazard, BoardPiece, EraseBoardPiece }
        private static readonly string[] PaintModeLabels = { "地形", "出生点", "矿点", "移动障碍", "尖刺陷阱", "擦除障碍", "静止危险障碍", "纸质板块", "擦除纸质板块" };
        private static readonly string[] Directions = { "北", "东", "南", "西" };
        private static readonly string[] RampLabels = { "↑", "→", "↓", "←" };
        private static readonly string[] TerrainLabels = { "普通地面", "空洞", "减速地面", "墙", "斜坡", "台阶" };
        private ArenaMapDefinition map;
        private PaintMode paintMode;
        private int pointSlot;
        private ArenaTerrain brush;
        private int brushHeight;
        private int brushDirection;
        private ArenaBoardPieceDefinition boardBrush;
        private int boardDirection;
        private string boardBrushError;
        private int patrolDirection = 1;
        private float patrolDistance = 4f;
        private float patrolSpeed = 1.5f;
        private float patrolPhase;
        private int selectedMovingIndex = -1;
        private string selectedMovingId;
        private int requestedWidth = 21;
        private int requestedHeight = 21;
        private Vector2 scroll;
        private GUIStyle cellLabelStyle;
        private ArenaMapDefinition validatedMap;
        private bool validationDirty = true;
        private string validationError;
        private const float CellSize = 24f;

        [MenuItem("Tools/EachOneCoin/地图编辑器")]
        private static void Open() => GetWindow<ArenaMapEditorWindow>("地图编辑器");

        private void OnEnable()
        {
            Undo.undoRedoPerformed += InvalidateValidation;
            Undo.postprocessModifications += OnPostprocessModifications;
            EditorApplication.projectChanged += InvalidateValidation;
            InvalidateValidation();
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= InvalidateValidation;
            Undo.postprocessModifications -= OnPostprocessModifications;
            EditorApplication.projectChanged -= InvalidateValidation;
        }

        private void InvalidateValidation() { validationDirty = true; Repaint(); }
        private UndoPropertyModification[] OnPostprocessModifications(UndoPropertyModification[] changes)
        {
            foreach (var change in changes)
                if (change.currentValue != null && (change.currentValue.target == map || change.currentValue.target is ArenaBoardPieceDefinition))
                { validationDirty = true; break; }
            return changes;
        }

        private void OnGUI()
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginChangeCheck();
            map = (ArenaMapDefinition)EditorGUILayout.ObjectField("地图", map, typeof(ArenaMapDefinition), false);
            if (EditorGUI.EndChangeCheck()) { selectedMovingIndex = -1; boardBrushError = null; if (map != null) { requestedWidth = map.Width; requestedHeight = map.Height; } validationDirty = true; }
            if (GUILayout.Button("新建", GUILayout.Width(60))) CreateMap();
            EditorGUILayout.EndHorizontal();
            if (map == null) { EditorGUILayout.HelpBox("请选择或新建地图资源。", MessageType.Info); return; }

            var data = new SerializedObject(map);
            data.Update();
            EditorGUILayout.PropertyField(data.FindProperty("mapId"), new GUIContent("地图 ID"));
            EditorGUILayout.PropertyField(data.FindProperty("displayName"), new GUIContent("地图名称"));
            EditorGUILayout.PropertyField(data.FindProperty("heightUnit"), new GUIContent("每级高度"));
            EditorGUILayout.PropertyField(data.FindProperty("slowMultiplier"), new GUIContent("减速倍率"));
            EditorGUILayout.PropertyField(data.FindProperty("defaultTilePrefab"), new GUIContent("默认地块"));
            EditorGUILayout.PropertyField(data.FindProperty("wallPrefab"), new GUIContent("无伤墙"));
            EditorGUILayout.PropertyField(data.FindProperty("spawns"), new GUIContent("出生点"), true);
            EditorGUILayout.PropertyField(data.FindProperty("mines"), new GUIContent("矿点"), true);
            EditorGUILayout.PropertyField(data.FindProperty("objects"), new GUIContent("障碍物"), true);
            EditorGUILayout.PropertyField(data.FindProperty("boardPieces"), new GUIContent("纸质板块"), true);
            if (data.ApplyModifiedProperties()) validationDirty = true;
            EditorGUILayout.LabelField($"地图尺寸：{map.Width} × {map.Height}");
            requestedWidth = EditorGUILayout.IntField("新宽度", requestedWidth);
            requestedHeight = EditorGUILayout.IntField("新高度", requestedHeight);
            if (GUILayout.Button("调整尺寸")) ResizeMap();
            paintMode = (PaintMode)EditorGUILayout.Popup("编辑模式", (int)paintMode, PaintModeLabels);
            if (paintMode == PaintMode.BoardPiece)
            {
                EditorGUI.BeginChangeCheck();
                boardBrush = (ArenaBoardPieceDefinition)EditorGUILayout.ObjectField("板块资源", boardBrush, typeof(ArenaBoardPieceDefinition), false);
                boardDirection = EditorGUILayout.Popup("朝向", boardDirection, Directions);
                if (EditorGUI.EndChangeCheck()) boardBrushError = null;
                if (boardBrush != null)
                {
                    var area = new ArenaBoardPiecePlacement { piece = boardBrush, direction = boardDirection }.Footprint;
                    EditorGUILayout.HelpBox($"{boardBrush.DisplayName} · {area.width} × {area.height} 格。点击占位的左下角放置或替换。", MessageType.Info);
                }
                if (boardBrushError != null) EditorGUILayout.HelpBox(boardBrushError, MessageType.Warning);
            }
            else if (paintMode == PaintMode.Terrain)
            {
                brush = (ArenaTerrain)EditorGUILayout.Popup("地形画笔", (int)brush, TerrainLabels);
                brushHeight = EditorGUILayout.IntField("高度等级", brushHeight);
                brushDirection = EditorGUILayout.IntSlider("斜坡方向（0北 1东 2南 3西）", brushDirection, 0, 3);
                EditorGUILayout.HelpBox($"当前每级高度为 {map.HeightUnit:0.###} 单位。斜坡沿方向升高一级；台阶连接相邻一级高度。", MessageType.None);
            }
            else if (paintMode == PaintMode.Spawn || paintMode == PaintMode.Mine)
            {
                pointSlot = EditorGUILayout.IntSlider("点位编号", pointSlot + 1, 1, 4) - 1;
                if (paintMode == PaintMode.Mine)
                {
                    var names = new SerializedObject(map);
                    EditMineName(names, "mineDisplayNames", "金矿显示名称", map.MineDisplayName(pointSlot));
                    EditMineName(names, "mineAnnouncementNames", "金矿播报名称", map.MineAnnouncementName(pointSlot));
                }
            }
            else if (paintMode == PaintMode.Moving)
            {
                patrolDirection = EditorGUILayout.Popup("巡逻方向", patrolDirection, new[] { "北", "东", "南", "西" });
                patrolDistance = Mathf.Max(0f, EditorGUILayout.FloatField("移动范围", patrolDistance));
                patrolSpeed = Mathf.Max(0f, EditorGUILayout.FloatField("移动速度", patrolSpeed));
                patrolPhase = EditorGUILayout.Slider("往返周期相位", patrolPhase, 0f, 1f);
                EditorGUILayout.HelpBox("相位 0 为起点出发，0.5 为终点返回。点击已放置的移动障碍可选中并编辑。", MessageType.None);
                DrawSelectedPatrol();
            }
            if (validatedMap != map || validationDirty)
            {
                validatedMap = map;
                ArenaMapValidator.TryValidate(map, out validationError);
                validationDirty = false;
            }
            if (validationError != null) EditorGUILayout.HelpBox(validationError, MessageType.Error);
            else EditorGUILayout.HelpBox("地图基础校验通过。", MessageType.Info);
            DrawLegend();
            DrawGrid();
        }

        private void EditMineName(SerializedObject data, string propertyName, string label, string current)
        {
            EditorGUI.BeginChangeCheck();
            string value = EditorGUILayout.TextField(label, current);
            if (!EditorGUI.EndChangeCheck()) return;
            var names = data.FindProperty(propertyName);
            if (names.arraySize < 4) names.arraySize = 4;
            names.GetArrayElementAtIndex(pointSlot).stringValue = value;
            data.ApplyModifiedProperties();
            validationDirty = true;
        }

        private void DrawSelectedPatrol()
        {
            if (map.Objects == null || selectedMovingIndex < 0 || selectedMovingIndex >= map.Objects.Length || map.Objects[selectedMovingIndex].group != ArenaMapObjectGroup.Moving || map.Objects[selectedMovingIndex].id != selectedMovingId) return;
            var item = map.Objects[selectedMovingIndex];
            var component = item.prefab != null ? item.prefab.GetComponent<LinearPatrolObstacle>() : null;
            if (component == null) return;
            Vector3 offset = item.overridePatrolEndOffset ? item.patrolEndOffset : component.ConfiguredEndOffset;
            int direction = Mathf.Abs(offset.x) > Mathf.Abs(offset.z) ? (offset.x >= 0 ? 1 : 3) : (offset.z >= 0 ? 0 : 2);
            float speed = item.overridePatrolSpeed ? item.patrolSpeed : component.ConfiguredSpeed;
            float phase = item.overridePatrolPhase ? item.patrolPhase : 0f;
            EditorGUILayout.LabelField("已选移动障碍", item.id, EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            int newDirection = EditorGUILayout.Popup("方向", direction, new[] { "北", "东", "南", "西" });
            float distance = Mathf.Max(0f, EditorGUILayout.FloatField("范围", new Vector2(offset.x, offset.z).magnitude));
            bool pathChanged = EditorGUI.EndChangeCheck();
            EditorGUI.BeginChangeCheck();
            float newSpeed = Mathf.Max(0f, EditorGUILayout.FloatField("速度", speed));
            bool speedChanged = EditorGUI.EndChangeCheck();
            EditorGUI.BeginChangeCheck();
            float newPhase = EditorGUILayout.Slider("相位", phase, 0f, 1f);
            bool phaseChanged = EditorGUI.EndChangeCheck();
            if (!pathChanged && !speedChanged && !phaseChanged) return;
            var data = new SerializedObject(map);
            var target = data.FindProperty("objects").GetArrayElementAtIndex(selectedMovingIndex);
            if (pathChanged)
            {
                Vector3 axis = newDirection == 0 ? Vector3.forward : newDirection == 1 ? Vector3.right : newDirection == 2 ? Vector3.back : Vector3.left;
                target.FindPropertyRelative("overridePatrolEndOffset").boolValue = true;
                target.FindPropertyRelative("patrolEndOffset").vector3Value = axis * distance;
            }
            if (speedChanged)
            {
                target.FindPropertyRelative("overridePatrolSpeed").boolValue = true;
                target.FindPropertyRelative("patrolSpeed").floatValue = newSpeed;
            }
            if (phaseChanged)
            {
                target.FindPropertyRelative("overridePatrolPhase").boolValue = true;
                target.FindPropertyRelative("patrolPhase").floatValue = newPhase;
            }
            data.ApplyModifiedProperties();
            validationDirty = true;
        }

        private static readonly Color LegacyWallMarkColor = new Color(0.3f, 0.3f, 0.34f);
        private static readonly Color HazardMarkColor = new Color(0.7f, 0.16f, 0.12f);

        private static void DrawLegendSwatch(Color color, string label)
        {
            Rect swatch = GUILayoutUtility.GetRect(14f, 14f, GUILayout.Width(14f), GUILayout.Height(14f));
            if (Event.current.type == EventType.Repaint) EditorGUI.DrawRect(swatch, color);
            GUILayout.Label(label, EditorStyles.miniLabel, GUILayout.Width(58f));
        }

        private static void DrawLegend()
        {
            EditorGUILayout.LabelField("地图图例", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            DrawLegendSwatch(ColorFor(ArenaTerrain.Ground), "普通地面");
            DrawLegendSwatch(ColorFor(ArenaTerrain.Hole), "空洞");
            DrawLegendSwatch(ColorFor(ArenaTerrain.Slow), "减速地面");
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            DrawLegendSwatch(ColorFor(ArenaTerrain.Wall), "墙（无伤）");
            DrawLegendSwatch(ColorFor(ArenaTerrain.Ramp), "斜坡");
            DrawLegendSwatch(ColorFor(ArenaTerrain.Step), "台阶");
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            DrawLegendSwatch(LegacyWallMarkColor, "W 旧墙");
            DrawLegendSwatch(HazardMarkColor, "H 危险障碍");
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField("P1–P4 出生点   M1–M4 金矿   D 移动障碍   T 尖刺陷阱", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("箭头：斜坡上升方向；数字：非零地形高度等级。", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("青色边线：纸质板块占位。擦除时点击占位内任意一格。", EditorStyles.miniLabel);
        }

        private void DrawGrid()
        {
            if (map.Cells == null || map.Width <= 0 || map.Height <= 0 || (long)map.Width * map.Height != map.Cells.Length) return;
            scroll = EditorGUILayout.BeginScrollView(scroll);
            float width = map.Width * CellSize;
            float height = map.Height * CellSize;
            Rect area = GUILayoutUtility.GetRect(width, height, GUILayout.ExpandWidth(false), GUILayout.ExpandHeight(false));
            var evt = Event.current;
            if (evt.type == EventType.Repaint)
            {
                int left = Mathf.Clamp(Mathf.FloorToInt(scroll.x / CellSize), 0, map.Width);
                int right = Mathf.Clamp(Mathf.CeilToInt((scroll.x + position.width) / CellSize), 0, map.Width);
                int bottom = Mathf.Clamp(Mathf.FloorToInt(scroll.y / CellSize), 0, map.Height);
                int top = Mathf.Clamp(Mathf.CeilToInt((scroll.y + position.height) / CellSize), 0, map.Height);
                if (cellLabelStyle == null)
                {
                    cellLabelStyle = new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 10 };
                    cellLabelStyle.normal.textColor = Color.white;
                }
                var marks = BuildCellLabels();
                var boardCells = BuildBoardCells();
                for (int row = bottom; row < top; row++) for (int x = left; x < right; x++)
                {
                    int y = map.Height - 1 - row;
                    var cell = map.Cells[x * map.Height + y];
                    var rect = new Rect(area.x + x * CellSize, area.y + row * CellSize, CellSize - 1, CellSize - 1);
                    EditorGUI.DrawRect(rect, ColorFor(cell.terrain));
                    int key = x * map.Height + y;
                    string content = marks.TryGetValue(key, out string label) ? label : cell.terrain == ArenaTerrain.Ramp ? RampLabels[Mathf.Clamp(cell.direction, 0, 3)] : cell.height != 0 ? cell.height.ToString() : "";
                    if (content == "W" || content == "H")
                        EditorGUI.DrawRect(new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, rect.height - 6f), content == "H" ? HazardMarkColor : LegacyWallMarkColor);
                    if (boardCells.TryGetValue(key, out var placement))
                    {
                        EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, 2f), new Color(0.37f, 0.83f, 0.68f));
                        if (content.Length == 0 && placement.origin == new Vector2Int(x, y)) content = RampLabels[placement.direction];
                        GUI.Label(rect, new GUIContent(content, placement.piece.DisplayName), cellLabelStyle);
                    }
                    else if (content.Length > 0) GUI.Label(rect, content, cellLabelStyle);
                }
            }
            if ((evt.type == EventType.MouseDown || evt.type == EventType.MouseDrag) && evt.button == 0 && area.Contains(evt.mousePosition))
            {
                int x = Mathf.FloorToInt((evt.mousePosition.x - area.x) / CellSize);
                int y = map.Height - 1 - Mathf.FloorToInt((evt.mousePosition.y - area.y) / CellSize);
                if (x >= 0 && x < map.Width && y >= 0 && y < map.Height)
                {
                    PaintCell(x, y);
                    evt.Use();
                    Repaint();
                }
            }
            EditorGUILayout.EndScrollView();
        }

        private Dictionary<int, ArenaBoardPiecePlacement> BuildBoardCells()
        {
            var result = new Dictionary<int, ArenaBoardPiecePlacement>();
            foreach (var placement in map.BoardPieces)
            {
                if (placement.direction < 0 || placement.direction > 3 || !placement.Fits(map.Width, map.Height)) continue;
                foreach (var point in placement.Footprint.allPositionsWithin)
                    result[point.x * map.Height + point.y] = placement;
            }
            return result;
        }

        private System.Collections.Generic.Dictionary<int, string> BuildCellLabels()
        {
            var labels = new System.Collections.Generic.Dictionary<int, string>();
            void Put(Vector2Int point, string label)
            {
                if (point.x >= 0 && point.y >= 0 && point.x < map.Width && point.y < map.Height)
                    labels[point.x * map.Height + point.y] = label;
            }
            if (map.Objects != null) foreach (var item in map.Objects)
            {
                var cell = ArenaMapTopology.WorldToCell(map, item.position);
                string label = item.group == ArenaMapObjectGroup.Static
                    ? item.prefab != null && item.prefab.GetComponent<LethalObstacle>() != null ? "H" : "W"
                    : item.group == ArenaMapObjectGroup.Moving ? "D" : "T";
                Put(new Vector2Int(cell.X, cell.Y), label);
            }
            if (map.Mines != null) for (int i = 0; i < map.Mines.Length; i++) Put(map.Mines[i], "M" + (i + 1));
            if (map.Spawns != null) for (int i = 0; i < map.Spawns.Length; i++) Put(map.Spawns[i], "P" + (i + 1));
            return labels;
        }

        private void PaintCell(int x, int y)
        {
            validationDirty = true;
            if (paintMode == PaintMode.BoardPiece || paintMode == PaintMode.EraseBoardPiece)
            {
                PaintBoardPiece(new Vector2Int(x, y));
                return;
            }
            if (paintMode == PaintMode.Terrain)
            {
                Undo.RecordObject(map, "编辑地图地形");
                int index = x * map.Height + y;
                var painted = map.Cells[index];
                painted.terrain = brush;
                painted.height = brushHeight;
                painted.direction = brushDirection;
                map.Cells[index] = painted;
                EditorUtility.SetDirty(map);
                return;
            }
            var data = new SerializedObject(map);
            if (paintMode == PaintMode.Spawn || paintMode == PaintMode.Mine)
            {
                var points = data.FindProperty(paintMode == PaintMode.Spawn ? "spawns" : "mines");
                if (pointSlot >= points.arraySize) return;
                points.GetArrayElementAtIndex(pointSlot).vector2IntValue = new Vector2Int(x, y);
                data.ApplyModifiedProperties();
                return;
            }
            var objects = data.FindProperty("objects");
            int existing = -1;
            if (map.Objects != null) for (int i = 0; i < map.Objects.Length; i++)
            {
                var cell = ArenaMapTopology.WorldToCell(map, map.Objects[i].position);
                if (cell.X == x && cell.Y == y) { existing = i; break; }
            }
            if (paintMode == PaintMode.EraseObject)
            {
                if (existing >= 0) { objects.DeleteArrayElementAtIndex(existing); data.ApplyModifiedProperties(); selectedMovingIndex = -1; }
                return;
            }
            if (existing >= 0)
            {
                if (paintMode == PaintMode.Moving && map.Objects[existing].group == ArenaMapObjectGroup.Moving) { selectedMovingIndex = existing; selectedMovingId = map.Objects[existing].id; }
                return;
            }
            int group = paintMode == PaintMode.StaticHazard ? 0 : paintMode == PaintMode.Moving ? 1 : 2;
            string prefabName = paintMode == PaintMode.StaticHazard ? "StaticHazard" : group == 1 ? "MovingObstacle" : "SpikeTrap";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gameplay/Obstacles/" + prefabName + ".prefab");
            if (prefab == null) { Debug.LogWarning("缺少障碍物 Prefab：" + prefabName); return; }
            objects.InsertArrayElementAtIndex(objects.arraySize);
            var entry = objects.GetArrayElementAtIndex(objects.arraySize - 1);
            entry.FindPropertyRelative("id").stringValue = System.Guid.NewGuid().ToString("N");
            entry.FindPropertyRelative("group").enumValueIndex = group;
            entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            entry.FindPropertyRelative("position").vector3Value = new Vector3(x - map.Width * 0.5f + 0.5f, group == 0 ? 0.5f : group == 2 ? 0.01f : 0f, y - map.Height * 0.5f + 0.5f);
            entry.FindPropertyRelative("rotation").vector3Value = Vector3.zero;
            entry.FindPropertyRelative("overridePatrolSpeed").boolValue = group == 1;
            entry.FindPropertyRelative("patrolSpeed").floatValue = group == 1 ? patrolSpeed : 0f;
            entry.FindPropertyRelative("overridePatrolEndOffset").boolValue = group == 1;
            Vector3 direction = patrolDirection == 0 ? Vector3.forward : patrolDirection == 1 ? Vector3.right : patrolDirection == 2 ? Vector3.back : Vector3.left;
            entry.FindPropertyRelative("patrolEndOffset").vector3Value = group == 1 ? direction * patrolDistance : Vector3.zero;
            entry.FindPropertyRelative("overridePatrolPhase").boolValue = group == 1;
            entry.FindPropertyRelative("patrolPhase").floatValue = group == 1 ? patrolPhase : 0f;
            entry.FindPropertyRelative("overrideInitiallyVisible").boolValue = false;
            entry.FindPropertyRelative("initiallyVisible").boolValue = false;
            data.ApplyModifiedProperties();
            if (group == 1) { selectedMovingIndex = map.Objects.Length - 1; selectedMovingId = map.Objects[selectedMovingIndex].id; }
        }

        private void PaintBoardPiece(Vector2Int origin)
        {
            bool erase = paintMode == PaintMode.EraseBoardPiece;
            var placement = new ArenaBoardPiecePlacement { piece = boardBrush, origin = origin, direction = boardDirection };
            boardBrushError = null;
            if (!erase && !placement.Fits(map.Width, map.Height))
            {
                boardBrushError = boardBrush == null ? "请选择板块资源。" : "板块占格超出地图范围。";
                return;
            }

            int index = -1;
            var entries = map.BoardPieces;
            for (int i = 0; i < entries.Length; i++)
            {
                var current = entries[i];
                if (erase)
                {
                    if (current.origin != origin && !current.Footprint.Contains(origin)) continue;
                    index = i;
                    break;
                }
                if (current.origin == origin) index = i;
                else if (current.Footprint.Overlaps(placement.Footprint))
                {
                    boardBrushError = "与其他板块占格重叠。";
                    return;
                }
            }

            if (erase && index < 0) return;
            if (!erase && index >= 0 && entries[index].piece == boardBrush && entries[index].direction == boardDirection) return;
            var data = new SerializedObject(map);
            var list = data.FindProperty("boardPieces");
            if (erase) list.DeleteArrayElementAtIndex(index);
            else
            {
                if (index < 0)
                {
                    index = list.arraySize;
                    list.InsertArrayElementAtIndex(index);
                }
                var entry = list.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("piece").objectReferenceValue = boardBrush;
                entry.FindPropertyRelative("origin").vector2IntValue = origin;
                entry.FindPropertyRelative("direction").intValue = boardDirection;
            }
            data.ApplyModifiedProperties();
        }

        private static Color ColorFor(ArenaTerrain terrain)
        {
            switch (terrain)
            {
                case ArenaTerrain.Hole: return Color.black;
                case ArenaTerrain.Wall: return new Color(0.35f, 0.35f, 0.4f);
                case ArenaTerrain.Slow: return new Color(0.2f, 0.45f, 0.8f);
                case ArenaTerrain.Ramp: return new Color(0.8f, 0.6f, 0.2f);
                case ArenaTerrain.Step: return new Color(0.65f, 0.4f, 0.2f);
                default: return new Color(0.35f, 0.65f, 0.35f);
            }
        }

        private void ResizeMap()
        {
            validationDirty = true;
            long count = (long)requestedWidth * requestedHeight;
            if (requestedWidth <= 0 || requestedHeight <= 0 || count > int.MaxValue)
            {
                EditorUtility.DisplayDialog("尺寸无效", "宽高必须为正，且格子总数不能超出整数范围。", "确定");
                return;
            }
            foreach (var placement in map.BoardPieces)
                if (!placement.Fits(requestedWidth, requestedHeight))
                {
                    EditorUtility.DisplayDialog("板块将超出地图", "请先移动或擦除受影响的纸质板块。", "确定");
                    return;
                }
            if (count > 1000000 && !EditorUtility.DisplayDialog("大型地图", $"地图包含 {count} 个格子，可能消耗大量内存。继续吗？", "继续", "取消")) return;
            ArenaMapCell[] cells;
            try { cells = new ArenaMapCell[(int)count]; }
            catch (System.OutOfMemoryException) { EditorUtility.DisplayDialog("内存不足", "无法为该地图分配格子。", "确定"); return; }
            if (map.Cells == null || map.Width <= 0 || map.Height <= 0 || (long)map.Width * map.Height != map.Cells.Length)
            {
                EditorUtility.DisplayDialog("地图数据无效", "原地图的格子数量与尺寸不匹配，无法安全调整。", "确定");
                return;
            }
            int copyWidth = Mathf.Min(map.Width, requestedWidth);
            int copyHeight = Mathf.Min(map.Height, requestedHeight);
            for (int x = 0; x < copyWidth; x++)
                System.Array.Copy(map.Cells, x * map.Height, cells, x * requestedHeight, copyHeight);
            float offsetX = (map.Width - requestedWidth) * 0.5f;
            float offsetZ = (map.Height - requestedHeight) * 0.5f;
            Undo.RecordObject(map, "调整地图尺寸");
            var data = new SerializedObject(map);
            data.FindProperty("width").intValue = requestedWidth;
            data.FindProperty("height").intValue = requestedHeight;
            var target = data.FindProperty("cells");
            target.arraySize = cells.Length;
            for (int i = 0; i < cells.Length; i++)
            {
                var cell = target.GetArrayElementAtIndex(i);
                cell.FindPropertyRelative("terrain").enumValueIndex = (int)cells[i].terrain;
                cell.FindPropertyRelative("height").intValue = cells[i].height;
                cell.FindPropertyRelative("direction").intValue = cells[i].direction;
                cell.FindPropertyRelative("tilePrefabOverride").objectReferenceValue = cells[i].tilePrefabOverride;
                cell.FindPropertyRelative("meshOverride").objectReferenceValue = cells[i].meshOverride;
            }
            var objects = data.FindProperty("objects");
            for (int i = 0; i < objects.arraySize; i++)
            {
                var position = objects.GetArrayElementAtIndex(i).FindPropertyRelative("position");
                var value = position.vector3Value;
                value.x += offsetX; value.z += offsetZ;
                position.vector3Value = value;
            }
            data.ApplyModifiedProperties();
            EditorUtility.SetDirty(map);
        }

        private void CreateMap()
        {
            string path = EditorUtility.SaveFilePanelInProject("新建地图", "ArenaMap", "asset", "选择地图保存位置", "Assets/Data/Maps");
            if (string.IsNullOrEmpty(path)) return;
            if (AssetDatabase.LoadMainAssetAtPath(path) != null || System.IO.File.Exists(path))
            {
                EditorUtility.DisplayDialog("无法创建地图", "该路径已有资源，请选择新的文件名，避免覆盖现有资源。", "确定");
                return;
            }
            var created = CreateInstance<ArenaMapDefinition>();
            var data = new SerializedObject(created);
            data.FindProperty("mapId").stringValue = System.Guid.NewGuid().ToString("N");
            data.FindProperty("displayName").stringValue = System.IO.Path.GetFileNameWithoutExtension(path);
            data.FindProperty("defaultTilePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/ArenaTile.prefab");
            data.FindProperty("wallPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gameplay/Obstacles/StaticObstacle.prefab");
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(created, path);
            var catalog = AssetDatabase.LoadAssetAtPath<ArenaMapCatalog>("Assets/Data/Maps/ArenaMapCatalog.asset");
            if (catalog != null)
            {
                var catalogData = new SerializedObject(catalog);
                var maps = catalogData.FindProperty("maps");
                maps.InsertArrayElementAtIndex(maps.arraySize);
                maps.GetArrayElementAtIndex(maps.arraySize - 1).objectReferenceValue = created;
                catalogData.ApplyModifiedProperties();
                EditorUtility.SetDirty(catalog);
            }
            else Debug.LogWarning("未找到地图目录，创建的地图不会出现在选图列表中。", created);
            AssetDatabase.SaveAssets();
            map = created;
            Selection.activeObject = created;
        }
    }
}
