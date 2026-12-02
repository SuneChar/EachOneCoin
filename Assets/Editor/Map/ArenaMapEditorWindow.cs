using System;
using System.Collections.Generic;
using EachOneCoin.Gameplay;
using UnityEditor;
using UnityEngine;

namespace EachOneCoin.Editor
{
    public sealed class ArenaMapEditorWindow : EditorWindow
    {
        private enum Tool { Paint, Select, Erase }
        private enum Palette { Tiles, Points, Obstacles }
        private enum Brush { Paper, Hole, Piece, Spawn, Mine, Moving, Spike, StaticHazard }

        private static readonly string[] ToolLabels = { "铺设", "选择", "擦除" };
        private static readonly string[] PaletteLabels = { "地块", "点位", "障碍" };
        private static readonly string[] Directions = { "北 ↑", "东 →", "南 ↓", "西 ←" };
        private static readonly string[] Arrows = { "↑", "→", "↓", "←" };
        private static readonly string[] SpawnLabels = { "P1", "P2", "P3", "P4" };
        private static readonly string[] MineLabels = { "M1", "M2", "M3", "M4" };
        private static readonly Color BoardMark = new Color(.21f, .48f, .62f);
        private static readonly Color SelectedMark = new Color(.20f, .61f, .95f);

        [SerializeField] private ArenaMapDefinition map;
        private readonly List<ArenaBoardPieceDefinition> pieces = new List<ArenaBoardPieceDefinition>();
        private readonly Dictionary<Vector2Int, string> marks = new Dictionary<Vector2Int, string>();
        private readonly Dictionary<Vector2Int, ArenaBoardPiecePlacement> occupied = new Dictionary<Vector2Int, ArenaBoardPiecePlacement>();
        private Tool tool;
        private Palette palette;
        private Brush brush;
        private ArenaBoardPieceDefinition brushPiece;
        private ArenaBoardPieceDefinition tray;
        private int elevation;
        private int direction;
        private int pointSlot;
        private int requestedWidth;
        private int requestedHeight;
        private bool settingsOpen;
        private bool dirty = true;
        private bool networkCompatible;
        private float cellSize = 25f;
        private Vector2 mapScroll;
        private Vector2 brushScroll;
        private Vector2 detailScroll;
        private Vector2Int? selection;
        private Vector2Int? hover;
        private string hoverError;
        private string actionError;
        private string validationError;
        private GUIStyle cellLabel;
        private int stroke = -1;
        private Vector2Int? strokeCell;
        private double nextPreviewRepaint;

        [MenuItem("Tools/EachOneCoin/地图编辑器")]
        private static void Open()
        {
            var window = GetWindow<ArenaMapEditorWindow>("地图编辑器");
            window.minSize = new Vector2(790f, 480f);
        }

        private void OnEnable()
        {
            wantsMouseMove = true;
            Undo.undoRedoPerformed += Invalidate;
            Undo.postprocessModifications += OnModifications;
            EditorApplication.projectChanged += ReloadPieces;
            SetMap(map);
            ReloadPieces();
        }

        private void OnDisable()
        {
            EndStroke();
            Undo.undoRedoPerformed -= Invalidate;
            Undo.postprocessModifications -= OnModifications;
            EditorApplication.projectChanged -= ReloadPieces;
        }

        private void OnLostFocus() => EndStroke();

        private UndoPropertyModification[] OnModifications(UndoPropertyModification[] changes)
        {
            foreach (var change in changes)
            {
                var target = change.currentValue?.target;
                if (target == map || target is ArenaBoardPieceDefinition) { Invalidate(); break; }
            }
            return changes;
        }

        private void ReloadPieces()
        {
            pieces.Clear();
            tray = null;
            foreach (string guid in AssetDatabase.FindAssets("t:ArenaBoardPieceDefinition", new[] { ArenaMapPaintTools.BoardPieceFolder }))
            {
                var piece = AssetDatabase.LoadAssetAtPath<ArenaBoardPieceDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (piece == null || piece.Prefab == null) continue;
                if (piece.Mount != ArenaBoardPieceMount.Mine) pieces.Add(piece);
                else if (tray == null || piece.name == "CoinTray") tray = piece;
            }
            pieces.Sort((a, b) =>
            {
                int mount = a.Mount.CompareTo(b.Mount);
                return mount != 0 ? mount : StringComparer.CurrentCulture.Compare(a.DisplayName, b.DisplayName);
            });
            if (brush == Brush.Piece && !pieces.Contains(brushPiece)) SetBrush(Brush.Paper);
            Invalidate();
        }

        private void SetMap(ArenaMapDefinition value)
        {
            EndStroke();
            map = value;
            selection = null;
            mapScroll = Vector2.zero;
            actionError = null;
            requestedWidth = map != null ? map.Width : 21;
            requestedHeight = map != null ? map.Height : 21;
            Invalidate();
        }

