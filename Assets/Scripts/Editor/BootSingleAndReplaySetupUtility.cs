using System;
using System.Collections.Generic;
using System.IO;
using EachOneCoin.Gameplay;
using EachOneCoin.Gameplay.Boot;
using EachOneCoin.Gameplay.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Editor
{
    /// <summary>
    /// 阶段 3 地图蓝图图标目录、SinglePlayerPanel 与 ReplayPanel 纸艺重塑幂等装配工具。
    /// 仅修改资产目录、通用蓝图预制体与面板源预制体，零改动任何 .unity 场景。
    /// </summary>
    public static class BootSingleAndReplaySetupUtility
    {
        public const string MenuPath = "EachOneCoin/Setup/MainMenu/Apply Phase 3 (Map Blueprint + SinglePlayer + Replay)";

        public const string MapBlueprintArtDir = "Assets/Art/UI/MapBlueprint";
        public const string MapBlueprintIconsDir = MapBlueprintArtDir + "/Icons";
        public const string MapsDataDir = "Assets/Data/Maps";
        public const string BoardPiecesDir = MapsDataDir + "/BoardPieces";
        public const string CommonUiDir = "Assets/Prefabs/UI/Common";

        public const string IconCatalogAssetPath = MapsDataDir + "/ArenaMapBlueprintIconCatalog.asset";
        public const string IconSlotPrefabPath = CommonUiDir + "/MapBlueprintIconSlot.prefab";
        public const string BlueprintPreviewPrefabPath = CommonUiDir + "/MapBlueprintPreview.prefab";
        public const string SinglePlayerPanelPath = BootSetupCommon.BootUiDir + "/SinglePlayerPanel.prefab";
        public const string ReplayPanelPath = BootSetupCommon.BootUiDir + "/ReplayPanel.prefab";

        private static readonly Color PaperBackground = new Color(0.937f, 0.925f, 0.886f, 1f); // #EFECE2
        private static readonly Color UnselectedStampBg = new Color(1f, 1f, 1f, 0f);
        private static readonly Color UnselectedStampOutline = new Color(0.122f, 0.133f, 0.157f, 0.14f);
        private static readonly Color WashiTapeVermilion = new Color(0.878f, 0.196f, 0.275f, 0.30f);

        private struct TerrainIconSpec
        {
            public ArenaTerrain Terrain;
            public string FileName;
            public string LegendLabel;
            public bool ShowInLegend;

            public TerrainIconSpec(ArenaTerrain terrain, string fileName, string legendLabel, bool showInLegend)
            {
                Terrain = terrain;
                FileName = fileName;
                LegendLabel = legendLabel;
                ShowInLegend = showInLegend;
            }
        }

        private struct ObjectIconSpec
        {
            public ArenaMapObjectVisualKind Kind;
            public string FileName;
            public string LegendLabel;
            public bool ShowInLegend;

            public ObjectIconSpec(ArenaMapObjectVisualKind kind, string fileName, string legendLabel, bool showInLegend)
            {
                Kind = kind;
                FileName = fileName;
                LegendLabel = legendLabel;
                ShowInLegend = showInLegend;
            }
        }

        private static readonly TerrainIconSpec[] TerrainSpecs =
        {
            new TerrainIconSpec(ArenaTerrain.Ground, "MapIcon_Terrain_Ground.png", "平地", false),
            new TerrainIconSpec(ArenaTerrain.Hole, "MapIcon_Terrain_Hole.png", "深渊", true),
            new TerrainIconSpec(ArenaTerrain.Slow, "MapIcon_Terrain_Slow.png", "减速带", true),
            new TerrainIconSpec(ArenaTerrain.Wall, "MapIcon_Terrain_Wall.png", "墙体", true),
            new TerrainIconSpec(ArenaTerrain.Ramp, "MapIcon_Terrain_Ramp.png", "斜坡", true),
            new TerrainIconSpec(ArenaTerrain.Step, "MapIcon_Terrain_Step.png", "高台台阶", true)
        };

        private static readonly ObjectIconSpec[] ObjectSpecs =
        {
            new ObjectIconSpec(ArenaMapObjectVisualKind.StaticObstacle, "MapIcon_StaticObstacle.png", "固定石障", true),
            new ObjectIconSpec(ArenaMapObjectVisualKind.StaticHazard, "MapIcon_StaticHazard.png", "致命障", true),
            new ObjectIconSpec(ArenaMapObjectVisualKind.MovingObstacle, "MapIcon_MovingObstacle.png", "巡逻障", true),
            new ObjectIconSpec(ArenaMapObjectVisualKind.SpikeTrap, "MapIcon_SpikeTrap.png", "尖刺陷阱", true)
        };

        [MenuItem(MenuPath)]
        public static void ApplyAllPhase3()
        {
            if (BootSetupCommon.RejectIfPlaying("Apply Phase 3 (Map Blueprint + SinglePlayer + Replay)")) return;

            EnsureMapBlueprintAssetsInternal();
            ApplySinglePlayerPanelInternal();
            ApplyReplayPanelInternal();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BootSingleAndReplaySetup] 阶段 3（地图蓝图图标库 + 单人备战台 + 录像档案库）纸艺装配完成。");
        }

        public static void EnsureMapBlueprintAssets()
        {
            if (BootSetupCommon.RejectIfPlaying("Ensure Map Blueprint Assets")) return;

            EnsureMapBlueprintAssetsInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static void ApplySinglePlayerPanel()
        {
            if (BootSetupCommon.RejectIfPlaying("Apply SinglePlayer Panel")) return;

            EnsureMapBlueprintAssetsInternal();
            ApplySinglePlayerPanelInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static void ApplyReplayPanel()
        {
            if (BootSetupCommon.RejectIfPlaying("Apply Replay Panel")) return;

            ApplyReplayPanelInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void EnsureMapBlueprintAssetsInternal()
        {
            BootSetupCommon.EnsureDirectory(MapsDataDir);
            BootSetupCommon.EnsureDirectory(CommonUiDir);
            BootSetupCommon.ResolveBootFonts(out _, out TMP_FontAsset regularFont);

            // 1. 导入 3 枚纸艺配件与 27 枚独立地图图标
            LoadBlueprintSprite(MapBlueprintArtDir + "/BlueprintWashiTape.png", new Vector4(16f, 0f, 16f, 0f));
            LoadBlueprintSprite(MapBlueprintArtDir + "/DifficultyDiamond.png", Vector4.zero);
            LoadBlueprintSprite(MapBlueprintArtDir + "/BlueprintArrowBtn.png", Vector4.zero);

            ImportAllBlueprintIcons();

            // 2. 创建或更新 ArenaMapBlueprintIconCatalog.asset
            ArenaMapBlueprintIconCatalog catalog = UpsertIconCatalog();

            // 3. 创建或更新 MapBlueprintIconSlot.prefab 与 MapBlueprintPreview.prefab
            GameObject slotPrefab = UpsertIconSlotPrefab();
            UpsertBlueprintPreviewPrefab(catalog, slotPrefab, regularFont);
        }

        private static void ImportAllBlueprintIcons()
        {
            if (!Directory.Exists(MapBlueprintIconsDir))
            {
                Debug.LogWarning("[BootSingleAndReplaySetup] 未找到蓝图图标目录：" + MapBlueprintIconsDir);
                return;
            }

            string[] files = Directory.GetFiles(MapBlueprintIconsDir, "*.png", SearchOption.TopDirectoryOnly);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < files.Length; i++)
            {
                string assetPath = files[i].Replace('\\', '/');
                LoadBlueprintSprite(assetPath, Vector4.zero);
            }
        }

        private static Sprite LoadBlueprintSprite(string assetPath, Vector4 border)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    dirty = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }
                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    dirty = true;
                }
                if (importer.filterMode != FilterMode.Bilinear)
                {
                    importer.filterMode = FilterMode.Bilinear;
                    dirty = true;
                }
                if (Mathf.Abs(importer.spritePixelsPerUnit - 100f) > 0.01f)
                {
                    importer.spritePixelsPerUnit = 100f;
                    dirty = true;
                }
                if (importer.spriteBorder != border)
                {
                    importer.spriteBorder = border;
                    dirty = true;
                }
                if (dirty)
                {
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static ArenaMapBlueprintIconCatalog UpsertIconCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ArenaMapBlueprintIconCatalog>(IconCatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ArenaMapBlueprintIconCatalog>();
                AssetDatabase.CreateAsset(catalog, IconCatalogAssetPath);
            }

            var so = new SerializedObject(catalog);

            // 地形 (6)
            SerializedProperty terrainArr = so.FindProperty("terrainIcons");
            terrainArr.arraySize = TerrainSpecs.Length;
            for (int i = 0; i < TerrainSpecs.Length; i++)
            {
                TerrainIconSpec spec = TerrainSpecs[i];
                SerializedProperty elem = terrainArr.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("terrain").intValue = (int)spec.Terrain;
                elem.FindPropertyRelative("icon").objectReferenceValue = LoadBlueprintSprite(MapBlueprintIconsDir + "/" + spec.FileName, Vector4.zero);
                elem.FindPropertyRelative("legendLabel").stringValue = spec.LegendLabel;
                elem.FindPropertyRelative("showInLegend").boolValue = spec.ShowInLegend;
            }

            // 对象 (4)
            SerializedProperty objectArr = so.FindProperty("objectIcons");
            objectArr.arraySize = ObjectSpecs.Length;
            for (int i = 0; i < ObjectSpecs.Length; i++)
            {
                ObjectIconSpec spec = ObjectSpecs[i];
                SerializedProperty elem = objectArr.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("kind").intValue = (int)spec.Kind;
                elem.FindPropertyRelative("icon").objectReferenceValue = LoadBlueprintSprite(MapBlueprintIconsDir + "/" + spec.FileName, Vector4.zero);
                elem.FindPropertyRelative("legendLabel").stringValue = spec.LegendLabel;
                elem.FindPropertyRelative("showInLegend").boolValue = spec.ShowInLegend;
            }

            // 拼板 (14) — 自动扫描 BoardPieces/*.asset 并绑定同名 MapIcon_<AssetName>.png
            var pieceEntries = new List<KeyValuePair<ArenaBoardPieceDefinition, Sprite>>();
            if (Directory.Exists(BoardPiecesDir))
            {
                string[] pieceFiles = Directory.GetFiles(BoardPiecesDir, "*.asset", SearchOption.TopDirectoryOnly);
                Array.Sort(pieceFiles, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < pieceFiles.Length; i++)
                {
                    string assetPath = pieceFiles[i].Replace('\\', '/');
                    var piece = AssetDatabase.LoadAssetAtPath<ArenaBoardPieceDefinition>(assetPath);
                    if (piece == null) continue;
                    string keyName = Path.GetFileNameWithoutExtension(assetPath);
                    Sprite icon = LoadBlueprintSprite(MapBlueprintIconsDir + "/MapIcon_" + keyName + ".png", Vector4.zero);
                    pieceEntries.Add(new KeyValuePair<ArenaBoardPieceDefinition, Sprite>(piece, icon));
                }
            }

            SerializedProperty pieceArr = so.FindProperty("boardPieceIcons");
            pieceArr.arraySize = pieceEntries.Count;
            for (int i = 0; i < pieceEntries.Count; i++)
            {
                ArenaBoardPieceDefinition piece = pieceEntries[i].Key;
                Sprite icon = pieceEntries[i].Value;
                SerializedProperty elem = pieceArr.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("piece").objectReferenceValue = piece;
                elem.FindPropertyRelative("icon").objectReferenceValue = icon;
                elem.FindPropertyRelative("legendLabel").stringValue = piece.DisplayName;
                elem.FindPropertyRelative("showInLegend").boolValue = true;
            }

            // 规则点位与兜底
            so.FindProperty("spawnIcon").objectReferenceValue = LoadBlueprintSprite(MapBlueprintIconsDir + "/MapIcon_SpawnPoint.png", Vector4.zero);
            so.FindProperty("spawnLegendLabel").stringValue = "出生点";
            so.FindProperty("mineIcon").objectReferenceValue = LoadBlueprintSprite(MapBlueprintIconsDir + "/MapIcon_GoldMine.png", Vector4.zero);
            so.FindProperty("mineLegendLabel").stringValue = "金币矿点";
            so.FindProperty("unknownPlacementIcon").objectReferenceValue = LoadBlueprintSprite(MapBlueprintIconsDir + "/MapIcon_UnknownPlacement.png", Vector4.zero);
            so.FindProperty("unknownLegendLabel").stringValue = "未知设施";

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static GameObject UpsertIconSlotPrefab()
        {
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(IconSlotPrefabPath) != null;
            GameObject root = exists
                ? PrefabUtility.LoadPrefabContents(IconSlotPrefabPath)
                : new GameObject("MapBlueprintIconSlot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));

            try
            {
                root.name = "MapBlueprintIconSlot";
                AssignUiLayer(root);

                RectTransform rt = EnsureComponent<RectTransform>(root);
                UiPaperKitCommon.CenterRect(rt, Vector2.zero, new Vector2(24f, 24f));

                EnsureComponent<CanvasRenderer>(root);
                Image img = EnsureComponent<Image>(root);
                img.sprite = null;
                img.color = Color.white;
                img.preserveAspect = false;
                img.raycastTarget = false;

                EditorUtility.SetDirty(root);
                BootSetupCommon.SavePrefabAssetOrThrow(root, IconSlotPrefabPath);
            }
            finally
            {
                if (exists) PrefabUtility.UnloadPrefabContents(root);
                else UnityEngine.Object.DestroyImmediate(root);
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(IconSlotPrefabPath);
        }

        private static GameObject UpsertBlueprintPreviewPrefab(
            ArenaMapBlueprintIconCatalog catalog,
            GameObject iconSlotPrefab,
            TMP_FontAsset regularFont)
        {
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(BlueprintPreviewPrefabPath) != null;
            GameObject root = exists
                ? PrefabUtility.LoadPrefabContents(BlueprintPreviewPrefabPath)
                : new GameObject("MapBlueprintPreview", typeof(RectTransform), typeof(ArenaMapBlueprintView));

            try
            {
                root.name = "MapBlueprintPreview";
                AssignUiLayer(root);

                RectTransform rootRt = EnsureComponent<RectTransform>(root);
                UiPaperKitCommon.CenterRect(rootRt, Vector2.zero, new Vector2(600f, 476f));

                ArenaMapBlueprintView view = EnsureComponent<ArenaMapBlueprintView>(root);

                BootSetupCommon.DestroyChildIfFound(root.transform, "BoardPlate");
                BootSetupCommon.DestroyChildIfFound(root.transform, "LegendContainer");

                // 1. 棋盘底板容器（尺寸由 ArenaMapBlueprintView.Render 按地图宽高自适应覆盖）
                var plateGo = new GameObject("BoardPlate", typeof(RectTransform));
                plateGo.transform.SetParent(root.transform, false);
                AssignUiLayer(plateGo);
                RectTransform plateRt = plateGo.GetComponent<RectTransform>();
                UiPaperKitCommon.CenterRect(plateRt, new Vector2(0f, 38f), new Vector2(540f, 376f));

                var overlayGo = new GameObject("BlueprintOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(ArenaMapBlueprintOverlayGraphic));
                overlayGo.transform.SetParent(plateRt, false);
                AssignUiLayer(overlayGo);
                RectTransform overlayRt = overlayGo.GetComponent<RectTransform>();
                BootSetupCommon.StretchFull(overlayRt);
                var overlayGraphic = overlayGo.GetComponent<ArenaMapBlueprintOverlayGraphic>();
                overlayGraphic.raycastTarget = false;

                var iconLayerGo = new GameObject("IconLayer", typeof(RectTransform));
                iconLayerGo.transform.SetParent(plateRt, false);
                AssignUiLayer(iconLayerGo);
                RectTransform iconLayerRt = iconLayerGo.GetComponent<RectTransform>();
                BootSetupCommon.StretchFull(iconLayerRt);

                // 对象池图标模板（默认 inactive）
                GameObject slotTemplateGo;
                if (iconSlotPrefab != null)
                {
                    slotTemplateGo = (GameObject)PrefabUtility.InstantiatePrefab(iconSlotPrefab, iconLayerRt);
                }
                else
                {
                    slotTemplateGo = new GameObject("IconSlotTemplate", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    slotTemplateGo.transform.SetParent(iconLayerRt, false);
                }
                slotTemplateGo.name = "IconSlotTemplate";
                AssignUiLayer(slotTemplateGo);
                Image slotTemplateImg = EnsureComponent<Image>(slotTemplateGo);
                slotTemplateImg.raycastTarget = false;
                slotTemplateImg.preserveAspect = false;
                slotTemplateGo.SetActive(false);

                // 2. 底部动态微图例流式容器
                var legendGo = new GameObject("LegendContainer", typeof(RectTransform), typeof(GridLayoutGroup));
                legendGo.transform.SetParent(root.transform, false);
                AssignUiLayer(legendGo);
                RectTransform legendRt = legendGo.GetComponent<RectTransform>();
                legendRt.anchorMin = new Vector2(0f, 0f);
                legendRt.anchorMax = new Vector2(1f, 0f);
                legendRt.pivot = new Vector2(0.5f, 0f);
                legendRt.anchoredPosition = Vector2.zero;
                legendRt.sizeDelta = new Vector2(0f, 52f);

                var grid = legendGo.GetComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(90f, 20f);
                grid.spacing = new Vector2(8f, 4f);
                grid.padding = new RectOffset(2, 2, 2, 2);
                grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
                grid.startAxis = GridLayoutGroup.Axis.Horizontal;
                grid.childAlignment = TextAnchor.MiddleCenter;
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 3;

                // 对象池图例模板（根节点不可挂 Image，否则 GetComponentInChildren<Image> 会误取根节点；默认 inactive）
                var legendTplGo = new GameObject("LegendItemTemplate", typeof(RectTransform));
                legendTplGo.transform.SetParent(legendRt, false);
                AssignUiLayer(legendTplGo);
                RectTransform legendTplRt = legendTplGo.GetComponent<RectTransform>();
                UiPaperKitCommon.CenterRect(legendTplRt, Vector2.zero, new Vector2(90f, 20f));

                Image legendIcon = BootSetupCommon.CreateImageChild(legendTplRt, "Icon", Color.white, null);
                AssignUiLayer(legendIcon.gameObject);
                legendIcon.preserveAspect = true;
                legendIcon.raycastTarget = false;
                legendIcon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                legendIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                legendIcon.rectTransform.pivot = new Vector2(0f, 0.5f);
                legendIcon.rectTransform.anchoredPosition = new Vector2(2f, 0f);
                legendIcon.rectTransform.sizeDelta = new Vector2(14f, 14f);

                TMP_Text legendLbl = BootSetupCommon.CreateTmpChild(
                    legendTplRt,
                    "Label",
                    "设施",
                    regularFont,
                    11.5f,
                    UiPaperKitCommon.InkMuted,
                    TextAlignmentOptions.MidlineLeft);
                AssignUiLayer(legendLbl.gameObject);
                legendLbl.enableWordWrapping = false;
                legendLbl.overflowMode = TextOverflowModes.Ellipsis;
                legendLbl.enableAutoSizing = true;
                legendLbl.fontSizeMin = 8.5f;
                legendLbl.fontSizeMax = 11.5f;
                legendLbl.rectTransform.anchorMin = Vector2.zero;
                legendLbl.rectTransform.anchorMax = Vector2.one;
                legendLbl.rectTransform.offsetMin = new Vector2(19f, 0f);
                legendLbl.rectTransform.offsetMax = new Vector2(-1f, 0f);
                legendTplGo.SetActive(false);

                // 3. 绑定 ArenaMapBlueprintView 序列化引用
                var so = new SerializedObject(view);
                BootSetupCommon.AssignObject(so, "iconCatalog", catalog);
                BootSetupCommon.AssignObject(so, "boardPlateRect", plateRt);
                BootSetupCommon.AssignObject(so, "overlayGraphic", overlayGraphic);
                BootSetupCommon.AssignObject(so, "iconLayer", iconLayerRt);
                BootSetupCommon.AssignObject(so, "iconSlotTemplate", slotTemplateImg);
                BootSetupCommon.AssignObject(so, "legendContainer", legendRt);
                BootSetupCommon.AssignObject(so, "legendItemTemplate", legendTplRt);
                SerializedProperty maxAreaProp = so.FindProperty("maxBoardArea");
                if (maxAreaProp != null) maxAreaProp.vector2Value = new Vector2(520f, 384f);
                SerializedProperty maxCellProp = so.FindProperty("maxCellSize");
                if (maxCellProp != null) maxCellProp.floatValue = 22f;
                so.ApplyModifiedPropertiesWithoutUndo();

                EditorUtility.SetDirty(root);
                BootSetupCommon.SavePrefabAssetOrThrow(root, BlueprintPreviewPrefabPath);
            }
            finally
            {
                if (exists) PrefabUtility.UnloadPrefabContents(root);
                else UnityEngine.Object.DestroyImmediate(root);
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(BlueprintPreviewPrefabPath);
        }

        private static void ApplySinglePlayerPanelInternal()
        {
            if (!File.Exists(SinglePlayerPanelPath))
            {
                Debug.LogWarning("[BootSingleAndReplaySetup] 未找到预制体：" + SinglePlayerPanelPath);
                return;
            }

            BootSetupCommon.ResolveBootFonts(out TMP_FontAsset boldFont, out TMP_FontAsset regularFont);
            UiPaperKitCommon.PaperKitSprites kit = UiPaperKitCommon.EnsurePaperKitSprites();
            var theme = AssetDatabase.LoadAssetAtPath<BootMenuThemeConfig>(BootSetupCommon.ThemeConfigPath);
            Sprite paperGrain = theme != null && theme.paperGrainSprite != null
                ? theme.paperGrainSprite
                : BootSetupCommon.LoadBootSprite("PaperBase_1920x1080.png");
            Sprite washiTapeSprite = LoadBlueprintSprite(MapBlueprintArtDir + "/BlueprintWashiTape.png", new Vector4(16f, 0f, 16f, 0f));
            Sprite diamondSprite = LoadBlueprintSprite(MapBlueprintArtDir + "/DifficultyDiamond.png", Vector4.zero);
            Sprite arrowBtnSprite = LoadBlueprintSprite(MapBlueprintArtDir + "/BlueprintArrowBtn.png", Vector4.zero);
            GameObject blueprintPreviewPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlueprintPreviewPrefabPath);

            GameObject root = PrefabUtility.LoadPrefabContents(SinglePlayerPanelPath);
            try
            {
                AssignUiLayer(root);
                RectTransform rootRt = EnsureComponent<RectTransform>(root);
                BootSetupCommon.StretchFull(rootRt);

                // 先救出全部 10 个受 BootScene.unity 与测试契约引用的既有节点，绝不销毁重建
                Transform titleTr = BootSetupCommon.FindDeepChild(root.transform, "Title");
                Transform mapNameTr = BootSetupCommon.FindDeepChild(root.transform, "MapName");
                Transform diffNameTr = BootSetupCommon.FindDeepChild(root.transform, "DifficultyName");
                Transform statusTr = BootSetupCommon.FindDeepChild(root.transform, "StatusText");
                Transform prevMapTr = BootSetupCommon.FindDeepChild(root.transform, "PreviousMapButton");
                Transform nextMapTr = BootSetupCommon.FindDeepChild(root.transform, "NextMapButton");
                Transform prevDiffTr = BootSetupCommon.FindDeepChild(root.transform, "PreviousDifficultyButton");
                Transform nextDiffTr = BootSetupCommon.FindDeepChild(root.transform, "NextDifficultyButton");
                Transform startMatchTr = BootSetupCommon.FindDeepChild(root.transform, "StartMatchButton");
                Transform backBtnTr = BootSetupCommon.FindDeepChild(root.transform, "BackButton");

                Transform[] rescued =
                {
                    titleTr, mapNameTr, diffNameTr, statusTr,
                    prevMapTr, nextMapTr, prevDiffTr, nextDiffTr,
                    startMatchTr, backBtnTr
                };
                for (int i = 0; i < rescued.Length; i++)
                {
                    if (rescued[i] != null) rescued[i].SetParent(root.transform, false);
                }

                // 清理旧容器与可重建装饰（幂等）
                BootSetupCommon.DestroyChildIfFound(root.transform, "Card");
                BootSetupCommon.DestroyChildIfFound(root.transform, "TableDeboss");
                BootSetupCommon.DestroyChildIfFound(root.transform, "StageBox");
                BootSetupCommon.DestroyChildIfFound(root.transform, "PaperReliefOverlay");
                BootSetupCommon.DestroyChildIfFound(root.transform, "BottomRightDecorFold");

                // 全屏冷压纸底（PaperBase 已含暖纸径向渐变，避免叠色发暗） + 桌面盲压几何线 (.table-deboss-svg)
                Image rootBg = EnsureComponent<Image>(root);
                rootBg.sprite = paperGrain;
                rootBg.type = Image.Type.Simple;
                rootBg.color = paperGrain != null ? Color.white : PaperBackground;
                rootBg.raycastTarget = true;

                var debossGo = new GameObject("TableDeboss", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootTableDebossGraphic));
                debossGo.transform.SetParent(root.transform, false);
                AssignUiLayer(debossGo);
                var deboss = debossGo.GetComponent<BootTableDebossGraphic>();
                deboss.Configure(UiPaperKitCommon.DebossLine, 1.2f);
                BootSetupCommon.StretchFull(deboss.rectTransform);
                debossGo.transform.SetAsFirstSibling();

                // 1600x900 SafeArea 舞台框
                var stageGo = new GameObject("StageBox", typeof(RectTransform), typeof(BootProportionalStageFitter));
                stageGo.transform.SetParent(root.transform, false);
                AssignUiLayer(stageGo);
                RectTransform stageRt = stageGo.GetComponent<RectTransform>();
                var stageFitter = stageGo.GetComponent<BootProportionalStageFitter>();
                stageFitter.Configure(BootProportionalStageFitter.FitMode.StageBox, UiPaperKitCommon.DefaultReferenceSize, 0.55f, 2.0f);
                stageFitter.ConfigureSafeArea(true);

                // 无框顶栏（无 HeaderDivider，对齐 HTML "单人竞技" + "SINGLE PLAYER"）
                if (titleTr != null)
                {
                    titleTr.SetParent(stageRt, false);
                    UiPaperKitCommon.CenterRect(titleTr as RectTransform, new Vector2(-526f, 386f), new Vector2(200f, 44f));
                    var titleTmp = titleTr.GetComponent<TMP_Text>();
                    if (titleTmp != null)
                    {
                        titleTmp.text = "单人竞技";
                        titleTmp.characterSpacing = 8f;
                        UiPaperKitCommon.StyleTmpText(titleTmp, boldFont, 28f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft, false);
                    }
                }

                TMP_Text subHeader = BootSetupCommon.CreateTmpChild(
                    stageRt,
                    "HeaderSubtitle",
                    "SINGLE PLAYER",
                    boldFont,
                    11f,
                    UiPaperKitCommon.InkMuted,
                    TextAlignmentOptions.MidlineLeft);
                AssignUiLayer(subHeader.gameObject);
                subHeader.characterSpacing = 18f;
                subHeader.enableWordWrapping = false;
                UiPaperKitCommon.CenterRect(subHeader.rectTransform, new Vector2(-362f, 382f), new Vector2(260f, 24f));

                // 左 54% 微倾 -1.2° 战术蓝图画板（动态 fit-content，左右切图箭与地图名均在倾斜纸外保持正立）
                var sheetGo = new GameObject("BlueprintSheetFrame", typeof(RectTransform), typeof(CanvasGroup));
                sheetGo.transform.SetParent(stageRt, false);
                AssignUiLayer(sheetGo);
                RectTransform sheetRt = sheetGo.GetComponent<RectTransform>();
                var sheetCg = sheetGo.GetComponent<CanvasGroup>();
                UiPaperKitCommon.CenterRect(sheetRt, new Vector2(-286f, 22f), new Vector2(540f, 480f));
                sheetRt.localEulerAngles = new Vector3(0f, 0f, 1.2f); // Unity +1.2° CCW = CSS rotate(-1.2deg)

                Image sheetShadow = BootSetupCommon.CreateImageChild(sheetRt, "SheetShadow", Color.white, kit.CardShadow);
                AssignUiLayer(sheetShadow.gameObject);
                sheetShadow.type = kit.CardShadow != null ? Image.Type.Sliced : Image.Type.Simple;
                sheetShadow.raycastTarget = false;
                sheetShadow.rectTransform.anchorMin = Vector2.zero;
                sheetShadow.rectTransform.anchorMax = Vector2.one;
                sheetShadow.rectTransform.offsetMin = new Vector2(-26f, -34f);
                sheetShadow.rectTransform.offsetMax = new Vector2(26f, 20f);

                Image sheetPaper = BootSetupCommon.CreateImageChild(sheetRt, "SheetPaper", UiPaperKitCommon.SurfacePaper, kit.CardSmFill);
                AssignUiLayer(sheetPaper.gameObject);
                sheetPaper.type = kit.CardSmFill != null ? Image.Type.Sliced : Image.Type.Simple;
                sheetPaper.raycastTarget = false;
                BootSetupCommon.StretchFull(sheetPaper.rectTransform);

                Image sheetOutline = BootSetupCommon.CreateImageChild(sheetRt, "SheetOutline", new Color(0.122f, 0.133f, 0.157f, 0.09f), kit.CardSmOutline);
                AssignUiLayer(sheetOutline.gameObject);
                sheetOutline.type = kit.CardSmOutline != null ? Image.Type.Sliced : Image.Type.Simple;
                sheetOutline.raycastTarget = false;
                BootSetupCommon.StretchFull(sheetOutline.rectTransform);

                // 嵌入 MapBlueprintPreview 实例并绑定 BlueprintSheetFrame 实现动态 fit-content 与切纸动效
                ArenaMapBlueprintView blueprintView = null;
                if (blueprintPreviewPrefab != null)
                {
                    var previewGo = (GameObject)PrefabUtility.InstantiatePrefab(blueprintPreviewPrefab, sheetRt);
                    previewGo.name = "MapBlueprintPreview";
                    AssignUiLayer(previewGo);
                    UiPaperKitCommon.CenterRect(previewGo.GetComponent<RectTransform>(), new Vector2(0f, -4f), new Vector2(488f, 440f));
                    blueprintView = previewGo.GetComponent<ArenaMapBlueprintView>();
                    if (blueprintView != null)
                    {
                        var bpSo = new SerializedObject(blueprintView);
                        BootSetupCommon.AssignObject(bpSo, "sheetFrameRect", sheetRt);
                        BootSetupCommon.AssignObject(bpSo, "sheetCanvasGroup", sheetCg);
                        var tiltProp = bpSo.FindProperty("baseSheetTiltDeg");
                        if (tiltProp != null) tiltProp.floatValue = 1.2f;
                        bpSo.ApplyModifiedPropertiesWithoutUndo();
                    }
                }

                // 两枚贴角半透明朱红和纸胶带 (62x16, -34deg -> Unity +34deg CCW)
                CreateWashiTape(sheetRt, "WashiTapeTopLeft", washiTapeSprite, new Vector2(0f, 1f), new Vector2(14f, -2f), 34f);
                CreateWashiTape(sheetRt, "WashiTapeBottomRight", washiTapeSprite, new Vector2(1f, 0f), new Vector2(-14f, 2f), 34f);

                // 左右正立圆形切图箭头（位于倾斜蓝图纸外侧）
                StyleBlueprintArrowButton(prevMapTr, stageRt, arrowBtnSprite, boldFont, "‹", new Vector2(-616f, 22f));
                StyleBlueprintArrowButton(nextMapTr, stageRt, arrowBtnSprite, boldFont, "›", new Vector2(44f, 22f));

                // 地图名 + 纯规格移至蓝图纸正下方外部保持正立
                if (mapNameTr != null)
                {
                    mapNameTr.SetParent(stageRt, false);
                    UiPaperKitCommon.CenterRect(mapNameTr as RectTransform, new Vector2(-286f, -278f), new Vector2(560f, 34f));
                    var mapTmp = mapNameTr.GetComponent<TMP_Text>();
                    if (mapTmp != null)
                    {
                        mapTmp.text = "默认竞技场";
                        mapTmp.characterSpacing = 8f;
                        UiPaperKitCommon.StyleTmpText(mapTmp, boldFont, 24f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.Center, false);
                    }
                }

                if (statusTr != null)
                {
                    statusTr.SetParent(stageRt, false);
                    UiPaperKitCommon.CenterRect(statusTr as RectTransform, new Vector2(-286f, -310f), new Vector2(420f, 24f));
                    var statusTmp = statusTr.GetComponent<TMP_Text>();
                    if (statusTmp != null)
                    {
                        statusTmp.text = "21 × 21 · 4 金矿";
                        statusTmp.characterSpacing = 6f;
                        UiPaperKitCommon.StyleTmpText(statusTmp, boldFont, 13f, UiPaperKitCommon.InkSecondary, TextAlignmentOptions.Center, false);
                    }
                }

                // 右栏无框编辑配置区：4 行左对齐直接点选印章卡（3 / 4 / 3 / 4：AI、涂色、金币、生命）
                var configGo = new GameObject("ConfigColumn", typeof(RectTransform));
                configGo.transform.SetParent(stageRt, false);
                AssignUiLayer(configGo);
                RectTransform configRt = configGo.GetComponent<RectTransform>();
                UiPaperKitCommon.CenterRect(configRt, new Vector2(396f, 32f), new Vector2(540f, 560f));

                // 隐藏兼容容器：保留旧难度按钮、DifficultyName 以及 4 个后备 TMP_Dropdown（维持测试与序列化契约）
                var legacyBridgeGo = new GameObject("LegacyDifficultyBridge", typeof(RectTransform));
                legacyBridgeGo.transform.SetParent(configRt, false);
                AssignUiLayer(legacyBridgeGo);
                UiPaperKitCommon.CenterRect(legacyBridgeGo.GetComponent<RectTransform>(), Vector2.zero, new Vector2(10f, 10f));

                TMP_Dropdown paintDropdown = UiPaperKitCommon.CreatePaperDropdown(
                    legacyBridgeGo.transform, "PaintDifficultyDropdown", kit, regularFont, boldFont,
                    UiPaperKitCommon.PaintDifficultyOptions, 1, 13f);
                TMP_Dropdown coinDropdown = UiPaperKitCommon.CreatePaperDropdown(
                    legacyBridgeGo.transform, "CoinDifficultyDropdown", kit, regularFont, boldFont,
                    UiPaperKitCommon.CoinDifficultyOptions, 1, 13f);
                TMP_Dropdown healthDropdown = UiPaperKitCommon.CreatePaperDropdown(
                    legacyBridgeGo.transform, "HealthDifficultyDropdown", kit, regularFont, boldFont,
                    UiPaperKitCommon.HealthDifficultyOptions, 1, 13f);
                TMP_Dropdown aiDropdown = UiPaperKitCommon.CreatePaperDropdown(
                    legacyBridgeGo.transform, "AiDifficultyDropdown", kit, regularFont, boldFont,
                    UiPaperKitCommon.AiDifficultyOptions, 0, 13f);

                if (prevDiffTr != null)
                {
                    prevDiffTr.SetParent(legacyBridgeGo.transform, false);
                    NormalizeSubtreeFonts(prevDiffTr, regularFont);
                    UiPaperKitCommon.ApplyPaperFocusHighlight(prevDiffTr);
                }
                if (nextDiffTr != null)
                {
                    nextDiffTr.SetParent(legacyBridgeGo.transform, false);
                    NormalizeSubtreeFonts(nextDiffTr, regularFont);
                    UiPaperKitCommon.ApplyPaperFocusHighlight(nextDiffTr);
                }
                if (diffNameTr != null)
                {
                    diffNameTr.SetParent(legacyBridgeGo.transform, false);
                    NormalizeSubtreeFonts(diffNameTr, regularFont);
                }
                legacyBridgeGo.SetActive(false);

                // Row 1 (3 档): AI 难度（标题右侧同行内联战术提示）
                PaperDifficultyAxisView aiAxisView = CreateDirectDifficultyStampRow(
                    configRt,
                    "AiDifficultyRow",
                    "AI 难度",
                    250f,
                    194f,
                    new[] { "简单", "普通", "困难" },
                    null,
                    0,
                    aiDropdown,
                    kit,
                    diamondSprite,
                    boldFont,
                    regularFont,
                    out Button[] optionButtons,
                    out Image[] optionBgs,
                    out Image[] optionOutlines,
                    out Image[] optionBars,
                    out TMP_Text[] optionLabels);

                TMP_Text tacticTip = BootSetupCommon.CreateTmpChild(
                    configRt,
                    "DifficultyTacticTip",
                    "走位温和从容，适合热身熟悉地形。",
                    regularFont,
                    12.5f,
                    UiPaperKitCommon.InkSecondary,
                    TextAlignmentOptions.MidlineLeft);
                AssignUiLayer(tacticTip.gameObject);
                tacticTip.enableWordWrapping = false;
                tacticTip.overflowMode = TextOverflowModes.Ellipsis;
                UiPaperKitCommon.CenterRect(tacticTip.rectTransform, new Vector2(52f, 250f), new Vector2(436f, 22f));

                // Row 2 (4 档): 涂色与连通
                PaperDifficultyAxisView paintAxisView = CreateDirectDifficultyStampRow(
                    configRt,
                    "PaintDifficultyRow",
                    "涂色与连通",
                    120f,
                    64f,
                    new[] { "轻松", "简单", "正常", "困难" },
                    new[] { "0.2 秒", "0.5 秒", "1 秒", "强制连通" },
                    1,
                    paintDropdown,
                    kit,
                    diamondSprite,
                    boldFont,
                    regularFont,
                    out _, out _, out _, out _, out _);

                // Row 3 (3 档): 金币生成
                PaperDifficultyAxisView coinAxisView = CreateDirectDifficultyStampRow(
                    configRt,
                    "CoinDifficultyRow",
                    "金币生成",
                    -10f,
                    -66f,
                    new[] { "轻松", "简单", "困难" },
                    new[] { "每次 4 枚", "每次 3 枚", "每次 2 枚" },
                    1,
                    coinDropdown,
                    kit,
                    diamondSprite,
                    boldFont,
                    regularFont,
                    out _, out _, out _, out _, out _);

                // Row 4 (4 档): 生命设置
                PaperDifficultyAxisView healthAxisView = CreateDirectDifficultyStampRow(
                    configRt,
                    "HealthDifficultyRow",
                    "生命设置",
                    -140f,
                    -196f,
                    new[] { "轻松", "简单", "正常", "困难" },
                    new[] { "生命值9", "生命值6", "生命值3", "生命值3\n障碍物双倍扣血" },
                    1,
                    healthDropdown,
                    kit,
                    diamondSprite,
                    boldFont,
                    regularFont,
                    out _, out _, out _, out _, out _);

                // 开始对局主按钮：下移至与左侧 MapName 同一高度 (Y = -278)，放大至 340×60 并与右栏左对齐 (X_left = +126)
                if (startMatchTr != null)
                {
                    startMatchTr.SetParent(stageRt, false);
                    AssignUiLayer(startMatchTr.gameObject);
                    UiPaperKitCommon.CenterRect(startMatchTr as RectTransform, new Vector2(296f, -278f), new Vector2(340f, 60f));
                    UiPaperKitCommon.StyleHexButton(startMatchTr, kit, boldFont, regularFont, "开始对局", "START", false, false);
                    TMP_Text[] btnTexts = startMatchTr.GetComponentsInChildren<TMP_Text>(true);
                    for (int i = 0; i < btnTexts.Length; i++)
                    {
                        if (btnTexts[i].name == "EnLabel") btnTexts[i].fontSize = 10.5f;
                        else btnTexts[i].fontSize = 18f;
                    }
                }

                // 底区极淡纯文字提示
                TMP_Text footerHint = BootSetupCommon.CreateTmpChild(
                    stageRt,
                    "FooterHint",
                    "← / → 切换地图   ·   点击盖章选择规则与难度   ·   Esc 返回主菜单",
                    regularFont,
                    12.5f,
                    UiPaperKitCommon.InkMuted,
                    TextAlignmentOptions.MidlineLeft);
                AssignUiLayer(footerHint.gameObject);
                footerHint.enableWordWrapping = false;
                UiPaperKitCommon.CenterRect(footerHint.rectTransform, new Vector2(-330f, -396f), new Vector2(780f, 24f));

                // 左上朱红半调网点返回折角（156x156，原地复用 BackButton）
                BootCornerFoldView returnFold = ReuseButtonAsCornerFold(
                    backBtnTr,
                    root.transform,
                    UiPaperKitCommon.Vermilion,
                    UiPaperKitCommon.InkOnAccent,
                    boldFont,
                    regularFont);

                // 右下钴蓝半调网点装饰折角（146x146，对齐 HTML --corner-tl 红 / --corner-br 蓝）
                CreateBottomRightDecorFold(root.transform, UiPaperKitCommon.Cobalt);

                // 挂接并绑定 MatchDifficultyDropdownView（后备 4 下拉框 + 可见 4 行印章直选视图）
                var diffView = EnsureComponent<MatchDifficultyDropdownView>(root);
                var diffSo = new SerializedObject(diffView);
                BootSetupCommon.AssignObject(diffSo, "paintDropdown", paintDropdown);
                BootSetupCommon.AssignObject(diffSo, "coinDropdown", coinDropdown);
                BootSetupCommon.AssignObject(diffSo, "healthDropdown", healthDropdown);
                BootSetupCommon.AssignObject(diffSo, "aiDropdown", aiDropdown);
                BootSetupCommon.AssignObject(diffSo, "paintView", paintAxisView);
                BootSetupCommon.AssignObject(diffSo, "coinView", coinAxisView);
                BootSetupCommon.AssignObject(diffSo, "healthView", healthAxisView);
                BootSetupCommon.AssignObject(diffSo, "aiView", aiAxisView);
                diffSo.ApplyModifiedPropertiesWithoutUndo();
                diffView.SyncPaperViews(true);
                EditorUtility.SetDirty(diffView);

                // 挂接并全量绑定 SinglePlayerPaperViewRefs
                var refs = EnsureComponent<SinglePlayerPaperViewRefs>(root);
                var refsSo = new SerializedObject(refs);
                BootSetupCommon.AssignObject(refsSo, "stageBox", stageRt);
                BootSetupCommon.AssignObject(refsSo, "stageFitter", stageFitter);
                BootSetupCommon.AssignObject(refsSo, "blueprintView", blueprintView);
                BootSetupCommon.AssignObject(refsSo, "returnCornerFold", returnFold);
                BootSetupCommon.AssignArray(refsSo, "difficultyOptionButtons", optionButtons);
                BootSetupCommon.AssignArray(refsSo, "difficultyOptionBackgrounds", optionBgs);
                BootSetupCommon.AssignArray(refsSo, "difficultyOptionOutlines", optionOutlines);
                BootSetupCommon.AssignArray(refsSo, "difficultyOptionAccentBars", optionBars);
                BootSetupCommon.AssignArray(refsSo, "difficultyOptionLabels", optionLabels);
                BootSetupCommon.AssignObject(refsSo, "difficultyTacticTipText", tacticTip);
                refsSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(refs);

                // 纸纹压于最顶层（raycastTarget = false，模拟 HTML z-index: 80）
                UiPaperKitCommon.PlacePaperReliefOnTop(root.transform, theme != null ? theme.paperReliefMaterial : null);

                if (root.GetComponentsInChildren<Text>(true).Length > 0)
                {
                    throw new InvalidOperationException("SinglePlayerPanel.prefab 不应包含旧版 UnityEngine.UI.Text 组件。");
                }

                root.SetActive(false);
                EditorUtility.SetDirty(root);
                BootSetupCommon.SavePrefabAssetOrThrow(root, SinglePlayerPanelPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static PaperDifficultyAxisView CreateDirectDifficultyStampRow(
            RectTransform parent,
            string rowName,
            string sectionTitle,
            float headerY,
            float cardsY,
            string[] mainLabels,
            string[] subLabels,
            int initialSelectedIndex,
            TMP_Dropdown backingDropdown,
            UiPaperKitCommon.PaperKitSprites kit,
            Sprite diamondSprite,
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            out Button[] buttonsOut,
            out Image[] bgsOut,
            out Image[] outlinesOut,
            out Image[] barsOut,
            out TMP_Text[] labelsOut)
        {
            TMP_Text headerTmp = BootSetupCommon.CreateTmpChild(
                parent,
                rowName + "_Header",
                sectionTitle,
                boldFont,
                13f,
                UiPaperKitCommon.InkMuted,
                TextAlignmentOptions.MidlineLeft);
            AssignUiLayer(headerTmp.gameObject);
            headerTmp.characterSpacing = 10f;
            headerTmp.enableWordWrapping = false;
            UiPaperKitCommon.CenterRect(headerTmp.rectTransform, new Vector2(-215f, headerY), new Vector2(110f, 20f));

            var rowGo = new GameObject(rowName, typeof(RectTransform), typeof(PaperDifficultyAxisView));
            rowGo.transform.SetParent(parent, false);
            AssignUiLayer(rowGo);
            RectTransform rowRt = rowGo.GetComponent<RectTransform>();
            UiPaperKitCommon.CenterRect(rowRt, new Vector2(0f, cardsY), new Vector2(540f, 88f));

            int count = mainLabels.Length;
            buttonsOut = new Button[count];
            bgsOut = new Image[count];
            outlinesOut = new Image[count];
            barsOut = new Image[count];
            labelsOut = new TMP_Text[count];
            var subLabelsOut = new TMP_Text[count];

            const float cardW = 126f;
            const float cardH = 88f;
            const float gapX = 12f;
            const float leftEdge = -270f; // 540px 行左对齐起点
            var posBuffer = new Vector2[4];

            for (int i = 0; i < count; i++)
            {
                bool isSelected = i == initialSelectedIndex;
                Color accentColor = PaperDifficultyAxisView.ResolveTierColor(i, count);
                float centerX = leftEdge + cardW * 0.5f + i * (cardW + gapX);
                string subText = subLabels != null && i < subLabels.Length ? subLabels[i] : null;

                var cardGo = new GameObject("Option_" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(UIFocusHighlight));
                cardGo.transform.SetParent(rowRt, false);
                AssignUiLayer(cardGo);

                RectTransform cardRt = cardGo.GetComponent<RectTransform>();
                UiPaperKitCommon.CenterRect(cardRt, new Vector2(centerX, isSelected ? 2f : 0f), new Vector2(cardW, cardH));
                if (isSelected)
                {
                    cardRt.localEulerAngles = new Vector3(0f, 0f, 1f);
                }

                Image bgImg = cardGo.GetComponent<Image>();
                bgImg.sprite = kit.CardFill;
                bgImg.type = kit.CardFill != null ? Image.Type.Sliced : Image.Type.Simple;
                bgImg.color = isSelected ? UiPaperKitCommon.SurfacePaper : UnselectedStampBg;
                bgImg.raycastTarget = true;

                Button btn = cardGo.GetComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.targetGraphic = bgImg;
                UiPaperKitCommon.ApplyPaperFocusHighlight(cardGo.transform);

                Image outlineImg = BootSetupCommon.CreateImageChild(
                    cardRt,
                    "StampOutline",
                    isSelected ? accentColor : UnselectedStampOutline,
                    kit.CardOutline);
                AssignUiLayer(outlineImg.gameObject);
                outlineImg.type = kit.CardOutline != null ? Image.Type.Sliced : Image.Type.Simple;
                outlineImg.raycastTarget = false;
                BootSetupCommon.StretchFull(outlineImg.rectTransform);

                Image barImg = BootSetupCommon.CreateImageChild(cardRt, "AccentBar", isSelected ? accentColor : Color.clear, null);
                AssignUiLayer(barImg.gameObject);
                barImg.raycastTarget = false;
                barImg.enabled = isSelected;
                barImg.rectTransform.anchorMin = new Vector2(0f, 0f);
                barImg.rectTransform.anchorMax = new Vector2(1f, 0f);
                barImg.rectTransform.pivot = new Vector2(0.5f, 0f);
                barImg.rectTransform.offsetMin = new Vector2(2f, 0f);
                barImg.rectTransform.offsetMax = new Vector2(-2f, 3f);

                // 菱形阵列：1 居中 / 2 横着 / 3 三角 / 4 菱形排布
                bool hasSub = !string.IsNullOrEmpty(subText);
                bool multilineSub = hasSub && subText.IndexOf('\n') >= 0;
                var diamondClusterGo = new GameObject("DiamondCluster", typeof(RectTransform));
                diamondClusterGo.transform.SetParent(cardRt, false);
                AssignUiLayer(diamondClusterGo);
                RectTransform clusterRt = diamondClusterGo.GetComponent<RectTransform>();
                float clusterY = multilineSub ? 22f : (hasSub ? 18f : 16f);
                UiPaperKitCommon.CenterRect(clusterRt, new Vector2(0f, clusterY), new Vector2(40f, 36f));

                int diamondCount = PaperDifficultyAxisView.GetDiamondFormation(i + 1, false, posBuffer, out float iconSize);
                for (int d = 0; d < diamondCount; d++)
                {
                    CreateDiamondBadge(clusterRt, "Diamond_" + d, diamondSprite, accentColor, posBuffer[d], iconSize);
                }

                TMP_Text mainTmp = BootSetupCommon.CreateTmpChild(
                    cardRt,
                    "Label",
                    mainLabels[i],
                    boldFont,
                    multilineSub ? 13f : (hasSub ? 13.5f : 15f),
                    isSelected ? UiPaperKitCommon.InkPrimary : UiPaperKitCommon.InkSecondary,
                    TextAlignmentOptions.Center);
                AssignUiLayer(mainTmp.gameObject);
                mainTmp.characterSpacing = hasSub ? 6f : 10f;
                mainTmp.enableWordWrapping = false;
                UiPaperKitCommon.CenterRect(
                    mainTmp.rectTransform,
                    new Vector2(0f, multilineSub ? -6f : (hasSub ? -13f : -20f)),
                    new Vector2(cardW - 10f, multilineSub ? 18f : 22f));

                TMP_Text subTmp = null;
                if (hasSub)
                {
                    subTmp = BootSetupCommon.CreateTmpChild(
                        cardRt,
                        "SubLabel",
                        subText,
                        regularFont != null ? regularFont : boldFont,
                        multilineSub ? 9.5f : 10.5f,
                        UiPaperKitCommon.InkMuted,
                        TextAlignmentOptions.Center);
                    AssignUiLayer(subTmp.gameObject);
                    subTmp.enableWordWrapping = multilineSub;
                    subTmp.overflowMode = TextOverflowModes.Ellipsis;
                    if (multilineSub)
                    {
                        subTmp.lineSpacing = -6f;
                        subTmp.enableAutoSizing = true;
                        subTmp.fontSizeMin = 8f;
                        subTmp.fontSizeMax = 9.5f;
                    }
                    UiPaperKitCommon.CenterRect(
                        subTmp.rectTransform,
                        new Vector2(0f, multilineSub ? -27f : -30f),
                        new Vector2(cardW - 10f, multilineSub ? 26f : 16f));
                }

                buttonsOut[i] = btn;
                bgsOut[i] = bgImg;
                outlinesOut[i] = outlineImg;
                barsOut[i] = barImg;
                labelsOut[i] = mainTmp;
                subLabelsOut[i] = subTmp;
            }

            var axisView = rowGo.GetComponent<PaperDifficultyAxisView>();
            var so = new SerializedObject(axisView);
            so.FindProperty("mode").enumValueIndex = (int)PaperDifficultyAxisView.DisplayMode.DirectOptions;
            BootSetupCommon.AssignObject(so, "backingDropdown", backingDropdown);
            so.FindProperty("compactLayout").boolValue = false;
            BootSetupCommon.AssignArray(so, "optionButtons", buttonsOut);
            BootSetupCommon.AssignArray(so, "optionBackgrounds", bgsOut);
            BootSetupCommon.AssignArray(so, "optionOutlines", outlinesOut);
            BootSetupCommon.AssignArray(so, "optionAccentBars", barsOut);
            BootSetupCommon.AssignArray(so, "optionLabels", labelsOut);
            BootSetupCommon.AssignArray(so, "optionSubLabels", subLabelsOut);
            so.ApplyModifiedPropertiesWithoutUndo();
            axisView.SyncFromBacking(true);
            EditorUtility.SetDirty(axisView);
            return axisView;
        }

        private static void ApplyReplayPanelInternal()
        {
            if (!File.Exists(ReplayPanelPath))
            {
                Debug.LogWarning("[BootSingleAndReplaySetup] 未找到预制体：" + ReplayPanelPath);
                return;
            }

            BootSetupCommon.ResolveBootFonts(out TMP_FontAsset boldFont, out TMP_FontAsset regularFont);
            UiPaperKitCommon.PaperKitSprites kit = UiPaperKitCommon.EnsurePaperKitSprites();
            var theme = AssetDatabase.LoadAssetAtPath<BootMenuThemeConfig>(BootSetupCommon.ThemeConfigPath);
            Sprite paperGrain = theme != null && theme.paperGrainSprite != null
                ? theme.paperGrainSprite
                : BootSetupCommon.LoadBootSprite("PaperBase_1920x1080.png");

            GameObject root = PrefabUtility.LoadPrefabContents(ReplayPanelPath);
            try
            {
                AssignUiLayer(root);
                RectTransform rootRt = EnsureComponent<RectTransform>(root);
                BootSetupCommon.StretchFull(rootRt);

                // 清理旧 StageBox、桌面盲压、右下折角与质感层，严格保持既有直属子节点位置不变
                BootSetupCommon.DestroyChildIfFound(root.transform, "TableDeboss");
                BootSetupCommon.DestroyChildIfFound(root.transform, "StageBox");
                BootSetupCommon.DestroyChildIfFound(root.transform, "BottomRightDecorFold");
                BootSetupCommon.DestroyChildIfFound(root.transform, "PaperReliefOverlay");

                // 全屏冷压纸底（PaperBase 已含暖纸径向渐变，避免叠色发暗） + 桌面盲压几何线 (.table-deboss-svg)
                Image rootBg = EnsureComponent<Image>(root);
                rootBg.sprite = paperGrain;
                rootBg.type = Image.Type.Simple;
                rootBg.color = paperGrain != null ? Color.white : PaperBackground;
                rootBg.raycastTarget = true;

                var debossGo = new GameObject("TableDeboss", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootTableDebossGraphic));
                debossGo.transform.SetParent(root.transform, false);
                AssignUiLayer(debossGo);
                var deboss = debossGo.GetComponent<BootTableDebossGraphic>();
                deboss.Configure(UiPaperKitCommon.DebossLine, 1.2f);
                BootSetupCommon.StretchFull(deboss.rectTransform);
                debossGo.transform.SetAsFirstSibling();

                // StageBox (1600x900, applySafeArea=true)，置于底层供直属节点 BootAnchorFollower 追踪
                var stageGo = new GameObject("StageBox", typeof(RectTransform), typeof(BootProportionalStageFitter));
                stageGo.transform.SetParent(root.transform, false);
                stageGo.transform.SetSiblingIndex(1);
                AssignUiLayer(stageGo);
                RectTransform stageRt = stageGo.GetComponent<RectTransform>();
                var stageFitter = stageGo.GetComponent<BootProportionalStageFitter>();
                stageFitter.Configure(BootProportionalStageFitter.FitMode.StageBox, UiPaperKitCommon.DefaultReferenceSize, 0.55f, 2.0f);
                stageFitter.ConfigureSafeArea(true);

                // 无框顶栏："录像档案" + "REPLAY ARCHIVE"（无 HeaderDivider / FooterDivider）
                RectTransform slotTitle = CreateSlot(stageRt, "Slot_Title", new Vector2(-526f, 386f), new Vector2(200f, 44f));
                TMP_Text subHeader = BootSetupCommon.CreateTmpChild(
                    stageRt,
                    "HeaderSubtitle",
                    "REPLAY ARCHIVE",
                    boldFont,
                    11f,
                    UiPaperKitCommon.InkMuted,
                    TextAlignmentOptions.MidlineLeft);
                AssignUiLayer(subHeader.gameObject);
                subHeader.characterSpacing = 18f;
                subHeader.enableWordWrapping = false;
                UiPaperKitCommon.CenterRect(subHeader.rectTransform, new Vector2(-362f, 382f), new Vector2(260f, 24f));

                // 居中 1040px .replay-meta-bar（左统计摘要 + 右内联琥珀印章提示 + 1px 底线）
                TMP_Text metaSummaryTmp = BootSetupCommon.CreateTmpChild(
                    stageRt,
                    "MetaSummaryText",
                    "共 0 / 50 场 · 已收藏 0 / 10",
                    boldFont,
                    13f,
                    UiPaperKitCommon.InkSecondary,
                    TextAlignmentOptions.MidlineLeft);
                AssignUiLayer(metaSummaryTmp.gameObject);
                metaSummaryTmp.characterSpacing = 6f;
                UiPaperKitCommon.CenterRect(metaSummaryTmp.rectTransform, new Vector2(-240f, 286f), new Vector2(560f, 26f));

                RectTransform slotMessage = CreateSlot(stageRt, "Slot_Message", new Vector2(280f, 286f), new Vector2(480f, 26f));
                UiPaperKitCommon.CreateDivider(stageRt, "MetaDivider", kit, new Vector2(0f, 266f), 1040f);

                TMP_Text emptyStateTmp = BootSetupCommon.CreateTmpChild(
                    stageRt,
                    "EmptyStateText",
                    "暂无录像档案",
                    boldFont,
                    15f,
                    UiPaperKitCommon.InkMuted,
                    TextAlignmentOptions.Center);
                AssignUiLayer(emptyStateTmp.gameObject);
                emptyStateTmp.characterSpacing = 8f;
                UiPaperKitCommon.CenterRect(emptyStateTmp.rectTransform, new Vector2(0f, 40f), new Vector2(420f, 32f));
                emptyStateTmp.gameObject.SetActive(false);

                var slotRows = new RectTransform[6];
                for (int i = 0; i < 6; i++)
                {
                    slotRows[i] = CreateSlot(stageRt, "Slot_Row" + i, new Vector2(0f, 224f - i * 62f), new Vector2(1040f, 54f));
                }

                // 底栏左提示 + 右侧无框翻页条 (← 上一页  1 / 1  下一页 →)
                TMP_Text footerHint = BootSetupCommon.CreateTmpChild(
                    stageRt,
                    "FooterHint",
                    "点击票条放映录像   ·   Esc 返回主菜单",
                    regularFont,
                    12.5f,
                    UiPaperKitCommon.InkMuted,
                    TextAlignmentOptions.MidlineLeft);
                AssignUiLayer(footerHint.gameObject);
                footerHint.enableWordWrapping = false;
                UiPaperKitCommon.CenterRect(footerHint.rectTransform, new Vector2(-300f, -356f), new Vector2(440f, 24f));

                RectTransform slotPrevious = CreateSlot(stageRt, "Slot_Previous", new Vector2(310f, -356f), new Vector2(100f, 32f));
                TMP_Text pageIndicatorTmp = BootSetupCommon.CreateTmpChild(
                    stageRt,
                    "PageIndicatorText",
                    "1 / 1",
                    boldFont,
                    13f,
                    UiPaperKitCommon.InkSecondary,
                    TextAlignmentOptions.Center);
                AssignUiLayer(pageIndicatorTmp.gameObject);
                UiPaperKitCommon.CenterRect(pageIndicatorTmp.rectTransform, new Vector2(394f, -356f), new Vector2(64f, 28f));
                RectTransform slotNext = CreateSlot(stageRt, "Slot_Next", new Vector2(474f, -356f), new Vector2(100f, 32f));

                // 严格保留 ReplayPanel 直接子节点路径与 fileID：Title / Message / ReplayRow0..5 / Previous / Next / Back / DeleteConfirmation
                Transform titleTr = root.transform.Find("Title");
                if (titleTr != null)
                {
                    var titleTmp = titleTr.GetComponent<TMP_Text>();
                    if (titleTmp != null)
                    {
                        titleTmp.text = "录像档案";
                        titleTmp.characterSpacing = 8f;
                        UiPaperKitCommon.StyleTmpText(titleTmp, boldFont, 28f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft, false);
                    }
                    AttachAnchorFollower(titleTr, slotTitle);
                }

                Transform messageTr = root.transform.Find("Message");
                TMP_Text messageTmp = null;
                if (messageTr != null)
                {
                    messageTmp = messageTr.GetComponent<TMP_Text>();
                    UiPaperKitCommon.StyleTmpText(messageTmp, boldFont, 12.5f, UiPaperKitCommon.AmberDeep, TextAlignmentOptions.MidlineRight, false);
                    AttachAnchorFollower(messageTr, slotMessage);
                }

                var rowLabels = new TMP_Text[6];
                var rowModeLabels = new TMP_Text[6];
                var rowScoreLabels = new TMP_Text[6];
                var rowDateLabels = new TMP_Text[6];
                var rowPlayBtns = new Button[6];
                var rowFavBtns = new Button[6];
                var rowFavLabels = new TMP_Text[6];
                var rowDelBtns = new Button[6];
                var rowAccentBars = new Image[6];

                for (int i = 0; i < 6; i++)
                {
                    Transform rowTr = root.transform.Find("ReplayRow" + i);
                    if (rowTr == null) continue;

                    StyleReplayTicketRow(
                        rowTr,
                        kit,
                        boldFont,
                        regularFont,
                        out rowLabels[i],
                        out rowModeLabels[i],
                        out rowScoreLabels[i],
                        out rowDateLabels[i],
                        out rowPlayBtns[i],
                        out rowFavBtns[i],
                        out rowFavLabels[i],
                        out rowDelBtns[i],
                        out rowAccentBars[i]);
                    AttachAnchorFollower(rowTr, slotRows[i]);
                }

                Transform prevTr = root.transform.Find("Previous");
                if (prevTr != null)
                {
                    var lbl = prevTr.GetComponentInChildren<TMP_Text>(true);
                    if (lbl != null) lbl.text = "← 上一页";
                    UiPaperKitCommon.StyleGhostButton(prevTr, boldFont, UiPaperKitCommon.InkSecondary, UiPaperKitCommon.AmberDeep, 13.5f, TextAlignmentOptions.MidlineRight);
                    AttachAnchorFollower(prevTr, slotPrevious);
                }

                Transform nextTr = root.transform.Find("Next");
                if (nextTr != null)
                {
                    var lbl = nextTr.GetComponentInChildren<TMP_Text>(true);
                    if (lbl != null) lbl.text = "下一页 →";
                    UiPaperKitCommon.StyleGhostButton(nextTr, boldFont, UiPaperKitCommon.InkSecondary, UiPaperKitCommon.AmberDeep, 13.5f, TextAlignmentOptions.MidlineLeft);
                    AttachAnchorFollower(nextTr, slotNext);
                }

                // Back 原地复用为左上琥珀金 #E59A12 半调网点返回折角 (156x156)
                Transform backTr = root.transform.Find("Back");
                BootCornerFoldView returnFold = ReuseButtonAsCornerFold(
                    backTr,
                    root.transform,
                    UiPaperKitCommon.Amber,
                    UiPaperKitCommon.InkOnAccent,
                    boldFont,
                    regularFont);

                // 补齐右下琥珀金 #E59A12 半调网点装饰折角 (146x146)
                CreateBottomRightDecorFold(root.transform, UiPaperKitCommon.Amber);

                // DeleteConfirmation 保持末子节点且默认 inactive，内部构建 1600x900 ConfirmStageBox + 440x240 ModalCard
                Transform deleteConfirmTr = root.transform.Find("DeleteConfirmation");
                TMP_Text confirmMsgTmp = null;
                Button confirmBtn = null;
                Button cancelBtn = null;
                if (deleteConfirmTr != null)
                {
                    ApplyReplayDeleteConfirmation(
                        deleteConfirmTr,
                        root.transform,
                        kit,
                        boldFont,
                        regularFont,
                        out confirmMsgTmp,
                        out confirmBtn,
                        out cancelBtn);
                }

                // 绑定 ReplayPaperViewRefs
                var refs = EnsureComponent<ReplayPaperViewRefs>(root);
                var refsSo = new SerializedObject(refs);
                BootSetupCommon.AssignObject(refsSo, "stageBox", stageRt);
                BootSetupCommon.AssignObject(refsSo, "stageFitter", stageFitter);
                BootSetupCommon.AssignObject(refsSo, "returnCornerFold", returnFold);
                BootSetupCommon.AssignObject(refsSo, "metaSummaryText", metaSummaryTmp);
                BootSetupCommon.AssignObject(refsSo, "pageIndicatorText", pageIndicatorTmp);
                BootSetupCommon.AssignObject(refsSo, "emptyStateText", emptyStateTmp);
                BootSetupCommon.AssignObject(refsSo, "messageText", messageTmp);
                BootSetupCommon.AssignArray(refsSo, "rowLabels", rowLabels);
                BootSetupCommon.AssignArray(refsSo, "rowModeLabels", rowModeLabels);
                BootSetupCommon.AssignArray(refsSo, "rowScoreLabels", rowScoreLabels);
                BootSetupCommon.AssignArray(refsSo, "rowDateLabels", rowDateLabels);
                BootSetupCommon.AssignArray(refsSo, "rowPlayButtons", rowPlayBtns);
                BootSetupCommon.AssignArray(refsSo, "rowFavoriteButtons", rowFavBtns);
                BootSetupCommon.AssignArray(refsSo, "rowFavoriteLabels", rowFavLabels);
                BootSetupCommon.AssignArray(refsSo, "rowDeleteButtons", rowDelBtns);
                BootSetupCommon.AssignArray(refsSo, "rowAccentBars", rowAccentBars);
                BootSetupCommon.AssignObject(refsSo, "deleteConfirmationRoot", deleteConfirmTr != null ? deleteConfirmTr.gameObject : null);
                BootSetupCommon.AssignObject(refsSo, "deleteConfirmationMessage", confirmMsgTmp);
                BootSetupCommon.AssignObject(refsSo, "confirmDeleteButton", confirmBtn);
                BootSetupCommon.AssignObject(refsSo, "cancelDeleteButton", cancelBtn);
                refsSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(refs);

                // 纸纹压于最顶层（raycastTarget = false）
                UiPaperKitCommon.PlacePaperReliefOnTop(root.transform, theme != null ? theme.paperReliefMaterial : null);

                if (root.GetComponentsInChildren<Text>(true).Length > 0)
                {
                    throw new InvalidOperationException("ReplayPanel.prefab 不应包含旧版 UnityEngine.UI.Text 组件。");
                }

                root.SetActive(false);
                EditorUtility.SetDirty(root);
                BootSetupCommon.SavePrefabAssetOrThrow(root, ReplayPanelPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void StyleReplayTicketRow(
            Transform rowTr,
            UiPaperKitCommon.PaperKitSprites kit,
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            out TMP_Text labelTmp,
            out TMP_Text modeTmp,
            out TMP_Text scoreTmp,
            out TMP_Text dateTmp,
            out Button playBtn,
            out Button favBtn,
            out TMP_Text favLabel,
            out Button delBtn,
            out Image accentBar)
        {
            AssignUiLayer(rowTr.gameObject);

            // 根行完全透明（无重框白卡），点击整行触发放映，悬停由 ReplayRowHoverView 驱动 +6px 纸卡浮起
            var rowImg = rowTr.GetComponent<Image>();
            if (rowImg != null)
            {
                rowImg.sprite = null;
                rowImg.type = Image.Type.Simple;
                rowImg.color = new Color(1f, 1f, 1f, 0f);
                rowImg.raycastTarget = true;
            }

            var rowBtn = rowTr.GetComponent<Button>();
            if (rowBtn != null)
            {
                rowBtn.targetGraphic = rowImg;
                rowBtn.transition = Selectable.Transition.None;
            }
            UiPaperKitCommon.ApplyPaperFocusHighlight(rowTr);

            BootSetupCommon.DestroyChildIfFound(rowTr, "RowOutline");
            BootSetupCommon.DestroyChildIfFound(rowTr, "HoverShadow");
            BootSetupCommon.DestroyChildIfFound(rowTr, "HoverBg");
            BootSetupCommon.DestroyChildIfFound(rowTr, "BottomRule");
            BootSetupCommon.DestroyChildIfFound(rowTr, "AccentBar");
            BootSetupCommon.DestroyChildIfFound(rowTr, "ModeLabel");
            BootSetupCommon.DestroyChildIfFound(rowTr, "ScoreLabel");
            BootSetupCommon.DestroyChildIfFound(rowTr, "DateLabel");
            BootSetupCommon.DestroyChildIfFound(rowTr, "PlayButton");

            Image hoverShadow = BootSetupCommon.CreateImageChild(rowTr, "HoverShadow", new Color(1f, 1f, 1f, 0f), kit.CardShadow);
            AssignUiLayer(hoverShadow.gameObject);
            hoverShadow.type = kit.CardShadow != null ? Image.Type.Sliced : Image.Type.Simple;
            hoverShadow.raycastTarget = false;
            hoverShadow.rectTransform.anchorMin = Vector2.zero;
            hoverShadow.rectTransform.anchorMax = Vector2.one;
            hoverShadow.rectTransform.offsetMin = new Vector2(-18f, -20f);
            hoverShadow.rectTransform.offsetMax = new Vector2(18f, 12f);
            hoverShadow.enabled = false;
            hoverShadow.transform.SetSiblingIndex(0);

            Image hoverBg = BootSetupCommon.CreateImageChild(rowTr, "HoverBg", new Color(0.980f, 0.973f, 0.949f, 0f), kit.CardSmFill);
            AssignUiLayer(hoverBg.gameObject);
            hoverBg.type = kit.CardSmFill != null ? Image.Type.Sliced : Image.Type.Simple;
            hoverBg.raycastTarget = false;
            BootSetupCommon.StretchFull(hoverBg.rectTransform);
            hoverBg.enabled = false;
            hoverBg.transform.SetSiblingIndex(1);

            Image bottomRule = BootSetupCommon.CreateImageChild(rowTr, "BottomRule", new Color(0.122f, 0.133f, 0.157f, 0.07f), null);
            AssignUiLayer(bottomRule.gameObject);
            bottomRule.raycastTarget = false;
            bottomRule.rectTransform.anchorMin = new Vector2(0f, 0f);
            bottomRule.rectTransform.anchorMax = new Vector2(1f, 0f);
            bottomRule.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottomRule.rectTransform.offsetMin = Vector2.zero;
            bottomRule.rectTransform.offsetMax = new Vector2(0f, 1f);
            bottomRule.transform.SetSiblingIndex(2);

            // 左侧内缩 4px 竖向色条 (top/bottom: 10px)
            accentBar = BootSetupCommon.CreateImageChild(rowTr, "AccentBar", UiPaperKitCommon.Vermilion, null);
            AssignUiLayer(accentBar.gameObject);
            accentBar.raycastTarget = false;
            accentBar.rectTransform.anchorMin = new Vector2(0f, 0f);
            accentBar.rectTransform.anchorMax = new Vector2(0f, 1f);
            accentBar.rectTransform.pivot = new Vector2(0f, 0.5f);
            accentBar.rectTransform.offsetMin = new Vector2(0f, 10f);
            accentBar.rectTransform.offsetMax = new Vector2(4f, -10f);
            accentBar.transform.SetSiblingIndex(3);

            // 4 列独立排版：地图名 (原 Label) | 模式 | 比分/时长 | 日期
            Transform labelTr = rowTr.Find("Label");
            labelTmp = labelTr != null ? labelTr.GetComponent<TMP_Text>() : null;
            if (labelTr != null && labelTmp != null)
            {
                var lblRt = labelTr as RectTransform;
                if (lblRt != null)
                {
                    lblRt.anchorMin = new Vector2(0f, 0.5f);
                    lblRt.anchorMax = new Vector2(0f, 0.5f);
                    lblRt.pivot = new Vector2(0f, 0.5f);
                    lblRt.anchoredPosition = new Vector2(22f, 0f);
                    lblRt.sizeDelta = new Vector2(220f, 34f);
                }
                UiPaperKitCommon.StyleTmpText(labelTmp, boldFont, 16.5f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft, false);
                labelTmp.characterSpacing = 4f;
                labelTmp.overflowMode = TextOverflowModes.Ellipsis;
            }

            modeTmp = BootSetupCommon.CreateTmpChild(rowTr, "ModeLabel", "单人", boldFont, 12f, UiPaperKitCommon.Vermilion, TextAlignmentOptions.MidlineLeft);
            AssignUiLayer(modeTmp.gameObject);
            modeTmp.characterSpacing = 6f;
            modeTmp.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            modeTmp.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            modeTmp.rectTransform.pivot = new Vector2(0f, 0.5f);
            modeTmp.rectTransform.anchoredPosition = new Vector2(258f, 0f);
            modeTmp.rectTransform.sizeDelta = new Vector2(68f, 26f);

            scoreTmp = BootSetupCommon.CreateTmpChild(rowTr, "ScoreLabel", "", boldFont, 13.5f, UiPaperKitCommon.InkSecondary, TextAlignmentOptions.MidlineLeft);
            AssignUiLayer(scoreTmp.gameObject);
            scoreTmp.overflowMode = TextOverflowModes.Ellipsis;
            scoreTmp.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            scoreTmp.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            scoreTmp.rectTransform.pivot = new Vector2(0f, 0.5f);
            scoreTmp.rectTransform.anchoredPosition = new Vector2(336f, 0f);
            scoreTmp.rectTransform.sizeDelta = new Vector2(260f, 26f);

            dateTmp = BootSetupCommon.CreateTmpChild(rowTr, "DateLabel", "", regularFont, 12.5f, UiPaperKitCommon.InkMuted, TextAlignmentOptions.MidlineRight);
            AssignUiLayer(dateTmp.gameObject);
            dateTmp.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            dateTmp.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            dateTmp.rectTransform.pivot = new Vector2(1f, 0.5f);
            dateTmp.rectTransform.anchoredPosition = new Vector2(-232f, 0f);
            dateTmp.rectTransform.sizeDelta = new Vector2(170f, 26f);

            // 3 枚纯透明无框右侧操作钮：★ 收藏 | ▶ 播放 | 删除（保持 Favorite / Delete 为直属子节点兼容 ReplayUiPrefabTests）
            Transform favTr = rowTr.Find("Favorite");
            favBtn = favTr != null ? favTr.GetComponent<Button>() : null;
            favLabel = null;
            if (favTr != null)
            {
                var favRt = favTr as RectTransform;
                if (favRt != null)
                {
                    favRt.anchorMin = new Vector2(1f, 0.5f);
                    favRt.anchorMax = new Vector2(1f, 0.5f);
                    favRt.pivot = new Vector2(1f, 0.5f);
                    favRt.anchoredPosition = new Vector2(-170f, 0f);
                    favRt.sizeDelta = new Vector2(34f, 34f);
                }
                favLabel = favTr.GetComponentInChildren<TMP_Text>(true);
                if (favLabel != null) favLabel.text = "☆";
                UiPaperKitCommon.StyleGhostButton(favTr, boldFont, UiPaperKitCommon.InkMuted, UiPaperKitCommon.Amber, 16f, TextAlignmentOptions.Center);
            }

            playBtn = BootSetupCommon.CreateButtonChild(rowTr, "PlayButton", "▶ 播放", boldFont, 13f, new Color(1f, 1f, 1f, 0f), UiPaperKitCommon.InkMuted, out _, out _);
            AssignUiLayer(playBtn.gameObject);
            var playRt = playBtn.transform as RectTransform;
            playRt.anchorMin = new Vector2(1f, 0.5f);
            playRt.anchorMax = new Vector2(1f, 0.5f);
            playRt.pivot = new Vector2(1f, 0.5f);
            playRt.anchoredPosition = new Vector2(-86f, 0f);
            playRt.sizeDelta = new Vector2(68f, 34f);
            UiPaperKitCommon.StyleGhostButton(playBtn.transform, boldFont, UiPaperKitCommon.InkMuted, UiPaperKitCommon.Cobalt, 13f, TextAlignmentOptions.Center);

            Transform delTr = rowTr.Find("Delete");
            delBtn = delTr != null ? delTr.GetComponent<Button>() : null;
            if (delTr != null)
            {
                var delRt = delTr as RectTransform;
                if (delRt != null)
                {
                    delRt.anchorMin = new Vector2(1f, 0.5f);
                    delRt.anchorMax = new Vector2(1f, 0.5f);
                    delRt.pivot = new Vector2(1f, 0.5f);
                    delRt.anchoredPosition = new Vector2(-18f, 0f);
                    delRt.sizeDelta = new Vector2(52f, 34f);
                }
                var delLbl = delTr.GetComponentInChildren<TMP_Text>(true);
                if (delLbl != null) delLbl.text = "删除";
                UiPaperKitCommon.StyleGhostButton(delTr, boldFont, UiPaperKitCommon.InkMuted, UiPaperKitCommon.Vermilion, 13f, TextAlignmentOptions.Center);
            }

            // 绑定悬停右滑 +6px 纸卡浮起组件
            var shiftList = new List<RectTransform>
            {
                hoverShadow.rectTransform,
                hoverBg.rectTransform,
                accentBar.rectTransform,
                modeTmp.rectTransform,
                scoreTmp.rectTransform,
                dateTmp.rectTransform,
                playRt
            };
            if (labelTr is RectTransform lRt) shiftList.Add(lRt);
            if (favTr is RectTransform fRt) shiftList.Add(fRt);
            if (delTr is RectTransform dRt) shiftList.Add(dRt);

            var hoverView = EnsureComponent<ReplayRowHoverView>(rowTr.gameObject);
            var hSo = new SerializedObject(hoverView);
            BootSetupCommon.AssignArray(hSo, "shiftTargets", shiftList.ToArray());
            BootSetupCommon.AssignObject(hSo, "hoverBgImage", hoverBg);
            BootSetupCommon.AssignObject(hSo, "hoverShadowImage", hoverShadow);
            BootSetupCommon.AssignObject(hSo, "bottomRuleImage", bottomRule);
            hSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(hoverView);
        }

        private static void ApplyReplayDeleteConfirmation(
            Transform deleteConfirmTr,
            Transform replayRoot,
            UiPaperKitCommon.PaperKitSprites kit,
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            out TMP_Text messageTmp,
            out Button confirmBtn,
            out Button cancelBtn)
        {
            deleteConfirmTr.SetParent(replayRoot, false);
            deleteConfirmTr.SetAsLastSibling();
            AssignUiLayer(deleteConfirmTr.gameObject);
            BootSetupCommon.StretchFull(deleteConfirmTr as RectTransform);

            UiPaperKitCommon.EnsureScrimImage(deleteConfirmTr.gameObject, UiPaperKitCommon.ScrimConfirmWarmGray);

            BootSetupCommon.DestroyChildIfFound(deleteConfirmTr, "ConfirmStageBox");
            var confirmStageGo = new GameObject("ConfirmStageBox", typeof(RectTransform), typeof(BootProportionalStageFitter));
            confirmStageGo.transform.SetParent(deleteConfirmTr, false);
            confirmStageGo.transform.SetAsFirstSibling();
            AssignUiLayer(confirmStageGo);

            RectTransform confirmStageRt = confirmStageGo.GetComponent<RectTransform>();
            var confirmFitter = confirmStageGo.GetComponent<BootProportionalStageFitter>();
            confirmFitter.Configure(BootProportionalStageFitter.FitMode.StageBox, UiPaperKitCommon.DefaultReferenceSize, 0.55f, 2.0f);
            confirmFitter.ConfigureSafeArea(true);

            var modalCardGo = new GameObject("ModalCard", typeof(RectTransform));
            modalCardGo.transform.SetParent(confirmStageRt, false);
            AssignUiLayer(modalCardGo);
            RectTransform cardRt = modalCardGo.GetComponent<RectTransform>();
            UiPaperKitCommon.CenterRect(cardRt, Vector2.zero, new Vector2(440f, 240f));

            UiPaperKitCommon.CreateCardChromeLayers(
                cardRt,
                kit,
                UiPaperKitCommon.Vermilion,
                out _,
                out _,
                out _,
                out _,
                out _);

            // 补齐 .lp-header ("删除录像") + 顶/底 1px 细线
            TMP_Text headerTitle = BootSetupCommon.CreateTmpChild(cardRt, "HeaderTitle", "删除录像", boldFont, 21f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft);
            AssignUiLayer(headerTitle.gameObject);
            headerTitle.characterSpacing = 8f;
            UiPaperKitCommon.CenterRect(headerTitle.rectTransform, new Vector2(0f, 88f), new Vector2(380f, 30f));

            UiPaperKitCommon.CreateDivider(cardRt, "TopDivider", kit, new Vector2(0f, 60f), 380f);
            UiPaperKitCommon.CreateDivider(cardRt, "ConfirmDivider", kit, new Vector2(0f, -44f), 380f);

            RectTransform slotMsg = CreateSlot(cardRt, "Slot_ConfirmMessage", new Vector2(0f, 8f), new Vector2(380f, 82f));
            RectTransform slotCancel = CreateSlot(cardRt, "Slot_ConfirmCancel", new Vector2(-150f, -82f), new Vector2(80f, 36f));
            RectTransform slotConfirm = CreateSlot(cardRt, "Slot_ConfirmOk", new Vector2(102f, -82f), new Vector2(176f, 42f));

            // 保持 Message / Confirm / Cancel 作为 DeleteConfirmation 直接子节点
            Transform msgTr = deleteConfirmTr.Find("Message");
            messageTmp = msgTr != null ? msgTr.GetComponent<TMP_Text>() : null;
            if (msgTr != null)
            {
                UiPaperKitCommon.StyleTmpText(messageTmp, boldFont, 15.5f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft, true);
                if (messageTmp != null) messageTmp.lineSpacing = 6f;
                AttachAnchorFollower(msgTr, slotMsg);
            }

            Transform cancelTr = deleteConfirmTr.Find("Cancel");
            cancelBtn = cancelTr != null ? cancelTr.GetComponent<Button>() : null;
            if (cancelTr != null)
            {
                var cLbl = cancelTr.GetComponentInChildren<TMP_Text>(true);
                if (cLbl != null) cLbl.text = "取消";
                UiPaperKitCommon.StyleGhostButton(cancelTr, boldFont, UiPaperKitCommon.InkSecondary, UiPaperKitCommon.InkPrimary, 14f, TextAlignmentOptions.MidlineLeft);
                AttachAnchorFollower(cancelTr, slotCancel);
            }

            Transform confirmTr = deleteConfirmTr.Find("Confirm");
            confirmBtn = confirmTr != null ? confirmTr.GetComponent<Button>() : null;
            if (confirmTr != null)
            {
                UiPaperKitCommon.StyleHexButton(confirmTr, kit, boldFont, regularFont, "确认删除", "DELETE", false, true);
                AttachAnchorFollower(confirmTr, slotConfirm);
            }

            deleteConfirmTr.gameObject.SetActive(false);
        }

        private static BootCornerFoldView ReuseButtonAsCornerFold(
            Transform btnTr,
            Transform parentRoot,
            Color paperColor,
            Color inkColor,
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont)
        {
            if (btnTr == null) return null;

            btnTr.SetParent(parentRoot, false);
            btnTr.SetAsLastSibling();
            AssignUiLayer(btnTr.gameObject);

            // 先救出原始 Label 以保留 fileID，再清理旧 FoldScaler（幂等）
            Transform rescuedLabel = BootSetupCommon.FindDeepChild(btnTr, "Label");
            if (rescuedLabel != null)
            {
                rescuedLabel.SetParent(btnTr, false);
            }
            BootSetupCommon.DestroyChildIfFound(btnTr, "FoldScaler");

            RectTransform rt = EnsureComponent<RectTransform>(btnTr.gameObject);
            Vector2 topLeft = new Vector2(0f, 1f);
            rt.anchorMin = topLeft;
            rt.anchorMax = topLeft;
            rt.pivot = topLeft;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(156f, 156f);
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;

            Image rootImg = btnTr.GetComponent<Image>();
            if (rootImg != null)
            {
                rootImg.sprite = null;
                rootImg.color = new Color(1f, 1f, 1f, 0f);
                rootImg.raycastTarget = false;
            }

            var fitter = EnsureComponent<BootProportionalStageFitter>(btnTr.gameObject);
            fitter.Configure(BootProportionalStageFitter.FitMode.CornerProportional, UiPaperKitCommon.DefaultReferenceSize, 0.70f, 1.35f);

            var foldScalerGo = new GameObject("FoldScaler", typeof(RectTransform));
            foldScalerGo.transform.SetParent(btnTr, false);
            AssignUiLayer(foldScalerGo);
            RectTransform scalerRt = foldScalerGo.GetComponent<RectTransform>();
            BootSetupCommon.StretchFull(scalerRt);
            scalerRt.pivot = topLeft;

            var dogEarGo = new GameObject("DogEarGraphic", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootDogEarGraphic));
            dogEarGo.transform.SetParent(scalerRt, false);
            AssignUiLayer(dogEarGo);
            var dogEar = dogEarGo.GetComponent<BootDogEarGraphic>();
            // 开启半调网点（withDots = true），对齐 HTML #dot-tl
            dogEar.Configure(
                BootDogEarGraphic.CornerPlacement.TopLeft,
                paperColor,
                UiPaperKitCommon.DogEarHalftoneDot,
                true,
                0.766f,
                BootDogEarGraphic.RenderLayerMode.Combined);
            dogEar.raycastTarget = true;
            BootSetupCommon.StretchFull(dogEar.rectTransform);

            var btn = EnsureComponent<Button>(btnTr.gameObject);
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = dogEar;
            UiPaperKitCommon.ApplyPaperFocusHighlight(btnTr);

            var hintGo = new GameObject("HintLabel", typeof(RectTransform), typeof(CanvasGroup));
            hintGo.transform.SetParent(scalerRt, false);
            AssignUiLayer(hintGo);
            var hintRt = hintGo.GetComponent<RectTransform>();
            hintRt.anchorMin = topLeft;
            hintRt.anchorMax = topLeft;
            hintRt.pivot = topLeft;
            hintRt.sizeDelta = new Vector2(88f, 40f);
            hintRt.anchoredPosition = new Vector2(16f, -14f);
            var hintCg = hintGo.GetComponent<CanvasGroup>();
            hintCg.alpha = 1f;
            hintCg.blocksRaycasts = false;

            TMP_Text mainTmp;
            if (rescuedLabel != null)
            {
                rescuedLabel.SetParent(hintRt, false);
                AssignUiLayer(rescuedLabel.gameObject);
                mainTmp = rescuedLabel.GetComponent<TMP_Text>();
                if (mainTmp != null)
                {
                    mainTmp.text = "返回";
                    mainTmp.characterSpacing = 12f;
                    UiPaperKitCommon.StyleTmpText(mainTmp, boldFont, 14.5f, inkColor, TextAlignmentOptions.MidlineLeft, false);
                }
            }
            else
            {
                mainTmp = BootSetupCommon.CreateTmpChild(hintRt, "Label", "返回", boldFont, 14.5f, inkColor, TextAlignmentOptions.MidlineLeft);
                mainTmp.characterSpacing = 12f;
                mainTmp.enableWordWrapping = false;
                AssignUiLayer(mainTmp.gameObject);
            }

            if (mainTmp != null)
            {
                mainTmp.rectTransform.anchorMin = new Vector2(0f, 0.44f);
                mainTmp.rectTransform.anchorMax = new Vector2(1f, 1f);
                mainTmp.rectTransform.offsetMin = Vector2.zero;
                mainTmp.rectTransform.offsetMax = Vector2.zero;
            }

            TMP_FontAsset subFont = regularFont != null ? regularFont : boldFont;
            Color subColor = new Color(inkColor.r, inkColor.g, inkColor.b, 0.74f);
            TMP_Text subTmp = BootSetupCommon.CreateTmpChild(hintRt, "SubText", "MAIN", subFont, 9.5f, subColor, TextAlignmentOptions.MidlineLeft);
            AssignUiLayer(subTmp.gameObject);
            subTmp.characterSpacing = 14f;
            subTmp.enableWordWrapping = false;
            subTmp.rectTransform.anchorMin = new Vector2(0f, 0f);
            subTmp.rectTransform.anchorMax = new Vector2(1f, 0.48f);
            subTmp.rectTransform.offsetMin = Vector2.zero;
            subTmp.rectTransform.offsetMax = Vector2.zero;

            var foldView = EnsureComponent<BootCornerFoldView>(btnTr.gameObject);
            var foldSo = new SerializedObject(foldView);
            BootSetupCommon.AssignObject(foldSo, "button", btn);
            BootSetupCommon.AssignObject(foldSo, "foldScaler", scalerRt);
            BootSetupCommon.AssignObject(foldSo, "dogEarGraphic", dogEar);
            BootSetupCommon.AssignObject(foldSo, "hintLabelGroup", hintCg);
            BootSetupCommon.AssignObject(foldSo, "hintLabelText", mainTmp);
            SerializedProperty alwaysShowProp = foldSo.FindProperty("alwaysShowHint");
            if (alwaysShowProp != null) alwaysShowProp.boolValue = true;
            SerializedProperty hoverScaleProp = foldSo.FindProperty("hoverScale");
            if (hoverScaleProp != null) hoverScaleProp.floatValue = 1.13f;
            foldSo.ApplyModifiedPropertiesWithoutUndo();

            return foldView;
        }

        private static void CreateBottomRightDecorFold(Transform parentRoot, Color paperColor)
        {
            var go = new GameObject("BottomRightDecorFold", typeof(RectTransform), typeof(BootProportionalStageFitter));
            go.transform.SetParent(parentRoot, false);
            AssignUiLayer(go);

            RectTransform rt = go.GetComponent<RectTransform>();
            Vector2 bottomRight = new Vector2(1f, 0f);
            rt.anchorMin = bottomRight;
            rt.anchorMax = bottomRight;
            rt.pivot = bottomRight;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(146f, 146f);
            go.GetComponent<BootProportionalStageFitter>().Configure(
                BootProportionalStageFitter.FitMode.CornerProportional,
                UiPaperKitCommon.DefaultReferenceSize,
                0.70f,
                1.35f);

            var dogEarGo = new GameObject("DogEarGraphic", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootDogEarGraphic));
            dogEarGo.transform.SetParent(rt, false);
            AssignUiLayer(dogEarGo);
            var dogEar = dogEarGo.GetComponent<BootDogEarGraphic>();
            dogEar.Configure(
                BootDogEarGraphic.CornerPlacement.BottomRight,
                paperColor,
                UiPaperKitCommon.DogEarHalftoneDot,
                true,
                0.69f,
                BootDogEarGraphic.RenderLayerMode.Combined);
            dogEar.raycastTarget = false;
            BootSetupCommon.StretchFull(dogEar.rectTransform);
        }

        private static void CreateWashiTape(
            Transform parent,
            string name,
            Sprite tapeSprite,
            Vector2 cornerAnchor,
            Vector2 anchoredPos,
            float rotZ)
        {
            Image tape = BootSetupCommon.CreateImageChild(parent, name, WashiTapeVermilion, tapeSprite);
            AssignUiLayer(tape.gameObject);
            tape.type = tapeSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            tape.raycastTarget = false;
            tape.rectTransform.anchorMin = cornerAnchor;
            tape.rectTransform.anchorMax = cornerAnchor;
            tape.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            tape.rectTransform.anchoredPosition = anchoredPos;
            tape.rectTransform.sizeDelta = new Vector2(68f, 18f);
            tape.rectTransform.localEulerAngles = new Vector3(0f, 0f, rotZ);
        }

        private static void StyleBlueprintArrowButton(
            Transform btnTr,
            Transform stageRt,
            Sprite arrowSprite,
            TMP_FontAsset boldFont,
            string glyph,
            Vector2 anchoredPos)
        {
            if (btnTr == null) return;

            btnTr.SetParent(stageRt, false);
            AssignUiLayer(btnTr.gameObject);
            UiPaperKitCommon.CenterRect(btnTr as RectTransform, anchoredPos, new Vector2(44f, 44f));

            var img = btnTr.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = arrowSprite;
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
                img.color = Color.white;
                img.raycastTarget = true;
            }

            var btn = btnTr.GetComponent<Button>();
            if (btn != null)
            {
                btn.transition = Selectable.Transition.ColorTint;
                btn.colors = new ColorBlock
                {
                    normalColor = Color.white,
                    highlightedColor = new Color(1f, 0.94f, 0.94f, 1f),
                    pressedColor = new Color(0.90f, 0.86f, 0.82f, 1f),
                    selectedColor = new Color(1f, 0.95f, 0.85f, 1f),
                    disabledColor = new Color(1f, 1f, 1f, 0.36f),
                    colorMultiplier = 1f,
                    fadeDuration = 0.08f
                };
            }

            var label = btnTr.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.text = glyph;
                BootSetupCommon.StretchFull(label.rectTransform);
                UiPaperKitCommon.StyleTmpText(label, boldFont, 24f, UiPaperKitCommon.InkSecondary, TextAlignmentOptions.Center, false);
            }

            UiPaperKitCommon.ApplyPaperFocusHighlight(btnTr);
        }

        private static void NormalizeSubtreeFonts(Transform rootTr, TMP_FontAsset font)
        {
            if (rootTr == null || font == null) return;
            TMP_Text[] tmps = rootTr.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < tmps.Length; i++)
            {
                tmps[i].font = font;
                tmps[i].fontStyle = FontStyles.Normal;
            }
        }

        private static void CreateDiamondBadge(
            Transform parent,
            string name,
            Sprite diamondSprite,
            Color tint,
            Vector2 anchoredPos,
            float size)
        {
            Image badge = BootSetupCommon.CreateImageChild(parent, name, tint, diamondSprite);
            AssignUiLayer(badge.gameObject);
            badge.preserveAspect = true;
            badge.raycastTarget = false;
            UiPaperKitCommon.CenterRect(badge.rectTransform, anchoredPos, new Vector2(size, size));
        }

        private static RectTransform CreateSlot(Transform parent, string name, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            AssignUiLayer(go);
            RectTransform rt = go.GetComponent<RectTransform>();
            UiPaperKitCommon.CenterRect(rt, anchoredPos, sizeDelta);
            return rt;
        }

        private static void AttachAnchorFollower(Transform target, RectTransform slot)
        {
            if (target == null || slot == null) return;
            RectTransform rt = EnsureComponent<RectTransform>(target.gameObject);
            UiPaperKitCommon.CenterRect(rt, slot.anchoredPosition, slot.sizeDelta);
            var follower = EnsureComponent<BootAnchorFollower>(target.gameObject);
            follower.SetTarget(slot);
            var so = new SerializedObject(follower);
            BootSetupCommon.AssignObject(so, "targetSlot", slot);
            so.ApplyModifiedPropertiesWithoutUndo();
            follower.SyncNow();
        }

        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            return comp != null ? comp : go.AddComponent<T>();
        }

        private static void AssignUiLayer(GameObject go)
        {
            int uiLayer = LayerMask.NameToLayer("UI");
            if (uiLayer >= 0) go.layer = uiLayer;
        }
    }
}
