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
using UnityEngine.UI;

namespace EachOneCoin.Editor
{
    /// <summary>
    /// 主界面纸艺舞台（SO 资产、5 个基础子预制体、StartPanel、BootScene / ArenaScene 接线与 Sub-Canvas 分层）装配工具。
    /// </summary>
    public static class BootMainMenuSetupUtility
    {
        public static AchievementCatalog UpsertAchievementCatalog()
        {
            var asset = AssetDatabase.LoadAssetAtPath<AchievementCatalog>(BootSetupCommon.AchievementCatalogPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<AchievementCatalog>();
                AssetDatabase.CreateAsset(asset, BootSetupCommon.AchievementCatalogPath);
            }
            // 同步最新 11 项成就规格
            asset.SetDefaultAchievements();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        public static CodexCatalog UpsertCodexCatalog(AchievementCatalog achievementCatalog)
        {
            var asset = AssetDatabase.LoadAssetAtPath<CodexCatalog>(BootSetupCommon.CodexCatalogPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<CodexCatalog>();
                AssetDatabase.CreateAsset(asset, BootSetupCommon.CodexCatalogPath);
            }

            var appearanceCatalog = BootSetupCommon.FindFirstAsset<CharacterAppearanceCatalog>();
            var mapCatalog = BootSetupCommon.FindFirstAsset<ArenaMapCatalog>();
            asset.SetReferences(achievementCatalog, appearanceCatalog, mapCatalog);
            if (asset.Hazards.Count == 0)
            {
                asset.SetDefaultHazards();
            }
            EditorUtility.SetDirty(asset);
            return asset;
        }

        public static BootMenuThemeConfig UpsertThemeConfig(TMP_FontAsset boldFont)
        {
            var asset = AssetDatabase.LoadAssetAtPath<BootMenuThemeConfig>(BootSetupCommon.ThemeConfigPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<BootMenuThemeConfig>();
                AssetDatabase.CreateAsset(asset, BootSetupCommon.ThemeConfigPath);
            }

            asset.primaryFont = boldFont;
            asset.pageFlipDuration = 0.62f;
            asset.modeTransitionDuration = 0.92f;
            asset.showControlPromptsOnMainMenu = false;
            asset.paperReliefMaterial = AssetDatabase.LoadAssetAtPath<Material>(BootSetupCommon.MatDir + "/Mat_PaperReliefMultiply.mat");
            asset.halftoneWardrobeMaterial = AssetDatabase.LoadAssetAtPath<Material>(BootSetupCommon.MatDir + "/Mat_HalftoneWardrobe.mat");
            asset.halftoneCodexMaterial = AssetDatabase.LoadAssetAtPath<Material>(BootSetupCommon.MatDir + "/Mat_HalftoneCodex.mat");

            asset.paperGrainSprite = BootSetupCommon.LoadBootSprite("PaperBase_1920x1080.png");
            asset.titleCardSprite = null; // 矢量背景已替代 BgDecorations_1920x1080，避免无用 1080p 贴图常驻显存
            asset.startButtonSprite = BootSetupCommon.LoadBootSprite("HexStartButton_Base.png");
            asset.modeCapsuleSprite = BootSetupCommon.LoadBootSprite("ModeCapsule_Base.png");
            asset.coinSealSprite = BootSetupCommon.LoadBootSprite("Coin_Base.png");

            EditorUtility.SetDirty(asset);
            return asset;
        }

        public static GameObject UpsertPaperBackdropPrefab(BootMenuThemeConfig theme)
        {
            var root = new GameObject("BootPaperBackdrop", typeof(RectTransform));
            BootSetupCommon.StretchFull(root.GetComponent<RectTransform>());

            // 1. 温润冷压特种纸底（PaperBase_1920x1080 已烘焙完整径向暖纸渐变，避免二次叠色发暗）
            var paperImg = BootSetupCommon.CreateImageChild(
                root.transform,
                "PaperBase",
                theme.paperGrainSprite != null ? Color.white : theme.paperBackground,
                theme.paperGrainSprite);
            paperImg.raycastTarget = false;
            BootSetupCommon.StretchFull(paperImg.rectTransform);

            // 2. 高清矢量加深加粗版：2 组桌游盲压印暗纹 + 3 条跨屏贝塞尔曲线 + 4 颗追逐珠 + 24 枚剪纸彩屑（独立子 Canvas 隔离静态底纸）
            var extrasGo = new GameObject("DynamicExtras", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootDynamicBackdropExtrasGraphic));
            extrasGo.transform.SetParent(root.transform, false);
            BootSetupCommon.EnsureSubCanvas(extrasGo, false, false);
            var extras = extrasGo.GetComponent<BootDynamicBackdropExtrasGraphic>();
            extras.raycastTarget = false;
            BootSetupCommon.StretchFull(extras.rectTransform);

            // 3. 全屏冷压棉纸凹凸正片叠底质感层
            var reliefImg = BootSetupCommon.CreateImageChild(root.transform, "PaperReliefOverlay", Color.white, null);
            reliefImg.raycastTarget = false;
            if (theme.paperReliefMaterial != null) reliefImg.material = theme.paperReliefMaterial;
            BootSetupCommon.StretchFull(reliefImg.rectTransform);

            return BootSetupCommon.SaveAndDestroyTemp(root, BootSetupCommon.PaperBackdropPrefabPath);
        }