        private void Invalidate()
        {
            dirty = true;
            hover = null;
            hoverError = null;
            Repaint();
        }

        private void OnGUI()
        {
            if (Event.current.rawType == EventType.MouseUp) EndStroke();
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("地图", GUILayout.Width(28f));
                var next = (ArenaMapDefinition)EditorGUILayout.ObjectField(map, typeof(ArenaMapDefinition), false);
                if (next != map) SetMap(next);
                if (GUILayout.Button("新建", EditorStyles.toolbarButton, GUILayout.Width(55f))) CreateMap();
                using (new EditorGUI.DisabledScope(map == null))
                {
                    if (GUILayout.Button("保存", EditorStyles.toolbarButton, GUILayout.Width(55f))) AssetDatabase.SaveAssetIfDirty(map);
                    settingsOpen = GUILayout.Toggle(settingsOpen, "地图设置", EditorStyles.toolbarButton, GUILayout.Width(80f));
                }
            }
            if (map == null) { EditorGUILayout.HelpBox("请选择地图资源，或新建一张纸质地图。", MessageType.Info); return; }
            if (settingsOpen) DrawMapSettings();
            if (map.Cells == null || map.Width <= 0 || map.Height <= 0 || (long)map.Width * map.Height != map.Cells.Length)
            { EditorGUILayout.HelpBox("地图尺寸和格子数据不匹配。", MessageType.Error); return; }

