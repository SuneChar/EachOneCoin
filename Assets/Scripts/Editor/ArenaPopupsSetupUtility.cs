using System;
using System.IO;
using System.Linq;
using EachOneCoin.Gameplay;
using EachOneCoin.Gameplay.Boot;
using EachOneCoin.Gameplay.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EachOneCoin.Editor
{
    /// <summary>
    /// 阶段 5：局内弹窗（SettingsPanel / PausePanel / ResultPanel）、独立 SinglePlayerVictoryPanel 预制体
    /// 与通用 TouchLayoutEditorPanel 纸艺装配工具（1:1 对齐 HTML 1600x900 规范）。
    /// 遵循原地救出既有节点策略以保持跨场景 fileID、持久化事件与组件引用完整。
    /// </summary>
    public static class ArenaPopupsSetupUtility
    {
        public const string MenuPath = "EachOneCoin/Setup/Arena/Apply Phase 5 (Arena Popups + Touch Layout)";
        public const string ArenaSettingsPanelPath = "Assets/Prefabs/UI/Arena/SettingsPanel.prefab";
        public const string ArenaPausePanelPath = "Assets/Prefabs/UI/Arena/PausePanel.prefab";
        public const string ArenaResultPanelPath = "Assets/Prefabs/UI/Arena/ResultPanel.prefab";
        public const string SinglePlayerVictoryPrefabPath = "Assets/Prefabs/UI/Arena/SinglePlayerVictoryPanel.prefab";
        public const string TouchLayoutEditorPrefabPath = "Assets/Prefabs/UI/Common/TouchLayoutEditorPanel.prefab";

        private const string ArenaUiDir = "Assets/Prefabs/UI/Arena";
        private static readonly Color TouchHandlePaperFill = new Color(0.969f, 0.957f, 0.925f, 0.90f);      // rgba(247,244,236,0.90)
        private static readonly Color TouchHandleBorderInk = new Color(0.122f, 0.133f, 0.157f, 0.35f);      // rgba(31,34,40,0.35)
        private static readonly Color TouchHandleBorderAttack = new Color(0.878f, 0.196f, 0.275f, 0.65f);   // rgba(224,50,70,0.65)
        private static readonly Color TouchAttackKnobTint = new Color(0.980f, 0.906f, 0.914f, 1f);
        private static readonly Color RowSubtleDivider = new Color(0.122f, 0.133f, 0.157f, 0.07f);

        private static readonly Color[] FactionDotColors =
        {
            new Color(0.878f, 0.196f, 0.275f, 1f), // 红
            new Color(0.110f, 0.369f, 0.890f, 1f), // 蓝
            new Color(0.078f, 0.651f, 0.451f, 1f), // 绿
            new Color(0.898f, 0.604f, 0.071f, 1f)  // 黄
        };

        [MenuItem(MenuPath)]
        public static void ApplyAllPhase5()
        {
            if (BootSetupCommon.RejectIfPlaying("Apply Phase 5 (Arena Popups + Touch Layout)")) return;

            BootSetupCommon.EnsureDirectory(ArenaUiDir);
            BootSetupCommon.ResolveBootFonts(out TMP_FontAsset boldFont, out TMP_FontAsset regularFont);
            UiPaperKitCommon.PaperKitSprites kit = UiPaperKitCommon.EnsurePaperKitSprites();

            UpdateArenaSettingsPanelPrefab(boldFont, regularFont, kit);
            UpdateArenaPausePanelPrefab(boldFont, regularFont, kit);
            UpdateArenaResultPanelPrefab(boldFont, regularFont, kit);
            UpdateTouchLayoutEditorPanelPrefab(boldFont, regularFont, kit);
            UpdateSinglePlayerVictoryPanelPrefabAndScene(boldFont, regularFont, kit);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ArenaPopupsSetupUtility] 阶段 5（局内弹窗、独立单机获胜浮条与触屏布局编辑器）纸艺装配完成。");
        }

        public static void ApplyArenaSettingsPanel()
        {
            if (BootSetupCommon.RejectIfPlaying("Apply Arena Settings Panel")) return;

            BootSetupCommon.ResolveBootFonts(out TMP_FontAsset boldFont, out TMP_FontAsset regularFont);
            UiPaperKitCommon.PaperKitSprites kit = UiPaperKitCommon.EnsurePaperKitSprites();
            UpdateArenaSettingsPanelPrefab(boldFont, regularFont, kit);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static void ApplyArenaPausePanel()
        {
            if (BootSetupCommon.RejectIfPlaying("Apply Arena Pause Panel")) return;

            BootSetupCommon.ResolveBootFonts(out TMP_FontAsset boldFont, out TMP_FontAsset regularFont);
            UiPaperKitCommon.PaperKitSprites kit = UiPaperKitCommon.EnsurePaperKitSprites();
            UpdateArenaPausePanelPrefab(boldFont, regularFont, kit);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static void ApplyArenaResultPanel()
        {
            if (BootSetupCommon.RejectIfPlaying("Apply Arena Result Panel")) return;

            BootSetupCommon.ResolveBootFonts(out TMP_FontAsset boldFont, out TMP_FontAsset regularFont);
            UiPaperKitCommon.PaperKitSprites kit = UiPaperKitCommon.EnsurePaperKitSprites();
            UpdateArenaResultPanelPrefab(boldFont, regularFont, kit);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static void ApplyTouchLayoutEditorPanel()
        {
            if (BootSetupCommon.RejectIfPlaying("Apply Touch Layout Editor Panel")) return;

            BootSetupCommon.ResolveBootFonts(out TMP_FontAsset boldFont, out TMP_FontAsset regularFont);
            UiPaperKitCommon.PaperKitSprites kit = UiPaperKitCommon.EnsurePaperKitSprites();
            UpdateTouchLayoutEditorPanelPrefab(boldFont, regularFont, kit);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static void ApplySinglePlayerVictoryPanelPrefabAndScene()
        {
            if (BootSetupCommon.RejectIfPlaying("Apply SinglePlayer Victory Panel Prefab And Scene")) return;

            BootSetupCommon.EnsureDirectory(ArenaUiDir);
            BootSetupCommon.ResolveBootFonts(out TMP_FontAsset boldFont, out TMP_FontAsset regularFont);
            UiPaperKitCommon.PaperKitSprites kit = UiPaperKitCommon.EnsurePaperKitSprites();
            UpdateSinglePlayerVictoryPanelPrefabAndScene(boldFont, regularFont, kit);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        // =========================================================
        // E0. Arena/SettingsPanel.prefab（与 Boot/SettingsPanel 共享同一装配核心）
        // =========================================================
        private static void UpdateArenaSettingsPanelPrefab(
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            UiPaperKitCommon.PaperKitSprites kit)
        {
            if (!File.Exists(ArenaSettingsPanelPath))
            {
                throw new FileNotFoundException("未找到局内设置预制体: " + ArenaSettingsPanelPath, ArenaSettingsPanelPath);
            }

            GameObject root = PrefabUtility.LoadPrefabContents(ArenaSettingsPanelPath);
            try
            {
                BootSecondaryModalsSetupUtility.ApplySettingsPanelContent(root, false, boldFont, regularFont, kit);
                FinalizeAndSavePrefab(root, ArenaSettingsPanelPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // =========================================================
        // E1. Arena/PausePanel.prefab（1600x900 舞台，440px 自适应高度，无 54px 空洞）
        // =========================================================
        private static void UpdateArenaPausePanelPrefab(
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            UiPaperKitCommon.PaperKitSprites kit)
        {
            if (!File.Exists(ArenaPausePanelPath))
            {
                throw new FileNotFoundException("未找到局内暂停预制体: " + ArenaPausePanelPath, ArenaPausePanelPath);
            }

            GameObject root = PrefabUtility.LoadPrefabContents(ArenaPausePanelPath);
            try
            {
                Transform titleTr = BootSetupCommon.FindDeepChild(root.transform, "Title");
                Transform resumeTr = BootSetupCommon.FindDeepChild(root.transform, "ResumeButton");
                Transform restartTr = BootSetupCommon.FindDeepChild(root.transform, "RestartButton");
                Transform settingsTr = BootSetupCommon.FindDeepChild(root.transform, "SettingsButton");
                Transform mainMenuTr = BootSetupCommon.FindDeepChild(root.transform, "MainMenuButton");
                Transform warningTr = BootSetupCommon.FindDeepChild(root.transform, "NoSaveWarning");

                Transform[] rescued = { titleTr, resumeTr, restartTr, settingsTr, mainMenuTr, warningTr };
                for (int i = 0; i < rescued.Length; i++)
                {
                    if (rescued[i] != null) rescued[i].SetParent(root.transform, false);
                }

                UiPaperKitCommon.BuildLetterpressShell(
                    root,
                    kit,
                    UiPaperKitCommon.DefaultReferenceSize,
                    new Vector2(440f, 380f),
                    UiPaperKitCommon.Vermilion,
                    out _,
                    out RectTransform cardRoot,
                    out LetterpressModalViewRefs modalRefs);

                var cardVlg = cardRoot.gameObject.AddComponent<VerticalLayoutGroup>();
                cardVlg.padding = new RectOffset(0, 0, 4, 0);
                cardVlg.spacing = 0f;
                cardVlg.childAlignment = TextAnchor.UpperCenter;
                cardVlg.childControlWidth = true;
                cardVlg.childControlHeight = true;
                cardVlg.childForceExpandWidth = true;
                cardVlg.childForceExpandHeight = false;

                var cardFitter = cardRoot.gameObject.AddComponent<ContentSizeFitter>();
                cardFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                cardFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                // 顶栏 (.lp-header)
                RectTransform headerRt = CreateLayoutContainer(cardRoot, "Header", false, new RectOffset(28, 28, 18, 14), 0f);
                TMP_Text titleTmp = null;
                if (titleTr != null)
                {
                    titleTr.SetParent(headerRt, false);
                    titleTmp = titleTr.GetComponent<TMP_Text>();
                    if (titleTmp != null)
                    {
                        titleTmp.text = "游戏暂停";
                        titleTmp.characterSpacing = 8f;
                        UiPaperKitCommon.StyleTmpText(titleTmp, boldFont, 21f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft, false);
                    }
                    ConfigureLayoutElement(titleTr.gameObject, -1f, 28f, 1f, 0f);
                }

                UiPaperKitCommon.CreateLayoutDivider(cardRoot, "TopDivider");

                // 正文区 (.lp-pause .lp-body: gap 12px，联机隐藏 RestartButton 时自动无缝收紧)
                RectTransform bodyRt = CreateLayoutContainer(cardRoot, "Body", true, new RectOffset(28, 28, 20, 18), 12f);

                Button resumeBtn = null;
                if (resumeTr != null)
                {
                    resumeTr.SetParent(bodyRt, false);
                    ConfigureLayoutElement(resumeTr.gameObject, -1f, 48f, 1f, 0f);
                    UiPaperKitCommon.StyleHexButton(resumeTr, kit, boldFont, regularFont, "继续游戏", "RESUME", false, false);
                    resumeBtn = resumeTr.GetComponent<Button>();
                }

                Button restartBtn = null;
                if (restartTr != null)
                {
                    restartTr.SetParent(bodyRt, false);
                    ConfigureLayoutElement(restartTr.gameObject, -1f, 44f, 1f, 0f);
                    UiPaperKitCommon.StylePaperRowButton(restartTr, kit, boldFont, UiPaperKitCommon.SurfacePaper, UiPaperKitCommon.InkPrimary, 14.5f);
                    TMP_Text restartLabel = restartTr.GetComponentInChildren<TMP_Text>(true);
                    if (restartLabel != null) restartLabel.text = "重新开始";
                    restartBtn = restartTr.GetComponent<Button>();
                }

                Button settingsBtn = null;
                if (settingsTr != null)
                {
                    settingsTr.SetParent(bodyRt, false);
                    ConfigureLayoutElement(settingsTr.gameObject, -1f, 44f, 1f, 0f);
                    UiPaperKitCommon.StylePaperRowButton(settingsTr, kit, boldFont, UiPaperKitCommon.SurfacePaper, UiPaperKitCommon.InkPrimary, 14.5f);
                    TMP_Text settingsLabel = settingsTr.GetComponentInChildren<TMP_Text>(true);
                    if (settingsLabel != null) settingsLabel.text = "设置";
                    settingsBtn = settingsTr.GetComponent<Button>();
                }

                Button mainMenuBtn = null;
                TMP_Text mainMenuLabel = null;
                if (mainMenuTr != null)
                {
                    mainMenuTr.SetParent(bodyRt, false);
                    ConfigureLayoutElement(mainMenuTr.gameObject, -1f, 44f, 1f, 0f);
                    // 常态纯纸白 + 炭墨字，仅悬停时转朱红描边与深朱红字（对齐 HTML .lp-action-btn.is-danger）
                    UiPaperKitCommon.StylePaperRowButton(mainMenuTr, kit, boldFont, UiPaperKitCommon.SurfacePaper, UiPaperKitCommon.InkPrimary, 14.5f);
                    mainMenuLabel = mainMenuTr.GetComponentInChildren<TMP_Text>(true);
                    if (mainMenuLabel != null) mainMenuLabel.text = "返回主菜单";
                    mainMenuBtn = mainMenuTr.GetComponent<Button>();
                    if (mainMenuBtn != null) mainMenuBtn.transition = Selectable.Transition.None;

                    Image mmBg = mainMenuTr.GetComponent<Image>();
                    Transform mmOutlineTr = mainMenuTr.Find("RowOutline");
                    Image mmOutline = mmOutlineTr != null ? mmOutlineTr.GetComponent<Image>() : null;
                    var dangerHover = EnsureComponent<PaperDangerActionHoverView>(mainMenuTr.gameObject);
                    var dhSo = new SerializedObject(dangerHover);
                    BootSetupCommon.AssignObject(dhSo, "backgroundImage", mmBg);
                    BootSetupCommon.AssignObject(dhSo, "outlineImage", mmOutline);
                    BootSetupCommon.AssignObject(dhSo, "labelText", mainMenuLabel);
                    dhSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(dangerHover);
                }

                TMP_Text warningTmp = null;
                if (warningTr != null)
                {
                    warningTr.SetParent(bodyRt, false);
                    warningTmp = warningTr.GetComponent<TMP_Text>();
                    if (warningTmp != null)
                    {
                        warningTmp.text = "当前进度不会保存";
                        warningTmp.characterSpacing = 4f;
                        UiPaperKitCommon.StyleTmpText(warningTmp, regularFont, 12.5f, UiPaperKitCommon.InkMuted, TextAlignmentOptions.Center, true);
                    }
                    ConfigureLayoutElement(warningTr.gameObject, -1f, 22f, 1f, 0f);
                }

                // 底栏 (.lp-footer: 左“局内菜单” + 右“Esc 返回”)
                UiPaperKitCommon.CreateLayoutDivider(cardRoot, "FooterDivider");
                RectTransform footerRt = CreateLayoutContainer(cardRoot, "Footer", false, new RectOffset(28, 28, 12, 16), 8f);
                TMP_Text footLeft = BootSetupCommon.CreateTmpChild(footerRt, "FooterLeft", "局内菜单", regularFont, 12f, UiPaperKitCommon.InkMuted, TextAlignmentOptions.MidlineLeft);
                footLeft.characterSpacing = 6f;
                ConfigureLayoutElement(footLeft.gameObject, -1f, 20f, 1f, 0f);

                TMP_Text footRight = BootSetupCommon.CreateTmpChild(footerRt, "FooterRight", "Esc 返回", regularFont, 12f, UiPaperKitCommon.InkMuted, TextAlignmentOptions.MidlineRight);
                footRight.characterSpacing = 4f;
                ConfigureLayoutElement(footRight.gameObject, 96f, 20f, 0f, 0f);

                UiPaperKitCommon.AssignLetterpressTexts(modalRefs, titleTmp, warningTmp);

                var pauseRefs = EnsureComponent<ArenaPausePaperViewRefs>(root);
                var so = new SerializedObject(pauseRefs);
                BootSetupCommon.AssignObject(so, "modalRefs", modalRefs);
                BootSetupCommon.AssignObject(so, "titleText", titleTmp);
                BootSetupCommon.AssignObject(so, "resumeButton", resumeBtn);
                BootSetupCommon.AssignObject(so, "restartButton", restartBtn);
                BootSetupCommon.AssignObject(so, "settingsButton", settingsBtn);
                BootSetupCommon.AssignObject(so, "mainMenuButton", mainMenuBtn);
                BootSetupCommon.AssignObject(so, "mainMenuButtonLabel", mainMenuLabel);
                BootSetupCommon.AssignObject(so, "noSaveWarningText", warningTmp);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(pauseRefs);

                UiPaperKitCommon.SetLayerRecursive(root, root.layer);
                FinalizeAndSavePrefab(root, ArenaPausePanelPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // =========================================================
        // E2. Arena/ResultPanel.prefab（1600x900 舞台，500px 宽，3 态自适应底栏 + 结构化等待行）
        // =========================================================
        private static void UpdateArenaResultPanelPrefab(
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            UiPaperKitCommon.PaperKitSprites kit)
        {
            if (!File.Exists(ArenaResultPanelPath))
            {
                throw new FileNotFoundException("未找到局内结算预制体: " + ArenaResultPanelPath, ArenaResultPanelPath);
            }

            GameObject root = PrefabUtility.LoadPrefabContents(ArenaResultPanelPath);
            try
            {
                Transform resultTextTr = BootSetupCommon.FindDeepChild(root.transform, "ResultText");
                Transform resultCoinsTr = BootSetupCommon.FindDeepChild(root.transform, "ResultCoins");
                Transform restartTr = BootSetupCommon.FindDeepChild(root.transform, "RestartButton");
                Transform mainMenuTr = BootSetupCommon.FindDeepChild(root.transform, "MainMenuButton");

                Transform[] rescued = { resultTextTr, resultCoinsTr, restartTr, mainMenuTr };
                for (int i = 0; i < rescued.Length; i++)
                {
                    if (rescued[i] != null) rescued[i].SetParent(root.transform, false);
                }

                UiPaperKitCommon.BuildLetterpressShell(
                    root,
                    kit,
                    UiPaperKitCommon.DefaultReferenceSize,
                    new Vector2(500f, 340f),
                    UiPaperKitCommon.Amber,
                    out _,
                    out RectTransform cardRoot,
                    out LetterpressModalViewRefs modalRefs);

                var cardVlg = cardRoot.gameObject.AddComponent<VerticalLayoutGroup>();
                cardVlg.padding = new RectOffset(0, 0, 4, 0);
                cardVlg.spacing = 0f;
                cardVlg.childAlignment = TextAnchor.UpperCenter;
                cardVlg.childControlWidth = true;
                cardVlg.childControlHeight = true;
                cardVlg.childForceExpandWidth = true;
                cardVlg.childForceExpandHeight = false;

                var cardFitter = cardRoot.gameObject.AddComponent<ContentSizeFitter>();
                cardFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                cardFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                // 顶栏 (.lp-header: 左对齐 21px Bold)
                RectTransform headerRt = CreateLayoutContainer(cardRoot, "Header", false, new RectOffset(28, 28, 18, 14), 0f);
                TMP_Text resultTitleTmp = null;
                if (resultTextTr != null)
                {
                    resultTextTr.SetParent(headerRt, false);
                    resultTitleTmp = resultTextTr.GetComponent<TMP_Text>();
                    if (resultTitleTmp != null)
                    {
                        resultTitleTmp.text = "游戏胜利";
                        resultTitleTmp.characterSpacing = 8f;
                        UiPaperKitCommon.StyleTmpText(resultTitleTmp, boldFont, 21f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft, false);
                    }
                    ConfigureLayoutElement(resultTextTr.gameObject, -1f, 28f, 1f, 0f);
                }

                UiPaperKitCommon.CreateLayoutDivider(cardRoot, "TopDivider");

                // 正文区 (.lp-body)
                RectTransform bodyRt = CreateLayoutContainer(cardRoot, "Body", true, new RectOffset(28, 28, 18, 18), 8f);

                // 单人英雄比分文本（支持 16px / 32px TMP 富文本）
                TMP_Text resultSummaryTmp = null;
                if (resultCoinsTr != null)
                {
                    resultCoinsTr.SetParent(bodyRt, false);
                    resultSummaryTmp = resultCoinsTr.GetComponent<TMP_Text>();
                    if (resultSummaryTmp != null)
                    {
                        resultSummaryTmp.richText = true;
                        resultSummaryTmp.text = "<size=16>金币： </size><size=32><color=#B67406>10 / 10</color></size>";
                        UiPaperKitCommon.StyleTmpText(resultSummaryTmp, boldFont, 18f, UiPaperKitCommon.InkSecondary, TextAlignmentOptions.Center, true);
                    }
                    ConfigureLayoutElement(resultCoinsTr.gameObject, -1f, 64f, 1f, 0f);
                }

                // 联机排名表（默认透明 + 底部 1px 细线 + 4px 内缩阵营色条；仅本地玩家高亮 #FAF8F2 纸卡 + 阴影）
                RectTransform lanRankRt = CreateLayoutContainer(bodyRt, "LanRankingContainer", true, new RectOffset(0, 0, 0, 0), 8f);
                var lanRows = new ArenaResultRankingRowView[4];
                for (int i = 0; i < 4; i++)
                {
                    lanRows[i] = CreateLanRankingRow(lanRankRt, i, kit, boldFont, regularFont);
                }
                lanRankRt.gameObject.SetActive(false);

                // 联机等待返回房间结构化 4 行（8px 阵营圆点 + 席位名 + 右侧翠绿已返回 / 灰结算中…）
                RectTransform lanWaitRt = CreateLayoutContainer(bodyRt, "LanWaitingContainer", true, new RectOffset(0, 0, 0, 0), 4f);
                var waitRowRoots = new GameObject[4];
                var waitDots = new Image[4];
                var waitNames = new TMP_Text[4];
                var waitStatuses = new TMP_Text[4];
                for (int i = 0; i < 4; i++)
                {
                    CreateLanWaitingRow(lanWaitRt, i, kit, boldFont, out waitRowRoots[i], out waitDots[i], out waitNames[i], out waitStatuses[i]);
                }
                lanWaitRt.gameObject.SetActive(false);

                // 底栏 (.lp-footer: 3 态自适应)
                UiPaperKitCommon.CreateLayoutDivider(cardRoot, "FooterDivider");
                RectTransform footerRt = CreateLayoutContainer(cardRoot, "Footer", false, new RectOffset(28, 28, 14, 18), 12f);
                var footerHlg = footerRt.GetComponent<HorizontalLayoutGroup>();
                footerHlg.childAlignment = TextAnchor.MiddleCenter;
                footerHlg.childControlHeight = false;

                // MainMenuButton：内含可切换的钴蓝六边形底与 ROOM 英文副标，可在单人无框/联机钴蓝Hex/等待无框朱红之间 3 态无缝切换
                Button mainMenuBtn = null;
                TMP_Text mainMenuLabel = null;
                GameObject mainMenuHexBgObj = null;
                TMP_Text mainMenuEnLbl = null;
                HorizontalLayoutGroup mainMenuContentRow = null;
                LayoutElement mainMenuLe = null;
                if (mainMenuTr != null)
                {
                    mainMenuTr.SetParent(footerRt, false);
                    UiPaperKitCommon.CenterRect(mainMenuTr as RectTransform, Vector2.zero, new Vector2(172f, 40f));
                    UiPaperKitCommon.StyleHexButton(mainMenuTr, kit, boldFont, regularFont, "返回房间", "ROOM", true, true);
                    mainMenuBtn = mainMenuTr.GetComponent<Button>();
                    mainMenuLe = ConfigureLayoutElement(mainMenuTr.gameObject, 112f, 36f, 0f, 0f);

                    Transform visualRoot = mainMenuTr.Find("VisualRoot");
                    if (visualRoot != null)
                    {
                        Transform hexBg = visualRoot.Find("HexBg");
                        if (hexBg != null) mainMenuHexBgObj = hexBg.gameObject;
                        Transform contentRow = visualRoot.Find("ContentRow");
                        if (contentRow != null)
                        {
                            mainMenuContentRow = contentRow.GetComponent<HorizontalLayoutGroup>();
                            Transform enTr = contentRow.Find("EnLabel");
                            if (enTr != null) mainMenuEnLbl = enTr.GetComponent<TMP_Text>();
                            TMP_Text[] tmps = contentRow.GetComponentsInChildren<TMP_Text>(true);
                            for (int i = 0; i < tmps.Length; i++)
                            {
                                if (tmps[i].name != "EnLabel")
                                {
                                    mainMenuLabel = tmps[i];
                                    break;
                                }
                            }
                        }
                    }
                    if (mainMenuLabel == null) mainMenuLabel = mainMenuTr.GetComponentInChildren<TMP_Text>(true);
                }

                // 弹性间隔
                var spacerGo = new GameObject("FooterSpacer", typeof(RectTransform));
                spacerGo.transform.SetParent(footerRt, false);
                var spacerRt = spacerGo.GetComponent<RectTransform>();
                spacerRt.sizeDelta = new Vector2(12f, 10f);
                ConfigureLayoutElement(spacerGo, 8f, 10f, 1f, 0f);

                Button restartBtn = null;
                if (restartTr != null)
                {
                    restartTr.SetParent(footerRt, false);
                    UiPaperKitCommon.CenterRect(restartTr as RectTransform, Vector2.zero, new Vector2(168f, 40f));
                    ConfigureLayoutElement(restartTr.gameObject, 168f, 40f, 0f, 0f);
                    UiPaperKitCommon.StyleHexButton(restartTr, kit, boldFont, regularFont, "再来一局", "RETRY", false, true);
                    restartBtn = restartTr.GetComponent<Button>();
                }

                UiPaperKitCommon.AssignLetterpressTexts(modalRefs, resultTitleTmp, resultSummaryTmp);

                var resultRefs = EnsureComponent<ArenaResultPaperViewRefs>(root);
                var so = new SerializedObject(resultRefs);
                BootSetupCommon.AssignObject(so, "modalRefs", modalRefs);
                BootSetupCommon.AssignObject(so, "resultTitleText", resultTitleTmp);
                BootSetupCommon.AssignObject(so, "resultSummaryText", resultSummaryTmp);
                BootSetupCommon.AssignObject(so, "restartButton", restartBtn);
                BootSetupCommon.AssignObject(so, "mainMenuButton", mainMenuBtn);
                BootSetupCommon.AssignObject(so, "mainMenuButtonLabel", mainMenuLabel);
                BootSetupCommon.AssignObject(so, "lanRankingContainer", lanRankRt.gameObject);
                BootSetupCommon.AssignArray(so, "lanRankingRows", lanRows);
                BootSetupCommon.AssignObject(so, "lanWaitingContainer", lanWaitRt.gameObject);
                BootSetupCommon.AssignArray(so, "lanWaitingRowRoots", waitRowRoots);
                BootSetupCommon.AssignArray(so, "lanWaitingDots", waitDots);
                BootSetupCommon.AssignArray(so, "lanWaitingNames", waitNames);
                BootSetupCommon.AssignArray(so, "lanWaitingStatuses", waitStatuses);
                BootSetupCommon.AssignObject(so, "mainMenuHexBgObject", mainMenuHexBgObj);
                BootSetupCommon.AssignObject(so, "mainMenuEnLabel", mainMenuEnLbl);
                BootSetupCommon.AssignObject(so, "mainMenuLayoutElement", mainMenuLe);
                BootSetupCommon.AssignObject(so, "footerSpacer", spacerRt);
                BootSetupCommon.AssignObject(so, "mainMenuContentRow", mainMenuContentRow);
                so.ApplyModifiedPropertiesWithoutUndo();
                resultRefs.ApplyFooterMode(ArenaResultPaperViewRefs.FooterModeSinglePlayer);
                EditorUtility.SetDirty(resultRefs);

                UiPaperKitCommon.SetLayerRecursive(root, root.layer);
                FinalizeAndSavePrefab(root, ArenaResultPanelPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static ArenaResultRankingRowView CreateLanRankingRow(
            Transform parent,
            int index,
            UiPaperKitCommon.PaperKitSprites kit,
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont)
        {
            var rowGo = new GameObject("LanRankRow_" + index, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ArenaResultRankingRowView));
            rowGo.transform.SetParent(parent, false);
            ConfigureLayoutElement(rowGo, -1f, 44f, 1f, 0f);

            var rowBg = rowGo.GetComponent<Image>();
            rowBg.sprite = kit.CardSmFill;
            rowBg.type = kit.CardSmFill != null ? Image.Type.Sliced : Image.Type.Simple;
            rowBg.color = new Color(0.980f, 0.973f, 0.949f, 0f);
            rowBg.raycastTarget = false;

            Image rowShadow = BootSetupCommon.CreateImageChild(rowGo.transform, "RowShadow", Color.white, kit.CardShadow);
            rowShadow.type = kit.CardShadow != null ? Image.Type.Sliced : Image.Type.Simple;
            rowShadow.raycastTarget = false;
            rowShadow.rectTransform.anchorMin = Vector2.zero;
            rowShadow.rectTransform.anchorMax = Vector2.one;
            rowShadow.rectTransform.offsetMin = new Vector2(-12f, -14f);
            rowShadow.rectTransform.offsetMax = new Vector2(12f, 8f);
            rowShadow.enabled = false;
            rowShadow.transform.SetAsFirstSibling();

            // 左侧内缩 4px 阵营竖条 (top/bottom 7px)
            Image accentImg = BootSetupCommon.CreateImageChild(rowGo.transform, "AccentBar", FactionDotColors[index % FactionDotColors.Length], null);
            accentImg.raycastTarget = false;
            RectTransform accentRt = accentImg.rectTransform;
            accentRt.anchorMin = new Vector2(0f, 0f);
            accentRt.anchorMax = new Vector2(0f, 1f);
            accentRt.pivot = new Vector2(0f, 0.5f);
            accentRt.offsetMin = new Vector2(0f, 7f);
            accentRt.offsetMax = new Vector2(4f, -7f);

            // 底部 1px 浅分割细线
            Image bottomRule = BootSetupCommon.CreateImageChild(rowGo.transform, "BottomDivider", RowSubtleDivider, null);
            bottomRule.raycastTarget = false;
            RectTransform ruleRt = bottomRule.rectTransform;
            ruleRt.anchorMin = new Vector2(0f, 0f);
            ruleRt.anchorMax = new Vector2(1f, 0f);
            ruleRt.pivot = new Vector2(0.5f, 0f);
            ruleRt.anchoredPosition = Vector2.zero;
            ruleRt.sizeDelta = new Vector2(0f, 1f);

            // 保留 rankText 引用以 100% 通过契约测试，但默认不显示 #1 前缀（HTML 使用 "1. 你" 格式）
            TMP_Text rankTmp = BootSetupCommon.CreateTmpChild(rowGo.transform, "RankText", string.Empty, boldFont, 14f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft);
            SetRowHorizontalRect(rankTmp.rectTransform, 14f, 18f);
            rankTmp.gameObject.SetActive(false);

            TMP_Text nameTmp = BootSetupCommon.CreateTmpChild(rowGo.transform, "NameText", (index + 1) + ". 玩家 " + (index + 1), boldFont, 14.5f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft);
            nameTmp.enableWordWrapping = false;
            nameTmp.overflowMode = TextOverflowModes.Ellipsis;
            SetRowHorizontalRect(nameTmp.rectTransform, 18f, 256f);

            TMP_Text coinsTmp = BootSetupCommon.CreateTmpChild(rowGo.transform, "CoinsText", "0 币", boldFont, 13.5f, UiPaperKitCommon.AmberDeep, TextAlignmentOptions.MidlineRight);
            coinsTmp.enableWordWrapping = false;
            SetRowHorizontalRect(coinsTmp.rectTransform, 260f, 348f);

            TMP_Text statusTmp = BootSetupCommon.CreateTmpChild(rowGo.transform, "StatusText", "比赛中", regularFont, 12.5f, UiPaperKitCommon.InkMuted, TextAlignmentOptions.MidlineRight);
            statusTmp.enableWordWrapping = false;
            SetRowHorizontalRect(statusTmp.rectTransform, 354f, 434f);

            var rowView = rowGo.GetComponent<ArenaResultRankingRowView>();
            var so = new SerializedObject(rowView);
            BootSetupCommon.AssignObject(so, "accentBar", accentImg);
            BootSetupCommon.AssignObject(so, "rankText", rankTmp);
            BootSetupCommon.AssignObject(so, "nameText", nameTmp);
            BootSetupCommon.AssignObject(so, "coinsText", coinsTmp);
            BootSetupCommon.AssignObject(so, "statusText", statusTmp);
            BootSetupCommon.AssignObject(so, "rowBackgroundImage", rowBg);
            BootSetupCommon.AssignObject(so, "rowShadowImage", rowShadow);
            BootSetupCommon.AssignObject(so, "bottomDividerImage", bottomRule);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rowView);
            return rowView;
        }

        private static void CreateLanWaitingRow(
            Transform parent,
            int index,
            UiPaperKitCommon.PaperKitSprites kit,
            TMP_FontAsset boldFont,
            out GameObject rowRoot,
            out Image dotImg,
            out TMP_Text nameTmp,
            out TMP_Text statusTmp)
        {
            var rowGo = new GameObject("LanWaitRow_" + index, typeof(RectTransform));
            rowGo.transform.SetParent(parent, false);
            ConfigureLayoutElement(rowGo, -1f, 38f, 1f, 0f);
            rowRoot = rowGo;

            dotImg = BootSetupCommon.CreateImageChild(rowGo.transform, "WaitDot", FactionDotColors[index % FactionDotColors.Length], kit.SliderKnob);
            dotImg.preserveAspect = true;
            dotImg.raycastTarget = false;
            dotImg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            dotImg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            dotImg.rectTransform.pivot = new Vector2(0f, 0.5f);
            dotImg.rectTransform.anchoredPosition = new Vector2(4f, 0f);
            dotImg.rectTransform.sizeDelta = new Vector2(8f, 8f);

            nameTmp = BootSetupCommon.CreateTmpChild(rowGo.transform, "WaitName", "席位 " + (index + 1), boldFont, 14f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft);
            nameTmp.enableWordWrapping = false;
            SetRowHorizontalRect(nameTmp.rectTransform, 24f, 290f);

            statusTmp = BootSetupCommon.CreateTmpChild(rowGo.transform, "WaitStatus", "结算中…", boldFont, 12.5f, UiPaperKitCommon.InkMuted, TextAlignmentOptions.MidlineRight);
            statusTmp.enableWordWrapping = false;
            SetRowHorizontalRect(statusTmp.rectTransform, 296f, 440f);

            Image bottomRule = BootSetupCommon.CreateImageChild(rowGo.transform, "BottomDivider", RowSubtleDivider, null);
            bottomRule.raycastTarget = false;
            RectTransform ruleRt = bottomRule.rectTransform;
            ruleRt.anchorMin = new Vector2(0f, 0f);
            ruleRt.anchorMax = new Vector2(1f, 0f);
            ruleRt.pivot = new Vector2(0.5f, 0f);
            ruleRt.anchoredPosition = Vector2.zero;
            ruleRt.sizeDelta = new Vector2(0f, 1f);
        }

        private static void SetRowHorizontalRect(RectTransform rt, float leftPx, float rightPx)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.offsetMin = new Vector2(leftPx, 0f);
            rt.offsetMax = new Vector2(rightPx, 0f);
        }

        // =========================================================
        // E3. Common/TouchLayoutEditorPanel.prefab（透明通透 + 贴顶 2 行 920×86 条 + 纸艺手柄重绘）
        // =========================================================
        private static void UpdateTouchLayoutEditorPanelPrefab(
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            UiPaperKitCommon.PaperKitSprites kit)
        {
            if (!File.Exists(TouchLayoutEditorPrefabPath))
            {
                throw new FileNotFoundException("未找到触屏布局编辑器预制体: " + TouchLayoutEditorPrefabPath, TouchLayoutEditorPrefabPath);
            }

            GameObject root = PrefabUtility.LoadPrefabContents(TouchLayoutEditorPrefabPath);
            try
            {
                // 铁律：严禁在根节点或 Handle0..4 上挂载 BootProportionalStageFitter
                BootProportionalStageFitter strayRootFitter = root.GetComponent<BootProportionalStageFitter>();
                if (strayRootFitter != null) UnityEngine.Object.DestroyImmediate(strayRootFitter);

                BootSetupCommon.StretchFull(root.GetComponent<RectTransform>());
                Image rootImg = root.GetComponent<Image>();
                if (rootImg == null) rootImg = root.AddComponent<Image>();
                rootImg.sprite = null;
                rootImg.type = Image.Type.Simple;
                // 1:1 HTML .screen-touch-editor：纯透明背景，赛场实景完全通透
                rootImg.color = new Color(0f, 0f, 0f, 0f);
                rootImg.raycastTarget = true;

                // 确保 HUDPreview 与 Handle0..4 100% 保持为根直接子节点，并全面纸艺重塑 5 个手柄
                Transform hudPreviewTr = root.transform.Find("HUDPreview");
                if (hudPreviewTr != null)
                {
                    hudPreviewTr.SetAsFirstSibling();
                    ReplaceFontsRecursive(hudPreviewTr, boldFont, regularFont);
                }

                var handleBorders = new Image[5];
                Image moveRingBorderImg = null;
                for (int i = 0; i < 5; i++)
                {
                    Transform handleTr = root.transform.Find("Handle" + i);
                    if (handleTr == null)
                    {
                        throw new InvalidOperationException("TouchLayoutEditorPanel 缺少直接子节点 Handle" + i);
                    }
                    BootProportionalStageFitter strayHandleFitter = handleTr.GetComponent<BootProportionalStageFitter>();
                    if (strayHandleFitter != null) UnityEngine.Object.DestroyImmediate(strayHandleFitter);

                    ReskinTouchHandle(handleTr, i, kit, boldFont, regularFont, out Image selBorder, out Image ringBorder);
                    handleBorders[i] = selBorder;
                    if (i == 0) moveRingBorderImg = ringBorder;
                }

                // 原地救出全部工具栏控件（含 Select0..4）
                Transform titleTr = BootSetupCommon.FindDeepChild(root.transform, "Title");
                var selectTrs = new Transform[5];
                for (int i = 0; i < 5; i++)
                {
                    selectTrs[i] = BootSetupCommon.FindDeepChild(root.transform, "Select" + i);
                    if (selectTrs[i] != null) selectTrs[i].SetParent(root.transform, false);
                }
                Transform selectedTr = BootSetupCommon.FindDeepChild(root.transform, "Selected");
                Transform sizeSliderTr = BootSetupCommon.FindDeepChild(root.transform, "SizeSlider");
                Transform joystickToggleTr = BootSetupCommon.FindDeepChild(root.transform, "JoystickModeToggle");
                Transform statusTr = BootSetupCommon.FindDeepChild(root.transform, "Status");
                Transform resetTr = BootSetupCommon.FindDeepChild(root.transform, "ResetButton");
                Transform cancelTr = BootSetupCommon.FindDeepChild(root.transform, "CancelButton");
                Transform saveTr = BootSetupCommon.FindDeepChild(root.transform, "SaveButton");

                Transform[] rescuedToolbar =
                {
                    titleTr, selectedTr, sizeSliderTr, joystickToggleTr, statusTr, resetTr, cancelTr, saveTr
                };
                for (int i = 0; i < rescuedToolbar.Length; i++)
                {
                    if (rescuedToolbar[i] != null) rescuedToolbar[i].SetParent(root.transform, false);
                }

                // ToolbarStageBox（无 Image、位于 Handle0..4 之前）：锚定顶部居中 + CornerProportional(1600×900)，彻底消除 107.5px 下坠
                BootSetupCommon.DestroyChildIfFound(root.transform, "ToolbarStageBox");
                var toolbarStageGo = new GameObject("ToolbarStageBox", typeof(RectTransform), typeof(BootProportionalStageFitter));
                toolbarStageGo.transform.SetParent(root.transform, false);
                if (hudPreviewTr != null) hudPreviewTr.SetAsFirstSibling();
                toolbarStageGo.transform.SetSiblingIndex(hudPreviewTr != null ? 1 : 0);
                for (int i = 0; i < 5; i++)
                {
                    Transform handleTr = root.transform.Find("Handle" + i);
                    if (handleTr != null) handleTr.SetAsLastSibling();
                }

                var toolbarStageRt = toolbarStageGo.GetComponent<RectTransform>();
                toolbarStageRt.anchorMin = new Vector2(0.5f, 1f);
                toolbarStageRt.anchorMax = new Vector2(0.5f, 1f);
                toolbarStageRt.pivot = new Vector2(0.5f, 1f);
                toolbarStageRt.anchoredPosition = new Vector2(0f, -16f);
                toolbarStageRt.sizeDelta = new Vector2(920f, 86f);
                toolbarStageRt.localScale = Vector3.one;

                var toolbarFitter = toolbarStageGo.GetComponent<BootProportionalStageFitter>();
                toolbarFitter.Configure(BootProportionalStageFitter.FitMode.CornerProportional, UiPaperKitCommon.DefaultReferenceSize, 0.65f, 1.25f);
                toolbarFitter.ConfigureSafeArea(true);

                var toolbarCardGo = new GameObject("ToolbarCard", typeof(RectTransform));
                toolbarCardGo.transform.SetParent(toolbarStageRt, false);
                var toolbarCardRt = toolbarCardGo.GetComponent<RectTransform>();
                BootSetupCommon.StretchFull(toolbarCardRt);

                UiPaperKitCommon.CreateCardChromeLayers(
                    toolbarCardRt,
                    kit,
                    UiPaperKitCommon.Cobalt,
                    out _,
                    out _,
                    out _,
                    out _,
                    out _,
                    3f,
                    12f);

                // 保留旧 Title 节点（不销毁 fileID）但隐藏以复刻 HTML 紧凑 2 行工具条
                if (titleTr != null)
                {
                    titleTr.SetParent(toolbarCardRt, false);
                    ReplaceFontsRecursive(titleTr, boldFont, regularFont);
                    titleTr.gameObject.SetActive(false);
                }

                // --- 第一行（Y = -25）：5 枚无框钴蓝底线页签 + 内联尺寸与标尺滑条 + 平推摇杆开关 ---
                float[] tabX = { -406f, -326f, -260f, -194f, -128f };
                float[] tabW = { 72f, 72f, 46f, 72f, 46f };
                var selectorBackgrounds = new Image[5];
                var selectorAccentBars = new Image[5];
                var selectorLabels = new TMP_Text[5];
                for (int i = 0; i < 5; i++)
                {
                    Transform selTr = selectTrs[i];
                    if (selTr == null) continue;
                    selTr.SetParent(toolbarCardRt, false);
                    TopCenterRect(selTr as RectTransform, new Vector2(tabX[i], -25f), new Vector2(tabW[i], 28f));

                    var bgImg = selTr.GetComponent<Image>();
                    if (bgImg != null)
                    {
                        bgImg.sprite = null;
                        bgImg.type = Image.Type.Simple;
                        bgImg.color = new Color(1f, 1f, 1f, 0f);
                        bgImg.raycastTarget = true;
                    }
                    selectorBackgrounds[i] = bgImg;

                    var selBtn = selTr.GetComponent<Button>();
                    if (selBtn != null)
                    {
                        selBtn.transition = Selectable.Transition.None;
                        selBtn.targetGraphic = bgImg;
                    }

                    BootSetupCommon.DestroyChildIfFound(selTr, "AccentBar");
                    var accentBar = BootSetupCommon.CreateImageChild(selTr, "AccentBar", UiPaperKitCommon.Cobalt, null);
                    accentBar.raycastTarget = false;
                    var barRt = accentBar.rectTransform;
                    barRt.anchorMin = new Vector2(0f, 0f);
                    barRt.anchorMax = new Vector2(1f, 0f);
                    barRt.pivot = new Vector2(0.5f, 0f);
                    barRt.anchoredPosition = Vector2.zero;
                    barRt.sizeDelta = new Vector2(0f, 2f);
                    accentBar.gameObject.SetActive(i == 0);
                    selectorAccentBars[i] = accentBar;

                    TMP_Text selLbl = selTr.GetComponentInChildren<TMP_Text>(true);
                    if (selLbl != null)
                    {
                        BootSetupCommon.StretchFull(selLbl.rectTransform);
                        selLbl.rectTransform.offsetMin = new Vector2(0f, 3f);
                        UiPaperKitCommon.StyleTmpText(
                            selLbl,
                            boldFont,
                            13f,
                            i == 0 ? UiPaperKitCommon.Cobalt : UiPaperKitCommon.InkMuted,
                            TextAlignmentOptions.Center,
                            false);
                    }
                    selectorLabels[i] = selLbl;

                    UiPaperKitCommon.ApplyPaperFocusHighlight(selTr);
                }

                TMP_Text selectedTmp = PlaceTopAnchoredText(
                    selectedTr,
                    toolbarCardRt,
                    new Vector2(-18f, -25f),
                    new Vector2(126f, 26f),
                    boldFont,
                    12.5f,
                    UiPaperKitCommon.InkSecondary,
                    TextAlignmentOptions.MidlineRight,
                    false);

                if (sizeSliderTr != null)
                {
                    sizeSliderTr.SetParent(toolbarCardRt, false);
                    TopCenterRect(sizeSliderTr as RectTransform, new Vector2(150f, -25f), new Vector2(188f, 22f));
                    UiPaperKitCommon.StylePaperSlider(sizeSliderTr, kit, UiPaperKitCommon.Cobalt);
                }

                if (joystickToggleTr != null)
                {
                    joystickToggleTr.SetParent(toolbarCardRt, false);
                    TopCenterRect(joystickToggleTr as RectTransform, new Vector2(354f, -25f), new Vector2(176f, 26f));
                    StyleTouchJoystickRockerToggle(joystickToggleTr, kit, boldFont, regularFont);
                }

                // --- 第二行（Y = -63）：左状态提示 + 右无框恢复默认/取消 + 钴蓝小六边形保存 ---
                TMP_Text statusTmp = PlaceTopAnchoredText(
                    statusTr,
                    toolbarCardRt,
                    new Vector2(-170f, -63f),
                    new Vector2(544f, 24f),
                    regularFont,
                    12.5f,
                    UiPaperKitCommon.InkMuted,
                    TextAlignmentOptions.MidlineLeft,
                    false);
                if (statusTmp != null) statusTmp.overflowMode = TextOverflowModes.Ellipsis;

                if (resetTr != null)
                {
                    resetTr.SetParent(toolbarCardRt, false);
                    TopCenterRect(resetTr as RectTransform, new Vector2(176f, -63f), new Vector2(76f, 30f));
                    UiPaperKitCommon.StyleGhostButton(resetTr, boldFont, UiPaperKitCommon.InkSecondary, UiPaperKitCommon.InkPrimary, 13f, TextAlignmentOptions.Center);
                    TMP_Text lbl = resetTr.GetComponentInChildren<TMP_Text>(true);
                    if (lbl != null) lbl.text = "恢复默认";
                }

                if (cancelTr != null)
                {
                    cancelTr.SetParent(toolbarCardRt, false);
                    TopCenterRect(cancelTr as RectTransform, new Vector2(260f, -63f), new Vector2(60f, 30f));
                    UiPaperKitCommon.StyleGhostButton(cancelTr, boldFont, UiPaperKitCommon.InkSecondary, UiPaperKitCommon.InkPrimary, 13f, TextAlignmentOptions.Center);
                    TMP_Text lbl = cancelTr.GetComponentInChildren<TMP_Text>(true);
                    if (lbl != null) lbl.text = "取消";
                }

                if (saveTr != null)
                {
                    saveTr.SetParent(toolbarCardRt, false);
                    TopCenterRect(saveTr as RectTransform, new Vector2(376f, -63f), new Vector2(132f, 34f));
                    UiPaperKitCommon.StyleHexButton(saveTr, kit, boldFont, regularFont, "保存", "SAVE", true, true);
                }

                var toolbarRefs = EnsureComponent<TouchLayoutToolbarPaperViewRefs>(root);
                var refsSo = new SerializedObject(toolbarRefs);
                BootSetupCommon.AssignObject(refsSo, "toolbarCard", toolbarCardRt);
                BootSetupCommon.AssignArray(refsSo, "selectorBackgrounds", selectorBackgrounds);
                BootSetupCommon.AssignArray(refsSo, "selectorAccentBars", selectorAccentBars);
                BootSetupCommon.AssignArray(refsSo, "selectorLabels", selectorLabels);
                BootSetupCommon.AssignArray(refsSo, "handleBorders", handleBorders);
                BootSetupCommon.AssignObject(refsSo, "selectedLabel", selectedTmp);
                BootSetupCommon.AssignObject(refsSo, "statusLabel", statusTmp);
                BootSetupCommon.AssignObject(refsSo, "toolbarStageBox", toolbarStageRt);
                BootSetupCommon.AssignObject(refsSo, "moveRingBorderImage", moveRingBorderImg);
                BootSetupCommon.AssignObject(refsSo, "ringBorderSolidSprite", kit.TouchRingBorderSolid);
                BootSetupCommon.AssignObject(refsSo, "ringBorderDashedSprite", kit.TouchRingBorderDashed);
                SerializedProperty topMarginProp = refsSo.FindProperty("toolbarTopMargin");
                if (topMarginProp != null) topMarginProp.floatValue = 16f;
                refsSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(toolbarRefs);

                // 全树清除残留 SmileySans 字体
                ReplaceFontsRecursive(root.transform, boldFont, regularFont);
                UiPaperKitCommon.SetLayerRecursive(root, root.layer);
                ValidateTouchLayoutEditorPanelBindings(root);
                FinalizeAndSavePrefab(root, TouchLayoutEditorPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void StyleTouchJoystickRockerToggle(
            Transform toggleTr,
            UiPaperKitCommon.PaperKitSprites kit,
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont)
        {
            PaperRockerToggleView rocker = UiPaperKitCommon.StylePaperRockerToggle(
                toggleTr,
                kit,
                boldFont,
                regularFont,
                "摇杆：浮动",
                "摇杆：固定",
                false,
                null);

            // 复用既有 Label 节点（维持 TouchLayoutEditorPanel.joystickModeLabel 非空与唯一状态字）
            BootSetupCommon.DestroyChildIfFound(toggleTr, "RockerStateText");
            Transform existingLabelTr = toggleTr.Find("Label");
            TMP_Text stateTmp = null;
            if (existingLabelTr != null)
            {
                existingLabelTr.gameObject.SetActive(true);
                stateTmp = existingLabelTr.GetComponent<TMP_Text>();
                if (stateTmp != null)
                {
                    stateTmp.text = "摇杆：浮动";
                    UiPaperKitCommon.StyleTmpText(stateTmp, boldFont, 12.5f, UiPaperKitCommon.InkSecondary, TextAlignmentOptions.MidlineRight, false);
                    var rt = stateTmp.rectTransform;
                    rt.anchorMin = new Vector2(1f, 0.5f);
                    rt.anchorMax = new Vector2(1f, 0.5f);
                    rt.pivot = new Vector2(1f, 0.5f);
                    rt.anchoredPosition = new Vector2(-48f, 0f);
                    rt.sizeDelta = new Vector2(124f, 24f);
                }
            }

            if (rocker != null)
            {
                var so = new SerializedObject(rocker);
                if (stateTmp != null) BootSetupCommon.AssignObject(so, "stateText", stateTmp);
                so.FindProperty("onRailColor").colorValue = new Color(0.110f, 0.369f, 0.890f, 0.18f);
                so.FindProperty("onBorderColor").colorValue = UiPaperKitCommon.Cobalt;
                so.FindProperty("onPegColor").colorValue = UiPaperKitCommon.Cobalt;
                so.ApplyModifiedPropertiesWithoutUndo();
                rocker.RefreshImmediate();
                EditorUtility.SetDirty(rocker);
            }
        }

        private static void ReskinTouchHandle(
            Transform handleTr,
            int index,
            UiPaperKitCommon.PaperKitSprites kit,
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            out Image selectionBorderOut,
            out Image ringBorderOut)
        {
            bool isCircular = index <= 2; // Handle0 移动摇杆, Handle1 攻击摇杆, Handle2 冲刺
            bool isAttack = index == 1;

            // 1. 根底图（圆形纸底 / 10px 圆角矩形纸底）
            var rootImg = handleTr.GetComponent<Image>();
            if (rootImg != null)
            {
                if (isCircular)
                {
                    rootImg.sprite = kit.TouchRingFill;
                    rootImg.type = Image.Type.Simple;
                    rootImg.preserveAspect = true;
                }
                else
                {
                    rootImg.sprite = kit.TouchRectRounded;
                    rootImg.type = kit.TouchRectRounded != null ? Image.Type.Sliced : Image.Type.Simple;
                }
                rootImg.color = TouchHandlePaperFill;
                rootImg.raycastTarget = true;
            }

            // 2. 轮廓环（圆形实线/虚线 或 圆角矩形描边）
            BootSetupCommon.DestroyChildIfFound(handleTr, "RingBorder");
            Sprite borderSprite = isCircular
                ? (index == 0 ? kit.TouchRingBorderDashed : kit.TouchRingBorderSolid)
                : kit.TouchRectOutline;
            Color borderColor = isAttack ? TouchHandleBorderAttack : TouchHandleBorderInk;
            Image ringBorder = BootSetupCommon.CreateImageChild(handleTr, "RingBorder", borderColor, borderSprite);
            ringBorder.type = isCircular || borderSprite == null ? Image.Type.Simple : Image.Type.Sliced;
            ringBorder.preserveAspect = isCircular;
            ringBorder.raycastTarget = false;
            BootSetupCommon.StretchFull(ringBorder.rectTransform);
            ringBorder.transform.SetAsFirstSibling();
            ringBorderOut = ringBorder;

            // 3. 内部摇杆圆钮 Knob（Handle0 / Handle1）
            Transform knobTr = handleTr.Find("Knob");
            if (knobTr != null)
            {
                var knobImg = knobTr.GetComponent<Image>();
                if (knobImg != null)
                {
                    knobImg.sprite = kit.TouchKnobCircle;
                    knobImg.type = Image.Type.Simple;
                    knobImg.preserveAspect = true;
                    knobImg.color = isAttack ? TouchAttackKnobTint : UiPaperKitCommon.KeycapPaper;
                    knobImg.raycastTarget = false;
                }
                if (knobTr is RectTransform knobRt)
                {
                    knobRt.sizeDelta = new Vector2(84f, 84f);
                }
            }

            // 4. 冲刺图标 Icon（Handle2）
            Transform iconTr = handleTr.Find("Icon");
            if (iconTr != null)
            {
                var iconImg = iconTr.GetComponent<Image>();
                if (iconImg != null)
                {
                    iconImg.color = UiPaperKitCommon.InkPrimary;
                    iconImg.raycastTarget = false;
                }
            }

            // 5. 下挂纸艺胶囊标签 Caption Background + Label
            Transform capBgTr = handleTr.Find("Caption Background");
            if (capBgTr != null)
            {
                var capImg = capBgTr.GetComponent<Image>();
                if (capImg != null)
                {
                    capImg.sprite = kit.CardSmFill;
                    capImg.type = kit.CardSmFill != null ? Image.Type.Sliced : Image.Type.Simple;
                    capImg.color = new Color(0.980f, 0.973f, 0.949f, 0.94f);
                    capImg.raycastTarget = false;
                }
                BootSetupCommon.DestroyChildIfFound(capBgTr, "CaptionOutline");
                Image capOutline = BootSetupCommon.CreateImageChild(capBgTr, "CaptionOutline", UiPaperKitCommon.InkLine, kit.CardSmOutline);
                capOutline.type = kit.CardSmOutline != null ? Image.Type.Sliced : Image.Type.Simple;
                capOutline.raycastTarget = false;
                BootSetupCommon.StretchFull(capOutline.rectTransform);
            }

            Transform lblTr = handleTr.Find("Label");
            if (lblTr != null)
            {
                var lblTmp = lblTr.GetComponent<TMP_Text>();
                if (lblTmp != null)
                {
                    float fontSize = isCircular ? 12f : (index == 3 ? 16f : 15f);
                    UiPaperKitCommon.StyleTmpText(lblTmp, boldFont, fontSize, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.Center, false);
                }
            }

            // 6. 选中态钴蓝光环（圆形用 TouchRing_Selected，圆角矩形用 TouchRect_Selected；均不拦截射线）
            BootSetupCommon.DestroyChildIfFound(handleTr, "SelectionBorder");
            Sprite selSprite = isCircular ? kit.TouchRingSelected : kit.TouchRectSelected;
            Image selBorder = BootSetupCommon.CreateImageChild(handleTr, "SelectionBorder", Color.white, selSprite);
            selBorder.type = isCircular || selSprite == null ? Image.Type.Simple : Image.Type.Sliced;
            selBorder.preserveAspect = isCircular;
            selBorder.raycastTarget = false;
            BootSetupCommon.StretchFull(selBorder.rectTransform);
            selBorder.transform.SetAsLastSibling();
            selBorder.gameObject.SetActive(index == 0);
            selectionBorderOut = selBorder;

            ReplaceFontsRecursive(handleTr, boldFont, regularFont);
        }

        private static void ValidateTouchLayoutEditorPanelBindings(GameObject root)
        {
            var editorPanel = root.GetComponent<TouchLayoutEditorPanel>();
            if (editorPanel == null)
            {
                throw new InvalidOperationException("TouchLayoutEditorPanel 预制体根缺少 TouchLayoutEditorPanel 组件。");
            }

            var so = new SerializedObject(editorPanel);
            string[] arrayNames = { "handles", "selectors" };
            for (int a = 0; a < arrayNames.Length; a++)
            {
                SerializedProperty arr = so.FindProperty(arrayNames[a]);
                if (arr == null || arr.arraySize != 5)
                {
                    throw new InvalidOperationException("TouchLayoutEditorPanel." + arrayNames[a] + " 必须包含 5 个元素。");
                }
                for (int i = 0; i < 5; i++)
                {
                    if (arr.GetArrayElementAtIndex(i).objectReferenceValue == null)
                    {
                        throw new InvalidOperationException("TouchLayoutEditorPanel." + arrayNames[a] + "[" + i + "] 不能为空。");
                    }
                }
            }

            string[] singleProps =
            {
                "sizeSlider", "selectedLabel", "statusLabel",
                "resetButton", "saveButton", "cancelButton",
                "joystickModeToggle", "joystickModeLabel"
            };
            for (int i = 0; i < singleProps.Length; i++)
            {
                SerializedProperty prop = so.FindProperty(singleProps[i]);
                if (prop == null || prop.objectReferenceValue == null)
                {
                    throw new InvalidOperationException("TouchLayoutEditorPanel." + singleProps[i] + " 不能为空。");
                }
            }
        }

        // =========================================================
        // E2b. Arena/SinglePlayerVictoryPanel.prefab（1600x900 舞台，700×76 贴底 36px 浮条）
        // =========================================================
        private static void UpdateSinglePlayerVictoryPanelPrefabAndScene(
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            UiPaperKitCommon.PaperKitSprites kit)
        {
            GameObject victoryPrefabAsset = CreateOrUpdateSinglePlayerVictoryPrefab(boldFont, regularFont, kit);
            AttachSinglePlayerVictoryPrefabToArenaScene(victoryPrefabAsset);
        }

        private static GameObject CreateOrUpdateSinglePlayerVictoryPrefab(
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            UiPaperKitCommon.PaperKitSprites kit)
        {
            bool existed = File.Exists(SinglePlayerVictoryPrefabPath);
            GameObject root = existed
                ? PrefabUtility.LoadPrefabContents(SinglePlayerVictoryPrefabPath)
                : new GameObject("SinglePlayerVictoryPanel", typeof(RectTransform));

            try
            {
                root.name = "SinglePlayerVictoryPanel";
                int uiLayer = LayerMask.NameToLayer("UI");
                if (uiLayer >= 0) root.layer = uiLayer;

                var rootRt = EnsureComponent<RectTransform>(root);
                BootSetupCommon.StretchFull(rootRt);

                // 单机提前获胜浮条无暗色遮罩 Image，且不拦截赛场射线
                Image rootImg = root.GetComponent<Image>();
                if (rootImg != null) UnityEngine.Object.DestroyImmediate(rootImg);

                BootSetupCommon.ClearChildren(root.transform);

                var stageGo = new GameObject("StageBox", typeof(RectTransform), typeof(BootProportionalStageFitter));
                stageGo.transform.SetParent(root.transform, false);
                var stageBox = stageGo.GetComponent<RectTransform>();
                var stageFitter = stageGo.GetComponent<BootProportionalStageFitter>();
                stageFitter.Configure(BootProportionalStageFitter.FitMode.StageBox, UiPaperKitCommon.DefaultReferenceSize, 0.55f, 1.6f);
                stageFitter.ConfigureSafeArea(true);

                var cardGo = new GameObject("VictoryBarCard", typeof(RectTransform));
                cardGo.transform.SetParent(stageBox, false);
                var cardRt = cardGo.GetComponent<RectTransform>();
                cardRt.anchorMin = new Vector2(0.5f, 0f);
                cardRt.anchorMax = new Vector2(0.5f, 0f);
                cardRt.pivot = new Vector2(0.5f, 0f);
                cardRt.anchoredPosition = new Vector2(0f, 36f);
                cardRt.sizeDelta = new Vector2(700f, 76f);
                cardRt.localScale = Vector3.one;

                UiPaperKitCommon.CreateCardChromeLayers(
                    cardRt,
                    kit,
                    UiPaperKitCommon.Amber,
                    out _,
                    out _,
                    out _,
                    out Image stripImg,
                    out _,
                    3f,
                    14f);

                // 左两行标题槽位与副文（Title 保持为 SinglePlayerVictoryPanel 根直接子节点并挂 BootAnchorFollower，满足 PlayMode Find("Title") 契约）
                var titleSlotGo = new GameObject("Slot_Title", typeof(RectTransform));
                titleSlotGo.transform.SetParent(cardRt, false);
                RectTransform titleSlotRt = titleSlotGo.GetComponent<RectTransform>();
                UiPaperKitCommon.CenterRect(titleSlotRt, new Vector2(-160f, 10f), new Vector2(332f, 24f));

                TMP_Text subTmp = BootSetupCommon.CreateTmpChild(
                    cardRt,
                    "Subtitle",
                    "其他玩家仍在激战 · 可切观战或提前离场",
                    regularFont,
                    12f,
                    UiPaperKitCommon.InkMuted,
                    TextAlignmentOptions.MidlineLeft);
                subTmp.enableWordWrapping = false;
                subTmp.overflowMode = TextOverflowModes.Ellipsis;
                UiPaperKitCommon.CenterRect(subTmp.rectTransform, new Vector2(-160f, -13f), new Vector2(332f, 20f));

                // 右侧操作区：纸白描边“继续观战” + 朱红小六边形“立即退出 (5s)”
                Button spectateBtn = BootSetupCommon.CreateButtonChild(
                    cardRt,
                    "SpectateButton",
                    "继续观战",
                    boldFont,
                    13.5f,
                    UiPaperKitCommon.SurfacePaper,
                    UiPaperKitCommon.InkPrimary,
                    out _,
                    out _);
                UiPaperKitCommon.CenterRect(spectateBtn.GetComponent<RectTransform>(), new Vector2(98f, 0f), new Vector2(132f, 38f));
                EnsureComponent<UIFocusHighlight>(spectateBtn.gameObject);
                UiPaperKitCommon.StylePaperRowButton(spectateBtn.transform, kit, boldFont, UiPaperKitCommon.SurfacePaper, UiPaperKitCommon.InkPrimary, 13.5f);

                Button exitBtn = BootSetupCommon.CreateButtonChild(
                    cardRt,
                    "ExitButton",
                    "立即退出 (5s)",
                    boldFont,
                    14.5f,
                    UiPaperKitCommon.Vermilion,
                    UiPaperKitCommon.InkOnAccent,
                    out _,
                    out TMP_Text exitLabel);
                UiPaperKitCommon.CenterRect(exitBtn.GetComponent<RectTransform>(), new Vector2(256f, 0f), new Vector2(166f, 40f));
                EnsureComponent<UIFocusHighlight>(exitBtn.gameObject);
                UiPaperKitCommon.StyleHexButton(exitBtn.transform, kit, boldFont, regularFont, "立即退出 (5s)", string.Empty, false, true);

                // 置于 StageBox 之后作为根直接子节点，确保绘于浮条之上并严格对齐 Slot_Title
                TMP_Text titleTmp = BootSetupCommon.CreateTmpChild(
                    root.transform,
                    "Title",
                    "已达成 10 币获胜",
                    boldFont,
                    16.5f,
                    UiPaperKitCommon.InkPrimary,
                    TextAlignmentOptions.MidlineLeft);
                titleTmp.characterSpacing = 5f;
                titleTmp.enableWordWrapping = false;
                titleTmp.overflowMode = TextOverflowModes.Ellipsis;
                UiPaperKitCommon.CenterRect(titleTmp.rectTransform, new Vector2(-160f, -366f), new Vector2(332f, 24f));
                var titleFollower = EnsureComponent<BootAnchorFollower>(titleTmp.gameObject);
                var titleFollowerSo = new SerializedObject(titleFollower);
                BootSetupCommon.AssignObject(titleFollowerSo, "targetSlot", titleSlotRt);
                titleFollowerSo.ApplyModifiedPropertiesWithoutUndo();
                titleFollower.SyncNow();

                var victoryRefs = EnsureComponent<ArenaVictoryBarPaperViewRefs>(root);
                var so = new SerializedObject(victoryRefs);
                BootSetupCommon.AssignObject(so, "stageBox", stageBox);
                BootSetupCommon.AssignObject(so, "stageFitter", stageFitter);
                BootSetupCommon.AssignObject(so, "cardRoot", cardRt);
                BootSetupCommon.AssignObject(so, "topAccentStrip", stripImg);
                BootSetupCommon.AssignObject(so, "titleText", titleTmp);
                BootSetupCommon.AssignObject(so, "subtitleText", subTmp);
                BootSetupCommon.AssignObject(so, "spectateButton", spectateBtn);
                BootSetupCommon.AssignObject(so, "exitButton", exitBtn);
                BootSetupCommon.AssignObject(so, "exitButtonLabel", exitLabel);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(victoryRefs);

                UiPaperKitCommon.SetLayerRecursive(root, root.layer);
                return FinalizeAndSavePrefab(root, SinglePlayerVictoryPrefabPath);
            }
            finally
            {
                if (existed)
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }
        }

        private static void AttachSinglePlayerVictoryPrefabToArenaScene(GameObject victoryPrefabAsset)
        {
            if (victoryPrefabAsset == null)
            {
                throw new InvalidOperationException("SinglePlayerVictoryPanel 预制体保存失败，无法回挂 ArenaScene。");
            }

            Scene scene = SceneManager.GetSceneByPath(BootSetupCommon.ArenaScenePath);
            bool openedAdditive = false;
            if (scene.isLoaded)
            {
                if (scene.isDirty)
                {
                    throw new InvalidOperationException("ArenaScene.unity 当前有未保存的修改，请先保存场景后再执行阶段 5 装配。");
                }
            }
            else
            {
                scene = EditorSceneManager.OpenScene(BootSetupCommon.ArenaScenePath, OpenSceneMode.Additive);
                openedAdditive = true;
            }

            try
            {
                ArenaGameUI arenaGameUi = scene.GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren<ArenaGameUI>(true))
                    .FirstOrDefault();
                if (arenaGameUi == null)
                {
                    throw new InvalidOperationException("在 ArenaScene.unity 中未找到 ArenaGameUI 组件。");
                }

                var uiSo = new SerializedObject(arenaGameUi);
                GameObject existingVictoryGo = uiSo.FindProperty("singlePlayerVictoryPanel")?.objectReferenceValue as GameObject;
                GameObject hudPanelGo = uiSo.FindProperty("hudPanel")?.objectReferenceValue as GameObject;

                if (existingVictoryGo == null && hudPanelGo != null && hudPanelGo.transform.parent != null)
                {
                    Transform found = hudPanelGo.transform.parent.Find("SinglePlayerVictoryPanel");
                    if (found != null) existingVictoryGo = found.gameObject;
                }

                Transform targetParent = existingVictoryGo != null
                    ? existingVictoryGo.transform.parent
                    : (hudPanelGo != null ? hudPanelGo.transform.parent : null);
                int siblingIndex = existingVictoryGo != null ? existingVictoryGo.transform.GetSiblingIndex() : -1;

                if (targetParent == null)
                {
                    throw new InvalidOperationException("无法确定 ArenaScene.unity 中 SinglePlayerVictoryPanel 的父节点。");
                }

                if (existingVictoryGo != null)
                {
                    UnityEngine.Object.DestroyImmediate(existingVictoryGo);
                }

                GameObject instance = PrefabUtility.InstantiatePrefab(victoryPrefabAsset, targetParent) as GameObject;
                if (instance == null)
                {
                    throw new InvalidOperationException("实例化 SinglePlayerVictoryPanel.prefab 到 ArenaScene 失败。");
                }

                instance.name = "SinglePlayerVictoryPanel";
                if (siblingIndex >= 0 && siblingIndex < targetParent.childCount)
                {
                    instance.transform.SetSiblingIndex(siblingIndex);
                }
                instance.SetActive(false);

                var instanceRefs = instance.GetComponent<ArenaVictoryBarPaperViewRefs>();
                if (instanceRefs == null)
                {
                    throw new InvalidOperationException("SinglePlayerVictoryPanel 实例缺少 ArenaVictoryBarPaperViewRefs。");
                }

                BootSetupCommon.AssignObject(uiSo, "singlePlayerVictoryPanel", instance);
                BootSetupCommon.AssignObject(uiSo, "victoryExitButton", instanceRefs.ExitButton);
                BootSetupCommon.AssignObject(uiSo, "victorySpectateButton", instanceRefs.SpectateButton);
                BootSetupCommon.AssignObject(uiSo, "victoryExitText", instanceRefs.ExitButtonLabel);
                uiSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(arenaGameUi);

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (openedAdditive)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        // =========================================================
        // 共享辅助
        // =========================================================
        private static RectTransform CreateLayoutContainer(
            Transform parent,
            string name,
            bool vertical,
            RectOffset padding,
            float spacing)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            if (vertical)
            {
                var vlg = go.AddComponent<VerticalLayoutGroup>();
                vlg.padding = padding;
                vlg.spacing = spacing;
                vlg.childAlignment = TextAnchor.UpperCenter;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;
            }
            else
            {
                var hlg = go.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = padding;
                hlg.spacing = spacing;
                hlg.childAlignment = TextAnchor.MiddleLeft;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;
            }
            return go.GetComponent<RectTransform>();
        }

        private static LayoutElement ConfigureLayoutElement(
            GameObject go,
            float preferredWidth,
            float preferredHeight,
            float flexibleWidth,
            float flexibleHeight)
        {
            var le = EnsureComponent<LayoutElement>(go);
            le.ignoreLayout = false;
            if (preferredWidth >= 0f)
            {
                le.minWidth = preferredWidth;
                le.preferredWidth = preferredWidth;
            }
            else
            {
                le.minWidth = -1f;
                le.preferredWidth = -1f;
            }
            if (preferredHeight >= 0f)
            {
                le.minHeight = preferredHeight;
                le.preferredHeight = preferredHeight;
            }
            else
            {
                le.minHeight = -1f;
                le.preferredHeight = -1f;
            }
            le.flexibleWidth = flexibleWidth;
            le.flexibleHeight = flexibleHeight;
            return le;
        }

        private static void ReplaceFontsRecursive(Transform rootTr, TMP_FontAsset boldFont, TMP_FontAsset regularFont)
        {
            if (rootTr == null) return;
            TMP_FontAsset fallback = regularFont != null ? regularFont : boldFont;
            TMP_Text[] texts = rootTr.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                TMP_Text t = texts[i];
                if (t == null) continue;
                string fontName = t.font != null ? t.font.name : string.Empty;
                if (t.font == null || fontName.IndexOf("SMILEYSANS", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    t.font = boldFont != null ? boldFont : fallback;
                }
                t.fontStyle = FontStyles.Normal;
            }
        }

        private static GameObject FinalizeAndSavePrefab(GameObject root, string prefabPath)
        {
            Text[] legacyTexts = root.GetComponentsInChildren<Text>(true);
            if (legacyTexts != null && legacyTexts.Length > 0)
            {
                throw new InvalidOperationException("禁止包含旧版 UnityEngine.UI.Text 组件: " + prefabPath);
            }

            InputField[] legacyInputs = root.GetComponentsInChildren<InputField>(true);
            if (legacyInputs != null && legacyInputs.Length > 0)
            {
                throw new InvalidOperationException("禁止包含旧版 UnityEngine.UI.InputField 组件: " + prefabPath);
            }

            root.SetActive(false);
            EditorUtility.SetDirty(root);
            return BootSetupCommon.SavePrefabAssetOrThrow(root, prefabPath);
        }

        private static TMP_Text PlaceTopAnchoredText(
            Transform tr,
            RectTransform parent,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            TMP_FontAsset font,
            float size,
            Color color,
            TextAlignmentOptions align,
            bool wrap)
        {
            if (tr == null) return null;
            tr.SetParent(parent, false);
            TopCenterRect(tr as RectTransform, anchoredPos, sizeDelta);
            var tmp = tr.GetComponent<TMP_Text>();
            UiPaperKitCommon.StyleTmpText(tmp, font, size, color, align, wrap);
            return tmp;
        }

        private static void TopCenterRect(RectTransform rt, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            if (rt == null) return;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            rt.localScale = Vector3.one;
        }

        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            return comp != null ? comp : go.AddComponent<T>();
        }
    }
}