        public static GameObject UpsertOrbitDiamondTagPrefab(TMP_FontAsset boldFont, BootMenuThemeConfig theme, Sprite capsuleSprite)
        {
            var root = new GameObject("BootOrbitDiamondTag", typeof(RectTransform), typeof(CanvasGroup), typeof(BootOrbitDiamondTagView));
            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(88f, 21f);

            var borderImg = BootSetupCommon.CreateImageChild(root.transform, "PillBorder", theme.factionRed, capsuleSprite);
            borderImg.raycastTarget = false;
            BootSetupCommon.StretchFull(borderImg.rectTransform);

            var fillImg = BootSetupCommon.CreateImageChild(root.transform, "PillFill", new Color(0.953f, 0.941f, 0.906f, 0.96f), capsuleSprite);
            fillImg.raycastTarget = false;
            fillImg.rectTransform.anchorMin = Vector2.zero;
            fillImg.rectTransform.anchorMax = Vector2.one;
            fillImg.rectTransform.offsetMin = new Vector2(1.2f, 1.2f);
            fillImg.rectTransform.offsetMax = new Vector2(-1.2f, -1.2f);

            var label = BootSetupCommon.CreateTmpChild(root.transform, "Label", "P1·玩家1", boldFont, 10.5f, theme.inkPrimary, TextAlignmentOptions.Center);
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(7f, 0f);
            label.rectTransform.offsetMax = new Vector2(-7f, 0f);

            var view = root.GetComponent<BootOrbitDiamondTagView>();
            var so = new SerializedObject(view);
            BootSetupCommon.AssignObject(so, "rootRect", rt);
            BootSetupCommon.AssignObject(so, "pillBorderImage", borderImg);
            BootSetupCommon.AssignObject(so, "pillFillImage", fillImg);
            BootSetupCommon.AssignObject(so, "labelText", label);
            BootSetupCommon.AssignObject(so, "canvasGroup", root.GetComponent<CanvasGroup>());
            so.ApplyModifiedPropertiesWithoutUndo();

            return BootSetupCommon.SaveAndDestroyTemp(root, BootSetupCommon.OrbitDiamondTagPrefabPath);
        }

        public static GameObject UpsertOrbitApparatusPrefab(GameObject diamondTagPrefab, Sprite coinBaseSprite, Sprite coinCrownSprite)
        {
            var root = new GameObject("BootOrbitApparatus", typeof(RectTransform), typeof(BootOrbitApparatusView));
            BootSetupCommon.EnsureSubCanvas(root, true, true);
            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(560f, 560f);

            var linesGo = new GameObject("OrbitLines", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootOrbitLinesGraphic));
            linesGo.transform.SetParent(root.transform, false);
            var lines = linesGo.GetComponent<BootOrbitLinesGraphic>();
            lines.raycastTarget = false;
            BootSetupCommon.StretchFull(lines.rectTransform);

            var coinRoot = new GameObject("BootCoinWidget", typeof(RectTransform), typeof(Button), typeof(BootCoinWidgetView));
            coinRoot.transform.SetParent(root.transform, false);
            BootSetupCommon.EnsureSubCanvas(coinRoot, true, false);
            var coinRt = coinRoot.GetComponent<RectTransform>();
            coinRt.anchorMin = new Vector2(0.5f, 0.5f);
            coinRt.anchorMax = new Vector2(0.5f, 0.5f);
            coinRt.anchoredPosition = Vector2.zero;
            coinRt.sizeDelta = new Vector2(156f, 156f);