            if (dirty) RebuildGrid();
            DrawToolbar();
            HandleKeys();
            using (new EditorGUILayout.HorizontalScope(GUILayout.ExpandHeight(true)))
            {
                DrawPalette();
                DrawGrid();
                DrawSelection();
            }
            // Reserve the same amount of space during Layout and Repaint.
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Height(42f)))
            {
                EditorGUILayout.LabelField(actionError ?? hoverError ?? "P 出生点 · M 矿点 · D 纸柱 · T 尖刺 · H 危险障碍 · W 旧墙", EditorStyles.miniLabel);
                string status = validationError ?? (networkCompatible ? "校验通过 · 单机与局域网" : "校验通过 · 单机");
                var color = GUI.contentColor;
                if (validationError != null) GUI.contentColor = new Color(1f, .58f, .53f);
                EditorGUILayout.LabelField(status, EditorStyles.miniLabel);
                GUI.contentColor = color;
            }
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                var next = (Tool)GUILayout.Toolbar((int)tool, ToolLabels, EditorStyles.toolbarButton, GUILayout.Width(180f));
                if (next != tool) SetTool(next);
                GUILayout.Label($"{map.Width} × {map.Height}", EditorStyles.miniLabel, GUILayout.Width(65f));
                GUILayout.FlexibleSpace();
                GUILayout.Label("网格大小", EditorStyles.miniLabel, GUILayout.Width(55f));
                cellSize = Mathf.Round(GUILayout.HorizontalSlider(cellSize, 17f, 42f, GUILayout.Width(94f)));
            }
        }

        private void SetTool(Tool next)
        {
            tool = next;
            actionError = null;
            hover = null;
            hoverError = null;
        }

        private void SetBrush(Brush next, ArenaBoardPieceDefinition piece = null)
        {
            brush = next;
            brushPiece = piece;
            if (piece != null && piece.Mount == ArenaBoardPieceMount.Floor && piece.FloorTerrain == ArenaTerrain.Step)
                elevation = Mathf.Max(1, elevation);
            SetTool(Tool.Paint);
        }

        private void DrawMapSettings()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                var data = new SerializedObject(map);
                EditorGUILayout.PropertyField(data.FindProperty("displayName"), new GUIContent("地图名称"));
                EditorGUILayout.PropertyField(data.FindProperty("environmentPrefab"), new GUIContent("环境模型", "仅供视觉装饰；不包含地块、碰撞体、刚体或脚本。"));
                EditorGUILayout.PropertyField(data.FindProperty("heightUnit"), new GUIContent("每级高度"));
                EditorGUILayout.PropertyField(data.FindProperty("slowMultiplier"), new GUIContent("减速倍率"));
                if (data.ApplyModifiedProperties()) Invalidate();
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.PrefixLabel("地图尺寸");
                    requestedWidth = EditorGUILayout.DelayedIntField(requestedWidth, GUILayout.Width(52f));
                    GUILayout.Label("×", GUILayout.Width(16f));
                    requestedHeight = EditorGUILayout.DelayedIntField(requestedHeight, GUILayout.Width(52f));
                    using (new EditorGUI.DisabledScope(requestedWidth == map.Width && requestedHeight == map.Height))
                        if (GUILayout.Button("调整", GUILayout.Width(60f))) ResizeMap();
                }
            }
        }


        private void DrawPalette()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(172f), GUILayout.ExpandHeight(true)))
            {
                var next = (Palette)GUILayout.Toolbar((int)palette, PaletteLabels);
                if (next != palette)
                {
                    palette = next;
                    brushScroll = Vector2.zero;
                    SetBrush(next == Palette.Tiles ? Brush.Paper : next == Palette.Points ? Brush.Spawn : Brush.Moving);
                }
                using (var scroll = new EditorGUILayout.ScrollViewScope(brushScroll, GUILayout.ExpandHeight(true)))
                {
                    brushScroll = scroll.scrollPosition;
                    switch (palette)
                    {
                        case Palette.Tiles:
                            BrushButton("普通纸地", Brush.Paper);
                            BrushButton("裁出空洞", Brush.Hole);
                            foreach (var item in pieces)
                                if (item.Mount != ArenaBoardPieceMount.Obstacle) BrushButton(item.DisplayName, Brush.Piece, item);
                            break;
                        case Palette.Points:
                            BrushButton("出生点", Brush.Spawn);
                            BrushButton("矿点", Brush.Mine);
                            break;
                        case Palette.Obstacles:
                            foreach (var item in pieces)
                                if (item.Mount == ArenaBoardPieceMount.Obstacle) BrushButton(item.DisplayName, Brush.Piece, item);
                            BrushButton("移动纸柱", Brush.Moving);
                            BrushButton("纸尖刺陷阱", Brush.Spike);
                            BrushButton("静止危险障碍", Brush.StaticHazard);
                            break;
                    }
                }

                float label = EditorGUIUtility.labelWidth;
                EditorGUIUtility.labelWidth = 67f;
                try
                {
                    EditorGUI.BeginChangeCheck();
                    if (brush == Brush.Piece) direction = EditorGUILayout.Popup("朝向 (R)", direction, Directions);
                    if (UsesHeight()) elevation = EditorGUILayout.DelayedIntField("高度等级", elevation);
                    if (brush == Brush.Spawn || brush == Brush.Mine)
                        pointSlot = EditorGUILayout.Popup("点位", pointSlot, brush == Brush.Spawn ? SpawnLabels : MineLabels);
                    if (EditorGUI.EndChangeCheck()) { hover = null; actionError = null; }
                }
                finally { EditorGUIUtility.labelWidth = label; }
                if (brush == Brush.Piece && brushPiece != null)
                {
                    var area = Placement(Vector2Int.zero).Footprint;
                    GUILayout.Label($"{area.width} × {area.height} 格", EditorStyles.miniLabel);
                }
            }
        }

        private bool UsesHeight() => brush == Brush.Paper || (brush == Brush.Piece && brushPiece != null &&
            (brushPiece.Mount == ArenaBoardPieceMount.Floor || brushPiece.Mount == ArenaBoardPieceMount.Ramp || brushPiece.Mount == ArenaBoardPieceMount.Bridge));

        private void BrushButton(string name, Brush value, ArenaBoardPieceDefinition piece = null)
        {
            var rect = GUILayoutUtility.GetRect(126f, 30f, GUILayout.ExpandWidth(true));
            bool active = tool == Tool.Paint && brush == value && brushPiece == piece;
            var background = GUI.backgroundColor;
            if (active) GUI.backgroundColor = new Color(.55f, .79f, 1f);
            if (GUI.Button(rect, GUIContent.none)) SetBrush(value, piece);
            GUI.backgroundColor = background;

            Texture thumbnail = piece != null ? AssetPreview.GetAssetPreview(piece.Prefab) : null;
            if (piece != null && thumbnail == null && AssetPreview.IsLoadingAssetPreview(piece.Prefab.GetInstanceID()) &&
                EditorApplication.timeSinceStartup >= nextPreviewRepaint)
            {
                nextPreviewRepaint = EditorApplication.timeSinceStartup + .1d;
                Repaint();
            }
            float offset = thumbnail != null ? 35f : 10f;
            if (thumbnail != null) GUI.DrawTexture(new Rect(rect.x + 4f, rect.y + 2f, 26f, 26f), thumbnail, ScaleMode.ScaleToFit);
            GUI.Label(new Rect(rect.x + offset, rect.y, rect.width - offset, rect.height), name, active ? EditorStyles.boldLabel : EditorStyles.label);
        }

        private void RebuildGrid()
        {
            marks.Clear();
            occupied.Clear();
            if (map.Objects != null)
                foreach (var item in map.Objects) marks[ArenaMapPaintTools.ObjectCell(map, item)] = ObstacleMark(item);
            foreach (var piece in map.BoardPieces)
                if (piece.piece != null && piece.Fits(map.Width, map.Height))
                    foreach (var point in piece.Footprint.allPositionsWithin) occupied[point] = piece;
            AddPointLabels(map.Mines, "M");
            AddPointLabels(map.Spawns, "P");
            bool valid = ArenaMapValidator.TryValidate(map, out validationError);
            networkCompatible = valid && ArenaMapFingerprint.IsFixedProtocolCompatible(map);
            dirty = false;
        }

        private void AddPointLabels(Vector2Int[] points, string prefix)
        {
            if (points == null) return;
            for (int i = 0; i < points.Length; i++) marks[points[i]] = prefix + (i + 1);
        }

        private static string ObstacleMark(ArenaMapObject item)
        {
            if (item.group == ArenaMapObjectGroup.Moving) return "D";
            if (item.group == ArenaMapObjectGroup.Spike) return "T";
            return item.prefab != null && item.prefab.GetComponent<LethalObstacle>() != null ? "H" : "W";
        }

        private static Color TerrainColor(ArenaTerrain terrain)
        {
            switch (terrain)
            {
                case ArenaTerrain.Hole: return new Color(.25f, .23f, .20f);
                case ArenaTerrain.Wall: return new Color(.57f, .53f, .47f);
                case ArenaTerrain.Ramp: return new Color(.88f, .73f, .47f);
                case ArenaTerrain.Slow: return new Color(.70f, .75f, .56f);
                case ArenaTerrain.Step: return new Color(.80f, .67f, .55f);
                default: return new Color(.91f, .85f, .72f);
            }
        }

        private void DrawGrid()
        {
            var frame = GUILayoutUtility.GetRect(100f, 200f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            var evt = Event.current;
            bool inFrame = frame.Contains(evt.mousePosition);
            int control = GUIUtility.GetControlID(FocusType.Passive, frame);
            float width = map.Width * cellSize, length = map.Height * cellSize;
            var inner = new Rect(0, 0, Mathf.Max(width + 36f, frame.width - 16f), Mathf.Max(length + 36f, frame.height - 16f));
            var paper = new Rect((inner.width - width) * .5f, (inner.height - length) * .5f, width, length);
            if (evt.type == EventType.Repaint) EditorGUI.DrawRect(frame, new Color(.22f, .21f, .19f));
            mapScroll = GUI.BeginScrollView(frame, mapScroll, inner);
            var local = evt.mousePosition;
            Vector2Int? hit = inFrame && paper.Contains(local) ? new Vector2Int(
                Mathf.FloorToInt((local.x - paper.x) / cellSize),
                map.Height - 1 - Mathf.FloorToInt((local.y - paper.y) / cellSize)) : (Vector2Int?)null;
            if (evt.type == EventType.Repaint)
            {
                DrawCells(paper, frame);
                if (selection.HasValue && ArenaMapPaintTools.Contains(map, selection.Value))
                    Outline(CellRect(paper, At(selection.Value)), SelectedMark);
                DrawHover(paper, hit);
            }
            if (evt.type == EventType.MouseMove && (hit.HasValue || hover.HasValue)) Repaint();
            if (hit.HasValue && evt.type == EventType.MouseDown && evt.button == 0)
            {
                if (tool != Tool.Select)
                {
                    Undo.IncrementCurrentGroup();
                    stroke = Undo.GetCurrentGroup();
                    GUIUtility.hotControl = control;
                }
                PressCell(hit.Value);
                evt.Use();
            }
            else if (hit.HasValue && evt.type == EventType.MouseDrag && GUIUtility.hotControl == control && CanDrag())
            {
                if (hit != strokeCell) PressCell(hit.Value);
                evt.Use();
            }
            GUI.EndScrollView();
        }

        private void DrawCells(Rect paper, Rect frame)
        {
            cellLabel ??= new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleCenter };
            cellLabel.normal.textColor = new Color(.19f, .16f, .13f);
            int left = Mathf.Clamp(Mathf.FloorToInt((mapScroll.x - paper.x) / cellSize), 0, map.Width);
            int right = Mathf.Clamp(Mathf.CeilToInt((mapScroll.x + frame.width - paper.x) / cellSize), 0, map.Width);
            int top = Mathf.Clamp(Mathf.FloorToInt((mapScroll.y - paper.y) / cellSize), 0, map.Height);
            int bottom = Mathf.Clamp(Mathf.CeilToInt((mapScroll.y + frame.height - paper.y) / cellSize), 0, map.Height);
            for (int row = top; row < bottom; row++)
            for (int x = left; x < right; x++)
            {
                var point = new Vector2Int(x, map.Height - 1 - row);
                var cell = ArenaMapPaintTools.Cell(map, point);
                var rect = new Rect(paper.x + x * cellSize, paper.y + row * cellSize, cellSize - 1f, cellSize - 1f);
                var color = TerrainColor(cell.terrain);
                if (cell.height > 0 && cell.terrain != ArenaTerrain.Hole)
                    color = Color.Lerp(color, new Color(.68f, .50f, .32f), Mathf.Min(.25f, cell.height * .09f));
                EditorGUI.DrawRect(rect, color);
                bool piece = occupied.TryGetValue(point, out var entry);
                if (piece) EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, 2f), BoardMark);
                if (!marks.TryGetValue(point, out string label))
                {
                    if (cell.terrain == ArenaTerrain.Ramp && cell.direction >= 0 && cell.direction < Arrows.Length) label = Arrows[cell.direction];
                    else if (piece) label = point != entry.origin ? "·" : entry.piece.Mount == ArenaBoardPieceMount.Bridge ? "桥" : "纸";
                    else if (cell.terrain != ArenaTerrain.Hole && cell.height != 0) label = cell.height.ToString();
                }
                if (cellSize >= 20f && label != null) GUI.Label(rect, label, cellLabel);
            }
        }

        private void DrawHover(Rect paper, Vector2Int? hit)
        {
            if (hit != hover)
            {
                hover = hit;
                hoverError = null;
                if (hit.HasValue && tool != Tool.Select) Operate(hit.Value, false, out hoverError);
            }
            if (!hit.HasValue) return;
            var area = tool == Tool.Paint ? (brush == Brush.Piece ? Placement(hit.Value).Footprint : Unit(hit.Value)) : At(hit.Value);
            var min = Vector2Int.Max(Vector2Int.zero, area.min);
            var max = Vector2Int.Min(new Vector2Int(map.Width, map.Height), area.max);
            if (max.x <= min.x || max.y <= min.y) return;
            var rect = CellRect(paper, new RectInt(min, max - min));
            var color = tool == Tool.Select ? SelectedMark : hoverError == null ? new Color(.15f, .64f, .39f) : new Color(.88f, .27f, .30f);
            var tint = color;
            tint.a = .22f;
            EditorGUI.DrawRect(rect, tint);
            Outline(rect, color);
        }

        private ArenaBoardPiecePlacement Placement(Vector2Int point) => new ArenaBoardPiecePlacement { piece = brushPiece, origin = point, direction = direction };
        private static RectInt Unit(Vector2Int point) => new RectInt(point, Vector2Int.one);
        private RectInt At(Vector2Int point) => occupied.TryGetValue(point, out var entry) ? entry.Footprint : Unit(point);

        private Rect CellRect(Rect paper, RectInt area) => new Rect(paper.x + area.xMin * cellSize,
            paper.y + (map.Height - area.yMax) * cellSize, area.width * cellSize - 1f, area.height * cellSize - 1f);

        private static void Outline(Rect rect, Color color)
        {
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, 2f), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - 2f, rect.width, 2f), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, 2f, rect.height), color);
            EditorGUI.DrawRect(new Rect(rect.xMax - 2f, rect.y, 2f, rect.height), color);
        }


        private bool CanDrag() => tool == Tool.Erase || (tool == Tool.Paint &&
            (brush == Brush.Paper || brush == Brush.Hole || (brush == Brush.Piece && brushPiece != null &&
             brushPiece.Mount == ArenaBoardPieceMount.Floor && brushPiece.Size == Vector2Int.one)));

        private void PressCell(Vector2Int point)
        {
            selection = point;
            strokeCell = point;
            actionError = null;
            if (tool != Tool.Select && Operate(point, true, out actionError)) Invalidate();
            else Repaint();
        }

        private void EndStroke()
        {
            if (stroke < 0) return;
            Undo.CollapseUndoOperations(stroke);
            Undo.IncrementCurrentGroup();
            if (Event.current != null) GUIUtility.hotControl = 0;
            stroke = -1;
            strokeCell = null;
        }

        private bool Operate(Vector2Int point, bool apply, out string error)
        {
            if (tool == Tool.Erase) return ArenaMapPaintTools.TryErase(map, point, apply, out error);
            switch (brush)
            {
                case Brush.Spawn: return ArenaMapPaintTools.TryMovePoint(map, false, pointSlot, point, apply, out error);
                case Brush.Mine: return ArenaMapPaintTools.TryMovePoint(map, true, pointSlot, point, apply, out error);
                case Brush.Moving: return ArenaMapPaintTools.TryPlaceObstacle(map, ArenaMapObjectGroup.Moving, point, apply, out error);
                case Brush.Spike: return ArenaMapPaintTools.TryPlaceObstacle(map, ArenaMapObjectGroup.Spike, point, apply, out error);
                case Brush.StaticHazard: return ArenaMapPaintTools.TryPlaceObstacle(map, ArenaMapObjectGroup.Static, point, apply, out error);
                case Brush.Piece: return ArenaMapPaintTools.TryPaintTile(map, brushPiece, false, point, direction, elevation, apply, out error);
                default: return ArenaMapPaintTools.TryPaintTile(map, null, brush == Brush.Hole, point, 0,
                    brush == Brush.Hole ? ArenaMapPaintTools.Cell(map, point).height : elevation, apply, out error);
            }
        }

        private void HandleKeys()
        {
            var evt = Event.current;
            if (evt.type != EventType.KeyDown || EditorGUIUtility.editingTextField) return;
            if (evt.keyCode == KeyCode.Escape)
            {
                EndStroke();
                SetTool(Tool.Select);
                evt.Use();
            }
            else if (evt.keyCode == KeyCode.R && tool == Tool.Paint && brush == Brush.Piece)
            {
                direction = (direction + 1) & 3;
                hover = null;
                actionError = null;
                evt.Use();
                Repaint();
            }
            else if (evt.keyCode == KeyCode.R && tool == Tool.Select && selection.HasValue &&
                     occupied.TryGetValue(selection.Value, out var entry) && entry.piece.Mount != ArenaBoardPieceMount.Mine)
            {
                RotatePiece(entry, (entry.direction + 1) & 3);
                evt.Use();
            }
        }

        private void DrawSelection()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(181f), GUILayout.ExpandHeight(true)))
            {
                GUILayout.Label("选中项", EditorStyles.boldLabel);
                if (!selection.HasValue || !ArenaMapPaintTools.Contains(map, selection.Value))
                {
                    GUILayout.Label("点击网格查看板块或点位。", EditorStyles.wordWrappedMiniLabel);
                    return;
                }
                using (var scroll = new EditorGUILayout.ScrollViewScope(detailScroll, GUILayout.ExpandHeight(true)))
                {
                    detailScroll = scroll.scrollPosition;
                    float label = EditorGUIUtility.labelWidth;
                    EditorGUIUtility.labelWidth = 62f;
                    try { DrawSelectedCell(selection.Value); }
                    finally { EditorGUIUtility.labelWidth = label; }
                }
            }
        }

        private void DrawSelectedCell(Vector2Int point)
        {
            GUILayout.Label($"({point.x}, {point.y})", EditorStyles.miniLabel);
            int slot = ArenaMapPaintTools.FindPoint(map.Spawns, point);
            if (slot >= 0) { DrawPoint(false, slot); return; }
            slot = ArenaMapPaintTools.FindPoint(map.Mines, point);
            if (slot >= 0) { DrawPoint(true, slot); return; }
            int obstacle = ArenaMapPaintTools.FindObject(map, point);
            if (obstacle >= 0) { DrawObstacle(obstacle, point); return; }
            if (occupied.TryGetValue(point, out var entry))
            {
                GUILayout.Label(entry.piece.DisplayName, EditorStyles.boldLabel);
                GUILayout.Label($"{entry.Footprint.width} × {entry.Footprint.height} 格", EditorStyles.miniLabel);
                int previous = Mathf.Clamp(entry.direction, 0, 3);
                int facing = EditorGUILayout.Popup("朝向", previous, Directions);
                if (facing != previous) RotatePiece(entry, facing);
                DrawEraseButton(point);
                return;
            }
            var cell = ArenaMapPaintTools.Cell(map, point);
            GUILayout.Label(TerrainName(cell.terrain), EditorStyles.boldLabel);
            GUILayout.Label($"高度等级 {cell.height}", EditorStyles.miniLabel);
            if (cell.terrain == ArenaTerrain.Ramp && cell.direction >= 0 && cell.direction < Directions.Length)
                GUILayout.Label("升向 " + Directions[cell.direction], EditorStyles.miniLabel);
        }

        private void DrawPoint(bool mine, int slot)
        {
            GUILayout.Label((mine ? "矿点 " : "出生点 ") + (slot + 1), EditorStyles.boldLabel);
            if (mine)
            {
                var data = new SerializedObject(map);
                DrawMineName(data, "mineDisplayNames", "显示名", slot, map.MineDisplayName(slot));
                DrawMineName(data, "mineAnnouncementNames", "播报名", slot, map.MineAnnouncementName(slot));
                if (data.hasModifiedProperties) { ArenaMapPaintTools.Apply(data, "修改矿点名称"); Invalidate(); }
                bool hasTray = ArenaMapPaintTools.FindMineTray(map, map.Mines[slot]) >= 0;
                using (new EditorGUI.DisabledScope(tray == null && !hasTray))
                {
                    bool next = EditorGUILayout.Toggle("金币托盘", hasTray);
                    if (next != hasTray && ArenaMapPaintTools.TrySetMineTray(map, slot, tray, next, out actionError)) Invalidate();
                }
            }
            if (GUILayout.Button("移到网格"))
            {
                palette = Palette.Points;
                pointSlot = slot;
                SetBrush(mine ? Brush.Mine : Brush.Spawn);
            }
        }

        private static void DrawMineName(SerializedObject data, string field, string label, int slot, string current)
        {
            string text = EditorGUILayout.DelayedTextField(label, current);
            if (text == current) return;
            var names = data.FindProperty(field);
            if (names.arraySize < 4) names.arraySize = 4;
            names.GetArrayElementAtIndex(slot).stringValue = text;
        }

        private void DrawObstacle(int index, Vector2Int point)
        {
            var item = map.Objects[index];
            string mark = ObstacleMark(item);
            GUILayout.Label(mark == "D" ? "移动纸柱" : mark == "T" ? "纸尖刺陷阱" : mark == "H" ? "静止危险障碍" : "已有墙体", EditorStyles.boldLabel);
            if (item.group == ArenaMapObjectGroup.Moving && item.prefab != null && item.prefab.TryGetComponent<LinearPatrolObstacle>(out var patrol))
                DrawPatrol(index, item, patrol);
            else if (item.group == ArenaMapObjectGroup.Spike && item.prefab != null && item.prefab.TryGetComponent<TimedSpikeTrap>(out var spike))
            {
                bool visible = item.overrideInitiallyVisible ? item.initiallyVisible : spike.ConfiguredInitiallyVisible;
                bool next = EditorGUILayout.Toggle("初始升起", visible);
                if (next != visible)
                {
                    var data = new SerializedObject(map);
                    var target = data.FindProperty("objects").GetArrayElementAtIndex(index);
                    target.FindPropertyRelative("overrideInitiallyVisible").boolValue = true;
                    target.FindPropertyRelative("initiallyVisible").boolValue = next;
                    ArenaMapPaintTools.Apply(data, "修改尖刺初始状态");
                    Invalidate();
                }
            }
            DrawEraseButton(point);
        }

        private void DrawPatrol(int index, ArenaMapObject item, LinearPatrolObstacle config)
        {
            Vector3 offset = item.overridePatrolEndOffset ? item.patrolEndOffset : config.ConfiguredEndOffset;
            int facing = Mathf.Abs(offset.x) > Mathf.Abs(offset.z) ? (offset.x >= 0 ? 1 : 3) : (offset.z >= 0 ? 0 : 2);
            float distance = new Vector2(offset.x, offset.z).magnitude;
            float speed = item.overridePatrolSpeed ? item.patrolSpeed : config.ConfiguredSpeed;
            float phase = item.overridePatrolPhase ? item.patrolPhase : 0f;
            int newFacing = EditorGUILayout.Popup("巡逻方向", facing, Directions);
            float newDistance = EditorGUILayout.DelayedFloatField("距离", distance);
            float newSpeed = EditorGUILayout.DelayedFloatField("速度", speed);
            float newPhase = EditorGUILayout.Slider("相位", phase, 0f, 1f);
            bool pathChanged = facing != newFacing || !Mathf.Approximately(distance, newDistance);
            bool speedChanged = !Mathf.Approximately(speed, newSpeed);
            bool phaseChanged = !Mathf.Approximately(phase, newPhase);
            if (!pathChanged && !speedChanged && !phaseChanged) return;
            if (!ArenaMapPaintTools.IsFinite(newDistance) || !ArenaMapPaintTools.IsFinite(newSpeed) || newDistance < 0 || newSpeed < 0)
            { actionError = "巡逻距离和速度需要是有限非负数。"; return; }
            var axis = ArenaMapPaintTools.Axis(newFacing);
            var path = new Vector3(axis.x * newDistance, offset.y, axis.y * newDistance);
            if (pathChanged && !ArenaMapPaintTools.FitsPatrolEnd(map, item.position + path))
            { actionError = "巡逻终点超出地图。"; return; }
            var data = new SerializedObject(map);
            var target = data.FindProperty("objects").GetArrayElementAtIndex(index);
            if (pathChanged)
            {
                target.FindPropertyRelative("overridePatrolEndOffset").boolValue = true;
                target.FindPropertyRelative("patrolEndOffset").vector3Value = path;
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
            actionError = null;
            ArenaMapPaintTools.Apply(data, "修改纸柱巡逻");
            Invalidate();
        }

        private void DrawEraseButton(Vector2Int point)
        {
            if (GUILayout.Button("移除") && ArenaMapPaintTools.TryErase(map, point, true, out actionError)) Invalidate();
        }

        private void RotatePiece(ArenaBoardPiecePlacement entry, int facing)
        {
            int level = ArenaMapPaintTools.Cell(map, entry.origin).height;
            if (ArenaMapPaintTools.TryPaintTile(map, entry.piece, false, entry.origin, facing, level, true, out actionError))
            {
                selection = entry.origin;
                Invalidate();
            }
        }

        private static string TerrainName(ArenaTerrain value)
        {
            switch (value)
            {
                case ArenaTerrain.Hole: return "空洞";
                case ArenaTerrain.Slow: return "减速地面";
                case ArenaTerrain.Wall: return "墙";
                case ArenaTerrain.Ramp: return "斜坡";
                case ArenaTerrain.Step: return "台阶";
                default: return "普通纸地";
            }
        }


        private void ResizeMap()
        {
            actionError = null;
            long count = (long)requestedWidth * requestedHeight;
            if (requestedWidth <= 0 || requestedHeight <= 0 || count > int.MaxValue)
            { actionError = "宽高必须为正，且格子总数不能超出整数范围。"; return; }
            if (map.Cells == null || map.Width <= 0 || map.Height <= 0 || (long)map.Width * map.Height != map.Cells.Length)
            { actionError = "原地图的尺寸和格子数量不匹配。"; return; }
            bool Fits(Vector2Int point) => point.x >= 0 && point.y >= 0 && point.x < requestedWidth && point.y < requestedHeight;
            foreach (var entry in map.BoardPieces)
                if (!entry.Fits(requestedWidth, requestedHeight))
                { actionError = "调整尺寸会裁掉已有板块。"; return; }
            if ((map.Spawns != null && Array.Exists(map.Spawns, point => !Fits(point))) ||
                (map.Mines != null && Array.Exists(map.Mines, point => !Fits(point))) ||
                (map.Objects != null && Array.Exists(map.Objects, item => !Fits(ArenaMapPaintTools.ObjectCell(map, item)))))
            { actionError = "调整尺寸会裁掉点位或障碍物。"; return; }
            if (count > 1000000 && !EditorUtility.DisplayDialog("大型地图", $"地图包含 {count} 格，可能消耗大量内存。继续吗？", "继续", "取消")) return;
            ArenaMapCell[] cells;
            try { cells = new ArenaMapCell[(int)count]; }
            catch (OutOfMemoryException) { actionError = "无法分配新尺寸的格子。"; return; }
            int copyWidth = Mathf.Min(map.Width, requestedWidth);
            int copyHeight = Mathf.Min(map.Height, requestedHeight);
            for (int x = 0; x < copyWidth; x++) Array.Copy(map.Cells, x * map.Height, cells, x * requestedHeight, copyHeight);
            var offset = new Vector3((map.Width - requestedWidth) * .5f, 0f, (map.Height - requestedHeight) * .5f);
            var data = new SerializedObject(map);
            data.FindProperty("width").intValue = requestedWidth;
            data.FindProperty("height").intValue = requestedHeight;
            var target = data.FindProperty("cells");
            target.arraySize = cells.Length;
            for (int i = 0; i < cells.Length; i++) ArenaMapPaintTools.WriteCell(target.GetArrayElementAtIndex(i), cells[i]);
            var objects = data.FindProperty("objects");
            for (int i = 0; i < objects.arraySize; i++)
                objects.GetArrayElementAtIndex(i).FindPropertyRelative("position").vector3Value += offset;
            ArenaMapPaintTools.Apply(data, "调整地图尺寸");
            Invalidate();
        }

        private static ArenaMapDefinition MakeNewMap(string title)
        {
            var tile = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaMapPaintTools.PaperTilePath);
            if (tile == null) return null;
            var created = CreateInstance<ArenaMapDefinition>();
            var data = new SerializedObject(created);
            data.FindProperty("mapId").stringValue = Guid.NewGuid().ToString("N");
            data.FindProperty("displayName").stringValue = title;
            data.FindProperty("defaultTilePrefab").objectReferenceValue = tile;
            data.FindProperty("wallPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gameplay/Obstacles/StaticObstacle.prefab");
            data.ApplyModifiedPropertiesWithoutUndo();
            return created;
        }

        private void CreateMap()
        {
            string path = EditorUtility.SaveFilePanelInProject("新建纸质地图", "ArenaMap", "asset", "选择地图保存位置", "Assets/Data/Maps");
            if (string.IsNullOrEmpty(path)) return;
            if (AssetDatabase.LoadMainAssetAtPath(path) != null || System.IO.File.Exists(path))
            {
                EditorUtility.DisplayDialog("无法创建地图", "请选择一个未使用的文件名。", "确定");
                return;
            }
            var created = MakeNewMap(System.IO.Path.GetFileNameWithoutExtension(path));
            if (created == null)
            {
                EditorUtility.DisplayDialog("缺少默认纸地", ArenaMapPaintTools.PaperTilePath, "确定");
                return;
            }
            AssetDatabase.CreateAsset(created, path);
            var catalog = AssetDatabase.LoadAssetAtPath<ArenaMapCatalog>("Assets/Data/Maps/ArenaMapCatalog.asset");
            if (catalog != null)
            {
                var data = new SerializedObject(catalog);
                var maps = data.FindProperty("maps");
                int index = maps.arraySize;
                maps.InsertArrayElementAtIndex(index);
                maps.GetArrayElementAtIndex(index).objectReferenceValue = created;
                ArenaMapPaintTools.Apply(data, "加入选图");
                AssetDatabase.SaveAssetIfDirty(catalog);
            }
            else Debug.LogWarning("未找到地图目录，新地图已保存。", created);
            AssetDatabase.SaveAssetIfDirty(created);
            SetMap(created);
            Selection.activeObject = created;
        }
    }
}
