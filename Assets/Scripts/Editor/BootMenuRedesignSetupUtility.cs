using System;
using System.IO;
using EachOneCoin.Gameplay;
using EachOneCoin.Gameplay.Boot;
using EachOneCoin.Gameplay.Codex;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace EachOneCoin.Editor
{
    public static class BootMenuRedesignSetupUtility
    {
        private const string SoDir = "Assets/ScriptableObjects/Boot";
        private const string BootUiDir = "Assets/Prefabs/UI/Boot";
        private const string ArtDir = "Assets/Art/UI/Boot";
        private const string MatDir = "Assets/Materials/UI/Boot";
        private const string FontDir = "Assets/Media/Font/SourceHanSans";
        private const string BootScenePath = "Assets/Scenes/BootScene.unity";
        private const string ArenaScenePath = "Assets/Scenes/ArenaScene.unity";

        private const string BoldOtfPath = FontDir + "/SourceHanSansSC-Bold.otf";
        private const string RegularOtfPath = FontDir + "/SourceHanSansSC-Regular.otf";
        private const string BoldSdfPath = FontDir + "/SourceHanSansSC-Bold SDF.asset";
        private const string RegularSdfPath = FontDir + "/SourceHanSansSC-Regular SDF.asset";

        private const string AchievementCatalogPath = SoDir + "/AchievementCatalog.asset";
        private const string CodexCatalogPath = SoDir + "/CodexCatalog.asset";
        private const string ThemeConfigPath = SoDir + "/BootMenuThemeConfig.asset";

        private const string StartPanelPath = BootUiDir + "/StartPanel.prefab";
        private const string WardrobePanelPath = BootUiDir + "/WardrobePanel.prefab";

        private const string PaperBackdropPrefabPath = BootUiDir + "/BootPaperBackdrop.prefab";
        private const string OrbitDiamondTagPrefabPath = BootUiDir + "/BootOrbitDiamondTag.prefab";
        private const string OrbitApparatusPrefabPath = BootUiDir + "/BootOrbitApparatus.prefab";
        private const string StartModeTogglePrefabPath = BootUiDir + "/BootStartModeToggle.prefab";
        private const string CornerFoldWardrobePrefabPath = BootUiDir + "/BootCornerFoldWardrobe.prefab";
        private const string CornerFoldCodexPrefabPath = BootUiDir + "/BootCornerFoldCodex.prefab";
        private const string CodexEntryCardPrefabPath = BootUiDir + "/CodexEntryCard.prefab";
        private const string CodexPanelPrefabPath = BootUiDir + "/CodexPanel.prefab";

        [MenuItem("EachOneCoin/Setup/Apply Main Menu Paper-Craft Redesign")]
        public static void ApplyAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            try
            {
                EnsureDirectory(SoDir);
                EnsureDirectory(BootUiDir);

                TMP_FontAsset boldFont = EnsureDynamicTmpFontAsset(BoldOtfPath, BoldSdfPath);
                TMP_FontAsset regularFont = EnsureDynamicTmpFontAsset(RegularOtfPath, RegularSdfPath);
                if (boldFont == null) boldFont = regularFont ?? ResolveFallbackFont();
                if (regularFont == null) regularFont = boldFont;

                var achievementCatalog = UpsertAchievementCatalog();
                var codexCatalog = UpsertCodexCatalog(achievementCatalog);
                var themeConfig = UpsertThemeConfig(boldFont);

                Sprite coinBaseSprite = LoadBootSprite("Coin_Base.png");
                Sprite coinCrownSprite = LoadBootSprite("Coin_Crown.png");
                Sprite beanRedSprite = LoadBootSprite("Bean_Red.png");
                Sprite beanBlueSprite = LoadBootSprite("Bean_BlueCoin.png");
                Sprite capsuleSprite = LoadBootSprite("ModeCapsule_Base.png");
                Sprite wardrobeStampSprite = LoadBootSprite("Icon_WardrobeLine.png");
                Sprite trophyStampSprite = LoadBootSprite("Icon_TrophyLine.png");

                GameObject paperBackdropPrefab = UpsertPaperBackdropPrefab(themeConfig);
                GameObject diamondTagPrefab = UpsertOrbitDiamondTagPrefab(boldFont, themeConfig, capsuleSprite);
                GameObject orbitApparatusPrefab = UpsertOrbitApparatusPrefab(diamondTagPrefab, coinBaseSprite, coinCrownSprite);
                GameObject modeTogglePrefab = UpsertStartModeTogglePrefab(boldFont, themeConfig);

                // 左上/右下折角再扩大 5%（264→278, 254→267），悬停小人扩大 15%（86→99），翻折页角增设钢印图标与下方悬停文字
                GameObject cornerWardrobePrefab = UpsertCornerFoldPrefab(
                    CornerFoldWardrobePrefabPath,
                    "BootCornerFoldWardrobe",
                    BootDogEarGraphic.CornerPlacement.TopLeft,
                    278f,
                    themeConfig.factionRed,
                    new Color(1f, 0.91f, 0.93f, 0.24f),
                    true,
                    beanRedSprite,
                    -135f,
                    wardrobeStampSprite,
                    "装扮",
                    themeConfig.inkPrimary,
                    false,
                    boldFont);

                GameObject cornerCodexPrefab = UpsertCornerFoldPrefab(
                    CornerFoldCodexPrefabPath,
                    "BootCornerFoldCodex",
                    BootDogEarGraphic.CornerPlacement.BottomRight,
                    267f,
                    themeConfig.factionBlue,
                    new Color(1f, 1f, 1f, 0.24f),
                    true,
                    beanBlueSprite,
                    45f,
                    trophyStampSprite,
                    "图鉴",
                    themeConfig.inkPrimary,
                    false,
                    boldFont);

                GameObject codexCardPrefab = UpsertCodexEntryCardPrefab(boldFont, regularFont, themeConfig);
                GameObject codexPanelPrefab = UpsertCodexPanelPrefab(boldFont, regularFont, themeConfig, codexCardPrefab);

                UpdateStartPanelPrefab(boldFont, regularFont, themeConfig, orbitApparatusPrefab, modeTogglePrefab);
                UpdateWardrobePanelPrefab(boldFont, regularFont, themeConfig);

                WireBootScene(
                    boldFont,
                    regularFont,
                    themeConfig,
                    achievementCatalog,
                    codexCatalog,
                    paperBackdropPrefab,
                    cornerWardrobePrefab,
                    cornerCodexPrefab,
                    codexPanelPrefab);

                WireArenaSceneProgressionTracker();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[BootMenuRedesignSetup] 主界面精修版（11 项成就 + 无假粗体思源黑体 + 比例放大25% + 折角放大10% + 开始按钮装饰线 + 左下版本号 + 加深印章与线条）装配完成。");
            }
            catch (Exception ex)
            {
                Debug.LogError("[BootMenuRedesignSetup] 装配失败: " + ex);
                throw;
            }
        }

        [MenuItem("EachOneCoin/Setup/Optimize Boot UI Canvas Layering")]
        public static void OptimizeBootUiCanvasLayering()
        {
            try
            {
                // 1. 清理 BootMenuThemeConfig 中未被渲染的 1920x1080 废弃贴图引用（释放常驻显存）
                var theme = AssetDatabase.LoadAssetAtPath<BootMenuThemeConfig>(ThemeConfigPath);
                if (theme != null)
                {
                    var themeSo = new SerializedObject(theme);
                    var titleSpriteProp = themeSo.FindProperty("titleCardSprite");
                    if (titleSpriteProp != null && titleSpriteProp.objectReferenceValue != null)
                    {
                        titleSpriteProp.objectReferenceValue = null;
                        themeSo.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(theme);
                    }
                }

                // 2. BootPaperBackdrop.prefab -> DynamicExtras 拆出独立子 Canvas（隔离静态纸底与凹凸层）
                ApplySubCanvasToPrefab(PaperBackdropPrefabPath, "DynamicExtras", false, false);

                // 3. StartPanel.prefab -> StageBox/CoinSandboardZone 拆出独立子 Canvas（隔离沙盘与右侧静态按钮）
                ApplySubCanvasToPrefab(StartPanelPath, "StageBox/CoinSandboardZone", false, false);

                // 4. BootOrbitApparatus.prefab -> 根节点拆出独立子 Canvas + GraphicRaycaster（保留金币点击与 TMP 通道）
                ApplySubCanvasToPrefab(OrbitApparatusPrefabPath, null, true, true);

                // 5. BootScene.unity -> BootScreenFxOverlay & BootPageFlipOverlay 各自独立子 Canvas
                ApplySubCanvasToBootSceneOverlays();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[BootMenuRedesignSetup] 主界面 UI Sub-Canvas 动静分层与废弃贴图清理完成。");
            }
            catch (Exception ex)
            {
                Debug.LogError("[BootMenuRedesignSetup] Sub-Canvas 分层优化失败: " + ex);
                throw;
            }
        }

        private static void ApplySubCanvasToPrefab(string prefabPath, string childPath, bool needsRaycaster, bool needsTmpShaderChannels)
        {
            if (!File.Exists(prefabPath)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                Transform target = string.IsNullOrEmpty(childPath) ? root.transform : root.transform.Find(childPath);
                if (target != null)
                {
                    EnsureSubCanvas(target.gameObject, needsRaycaster, needsTmpShaderChannels);
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ApplySubCanvasToBootSceneOverlays()
        {
            if (!File.Exists(BootScenePath)) return;
            Scene scene = SceneManager.GetSceneByPath(BootScenePath);
            bool openedAdditively = !scene.isLoaded;
            if (openedAdditively)
            {
                scene = EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Additive);
            }

            try
            {
                bool changed = false;
                GameObject[] roots = scene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    var bootMenu = roots[i].GetComponentInChildren<BootMenu>(true);
                    if (bootMenu == null) continue;
                    Transform canvasTr = bootMenu.transform;
                    Transform fxTr = canvasTr.Find("BootScreenFxOverlay");
                    if (fxTr != null)
                    {
                        EnsureSubCanvas(fxTr.gameObject, false, false);
                        changed = true;
                    }
                    Transform flipTr = canvasTr.Find("BootPageFlipOverlay");
                    if (flipTr != null)
                    {
                        EnsureSubCanvas(flipTr.gameObject, false, false);
                        changed = true;
                    }
                    break;
                }

                if (changed)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            finally
            {
                if (openedAdditively && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static void EnsureSubCanvas(GameObject go, bool needsRaycaster, bool needsTmpShaderChannels)
        {
            if (go == null) return;
            var subCanvas = go.GetComponent<Canvas>();
            if (subCanvas == null) subCanvas = go.AddComponent<Canvas>();
            subCanvas.overrideSorting = false;
            subCanvas.pixelPerfect = false;
            if (needsTmpShaderChannels)
            {
                subCanvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1
                    | AdditionalCanvasShaderChannels.Normal
                    | AdditionalCanvasShaderChannels.Tangent;
            }
            if (needsRaycaster && go.GetComponent<GraphicRaycaster>() == null)
            {
                go.AddComponent<GraphicRaycaster>();
            }
            EditorUtility.SetDirty(go);
        }

        private static TMP_FontAsset EnsureDynamicTmpFontAsset(string sourceOtfPath, string targetSdfPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(targetSdfPath);
            if (existing != null && existing.material != null && existing.atlasTexture != null)
            {
                return existing;
            }

            var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(sourceOtfPath);
            if (sourceFont == null) return existing;

            if (existing != null)
            {
                AssetDatabase.DeleteAsset(targetSdfPath);
            }

            var fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                44,
                5,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true);

            if (fontAsset == null) return null;

            fontAsset.name = Path.GetFileNameWithoutExtension(targetSdfPath);
            fontAsset.boldStyle = 0f;
            AssetDatabase.CreateAsset(fontAsset, targetSdfPath);

            if (fontAsset.atlasTexture != null)
            {
                fontAsset.atlasTexture.name = fontAsset.name + " Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            }
            if (fontAsset.material != null)
            {
                fontAsset.material.name = fontAsset.name + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            return fontAsset;
        }

        private static TMP_FontAsset ResolveFallbackFont()
        {
            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Media/Font/SMILEYSANS-OBLIQUE SDF.asset");
            if (fallback != null) return fallback;
            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            return guids != null && guids.Length > 0
                ? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]))
                : null;
        }

        private static Sprite LoadBootSprite(string fileName)
        {
            string path = ArtDir + "/" + fileName;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static AchievementCatalog UpsertAchievementCatalog()
        {
            var asset = AssetDatabase.LoadAssetAtPath<AchievementCatalog>(AchievementCatalogPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<AchievementCatalog>();
                AssetDatabase.CreateAsset(asset, AchievementCatalogPath);
            }
            // 同步最新 11 项成就规格
            asset.SetDefaultAchievements();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static CodexCatalog UpsertCodexCatalog(AchievementCatalog achievementCatalog)
        {
            var asset = AssetDatabase.LoadAssetAtPath<CodexCatalog>(CodexCatalogPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<CodexCatalog>();
                AssetDatabase.CreateAsset(asset, CodexCatalogPath);
            }

            var appearanceCatalog = FindFirstAsset<CharacterAppearanceCatalog>();
            var mapCatalog = FindFirstAsset<ArenaMapCatalog>();
            asset.SetReferences(achievementCatalog, appearanceCatalog, mapCatalog);
            if (asset.Hazards.Count == 0)
            {
                asset.SetDefaultHazards();
            }
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static BootMenuThemeConfig UpsertThemeConfig(TMP_FontAsset boldFont)
        {
            var asset = AssetDatabase.LoadAssetAtPath<BootMenuThemeConfig>(ThemeConfigPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<BootMenuThemeConfig>();
                AssetDatabase.CreateAsset(asset, ThemeConfigPath);
            }

            asset.primaryFont = boldFont;
            asset.pageFlipDuration = 0.62f;
            asset.modeTransitionDuration = 0.92f;
            asset.showControlPromptsOnMainMenu = false;
            asset.paperReliefMaterial = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Mat_PaperReliefMultiply.mat");
            asset.halftoneWardrobeMaterial = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Mat_HalftoneWardrobe.mat");
            asset.halftoneCodexMaterial = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Mat_HalftoneCodex.mat");

            asset.paperGrainSprite = LoadBootSprite("PaperBase_1920x1080.png");
            asset.titleCardSprite = null; // 矢量背景已替代 BgDecorations_1920x1080，避免无用 1080p 贴图常驻显存
            asset.startButtonSprite = LoadBootSprite("HexStartButton_Base.png");
            asset.modeCapsuleSprite = LoadBootSprite("ModeCapsule_Base.png");
            asset.coinSealSprite = LoadBootSprite("Coin_Base.png");

            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static GameObject UpsertPaperBackdropPrefab(BootMenuThemeConfig theme)
        {
            var root = new GameObject("BootPaperBackdrop", typeof(RectTransform));
            StretchFull(root.GetComponent<RectTransform>());

            // 1. 温润冷压特种纸底
            var paperImg = CreateImageChild(root.transform, "PaperBase", theme.paperBackground, theme.paperGrainSprite);
            paperImg.raycastTarget = false;
            StretchFull(paperImg.rectTransform);

            // 2. 高清矢量加深加粗版：2 组桌游盲压印暗纹 + 3 条跨屏贝塞尔曲线 + 4 颗追逐珠 + 24 枚剪纸彩屑（独立子 Canvas 隔离静态底纸）
            var extrasGo = new GameObject("DynamicExtras", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootDynamicBackdropExtrasGraphic));
            extrasGo.transform.SetParent(root.transform, false);
            EnsureSubCanvas(extrasGo, false, false);
            var extras = extrasGo.GetComponent<BootDynamicBackdropExtrasGraphic>();
            extras.raycastTarget = false;
            StretchFull(extras.rectTransform);

            // 3. 全屏冷压棉纸凹凸正片叠底质感层
            var reliefImg = CreateImageChild(root.transform, "PaperReliefOverlay", Color.white, null);
            reliefImg.raycastTarget = false;
            if (theme.paperReliefMaterial != null) reliefImg.material = theme.paperReliefMaterial;
            StretchFull(reliefImg.rectTransform);

            return SaveAndDestroyTemp(root, PaperBackdropPrefabPath);
        }

        private static GameObject UpsertOrbitDiamondTagPrefab(TMP_FontAsset boldFont, BootMenuThemeConfig theme, Sprite capsuleSprite)
        {
            var root = new GameObject("BootOrbitDiamondTag", typeof(RectTransform), typeof(CanvasGroup), typeof(BootOrbitDiamondTagView));
            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(88f, 21f);

            var borderImg = CreateImageChild(root.transform, "PillBorder", theme.factionRed, capsuleSprite);
            borderImg.raycastTarget = false;
            StretchFull(borderImg.rectTransform);

            var fillImg = CreateImageChild(root.transform, "PillFill", new Color(0.953f, 0.941f, 0.906f, 0.96f), capsuleSprite);
            fillImg.raycastTarget = false;
            fillImg.rectTransform.anchorMin = Vector2.zero;
            fillImg.rectTransform.anchorMax = Vector2.one;
            fillImg.rectTransform.offsetMin = new Vector2(1.2f, 1.2f);
            fillImg.rectTransform.offsetMax = new Vector2(-1.2f, -1.2f);

            var label = CreateTmpChild(root.transform, "Label", "P1·玩家1", boldFont, 10.5f, theme.inkPrimary, TextAlignmentOptions.Center);
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(7f, 0f);
            label.rectTransform.offsetMax = new Vector2(-7f, 0f);

            var view = root.GetComponent<BootOrbitDiamondTagView>();
            var so = new SerializedObject(view);
            AssignObject(so, "rootRect", rt);
            AssignObject(so, "pillBorderImage", borderImg);
            AssignObject(so, "pillFillImage", fillImg);
            AssignObject(so, "labelText", label);
            AssignObject(so, "canvasGroup", root.GetComponent<CanvasGroup>());
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveAndDestroyTemp(root, OrbitDiamondTagPrefabPath);
        }

        private static GameObject UpsertOrbitApparatusPrefab(GameObject diamondTagPrefab, Sprite coinBaseSprite, Sprite coinCrownSprite)
        {
            var root = new GameObject("BootOrbitApparatus", typeof(RectTransform), typeof(BootOrbitApparatusView));
            EnsureSubCanvas(root, true, true);
            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(560f, 560f);

            var linesGo = new GameObject("OrbitLines", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootOrbitLinesGraphic));
            linesGo.transform.SetParent(root.transform, false);
            var lines = linesGo.GetComponent<BootOrbitLinesGraphic>();
            lines.raycastTarget = false;
            StretchFull(lines.rectTransform);

            var coinRoot = new GameObject("BootCoinWidget", typeof(RectTransform), typeof(Button), typeof(BootCoinWidgetView));
            coinRoot.transform.SetParent(root.transform, false);
            var coinRt = coinRoot.GetComponent<RectTransform>();
            coinRt.anchorMin = new Vector2(0.5f, 0.5f);
            coinRt.anchorMax = new Vector2(0.5f, 0.5f);
            coinRt.anchoredPosition = Vector2.zero;
            coinRt.sizeDelta = new Vector2(156f, 156f);

            var coinShell = new GameObject("CoinSpinShell", typeof(RectTransform));
            coinShell.transform.SetParent(coinRoot.transform, false);
            var shellRt = coinShell.GetComponent<RectTransform>();
            shellRt.sizeDelta = new Vector2(146f, 146f);

            var coinImg = CreateImageChild(coinShell.transform, "CoinFace", Color.white, coinBaseSprite);
            coinImg.preserveAspect = true;
            StretchFull(coinImg.rectTransform);

            // 两重金属光照特效层（第一重鼠标视差柔光 + 第二重 4 秒定时高光扫面，精确圆形裁剪）
            var sheenGo = new GameObject("CoinSheenOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootCoinSheenGraphic));
            sheenGo.transform.SetParent(coinShell.transform, false);
            var coinSheen = sheenGo.GetComponent<BootCoinSheenGraphic>();
            coinSheen.raycastTarget = false;
            StretchFull(coinSheen.rectTransform);

            var crownGo = new GameObject("CoinCrownWrap", typeof(RectTransform), typeof(CanvasGroup));
            crownGo.transform.SetParent(coinRoot.transform, false);
            var crownRt = crownGo.GetComponent<RectTransform>();
            crownRt.anchorMin = new Vector2(0.5f, 0.5f);
            crownRt.anchorMax = new Vector2(0.5f, 0.5f);
            crownRt.anchoredPosition = new Vector2(0f, 98f);
            crownRt.sizeDelta = new Vector2(58f, 42f);
            var crownCg = crownGo.GetComponent<CanvasGroup>();
            crownCg.alpha = 0f;
            crownCg.blocksRaycasts = false;
            var crownImg = CreateImageChild(crownGo.transform, "CrownIcon", Color.white, coinCrownSprite);
            crownImg.raycastTarget = false;
            crownImg.preserveAspect = true;
            StretchFull(crownImg.rectTransform);

            var coinBtn = coinRoot.GetComponent<Button>();
            coinBtn.transition = Selectable.Transition.None;
            coinBtn.targetGraphic = coinImg;

            var coinWidget = coinRoot.GetComponent<BootCoinWidgetView>();
            var coinSo = new SerializedObject(coinWidget);
            AssignObject(coinSo, "coinButton", coinBtn);
            AssignObject(coinSo, "coinTiltRoot", coinRt);
            AssignObject(coinSo, "coinSpinShell", shellRt);
            AssignObject(coinSo, "crownWrap", crownRt);
            AssignObject(coinSo, "crownCanvasGroup", crownCg);
            AssignObject(coinSo, "coinSheenGraphic", coinSheen);
            coinSo.ApplyModifiedPropertiesWithoutUndo();

            // 单机模式取消名字框（4 个胶囊初始 alpha 均为 0；切换到联机模式时自动淡入 P1·名字）
            var tags = new BootOrbitDiamondTagView[4];
            float[] initRadii = { 98f, 130f, 130f, 162f };
            float[] initAngles = { 25.8f, 123.2f, 297.9f, 213.1f };
            for (int i = 0; i < 4; i++)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(diamondTagPrefab, root.transform);
                inst.name = "OrbitNodeTag_" + i;
                var tagView = inst.GetComponent<BootOrbitDiamondTagView>();
                tags[i] = tagView;
                float rad = initAngles[i] * Mathf.Deg2Rad;
                tagView.SetAnchoredPositionOutward(new Vector2(Mathf.Cos(rad) * initRadii[i], Mathf.Sin(rad) * initRadii[i]));
                var cg = inst.GetComponent<CanvasGroup>();
                if (cg != null) cg.alpha = 0f;
            }

            var view = root.GetComponent<BootOrbitApparatusView>();
            var so = new SerializedObject(view);
            AssignObject(so, "orbitGraphic", lines);
            AssignArray(so, "nodeTags", tags);
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveAndDestroyTemp(root, OrbitApparatusPrefabPath);
        }

        private static GameObject UpsertStartModeTogglePrefab(TMP_FontAsset boldFont, BootMenuThemeConfig theme)
        {
            var root = new GameObject("BootStartModeToggle", typeof(RectTransform), typeof(BootStartModeToggleView));
            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(114f, 26f);

            var capsule = CreateImageChild(root.transform, "CapsuleBg", new Color(0.953f, 0.941f, 0.906f, 0.96f), theme.modeCapsuleSprite);
            capsule.raycastTarget = false;
            StretchFull(capsule.rectTransform);

            var soloBtn = CreateButtonChild(root.transform, "SoloTab", "单机", boldFont, 11.5f, theme.factionRed, theme.inkOnDarkAccent, out var soloBg, out var soloTxt);
            soloBg.sprite = theme.modeCapsuleSprite;
            soloBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0f, 0f);
            soloBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 1f);
            soloBtn.GetComponent<RectTransform>().offsetMin = new Vector2(2f, 2f);
            soloBtn.GetComponent<RectTransform>().offsetMax = new Vector2(-1f, -2f);

            var lanBtn = CreateButtonChild(root.transform, "LanTab", "联机", boldFont, 11.5f, new Color(0.953f, 0.941f, 0.906f, 0f), new Color(0.122f, 0.133f, 0.157f, 0.65f), out var lanBg, out var lanTxt);
            lanBg.sprite = theme.modeCapsuleSprite;
            lanBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.5f, 0f);
            lanBtn.GetComponent<RectTransform>().anchorMax = new Vector2(1f, 1f);
            lanBtn.GetComponent<RectTransform>().offsetMin = new Vector2(1f, 2f);
            lanBtn.GetComponent<RectTransform>().offsetMax = new Vector2(-2f, -2f);

            var view = root.GetComponent<BootStartModeToggleView>();
            var so = new SerializedObject(view);
            AssignObject(so, "soloTabButton", soloBtn);
            AssignObject(so, "lanTabButton", lanBtn);
            AssignObject(so, "soloTabBackground", soloBg);
            AssignObject(so, "lanTabBackground", lanBg);
            AssignObject(so, "soloTabLabel", soloTxt);
            AssignObject(so, "lanTabLabel", lanTxt);
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveAndDestroyTemp(root, StartModeTogglePrefabPath);
        }

        private static GameObject UpsertCornerFoldPrefab(
            string prefabPath,
            string name,
            BootDogEarGraphic.CornerPlacement placement,
            float size,
            Color underpageColor,
            Color dotColor,
            bool drawDots,
            Sprite mascotSprite,
            float mascotBaseRotDeg,
            Sprite flapStampSprite,
            string hintLabel,
            Color labelColor,
            bool alwaysShowHint,
            TMP_FontAsset boldFont)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(BootProportionalStageFitter), typeof(BootCornerFoldView));
            var rt = root.GetComponent<RectTransform>();
            Vector2 cornerVec = placement == BootDogEarGraphic.CornerPlacement.TopLeft ? new Vector2(0f, 1f) : new Vector2(1f, 0f);
            rt.anchorMin = cornerVec;
            rt.anchorMax = cornerVec;
            rt.pivot = cornerVec;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(size, size);

            root.GetComponent<BootProportionalStageFitter>().Configure(
                BootProportionalStageFitter.FitMode.CornerProportional,
                new Vector2(1600f, 900f),
                0.70f,
                1.35f);

            var scalerGo = new GameObject("FoldScaler", typeof(RectTransform));
            scalerGo.transform.SetParent(root.transform, false);
            var scalerRt = scalerGo.GetComponent<RectTransform>();
            StretchFull(scalerRt);
            scalerRt.pivot = cornerVec;

            var underGo = new GameObject("Underpage", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootDogEarGraphic), typeof(Mask), typeof(Button));
            underGo.transform.SetParent(scalerGo.transform, false);
            var underGraphic = underGo.GetComponent<BootDogEarGraphic>();
            underGraphic.Configure(placement, underpageColor, dotColor, drawDots, 0.72f, BootDogEarGraphic.RenderLayerMode.UnderpageOnly);
            StretchFull(underGraphic.rectTransform);
            underGo.GetComponent<Mask>().showMaskGraphic = true;

            var btn = underGo.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = underGraphic;

            // 探头小人往角落微缩并再扩大 10%（99→109）
            RectTransform mascotRt = null;
            CanvasGroup mascotGroup = null;
            if (mascotSprite != null)
            {
                var mascotGo = new GameObject("PeekMascot", typeof(RectTransform), typeof(CanvasGroup));
                mascotGo.transform.SetParent(underGo.transform, false);
                mascotRt = mascotGo.GetComponent<RectTransform>();
                mascotRt.anchorMin = cornerVec;
                mascotRt.anchorMax = cornerVec;
                mascotRt.pivot = new Vector2(0.5f, 0.5f);
                mascotRt.sizeDelta = new Vector2(109f, 109f);
                mascotRt.anchoredPosition = placement == BootDogEarGraphic.CornerPlacement.TopLeft
                    ? new Vector2(54f, -56f)
                    : new Vector2(-54f, 56f);
                mascotRt.localRotation = Quaternion.Euler(0f, 0f, mascotBaseRotDeg);
                mascotGroup = mascotGo.GetComponent<CanvasGroup>();
                mascotGroup.alpha = 0f;
                mascotGroup.blocksRaycasts = false;

                var mImg = CreateImageChild(mascotGo.transform, "MascotImg", Color.white, mascotSprite);
                mImg.raycastTarget = false;
                mImg.preserveAspect = true;
                StretchFull(mImg.rectTransform);
            }

            // 顶层翻折暖米纸背三角
            var flapGo = new GameObject("FlapTop", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootDogEarGraphic));
            flapGo.transform.SetParent(scalerGo.transform, false);
            var flapGraphic = flapGo.GetComponent<BootDogEarGraphic>();
            flapGraphic.raycastTarget = false;
            flapGraphic.Configure(placement, underpageColor, dotColor, false, 0.72f, BootDogEarGraphic.RenderLayerMode.FlapOnly);
            StretchFull(flapGraphic.rectTransform);

            // 翻折纸背上的纯线条钢印标志（加大 75% 至 63×63，左上衣服微右移、右下奖杯微左移，配色暖褐）
            Vector2 stampPos = placement == BootDogEarGraphic.CornerPlacement.TopLeft
                ? new Vector2(141f, -131f)
                : new Vector2(-135f, 138f);

            Image stampHiImg = null;
            Image stampImg = null;
            if (flapStampSprite != null)
            {
                stampHiImg = CreateImageChild(flapGo.transform, "StampHighlight", new Color(1f, 0.985f, 0.945f, 0.88f), flapStampSprite);
                stampHiImg.raycastTarget = false;
                stampHiImg.preserveAspect = true;
                stampHiImg.rectTransform.anchorMin = cornerVec;
                stampHiImg.rectTransform.anchorMax = cornerVec;
                stampHiImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                stampHiImg.rectTransform.anchoredPosition = stampPos + new Vector2(1.4f, -1.4f);
                stampHiImg.rectTransform.sizeDelta = new Vector2(63f, 63f);

                stampImg = CreateImageChild(flapGo.transform, "StampIcon", new Color(0.46f, 0.30f, 0.16f, 0.52f), flapStampSprite);
                stampImg.raycastTarget = false;
                stampImg.preserveAspect = true;
                stampImg.rectTransform.anchorMin = cornerVec;
                stampImg.rectTransform.anchorMax = cornerVec;
                stampImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                stampImg.rectTransform.anchoredPosition = stampPos;
                stampImg.rectTransform.sizeDelta = new Vector2(63f, 63f);
            }

            // 悬停时紧贴钢印图案正下方淡入「装扮」/「图鉴」
            var hintGo = new GameObject("HintLabel", typeof(RectTransform), typeof(CanvasGroup));
            hintGo.transform.SetParent(flapGo.transform, false);
            var hintRt = hintGo.GetComponent<RectTransform>();
            hintRt.anchorMin = cornerVec;
            hintRt.anchorMax = cornerVec;
            hintRt.pivot = new Vector2(0.5f, 0.5f);
            hintRt.sizeDelta = new Vector2(76f, 22f);
            hintRt.anchoredPosition = stampPos + new Vector2(0f, -31f);
            var hintGroup = hintGo.GetComponent<CanvasGroup>();
            hintGroup.alpha = alwaysShowHint ? 0.88f : 0f;
            hintGroup.blocksRaycasts = false;
            var hintTxt = CreateTmpChild(hintGo.transform, "Text", hintLabel, boldFont, 13.5f, labelColor, TextAlignmentOptions.Center);
            hintTxt.characterSpacing = 6f;
            StretchFull(hintTxt.rectTransform);

            var view = root.GetComponent<BootCornerFoldView>();
            var so = new SerializedObject(view);
            AssignObject(so, "button", btn);
            AssignObject(so, "foldScaler", scalerRt);
            AssignObject(so, "dogEarGraphic", underGraphic);
            AssignObject(so, "peekMascot", mascotRt);
            AssignObject(so, "peekMascotGroup", mascotGroup);
            AssignObject(so, "hintLabelGroup", hintGroup);
            AssignObject(so, "hintLabelText", hintTxt);
            AssignObject(so, "stampIconImage", stampImg);
            AssignObject(so, "stampHighlightImage", stampHiImg);
            AssignObject(so, "versionText", null);
            so.FindProperty("alwaysShowHint").boolValue = alwaysShowHint;
            so.FindProperty("mascotBaseRotDeg").floatValue = mascotBaseRotDeg;
            so.FindProperty("mascotHiddenOffset").vector2Value = placement == BootDogEarGraphic.CornerPlacement.TopLeft
                ? new Vector2(-52f, 52f)
                : new Vector2(52f, -52f);
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveAndDestroyTemp(root, prefabPath);
        }

        private static GameObject UpsertCodexEntryCardPrefab(TMP_FontAsset boldFont, TMP_FontAsset regularFont, BootMenuThemeConfig theme)
        {
            var root = new GameObject("CodexEntryCard", typeof(RectTransform), typeof(Image), typeof(Button), typeof(CodexEntryCardView));
            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(340f, 108f);

            var bg = root.GetComponent<Image>();
            bg.color = new Color(0.953f, 0.941f, 0.906f, 0.95f);

            var bar = CreateImageChild(root.transform, "AccentBar", theme.factionBlue, null);
            bar.raycastTarget = false;
            bar.rectTransform.anchorMin = new Vector2(0f, 0f);
            bar.rectTransform.anchorMax = new Vector2(0f, 1f);
            bar.rectTransform.pivot = new Vector2(0f, 0.5f);
            bar.rectTransform.sizeDelta = new Vector2(7f, 0f);

            var badge = CreateTmpChild(root.transform, "StatusBadge", "已解锁", boldFont, 12f, theme.factionBlue, TextAlignmentOptions.TopRight);
            badge.rectTransform.anchorMin = new Vector2(0.65f, 1f);
            badge.rectTransform.anchorMax = new Vector2(1f, 1f);
            badge.rectTransform.pivot = new Vector2(1f, 1f);
            badge.rectTransform.anchoredPosition = new Vector2(-12f, -10f);
            badge.rectTransform.sizeDelta = new Vector2(0f, 20f);

            var title = CreateTmpChild(root.transform, "Title", "条目标题", boldFont, 18f, theme.inkPrimary, TextAlignmentOptions.TopLeft);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(0.72f, 1f);
            title.rectTransform.pivot = new Vector2(0f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(18f, -10f);
            title.rectTransform.sizeDelta = new Vector2(0f, 24f);

            var subtitle = CreateTmpChild(root.transform, "Subtitle", "副标题", regularFont, 12f, theme.inkSecondary, TextAlignmentOptions.TopLeft);
            subtitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            subtitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            subtitle.rectTransform.pivot = new Vector2(0f, 1f);
            subtitle.rectTransform.anchoredPosition = new Vector2(18f, -38f);
            subtitle.rectTransform.sizeDelta = new Vector2(-30f, 18f);

            var desc = CreateTmpChild(root.transform, "Description", "条目简介。", regularFont, 13f, new Color(0.122f, 0.133f, 0.157f, 0.78f), TextAlignmentOptions.TopLeft);
            desc.enableWordWrapping = true;
            desc.overflowMode = TextOverflowModes.Ellipsis;
            desc.rectTransform.anchorMin = Vector2.zero;
            desc.rectTransform.anchorMax = Vector2.one;
            desc.rectTransform.offsetMin = new Vector2(18f, 8f);
            desc.rectTransform.offsetMax = new Vector2(-12f, -58f);

            var view = root.GetComponent<CodexEntryCardView>();
            var so = new SerializedObject(view);
            AssignObject(so, "selectButton", root.GetComponent<Button>());
            AssignObject(so, "cardBackground", bg);
            AssignObject(so, "accentBar", bar);
            AssignObject(so, "titleText", title);
            AssignObject(so, "subtitleText", subtitle);
            AssignObject(so, "descriptionText", desc);
            AssignObject(so, "statusBadgeText", badge);
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveAndDestroyTemp(root, CodexEntryCardPrefabPath);
        }

        private static GameObject UpsertCodexPanelPrefab(TMP_FontAsset boldFont, TMP_FontAsset regularFont, BootMenuThemeConfig theme, GameObject cardPrefab)
        {
            var root = new GameObject("CodexPanel", typeof(RectTransform), typeof(CodexUI));
            StretchFull(root.GetComponent<RectTransform>());

            var bg = CreateImageChild(root.transform, "HalftoneBackdrop", theme.factionBlue, null);
            if (theme.halftoneCodexMaterial != null) bg.material = theme.halftoneCodexMaterial;
            StretchFull(bg.rectTransform);

            var stageGo = new GameObject("CodexStageBox", typeof(RectTransform), typeof(BootProportionalStageFitter));
            stageGo.transform.SetParent(root.transform, false);
            stageGo.GetComponent<BootProportionalStageFitter>().Configure(BootProportionalStageFitter.FitMode.StageBox, new Vector2(1600f, 900f), 0.55f, 2f);

            var header = CreateTmpChild(stageGo.transform, "HeaderTitle", "成就与图鉴", boldFont, 38f, theme.inkOnDarkAccent, TextAlignmentOptions.MidlineLeft);
            header.rectTransform.anchorMin = new Vector2(0f, 1f);
            header.rectTransform.anchorMax = new Vector2(0f, 1f);
            header.rectTransform.pivot = new Vector2(0f, 1f);
            header.rectTransform.anchoredPosition = new Vector2(210f, -48f);
            header.rectTransform.sizeDelta = new Vector2(420f, 52f);

            var summary = CreateTmpChild(stageGo.transform, "SummaryText", "成就进度：0 / 11", regularFont, 15f, new Color(1f, 0.992f, 0.973f, 0.82f), TextAlignmentOptions.MidlineRight);
            summary.rectTransform.anchorMin = new Vector2(1f, 1f);
            summary.rectTransform.anchorMax = new Vector2(1f, 1f);
            summary.rectTransform.pivot = new Vector2(1f, 1f);
            summary.rectTransform.anchoredPosition = new Vector2(-120f, -58f);
            summary.rectTransform.sizeDelta = new Vector2(360f, 36f);

            string[] tabTitles = { "成就记录", "装扮图鉴", "场景陷阱", "地图图鉴" };
            var tabButtons = new Button[4];
            var tabBgs = new Image[4];
            var tabLabels = new TMP_Text[4];

            var tabRow = new GameObject("TabRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            tabRow.transform.SetParent(stageGo.transform, false);
            var tabRowRt = tabRow.GetComponent<RectTransform>();
            tabRowRt.anchorMin = new Vector2(0f, 1f);
            tabRowRt.anchorMax = new Vector2(0f, 1f);
            tabRowRt.pivot = new Vector2(0f, 1f);
            tabRowRt.anchoredPosition = new Vector2(210f, -118f);
            tabRowRt.sizeDelta = new Vector2(680f, 44f);
            var hlg = tabRow.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            for (int i = 0; i < 4; i++)
            {
                tabButtons[i] = CreateButtonChild(tabRow.transform, "Tab_" + i, tabTitles[i], boldFont, 15f, theme.paperBackground, theme.factionBlue, out tabBgs[i], out tabLabels[i]);
            }

            var scrollGo = new GameObject("LeftGridScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
            scrollGo.transform.SetParent(stageGo.transform, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0f, 0f);
            scrollRt.anchorMax = new Vector2(0f, 1f);
            scrollRt.pivot = new Vector2(0f, 0.5f);
            scrollRt.offsetMin = new Vector2(120f, 56f);
            scrollRt.offsetMax = new Vector2(880f, -184f);
            scrollGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.08f);

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            var contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;

            var grid = contentGo.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(354f, 108f);
            grid.spacing = new Vector2(14f, 14f);
            grid.padding = new RectOffset(14, 14, 14, 14);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;

            contentGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scrollRect = scrollGo.GetComponent<ScrollRect>();
            scrollRect.viewport = scrollRt;
            scrollRect.content = contentRt;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 28f;

            var detailCard = CreateImageChild(stageGo.transform, "RightDetailCard", new Color(0.937f, 0.925f, 0.886f, 0.97f), null);
            detailCard.rectTransform.anchorMin = new Vector2(0f, 0f);
            detailCard.rectTransform.anchorMax = new Vector2(1f, 1f);
            detailCard.rectTransform.offsetMin = new Vector2(912f, 56f);
            detailCard.rectTransform.offsetMax = new Vector2(-120f, -184f);

            var dTag = CreateTmpChild(detailCard.transform, "DetailTag", "ACHIEVEMENT · 成就记录", boldFont, 12.5f, theme.factionBlue, TextAlignmentOptions.TopLeft);
            dTag.rectTransform.anchorMin = new Vector2(0f, 1f);
            dTag.rectTransform.anchorMax = new Vector2(1f, 1f);
            dTag.rectTransform.pivot = new Vector2(0f, 1f);
            dTag.rectTransform.anchoredPosition = new Vector2(30f, -28f);
            dTag.rectTransform.sizeDelta = new Vector2(-60f, 22f);

            var dTitle = CreateTmpChild(detailCard.transform, "DetailTitle", "请选择左侧条目", boldFont, 28f, theme.inkPrimary, TextAlignmentOptions.TopLeft);
            dTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            dTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            dTitle.rectTransform.pivot = new Vector2(0f, 1f);
            dTitle.rectTransform.anchoredPosition = new Vector2(30f, -58f);
            dTitle.rectTransform.sizeDelta = new Vector2(-60f, 44f);

            var dDesc = CreateTmpChild(detailCard.transform, "DetailDesc", "点击左侧任意图鉴或成就卡片查看详细说明。", regularFont, 16f, new Color(0.122f, 0.133f, 0.157f, 0.84f), TextAlignmentOptions.TopLeft);
            dDesc.enableWordWrapping = true;
            dDesc.rectTransform.anchorMin = new Vector2(0f, 0.35f);
            dDesc.rectTransform.anchorMax = new Vector2(1f, 1f);
            dDesc.rectTransform.offsetMin = new Vector2(30f, 12f);
            dDesc.rectTransform.offsetMax = new Vector2(-30f, -116f);

            var dStats = CreateTmpChild(detailCard.transform, "DetailStats", string.Empty, regularFont, 14f, theme.inkSecondary, TextAlignmentOptions.TopLeft);
            dStats.enableWordWrapping = true;
            dStats.rectTransform.anchorMin = new Vector2(0f, 0f);
            dStats.rectTransform.anchorMax = new Vector2(1f, 0.34f);
            dStats.rectTransform.offsetMin = new Vector2(30f, 24f);
            dStats.rectTransform.offsetMax = new Vector2(-30f, -10f);

            var returnFoldObj = CreateInlineReturnDogEar(root.transform, BootDogEarGraphic.CornerPlacement.TopLeft, theme.paperBackground, theme.inkPrimary, boldFont);

            var codexUi = root.GetComponent<CodexUI>();
            var so = new SerializedObject(codexUi);
            AssignObject(so, "panel", root);
            AssignObject(so, "halftoneBackground", bg);
            AssignObject(so, "headerTitleText", header);
            AssignObject(so, "summaryText", summary);
            AssignObject(so, "contentRoot", contentGo.transform);
            AssignObject(so, "cardPrefab", cardPrefab.GetComponent<CodexEntryCardView>());
            AssignObject(so, "detailTagText", dTag);
            AssignObject(so, "detailTitleText", dTitle);
            AssignObject(so, "detailDescText", dDesc);
            AssignObject(so, "detailStatsText", dStats);
            AssignObject(so, "returnCornerFold", returnFoldObj);
            AssignArray(so, "tabButtons", tabButtons);
            AssignArray(so, "tabBackgrounds", tabBgs);
            AssignArray(so, "tabLabels", tabLabels);
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveAndDestroyTemp(root, CodexPanelPrefabPath);
        }

        private static BootCornerFoldView CreateInlineReturnDogEar(
            Transform parent,
            BootDogEarGraphic.CornerPlacement placement,
            Color paperColor,
            Color inkColor,
            TMP_FontAsset boldFont)
        {
            var go = new GameObject("ReturnCornerFold", typeof(RectTransform), typeof(BootProportionalStageFitter), typeof(BootCornerFoldView));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Vector2 cornerVec = placement == BootDogEarGraphic.CornerPlacement.TopLeft ? new Vector2(0f, 1f) : new Vector2(1f, 0f);
            rt.anchorMin = cornerVec;
            rt.anchorMax = cornerVec;
            rt.pivot = cornerVec;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(182f, 182f);
            go.GetComponent<BootProportionalStageFitter>().Configure(BootProportionalStageFitter.FitMode.CornerProportional, new Vector2(1600f, 900f), 0.70f, 1.35f);

            var scaler = new GameObject("FoldScaler", typeof(RectTransform));
            scaler.transform.SetParent(go.transform, false);
            var scalerRt = scaler.GetComponent<RectTransform>();
            StretchFull(scalerRt);
            scalerRt.pivot = cornerVec;

            var dogEarGo = new GameObject("DogEarGraphic", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootDogEarGraphic), typeof(Button));
            dogEarGo.transform.SetParent(scaler.transform, false);
            var dogEar = dogEarGo.GetComponent<BootDogEarGraphic>();
            dogEar.Configure(placement, paperColor, Color.clear, false, 0.72f, BootDogEarGraphic.RenderLayerMode.Combined);
            StretchFull(dogEar.rectTransform);
            var btn = dogEarGo.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = dogEar;

            var hintGo = new GameObject("HintLabel", typeof(RectTransform), typeof(CanvasGroup));
            hintGo.transform.SetParent(scaler.transform, false);
            var hintRt = hintGo.GetComponent<RectTransform>();
            hintRt.anchorMin = cornerVec;
            hintRt.anchorMax = cornerVec;
            hintRt.pivot = new Vector2(0.5f, 0.5f);
            hintRt.sizeDelta = new Vector2(78f, 28f);
            hintRt.anchoredPosition = placement == BootDogEarGraphic.CornerPlacement.TopLeft
                ? new Vector2(44f, -42f)
                : new Vector2(-44f, 42f);
            var hintTxt = CreateTmpChild(hintGo.transform, "Text", "返回", boldFont, 15f, inkColor, TextAlignmentOptions.Center);
            StretchFull(hintTxt.rectTransform);

            var view = go.GetComponent<BootCornerFoldView>();
            var so = new SerializedObject(view);
            AssignObject(so, "button", btn);
            AssignObject(so, "foldScaler", scalerRt);
            AssignObject(so, "dogEarGraphic", dogEar);
            AssignObject(so, "hintLabelGroup", hintGo.GetComponent<CanvasGroup>());
            AssignObject(so, "hintLabelText", hintTxt);
            so.FindProperty("alwaysShowHint").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static void UpdateStartPanelPrefab(
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            BootMenuThemeConfig theme,
            GameObject orbitApparatusPrefab,
            GameObject modeTogglePrefab)
        {
            if (!File.Exists(StartPanelPath)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(StartPanelPath);
            try
            {
                var rootImg = root.GetComponent<Image>();
                if (rootImg != null) rootImg.color = new Color(1f, 1f, 1f, 0f);

                Transform titleTr = root.transform.Find("Title");
                Transform startBtnTr = root.transform.Find("StartButton");
                Transform replayBtnTr = root.transform.Find("ReplayButton");
                Transform settingsBtnTr = root.transform.Find("SettingsButton");
                Transform quitBtnTr = root.transform.Find("QuitButton");

                Transform oldStage = root.transform.Find("StageBox");
                if (oldStage != null)
                {
                    if (titleTr == null) titleTr = FindDeepChild(oldStage, "Title");
                    if (startBtnTr == null) startBtnTr = FindDeepChild(oldStage, "StartButton");
                    if (settingsBtnTr == null) settingsBtnTr = FindDeepChild(oldStage, "SettingsButton");
                    if (quitBtnTr == null) quitBtnTr = FindDeepChild(oldStage, "QuitButton");

                    if (titleTr != null) titleTr.SetParent(root.transform, false);
                    if (startBtnTr != null) startBtnTr.SetParent(root.transform, false);
                    if (settingsBtnTr != null) settingsBtnTr.SetParent(root.transform, false);
                    if (quitBtnTr != null) quitBtnTr.SetParent(root.transform, false);

                    UnityEngine.Object.DestroyImmediate(oldStage.gameObject);
                }

                DestroyChildIfFound(root.transform, "BootOrbitApparatus");
                DestroyChildIfFound(root.transform, "BootStartModeToggle");

                SetChildActiveIfFound(root.transform, "WardrobeButton", false);
                SetChildActiveIfFound(root.transform, "LanRoomButton", false);
                SetChildActiveIfFound(root.transform, "LanButton", false);

                // 逻辑参考尺寸设为 1280×720（比 1600×900 整体精准放大 25%，同时保持充裕双核间距）
                var stageGo = new GameObject("StageBox", typeof(RectTransform), typeof(BootProportionalStageFitter));
                stageGo.transform.SetParent(root.transform, false);
                stageGo.transform.SetAsFirstSibling();
                stageGo.GetComponent<BootProportionalStageFitter>().Configure(
                    BootProportionalStageFitter.FitMode.StageBox,
                    new Vector2(1280f, 720f),
                    0.55f,
                    2.5f);

                // ===== 0. 局部金币处纸面抢币沙盘（在 1280×720 下视觉放大 25%，独立子 Canvas 隔离右侧静态菜单）=====
                var sandboardGo = new GameObject("CoinSandboardZone", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootSandboardBackgroundView));
                sandboardGo.transform.SetParent(stageGo.transform, false);
                EnsureSubCanvas(sandboardGo, false, false);
                var sandRt = sandboardGo.GetComponent<RectTransform>();
                sandRt.anchorMin = new Vector2(0.5f, 0.5f);
                sandRt.anchorMax = new Vector2(0.5f, 0.5f);
                sandRt.anchoredPosition = new Vector2(-216f, -42f);
                sandRt.sizeDelta = new Vector2(738f, 480f);
                sandboardGo.GetComponent<BootSandboardBackgroundView>().raycastTarget = false;

                // ===== 1. 顶部皇冠区（标题：一串金币 / EACH ONE COIN）=====
                var crownHeader = new GameObject("CrownHeader", typeof(RectTransform));
                crownHeader.transform.SetParent(stageGo.transform, false);
                var crownRt = crownHeader.GetComponent<RectTransform>();
                crownRt.anchorMin = new Vector2(0.5f, 0.5f);
                crownRt.anchorMax = new Vector2(0.5f, 0.5f);
                crownRt.anchoredPosition = new Vector2(0f, 246f);
                crownRt.sizeDelta = new Vector2(460f, 108f);

                if (titleTr != null)
                {
                    titleTr.SetParent(crownHeader.transform, false);
                    var trt = titleTr as RectTransform;
                    trt.anchorMin = new Vector2(0.5f, 0.5f);
                    trt.anchorMax = new Vector2(0.5f, 0.5f);
                    trt.anchoredPosition = new Vector2(0f, 14f);
                    trt.sizeDelta = new Vector2(380f, 72f);
                    var tmp = titleTr.GetComponent<TMP_Text>();
                    if (tmp != null)
                    {
                        tmp.text = "一串金币";
                        tmp.fontSize = 56f;
                        tmp.fontStyle = FontStyles.Normal; // 严禁叠加合成 Bold
                        tmp.characterSpacing = 12f;
                        tmp.alignment = TextAlignmentOptions.Center;
                        tmp.color = theme.inkPrimary;
                        if (boldFont != null) tmp.font = boldFont;
                    }
                }

                var titleDot = CreateImageChild(crownHeader.transform, "TitleGoldDot", theme.factionGold, null);
                titleDot.raycastTarget = false;
                titleDot.rectTransform.anchoredPosition = new Vector2(-152f, 27f);
                titleDot.rectTransform.sizeDelta = new Vector2(9.5f, 9.5f);

                var titleSlash = CreateImageChild(crownHeader.transform, "TitleVermilionSlash", theme.factionRed, null);
                titleSlash.raycastTarget = false;
                titleSlash.rectTransform.anchoredPosition = new Vector2(160f, -2f);
                titleSlash.rectTransform.sizeDelta = new Vector2(28f, 4f);
                titleSlash.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 24f);

                var subTitle = CreateTmpChild(crownHeader.transform, "Subtitle", "EACH ONE COIN", regularFont, 11.5f, new Color(0.122f, 0.133f, 0.157f, 0.56f), TextAlignmentOptions.Center);
                subTitle.characterSpacing = 36f;
                subTitle.rectTransform.anchoredPosition = new Vector2(0f, -34f);
                subTitle.rectTransform.sizeDelta = new Vector2(360f, 22f);

                // ===== 2. 左核：纯净金属金币 + 560×560 绕圈星轨 + 4 枚四色阵营菱形 =====
                if (orbitApparatusPrefab != null)
                {
                    var orbitInst = (GameObject)PrefabUtility.InstantiatePrefab(orbitApparatusPrefab, stageGo.transform);
                    orbitInst.name = "BootOrbitApparatus";
                    var ort = orbitInst.GetComponent<RectTransform>();
                    ort.anchorMin = new Vector2(0.5f, 0.5f);
                    ort.anchorMax = new Vector2(0.5f, 0.5f);
                    ort.anchoredPosition = new Vector2(-216f, -38f);
                }

                // ===== 3. 右核：六边形开始游戏主按钮（含上下折线与点装饰）+ 右上模式胶囊 + 3 项无边框竖排菜单 =====
                var menuColumn = new GameObject("MenuColumn", typeof(RectTransform));
                menuColumn.transform.SetParent(stageGo.transform, false);
                var colRt = menuColumn.GetComponent<RectTransform>();
                colRt.anchorMin = new Vector2(0.5f, 0.5f);
                colRt.anchorMax = new Vector2(0.5f, 0.5f);
                colRt.anchoredPosition = new Vector2(236f, -38f);
                colRt.sizeDelta = new Vector2(280f, 320f);

                // 上装饰条（左折线 + 朱红圆点 + 右短线）
                var topOrnGo = new GameObject("StartOrnamentTop", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootStartOrnamentGraphic));
                topOrnGo.transform.SetParent(menuColumn.transform, false);
                var topOrnRt = topOrnGo.GetComponent<RectTransform>();
                topOrnRt.anchorMin = new Vector2(0f, 1f);
                topOrnRt.anchorMax = new Vector2(0f, 1f);
                topOrnRt.pivot = new Vector2(0f, 1f);
                topOrnRt.anchoredPosition = new Vector2(0f, -15f);
                topOrnRt.sizeDelta = new Vector2(256f, 10f);
                topOrnGo.GetComponent<BootStartOrnamentGraphic>().Configure(BootStartOrnamentGraphic.Placement.Top);

                Image startBtnImg = null;
                if (startBtnTr != null)
                {
                    startBtnTr.SetParent(menuColumn.transform, false);
                    var srt = startBtnTr as RectTransform;
                    srt.anchorMin = new Vector2(0f, 1f);
                    srt.anchorMax = new Vector2(0f, 1f);
                    srt.pivot = new Vector2(0f, 1f);
                    srt.anchoredPosition = new Vector2(0f, -26f);
                    srt.sizeDelta = new Vector2(256f, 52f);

                    startBtnImg = startBtnTr.GetComponent<Image>();
                    if (startBtnImg != null)
                    {
                        if (theme.startButtonSprite != null) startBtnImg.sprite = theme.startButtonSprite;
                        startBtnImg.color = new Color(0.84f, 0.21f, 0.28f, 1f);
                    }

                    ClearChildren(startBtnTr);
                    var zh = CreateTmpChild(startBtnTr, "ZhLabel", "开始游戏", boldFont, 18f, theme.inkOnDarkAccent, TextAlignmentOptions.MidlineRight);
                    zh.characterSpacing = 14f;
                    zh.enableWordWrapping = false;
                    zh.rectTransform.anchorMin = new Vector2(0f, 0f);
                    zh.rectTransform.anchorMax = new Vector2(0.62f, 1f);
                    zh.rectTransform.offsetMin = Vector2.zero;
                    zh.rectTransform.offsetMax = new Vector2(-4f, 0f);

                    var en = CreateTmpChild(startBtnTr, "EnLabel", "START", regularFont, 10f, new Color(1f, 0.992f, 0.973f, 0.80f), TextAlignmentOptions.MidlineLeft);
                    en.characterSpacing = 18f;
                    en.enableWordWrapping = false;
                    en.rectTransform.anchorMin = new Vector2(0.62f, 0f);
                    en.rectTransform.anchorMax = new Vector2(1f, 1f);
                    en.rectTransform.offsetMin = new Vector2(6f, 0f);
                    en.rectTransform.offsetMax = Vector2.zero;

                    var fx = startBtnTr.GetComponent<BootMenuItemEffectView>() ?? startBtnTr.gameObject.AddComponent<BootMenuItemEffectView>();
                    var fxSo = new SerializedObject(fx);
                    fxSo.FindProperty("isStartButton").boolValue = true;
                    fxSo.FindProperty("hoverAction").enumValueIndex = (int)BootHoverAction.StartSolo;
                    AssignObject(fxSo, "animRoot", srt);
                    fxSo.ApplyModifiedPropertiesWithoutUndo();
                }

                // 下装饰条（左折线 + 暖金 45° 小菱形 + 右折线）
                var botOrnGo = new GameObject("StartOrnamentBot", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootStartOrnamentGraphic));
                botOrnGo.transform.SetParent(menuColumn.transform, false);
                var botOrnRt = botOrnGo.GetComponent<RectTransform>();
                botOrnRt.anchorMin = new Vector2(0f, 1f);
                botOrnRt.anchorMax = new Vector2(0f, 1f);
                botOrnRt.pivot = new Vector2(0f, 1f);
                botOrnRt.anchoredPosition = new Vector2(0f, -80f);
                botOrnRt.sizeDelta = new Vector2(256f, 10f);
                botOrnGo.GetComponent<BootStartOrnamentGraphic>().Configure(BootStartOrnamentGraphic.Placement.Bottom);

                if (modeTogglePrefab != null)
                {
                    var toggleInst = (GameObject)PrefabUtility.InstantiatePrefab(modeTogglePrefab, menuColumn.transform);
                    toggleInst.name = "BootStartModeToggle";
                    var trt = toggleInst.GetComponent<RectTransform>();
                    trt.anchorMin = new Vector2(0f, 1f);
                    trt.anchorMax = new Vector2(0f, 1f);
                    trt.pivot = new Vector2(1f, 1f);
                    trt.anchoredPosition = new Vector2(250f, -6f);
                    var toggleView = toggleInst.GetComponent<BootStartModeToggleView>();
                    if (toggleView != null && startBtnImg != null)
                    {
                        var tso = new SerializedObject(toggleView);
                        AssignObject(tso, "startButtonBackground", startBtnImg);
                        tso.ApplyModifiedPropertiesWithoutUndo();
                    }
                }

                var replaySlot = new GameObject("ReplaySlot", typeof(RectTransform));
                replaySlot.transform.SetParent(menuColumn.transform, false);
                var replaySlotRt = replaySlot.GetComponent<RectTransform>();
                replaySlotRt.anchorMin = new Vector2(0f, 1f);
                replaySlotRt.anchorMax = new Vector2(0f, 1f);
                replaySlotRt.pivot = new Vector2(0f, 1f);
                replaySlotRt.anchoredPosition = new Vector2(0f, -118f);
                replaySlotRt.sizeDelta = new Vector2(240f, 36f);

                if (replayBtnTr != null)
                {
                    replayBtnTr.SetParent(root.transform, false);
                    StyleBorderlessMenuItem(replayBtnTr, "录像", "REPLAY", BootHoverAction.Replay, boldFont, regularFont);
                    var rrt = replayBtnTr as RectTransform;
                    rrt.pivot = new Vector2(0f, 1f);
                    var follower = replayBtnTr.GetComponent<BootAnchorFollower>() ?? replayBtnTr.gameObject.AddComponent<BootAnchorFollower>();
                    var fso = new SerializedObject(follower);
                    AssignObject(fso, "targetSlot", replaySlotRt);
                    fso.ApplyModifiedPropertiesWithoutUndo();
                }

                if (settingsBtnTr != null)
                {
                    settingsBtnTr.SetParent(menuColumn.transform, false);
                    var srt = settingsBtnTr as RectTransform;
                    srt.anchorMin = new Vector2(0f, 1f);
                    srt.anchorMax = new Vector2(0f, 1f);
                    srt.pivot = new Vector2(0f, 1f);
                    srt.anchoredPosition = new Vector2(0f, -168f);
                    srt.sizeDelta = new Vector2(240f, 36f);
                    StyleBorderlessMenuItem(settingsBtnTr, "设置", "SETTINGS", BootHoverAction.Settings, boldFont, regularFont);
                }

                if (quitBtnTr != null)
                {
                    quitBtnTr.SetParent(menuColumn.transform, false);
                    var qrt = quitBtnTr as RectTransform;
                    qrt.anchorMin = new Vector2(0f, 1f);
                    qrt.anchorMax = new Vector2(0f, 1f);
                    qrt.pivot = new Vector2(0f, 1f);
                    qrt.anchoredPosition = new Vector2(0f, -228f);
                    qrt.sizeDelta = new Vector2(240f, 36f);
                    StyleBorderlessMenuItem(quitBtnTr, "退出游戏", "EXIT", BootHoverAction.Quit, boldFont, regularFont);
                }

                PrefabUtility.SaveAsPrefabAsset(root, StartPanelPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void StyleBorderlessMenuItem(Transform btnTr, string zhText, string enText, BootHoverAction action, TMP_FontAsset boldFont, TMP_FontAsset regularFont)
        {
            var img = btnTr.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = null;
                img.color = new Color(1f, 1f, 1f, 0f);
            }

            var btn = btnTr.GetComponent<Button>();
            if (btn != null) btn.transition = Selectable.Transition.None;

            ClearChildren(btnTr);

            var dot = CreateImageChild(btnTr, "NavDot", new Color(0.122f, 0.133f, 0.157f, 0.52f), null);
            dot.raycastTarget = false;
            dot.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            dot.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            dot.rectTransform.anchoredPosition = new Vector2(5f, 0f);
            dot.rectTransform.sizeDelta = new Vector2(5f, 5f);

            var dash = CreateImageChild(btnTr, "NavDash", new Color(0.122f, 0.133f, 0.157f, 0.44f), null);
            dash.raycastTarget = false;
            dash.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            dash.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            dash.rectTransform.pivot = new Vector2(0f, 0.5f);
            dash.rectTransform.anchoredPosition = new Vector2(14f, 0f);
            dash.rectTransform.sizeDelta = new Vector2(14f, 1.5f);

            var pair = new GameObject("TextPair", typeof(RectTransform));
            pair.transform.SetParent(btnTr, false);
            var pairRt = pair.GetComponent<RectTransform>();
            pairRt.anchorMin = new Vector2(0f, 0f);
            pairRt.anchorMax = new Vector2(1f, 1f);
            pairRt.offsetMin = new Vector2(40f, 0f);
            pairRt.offsetMax = Vector2.zero;

            var zh = CreateTmpChild(pair.transform, "ZhLabel", zhText, boldFont, 17f, new Color(0.122f, 0.133f, 0.157f, 0.84f), TextAlignmentOptions.MidlineLeft);
            zh.characterSpacing = 6f;
            zh.enableWordWrapping = false;
            zh.rectTransform.anchorMin = new Vector2(0f, 0f);
            zh.rectTransform.anchorMax = new Vector2(0f, 1f);
            zh.rectTransform.pivot = new Vector2(0f, 0.5f);
            zh.rectTransform.anchoredPosition = Vector2.zero;
            zh.rectTransform.sizeDelta = new Vector2(92f, 0f);

            var en = CreateTmpChild(pair.transform, "EnLabel", enText, regularFont, 10f, new Color(0.122f, 0.133f, 0.157f, 0.48f), TextAlignmentOptions.MidlineLeft);
            en.characterSpacing = 16f;
            en.enableWordWrapping = false;
            en.rectTransform.anchorMin = new Vector2(0f, 0f);
            en.rectTransform.anchorMax = new Vector2(1f, 1f);
            en.rectTransform.offsetMin = new Vector2(zhText.Length >= 4 ? 92f : 56f, -1f);
            en.rectTransform.offsetMax = Vector2.zero;

            var fx = btnTr.GetComponent<BootMenuItemEffectView>() ?? btnTr.gameObject.AddComponent<BootMenuItemEffectView>();
            var fxSo = new SerializedObject(fx);
            fxSo.FindProperty("isStartButton").boolValue = false;
            fxSo.FindProperty("hoverAction").enumValueIndex = (int)action;
            AssignObject(fxSo, "animRoot", btnTr as RectTransform);
            AssignObject(fxSo, "navDot", dot.rectTransform);
            AssignObject(fxSo, "navDotImage", dot);
            AssignObject(fxSo, "navDash", dash.rectTransform);
            AssignObject(fxSo, "navDashImage", dash);
            AssignObject(fxSo, "textPairRoot", pairRt);
            AssignObject(fxSo, "zhLabel", zh);
            AssignObject(fxSo, "enLabel", en);
            fxSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void UpdateWardrobePanelPrefab(TMP_FontAsset boldFont, TMP_FontAsset regularFont, BootMenuThemeConfig theme)
        {
            if (!File.Exists(WardrobePanelPath)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(WardrobePanelPath);
            try
            {
                var rootImg = root.GetComponent<Image>();
                if (rootImg != null) rootImg.color = new Color(1f, 1f, 1f, 0f);

                DestroyChildIfFound(root.transform, "HalftoneBackdrop");
                var backdrop = CreateImageChild(root.transform, "HalftoneBackdrop", theme.factionRed, null);
                backdrop.raycastTarget = false;
                if (theme.halftoneWardrobeMaterial != null) backdrop.material = theme.halftoneWardrobeMaterial;
                StretchFull(backdrop.rectTransform);
                backdrop.transform.SetAsFirstSibling();

                // 同步换装面板全部 TMP 文本为思源黑体且禁用合成 Bold
                if (regularFont != null)
                {
                    var allTexts = root.GetComponentsInChildren<TMP_Text>(true);
                    for (int i = 0; i < allTexts.Length; i++)
                    {
                        if (allTexts[i] == null) continue;
                        bool isHeading = allTexts[i].fontSize >= 26f;
                        allTexts[i].font = isHeading && boldFont != null ? boldFont : regularFont;
                        allTexts[i].fontStyle = FontStyles.Normal;
                    }
                }

                DestroyChildIfFound(root.transform, "ReturnCornerFold");
                CreateInlineReturnDogEar(root.transform, BootDogEarGraphic.CornerPlacement.BottomRight, theme.paperBackground, theme.inkPrimary, boldFont);

                PrefabUtility.SaveAsPrefabAsset(root, WardrobePanelPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WireBootScene(
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            BootMenuThemeConfig theme,
            AchievementCatalog achievementCatalog,
            CodexCatalog codexCatalog,
            GameObject paperBackdropPrefab,
            GameObject cornerWardrobePrefab,
            GameObject cornerCodexPrefab,
            GameObject codexPanelPrefab)
        {
            var scene = EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Single);
            var bootMenu = UnityEngine.Object.FindObjectOfType<BootMenu>(true);
            if (bootMenu == null)
            {
                throw new InvalidOperationException("BootMenu not found in " + BootScenePath);
            }

            var canvas = bootMenu.GetComponentInChildren<Canvas>(true) ?? UnityEngine.Object.FindObjectOfType<Canvas>(true);
            if (canvas == null)
            {
                throw new InvalidOperationException("BootCanvas not found in " + BootScenePath);
            }
            Transform canvasTr = canvas.transform;

            DestroyChildIfFound(canvasTr, "BootPaperBackdrop");
            DestroyChildIfFound(canvasTr, "CodexPanel");
            DestroyChildIfFound(canvasTr, "BootCornerFoldsRoot");
            DestroyChildIfFound(canvasTr, "BootScreenFxOverlay");

            // Layer 0: BootPaperBackdrop
            GameObject backdropInst = (GameObject)PrefabUtility.InstantiatePrefab(paperBackdropPrefab, canvasTr);
            backdropInst.name = "BootPaperBackdrop";
            backdropInst.transform.SetAsFirstSibling();

            // Layer 2: CodexPanel（EditMode 隐藏）
            GameObject codexInst = (GameObject)PrefabUtility.InstantiatePrefab(codexPanelPrefab, canvasTr);
            codexInst.name = "CodexPanel";
            codexInst.SetActive(false);

            // Layer 3: Corner Folds + 左下角版本号（SafeArea）
            var cornerRootGo = new GameObject("BootCornerFoldsRoot", typeof(RectTransform), typeof(BootSafeAreaFitter));
            cornerRootGo.transform.SetParent(canvasTr, false);
            StretchFull(cornerRootGo.GetComponent<RectTransform>());
            GameObject foldWardrobe = (GameObject)PrefabUtility.InstantiatePrefab(cornerWardrobePrefab, cornerRootGo.transform);
            foldWardrobe.name = "BootCornerFoldWardrobe";
            GameObject foldCodex = (GameObject)PrefabUtility.InstantiatePrefab(cornerCodexPrefab, cornerRootGo.transform);
            foldCodex.name = "BootCornerFoldCodex";

            // 左下角精致版次号印记
            var versionTxt = CreateTmpChild(cornerRootGo.transform, "BootVersionStamp", "v" + Application.version, regularFont, 13f, new Color(0.122f, 0.133f, 0.157f, 0.62f), TextAlignmentOptions.BottomLeft);
            versionTxt.characterSpacing = 6f;
            versionTxt.rectTransform.anchorMin = Vector2.zero;
            versionTxt.rectTransform.anchorMax = Vector2.zero;
            versionTxt.rectTransform.pivot = Vector2.zero;
            versionTxt.rectTransform.anchoredPosition = new Vector2(24f, 18f);
            versionTxt.rectTransform.sizeDelta = new Vector2(140f, 24f);

            // Layer 3.5: Top Screen FX Overlay（独立子 Canvas）
            var fxGo = new GameObject("BootScreenFxOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootScreenFxGraphic));
            fxGo.transform.SetParent(canvasTr, false);
            EnsureSubCanvas(fxGo, false, false);
            StretchFull(fxGo.GetComponent<RectTransform>());
            var screenFx = fxGo.GetComponent<BootScreenFxGraphic>();
            screenFx.raycastTarget = false;

            // Layer 4: PageFlip Overlay（独立子 Canvas）
            Transform flipTr = canvasTr.Find("BootPageFlipOverlay");
            if (flipTr == null)
            {
                var go = new GameObject("BootPageFlipOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootPageFlipGraphic), typeof(BootPageFlipTransition));
                go.transform.SetParent(canvasTr, false);
                StretchFull(go.GetComponent<RectTransform>());
                flipTr = go.transform;
            }
            EnsureSubCanvas(flipTr.gameObject, false, false);
            var flipGraphic = flipTr.GetComponent<BootPageFlipGraphic>();
            flipGraphic.raycastTarget = false;
            var flipTransition = flipTr.GetComponent<BootPageFlipTransition>();

            // Layer 5: Transition Gate
            Transform gateTr = canvasTr.Find("BootTransitionGateOverlay");
            if (gateTr == null)
            {
                var go = new GameObject("BootTransitionGateOverlay", typeof(RectTransform), typeof(CanvasGroup), typeof(BootTransitionGate));
                go.transform.SetParent(canvasTr, false);
                StretchFull(go.GetComponent<RectTransform>());
                var cg = go.GetComponent<CanvasGroup>();
                cg.alpha = 0f;
                cg.blocksRaycasts = false;
                cg.interactable = true;
                gateTr = go.transform;
            }
            var gate = gateTr.GetComponent<BootTransitionGate>();
            var gateSo = new SerializedObject(gate);
            AssignObject(gateSo, "inputBlocker", gateTr.GetComponent<CanvasGroup>());
            gateSo.ApplyModifiedPropertiesWithoutUndo();

            var flipSo = new SerializedObject(flipTransition);
            AssignObject(flipSo, "flipGraphic", flipGraphic);
            AssignObject(flipSo, "gate", gate);
            flipSo.ApplyModifiedPropertiesWithoutUndo();

            cornerRootGo.transform.SetAsLastSibling();
            fxGo.transform.SetAsLastSibling();
            flipTr.SetAsLastSibling();
            gateTr.SetAsLastSibling();

            string[] hiddenInMainNames =
            {
                "WardrobePanel", "CodexPanel", "SinglePlayerPanel", "LanRoomPanel",
                "ReplayPanel", "SettingsPanel", "QuitConfirmPanel",
                "KeyboardBindingsPanel", "TouchLayoutEditorPanel", "ControlPrompts"
            };
            for (int i = 0; i < hiddenInMainNames.Length; i++)
            {
                SetChildActiveIfFound(canvasTr, hiddenInMainNames[i], false);
            }
            SetChildActiveIfFound(canvasTr, "StartPanel", true);

            var startPanel = canvasTr.Find("StartPanel");
            var sandboard = startPanel != null ? startPanel.GetComponentInChildren<BootSandboardBackgroundView>(true) : null;
            var orbitView = startPanel != null ? startPanel.GetComponentInChildren<BootOrbitApparatusView>(true) : null;
            var coinWidget = startPanel != null ? startPanel.GetComponentInChildren<BootCoinWidgetView>(true) : null;
            var modeToggle = startPanel != null ? startPanel.GetComponentInChildren<BootStartModeToggleView>(true) : null;
            var dynamicExtras = backdropInst.GetComponentInChildren<BootDynamicBackdropExtrasGraphic>(true);
            var wardrobeUi = UnityEngine.Object.FindObjectOfType<WardrobeUI>(true);
            var lanRoomUi = UnityEngine.Object.FindObjectOfType<LanRoomUI>(true);

            var parallax = bootMenu.GetComponent<BootPointerParallaxController>() ?? bootMenu.gameObject.AddComponent<BootPointerParallaxController>();
            var pSo = new SerializedObject(parallax);
            AssignObject(pSo, "bgDecorationsRect", null);
            AssignObject(pSo, "dynamicExtras", dynamicExtras);
            AssignObject(pSo, "sandboardView", sandboard);
            AssignObject(pSo, "orbitApparatus", orbitView);
            AssignObject(pSo, "coinWidget", coinWidget);
            AssignObject(pSo, "screenFx", screenFx);
            pSo.ApplyModifiedPropertiesWithoutUndo();

            var navigator = bootMenu.GetComponent<BootMenuNavigator>() ?? bootMenu.gameObject.AddComponent<BootMenuNavigator>();
            var navSo = new SerializedObject(navigator);
            AssignObject(navSo, "themeConfig", theme);
            AssignObject(navSo, "achievementCatalog", achievementCatalog);
            AssignObject(navSo, "codexCatalog", codexCatalog);
            AssignObject(navSo, "bootMenu", bootMenu);
            AssignObject(navSo, "wardrobeUi", wardrobeUi);
            AssignObject(navSo, "codexUi", codexInst.GetComponent<CodexUI>());
            AssignObject(navSo, "lanRoomUi", lanRoomUi);
            AssignObject(navSo, "sandboardBackground", sandboard);
            AssignObject(navSo, "dynamicBackdropExtras", dynamicExtras);
            AssignObject(navSo, "parallaxController", parallax);
            AssignObject(navSo, "screenFx", screenFx);
            AssignObject(navSo, "orbitApparatus", orbitView);
            AssignObject(navSo, "coinWidget", coinWidget);
            AssignObject(navSo, "pageFlipTransition", flipTransition);
            AssignObject(navSo, "transitionGate", gate);
            AssignObject(navSo, "startModeToggle", modeToggle);
            AssignObject(navSo, "wardrobeCornerFold", foldWardrobe.GetComponent<BootCornerFoldView>());
            AssignObject(navSo, "codexCornerFold", foldCodex.GetComponent<BootCornerFoldView>());
            AssignObject(navSo, "versionStampObject", versionTxt.gameObject);
            navSo.ApplyModifiedPropertiesWithoutUndo();

            if (orbitView != null) orbitView.SyncDefaultVisualsOnce();
            var fitters = canvasTr.GetComponentsInChildren<BootProportionalStageFitter>(true);
            for (int i = 0; i < fitters.Length; i++) fitters[i].Apply();
            var followers = canvasTr.GetComponentsInChildren<BootAnchorFollower>(true);
            for (int i = 0; i < followers.Length; i++) followers[i].SyncNow();

            var sceneGameAudio = UnityEngine.Object.FindObjectOfType<GameAudio>(true);
            if (sceneGameAudio != null)
            {
                BootAudioSetupUtility.BindBootSceneGameAudio(sceneGameAudio, BootAudioSetupUtility.EnsureBootAudioDefinitions());
            }

            EditorUtility.SetDirty(parallax);
            EditorUtility.SetDirty(navigator);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void WireArenaSceneProgressionTracker()
        {
            if (!File.Exists(ArenaScenePath)) return;
            var scene = EditorSceneManager.OpenScene(ArenaScenePath, OpenSceneMode.Single);
            var coordinator = UnityEngine.Object.FindObjectOfType<MatchCoordinator>(true);
            if (coordinator != null && coordinator.GetComponent<MatchProgressionTracker>() == null)
            {
                coordinator.gameObject.AddComponent<MatchProgressionTracker>();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Single);
        }

        private static Transform FindDeepChild(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                var c = parent.GetChild(i);
                if (c.name == name) return c;
                var found = FindDeepChild(c, name);
                if (found != null) return found;
            }
            return null;
        }

        private static void DestroyChildIfFound(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) UnityEngine.Object.DestroyImmediate(child.gameObject);
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(parent.GetChild(i).gameObject);
            }
        }

        private static void SetChildActiveIfFound(Transform parent, string name, bool active)
        {
            Transform child = parent.Find(name);
            if (child != null) child.gameObject.SetActive(active);
        }

        private static GameObject SaveAndDestroyTemp(GameObject root, string prefabPath)
        {
            try
            {
                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static Image CreateImageChild(Transform parent, string name, Color color, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.sprite = sprite;
            return img;
        }

        private static TMP_Text CreateTmpChild(Transform parent, string name, string text, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Normal; // 始终 Normal，避免 TMP 合成假粗体
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            if (font != null) tmp.font = font;
            return tmp;
        }

        private static Button CreateButtonChild(Transform parent, string name, string label, TMP_FontAsset font, float size, Color bgColor, Color txtColor, out Image bg, out TMP_Text txt)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            bg = go.GetComponent<Image>();
            bg.color = bgColor;
            txt = CreateTmpChild(go.transform, "Label", label, font, size, txtColor, TextAlignmentOptions.Center);
            StretchFull(txt.rectTransform);
            return go.GetComponent<Button>();
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void AssignObject(SerializedObject so, string propName, UnityEngine.Object value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null) prop.objectReferenceValue = value;
        }

        private static void AssignArray<T>(SerializedObject so, string propName, T[] items) where T : UnityEngine.Object
        {
            var prop = so.FindProperty(propName);
            if (prop == null || items == null) return;
            prop.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }

        private static T FindFirstAsset<T>() where T : UnityEngine.Object
        {
            string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
            if (guids == null || guids.Length == 0) return null;
            return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        private static void EnsureDirectory(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
