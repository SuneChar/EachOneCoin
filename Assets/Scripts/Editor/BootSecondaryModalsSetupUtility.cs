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
    /// 阶段 2 二级弹窗（SettingsPanel / QuitConfirmPanel / KeyboardBindingsPanel）纸艺原地重塑工具。
    /// 1:1 对齐 HTML 1600x900 基准单列活版排版，严禁销毁重建既有节点以保持 fileID 与持久事件完整。
    /// </summary>
    public static class BootSecondaryModalsSetupUtility
    {
        public const string MenuPath = "EachOneCoin/Setup/MainMenu/Apply Phase 2 Modals (Settings + Quit + KeyBindings)";
        public const string SettingsPanelPath = BootSetupCommon.BootUiDir + "/SettingsPanel.prefab";
        public const string QuitConfirmPanelPath = BootSetupCommon.BootUiDir + "/QuitConfirmPanel.prefab";
        public const string KeyboardBindingsPanelPath = "Assets/Prefabs/UI/Common/KeyboardBindingsPanel.prefab";

        private static readonly string[] AimAssistLabels = { "关", "低", "中", "高" };

        [MenuItem(MenuPath)]
        public static void ApplyAllPhase2Modals()
        {
            if (BootSetupCommon.RejectIfPlaying("Apply Phase 2 Modals")) return;

            BootSetupCommon.EnsureDirectory(BootSetupCommon.BootUiDir);
            BootSetupCommon.ResolveBootFonts(out TMP_FontAsset boldFont, out TMP_FontAsset regularFont);
            UiPaperKitCommon.PaperKitSprites kit = UiPaperKitCommon.EnsurePaperKitSprites();

            UpdateSettingsPanelPrefab(boldFont, regularFont, kit);
            UpdateQuitConfirmPanelPrefab(boldFont, regularFont, kit);
            UpdateKeyboardBindingsPanelPrefab(boldFont, regularFont, kit);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BootSecondaryModalsSetup] 阶段 2 二级弹窗（设置 / 退出确认 / 按键设置）纸艺重塑完成。");
        }

        public static void ApplyPhase2Modals()
        {
            ApplyAllPhase2Modals();
        }

        public static void ApplyBootSettingsPanel()
        {
            if (BootSetupCommon.RejectIfPlaying("Apply Boot Settings Panel")) return;

            BootSetupCommon.ResolveBootFonts(out TMP_FontAsset boldFont, out TMP_FontAsset regularFont);
            UiPaperKitCommon.PaperKitSprites kit = UiPaperKitCommon.EnsurePaperKitSprites();
            UpdateSettingsPanelPrefab(boldFont, regularFont, kit);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static void ApplyBootQuitConfirmPanel()
        {
            if (BootSetupCommon.RejectIfPlaying("Apply Boot Quit Confirm Panel")) return;

            BootSetupCommon.ResolveBootFonts(out TMP_FontAsset boldFont, out TMP_FontAsset regularFont);
            UiPaperKitCommon.PaperKitSprites kit = UiPaperKitCommon.EnsurePaperKitSprites();
            UpdateQuitConfirmPanelPrefab(boldFont, regularFont, kit);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static void ApplyKeyboardBindingsPanel()
        {
            if (BootSetupCommon.RejectIfPlaying("Apply Keyboard Bindings Panel")) return;

            BootSetupCommon.ResolveBootFonts(out TMP_FontAsset boldFont, out TMP_FontAsset regularFont);
            UiPaperKitCommon.PaperKitSprites kit = UiPaperKitCommon.EnsurePaperKitSprites();
            UpdateKeyboardBindingsPanelPrefab(boldFont, regularFont, kit);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static void UpdateSettingsPanelPrefab(
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            UiPaperKitCommon.PaperKitSprites kit)
        {
            if (!File.Exists(SettingsPanelPath))
            {
                Debug.LogWarning("[BootSecondaryModalsSetup] 未找到预制体：" + SettingsPanelPath);
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(SettingsPanelPath);
            try
            {
                ApplySettingsPanelContent(root, true, boldFont, regularFont, kit);
                BootSetupCommon.SavePrefabAssetOrThrow(root, SettingsPanelPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>
        /// Boot/SettingsPanel 与 Arena/SettingsPanel 共享的 1:1 HTML 单列活版设置卡装配入口。
        /// </summary>
        public static void ApplySettingsPanelContent(
            GameObject root,
            bool isBootScene,
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            UiPaperKitCommon.PaperKitSprites kit)
        {
            if (root == null) return;

            // 1. 先原地救出全部既有节点至 root，绝不销毁以保持场景跨文件 fileID 与持久事件
            Transform titleTr = BootSetupCommon.FindDeepChild(root.transform, "Title");
            Transform volLblTr = BootSetupCommon.FindDeepChild(root.transform, "VolumeLabel");
            Transform volValTr = BootSetupCommon.FindDeepChild(root.transform, "VolumeValue");
            Transform volSliderTr = BootSetupCommon.FindDeepChild(root.transform, "VolumeSlider");
            Transform musicVolLblTr = BootSetupCommon.FindDeepChild(root.transform, "MusicVolumeLabel");
            Transform musicVolValTr = BootSetupCommon.FindDeepChild(root.transform, "MusicVolumeValue");
            Transform musicVolSliderTr = BootSetupCommon.FindDeepChild(root.transform, "MusicVolumeSlider");
            Transform resDropTr = BootSetupCommon.FindDeepChild(root.transform, "ResolutionDropdown");
            Transform fpsDropTr = BootSetupCommon.FindDeepChild(root.transform, "FrameRateDropdown");
            Transform fullToggleTr = BootSetupCommon.FindDeepChild(root.transform, "FullScreenToggle");
            Transform aimDropTr = BootSetupCommon.FindDeepChild(root.transform, "AimAssistDropdown");
            Transform promptsToggleTr = BootSetupCommon.FindDeepChild(root.transform, "PromptsToggle");
            Transform joystickToggleTr = BootSetupCommon.FindDeepChild(root.transform, "JoystickModeToggle");
            Transform kbBtnTr = BootSetupCommon.FindDeepChild(root.transform, "KeyboardBindingsButton");
            Transform touchBtnTr = BootSetupCommon.FindDeepChild(root.transform, "TouchLayoutButton");
            Transform tutBtnTr = BootSetupCommon.FindDeepChild(root.transform, "TutorialButton");
            Transform clearBtnTr = BootSetupCommon.FindDeepChild(root.transform, "ClearHistoryButton");
            Transform histStatusTr = BootSetupCommon.FindDeepChild(root.transform, "HistoryStatus");
            Transform backBtnTr = BootSetupCommon.FindDeepChild(root.transform, "BackButton");
            Transform histConfirmTr = BootSetupCommon.FindDeepChild(root.transform, "HistoryConfirmation");

            Transform[] rescued =
            {
                titleTr, volLblTr, volValTr, volSliderTr,
                musicVolLblTr, musicVolValTr, musicVolSliderTr,
                resDropTr, fpsDropTr,
                fullToggleTr, aimDropTr, promptsToggleTr, joystickToggleTr,
                kbBtnTr, touchBtnTr, tutBtnTr, clearBtnTr, histStatusTr, backBtnTr,
                histConfirmTr
            };
            for (int i = 0; i < rescued.Length; i++)
            {
                if (rescued[i] != null) rescued[i].SetParent(root.transform, false);
            }

            // 2. 搭建 1600x900 StageBox + 580px 宽自适应高度活版卡壳
            UiPaperKitCommon.BuildLetterpressShell(
                root,
                kit,
                UiPaperKitCommon.DefaultReferenceSize,
                new Vector2(580f, 520f),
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

            // 3. 顶栏 (.lp-header: padding 20 28 14)
            RectTransform headerRt = CreateLayoutGroupRow(cardRoot, "Header", new RectOffset(28, 28, 18, 14), 0f, false);
            TMP_Text titleTmp = null;
            if (titleTr != null)
            {
                titleTr.SetParent(headerRt, false);
                titleTmp = titleTr.GetComponent<TMP_Text>();
                if (titleTmp != null)
                {
                    titleTmp.text = isBootScene ? "设置" : "局内设置";
                    titleTmp.characterSpacing = 8f;
                    UiPaperKitCommon.StyleTmpText(titleTmp, boldFont, 21f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft, false);
                }
                ConfigureLayoutElement(titleTr.gameObject, -1f, 28f, 1f, 0f);
            }

            UiPaperKitCommon.CreateLayoutDivider(cardRoot, "TopDivider");

            // 4. 单列正文区 (.lp-body: padding 18 28, gap 13)
            RectTransform bodyRt = CreateLayoutGroupRow(cardRoot, "Body", new RectOffset(28, 28, 18, 18), 13f, true);

            // 4.1 音效音量行
            RectTransform volRow = CreateSettingsRow(bodyRt, "VolumeRow", 36f, 16f);
            if (volLblTr != null)
            {
                volLblTr.SetParent(volRow, false);
                var lblTmp = volLblTr.GetComponent<TMP_Text>();
                if (lblTmp != null)
                {
                    lblTmp.text = "音效音量";
                    UiPaperKitCommon.StyleTmpText(lblTmp, boldFont, 14.5f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft, false);
                }
                ConfigureLayoutElement(volLblTr.gameObject, 108f, 36f, 0f, 0f);
            }
            if (volSliderTr != null)
            {
                volSliderTr.SetParent(volRow, false);
                ConfigureLayoutElement(volSliderTr.gameObject, -1f, 28f, 1f, 0f);
                UiPaperKitCommon.StylePaperSlider(volSliderTr, kit, UiPaperKitCommon.Vermilion);
            }
            if (volValTr != null)
            {
                volValTr.SetParent(volRow, false);
                var valTmp = volValTr.GetComponent<TMP_Text>();
                UiPaperKitCommon.StyleTmpText(valTmp, boldFont, 13.5f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineRight, false);
                ConfigureLayoutElement(volValTr.gameObject, 46f, 36f, 0f, 0f);
            }

            // 4.1b 背景音乐音量行（挂载并绑定 MusicVolumeSettingsView，Boot 与 Arena 共享）
            RectTransform musicVolRow = CreateSettingsRow(bodyRt, "MusicVolumeRow", 36f, 16f);
            if (musicVolLblTr == null)
            {
                musicVolLblTr = BootSetupCommon.CreateTmpChild(
                    musicVolRow,
                    "MusicVolumeLabel",
                    "背景音乐音量",
                    boldFont,
                    14.5f,
                    UiPaperKitCommon.InkPrimary,
                    TextAlignmentOptions.MidlineLeft).transform;
            }
            else
            {
                musicVolLblTr.SetParent(musicVolRow, false);
                var mLblTmp = musicVolLblTr.GetComponent<TMP_Text>();
                if (mLblTmp != null)
                {
                    mLblTmp.text = "背景音乐音量";
                    UiPaperKitCommon.StyleTmpText(mLblTmp, boldFont, 14.5f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft, false);
                }
            }
            ConfigureLayoutElement(musicVolLblTr.gameObject, 108f, 36f, 0f, 0f);

            Slider musicSlider;
            if (musicVolSliderTr == null)
            {
                musicSlider = CreateBasicSlider(musicVolRow, "MusicVolumeSlider");
                musicVolSliderTr = musicSlider.transform;
            }
            else
            {
                musicVolSliderTr.SetParent(musicVolRow, false);
                musicSlider = musicVolSliderTr.GetComponent<Slider>();
            }
            ConfigureLayoutElement(musicVolSliderTr.gameObject, -1f, 28f, 1f, 0f);
            UiPaperKitCommon.StylePaperSlider(musicVolSliderTr, kit, UiPaperKitCommon.Vermilion);

            TMP_Text musicValTmp;
            if (musicVolValTr == null)
            {
                musicValTmp = BootSetupCommon.CreateTmpChild(
                    musicVolRow,
                    "MusicVolumeValue",
                    "70%",
                    boldFont,
                    13.5f,
                    UiPaperKitCommon.InkPrimary,
                    TextAlignmentOptions.MidlineRight);
                musicVolValTr = musicValTmp.transform;
            }
            else
            {
                musicVolValTr.SetParent(musicVolRow, false);
                musicValTmp = musicVolValTr.GetComponent<TMP_Text>();
                UiPaperKitCommon.StyleTmpText(musicValTmp, boldFont, 13.5f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineRight, false);
            }
            ConfigureLayoutElement(musicVolValTr.gameObject, 46f, 36f, 0f, 0f);

            var musicSettingsView = root.GetComponent<MusicVolumeSettingsView>();
            if (musicSettingsView == null) musicSettingsView = root.AddComponent<MusicVolumeSettingsView>();
            var musicSo = new SerializedObject(musicSettingsView);
            BootSetupCommon.AssignObject(musicSo, "slider", musicSlider);
            BootSetupCommon.AssignObject(musicSo, "valueText", musicValTmp);
            musicSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(musicSettingsView);

            // 4.2 分辨率行
            GameObject resRowGo = null;
            if (resDropTr != null)
            {
                RectTransform resRow = CreateSettingsRow(bodyRt, "ResolutionRow", 36f, 16f);
                resRowGo = resRow.gameObject;
                TMP_Text resLbl = BootSetupCommon.CreateTmpChild(resRow, "RowLabel", "分辨率", boldFont, 14.5f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft);
                ConfigureLayoutElement(resLbl.gameObject, 108f, 36f, 1f, 0f);

                resDropTr.SetParent(resRow, false);
                ConfigureLayoutElement(resDropTr.gameObject, 176f, 34f, 0f, 0f);
                UiPaperKitCommon.StylePaperDropdown(resDropTr, kit, regularFont, boldFont);
            }

            // 4.3 帧率上限行
            GameObject fpsRowGo = null;
            if (fpsDropTr != null)
            {
                RectTransform fpsRow = CreateSettingsRow(bodyRt, "FrameRateRow", 36f, 16f);
                fpsRowGo = fpsRow.gameObject;
                TMP_Text fpsLbl = BootSetupCommon.CreateTmpChild(fpsRow, "RowLabel", "帧率上限", boldFont, 14.5f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft);
                ConfigureLayoutElement(fpsLbl.gameObject, 108f, 36f, 1f, 0f);

                fpsDropTr.SetParent(fpsRow, false);
                ConfigureLayoutElement(fpsDropTr.gameObject, 176f, 34f, 0f, 0f);
                UiPaperKitCommon.StylePaperDropdown(fpsDropTr, kit, regularFont, boldFont);
            }

            // 4.4 全屏显示行（平推机械开关）
            GameObject fullRowGo = null;
            if (fullToggleTr != null)
            {
                fullToggleTr.SetParent(bodyRt, false);
                fullRowGo = fullToggleTr.gameObject;
                ConfigureLayoutElement(fullToggleTr.gameObject, -1f, 36f, 1f, 0f);
                UiPaperKitCommon.StylePaperRockerToggle(fullToggleTr, kit, boldFont, regularFont, "全屏", "窗口", true, "全屏显示");
            }

            // 4.5 辅助瞄准 4 段直选行（关 / 低 / 中 / 高）
            if (aimDropTr != null)
            {
                RectTransform aimRow = CreateSettingsRow(bodyRt, "AimAssistRow", 36f, 16f);
                TMP_Text aimLbl = BootSetupCommon.CreateTmpChild(aimRow, "RowLabel", "辅助瞄准", boldFont, 14.5f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft);
                ConfigureLayoutElement(aimLbl.gameObject, 108f, 36f, 1f, 0f);

                BuildAimAssistSegmentedControl(aimRow, aimDropTr.GetComponent<TMP_Dropdown>(), kit, boldFont);
            }

            // 4.6 显示按键提示行（平推机械开关）
            if (promptsToggleTr != null)
            {
                promptsToggleTr.SetParent(bodyRt, false);
                ConfigureLayoutElement(promptsToggleTr.gameObject, -1f, 36f, 1f, 0f);
                UiPaperKitCommon.StylePaperRockerToggle(promptsToggleTr, kit, boldFont, regularFont, "显示", "隐藏", true, "显示按键提示");
            }

            // 4.7 链接行：按键设置 / 触屏布局 / （Boot 专属）重新游玩教程 / 清空玩家历史
            if (kbBtnTr != null)
            {
                StyleSettingsLinkRow(kbBtnTr, bodyRt, boldFont, regularFont, "按键设置", "键盘与手柄键位 →", false);
            }
            if (touchBtnTr != null)
            {
                StyleSettingsLinkRow(touchBtnTr, bodyRt, boldFont, regularFont, "触屏布局", "自定义键位与摇杆模式 →", false);
            }
            if (isBootScene && tutBtnTr != null)
            {
                StyleSettingsLinkRow(tutBtnTr, bodyRt, boldFont, regularFont, "重新游玩教程", "重温基础操作 →", false);
            }
            if (isBootScene && clearBtnTr != null)
            {
                StyleSettingsLinkRow(clearBtnTr, bodyRt, boldFont, regularFont, "清空玩家历史", "清除昵称与统计 →", true);
            }

            // 5. 底栏 (.lp-footer: padding 14 28 18)
            UiPaperKitCommon.CreateLayoutDivider(cardRoot, "FooterDivider");
            RectTransform footerRt = CreateLayoutGroupRow(cardRoot, "Footer", new RectOffset(28, 28, 14, 18), 16f, false);

            var footerLeftGo = new GameObject("FooterLeft", typeof(RectTransform));
            footerLeftGo.transform.SetParent(footerRt, false);
            var footerLeftRt = footerLeftGo.GetComponent<RectTransform>();
            ConfigureLayoutElement(footerLeftGo, -1f, 26f, 1f, 0f);

            TMP_Text whisperTmp = BootSetupCommon.CreateTmpChild(
                footerLeftRt,
                "FooterWhisper",
                "修改自动保存",
                regularFont,
                12f,
                UiPaperKitCommon.InkMuted,
                TextAlignmentOptions.MidlineLeft);
            BootSetupCommon.StretchFull(whisperTmp.rectTransform);

            TMP_Text statusTmp = null;
            if (histStatusTr != null)
            {
                histStatusTr.SetParent(footerLeftRt, false);
                var stRt = histStatusTr as RectTransform;
                BootSetupCommon.StretchFull(stRt);
                stRt.localRotation = Quaternion.Euler(0f, 0f, 1f); // 对应 CSS rotate(-1deg)
                statusTmp = histStatusTr.GetComponent<TMP_Text>();
                UiPaperKitCommon.StyleTmpText(statusTmp, boldFont, 12.5f, UiPaperKitCommon.Emerald, TextAlignmentOptions.MidlineLeft, false);
                if (statusTmp != null) statusTmp.text = string.Empty;
            }

            if (backBtnTr != null)
            {
                backBtnTr.SetParent(footerRt, false);
                ConfigureLayoutElement(backBtnTr.gameObject, 64f, 30f, 0f, 0f);
                var backLbl = backBtnTr.GetComponentInChildren<TMP_Text>(true);
                if (backLbl != null) backLbl.text = "关闭";
                UiPaperKitCommon.StyleGhostButton(
                    backBtnTr,
                    boldFont,
                    UiPaperKitCommon.InkPrimary,
                    UiPaperKitCommon.Cobalt,
                    14f,
                    TextAlignmentOptions.MidlineRight);
            }

            // 6. 收纳需保活序列化的遗留控件（JoystickModeToggle 与 AimAssistDropdown）到非占位隐藏节点
            var hiddenGo = new GameObject("LegacyHiddenControls", typeof(RectTransform));
            hiddenGo.transform.SetParent(cardRoot, false);
            UiPaperKitCommon.EnsureIgnoreLayout(hiddenGo);
            if (joystickToggleTr != null)
            {
                joystickToggleTr.SetParent(hiddenGo.transform, false);
                joystickToggleTr.gameObject.SetActive(false);
            }
            if (aimDropTr != null)
            {
                aimDropTr.SetParent(hiddenGo.transform, false);
                UiPaperKitCommon.StylePaperDropdown(aimDropTr, kit, regularFont, boldFont);
                aimDropTr.gameObject.SetActive(false);
            }
            hiddenGo.SetActive(false);

            // 7. 绑定 DisplaySettingsView 行容器引用，移动平台自动无缝收紧行距
            var displayView = root.GetComponent<DisplaySettingsView>();
            if (displayView != null)
            {
                var dSo = new SerializedObject(displayView);
                BootSetupCommon.AssignObject(dSo, "frameRateRowRoot", fpsRowGo);
                BootSetupCommon.AssignObject(dSo, "resolutionRowRoot", resRowGo);
                BootSetupCommon.AssignObject(dSo, "fullScreenRowRoot", fullRowGo);
                dSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(displayView);
            }

            // 8. 绑定 PlayerHistorySettingsView 印章色与底栏细语自动隐藏
            var historyView = root.GetComponent<PlayerHistorySettingsView>();
            if (historyView != null)
            {
                var hSo = new SerializedObject(historyView);
                BootSetupCommon.AssignObject(hSo, "footerWhisperObject", whisperTmp.gameObject);
                var normalProp = hSo.FindProperty("normalStatusColor");
                if (normalProp != null) normalProp.colorValue = UiPaperKitCommon.Emerald;
                var errorProp = hSo.FindProperty("errorStatusColor");
                if (errorProp != null) errorProp.colorValue = UiPaperKitCommon.VermilionDeep;
                hSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(historyView);
            }

            UiPaperKitCommon.AssignLetterpressTexts(modalRefs, titleTmp, statusTmp);

            if (histConfirmTr != null)
            {
                ApplyHistoryConfirmationInPlace(histConfirmTr, root.transform, boldFont, regularFont, kit);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(cardRoot);
            UiPaperKitCommon.SetLayerRecursive(root, root.layer);
            root.SetActive(false);
            EditorUtility.SetDirty(root);
        }

        private static Slider CreateBasicSlider(Transform parent, string name)
        {
            var sliderGo = new GameObject(name, typeof(RectTransform), typeof(Slider), typeof(UIFocusHighlight));
            sliderGo.transform.SetParent(parent, false);
            var slider = sliderGo.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;

            Image bg = BootSetupCommon.CreateImageChild(sliderGo.transform, "Background", Color.white, null);
            bg.raycastTarget = false;

            var fillAreaGo = new GameObject("Fill Area", typeof(RectTransform));
            fillAreaGo.transform.SetParent(sliderGo.transform, false);
            Image fill = BootSetupCommon.CreateImageChild(fillAreaGo.transform, "Fill", Color.white, null);
            fill.raycastTarget = false;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.sizeDelta = Vector2.zero;

            var handleAreaGo = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleAreaGo.transform.SetParent(sliderGo.transform, false);
            Image handle = BootSetupCommon.CreateImageChild(handleAreaGo.transform, "Handle", Color.white, null);
            handle.raycastTarget = true;

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.SetValueWithoutNotify(0.7f);
            return slider;
        }

        private static void BuildAimAssistSegmentedControl(
            RectTransform parent,
            TMP_Dropdown backingDropdown,
            UiPaperKitCommon.PaperKitSprites kit,
            TMP_FontAsset boldFont)
        {
            var groupGo = new GameObject("AimAssistSegmentGroup", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(AimAssistSegmentedView));
            groupGo.transform.SetParent(parent, false);
            var hlg = groupGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleRight;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            ConfigureLayoutElement(groupGo, 210f, 32f, 0f, 0f);

            var buttons = new Button[4];
            var bgs = new Image[4];
            var borders = new Image[4];
            var bottomBars = new Image[4];
            var labels = new TMP_Text[4];

            for (int i = 0; i < 4; i++)
            {
                var segGo = new GameObject("AimSeg" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                segGo.transform.SetParent(groupGo.transform, false);
                ConfigureLayoutElement(segGo, 48f, 32f, 0f, 0f);

                Image bg = segGo.GetComponent<Image>();
                bg.sprite = kit.CardSmFill;
                bg.type = kit.CardSmFill != null ? Image.Type.Sliced : Image.Type.Simple;
                bg.color = new Color(1f, 1f, 1f, 0f);
                bg.raycastTarget = true;

                Image border = BootSetupCommon.CreateImageChild(segGo.transform, "Border", new Color(0.122f, 0.133f, 0.157f, 0.14f), kit.CardSmOutline);
                border.type = kit.CardSmOutline != null ? Image.Type.Sliced : Image.Type.Simple;
                border.raycastTarget = false;
                BootSetupCommon.StretchFull(border.rectTransform);

                Image bottomBar = BootSetupCommon.CreateImageChild(segGo.transform, "BottomBar", UiPaperKitCommon.AmberDeep, null);
                bottomBar.raycastTarget = false;
                bottomBar.rectTransform.anchorMin = new Vector2(0f, 0f);
                bottomBar.rectTransform.anchorMax = new Vector2(1f, 0f);
                bottomBar.rectTransform.pivot = new Vector2(0.5f, 0f);
                bottomBar.rectTransform.offsetMin = new Vector2(1f, 0f);
                bottomBar.rectTransform.offsetMax = new Vector2(-1f, 2f);
                bottomBar.gameObject.SetActive(false);

                TMP_Text lbl = BootSetupCommon.CreateTmpChild(segGo.transform, "Label", AimAssistLabels[i], boldFont, 13f, UiPaperKitCommon.InkSecondary, TextAlignmentOptions.Center);
                BootSetupCommon.StretchFull(lbl.rectTransform);

                Button btn = segGo.GetComponent<Button>();
                btn.targetGraphic = bg;
                btn.transition = Selectable.Transition.None;
                UiPaperKitCommon.ApplyPaperFocusHighlight(segGo.transform);

                buttons[i] = btn;
                bgs[i] = bg;
                borders[i] = border;
                bottomBars[i] = bottomBar;
                labels[i] = lbl;
            }

            var view = groupGo.GetComponent<AimAssistSegmentedView>();
            var so = new SerializedObject(view);
            BootSetupCommon.AssignObject(so, "backingDropdown", backingDropdown);
            BootSetupCommon.AssignArray(so, "segmentButtons", buttons);
            BootSetupCommon.AssignArray(so, "segmentBackgrounds", bgs);
            BootSetupCommon.AssignArray(so, "segmentBorders", borders);
            BootSetupCommon.AssignArray(so, "segmentBottomBars", bottomBars);
            BootSetupCommon.AssignArray(so, "segmentLabels", labels);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(view);
        }

        private static void StyleSettingsLinkRow(
            Transform btnTr,
            RectTransform bodyRt,
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            string mainText,
            string subText,
            bool isDanger)
        {
            // 先救出原始 Label 再清理装饰子节点
            TMP_Text mainLbl = btnTr.GetComponentInChildren<TMP_Text>(true);
            if (mainLbl != null && mainLbl.transform.parent != btnTr)
            {
                mainLbl.transform.SetParent(btnTr, false);
            }
            BootSetupCommon.DestroyChildIfFound(btnTr, "RowOutline");
            BootSetupCommon.DestroyChildIfFound(btnTr, "TopRule");
            BootSetupCommon.DestroyChildIfFound(btnTr, "SubLabel");

            btnTr.SetParent(bodyRt, false);
            ConfigureLayoutElement(btnTr.gameObject, -1f, 40f, 1f, 0f);

            var img = btnTr.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = null;
                img.type = Image.Type.Simple;
                img.color = new Color(1f, 1f, 1f, 0f);
                img.raycastTarget = true;
            }

            Image topRule = BootSetupCommon.CreateImageChild(btnTr, "TopRule", UiPaperKitCommon.InkLine, null);
            topRule.raycastTarget = false;
            topRule.rectTransform.anchorMin = new Vector2(0f, 1f);
            topRule.rectTransform.anchorMax = new Vector2(1f, 1f);
            topRule.rectTransform.pivot = new Vector2(0.5f, 1f);
            topRule.rectTransform.offsetMin = new Vector2(0f, -1f);
            topRule.rectTransform.offsetMax = Vector2.zero;

            Color normalCol = isDanger ? UiPaperKitCommon.VermilionDeep : UiPaperKitCommon.InkPrimary;
            Color hoverCol = isDanger ? UiPaperKitCommon.Vermilion : UiPaperKitCommon.Cobalt;

            if (mainLbl != null)
            {
                mainLbl.text = mainText;
                mainLbl.rectTransform.anchorMin = Vector2.zero;
                mainLbl.rectTransform.anchorMax = Vector2.one;
                mainLbl.rectTransform.offsetMin = new Vector2(0f, 0f);
                mainLbl.rectTransform.offsetMax = new Vector2(-180f, -6f);
                UiPaperKitCommon.StyleTmpText(mainLbl, boldFont, 14.5f, Color.white, TextAlignmentOptions.MidlineLeft, false);
            }

            TMP_Text subLbl = BootSetupCommon.CreateTmpChild(btnTr, "SubLabel", subText, regularFont, 12.5f, UiPaperKitCommon.InkMuted, TextAlignmentOptions.MidlineRight);
            subLbl.rectTransform.anchorMin = Vector2.zero;
            subLbl.rectTransform.anchorMax = Vector2.one;
            subLbl.rectTransform.offsetMin = new Vector2(140f, 0f);
            subLbl.rectTransform.offsetMax = new Vector2(0f, -6f);

            var btn = btnTr.GetComponent<Button>();
            if (btn != null && mainLbl != null)
            {
                btn.targetGraphic = mainLbl;
                btn.transition = Selectable.Transition.ColorTint;
                btn.colors = new ColorBlock
                {
                    normalColor = normalCol,
                    highlightedColor = hoverCol,
                    pressedColor = hoverCol,
                    selectedColor = hoverCol,
                    disabledColor = UiPaperKitCommon.InkMuted,
                    colorMultiplier = 1f,
                    fadeDuration = 0.08f
                };
            }

            UiPaperKitCommon.ApplyPaperFocusHighlight(btnTr);
        }

        private static void ApplyHistoryConfirmationInPlace(
            Transform histConfirmTr,
            Transform settingsRoot,
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            UiPaperKitCommon.PaperKitSprites kit)
        {
            if (histConfirmTr == null) return;

            histConfirmTr.SetParent(settingsRoot, false);
            histConfirmTr.SetAsLastSibling();
            BootSetupCommon.StretchFull(histConfirmTr as RectTransform);

            Image confirmScrim = UiPaperKitCommon.EnsureScrimImage(
                histConfirmTr.gameObject,
                UiPaperKitCommon.ScrimConfirmWarmGray);

            Transform cardTr = BootSetupCommon.FindDeepChild(histConfirmTr, "Card");
            if (cardTr != null) cardTr.SetParent(histConfirmTr, false);

            BootSetupCommon.DestroyChildIfFound(histConfirmTr, "ConfirmStageBox");
            var confirmStageGo = new GameObject("ConfirmStageBox", typeof(RectTransform), typeof(BootProportionalStageFitter));
            confirmStageGo.transform.SetParent(histConfirmTr, false);
            confirmStageGo.transform.SetAsFirstSibling();

            var confirmStageRt = confirmStageGo.GetComponent<RectTransform>();
            var confirmFitter = confirmStageGo.GetComponent<BootProportionalStageFitter>();
            confirmFitter.Configure(BootProportionalStageFitter.FitMode.StageBox, UiPaperKitCommon.DefaultReferenceSize, 0.55f, 2.0f);
            confirmFitter.ConfigureSafeArea(true);

            if (cardTr != null)
            {
                cardTr.SetParent(confirmStageRt, false);
                var cardRt = cardTr as RectTransform;
                UiPaperKitCommon.CenterRect(cardRt, Vector2.zero, new Vector2(440f, 240f));

                var cardOwnImg = cardTr.GetComponent<Image>();
                if (cardOwnImg != null)
                {
                    cardOwnImg.color = new Color(1f, 1f, 1f, 0f);
                    cardOwnImg.raycastTarget = false;
                }

                Transform warningTr = BootSetupCommon.FindDeepChild(cardTr, "Warning");
                Transform cancelTr = BootSetupCommon.FindDeepChild(cardTr, "CancelButton");
                Transform confirmTr = BootSetupCommon.FindDeepChild(cardTr, "ConfirmButton");
                BootSetupCommon.DestroyChildIfFound(cardTr, "HeaderTitle");
                BootSetupCommon.DestroyChildIfFound(cardTr, "TopDivider");
                BootSetupCommon.DestroyChildIfFound(cardTr, "FooterDivider");

                UiPaperKitCommon.CreateCardChromeLayers(
                    cardRt,
                    kit,
                    UiPaperKitCommon.Vermilion,
                    out Image shadowImg,
                    out Image bgImg,
                    out Image outlineImg,
                    out Image stripImg,
                    out Image foldImg);

                // .lp-header: 左对齐 21px 标题 + 1px 顶分割线
                TMP_Text headerTitle = BootSetupCommon.CreateTmpChild(cardRt, "HeaderTitle", "清空玩家历史", boldFont, 21f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft);
                headerTitle.characterSpacing = 8f;
                UiPaperKitCommon.CenterRect(headerTitle.rectTransform, new Vector2(0f, 88f), new Vector2(380f, 30f));

                UiPaperKitCommon.CreateDivider(cardRt, "TopDivider", kit, new Vector2(0f, 60f), 380f);

                TMP_Text warnTmp = PlaceStyledText(
                    warningTr,
                    cardRt,
                    new Vector2(0f, 8f),
                    new Vector2(380f, 76f),
                    boldFont,
                    16.5f,
                    UiPaperKitCommon.InkPrimary,
                    TextAlignmentOptions.MidlineLeft,
                    true);
                if (warnTmp != null) warnTmp.lineSpacing = 8f;

                UiPaperKitCommon.CreateDivider(cardRt, "FooterDivider", kit, new Vector2(0f, -44f), 380f);

                if (cancelTr != null)
                {
                    cancelTr.SetParent(cardRt, false);
                    UiPaperKitCommon.CenterRect(cancelTr as RectTransform, new Vector2(-150f, -82f), new Vector2(80f, 36f));
                    var cLbl = cancelTr.GetComponentInChildren<TMP_Text>(true);
                    if (cLbl != null) cLbl.text = "取消";
                    UiPaperKitCommon.StyleGhostButton(cancelTr, boldFont, UiPaperKitCommon.InkSecondary, UiPaperKitCommon.InkPrimary, 14f, TextAlignmentOptions.MidlineLeft);
                    cancelTr.SetAsLastSibling();
                }

                if (confirmTr != null)
                {
                    confirmTr.SetParent(cardRt, false);
                    UiPaperKitCommon.CenterRect(confirmTr as RectTransform, new Vector2(102f, -82f), new Vector2(176f, 42f));
                    UiPaperKitCommon.StyleHexButton(confirmTr, kit, boldFont, regularFont, "确认清空", "CLEAR", false, true);
                    confirmTr.SetAsLastSibling();
                }

                LetterpressModalViewRefs confirmRefs = UiPaperKitCommon.BindLetterpressModalRefs(
                    histConfirmTr.gameObject,
                    confirmScrim,
                    confirmStageRt,
                    confirmFitter,
                    cardRt,
                    shadowImg,
                    bgImg,
                    outlineImg,
                    stripImg,
                    foldImg);
                UiPaperKitCommon.AssignLetterpressTexts(confirmRefs, headerTitle, warnTmp);
            }

            histConfirmTr.gameObject.SetActive(false);
        }

        public static void UpdateQuitConfirmPanelPrefab(
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            UiPaperKitCommon.PaperKitSprites kit)
        {
            if (!File.Exists(QuitConfirmPanelPath))
            {
                Debug.LogWarning("[BootSecondaryModalsSetup] 未找到预制体：" + QuitConfirmPanelPath);
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(QuitConfirmPanelPath);
            try
            {
                Transform titleTr = BootSetupCommon.FindDeepChild(root.transform, "Title");
                Transform cancelTr = BootSetupCommon.FindDeepChild(root.transform, "CancelButton");
                Transform confirmTr = BootSetupCommon.FindDeepChild(root.transform, "ConfirmButton");

                if (titleTr != null) titleTr.SetParent(root.transform, false);
                if (cancelTr != null) cancelTr.SetParent(root.transform, false);
                if (confirmTr != null) confirmTr.SetParent(root.transform, false);

                UiPaperKitCommon.BuildLetterpressShell(
                    root,
                    kit,
                    UiPaperKitCommon.DefaultReferenceSize,
                    new Vector2(440f, 240f),
                    UiPaperKitCommon.Vermilion,
                    out _,
                    out RectTransform cardRoot,
                    out LetterpressModalViewRefs modalRefs);

                // .lp-header: 左对齐 21px 标题 + 1px 顶分割线
                TMP_Text headerTitle = BootSetupCommon.CreateTmpChild(cardRoot, "HeaderTitle", "退出游戏", boldFont, 21f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft);
                headerTitle.characterSpacing = 8f;
                UiPaperKitCommon.CenterRect(headerTitle.rectTransform, new Vector2(0f, 88f), new Vector2(380f, 30f));

                UiPaperKitCommon.CreateDivider(cardRoot, "TopDivider", kit, new Vector2(0f, 60f), 380f);

                // 原 Title 节点作为左对齐 17px 正文文案保留 fileID
                TMP_Text copyTmp = PlaceStyledText(
                    titleTr,
                    cardRoot,
                    new Vector2(0f, 8f),
                    new Vector2(380f, 72f),
                    boldFont,
                    17f,
                    UiPaperKitCommon.InkPrimary,
                    TextAlignmentOptions.MidlineLeft,
                    true);
                if (copyTmp != null)
                {
                    copyTmp.text = "确定要退出《一币不让》吗？";
                    copyTmp.lineSpacing = 8f;
                }

                UiPaperKitCommon.CreateDivider(cardRoot, "QuitDivider", kit, new Vector2(0f, -44f), 380f);

                if (cancelTr != null)
                {
                    cancelTr.SetParent(cardRoot, false);
                    UiPaperKitCommon.CenterRect(cancelTr as RectTransform, new Vector2(-150f, -82f), new Vector2(80f, 36f));
                    var cLbl = cancelTr.GetComponentInChildren<TMP_Text>(true);
                    if (cLbl != null) cLbl.text = "取消";
                    UiPaperKitCommon.StyleGhostButton(cancelTr, boldFont, UiPaperKitCommon.InkSecondary, UiPaperKitCommon.InkPrimary, 14f, TextAlignmentOptions.MidlineLeft);
                }

                if (confirmTr != null)
                {
                    confirmTr.SetParent(cardRoot, false);
                    UiPaperKitCommon.CenterRect(confirmTr as RectTransform, new Vector2(102f, -82f), new Vector2(176f, 42f));
                    UiPaperKitCommon.StyleHexButton(confirmTr, kit, boldFont, regularFont, "确认退出", "QUIT", false, true);
                }

                UiPaperKitCommon.AssignLetterpressTexts(modalRefs, headerTitle, copyTmp);

                UiPaperKitCommon.SetLayerRecursive(root, root.layer);
                root.SetActive(false);
                EditorUtility.SetDirty(root);
                BootSetupCommon.SavePrefabAssetOrThrow(root, QuitConfirmPanelPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void UpdateKeyboardBindingsPanelPrefab(
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            UiPaperKitCommon.PaperKitSprites kit)
        {
            if (!File.Exists(KeyboardBindingsPanelPath))
            {
                Debug.LogWarning("[BootSecondaryModalsSetup] 未找到预制体：" + KeyboardBindingsPanelPath);
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(KeyboardBindingsPanelPath);
            try
            {
                Transform titleTr = BootSetupCommon.FindDeepChild(root.transform, "Title");
                Transform deviceBtnTr = BootSetupCommon.FindDeepChild(root.transform, "DeviceButton");
                Transform messageTr = BootSetupCommon.FindDeepChild(root.transform, "Message");
                Transform resetTr = BootSetupCommon.FindDeepChild(root.transform, "ResetButton");
                Transform closeTr = BootSetupCommon.FindDeepChild(root.transform, "CloseButton");

                var bindingTrs = new Transform[9];
                for (int i = 0; i < 9; i++)
                {
                    bindingTrs[i] = BootSetupCommon.FindDeepChild(root.transform, "Binding" + i);
                    if (bindingTrs[i] != null) bindingTrs[i].SetParent(root.transform, false);
                }
                if (titleTr != null) titleTr.SetParent(root.transform, false);
                if (deviceBtnTr != null) deviceBtnTr.SetParent(root.transform, false);
                if (messageTr != null) messageTr.SetParent(root.transform, false);
                if (resetTr != null) resetTr.SetParent(root.transform, false);
                if (closeTr != null) closeTr.SetParent(root.transform, false);

                UiPaperKitCommon.BuildLetterpressShell(
                    root,
                    kit,
                    UiPaperKitCommon.DefaultReferenceSize,
                    new Vector2(760f, 440f),
                    UiPaperKitCommon.Cobalt,
                    out _,
                    out RectTransform cardRoot,
                    out LetterpressModalViewRefs modalRefs);

                // 顶栏：左对齐 "按键设置" (21px) + 右侧双底线页签 "键盘" | "手柄"
                TMP_Text titleTmp = PlaceStyledText(
                    titleTr,
                    cardRoot,
                    new Vector2(-210f, 186f),
                    new Vector2(280f, 32f),
                    boldFont,
                    21f,
                    UiPaperKitCommon.InkPrimary,
                    TextAlignmentOptions.MidlineLeft,
                    false);
                if (titleTmp != null)
                {
                    titleTmp.text = "按键设置";
                    titleTmp.characterSpacing = 8f;
                }

                Button kbTabBtn = CreateUnderlineTabButton(cardRoot, "KeyboardTabButton", "键盘", new Vector2(262f, 186f), boldFont, true, out TMP_Text kbTabLbl, out Image kbTabUnderline);
                Image gamepadUnderline = StyleExistingGamepadTabButton(deviceBtnTr, cardRoot, new Vector2(326f, 186f), boldFont, out TMP_Text gamepadTabLbl);

                UiPaperKitCommon.CreateDivider(cardRoot, "HeaderDivider", kit, new Vector2(0f, 158f), 700f);

                // 2 列无框键位行 (.bind-row + 独立右侧 88x28 浅纸键帽 .bind-cap)
                var rowKeycapBgs = new Image[9];
                var rowKeycapLabels = new TMP_Text[9];
                var rowActionLabels = new TMP_Text[9];
                for (int i = 0; i < 9; i++)
                {
                    Transform bTr = bindingTrs[i];
                    if (bTr == null) continue;
                    int col = i % 2;
                    int row = i / 2;
                    float x = col == 0 ? -183f : 183f;
                    float y = 122f - row * 48f;
                    bTr.SetParent(cardRoot, false);
                    UiPaperKitCommon.CenterRect(bTr as RectTransform, new Vector2(x, y), new Vector2(334f, 42f));
                    StyleBorderlessBindingRow(
                        bTr,
                        kit,
                        boldFont,
                        out rowActionLabels[i],
                        out rowKeycapBgs[i],
                        out rowKeycapLabels[i]);
                }

                // 提示文案移入正文底端、FooterDivider 之上
                TMP_Text msgTmp = PlaceStyledText(
                    messageTr,
                    cardRoot,
                    new Vector2(0f, -116f),
                    new Vector2(700f, 24f),
                    boldFont,
                    12.5f,
                    UiPaperKitCommon.InkMuted,
                    TextAlignmentOptions.MidlineLeft,
                    false);

                UiPaperKitCommon.CreateDivider(cardRoot, "FooterDivider", kit, new Vector2(0f, -142f), 700f);

                // 底栏：左无框 "恢复默认" + 右无框炭黑 "关闭"（移除错误钴蓝六边形）
                if (resetTr != null)
                {
                    resetTr.SetParent(cardRoot, false);
                    UiPaperKitCommon.CenterRect(resetTr as RectTransform, new Vector2(-304f, -180f), new Vector2(92f, 34f));
                    var rLbl = resetTr.GetComponentInChildren<TMP_Text>(true);
                    if (rLbl != null) rLbl.text = "恢复默认";
                    UiPaperKitCommon.StyleGhostButton(resetTr, boldFont, UiPaperKitCommon.InkSecondary, UiPaperKitCommon.InkPrimary, 14f, TextAlignmentOptions.MidlineLeft);
                }

                if (closeTr != null)
                {
                    closeTr.SetParent(cardRoot, false);
                    UiPaperKitCommon.CenterRect(closeTr as RectTransform, new Vector2(316f, -180f), new Vector2(68f, 34f));
                    var cLbl = closeTr.GetComponentInChildren<TMP_Text>(true);
                    if (cLbl != null) cLbl.text = "关闭";
                    UiPaperKitCommon.StyleGhostButton(closeTr, boldFont, UiPaperKitCommon.InkPrimary, UiPaperKitCommon.Cobalt, 14f, TextAlignmentOptions.MidlineRight);
                }

                UiPaperKitCommon.AssignLetterpressTexts(modalRefs, titleTmp, msgTmp);

                var paperRefs = root.GetComponent<KeyboardBindingsPaperViewRefs>();
                if (paperRefs == null) paperRefs = root.AddComponent<KeyboardBindingsPaperViewRefs>();
                var paperSo = new SerializedObject(paperRefs);
                BootSetupCommon.AssignArray(paperSo, "bindingRowBackgrounds", rowKeycapBgs);
                BootSetupCommon.AssignArray(paperSo, "bindingRowLabels", rowKeycapLabels);
                BootSetupCommon.AssignArray(paperSo, "bindingActionLabels", rowActionLabels);
                BootSetupCommon.AssignObject(paperSo, "keyboardTabButton", kbTabBtn);
                BootSetupCommon.AssignObject(paperSo, "keyboardTabLabel", kbTabLbl);
                BootSetupCommon.AssignObject(paperSo, "keyboardTabUnderline", kbTabUnderline);
                BootSetupCommon.AssignObject(paperSo, "gamepadTabLabel", gamepadTabLbl);
                BootSetupCommon.AssignObject(paperSo, "deviceTabUnderline", gamepadUnderline);
                paperSo.FindProperty("normalKeycapColor").colorValue = UiPaperKitCommon.KeycapPaper;
                paperSo.FindProperty("capturingKeycapColor").colorValue = UiPaperKitCommon.Vermilion;
                paperSo.FindProperty("normalTextColor").colorValue = UiPaperKitCommon.InkPrimary;
                paperSo.FindProperty("capturingTextColor").colorValue = UiPaperKitCommon.InkOnAccent;
                paperSo.FindProperty("normalMessageColor").colorValue = UiPaperKitCommon.InkMuted;
                paperSo.FindProperty("successMessageColor").colorValue = UiPaperKitCommon.Emerald;
                paperSo.FindProperty("errorMessageColor").colorValue = UiPaperKitCommon.VermilionDeep;
                paperSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(paperRefs);

                var kbPanel = root.GetComponent<KeyboardBindingsPanel>();
                if (kbPanel != null)
                {
                    var kbSo = new SerializedObject(kbPanel);
                    BootSetupCommon.AssignObject(kbSo, "paperRefs", paperRefs);
                    kbSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(kbPanel);
                }

                UiPaperKitCommon.SetLayerRecursive(root, root.layer);
                root.SetActive(false);
                EditorUtility.SetDirty(root);
                BootSetupCommon.SavePrefabAssetOrThrow(root, KeyboardBindingsPanelPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void StyleBorderlessBindingRow(
            Transform rowTr,
            UiPaperKitCommon.PaperKitSprites kit,
            TMP_FontAsset boldFont,
            out TMP_Text actionLabelOut,
            out Image keycapBgOut,
            out TMP_Text keycapLabelOut)
        {
            // 先救出原 bindingLabels[i]（通常命名为 Label）
            TMP_Text rescuedKeyLabel = null;
            TMP_Text[] existingTmps = rowTr.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < existingTmps.Length; i++)
            {
                if (existingTmps[i].name != "ActionLabel")
                {
                    rescuedKeyLabel = existingTmps[i];
                    break;
                }
            }
            if (rescuedKeyLabel != null && rescuedKeyLabel.transform.parent != rowTr)
            {
                rescuedKeyLabel.transform.SetParent(rowTr, false);
            }

            BootSetupCommon.DestroyChildIfFound(rowTr, "RowDivider");
            BootSetupCommon.DestroyChildIfFound(rowTr, "ActionLabel");
            BootSetupCommon.DestroyChildIfFound(rowTr, "KeycapBg");

            // 行本身完全透明（仅作整行点击热区）
            var rootImg = rowTr.GetComponent<Image>();
            if (rootImg != null)
            {
                rootImg.sprite = null;
                rootImg.type = Image.Type.Simple;
                rootImg.color = new Color(1f, 1f, 1f, 0f);
                rootImg.raycastTarget = true;
            }

            Image bottomRule = BootSetupCommon.CreateImageChild(rowTr, "RowDivider", UiPaperKitCommon.InkRowDivider, null);
            bottomRule.raycastTarget = false;
            bottomRule.rectTransform.anchorMin = new Vector2(0f, 0f);
            bottomRule.rectTransform.anchorMax = new Vector2(1f, 0f);
            bottomRule.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottomRule.rectTransform.offsetMin = Vector2.zero;
            bottomRule.rectTransform.offsetMax = new Vector2(0f, 1f);

            actionLabelOut = BootSetupCommon.CreateTmpChild(rowTr, "ActionLabel", string.Empty, boldFont, 14f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft);
            actionLabelOut.rectTransform.anchorMin = Vector2.zero;
            actionLabelOut.rectTransform.anchorMax = Vector2.one;
            actionLabelOut.rectTransform.offsetMin = new Vector2(4f, 0f);
            actionLabelOut.rectTransform.offsetMax = new Vector2(-108f, 0f);

            // 右侧独立 88x28 浅纸键帽 (.bind-cap, PaperKeycap_Fill border 8,8,8,8 -> 零溢出)
            keycapBgOut = BootSetupCommon.CreateImageChild(rowTr, "KeycapBg", UiPaperKitCommon.KeycapPaper, kit.KeycapFill);
            keycapBgOut.type = kit.KeycapFill != null ? Image.Type.Sliced : Image.Type.Simple;
            keycapBgOut.raycastTarget = false;
            var capRt = keycapBgOut.rectTransform;
            capRt.anchorMin = new Vector2(1f, 0.5f);
            capRt.anchorMax = new Vector2(1f, 0.5f);
            capRt.pivot = new Vector2(1f, 0.5f);
            capRt.anchoredPosition = new Vector2(-4f, 0f);
            capRt.sizeDelta = new Vector2(92f, 28f);

            if (rescuedKeyLabel == null)
            {
                rescuedKeyLabel = BootSetupCommon.CreateTmpChild(capRt, "Label", string.Empty, boldFont, 12.5f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.Center);
            }
            else
            {
                rescuedKeyLabel.transform.SetParent(capRt, false);
            }
            rescuedKeyLabel.rectTransform.anchorMin = Vector2.zero;
            rescuedKeyLabel.rectTransform.anchorMax = Vector2.one;
            rescuedKeyLabel.rectTransform.offsetMin = new Vector2(6f, 0f);
            rescuedKeyLabel.rectTransform.offsetMax = new Vector2(-6f, 0f);
            UiPaperKitCommon.StyleTmpText(rescuedKeyLabel, boldFont, 12.5f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.Center, false);
            rescuedKeyLabel.overflowMode = TextOverflowModes.Ellipsis;
            keycapLabelOut = rescuedKeyLabel;

            var btn = rowTr.GetComponent<Button>();
            if (btn != null)
            {
                btn.targetGraphic = keycapBgOut;
                btn.transition = Selectable.Transition.ColorTint;
                btn.colors = new ColorBlock
                {
                    normalColor = Color.white,
                    highlightedColor = new Color(1.04f, 1.03f, 1.01f, 1f),
                    pressedColor = new Color(0.92f, 0.90f, 0.86f, 1f),
                    selectedColor = new Color(1f, 0.97f, 0.90f, 1f),
                    disabledColor = new Color(0.88f, 0.86f, 0.82f, 0.55f),
                    colorMultiplier = 1f,
                    fadeDuration = 0.08f
                };
            }

            UiPaperKitCommon.ApplyPaperFocusHighlight(rowTr);
        }

        private static Button CreateUnderlineTabButton(
            RectTransform parent,
            string name,
            string labelText,
            Vector2 anchoredPos,
            TMP_FontAsset boldFont,
            bool initiallySelected,
            out TMP_Text labelOut,
            out Image underlineOut)
        {
            BootSetupCommon.DestroyChildIfFound(parent, name);
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            UiPaperKitCommon.CenterRect(go.GetComponent<RectTransform>(), anchoredPos, new Vector2(54f, 30f));

            Image bg = go.GetComponent<Image>();
            bg.sprite = null;
            bg.color = new Color(1f, 1f, 1f, 0f);
            bg.raycastTarget = true;

            labelOut = BootSetupCommon.CreateTmpChild(
                go.transform,
                "Label",
                labelText,
                boldFont,
                14f,
                initiallySelected ? UiPaperKitCommon.Cobalt : UiPaperKitCommon.InkMuted,
                TextAlignmentOptions.Center);
            labelOut.characterSpacing = 8f;
            BootSetupCommon.StretchFull(labelOut.rectTransform);
            labelOut.rectTransform.offsetMin = new Vector2(0f, 4f);

            underlineOut = BootSetupCommon.CreateImageChild(go.transform, "Underline", UiPaperKitCommon.Cobalt, null);
            underlineOut.raycastTarget = false;
            underlineOut.rectTransform.anchorMin = new Vector2(0f, 0f);
            underlineOut.rectTransform.anchorMax = new Vector2(1f, 0f);
            underlineOut.rectTransform.pivot = new Vector2(0.5f, 0f);
            underlineOut.rectTransform.offsetMin = Vector2.zero;
            underlineOut.rectTransform.offsetMax = new Vector2(0f, 2f);
            underlineOut.enabled = initiallySelected;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;
            UiPaperKitCommon.ApplyPaperFocusHighlight(go.transform);
            return btn;
        }

        private static Image StyleExistingGamepadTabButton(
            Transform deviceBtnTr,
            RectTransform cardRoot,
            Vector2 anchoredPos,
            TMP_FontAsset boldFont,
            out TMP_Text labelOut)
        {
            labelOut = null;
            if (deviceBtnTr == null) return null;

            deviceBtnTr.SetParent(cardRoot, false);
            UiPaperKitCommon.CenterRect(deviceBtnTr as RectTransform, anchoredPos, new Vector2(54f, 30f));

            var bgImg = deviceBtnTr.GetComponent<Image>();
            if (bgImg != null)
            {
                bgImg.sprite = null;
                bgImg.type = Image.Type.Simple;
                bgImg.color = new Color(1f, 1f, 1f, 0f);
                bgImg.raycastTarget = true;
            }

            var btn = deviceBtnTr.GetComponent<Button>();
            if (btn != null)
            {
                btn.targetGraphic = bgImg;
                btn.transition = Selectable.Transition.None;
            }

            labelOut = deviceBtnTr.GetComponentInChildren<TMP_Text>(true);
            if (labelOut != null)
            {
                labelOut.text = "手柄";
                labelOut.characterSpacing = 8f;
                BootSetupCommon.StretchFull(labelOut.rectTransform);
                labelOut.rectTransform.offsetMin = new Vector2(0f, 4f);
                UiPaperKitCommon.StyleTmpText(labelOut, boldFont, 14f, UiPaperKitCommon.InkMuted, TextAlignmentOptions.Center, false);
            }

            BootSetupCommon.DestroyChildIfFound(deviceBtnTr, "Underline");
            var underline = BootSetupCommon.CreateImageChild(deviceBtnTr, "Underline", UiPaperKitCommon.Cobalt, null);
            underline.raycastTarget = false;
            underline.rectTransform.anchorMin = new Vector2(0f, 0f);
            underline.rectTransform.anchorMax = new Vector2(1f, 0f);
            underline.rectTransform.pivot = new Vector2(0.5f, 0f);
            underline.rectTransform.offsetMin = Vector2.zero;
            underline.rectTransform.offsetMax = new Vector2(0f, 2f);
            underline.enabled = false;

            UiPaperKitCommon.ApplyPaperFocusHighlight(deviceBtnTr);
            return underline;
        }

        private static RectTransform CreateLayoutGroupRow(Transform parent, string name, RectOffset padding, float spacing, bool vertical)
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

        private static RectTransform CreateSettingsRow(RectTransform parent, string name, float height, float spacing)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            go.transform.SetParent(parent, false);
            var hlg = go.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            ConfigureLayoutElement(go, -1f, height, 1f, 0f);
            return go.GetComponent<RectTransform>();
        }

        private static LayoutElement ConfigureLayoutElement(GameObject go, float preferredWidth, float preferredHeight, float flexibleWidth, float flexibleHeight)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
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

        private static TMP_Text PlaceStyledText(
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
            UiPaperKitCommon.CenterRect(tr as RectTransform, anchoredPos, sizeDelta);
            var tmp = tr.GetComponent<TMP_Text>();
            UiPaperKitCommon.StyleTmpText(tmp, font, size, color, align, wrap);
            return tmp;
        }
    }
}