            var coinShell = new GameObject("CoinSpinShell", typeof(RectTransform));
            coinShell.transform.SetParent(coinRoot.transform, false);
            var shellRt = coinShell.GetComponent<RectTransform>();
            shellRt.sizeDelta = new Vector2(146f, 146f);

            var coinImg = BootSetupCommon.CreateImageChild(coinShell.transform, "CoinFace", Color.white, coinBaseSprite);
            coinImg.preserveAspect = true;
            BootSetupCommon.StretchFull(coinImg.rectTransform);

            // 两重金属光照特效层（第一重鼠标视差柔光 + 第二重 4 秒定时高光扫面，精确圆形裁剪）
            var sheenGo = new GameObject("CoinSheenOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootCoinSheenGraphic));
            sheenGo.transform.SetParent(coinShell.transform, false);
            var coinSheen = sheenGo.GetComponent<BootCoinSheenGraphic>();
            coinSheen.raycastTarget = false;
            BootSetupCommon.StretchFull(coinSheen.rectTransform);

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
            var crownImg = BootSetupCommon.CreateImageChild(crownGo.transform, "CrownIcon", Color.white, coinCrownSprite);
            crownImg.raycastTarget = false;
            crownImg.preserveAspect = true;
            BootSetupCommon.StretchFull(crownImg.rectTransform);

            var coinBtn = coinRoot.GetComponent<Button>();
            coinBtn.transition = Selectable.Transition.None;
            coinBtn.targetGraphic = coinImg;

            var coinWidget = coinRoot.GetComponent<BootCoinWidgetView>();
            var coinSo = new SerializedObject(coinWidget);
            BootSetupCommon.AssignObject(coinSo, "coinButton", coinBtn);
            BootSetupCommon.AssignObject(coinSo, "coinTiltRoot", coinRt);
            BootSetupCommon.AssignObject(coinSo, "coinSpinShell", shellRt);
            BootSetupCommon.AssignObject(coinSo, "crownWrap", crownRt);
            BootSetupCommon.AssignObject(coinSo, "crownCanvasGroup", crownCg);
            BootSetupCommon.AssignObject(coinSo, "coinSheenGraphic", coinSheen);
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
            BootSetupCommon.AssignObject(so, "orbitGraphic", lines);
            BootSetupCommon.AssignArray(so, "nodeTags", tags);
            so.ApplyModifiedPropertiesWithoutUndo();

            return BootSetupCommon.SaveAndDestroyTemp(root, BootSetupCommon.OrbitApparatusPrefabPath);
        }

        public static GameObject UpsertStartModeTogglePrefab(TMP_FontAsset boldFont, BootMenuThemeConfig theme)
        {
            var root = new GameObject("BootStartModeToggle", typeof(RectTransform), typeof(BootStartModeToggleView));
            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(114f, 26f);

            var capsule = BootSetupCommon.CreateImageChild(root.transform, "CapsuleBg", new Color(0.953f, 0.941f, 0.906f, 0.96f), theme.modeCapsuleSprite);
            capsule.raycastTarget = false;
            BootSetupCommon.StretchFull(capsule.rectTransform);

            var soloBtn = BootSetupCommon.CreateButtonChild(root.transform, "SoloTab", "单机", boldFont, 11.5f, theme.factionRed, theme.inkOnDarkAccent, out var soloBg, out var soloTxt);
            soloBg.sprite = theme.modeCapsuleSprite;
            soloBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0f, 0f);
            soloBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 1f);
            soloBtn.GetComponent<RectTransform>().offsetMin = new Vector2(2f, 2f);
            soloBtn.GetComponent<RectTransform>().offsetMax = new Vector2(-1f, -2f);

            var lanBtn = BootSetupCommon.CreateButtonChild(root.transform, "LanTab", "联机", boldFont, 11.5f, new Color(0.953f, 0.941f, 0.906f, 0f), new Color(0.122f, 0.133f, 0.157f, 0.65f), out var lanBg, out var lanTxt);
            lanBg.sprite = theme.modeCapsuleSprite;
            lanBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.5f, 0f);
            lanBtn.GetComponent<RectTransform>().anchorMax = new Vector2(1f, 1f);
            lanBtn.GetComponent<RectTransform>().offsetMin = new Vector2(1f, 2f);
            lanBtn.GetComponent<RectTransform>().offsetMax = new Vector2(-2f, -2f);

            var view = root.GetComponent<BootStartModeToggleView>();
            var so = new SerializedObject(view);
            BootSetupCommon.AssignObject(so, "soloTabButton", soloBtn);
            BootSetupCommon.AssignObject(so, "lanTabButton", lanBtn);
            BootSetupCommon.AssignObject(so, "soloTabBackground", soloBg);
            BootSetupCommon.AssignObject(so, "lanTabBackground", lanBg);
            BootSetupCommon.AssignObject(so, "soloTabLabel", soloTxt);
            BootSetupCommon.AssignObject(so, "lanTabLabel", lanTxt);
            so.ApplyModifiedPropertiesWithoutUndo();

            return BootSetupCommon.SaveAndDestroyTemp(root, BootSetupCommon.StartModeTogglePrefabPath);
        }

        public static GameObject UpsertCornerFoldPrefab(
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
            BootSetupCommon.EnsureSubCanvas(root, true, true);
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
            BootSetupCommon.StretchFull(scalerRt);
            scalerRt.pivot = cornerVec;

            var underGo = new GameObject("Underpage", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootDogEarGraphic), typeof(Mask), typeof(Button));
            underGo.transform.SetParent(scalerGo.transform, false);
            var underGraphic = underGo.GetComponent<BootDogEarGraphic>();
            underGraphic.Configure(placement, underpageColor, dotColor, drawDots, 0.72f, BootDogEarGraphic.RenderLayerMode.UnderpageOnly);
            BootSetupCommon.StretchFull(underGraphic.rectTransform);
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

                var mImg = BootSetupCommon.CreateImageChild(mascotGo.transform, "MascotImg", Color.white, mascotSprite);
                mImg.raycastTarget = false;
                mImg.preserveAspect = true;
                BootSetupCommon.StretchFull(mImg.rectTransform);
            }

            // 顶层翻折暖米纸背三角
            var flapGo = new GameObject("FlapTop", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootDogEarGraphic));
            flapGo.transform.SetParent(scalerGo.transform, false);
            var flapGraphic = flapGo.GetComponent<BootDogEarGraphic>();
            flapGraphic.raycastTarget = false;
            flapGraphic.Configure(placement, underpageColor, dotColor, false, 0.72f, BootDogEarGraphic.RenderLayerMode.FlapOnly);
            BootSetupCommon.StretchFull(flapGraphic.rectTransform);

            // 翻折纸背上的纯线条钢印标志
            Vector2 stampPos = placement == BootDogEarGraphic.CornerPlacement.TopLeft
                ? new Vector2(141f, -131f)
                : new Vector2(-135f, 138f);

            Image stampHiImg = null;
            Image stampImg = null;
            if (flapStampSprite != null)
            {
                stampHiImg = BootSetupCommon.CreateImageChild(flapGo.transform, "StampHighlight", new Color(1f, 0.985f, 0.945f, 0.88f), flapStampSprite);
                stampHiImg.raycastTarget = false;
                stampHiImg.preserveAspect = true;
                stampHiImg.rectTransform.anchorMin = cornerVec;
                stampHiImg.rectTransform.anchorMax = cornerVec;
                stampHiImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                stampHiImg.rectTransform.anchoredPosition = stampPos + new Vector2(1.4f, -1.4f);
                stampHiImg.rectTransform.sizeDelta = new Vector2(63f, 63f);

                stampImg = BootSetupCommon.CreateImageChild(flapGo.transform, "StampIcon", new Color(0.46f, 0.30f, 0.16f, 0.52f), flapStampSprite);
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
            var hintTxt = BootSetupCommon.CreateTmpChild(hintGo.transform, "Text", hintLabel, boldFont, 13.5f, labelColor, TextAlignmentOptions.Center);
            hintTxt.characterSpacing = 6f;
            BootSetupCommon.StretchFull(hintTxt.rectTransform);

            var view = root.GetComponent<BootCornerFoldView>();
            var so = new SerializedObject(view);
            BootSetupCommon.AssignObject(so, "button", btn);
            BootSetupCommon.AssignObject(so, "foldScaler", scalerRt);
            BootSetupCommon.AssignObject(so, "dogEarGraphic", underGraphic);
            BootSetupCommon.AssignObject(so, "flapGraphic", flapGraphic);
            BootSetupCommon.AssignObject(so, "peekMascot", mascotRt);
            BootSetupCommon.AssignObject(so, "peekMascotGroup", mascotGroup);
            BootSetupCommon.AssignObject(so, "hintLabelGroup", hintGroup);
            BootSetupCommon.AssignObject(so, "hintLabelText", hintTxt);
            BootSetupCommon.AssignObject(so, "stampIconImage", stampImg);
            BootSetupCommon.AssignObject(so, "stampHighlightImage", stampHiImg);
            BootSetupCommon.AssignObject(so, "versionText", null);
            so.FindProperty("alwaysShowHint").boolValue = alwaysShowHint;
            so.FindProperty("mascotBaseRotDeg").floatValue = mascotBaseRotDeg;
            so.FindProperty("mascotHiddenOffset").vector2Value = placement == BootDogEarGraphic.CornerPlacement.TopLeft
                ? new Vector2(-52f, 52f)
                : new Vector2(52f, -52f);
            so.ApplyModifiedPropertiesWithoutUndo();

            return BootSetupCommon.SaveAndDestroyTemp(root, prefabPath);
        }

        public static void UpdateStartPanelPrefab(
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            BootMenuThemeConfig theme,
            GameObject orbitApparatusPrefab,
            GameObject modeTogglePrefab)
        {
            if (!File.Exists(BootSetupCommon.StartPanelPath)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(BootSetupCommon.StartPanelPath);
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
                    if (titleTr == null) titleTr = BootSetupCommon.FindDeepChild(oldStage, "Title");
                    if (startBtnTr == null) startBtnTr = BootSetupCommon.FindDeepChild(oldStage, "StartButton");
                    if (settingsBtnTr == null) settingsBtnTr = BootSetupCommon.FindDeepChild(oldStage, "SettingsButton");
                    if (quitBtnTr == null) quitBtnTr = BootSetupCommon.FindDeepChild(oldStage, "QuitButton");

                    if (titleTr != null) titleTr.SetParent(root.transform, false);
                    if (startBtnTr != null) startBtnTr.SetParent(root.transform, false);
                    if (settingsBtnTr != null) settingsBtnTr.SetParent(root.transform, false);
                    if (quitBtnTr != null) quitBtnTr.SetParent(root.transform, false);

                    UnityEngine.Object.DestroyImmediate(oldStage.gameObject);
                }

                BootSetupCommon.DestroyChildIfFound(root.transform, "BootOrbitApparatus");
                BootSetupCommon.DestroyChildIfFound(root.transform, "BootStartModeToggle");

                BootSetupCommon.SetChildActiveIfFound(root.transform, "WardrobeButton", false);
                BootSetupCommon.SetChildActiveIfFound(root.transform, "LanRoomButton", false);
                BootSetupCommon.SetChildActiveIfFound(root.transform, "LanButton", false);

                // 逻辑参考尺寸设为 1280×720（比 1600×900 整体精准放大 25%，同时保持充裕双核间距）
                var stageGo = new GameObject("StageBox", typeof(RectTransform), typeof(BootProportionalStageFitter));
                stageGo.transform.SetParent(root.transform, false);
                stageGo.transform.SetAsFirstSibling();
                stageGo.GetComponent<BootProportionalStageFitter>().Configure(
                    BootProportionalStageFitter.FitMode.StageBox,
                    new Vector2(1280f, 720f),
                    0.55f,
                    2.5f);

                // ===== 0. 局部金币处纸面抢币沙盘（独立子 Canvas 隔离右侧静态菜单）=====
                var sandboardGo = new GameObject("CoinSandboardZone", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootSandboardBackgroundView));
                sandboardGo.transform.SetParent(stageGo.transform, false);
                BootSetupCommon.EnsureSubCanvas(sandboardGo, false, false);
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

                var titleDot = BootSetupCommon.CreateImageChild(crownHeader.transform, "TitleGoldDot", theme.factionGold, null);
                titleDot.raycastTarget = false;
                titleDot.rectTransform.anchoredPosition = new Vector2(-152f, 27f);
                titleDot.rectTransform.sizeDelta = new Vector2(9.5f, 9.5f);

                var titleSlash = BootSetupCommon.CreateImageChild(crownHeader.transform, "TitleVermilionSlash", theme.factionRed, null);
                titleSlash.raycastTarget = false;
                titleSlash.rectTransform.anchoredPosition = new Vector2(160f, -2f);
                titleSlash.rectTransform.sizeDelta = new Vector2(28f, 4f);
                titleSlash.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 24f);

                var subTitle = BootSetupCommon.CreateTmpChild(crownHeader.transform, "Subtitle", "EACH ONE COIN", regularFont, 11.5f, new Color(0.122f, 0.133f, 0.157f, 0.56f), TextAlignmentOptions.Center);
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
                BootSetupCommon.EnsureSubCanvas(menuColumn, true, true);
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

                    BootSetupCommon.ClearChildren(startBtnTr);
                    var zh = BootSetupCommon.CreateTmpChild(startBtnTr, "ZhLabel", "开始游戏", boldFont, 18f, theme.inkOnDarkAccent, TextAlignmentOptions.MidlineRight);
                    zh.characterSpacing = 14f;
                    zh.enableWordWrapping = false;
                    zh.rectTransform.anchorMin = new Vector2(0f, 0f);
                    zh.rectTransform.anchorMax = new Vector2(0.62f, 1f);
                    zh.rectTransform.offsetMin = Vector2.zero;
                    zh.rectTransform.offsetMax = new Vector2(-4f, 0f);

                    var en = BootSetupCommon.CreateTmpChild(startBtnTr, "EnLabel", "START", regularFont, 10f, new Color(1f, 0.992f, 0.973f, 0.80f), TextAlignmentOptions.MidlineLeft);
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
                    BootSetupCommon.AssignObject(fxSo, "animRoot", srt);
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
                        BootSetupCommon.AssignObject(tso, "startButtonBackground", startBtnImg);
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
                    BootSetupCommon.EnsureSubCanvas(replayBtnTr.gameObject, true, true);
                    StyleBorderlessMenuItem(replayBtnTr, "录像", "REPLAY", BootHoverAction.Replay, boldFont, regularFont);
                    var rrt = replayBtnTr as RectTransform;
                    rrt.pivot = new Vector2(0f, 1f);
                    var follower = replayBtnTr.GetComponent<BootAnchorFollower>() ?? replayBtnTr.gameObject.AddComponent<BootAnchorFollower>();
                    var fso = new SerializedObject(follower);
                    BootSetupCommon.AssignObject(fso, "targetSlot", replaySlotRt);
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

                PrefabUtility.SaveAsPrefabAsset(root, BootSetupCommon.StartPanelPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void ApplySubCanvasToBootSceneOverlays()
        {
            if (!File.Exists(BootSetupCommon.BootScenePath)) return;
            Scene scene = SceneManager.GetSceneByPath(BootSetupCommon.BootScenePath);
            bool openedAdditively = !scene.isLoaded;
            if (openedAdditively)
            {
                scene = EditorSceneManager.OpenScene(BootSetupCommon.BootScenePath, OpenSceneMode.Additive);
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
                        BootSetupCommon.EnsureSubCanvas(fxTr.gameObject, false, false);
                        changed = true;
                    }
                    Transform flipTr = canvasTr.Find("BootPageFlipOverlay");
                    if (flipTr != null)
                    {
                        BootSetupCommon.EnsureSubCanvas(flipTr.gameObject, false, false);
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

        public static void WireBootScene(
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
            var scene = EditorSceneManager.OpenScene(BootSetupCommon.BootScenePath, OpenSceneMode.Single);
            var bootMenu = UnityEngine.Object.FindObjectOfType<BootMenu>(true);
            if (bootMenu == null)
            {
                throw new InvalidOperationException("BootMenu not found in " + BootSetupCommon.BootScenePath);
            }

            var canvas = bootMenu.GetComponentInChildren<Canvas>(true) ?? UnityEngine.Object.FindObjectOfType<Canvas>(true);
            if (canvas == null)
            {
                throw new InvalidOperationException("BootCanvas not found in " + BootSetupCommon.BootScenePath);
            }
            Transform canvasTr = canvas.transform;

            BootSetupCommon.DestroyChildIfFound(canvasTr, "BootPaperBackdrop");
            BootSetupCommon.DestroyChildIfFound(canvasTr, "CodexPanel");
            BootSetupCommon.DestroyChildIfFound(canvasTr, "BootCornerFoldsRoot");
            BootSetupCommon.DestroyChildIfFound(canvasTr, "BootScreenFxOverlay");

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
            BootSetupCommon.StretchFull(cornerRootGo.GetComponent<RectTransform>());
            GameObject foldWardrobe = (GameObject)PrefabUtility.InstantiatePrefab(cornerWardrobePrefab, cornerRootGo.transform);
            foldWardrobe.name = "BootCornerFoldWardrobe";
            GameObject foldCodex = (GameObject)PrefabUtility.InstantiatePrefab(cornerCodexPrefab, cornerRootGo.transform);
            foldCodex.name = "BootCornerFoldCodex";

            // 左下角精致版次号印记
            var versionTxt = BootSetupCommon.CreateTmpChild(cornerRootGo.transform, "BootVersionStamp", "v" + Application.version, regularFont, 13f, new Color(0.122f, 0.133f, 0.157f, 0.62f), TextAlignmentOptions.BottomLeft);
            versionTxt.characterSpacing = 6f;
            versionTxt.rectTransform.anchorMin = Vector2.zero;
            versionTxt.rectTransform.anchorMax = Vector2.zero;
            versionTxt.rectTransform.pivot = Vector2.zero;
            versionTxt.rectTransform.anchoredPosition = new Vector2(24f, 18f);
            versionTxt.rectTransform.sizeDelta = new Vector2(140f, 24f);

            // Layer 3.5: Top Screen FX Overlay（独立子 Canvas）
            var fxGo = new GameObject("BootScreenFxOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootScreenFxGraphic));
            fxGo.transform.SetParent(canvasTr, false);
            BootSetupCommon.EnsureSubCanvas(fxGo, false, false);
            BootSetupCommon.StretchFull(fxGo.GetComponent<RectTransform>());
            var screenFx = fxGo.GetComponent<BootScreenFxGraphic>();
            screenFx.raycastTarget = false;

            // Layer 4: PageFlip Overlay（独立子 Canvas）
            Transform flipTr = canvasTr.Find("BootPageFlipOverlay");
            if (flipTr == null)
            {
                var go = new GameObject("BootPageFlipOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootPageFlipGraphic), typeof(BootPageFlipTransition));
                go.transform.SetParent(canvasTr, false);
                BootSetupCommon.StretchFull(go.GetComponent<RectTransform>());
                flipTr = go.transform;
            }
            BootSetupCommon.EnsureSubCanvas(flipTr.gameObject, false, false);
            var flipGraphic = flipTr.GetComponent<BootPageFlipGraphic>();
            flipGraphic.raycastTarget = false;
            var flipTransition = flipTr.GetComponent<BootPageFlipTransition>();

            // Layer 5: Transition Gate
            Transform gateTr = canvasTr.Find("BootTransitionGateOverlay");
            if (gateTr == null)
            {
                var go = new GameObject("BootTransitionGateOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup), typeof(BootTransitionGate));
                go.transform.SetParent(canvasTr, false);
                BootSetupCommon.StretchFull(go.GetComponent<RectTransform>());
                var cg = go.GetComponent<CanvasGroup>();
                cg.alpha = 0f;
                cg.blocksRaycasts = false;
                cg.interactable = true;
                gateTr = go.transform;
            }
            var gateImg = gateTr.GetComponent<Image>() ?? gateTr.gameObject.AddComponent<Image>();
            gateImg.color = Color.clear;
            gateImg.raycastTarget = true;
            gateImg.maskable = false;
            var gateRenderer = gateTr.GetComponent<CanvasRenderer>();
            if (gateRenderer != null) gateRenderer.cullTransparentMesh = true;
            var gate = gateTr.GetComponent<BootTransitionGate>();
            var gateSo = new SerializedObject(gate);
            BootSetupCommon.AssignObject(gateSo, "inputBlocker", gateTr.GetComponent<CanvasGroup>());
            gateSo.ApplyModifiedPropertiesWithoutUndo();

            var flipSo = new SerializedObject(flipTransition);
            BootSetupCommon.AssignObject(flipSo, "flipGraphic", flipGraphic);
            BootSetupCommon.AssignObject(flipSo, "gate", gate);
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
                BootSetupCommon.SetChildActiveIfFound(canvasTr, hiddenInMainNames[i], false);
            }
            BootSetupCommon.SetChildActiveIfFound(canvasTr, "StartPanel", true);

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
            BootSetupCommon.AssignObject(pSo, "bgDecorationsRect", null);
            BootSetupCommon.AssignObject(pSo, "dynamicExtras", dynamicExtras);
            BootSetupCommon.AssignObject(pSo, "sandboardView", sandboard);
            BootSetupCommon.AssignObject(pSo, "orbitApparatus", orbitView);
            BootSetupCommon.AssignObject(pSo, "coinWidget", coinWidget);
            BootSetupCommon.AssignObject(pSo, "screenFx", screenFx);
            pSo.ApplyModifiedPropertiesWithoutUndo();

            var navigator = bootMenu.GetComponent<BootMenuNavigator>() ?? bootMenu.gameObject.AddComponent<BootMenuNavigator>();
            var navSo = new SerializedObject(navigator);
            BootSetupCommon.AssignObject(navSo, "themeConfig", theme);
            BootSetupCommon.AssignObject(navSo, "achievementCatalog", achievementCatalog);
            BootSetupCommon.AssignObject(navSo, "codexCatalog", codexCatalog);
            BootSetupCommon.AssignObject(navSo, "bootMenu", bootMenu);
            BootSetupCommon.AssignObject(navSo, "wardrobeUi", wardrobeUi);
            BootSetupCommon.AssignObject(navSo, "codexUi", codexInst.GetComponent<CodexUI>());
            BootSetupCommon.AssignObject(navSo, "lanRoomUi", lanRoomUi);
            BootSetupCommon.AssignObject(navSo, "sandboardBackground", sandboard);
            BootSetupCommon.AssignObject(navSo, "dynamicBackdropExtras", dynamicExtras);
            BootSetupCommon.AssignObject(navSo, "parallaxController", parallax);
            BootSetupCommon.AssignObject(navSo, "screenFx", screenFx);
            BootSetupCommon.AssignObject(navSo, "orbitApparatus", orbitView);
            BootSetupCommon.AssignObject(navSo, "coinWidget", coinWidget);
            BootSetupCommon.AssignObject(navSo, "pageFlipTransition", flipTransition);
            BootSetupCommon.AssignObject(navSo, "transitionGate", gate);
            BootSetupCommon.AssignObject(navSo, "startModeToggle", modeToggle);
            BootSetupCommon.AssignObject(navSo, "wardrobeCornerFold", foldWardrobe.GetComponent<BootCornerFoldView>());
            BootSetupCommon.AssignObject(navSo, "codexCornerFold", foldCodex.GetComponent<BootCornerFoldView>());
            BootSetupCommon.AssignObject(navSo, "versionStampObject", versionTxt.gameObject);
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

        public static void WireArenaSceneProgressionTracker()
        {
            if (!File.Exists(BootSetupCommon.ArenaScenePath)) return;
            var scene = EditorSceneManager.OpenScene(BootSetupCommon.ArenaScenePath, OpenSceneMode.Single);
            var coordinator = UnityEngine.Object.FindObjectOfType<MatchCoordinator>(true);
            if (coordinator != null && coordinator.GetComponent<MatchProgressionTracker>() == null)
            {
                coordinator.gameObject.AddComponent<MatchProgressionTracker>();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            EditorSceneManager.OpenScene(BootSetupCommon.BootScenePath, OpenSceneMode.Single);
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

            BootSetupCommon.ClearChildren(btnTr);

            var dot = BootSetupCommon.CreateImageChild(btnTr, "NavDot", new Color(0.122f, 0.133f, 0.157f, 0.52f), null);
            dot.raycastTarget = false;
            dot.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            dot.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            dot.rectTransform.anchoredPosition = new Vector2(5f, 0f);
            dot.rectTransform.sizeDelta = new Vector2(5f, 5f);

            var dash = BootSetupCommon.CreateImageChild(btnTr, "NavDash", new Color(0.122f, 0.133f, 0.157f, 0.44f), null);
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

            var zh = BootSetupCommon.CreateTmpChild(pair.transform, "ZhLabel", zhText, boldFont, 17f, new Color(0.122f, 0.133f, 0.157f, 0.84f), TextAlignmentOptions.MidlineLeft);
            zh.characterSpacing = 6f;
            zh.enableWordWrapping = false;
            zh.rectTransform.anchorMin = new Vector2(0f, 0f);
            zh.rectTransform.anchorMax = new Vector2(0f, 1f);
            zh.rectTransform.pivot = new Vector2(0f, 0.5f);
            zh.rectTransform.anchoredPosition = Vector2.zero;
            zh.rectTransform.sizeDelta = new Vector2(92f, 0f);

            var en = BootSetupCommon.CreateTmpChild(pair.transform, "EnLabel", enText, regularFont, 10f, new Color(0.122f, 0.133f, 0.157f, 0.48f), TextAlignmentOptions.MidlineLeft);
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
            BootSetupCommon.AssignObject(fxSo, "animRoot", btnTr as RectTransform);
            BootSetupCommon.AssignObject(fxSo, "navDot", dot.rectTransform);
            BootSetupCommon.AssignObject(fxSo, "navDotImage", dot);
            BootSetupCommon.AssignObject(fxSo, "navDash", dash.rectTransform);
            BootSetupCommon.AssignObject(fxSo, "navDashImage", dash);
            BootSetupCommon.AssignObject(fxSo, "textPairRoot", pairRt);
            BootSetupCommon.AssignObject(fxSo, "zhLabel", zh);
            BootSetupCommon.AssignObject(fxSo, "enLabel", en);
            fxSo.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
