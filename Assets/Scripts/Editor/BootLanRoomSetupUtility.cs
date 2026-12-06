using System;
using System.Collections.Generic;
using System.IO;
using EachOneCoin.Gameplay.Boot;
using EachOneCoin.Gameplay.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Editor
{
    /// <summary>
    /// 阶段 4 LanRoomPanel 纸艺联机大厅幂等预制体装配工具（1:1 对齐 HTML #screen-lanroom 1600x900 原型）。
    /// 仅修改 LanRoomPanel.prefab 源资产，零改动任何 .unity 场景。
    /// 原地救出并保留全部 20 个既有子节点以 100% 维持 BootScene.unity 跨文件 fileID 与持久事件。
    /// </summary>
    public static class BootLanRoomSetupUtility
    {
        public const string MenuPath = "EachOneCoin/Setup/MainMenu/Apply Phase 4 (LanRoomPanel)";

        public const string LanRoomArtDir = "Assets/Art/UI/LanRoom";
        public const string MapBlueprintArtDir = "Assets/Art/UI/MapBlueprint";
        public const string PortraitArtDir = "Assets/Art/UI/HUD/PlayerStatus";
        public const string LanRoomPanelPath = BootSetupCommon.BootUiDir + "/LanRoomPanel.prefab";

        private static readonly Color TicketPaper = new Color(0.980f, 0.973f, 0.949f, 1f);         // #FAF8F2
        private static readonly Color ViewfinderBg = new Color(0.114f, 0.125f, 0.149f, 1f);        // #1D2026
        private static readonly Color ScanGuideAmber = new Color(0.898f, 0.604f, 0.071f, 0.85f);   // rgba(229,154,18,0.85)
        private static readonly Color EmptyBorderRest = new Color(0.122f, 0.133f, 0.157f, 0.24f);
        private static readonly Color PortraitFrameColor = new Color(1f, 0.992f, 0.973f, 0.92f);
        private static readonly Color PortraitShadowColor = new Color(1f, 1f, 1f, 0.42f);

        private static readonly string[] SeatQuadrantLabels =
        {
            "席位 1 · 红",
            "席位 2 · 蓝",
            "席位 3 · 绿",
            "席位 4 · 黄"
        };

        private static readonly Color[] SeatPaperColors =
        {
            new Color(1.000f, 0.945f, 0.949f, 1f), // 0 红 #FFF1F2
            new Color(0.933f, 0.961f, 1.000f, 1f), // 1 蓝 #EEF5FF
            new Color(0.929f, 0.980f, 0.953f, 1f), // 2 绿 #EDFAF3
            new Color(1.000f, 0.973f, 0.894f, 1f)  // 3 黄 #FFF8E4
        };

        private static readonly Color[] SeatTapeColors =
        {
            new Color(0.878f, 0.196f, 0.275f, 0.24f), // 0 红
            new Color(0.110f, 0.369f, 0.890f, 0.22f), // 1 蓝
            new Color(0.078f, 0.651f, 0.451f, 0.22f), // 2 绿
            new Color(0.898f, 0.604f, 0.071f, 0.30f)  // 3 黄
        };

        private static readonly Color[] SeatFactionColors =
        {
            new Color(0.878f, 0.196f, 0.275f, 1f), // #E03246
            new Color(0.110f, 0.369f, 0.890f, 1f), // #1C5EE3
            new Color(0.078f, 0.651f, 0.451f, 1f), // #14A673
            new Color(0.925f, 0.627f, 0.078f, 1f)  // #ECA014（对齐装扮页阵营色）
        };

        private static readonly Vector2[] QuadLabelPositions =
        {
            new Vector2(-348f, 224f),
            new Vector2(20f, 224f),
            new Vector2(-348f, -16f),
            new Vector2(20f, -16f)
        };

        private static readonly Vector2[] SeatPositions =
        {
            new Vector2(-184f, 112f),
            new Vector2(184f, 112f),
            new Vector2(-184f, -128f),
            new Vector2(184f, -128f)
        };

        // Unity Z 正值 = 逆时针，与 CSS rotate(-1.7deg, +1.4deg, +1.5deg, -1.3deg) 视觉一一对应
        private static readonly float[] SeatRotations = { 1.7f, -1.4f, -1.5f, 1.3f };
        private static readonly float[] TapeRotations = { -2.4f, 2.1f, 1.8f, -2.2f };

        private struct LanRoomSprites
        {
            public Sprite TicketTearDivider;
            public Sprite TicketBandDots;
            public Sprite PartyTicketFill;
            public Sprite PartyTicketOutline;
            public Sprite PartyTicketBandDots;
            public Sprite StickyNoteBg;
            public Sprite EmptySeatDashed;
            public Sprite IconHostCrown;
            public Sprite IconWardrobeHanger;
            public Sprite IconQrScan;
            public Sprite IconReconnect;
            public Sprite WashiTape;
            public Sprite DifficultyDiamond;
            public Sprite PortraitDefault;
            public Sprite PortraitMask;
            public Sprite PortraitFrame;
            public Sprite PortraitSoftShadow;
        }

        private struct WardrobePortraitTemplate
        {
            public RectTransform AccessoryRoot;
            public Vector2 ReferenceAccessorySize;
            public Image ExtraAccessorySource;
            public WardrobeAccessoryPreview[] AccessoryPreviews;
        }

        [MenuItem(MenuPath)]
        public static void ApplyAllPhase4()
        {
            if (BootSetupCommon.RejectIfPlaying("Apply Phase 4 (LanRoomPanel)")) return;

            ApplyLanRoomPanelInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BootLanRoomSetup] 阶段 4（LanRoomPanel 纸艺联机大厅）装配完成。");
        }

        public static void ApplyLanRoomPanel()
        {
            if (BootSetupCommon.RejectIfPlaying("Apply LanRoomPanel")) return;

            ApplyLanRoomPanelInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static LanRoomSprites EnsureLanRoomSprites()
        {
            return new LanRoomSprites
            {
                TicketTearDivider = LoadSprite(LanRoomArtDir + "/TicketTearDivider.png", new Vector4(24f, 0f, 24f, 0f)),
                TicketBandDots = LoadSprite(LanRoomArtDir + "/TicketBandDots.png", new Vector4(16f, 0f, 16f, 0f)),
                PartyTicketFill = LoadSprite(LanRoomArtDir + "/PartyTicket_Fill.png", new Vector4(24f, 24f, 24f, 24f)),
                PartyTicketOutline = LoadSprite(LanRoomArtDir + "/PartyTicket_Outline.png", new Vector4(24f, 24f, 24f, 24f)),
                PartyTicketBandDots = LoadSprite(LanRoomArtDir + "/PartyTicket_BandDots.png", new Vector4(24f, 0f, 24f, 0f)),
                StickyNoteBg = LoadSprite(LanRoomArtDir + "/StickyNote_Bg.png", new Vector4(16f, 16f, 16f, 16f)),
                EmptySeatDashed = LoadSprite(LanRoomArtDir + "/EmptySeat_Dashed.png", new Vector4(16f, 16f, 16f, 16f)),
                IconHostCrown = LoadSprite(LanRoomArtDir + "/Icon_HostCrown.png", Vector4.zero),
                IconWardrobeHanger = LoadSprite(LanRoomArtDir + "/Icon_WardrobeHanger.png", Vector4.zero),
                IconQrScan = LoadSprite(LanRoomArtDir + "/Icon_QrScan.png", Vector4.zero),
                IconReconnect = LoadSprite(LanRoomArtDir + "/Icon_Reconnect.png", Vector4.zero),
                WashiTape = LoadSprite(MapBlueprintArtDir + "/BlueprintWashiTape.png", new Vector4(12f, 0f, 12f, 0f)),
                DifficultyDiamond = LoadSprite(MapBlueprintArtDir + "/DifficultyDiamond.png", Vector4.zero),
                PortraitDefault = AssetDatabase.LoadAssetAtPath<Sprite>(PortraitArtDir + "/PortraitDefault.asset"),
                PortraitMask = AssetDatabase.LoadAssetAtPath<Sprite>(PortraitArtDir + "/PortraitCircleMask.asset"),
                PortraitFrame = AssetDatabase.LoadAssetAtPath<Sprite>(PortraitArtDir + "/PortraitCircleFrame.asset"),
                PortraitSoftShadow = BootSetupCommon.LoadBootSprite("WardrobeSoftShadow.png")
            };
        }

        private static WardrobePortraitTemplate LoadWardrobePortraitTemplate()
        {
            var template = new WardrobePortraitTemplate
            {
                ReferenceAccessorySize = new Vector2(337f * 0.92f, 337f * 0.96f),
                AccessoryPreviews = Array.Empty<WardrobeAccessoryPreview>()
            };

            GameObject wardrobePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BootSetupCommon.WardrobePanelPath);
            if (wardrobePrefab == null)
            {
                Debug.LogWarning("[BootLanRoomSetup] 未找到装扮预制体，无法同步静态配饰预览层：" + BootSetupCommon.WardrobePanelPath);
                return template;
            }

            Transform srcPortraitRoot = BootSetupCommon.FindDeepChild(wardrobePrefab.transform, "PortraitRoot");
            Transform srcCircleMask = srcPortraitRoot != null ? srcPortraitRoot.Find("CircleMaskRoot") : null;
            Transform srcAccessoryRoot = srcCircleMask != null ? srcCircleMask.Find("AccessoryPreviewRoot") : null;
            if (srcAccessoryRoot is RectTransform accRt)
            {
                RectTransform portraitRt = srcPortraitRoot as RectTransform;
                Vector2 portraitSize = portraitRt != null && portraitRt.sizeDelta.x > 1f && portraitRt.sizeDelta.y > 1f
                    ? portraitRt.sizeDelta
                    : new Vector2(345f, 345f);
                RectTransform maskRt = srcCircleMask as RectTransform;
                Vector2 maskSize = maskRt != null
                    ? ResolveChildRectSize(maskRt, portraitSize)
                    : new Vector2(portraitSize.x - 8f, portraitSize.y - 8f);
                Vector2 accSize = ResolveChildRectSize(accRt, maskSize);
                if (accSize.x > 1f && accSize.y > 1f)
                {
                    template.ReferenceAccessorySize = accSize;
                }
                template.AccessoryRoot = accRt;
            }

            var wardrobeRefs = wardrobePrefab.GetComponent<WardrobePaperViewRefs>();
            if (wardrobeRefs != null)
            {
                template.ExtraAccessorySource = wardrobeRefs.ExtraAccessoryPreview;
                if (wardrobeRefs.AccessoryPreviews != null)
                {
                    template.AccessoryPreviews = wardrobeRefs.AccessoryPreviews;
                }
            }

            return template;
        }

        private static Vector2 ResolveChildRectSize(RectTransform rt, Vector2 parentSize)
        {
            return new Vector2(
                (rt.anchorMax.x - rt.anchorMin.x) * parentSize.x + rt.sizeDelta.x,
                (rt.anchorMax.y - rt.anchorMin.y) * parentSize.y + rt.sizeDelta.y);
        }

        private static void ApplyLanRoomPanelInternal()
        {
            if (!File.Exists(LanRoomPanelPath))
            {
                Debug.LogWarning("[BootLanRoomSetup] 未找到预制体：" + LanRoomPanelPath);
                return;
            }

            BootSetupCommon.ResolveBootFonts(out TMP_FontAsset boldFont, out TMP_FontAsset regularFont);
            UiPaperKitCommon.PaperKitSprites kit = UiPaperKitCommon.EnsurePaperKitSprites();
            LanRoomSprites lanSprites = EnsureLanRoomSprites();
            WardrobePortraitTemplate wardrobePortrait = LoadWardrobePortraitTemplate();
            var theme = AssetDatabase.LoadAssetAtPath<BootMenuThemeConfig>(BootSetupCommon.ThemeConfigPath);
            Sprite paperGrain = theme != null && theme.paperGrainSprite != null
                ? theme.paperGrainSprite
                : BootSetupCommon.LoadBootSprite("PaperBase_1920x1080.png");

            GameObject root = PrefabUtility.LoadPrefabContents(LanRoomPanelPath);
            try
            {
                AssignUiLayer(root);
                RectTransform rootRt = EnsureComponent<RectTransform>(root);
                BootSetupCommon.StretchFull(rootRt);

                // 1. 原地救出全部 20 个既有子节点，绝不销毁重建，100% 保留 BootScene.unity fileID 与持久事件
                Transform titleTr = BootSetupCommon.FindDeepChild(root.transform, "Title");
                Transform statusTr = BootSetupCommon.FindDeepChild(root.transform, "Status");
                Transform seatsTr = BootSetupCommon.FindDeepChild(root.transform, "Seats");
                Transform hostBtnTr = BootSetupCommon.FindDeepChild(root.transform, "HostButton");
                Transform joinBtnTr = BootSetupCommon.FindDeepChild(root.transform, "JoinButton");
                Transform npcFillBtnTr = BootSetupCommon.FindDeepChild(root.transform, "NpcFillButton");
                Transform startMatchBtnTr = BootSetupCommon.FindDeepChild(root.transform, "StartMatchButton");
                Transform reconnectBtnTr = BootSetupCommon.FindDeepChild(root.transform, "ReconnectButton");
                Transform addressTr = BootSetupCommon.FindDeepChild(root.transform, "Address");
                Transform addressLabelTr = BootSetupCommon.FindDeepChild(root.transform, "AddressLabel");
                Transform wardrobeBtnTr = BootSetupCommon.FindDeepChild(root.transform, "WardrobeButton");
                Transform npcDiffBtnTr = BootSetupCommon.FindDeepChild(root.transform, "NpcDifficultyButton");
                Transform mapSelectBtnTr = BootSetupCommon.FindDeepChild(root.transform, "MapSelectButton");
                Transform backBtnTr = BootSetupCommon.FindDeepChild(root.transform, "BackButton");
                Transform qrImageTr = BootSetupCommon.FindDeepChild(root.transform, "QrImage");
                Transform qrMessageTr = BootSetupCommon.FindDeepChild(root.transform, "QrMessage");
                Transform scanQrBtnTr = BootSetupCommon.FindDeepChild(root.transform, "ScanQrButton");
                Transform qrAddressBtnTr = BootSetupCommon.FindDeepChild(root.transform, "QrAddressButton");
                Transform qrCameraBtnTr = BootSetupCommon.FindDeepChild(root.transform, "QrCameraButton");
                Transform qrCancelBtnTr = BootSetupCommon.FindDeepChild(root.transform, "QrCancelButton");

                Transform[] rescued =
                {
                    titleTr, statusTr, seatsTr, hostBtnTr, joinBtnTr,
                    npcFillBtnTr, startMatchBtnTr, reconnectBtnTr, addressTr, addressLabelTr,
                    wardrobeBtnTr, npcDiffBtnTr, mapSelectBtnTr, backBtnTr, qrImageTr,
                    qrMessageTr, scanQrBtnTr, qrAddressBtnTr, qrCameraBtnTr, qrCancelBtnTr
                };
                for (int i = 0; i < rescued.Length; i++)
                {
                    if (rescued[i] != null) rescued[i].SetParent(root.transform, false);
                }

                // 2. 清理可重建容器与装饰层（幂等）
                BootSetupCommon.DestroyChildIfFound(root.transform, "TableDeboss");
                BootSetupCommon.DestroyChildIfFound(root.transform, "StageBox");
                BootSetupCommon.DestroyChildIfFound(root.transform, "PaperReliefOverlay");
                BootSetupCommon.DestroyChildIfFound(root.transform, "BottomRightDecorFold");
                BootSetupCommon.DestroyChildIfFound(root.transform, "LegacyBridge");

                // 3. 全屏冷压纸底（PaperBase 已含暖纸径向渐变，避免叠色发暗） + 桌面盲压几何线 TableDeboss
                Image rootBg = EnsureComponent<Image>(root);
                rootBg.sprite = paperGrain;
                rootBg.type = Image.Type.Simple;
                rootBg.color = paperGrain != null ? Color.white : UiPaperKitCommon.PaperMain;
                rootBg.raycastTarget = true;

                var debossGo = new GameObject("TableDeboss", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootTableDebossGraphic));
                debossGo.transform.SetParent(root.transform, false);
                AssignUiLayer(debossGo);
                var deboss = debossGo.GetComponent<BootTableDebossGraphic>();
                deboss.Configure(UiPaperKitCommon.DebossLine, 1.2f);
                BootSetupCommon.StretchFull(deboss.rectTransform);
                debossGo.transform.SetSiblingIndex(0);

                // 4. StageBox (1600×900, ApplySafeArea = true)
                var stageGo = new GameObject("StageBox", typeof(RectTransform), typeof(BootProportionalStageFitter));
                stageGo.transform.SetParent(root.transform, false);
                AssignUiLayer(stageGo);
                RectTransform stageRt = stageGo.GetComponent<RectTransform>();
                var stageFitter = stageGo.GetComponent<BootProportionalStageFitter>();
                stageFitter.Configure(BootProportionalStageFitter.FitMode.StageBox, UiPaperKitCommon.DefaultReferenceSize, 0.55f, 2.0f);
                stageFitter.ConfigureSafeArea(true);

                // 5. 无框顶栏 (Y = +372, 无 HeaderDivider; StatusDot 位于 Status 左侧)
                if (titleTr != null)
                {
                    titleTr.SetParent(stageRt, false);
                    AssignUiLayer(titleTr.gameObject);
                    UiPaperKitCommon.CenterRect(titleTr as RectTransform, new Vector2(-546f, 372f), new Vector2(180f, 44f));
                    var titleTmp = titleTr.GetComponent<TMP_Text>();
                    if (titleTmp != null)
                    {
                        titleTmp.text = "局域网联机";
                        titleTmp.characterSpacing = 8f;
                        UiPaperKitCommon.StyleTmpText(titleTmp, boldFont, 28f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft, false);
                    }
                }

                TMP_Text headerSub = BootSetupCommon.CreateTmpChild(
                    stageRt,
                    "HeaderSubtitle",
                    "LAN ROOM",
                    regularFont,
                    11f,
                    UiPaperKitCommon.InkMuted,
                    TextAlignmentOptions.MidlineLeft);
                AssignUiLayer(headerSub.gameObject);
                headerSub.characterSpacing = 14f;
                headerSub.enableWordWrapping = false;
                UiPaperKitCommon.CenterRect(headerSub.rectTransform, new Vector2(-382f, 366f), new Vector2(150f, 24f));

                var statusRowGo = new GameObject("StatusRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                statusRowGo.transform.SetParent(stageRt, false);
                AssignUiLayer(statusRowGo);
                RectTransform statusRowRt = statusRowGo.GetComponent<RectTransform>();
                UiPaperKitCommon.CenterRect(statusRowRt, new Vector2(452f, 372f), new Vector2(420f, 32f));
                var statusHlg = statusRowGo.GetComponent<HorizontalLayoutGroup>();
                statusHlg.childAlignment = TextAnchor.MiddleRight;
                statusHlg.spacing = 8f;
                statusHlg.childControlWidth = true;
                statusHlg.childControlHeight = false;
                statusHlg.childForceExpandWidth = false;
                statusHlg.childForceExpandHeight = false;

                Image statusDot = BootSetupCommon.CreateImageChild(
                    statusRowRt,
                    "StatusDot",
                    UiPaperKitCommon.Amber,
                    kit.SliderKnob != null ? kit.SliderKnob : lanSprites.PortraitMask);
                AssignUiLayer(statusDot.gameObject);
                statusDot.preserveAspect = true;
                statusDot.raycastTarget = false;
                statusDot.rectTransform.sizeDelta = new Vector2(8f, 8f);
                var dotLe = statusDot.gameObject.AddComponent<LayoutElement>();
                dotLe.minWidth = 8f;
                dotLe.preferredWidth = 8f;
                dotLe.minHeight = 8f;
                dotLe.preferredHeight = 8f;

                if (statusTr != null)
                {
                    statusTr.SetParent(statusRowRt, false);
                    AssignUiLayer(statusTr.gameObject);
                    var statusRt = statusTr as RectTransform;
                    if (statusRt != null)
                    {
                        statusRt.sizeDelta = new Vector2(120f, 28f);
                        statusRt.localScale = Vector3.one;
                    }
                    var statusTmp = statusTr.GetComponent<TMP_Text>();
                    if (statusTmp != null)
                    {
                        statusTmp.text = "尚未连接";
                        statusTmp.overflowMode = TextOverflowModes.Ellipsis;
                        statusTmp.characterSpacing = 3f;
                        UiPaperKitCommon.StyleTmpText(statusTmp, boldFont, 13.5f, UiPaperKitCommon.InkSecondary, TextAlignmentOptions.MidlineRight, false);
                    }
                }

                // 6. Row 1 Left: SeatMat (X = -254, Y = +45, 756 × 498，纵向拉长 10%) + 4 象限角标 + 2×2 竖版方形便利贴
                var seatMatGo = new GameObject("SeatMat", typeof(RectTransform), typeof(CanvasRenderer), typeof(LanSeatMatGridGraphic));
                seatMatGo.transform.SetParent(stageRt, false);
                AssignUiLayer(seatMatGo);
                RectTransform seatMatRt = seatMatGo.GetComponent<RectTransform>();
                UiPaperKitCommon.CenterRect(seatMatRt, new Vector2(-254f, 45f), new Vector2(756f, 498f));
                var matGrid = seatMatGo.GetComponent<LanSeatMatGridGraphic>();
                matGrid.raycastTarget = false;

                for (int i = 0; i < 4; i++)
                {
                    CreateQuadrantLabel(seatMatRt, i, QuadLabelPositions[i], SeatQuadrantLabels[i], SeatFactionColors[i], boldFont);
                }

                var seatViews = new LanRoomSeatStickyView[4];
                for (int i = 0; i < 4; i++)
                {
                    seatViews[i] = CreateSeatStickyCard(
                        seatMatRt,
                        i,
                        SeatPositions[i],
                        SeatRotations[i],
                        TapeRotations[i],
                        kit,
                        lanSprites,
                        wardrobePortrait,
                        boldFont,
                        regularFont);
                }

                // 原地样式化 WardrobeButton 为悬停展开式衣架纸标并初始收纳于 Seat_0.WardrobeBadgeMount
                LanWardrobeBadgeView wardrobeBadgeView = null;
                if (wardrobeBtnTr != null && seatViews[0] != null && seatViews[0].WardrobeBadgeMount != null)
                {
                    wardrobeBadgeView = StyleWardrobeBadgeButton(wardrobeBtnTr, seatViews[0].WardrobeBadgeMount, kit, lanSprites, boldFont);
                    wardrobeBtnTr.gameObject.SetActive(false);
                }

                // 7. Row 1 Right: PartyTicket (X = +422, Y = +46, 378 × 452, -0.8° Unity Z = CSS +0.8°)
                BuildPartyTicket(
                    stageRt,
                    kit,
                    lanSprites,
                    boldFont,
                    regularFont,
                    hostBtnTr,
                    joinBtnTr,
                    reconnectBtnTr,
                    addressTr,
                    qrImageTr,
                    qrMessageTr,
                    scanQrBtnTr,
                    qrAddressBtnTr,
                    qrCameraBtnTr,
                    qrCancelBtnTr,
                    out TMP_Text ticketBandTitle,
                    out TMP_Text ticketBandCode,
                    out GameObject idlePaneRoot,
                    out GameObject hostPaneRoot,
                    out GameObject scanPaneRoot,
                    out GameObject guestPaneRoot,
                    out GameObject qrStickerRoot,
                    out RawImage scanCameraRawImage,
                    out TMP_Text scanStatusText,
                    out RectTransform scanBeamRect,
                    out TMP_Text guestAddressText,
                    out Button guestLeaveButton,
                    out TMP_Text stampNoticeText,
                    out CanvasGroup stampNoticeGroup);

                // 8. Row 2 Left: LanParamsStrip (X = -254, Y = -300, 756 × 112：下移 48px，上排地图 / 补AI / AI难度点击切换，下排 3 列规则点击切换卡片)
                var paramsStripGo = new GameObject("LanParamsStrip", typeof(RectTransform));
                paramsStripGo.transform.SetParent(stageRt, false);
                AssignUiLayer(paramsStripGo);
                RectTransform paramsStripRt = paramsStripGo.GetComponent<RectTransform>();
                UiPaperKitCommon.CenterRect(paramsStripRt, new Vector2(-254f, -300f), new Vector2(756f, 112f));

                // 隐藏兼容桥接（先创建，用于收纳 Seats / AddressLabel 及 4 个后备 TMP_Dropdown）
                var legacyBridgeGo = new GameObject("LegacyBridge", typeof(RectTransform));
                legacyBridgeGo.transform.SetParent(root.transform, false);
                AssignUiLayer(legacyBridgeGo);
                UiPaperKitCommon.CenterRect(legacyBridgeGo.GetComponent<RectTransform>(), Vector2.zero, new Vector2(10f, 10f));

                TMP_Dropdown paintDropdown = UiPaperKitCommon.CreatePaperDropdown(
                    legacyBridgeGo.transform, "PaintDifficultyDropdown", kit, regularFont, boldFont,
                    UiPaperKitCommon.PaintDifficultyOptions, 1, 12.5f);
                TMP_Dropdown coinDropdown = UiPaperKitCommon.CreatePaperDropdown(
                    legacyBridgeGo.transform, "CoinDifficultyDropdown", kit, regularFont, boldFont,
                    UiPaperKitCommon.CoinDifficultyOptions, 1, 12.5f);
                TMP_Dropdown healthDropdown = UiPaperKitCommon.CreatePaperDropdown(
                    legacyBridgeGo.transform, "HealthDifficultyDropdown", kit, regularFont, boldFont,
                    UiPaperKitCommon.HealthDifficultyOptions, 1, 12.5f);
                TMP_Dropdown aiDropdown = UiPaperKitCommon.CreatePaperDropdown(
                    legacyBridgeGo.transform, "AiDifficultyDropdown", kit, regularFont, boldFont,
                    UiPaperKitCommon.AiDifficultyOptions, 0, 12.5f);

                RectTransform slotMapSelect = CreateSlot(paramsStripRt, "Slot_MapSelect", new Vector2(-256f, 30f), new Vector2(236f, 36f));
                CreateVerticalDivider(paramsStripRt, "ParamDivider_0", new Vector2(-126f, 30f), 16f);

                if (npcFillBtnTr != null)
                {
                    npcFillBtnTr.SetParent(paramsStripRt, false);
                    AssignUiLayer(npcFillBtnTr.gameObject);
                    UiPaperKitCommon.CenterRect(npcFillBtnTr as RectTransform, new Vector2(-18f, 30f), new Vector2(188f, 36f));
                    StyleFramelessParamButton(npcFillBtnTr, boldFont, 13.5f, false, kit);
                }

                CreateVerticalDivider(paramsStripRt, "ParamDivider_1", new Vector2(94f, 30f), 16f);
                RectTransform slotNpcDiff = CreateSlot(paramsStripRt, "Slot_NpcDifficulty", new Vector2(240f, 30f), new Vector2(248f, 38f));

                // 上排右侧：AI 难度点击切换按钮（顶掉原来独立的 DifficultyDiamond_0..2 显示，同时将内部 3 枚菱形回绑 LanRoomPaperViewRefs）
                PaperDifficultyAxisView aiAxisView = CreateLanTopAiCycleButton(
                    paramsStripRt,
                    "AiDifficultyCycleButton",
                    new Vector2(240f, 30f),
                    new Vector2(248f, 38f),
                    aiDropdown,
                    kit,
                    lanSprites.DifficultyDiamond,
                    boldFont,
                    out Image[] diamondIcons);

                UiPaperKitCommon.CreateDivider(paramsStripRt, "ParamRowDivider", kit, new Vector2(0f, 4f), 756f, UiPaperKitCommon.InkRowDivider);

                // 下排：3 列均分 756px（每列 244×56，间距 12px），依次为涂色与连通(4档)、金币生成(3档)、生命设置(4档)
                PaperDifficultyAxisView paintAxisView = CreateLanDifficultyCycleCard(
                    paramsStripRt, "PaintDifficultyCycleButton", "涂色与连通", -256f, 4,
                    paintDropdown, kit, lanSprites.DifficultyDiamond, boldFont, regularFont);

                PaperDifficultyAxisView coinAxisView = CreateLanDifficultyCycleCard(
                    paramsStripRt, "CoinDifficultyCycleButton", "金币生成", 0f, 3,
                    coinDropdown, kit, lanSprites.DifficultyDiamond, boldFont, regularFont);

                PaperDifficultyAxisView healthAxisView = CreateLanDifficultyCycleCard(
                    paramsStripRt, "HealthDifficultyCycleButton", "生命设置", 256f, 4,
                    healthDropdown, kit, lanSprites.DifficultyDiamond, boldFont, regularFont);

                // 9. Row 2 Right: StartMatchButton (X = +444, Y = -300, 242 × 48，与 LanParamsStrip 中心 Y 严格等高并居中于邀请函下方)
                if (startMatchBtnTr != null)
                {
                    startMatchBtnTr.SetParent(stageRt, false);
                    AssignUiLayer(startMatchBtnTr.gameObject);
                    UiPaperKitCommon.CenterRect(startMatchBtnTr as RectTransform, new Vector2(444f, -300f), new Vector2(242f, 48f));
                    UiPaperKitCommon.StyleHexButton(startMatchBtnTr, kit, boldFont, regularFont, "开始联机对局", "START", false, false);
                }

                // 10. 底栏 FooterHint (Y = -396, 居中对齐 HTML .t2-footer)
                TMP_Text footerHint = BootSetupCommon.CreateTmpChild(
                    stageRt,
                    "FooterHint",
                    "建房或输入地址加入 · 点击左上折角或按 Esc 返回",
                    regularFont,
                    12f,
                    UiPaperKitCommon.InkMuted,
                    TextAlignmentOptions.Center);
                AssignUiLayer(footerHint.gameObject);
                footerHint.characterSpacing = 6f;
                footerHint.enableWordWrapping = false;
                UiPaperKitCommon.CenterRect(footerHint.rectTransform, new Vector2(0f, -396f), new Vector2(960f, 24f));

                // 11. LegacyBridge (inactive)：继续收纳旧 Seats 与 AddressLabel，同时清理残留旧字体
                if (seatsTr != null)
                {
                    seatsTr.SetParent(legacyBridgeGo.transform, false);
                    ReplaceFontsRecursive(seatsTr, regularFont);
                }
                if (addressLabelTr != null)
                {
                    addressLabelTr.SetParent(legacyBridgeGo.transform, false);
                    ReplaceFontsRecursive(addressLabelTr, regularFont);
                }
                legacyBridgeGo.SetActive(false);

                // 12. 强约束根直接子节点（置于 StageBox 之后，确保绘于舞台之上且首帧缩放同步正确）
                if (mapSelectBtnTr != null)
                {
                    mapSelectBtnTr.SetParent(root.transform, false);
                    AssignUiLayer(mapSelectBtnTr.gameObject);
                    StyleFramelessParamButton(mapSelectBtnTr, boldFont, 13.5f, true, kit);
                    AttachAnchorFollower(mapSelectBtnTr, slotMapSelect);
                }

                if (npcDiffBtnTr != null)
                {
                    npcDiffBtnTr.SetParent(root.transform, false);
                    AssignUiLayer(npcDiffBtnTr.gameObject);
                    StyleFramelessParamButton(npcDiffBtnTr, boldFont, 13.5f, false, kit);
                    AttachAnchorFollower(npcDiffBtnTr, slotNpcDiff);
                    // 由四维难度下拉框接管 AI 难度设置，保留旧节点与 BootAnchorFollower 但默认隐藏
                    npcDiffBtnTr.gameObject.SetActive(false);
                }

                // 13. 右下钴蓝半调装饰折角 (146×146) + 左上钴蓝半调返回折角 (156×156，原地改造 BackButton)
                GameObject decorFold = UiPaperKitCommon.CreateHalftoneDecorDogEar(root.transform, UiPaperKitCommon.Cobalt);
                UiPaperKitCommon.SetLayerRecursive(decorFold, root.layer);

                BootCornerFoldView returnFold = ReuseButtonAsCornerFold(
                    backBtnTr,
                    root.transform,
                    UiPaperKitCommon.Cobalt,
                    UiPaperKitCommon.InkOnAccent,
                    boldFont,
                    regularFont,
                    out TMP_Text returnFoldMainLabel,
                    out TMP_Text returnFoldSubLabel);

                // 14. 全屏纸纹压顶（不拦截射线）
                if (theme != null && theme.paperReliefMaterial != null)
                {
                    UiPaperKitCommon.PlacePaperReliefOnTop(root.transform, theme.paperReliefMaterial);
                }

                // 15. 同步绑定预制体内 LanQrUI 的扫码独立预览与状态文案
                var qrUiComp = root.GetComponentInChildren<LanQrUI>(true);
                if (qrUiComp != null)
                {
                    var qrSo = new SerializedObject(qrUiComp);
                    BootSetupCommon.AssignObject(qrSo, "scanPreviewImage", scanCameraRawImage);
                    BootSetupCommon.AssignObject(qrSo, "scanMessageText", scanStatusText);
                    qrSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(qrUiComp);
                }

                // 15b. 挂载并绑定 MatchDifficultyDropdownView（后备 4 下拉框 + 可见 4 点击切换视图）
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

                // 16. 全量绑定 LanRoomPaperViewRefs（保留既有 21 字段 + 新增 4 字段）
                var refs = EnsureComponent<LanRoomPaperViewRefs>(root);
                var refsSo = new SerializedObject(refs);
                BootSetupCommon.AssignObject(refsSo, "stageBox", stageRt);
                BootSetupCommon.AssignObject(refsSo, "stageFitter", stageFitter);
                BootSetupCommon.AssignObject(refsSo, "returnCornerFold", returnFold);
                BootSetupCommon.AssignObject(refsSo, "returnFoldMainLabel", returnFoldMainLabel);
                BootSetupCommon.AssignObject(refsSo, "returnFoldSubLabel", returnFoldSubLabel);
                BootSetupCommon.AssignObject(refsSo, "statusDotImage", statusDot);
                BootSetupCommon.AssignArray(refsSo, "seatSlots", seatViews);
                BootSetupCommon.AssignObject(refsSo, "ticketBandTitleText", ticketBandTitle);
                BootSetupCommon.AssignObject(refsSo, "ticketBandCodeText", ticketBandCode);
                BootSetupCommon.AssignObject(refsSo, "idlePaneRoot", idlePaneRoot);
                BootSetupCommon.AssignObject(refsSo, "hostPaneRoot", hostPaneRoot);
                BootSetupCommon.AssignObject(refsSo, "scanPaneRoot", scanPaneRoot);
                BootSetupCommon.AssignObject(refsSo, "guestPaneRoot", guestPaneRoot);
                BootSetupCommon.AssignObject(refsSo, "qrStickerRoot", qrStickerRoot);
                BootSetupCommon.AssignObject(refsSo, "guestAddressText", guestAddressText);
                BootSetupCommon.AssignObject(refsSo, "guestLeaveButton", guestLeaveButton);
                BootSetupCommon.AssignObject(refsSo, "stampNoticeText", stampNoticeText);
                BootSetupCommon.AssignObject(refsSo, "stampNoticeGroup", stampNoticeGroup);
                BootSetupCommon.AssignArray(refsSo, "difficultyDiamondIcons", diamondIcons);
                BootSetupCommon.AssignObject(refsSo, "footerHintText", footerHint);
                BootSetupCommon.AssignObject(refsSo, "legacyBridgeRoot", legacyBridgeGo);
                BootSetupCommon.AssignObject(refsSo, "scanCameraRawImage", scanCameraRawImage);
                BootSetupCommon.AssignObject(refsSo, "scanStatusText", scanStatusText);
                BootSetupCommon.AssignObject(refsSo, "scanBeamRect", scanBeamRect);
                BootSetupCommon.AssignObject(refsSo, "wardrobeBadgeView", wardrobeBadgeView);
                refsSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(refs);

                if (root.GetComponentsInChildren<Text>(true).Length > 0 || root.GetComponentsInChildren<InputField>(true).Length > 0)
                {
                    throw new InvalidOperationException("LanRoomPanel.prefab 不应包含旧版 UnityEngine.UI.Text 或 UnityEngine.UI.InputField 组件。");
                }

                root.SetActive(false);
                EditorUtility.SetDirty(root);
                BootSetupCommon.SavePrefabAssetOrThrow(root, LanRoomPanelPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static PaperDifficultyAxisView CreateLanTopAiCycleButton(
            RectTransform parent,
            string buttonName,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            TMP_Dropdown backingDropdown,
            UiPaperKitCommon.PaperKitSprites kit,
            Sprite diamondSprite,
            TMP_FontAsset boldFont,
            out Image[] legacyDiamondIconsOut)
        {
            var btnGo = new GameObject(
                buttonName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button),
                typeof(UIFocusHighlight),
                typeof(PaperDifficultyAxisView));
            btnGo.transform.SetParent(parent, false);
            AssignUiLayer(btnGo);
            RectTransform btnRt = btnGo.GetComponent<RectTransform>();
            UiPaperKitCommon.CenterRect(btnRt, anchoredPos, sizeDelta);

            Image bgImg = btnGo.GetComponent<Image>();
            bgImg.sprite = kit.CardSmFill;
            bgImg.type = kit.CardSmFill != null ? Image.Type.Sliced : Image.Type.Simple;
            bgImg.color = UiPaperKitCommon.SurfacePaper;
            bgImg.raycastTarget = true;

            Button btn = btnGo.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = bgImg;
            UiPaperKitCommon.ApplyPaperFocusHighlight(btnGo.transform);

            Image outlineImg = BootSetupCommon.CreateImageChild(btnRt, "Outline", UiPaperKitCommon.Emerald, kit.CardSmOutline);
            AssignUiLayer(outlineImg.gameObject);
            outlineImg.type = kit.CardSmOutline != null ? Image.Type.Sliced : Image.Type.Simple;
            outlineImg.raycastTarget = false;
            BootSetupCommon.StretchFull(outlineImg.rectTransform);

            Image barImg = BootSetupCommon.CreateImageChild(btnRt, "AccentBar", UiPaperKitCommon.Emerald, null);
            AssignUiLayer(barImg.gameObject);
            barImg.raycastTarget = false;
            barImg.rectTransform.anchorMin = new Vector2(0f, 0f);
            barImg.rectTransform.anchorMax = new Vector2(1f, 0f);
            barImg.rectTransform.pivot = new Vector2(0.5f, 0f);
            barImg.rectTransform.offsetMin = new Vector2(2f, 0f);
            barImg.rectTransform.offsetMax = new Vector2(-2f, 2.5f);

            TMP_Text valTmp = BootSetupCommon.CreateTmpChild(
                btnRt,
                "ValueLabel",
                "AI 难度：简单",
                boldFont,
                13f,
                UiPaperKitCommon.InkPrimary,
                TextAlignmentOptions.MidlineLeft);
            AssignUiLayer(valTmp.gameObject);
            valTmp.characterSpacing = 1.5f;
            valTmp.enableWordWrapping = false;
            valTmp.overflowMode = TextOverflowModes.Ellipsis;
            valTmp.enableAutoSizing = true;
            valTmp.fontSizeMin = 9.5f;
            valTmp.fontSizeMax = 13.5f;
            valTmp.rectTransform.anchorMin = Vector2.zero;
            valTmp.rectTransform.anchorMax = Vector2.one;
            valTmp.rectTransform.offsetMin = new Vector2(12f, 1f);
            valTmp.rectTransform.offsetMax = new Vector2(-50f, 0f);

            var clusterGo = new GameObject("DiamondCluster", typeof(RectTransform));
            clusterGo.transform.SetParent(btnRt, false);
            AssignUiLayer(clusterGo);
            RectTransform clusterRt = clusterGo.GetComponent<RectTransform>();
            UiPaperKitCommon.CenterRect(clusterRt, new Vector2(sizeDelta.x * 0.5f - 26f, 1f), new Vector2(36f, 30f));

            legacyDiamondIconsOut = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                Image dImg = BootSetupCommon.CreateImageChild(clusterRt, "DifficultyDiamond_" + i, UiPaperKitCommon.Emerald, diamondSprite);
                AssignUiLayer(dImg.gameObject);
                dImg.preserveAspect = true;
                dImg.raycastTarget = false;
                UiPaperKitCommon.CenterRect(dImg.rectTransform, Vector2.zero, new Vector2(14f, 14f));
                legacyDiamondIconsOut[i] = dImg;
            }

            var axisView = btnGo.GetComponent<PaperDifficultyAxisView>();
            var so = new SerializedObject(axisView);
            so.FindProperty("mode").enumValueIndex = (int)PaperDifficultyAxisView.DisplayMode.CycleButton;
            BootSetupCommon.AssignObject(so, "backingDropdown", backingDropdown);
            so.FindProperty("compactLayout").boolValue = true;
            so.FindProperty("valuePrefix").stringValue = "AI 难度：";
            BootSetupCommon.AssignObject(so, "cycleButton", btn);
            BootSetupCommon.AssignObject(so, "cycleBackground", bgImg);
            BootSetupCommon.AssignObject(so, "cycleOutline", outlineImg);
            BootSetupCommon.AssignObject(so, "cycleAccentBar", barImg);
            BootSetupCommon.AssignObject(so, "cycleValueLabel", valTmp);
            BootSetupCommon.AssignArray(so, "diamondImages", legacyDiamondIconsOut);
            so.ApplyModifiedPropertiesWithoutUndo();
            axisView.SyncFromBacking(true);
            EditorUtility.SetDirty(axisView);
            return axisView;
        }

        private static PaperDifficultyAxisView CreateLanDifficultyCycleCard(
            RectTransform parent,
            string buttonName,
            string titleText,
            float centerX,
            int maxDiamonds,
            TMP_Dropdown backingDropdown,
            UiPaperKitCommon.PaperKitSprites kit,
            Sprite diamondSprite,
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont)
        {
            const float cardW = 244f;
            const float cardH = 54f;

            var btnGo = new GameObject(
                buttonName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button),
                typeof(UIFocusHighlight),
                typeof(PaperDifficultyAxisView));
            btnGo.transform.SetParent(parent, false);
            AssignUiLayer(btnGo);
            RectTransform btnRt = btnGo.GetComponent<RectTransform>();
            UiPaperKitCommon.CenterRect(btnRt, new Vector2(centerX, -28f), new Vector2(cardW, cardH));

            Image bgImg = btnGo.GetComponent<Image>();
            bgImg.sprite = kit.CardSmFill;
            bgImg.type = kit.CardSmFill != null ? Image.Type.Sliced : Image.Type.Simple;
            bgImg.color = UiPaperKitCommon.SurfacePaper;
            bgImg.raycastTarget = true;

            Button btn = btnGo.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = bgImg;
            UiPaperKitCommon.ApplyPaperFocusHighlight(btnGo.transform);

            Image outlineImg = BootSetupCommon.CreateImageChild(btnRt, "Outline", UiPaperKitCommon.InkLine, kit.CardSmOutline);
            AssignUiLayer(outlineImg.gameObject);
            outlineImg.type = kit.CardSmOutline != null ? Image.Type.Sliced : Image.Type.Simple;
            outlineImg.raycastTarget = false;
            BootSetupCommon.StretchFull(outlineImg.rectTransform);

            Image barImg = BootSetupCommon.CreateImageChild(btnRt, "AccentBar", UiPaperKitCommon.Amber, null);
            AssignUiLayer(barImg.gameObject);
            barImg.raycastTarget = false;
            barImg.rectTransform.anchorMin = new Vector2(0f, 0f);
            barImg.rectTransform.anchorMax = new Vector2(1f, 0f);
            barImg.rectTransform.pivot = new Vector2(0.5f, 0f);
            barImg.rectTransform.offsetMin = new Vector2(2f, 0f);
            barImg.rectTransform.offsetMax = new Vector2(-2f, 3f);

            TMP_Text titleTmp = BootSetupCommon.CreateTmpChild(
                btnRt,
                "TitleLabel",
                titleText,
                regularFont != null ? regularFont : boldFont,
                11f,
                UiPaperKitCommon.InkMuted,
                TextAlignmentOptions.MidlineLeft);
            AssignUiLayer(titleTmp.gameObject);
            titleTmp.characterSpacing = 5f;
            titleTmp.enableWordWrapping = false;
            titleTmp.rectTransform.anchorMin = Vector2.zero;
            titleTmp.rectTransform.anchorMax = Vector2.one;
            titleTmp.rectTransform.offsetMin = new Vector2(12f, 28f);
            titleTmp.rectTransform.offsetMax = new Vector2(-56f, -4f);

            TMP_Text valTmp = BootSetupCommon.CreateTmpChild(
                btnRt,
                "ValueLabel",
                string.Empty,
                boldFont,
                13.5f,
                UiPaperKitCommon.InkPrimary,
                TextAlignmentOptions.MidlineLeft);
            AssignUiLayer(valTmp.gameObject);
            valTmp.characterSpacing = 1.5f;
            valTmp.enableWordWrapping = false;
            valTmp.overflowMode = TextOverflowModes.Ellipsis;
            valTmp.enableAutoSizing = true;
            valTmp.fontSizeMin = 9.5f;
            valTmp.fontSizeMax = 13.5f;
            valTmp.rectTransform.anchorMin = Vector2.zero;
            valTmp.rectTransform.anchorMax = Vector2.one;
            valTmp.rectTransform.offsetMin = new Vector2(12f, 6f);
            valTmp.rectTransform.offsetMax = new Vector2(-56f, -22f);

            var clusterGo = new GameObject("DiamondCluster", typeof(RectTransform));
            clusterGo.transform.SetParent(btnRt, false);
            AssignUiLayer(clusterGo);
            RectTransform clusterRt = clusterGo.GetComponent<RectTransform>();
            UiPaperKitCommon.CenterRect(clusterRt, new Vector2(cardW * 0.5f - 28f, 1f), new Vector2(40f, 36f));

            int slots = Mathf.Clamp(maxDiamonds, 3, 4);
            var diamonds = new Image[slots];
            for (int i = 0; i < slots; i++)
            {
                Image dImg = BootSetupCommon.CreateImageChild(clusterRt, "Diamond_" + i, UiPaperKitCommon.Emerald, diamondSprite);
                AssignUiLayer(dImg.gameObject);
                dImg.preserveAspect = true;
                dImg.raycastTarget = false;
                UiPaperKitCommon.CenterRect(dImg.rectTransform, Vector2.zero, new Vector2(13f, 13f));
                diamonds[i] = dImg;
            }

            var axisView = btnGo.GetComponent<PaperDifficultyAxisView>();
            var so = new SerializedObject(axisView);
            so.FindProperty("mode").enumValueIndex = (int)PaperDifficultyAxisView.DisplayMode.CycleButton;
            BootSetupCommon.AssignObject(so, "backingDropdown", backingDropdown);
            so.FindProperty("compactLayout").boolValue = true;
            so.FindProperty("valuePrefix").stringValue = string.Empty;
            BootSetupCommon.AssignObject(so, "cycleButton", btn);
            BootSetupCommon.AssignObject(so, "cycleBackground", bgImg);
            BootSetupCommon.AssignObject(so, "cycleOutline", outlineImg);
            BootSetupCommon.AssignObject(so, "cycleAccentBar", barImg);
            BootSetupCommon.AssignObject(so, "cycleTitleLabel", titleTmp);
            BootSetupCommon.AssignObject(so, "cycleValueLabel", valTmp);
            BootSetupCommon.AssignArray(so, "diamondImages", diamonds);
            so.ApplyModifiedPropertiesWithoutUndo();
            axisView.SyncFromBacking(true);
            EditorUtility.SetDirty(axisView);
            return axisView;
        }

        private static void CreateQuadrantLabel(
            RectTransform seatMatRt,
            int index,
            Vector2 anchoredPos,
            string labelText,
            Color diamondColor,
            TMP_FontAsset boldFont)
        {
            var quadGo = new GameObject("QuadLabel_" + index, typeof(RectTransform));
            quadGo.transform.SetParent(seatMatRt, false);
            AssignUiLayer(quadGo);
            RectTransform quadRt = quadGo.GetComponent<RectTransform>();
            quadRt.anchorMin = new Vector2(0.5f, 0.5f);
            quadRt.anchorMax = new Vector2(0.5f, 0.5f);
            quadRt.pivot = new Vector2(0f, 0.5f);
            quadRt.anchoredPosition = anchoredPos;
            quadRt.sizeDelta = new Vector2(140f, 18f);

            Image diamond = BootSetupCommon.CreateImageChild(quadRt, "Diamond", diamondColor, null);
            AssignUiLayer(diamond.gameObject);
            diamond.raycastTarget = false;
            diamond.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            diamond.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            diamond.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            diamond.rectTransform.anchoredPosition = new Vector2(4f, 0f);
            diamond.rectTransform.sizeDelta = new Vector2(6f, 6f);
            diamond.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);

            TMP_Text txt = BootSetupCommon.CreateTmpChild(
                quadRt,
                "Label",
                labelText,
                boldFont,
                11f,
                UiPaperKitCommon.InkMuted,
                TextAlignmentOptions.MidlineLeft);
            AssignUiLayer(txt.gameObject);
            txt.characterSpacing = 8f;
            txt.enableWordWrapping = false;
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = new Vector2(14f, 0f);
            txt.rectTransform.offsetMax = Vector2.zero;
        }

        private static LanRoomSeatStickyView CreateSeatStickyCard(
            RectTransform seatMatRt,
            int index,
            Vector2 anchoredPos,
            float rotZ,
            float tapeRotZ,
            UiPaperKitCommon.PaperKitSprites kit,
            LanRoomSprites lanSprites,
            WardrobePortraitTemplate wardrobePortrait,
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont)
        {
            var seatGo = new GameObject(
                "Seat_" + index,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button),
                typeof(UIFocusHighlight),
                typeof(LanRoomSeatStickyView));
            seatGo.transform.SetParent(seatMatRt, false);
            AssignUiLayer(seatGo);

            // 根节点严格保持 0° 正立，保证空席虚线槽绝不歪斜；倾斜角仅施加在 OccupiedRoot 便利贴上
            RectTransform seatRt = seatGo.GetComponent<RectTransform>();
            UiPaperKitCommon.CenterRect(seatRt, anchoredPos, new Vector2(202f, 180f));
            seatRt.localEulerAngles = Vector3.zero;

            Image hitImg = seatGo.GetComponent<Image>();
            hitImg.sprite = null;
            hitImg.color = new Color(1f, 1f, 1f, 0f);
            hitImg.raycastTarget = true;

            Button seatBtn = seatGo.GetComponent<Button>();
            seatBtn.transition = Selectable.Transition.None;
            seatBtn.targetGraphic = hitImg;
            UiPaperKitCommon.ApplyPaperFocusHighlight(seatGo.transform);

            // --- OccupiedRoot (竖版近方形便利贴 202×180，倾斜 rotZ) ---
            var occupiedGo = new GameObject("OccupiedRoot", typeof(RectTransform), typeof(CanvasGroup));
            occupiedGo.transform.SetParent(seatRt, false);
            AssignUiLayer(occupiedGo);
            RectTransform occupiedRt = occupiedGo.GetComponent<RectTransform>();
            UiPaperKitCommon.CenterRect(occupiedRt, Vector2.zero, new Vector2(202f, 180f));
            occupiedRt.localEulerAngles = new Vector3(0f, 0f, rotZ);
            var occupiedCg = occupiedGo.GetComponent<CanvasGroup>();
            occupiedCg.alpha = 1f;

            Image shadowImg = BootSetupCommon.CreateImageChild(occupiedRt, "PaperShadow", Color.white, kit.CardShadow);
            AssignUiLayer(shadowImg.gameObject);
            shadowImg.type = kit.CardShadow != null ? Image.Type.Sliced : Image.Type.Simple;
            shadowImg.raycastTarget = false;
            shadowImg.rectTransform.anchorMin = Vector2.zero;
            shadowImg.rectTransform.anchorMax = Vector2.one;
            shadowImg.rectTransform.offsetMin = new Vector2(-14f, -18f);
            shadowImg.rectTransform.offsetMax = new Vector2(14f, 10f);

            Image stickyImg = BootSetupCommon.CreateImageChild(occupiedRt, "StickyPaper", SeatPaperColors[index], lanSprites.StickyNoteBg);
            AssignUiLayer(stickyImg.gameObject);
            stickyImg.type = lanSprites.StickyNoteBg != null ? Image.Type.Sliced : Image.Type.Simple;
            stickyImg.raycastTarget = false;
            BootSetupCommon.StretchFull(stickyImg.rectTransform);

            Image tapeImg = BootSetupCommon.CreateImageChild(occupiedRt, "WashiTape", SeatTapeColors[index], lanSprites.WashiTape);
            AssignUiLayer(tapeImg.gameObject);
            tapeImg.type = lanSprites.WashiTape != null ? Image.Type.Sliced : Image.Type.Simple;
            tapeImg.raycastTarget = false;
            UiPaperKitCommon.CenterRect(tapeImg.rectTransform, new Vector2(0f, 88f), new Vector2(56f, 15f));
            tapeImg.rectTransform.localEulerAngles = new Vector3(0f, 0f, tapeRotZ);

            // 装扮页同款圆形头像预览根 (80×80，置于 HostCrown / WardrobeBadgeMount 之前，确保换装角标展开时压在头像上方)
            var portraitRootGo = new GameObject("PortraitRoot", typeof(RectTransform));
            portraitRootGo.transform.SetParent(occupiedRt, false);
            AssignUiLayer(portraitRootGo);
            RectTransform portraitRootRt = portraitRootGo.GetComponent<RectTransform>();
            UiPaperKitCommon.CenterRect(portraitRootRt, new Vector2(0f, 25f), new Vector2(80f, 80f));

            if (lanSprites.PortraitSoftShadow != null)
            {
                Image portraitShadowImg = BootSetupCommon.CreateImageChild(
                    portraitRootRt,
                    "PortraitShadow",
                    PortraitShadowColor,
                    lanSprites.PortraitSoftShadow);
                AssignUiLayer(portraitShadowImg.gameObject);
                portraitShadowImg.preserveAspect = true;
                portraitShadowImg.raycastTarget = false;
                UiPaperKitCommon.CenterRect(portraitShadowImg.rectTransform, new Vector2(0f, -4.6f), new Vector2(97f, 97f));
            }

            var maskGo = new GameObject("PortraitMask", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
            maskGo.transform.SetParent(portraitRootRt, false);
            AssignUiLayer(maskGo);
            RectTransform maskRt = maskGo.GetComponent<RectTransform>();
            maskRt.anchorMin = Vector2.zero;
            maskRt.anchorMax = Vector2.one;
            maskRt.pivot = new Vector2(0.5f, 0.5f);
            maskRt.offsetMin = new Vector2(1f, 1f);
            maskRt.offsetMax = new Vector2(-1f, -1f);
            maskRt.localScale = Vector3.one;
            Image maskImg = maskGo.GetComponent<Image>();
            maskImg.sprite = lanSprites.PortraitMask;
            maskImg.preserveAspect = true;
            maskImg.color = Color.white;
            maskImg.raycastTarget = false;
            Mask maskComp = maskGo.GetComponent<Mask>();
            maskComp.showMaskGraphic = false;

            Image backdropImg = BootSetupCommon.CreateImageChild(maskRt, "PortraitBackdrop", UiPaperKitCommon.PaperMain, lanSprites.PortraitMask);
            AssignUiLayer(backdropImg.gameObject);
            backdropImg.preserveAspect = true;
            backdropImg.raycastTarget = false;
            BootSetupCommon.StretchFull(backdropImg.rectTransform);

            Image baseImg = BootSetupCommon.CreateImageChild(maskRt, "PortraitBase", SeatFactionColors[index], lanSprites.PortraitDefault);
            AssignUiLayer(baseImg.gameObject);
            baseImg.preserveAspect = true;
            baseImg.raycastTarget = false;
            RectTransform baseRt = baseImg.rectTransform;
            baseRt.anchorMin = new Vector2(0.04f, 0f);
            baseRt.anchorMax = new Vector2(0.96f, 0.96f);
            baseRt.pivot = new Vector2(0.5f, 0.5f);
            baseRt.offsetMin = Vector2.zero;
            baseRt.offsetMax = Vector2.zero;
            baseRt.localScale = Vector3.one;

            var overlayContainerGo = new GameObject("PortraitOverlayContainer", typeof(RectTransform));
            overlayContainerGo.transform.SetParent(maskRt, false);
            AssignUiLayer(overlayContainerGo);
            RectTransform overlayContainerRt = overlayContainerGo.GetComponent<RectTransform>();
            overlayContainerRt.anchorMin = new Vector2(0.04f, 0f);
            overlayContainerRt.anchorMax = new Vector2(0.96f, 0.96f);
            overlayContainerRt.pivot = new Vector2(0.5f, 0.5f);
            overlayContainerRt.offsetMin = Vector2.zero;
            overlayContainerRt.offsetMax = Vector2.zero;
            overlayContainerRt.localScale = Vector3.one;

            CloneWardrobeAccessoryLayers(
                overlayContainerRt,
                wardrobePortrait,
                out Image previewSportScarf,
                out Image previewSportCap,
                out Image previewSportVisor,
                out Image previewHeadset,
                out Image previewMedalSash,
                out Image extraAccessoryPreview,
                out List<WardrobeAccessoryPreview> mappedAccessoryPreviews);

            Image frameImg = BootSetupCommon.CreateImageChild(portraitRootRt, "PortraitFrame", PortraitFrameColor, lanSprites.PortraitFrame);
            AssignUiLayer(frameImg.gameObject);
            frameImg.preserveAspect = true;
            frameImg.raycastTarget = false;
            BootSetupCommon.StretchFull(frameImg.rectTransform);

            // 左上房主标识（小皇冠 + 房主文案）
            var hostCrownGo = new GameObject("HostCrown", typeof(RectTransform));
            hostCrownGo.transform.SetParent(occupiedRt, false);
            AssignUiLayer(hostCrownGo);
            RectTransform hostCrownRt = hostCrownGo.GetComponent<RectTransform>();
            UiPaperKitCommon.CenterRect(hostCrownRt, new Vector2(-60f, 72f), new Vector2(64f, 18f));

            Image crownIcon = BootSetupCommon.CreateImageChild(hostCrownRt, "CrownIcon", Color.white, lanSprites.IconHostCrown);
            AssignUiLayer(crownIcon.gameObject);
            crownIcon.preserveAspect = true;
            crownIcon.raycastTarget = false;
            crownIcon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            crownIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            crownIcon.rectTransform.pivot = new Vector2(0f, 0.5f);
            crownIcon.rectTransform.anchoredPosition = Vector2.zero;
            crownIcon.rectTransform.sizeDelta = new Vector2(14f, 12f);

            TMP_Text crownText = BootSetupCommon.CreateTmpChild(
                hostCrownRt,
                "CrownText",
                "房主",
                boldFont,
                10.5f,
                UiPaperKitCommon.AmberDeep,
                TextAlignmentOptions.MidlineLeft);
            AssignUiLayer(crownText.gameObject);
            crownText.enableWordWrapping = false;
            crownText.rectTransform.anchorMin = Vector2.zero;
            crownText.rectTransform.anchorMax = Vector2.one;
            crownText.rectTransform.offsetMin = new Vector2(17f, 0f);
            crownText.rectTransform.offsetMax = Vector2.zero;
            hostCrownGo.SetActive(false);

            // 右上衣架角标锚点（右顶对齐，悬停时向左展开为“更换装扮 ↗”）
            var mountGo = new GameObject("WardrobeBadgeMount", typeof(RectTransform));
            mountGo.transform.SetParent(occupiedRt, false);
            AssignUiLayer(mountGo);
            RectTransform mountRt = mountGo.GetComponent<RectTransform>();
            mountRt.anchorMin = new Vector2(1f, 1f);
            mountRt.anchorMax = new Vector2(1f, 1f);
            mountRt.pivot = new Vector2(1f, 1f);
            mountRt.anchoredPosition = new Vector2(-7f, -7f);
            mountRt.sizeDelta = new Vector2(28f, 24f);

            // 头像下方居中昵称与装扮名
            TMP_Text nameTmp = BootSetupCommon.CreateTmpChild(
                occupiedRt,
                "PlayerName",
                "玩家 " + (index + 1),
                boldFont,
                14.5f,
                UiPaperKitCommon.InkPrimary,
                TextAlignmentOptions.Center);
            AssignUiLayer(nameTmp.gameObject);
            nameTmp.characterSpacing = 3f;
            nameTmp.enableWordWrapping = false;
            nameTmp.overflowMode = TextOverflowModes.Ellipsis;
            UiPaperKitCommon.CenterRect(nameTmp.rectTransform, new Vector2(0f, -32f), new Vector2(178f, 22f));

            TMP_Text outfitTmp = BootSetupCommon.CreateTmpChild(
                occupiedRt,
                "OutfitName",
                "默认装扮",
                regularFont,
                11.5f,
                UiPaperKitCommon.InkMuted,
                TextAlignmentOptions.Center);
            AssignUiLayer(outfitTmp.gameObject);
            outfitTmp.enableWordWrapping = false;
            outfitTmp.overflowMode = TextOverflowModes.Ellipsis;
            UiPaperKitCommon.CenterRect(outfitTmp.rectTransform, new Vector2(0f, -52f), new Vector2(178f, 18f));

            // 左下纯钴蓝文字 “你”（彻底无黑盒底框，对齐 HTML .sticky-me-mark）
            TMP_Text selfTagTmp = BootSetupCommon.CreateTmpChild(
                occupiedRt,
                "SelfTag",
                "你",
                boldFont,
                10.5f,
                UiPaperKitCommon.Cobalt,
                TextAlignmentOptions.MidlineLeft);
            AssignUiLayer(selfTagTmp.gameObject);
            selfTagTmp.characterSpacing = 6f;
            selfTagTmp.enableWordWrapping = false;
            UiPaperKitCommon.CenterRect(selfTagTmp.rectTransform, new Vector2(-78f, -76f), new Vector2(28f, 16f));
            selfTagTmp.gameObject.SetActive(false);

            // 右下悬停显现的钴蓝“点击换位”
            var swapCueGo = new GameObject("SwapCue", typeof(RectTransform), typeof(CanvasGroup));
            swapCueGo.transform.SetParent(occupiedRt, false);
            AssignUiLayer(swapCueGo);
            RectTransform swapCueRt = swapCueGo.GetComponent<RectTransform>();
            UiPaperKitCommon.CenterRect(swapCueRt, new Vector2(56f, -76f), new Vector2(68f, 16f));
            var swapCueCg = swapCueGo.GetComponent<CanvasGroup>();
            swapCueCg.alpha = 0f;
            swapCueCg.interactable = false;
            swapCueCg.blocksRaycasts = false;

            TMP_Text swapCueTmp = BootSetupCommon.CreateTmpChild(
                swapCueRt,
                "Label",
                "点击换位",
                boldFont,
                10f,
                UiPaperKitCommon.Cobalt,
                TextAlignmentOptions.MidlineRight);
            AssignUiLayer(swapCueTmp.gameObject);
            swapCueTmp.enableWordWrapping = false;
            BootSetupCommon.StretchFull(swapCueTmp.rectTransform);

            // --- EmptyPadRoot (0° 正立空席虚线垫 194×172) ---
            var emptyGo = new GameObject("EmptyPadRoot", typeof(RectTransform));
            emptyGo.transform.SetParent(seatRt, false);
            AssignUiLayer(emptyGo);
            RectTransform emptyRt = emptyGo.GetComponent<RectTransform>();
            UiPaperKitCommon.CenterRect(emptyRt, Vector2.zero, new Vector2(194f, 172f));
            emptyRt.localEulerAngles = Vector3.zero;

            Image emptyFillImg = BootSetupCommon.CreateImageChild(
                emptyRt,
                "EmptyFill",
                new Color(0.980f, 0.973f, 0.949f, 0f),
                kit.CardSmFill);
            AssignUiLayer(emptyFillImg.gameObject);
            emptyFillImg.type = kit.CardSmFill != null ? Image.Type.Sliced : Image.Type.Simple;
            emptyFillImg.raycastTarget = false;
            BootSetupCommon.StretchFull(emptyFillImg.rectTransform);

            Image emptyDashedImg = BootSetupCommon.CreateImageChild(emptyRt, "EmptyDashedBg", EmptyBorderRest, lanSprites.EmptySeatDashed);
            AssignUiLayer(emptyDashedImg.gameObject);
            emptyDashedImg.type = lanSprites.EmptySeatDashed != null ? Image.Type.Sliced : Image.Type.Simple;
            emptyDashedImg.raycastTarget = false;
            BootSetupCommon.StretchFull(emptyDashedImg.rectTransform);

            TMP_Text emptyHintTmp = BootSetupCommon.CreateTmpChild(
                emptyRt,
                "EmptyHint",
                "空位",
                boldFont,
                13.5f,
                UiPaperKitCommon.InkMuted,
                TextAlignmentOptions.Center);
            AssignUiLayer(emptyHintTmp.gameObject);
            emptyHintTmp.characterSpacing = 4f;
            emptyHintTmp.enableWordWrapping = false;
            UiPaperKitCommon.CenterRect(emptyHintTmp.rectTransform, new Vector2(0f, 6f), new Vector2(174f, 24f));

            TMP_Text emptySubTmp = BootSetupCommon.CreateTmpChild(
                emptyRt,
                "EmptySubHint",
                string.Empty,
                regularFont,
                11.5f,
                new Color(UiPaperKitCommon.InkMuted.r, UiPaperKitCommon.InkMuted.g, UiPaperKitCommon.InkMuted.b, 0.78f),
                TextAlignmentOptions.Center);
            AssignUiLayer(emptySubTmp.gameObject);
            emptySubTmp.enableWordWrapping = false;
            UiPaperKitCommon.CenterRect(emptySubTmp.rectTransform, new Vector2(0f, -16f), new Vector2(174f, 20f));
            emptySubTmp.gameObject.SetActive(false);

            // 初始 Idle 态 4 席位均为空虚线槽（1:1 对齐 HTML）
            occupiedGo.SetActive(false);
            emptyGo.SetActive(true);

            // 绑定 LanRoomSeatStickyView 全部既有 18 字段 + 动效扩展字段
            var view = seatGo.GetComponent<LanRoomSeatStickyView>();
            var so = new SerializedObject(view);
            SerializedProperty idxProp = so.FindProperty("seatIndex");
            if (idxProp != null) idxProp.intValue = index;
            BootSetupCommon.AssignObject(so, "seatButton", seatBtn);
            BootSetupCommon.AssignObject(so, "occupiedRoot", occupiedGo);
            BootSetupCommon.AssignObject(so, "stickyPaperImage", stickyImg);
            BootSetupCommon.AssignObject(so, "washiTapeImage", tapeImg);
            BootSetupCommon.AssignObject(so, "portraitMaskImage", maskImg);
            BootSetupCommon.AssignObject(so, "portraitBackdropImage", backdropImg);
            BootSetupCommon.AssignObject(so, "portraitBaseImage", baseImg);
            BootSetupCommon.AssignObject(so, "portraitOverlayContainer", overlayContainerRt);
            BootSetupCommon.AssignObject(so, "portraitFrameImage", frameImg);
            BootSetupCommon.AssignObject(so, "defaultPortraitSprite", lanSprites.PortraitDefault);
            BootSetupCommon.AssignObject(so, "playerNameText", nameTmp);
            BootSetupCommon.AssignObject(so, "outfitNameText", outfitTmp);
            BootSetupCommon.AssignObject(so, "hostCrownObject", hostCrownGo);
            BootSetupCommon.AssignObject(so, "selfTagObject", selfTagTmp.gameObject);
            BootSetupCommon.AssignObject(so, "wardrobeBadgeMount", mountRt);
            BootSetupCommon.AssignObject(so, "emptyPadRoot", emptyGo);
            BootSetupCommon.AssignObject(so, "emptyHintText", emptyHintTmp);
            BootSetupCommon.AssignObject(so, "emptySubHintText", emptySubTmp);
            BootSetupCommon.AssignObject(so, "emptyDashedImage", emptyDashedImg);
            BootSetupCommon.AssignObject(so, "emptyFillImage", emptyFillImg);
            BootSetupCommon.AssignObject(so, "swapCueGroup", swapCueCg);
            BootSetupCommon.AssignObject(so, "occupiedCanvasGroup", occupiedCg);
            SerializedProperty tiltProp = so.FindProperty("baseTiltDeg");
            if (tiltProp != null) tiltProp.floatValue = rotZ;
            BootSetupCommon.AssignObject(so, "previewSportScarf", previewSportScarf);
            BootSetupCommon.AssignObject(so, "previewSportCap", previewSportCap);
            BootSetupCommon.AssignObject(so, "previewSportVisor", previewSportVisor);
            BootSetupCommon.AssignObject(so, "previewHeadset", previewHeadset);
            BootSetupCommon.AssignObject(so, "previewMedalSash", previewMedalSash);
            BootSetupCommon.AssignObject(so, "extraAccessoryPreview", extraAccessoryPreview);
            SerializedProperty accPreviewsProp = so.FindProperty("accessoryPreviews");
            if (accPreviewsProp != null)
            {
                accPreviewsProp.arraySize = mappedAccessoryPreviews.Count;
                for (int k = 0; k < mappedAccessoryPreviews.Count; k++)
                {
                    SerializedProperty elem = accPreviewsProp.GetArrayElementAtIndex(k);
                    elem.FindPropertyRelative("profile").objectReferenceValue = mappedAccessoryPreviews[k].profile;
                    elem.FindPropertyRelative("image").objectReferenceValue = mappedAccessoryPreviews[k].image;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(view);

            return view;
        }

        private static void CloneWardrobeAccessoryLayers(
            RectTransform overlayContainerRt,
            WardrobePortraitTemplate template,
            out Image previewSportScarf,
            out Image previewSportCap,
            out Image previewSportVisor,
            out Image previewHeadset,
            out Image previewMedalSash,
            out Image extraAccessoryPreview,
            out List<WardrobeAccessoryPreview> mappedAccessoryPreviews)
        {
            previewSportScarf = null;
            previewSportCap = null;
            previewSportVisor = null;
            previewHeadset = null;
            previewMedalSash = null;
            extraAccessoryPreview = null;
            mappedAccessoryPreviews = new List<WardrobeAccessoryPreview>();

            if (overlayContainerRt == null || template.AccessoryRoot == null) return;
            float refW = template.ReferenceAccessorySize.x;
            float refH = template.ReferenceAccessorySize.y;
            if (refW <= 1f || refH <= 1f) return;

            var srcToDst = new Dictionary<Image, Image>(template.AccessoryRoot.childCount);
            Image fallbackExtra = null;

            for (int i = 0; i < template.AccessoryRoot.childCount; i++)
            {
                Transform srcChild = template.AccessoryRoot.GetChild(i);
                var srcRt = srcChild as RectTransform;
                Image srcImg = srcChild.GetComponent<Image>();
                if (srcRt == null || srcImg == null) continue;

                var dstGo = new GameObject(srcChild.name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                dstGo.transform.SetParent(overlayContainerRt, false);
                AssignUiLayer(dstGo);

                Vector2 aMin = srcRt.anchorMin;
                Vector2 aMax = srcRt.anchorMax;
                Vector2 pivot = srcRt.pivot;
                Vector2 pos = srcRt.anchoredPosition;
                Vector2 sizeDelta = srcRt.sizeDelta;

                float anchorOriginX = Mathf.Lerp(aMin.x * refW, aMax.x * refW, pivot.x);
                float anchorOriginY = Mathf.Lerp(aMin.y * refH, aMax.y * refH, pivot.y);
                float width = (aMax.x - aMin.x) * refW + sizeDelta.x;
                float height = (aMax.y - aMin.y) * refH + sizeDelta.y;
                float left = anchorOriginX + pos.x - width * pivot.x;
                float bottom = anchorOriginY + pos.y - height * pivot.y;

                RectTransform dstRt = dstGo.GetComponent<RectTransform>();
                dstRt.anchorMin = new Vector2(left / refW, bottom / refH);
                dstRt.anchorMax = new Vector2((left + width) / refW, (bottom + height) / refH);
                dstRt.pivot = pivot;
                dstRt.anchoredPosition = Vector2.zero;
                dstRt.sizeDelta = Vector2.zero;
                dstRt.localRotation = srcRt.localRotation;
                dstRt.localScale = srcRt.localScale;

                Image dstImg = dstGo.GetComponent<Image>();
                dstImg.sprite = srcImg.sprite;
                dstImg.color = srcImg.color;
                dstImg.material = srcImg.material;
                dstImg.type = srcImg.type;
                dstImg.preserveAspect = srcImg.preserveAspect;
                dstImg.raycastTarget = false;

                dstGo.SetActive(false);
                srcToDst[srcImg] = dstImg;

                if (string.Equals(srcChild.name, "Preview_SportScarf", StringComparison.Ordinal)) previewSportScarf = dstImg;
                else if (string.Equals(srcChild.name, "Preview_SportCap", StringComparison.Ordinal)) previewSportCap = dstImg;
                else if (string.Equals(srcChild.name, "Preview_SportVisor", StringComparison.Ordinal)) previewSportVisor = dstImg;
                else if (string.Equals(srcChild.name, "Preview_Headset", StringComparison.Ordinal)) previewHeadset = dstImg;
                else if (string.Equals(srcChild.name, "Preview_MedalSash", StringComparison.Ordinal)) previewMedalSash = dstImg;
                else if (string.Equals(srcChild.name, "Preview_AdditionalOutfit", StringComparison.Ordinal)) fallbackExtra = dstImg;
            }

            if (template.ExtraAccessorySource != null && srcToDst.TryGetValue(template.ExtraAccessorySource, out Image mappedExtra))
            {
                extraAccessoryPreview = mappedExtra;
            }
            else
            {
                extraAccessoryPreview = fallbackExtra;
            }

            if (template.AccessoryPreviews != null)
            {
                for (int i = 0; i < template.AccessoryPreviews.Length; i++)
                {
                    WardrobeAccessoryPreview entry = template.AccessoryPreviews[i];
                    if (entry.profile == null || entry.image == null) continue;
                    if (!srcToDst.TryGetValue(entry.image, out Image mappedImg)) continue;
                    mappedAccessoryPreviews.Add(new WardrobeAccessoryPreview
                    {
                        profile = entry.profile,
                        image = mappedImg
                    });
                }
            }
        }

        private static LanWardrobeBadgeView StyleWardrobeBadgeButton(
            Transform wardrobeBtnTr,
            RectTransform mountRt,
            UiPaperKitCommon.PaperKitSprites kit,
            LanRoomSprites lanSprites,
            TMP_FontAsset boldFont)
        {
            wardrobeBtnTr.SetParent(mountRt, false);
            AssignUiLayer(wardrobeBtnTr.gameObject);

            var rt = wardrobeBtnTr as RectTransform;
            if (rt != null)
            {
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(28f, 24f);
                rt.localScale = Vector3.one;
                rt.localRotation = Quaternion.identity;
            }

            var mask = EnsureComponent<RectMask2D>(wardrobeBtnTr.gameObject);
            mask.padding = Vector4.zero;

            var img = wardrobeBtnTr.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = kit.CardSmFill;
                img.type = kit.CardSmFill != null ? Image.Type.Sliced : Image.Type.Simple;
                img.color = new Color(1f, 0.992f, 0.973f, 0.84f);
                img.raycastTarget = true;
            }

            var btn = wardrobeBtnTr.GetComponent<Button>();
            if (btn != null)
            {
                btn.transition = Selectable.Transition.None;
                btn.targetGraphic = img;
            }

            BootSetupCommon.DestroyChildIfFound(wardrobeBtnTr, "BadgeOutline");
            Image outline = BootSetupCommon.CreateImageChild(
                wardrobeBtnTr,
                "BadgeOutline",
                new Color(0.122f, 0.133f, 0.157f, 0.16f),
                kit.CardSmOutline);
            AssignUiLayer(outline.gameObject);
            outline.type = kit.CardSmOutline != null ? Image.Type.Sliced : Image.Type.Simple;
            outline.raycastTarget = false;
            BootSetupCommon.StretchFull(outline.rectTransform);
            outline.transform.SetAsFirstSibling();

            BootSetupCommon.DestroyChildIfFound(wardrobeBtnTr, "HangerIcon");
            Image hanger = BootSetupCommon.CreateImageChild(
                wardrobeBtnTr,
                "HangerIcon",
                UiPaperKitCommon.InkSecondary,
                lanSprites.IconWardrobeHanger);
            AssignUiLayer(hanger.gameObject);
            hanger.preserveAspect = true;
            hanger.raycastTarget = false;
            hanger.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            hanger.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            hanger.rectTransform.pivot = new Vector2(0f, 0.5f);
            hanger.rectTransform.anchoredPosition = new Vector2(7f, 0f);
            hanger.rectTransform.sizeDelta = new Vector2(14f, 14f);

            // 原地复用既有 Label 节点（保留 fileID），作为悬停展开的“更换装扮 ↗”文本
            Transform labelTr = wardrobeBtnTr.Find("Label");
            TMP_Text labelTmp = labelTr != null ? labelTr.GetComponent<TMP_Text>() : null;
            CanvasGroup labelCg = null;
            if (labelTr != null && labelTmp != null)
            {
                AssignUiLayer(labelTr.gameObject);
                labelTmp.text = "更换装扮 ↗";
                labelTmp.enableWordWrapping = false;
                labelTmp.overflowMode = TextOverflowModes.Overflow;
                UiPaperKitCommon.StyleTmpText(labelTmp, boldFont, 10.5f, UiPaperKitCommon.InkSecondary, TextAlignmentOptions.MidlineLeft, false);
                var lblRt = labelTmp.rectTransform;
                lblRt.anchorMin = new Vector2(0f, 0f);
                lblRt.anchorMax = new Vector2(0f, 1f);
                lblRt.pivot = new Vector2(0f, 0.5f);
                lblRt.anchoredPosition = new Vector2(25f, 0f);
                lblRt.sizeDelta = new Vector2(76f, 0f);

                labelCg = EnsureComponent<CanvasGroup>(labelTr.gameObject);
                labelCg.alpha = 0f;
                labelCg.interactable = false;
                labelCg.blocksRaycasts = false;
            }

            var badgeView = EnsureComponent<LanWardrobeBadgeView>(wardrobeBtnTr.gameObject);
            var so = new SerializedObject(badgeView);
            BootSetupCommon.AssignObject(so, "badgeRect", rt);
            BootSetupCommon.AssignObject(so, "backgroundImage", img);
            BootSetupCommon.AssignObject(so, "outlineImage", outline);
            BootSetupCommon.AssignObject(so, "hangerIconImage", hanger);
            BootSetupCommon.AssignObject(so, "expandLabel", labelTmp);
            BootSetupCommon.AssignObject(so, "expandLabelGroup", labelCg);
            so.FindProperty("collapsedWidth").floatValue = 28f;
            so.FindProperty("expandedWidth").floatValue = 104f;
            so.FindProperty("badgeHeight").floatValue = 24f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(badgeView);

            UiPaperKitCommon.ApplyPaperFocusHighlight(wardrobeBtnTr);
            return badgeView;
        }

        private static void BuildPartyTicket(
            RectTransform stageRt,
            UiPaperKitCommon.PaperKitSprites kit,
            LanRoomSprites lanSprites,
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            Transform hostBtnTr,
            Transform joinBtnTr,
            Transform reconnectBtnTr,
            Transform addressTr,
            Transform qrImageTr,
            Transform qrMessageTr,
            Transform scanQrBtnTr,
            Transform qrAddressBtnTr,
            Transform qrCameraBtnTr,
            Transform qrCancelBtnTr,
            out TMP_Text ticketBandTitle,
            out TMP_Text ticketBandCode,
            out GameObject idlePaneRoot,
            out GameObject hostPaneRoot,
            out GameObject scanPaneRoot,
            out GameObject guestPaneRoot,
            out GameObject qrStickerRoot,
            out RawImage scanCameraRawImage,
            out TMP_Text scanStatusText,
            out RectTransform scanBeamRect,
            out TMP_Text guestAddressText,
            out Button guestLeaveButton,
            out TMP_Text stampNoticeText,
            out CanvasGroup stampNoticeGroup)
        {
            var ticketGo = new GameObject("PartyTicket", typeof(RectTransform));
            ticketGo.transform.SetParent(stageRt, false);
            AssignUiLayer(ticketGo);
            RectTransform ticketRt = ticketGo.GetComponent<RectTransform>();
            // 横向拉宽 15% (378 -> 436)，保持高度 452（不再强锁下方纸艺背景为正方形）
            UiPaperKitCommon.CenterRect(ticketRt, new Vector2(444f, 68f), new Vector2(436f, 452f));
            // Unity Z -0.8° = CSS rotate(+0.8deg)
            ticketRt.localEulerAngles = new Vector3(0f, 0f, -0.8f);

            // 票根底纸与投影（专属 18px 大圆角 9-Slice 素材）
            Image shadowImg = BootSetupCommon.CreateImageChild(ticketRt, "CardShadow", Color.white, kit.CardShadow);
            AssignUiLayer(shadowImg.gameObject);
            shadowImg.type = kit.CardShadow != null ? Image.Type.Sliced : Image.Type.Simple;
            shadowImg.raycastTarget = false;
            shadowImg.rectTransform.anchorMin = Vector2.zero;
            shadowImg.rectTransform.anchorMax = Vector2.one;
            shadowImg.rectTransform.offsetMin = new Vector2(-24f, -30f);
            shadowImg.rectTransform.offsetMax = new Vector2(24f, 18f);

            Sprite ticketFillSprite = lanSprites.PartyTicketFill != null ? lanSprites.PartyTicketFill : kit.CardFill;
            Image fillImg = BootSetupCommon.CreateImageChild(ticketRt, "CardFill", TicketPaper, ticketFillSprite);
            AssignUiLayer(fillImg.gameObject);
            fillImg.type = ticketFillSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            fillImg.raycastTarget = false;
            BootSetupCommon.StretchFull(fillImg.rectTransform);

            Sprite ticketOutlineSprite = lanSprites.PartyTicketOutline != null ? lanSprites.PartyTicketOutline : kit.CardOutline;
            Image outlineImg = BootSetupCommon.CreateImageChild(ticketRt, "CardOutline", UiPaperKitCommon.InkLine, ticketOutlineSprite);
            AssignUiLayer(outlineImg.gameObject);
            outlineImg.type = ticketOutlineSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            outlineImg.raycastTarget = false;
            BootSetupCommon.StretchFull(outlineImg.rectTransform);

            // 顶带 PartyTicketBandDots：纵向拉高 20% (44 -> 53px)，顶角 18px 大圆角与票卡严丝合缝贴合
            Sprite ticketBandSprite = lanSprites.PartyTicketBandDots != null ? lanSprites.PartyTicketBandDots : lanSprites.TicketBandDots;
            Image bandImg = BootSetupCommon.CreateImageChild(ticketRt, "TicketBand", Color.white, ticketBandSprite);
            AssignUiLayer(bandImg.gameObject);
            bandImg.type = ticketBandSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            bandImg.raycastTarget = false;
            bandImg.rectTransform.anchorMin = new Vector2(0f, 1f);
            bandImg.rectTransform.anchorMax = new Vector2(1f, 1f);
            bandImg.rectTransform.pivot = new Vector2(0.5f, 1f);
            bandImg.rectTransform.anchoredPosition = Vector2.zero;
            bandImg.rectTransform.sizeDelta = new Vector2(0f, 53f);

            ticketBandTitle = BootSetupCommon.CreateTmpChild(
                bandImg.rectTransform,
                "TicketBandTitle",
                "派对入场券",
                boldFont,
                15f,
                UiPaperKitCommon.InkOnAccent,
                TextAlignmentOptions.MidlineLeft);
            AssignUiLayer(ticketBandTitle.gameObject);
            ticketBandTitle.characterSpacing = 12f;
            ticketBandTitle.rectTransform.anchorMin = Vector2.zero;
            ticketBandTitle.rectTransform.anchorMax = Vector2.one;
            ticketBandTitle.rectTransform.offsetMin = new Vector2(26f, 0f);
            ticketBandTitle.rectTransform.offsetMax = new Vector2(-140f, 0f);

            ticketBandCode = BootSetupCommon.CreateTmpChild(
                bandImg.rectTransform,
                "TicketBandCode",
                "LAN · 4P",
                regularFont,
                12f,
                new Color(1f, 0.992f, 0.973f, 0.82f),
                TextAlignmentOptions.MidlineRight);
            AssignUiLayer(ticketBandCode.gameObject);
            ticketBandCode.characterSpacing = 10f;
            ticketBandCode.rectTransform.anchorMin = Vector2.zero;
            ticketBandCode.rectTransform.anchorMax = Vector2.one;
            ticketBandCode.rectTransform.offsetMin = new Vector2(180f, 0f);
            ticketBandCode.rectTransform.offsetMax = new Vector2(-26f, 0f);

            // 4 个互斥状态容器（位于顶带下方 436×399 区域）
            idlePaneRoot = CreateTicketPane(ticketRt, "PaneIdle", true);
            hostPaneRoot = CreateTicketPane(ticketRt, "PaneHost", false);
            scanPaneRoot = CreateTicketPane(ticketRt, "PaneScan", false);
            guestPaneRoot = CreateTicketPane(ticketRt, "PaneGuest", false);

            // --- PaneIdle ---
            if (hostBtnTr != null)
            {
                hostBtnTr.SetParent(idlePaneRoot.transform, false);
                AssignUiLayer(hostBtnTr.gameObject);
                UiPaperKitCommon.CenterRect(hostBtnTr as RectTransform, new Vector2(0f, 92f), new Vector2(292f, 50f));
                UiPaperKitCommon.StyleHexButton(hostBtnTr, kit, boldFont, regularFont, "创建房间", "HOST", true, false);
            }

            CreateTicketTearDivider(idlePaneRoot.transform, lanSprites.TicketTearDivider, 12f);

            if (addressTr != null)
            {
                StyleAddressInputField(addressTr, idlePaneRoot.transform, regularFont);
            }

            if (joinBtnTr != null)
            {
                joinBtnTr.SetParent(idlePaneRoot.transform, false);
                AssignUiLayer(joinBtnTr.gameObject);
                UiPaperKitCommon.CenterRect(joinBtnTr as RectTransform, new Vector2(150f, -44f), new Vector2(84f, 36f));
                StyleJoinLightActionButton(joinBtnTr, kit, boldFont);
            }

            if (scanQrBtnTr != null)
            {
                StyleLightIconTextButton(
                    scanQrBtnTr,
                    idlePaneRoot.transform,
                    new Vector2(-116f, -104f),
                    new Vector2(148f, 32f),
                    lanSprites.IconQrScan,
                    UiPaperKitCommon.InkSecondary,
                    UiPaperKitCommon.Cobalt,
                    boldFont,
                    "扫码加入");
            }

            if (reconnectBtnTr != null)
            {
                StyleLightIconTextButton(
                    reconnectBtnTr,
                    idlePaneRoot.transform,
                    new Vector2(116f, -104f),
                    new Vector2(148f, 32f),
                    lanSprites.IconReconnect,
                    UiPaperKitCommon.InkSecondary,
                    UiPaperKitCommon.Cobalt,
                    boldFont,
                    "断线重连");
            }

            // --- PaneHost (二维码与下方正方形白色贴纸均增大 10%：230×230 / 258×258；下方纸艺背景不锁正方形) ---
            var stickerGo = new GameObject("QrStickerRoot", typeof(RectTransform));
            stickerGo.transform.SetParent(hostPaneRoot.transform, false);
            AssignUiLayer(stickerGo);
            RectTransform stickerRt = stickerGo.GetComponent<RectTransform>();
            UiPaperKitCommon.CenterRect(stickerRt, new Vector2(0f, 48f), new Vector2(258f, 258f));
            // Unity Z +1.5° = CSS rotate(-1.5deg)
            stickerRt.localEulerAngles = new Vector3(0f, 0f, 1.5f);

            Image stickerShadow = BootSetupCommon.CreateImageChild(stickerRt, "StickerShadow", Color.white, kit.CardShadow);
            AssignUiLayer(stickerShadow.gameObject);
            stickerShadow.type = kit.CardShadow != null ? Image.Type.Sliced : Image.Type.Simple;
            stickerShadow.raycastTarget = false;
            stickerShadow.rectTransform.anchorMin = Vector2.zero;
            stickerShadow.rectTransform.anchorMax = Vector2.one;
            stickerShadow.rectTransform.offsetMin = new Vector2(-12f, -16f);
            stickerShadow.rectTransform.offsetMax = new Vector2(12f, 10f);

            Image stickerBg = BootSetupCommon.CreateImageChild(stickerRt, "StickerBg", Color.white, lanSprites.StickyNoteBg);
            AssignUiLayer(stickerBg.gameObject);
            stickerBg.type = lanSprites.StickyNoteBg != null ? Image.Type.Sliced : Image.Type.Simple;
            stickerBg.raycastTarget = false;
            BootSetupCommon.StretchFull(stickerBg.rectTransform);
            qrStickerRoot = stickerGo;

            if (qrImageTr != null)
            {
                qrImageTr.SetParent(stickerRt, false);
                AssignUiLayer(qrImageTr.gameObject);
                UiPaperKitCommon.CenterRect(qrImageTr as RectTransform, Vector2.zero, new Vector2(230f, 230f));
                qrImageTr.localEulerAngles = Vector3.zero;
                var rawImg = qrImageTr.GetComponent<RawImage>();
                if (rawImg != null) rawImg.raycastTarget = false;
                qrImageTr.gameObject.SetActive(false);
            }

            CreateTicketTearDivider(hostPaneRoot.transform, lanSprites.TicketTearDivider, -126f);

            // QrMessage 收纳进 PaneHost 底行左侧，在 PaneIdle 态下彻底不可见，根治重叠遮挡
            if (qrMessageTr != null)
            {
                qrMessageTr.SetParent(hostPaneRoot.transform, false);
                AssignUiLayer(qrMessageTr.gameObject);
                UiPaperKitCommon.CenterRect(qrMessageTr as RectTransform, new Vector2(-56f, -166f), new Vector2(276f, 30f));
                var qrMsgTmp = qrMessageTr.GetComponent<TMP_Text>();
                if (qrMsgTmp != null)
                {
                    qrMsgTmp.text = string.Empty;
                    qrMsgTmp.overflowMode = TextOverflowModes.Ellipsis;
                    UiPaperKitCommon.StyleTmpText(qrMsgTmp, boldFont, 14f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft, false);
                }
            }

            if (qrAddressBtnTr != null)
            {
                StyleLightIconTextButton(
                    qrAddressBtnTr,
                    hostPaneRoot.transform,
                    new Vector2(142f, -166f),
                    new Vector2(108f, 32f),
                    lanSprites.IconReconnect,
                    UiPaperKitCommon.InkSecondary,
                    UiPaperKitCommon.Cobalt,
                    boldFont,
                    "切换网卡");
            }

            // --- PaneScan (220×220 #1D2026 暗色取景器 + 正立独立摄像头预览 + 126×126 琥珀虚线导框 + 2px 往复扫描线) ---
            var viewfinderGo = new GameObject("ScanViewfinder", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
            viewfinderGo.transform.SetParent(scanPaneRoot.transform, false);
            AssignUiLayer(viewfinderGo);
            RectTransform vfRt = viewfinderGo.GetComponent<RectTransform>();
            UiPaperKitCommon.CenterRect(vfRt, new Vector2(0f, 58f), new Vector2(220f, 220f));
            Image vfImg = viewfinderGo.GetComponent<Image>();
            vfImg.sprite = kit.CardSmFill;
            vfImg.type = kit.CardSmFill != null ? Image.Type.Sliced : Image.Type.Simple;
            vfImg.color = ViewfinderBg;
            vfImg.raycastTarget = false;

            var camRawGo = new GameObject("ScanCameraRawImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            camRawGo.transform.SetParent(vfRt, false);
            AssignUiLayer(camRawGo);
            scanCameraRawImage = camRawGo.GetComponent<RawImage>();
            scanCameraRawImage.color = Color.white;
            scanCameraRawImage.raycastTarget = false;
            BootSetupCommon.StretchFull(scanCameraRawImage.rectTransform);
            camRawGo.SetActive(false);

            Image scanGuide = BootSetupCommon.CreateImageChild(vfRt, "ScanGuide", ScanGuideAmber, lanSprites.EmptySeatDashed);
            AssignUiLayer(scanGuide.gameObject);
            scanGuide.type = lanSprites.EmptySeatDashed != null ? Image.Type.Sliced : Image.Type.Simple;
            scanGuide.raycastTarget = false;
            UiPaperKitCommon.CenterRect(scanGuide.rectTransform, Vector2.zero, new Vector2(126f, 126f));

            Image scanBeam = BootSetupCommon.CreateImageChild(scanGuide.rectTransform, "ScanBeam", UiPaperKitCommon.Amber, null);
            AssignUiLayer(scanBeam.gameObject);
            scanBeam.raycastTarget = false;
            UiPaperKitCommon.CenterRect(scanBeam.rectTransform, new Vector2(0f, 44f), new Vector2(114f, 2f));
            scanBeamRect = scanBeam.rectTransform;

            scanStatusText = BootSetupCommon.CreateTmpChild(
                scanPaneRoot.transform,
                "ScanStatusText",
                "请将房主二维码置于框内",
                regularFont,
                12f,
                UiPaperKitCommon.InkSecondary,
                TextAlignmentOptions.Center);
            AssignUiLayer(scanStatusText.gameObject);
            scanStatusText.overflowMode = TextOverflowModes.Ellipsis;
            UiPaperKitCommon.CenterRect(scanStatusText.rectTransform, new Vector2(0f, -76f), new Vector2(388f, 22f));

            CreateTicketTearDivider(scanPaneRoot.transform, lanSprites.TicketTearDivider, -126f);

            if (qrCameraBtnTr != null)
            {
                StyleLightIconTextButton(
                    qrCameraBtnTr,
                    scanPaneRoot.transform,
                    new Vector2(-116f, -166f),
                    new Vector2(148f, 32f),
                    lanSprites.IconReconnect,
                    UiPaperKitCommon.InkSecondary,
                    UiPaperKitCommon.Cobalt,
                    boldFont,
                    "切换镜头");
            }

            if (qrCancelBtnTr != null)
            {
                qrCancelBtnTr.SetParent(scanPaneRoot.transform, false);
                AssignUiLayer(qrCancelBtnTr.gameObject);
                UiPaperKitCommon.CenterRect(qrCancelBtnTr as RectTransform, new Vector2(116f, -166f), new Vector2(148f, 32f));
                UiPaperKitCommon.StyleGhostButton(qrCancelBtnTr, boldFont, UiPaperKitCommon.VermilionDeep, UiPaperKitCommon.Vermilion, 13.5f, TextAlignmentOptions.Center);
                var lbl = qrCancelBtnTr.GetComponentInChildren<TMP_Text>(true);
                if (lbl != null) lbl.text = "取消扫码";
            }

            // --- PaneGuest ---
            TMP_Text guestHeader = BootSetupCommon.CreateTmpChild(
                guestPaneRoot.transform,
                "GuestHeader",
                "已加入房间",
                boldFont,
                18f,
                UiPaperKitCommon.Cobalt,
                TextAlignmentOptions.Center);
            AssignUiLayer(guestHeader.gameObject);
            guestHeader.characterSpacing = 6f;
            UiPaperKitCommon.CenterRect(guestHeader.rectTransform, new Vector2(0f, 82f), new Vector2(380f, 30f));

            guestAddressText = BootSetupCommon.CreateTmpChild(
                guestPaneRoot.transform,
                "GuestAddressText",
                string.Empty,
                boldFont,
                14.5f,
                UiPaperKitCommon.InkPrimary,
                TextAlignmentOptions.Center);
            AssignUiLayer(guestAddressText.gameObject);
            UiPaperKitCommon.CenterRect(guestAddressText.rectTransform, new Vector2(0f, 46f), new Vector2(380f, 24f));

            TMP_Text guestSubHint = BootSetupCommon.CreateTmpChild(
                guestPaneRoot.transform,
                "GuestSubHint",
                "点击左侧空位或他人便利贴可自由换位",
                regularFont,
                12.5f,
                UiPaperKitCommon.InkSecondary,
                TextAlignmentOptions.Center);
            AssignUiLayer(guestSubHint.gameObject);
            UiPaperKitCommon.CenterRect(guestSubHint.rectTransform, new Vector2(0f, 12f), new Vector2(380f, 24f));

            CreateTicketTearDivider(guestPaneRoot.transform, lanSprites.TicketTearDivider, -126f);

            TMP_Text guestRuleHint = BootSetupCommon.CreateTmpChild(
                guestPaneRoot.transform,
                "GuestRuleHint",
                "房主控制地图与开局",
                boldFont,
                12.5f,
                UiPaperKitCommon.InkMuted,
                TextAlignmentOptions.MidlineLeft);
            AssignUiLayer(guestRuleHint.gameObject);
            UiPaperKitCommon.CenterRect(guestRuleHint.rectTransform, new Vector2(-58f, -166f), new Vector2(276f, 28f));

            guestLeaveButton = BootSetupCommon.CreateButtonChild(
                guestPaneRoot.transform,
                "GuestLeaveButton",
                "离开房间",
                boldFont,
                13.5f,
                new Color(1f, 1f, 1f, 0f),
                UiPaperKitCommon.VermilionDeep,
                out _,
                out _);
            AssignUiLayer(guestLeaveButton.gameObject);
            EnsureComponent<UIFocusHighlight>(guestLeaveButton.gameObject);
            UiPaperKitCommon.CenterRect(guestLeaveButton.GetComponent<RectTransform>(), new Vector2(144f, -166f), new Vector2(100f, 32f));
            UiPaperKitCommon.StyleGhostButton(guestLeaveButton.transform, boldFont, UiPaperKitCommon.VermilionDeep, UiPaperKitCommon.Vermilion, 13.5f, TextAlignmentOptions.MidlineRight);

            // --- 票根底部外侧 StampNotice（避让下移后的底栏，无外框纯 -1° 钴蓝轻印章）---
            var stampGo = new GameObject("StampNotice", typeof(RectTransform), typeof(CanvasGroup));
            stampGo.transform.SetParent(ticketRt, false);
            AssignUiLayer(stampGo);
            RectTransform stampRt = stampGo.GetComponent<RectTransform>();
            UiPaperKitCommon.CenterRect(stampRt, new Vector2(0f, -242f), new Vector2(396f, 24f));
            stampRt.localEulerAngles = new Vector3(0f, 0f, 1f);

            stampNoticeGroup = stampGo.GetComponent<CanvasGroup>();
            stampNoticeGroup.alpha = 0f;
            stampNoticeGroup.interactable = false;
            stampNoticeGroup.blocksRaycasts = false;

            stampNoticeText = BootSetupCommon.CreateTmpChild(
                stampRt,
                "StampNoticeText",
                string.Empty,
                boldFont,
                12.5f,
                UiPaperKitCommon.Cobalt,
                TextAlignmentOptions.Center);
            AssignUiLayer(stampNoticeText.gameObject);
            stampNoticeText.characterSpacing = 6f;
            stampNoticeText.enableWordWrapping = false;
            stampNoticeText.overflowMode = TextOverflowModes.Ellipsis;
            BootSetupCommon.StretchFull(stampNoticeText.rectTransform);
        }

        private static GameObject CreateTicketPane(RectTransform ticketRt, string name, bool initialActive)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(ticketRt, false);
            AssignUiLayer(go);
            RectTransform rt = go.GetComponent<RectTransform>();
            UiPaperKitCommon.CenterRect(rt, new Vector2(0f, -26.5f), new Vector2(436f, 399f));
            go.SetActive(initialActive);
            return go;
        }

        private static void CreateTicketTearDivider(Transform parent, Sprite tearSprite, float posY)
        {
            Image tear = BootSetupCommon.CreateImageChild(parent, "TicketTearDivider", Color.white, tearSprite);
            AssignUiLayer(tear.gameObject);
            tear.type = tearSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            tear.raycastTarget = false;
            UiPaperKitCommon.CenterRect(tear.rectTransform, new Vector2(0f, posY), new Vector2(436f, 24f));
        }

        private static void StyleJoinLightActionButton(Transform joinBtnTr, UiPaperKitCommon.PaperKitSprites kit, TMP_FontAsset boldFont)
        {
            UiPaperKitCommon.StylePaperRowButton(
                joinBtnTr,
                kit,
                boldFont,
                TicketPaper,
                UiPaperKitCommon.InkPrimary,
                13.5f,
                new Color(0.93f, 0.96f, 1f, 1f));
            var lbl = joinBtnTr.GetComponentInChildren<TMP_Text>(true);
            if (lbl != null)
            {
                lbl.text = "加入";
                lbl.characterSpacing = 6f;
            }
        }

        private static void StyleAddressInputField(Transform addressTr, Transform parent, TMP_FontAsset regularFont)
        {
            addressTr.SetParent(parent, false);
            AssignUiLayer(addressTr.gameObject);
            UiPaperKitCommon.CenterRect(addressTr as RectTransform, new Vector2(-46f, -44f), new Vector2(292f, 38f));

            var bg = addressTr.GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = null;
                bg.type = Image.Type.Simple;
                bg.color = new Color(1f, 1f, 1f, 0f);
                bg.raycastTarget = true;
            }

            BootSetupCommon.DestroyChildIfFound(addressTr, "Underline");
            Image underline = BootSetupCommon.CreateImageChild(addressTr, "Underline", new Color(0.122f, 0.133f, 0.157f, 0.26f), null);
            AssignUiLayer(underline.gameObject);
            underline.raycastTarget = false;
            underline.rectTransform.anchorMin = new Vector2(0f, 0f);
            underline.rectTransform.anchorMax = new Vector2(1f, 0f);
            underline.rectTransform.pivot = new Vector2(0.5f, 0f);
            underline.rectTransform.anchoredPosition = Vector2.zero;
            underline.rectTransform.sizeDelta = new Vector2(0f, 1.5f);

            var inputField = addressTr.GetComponent<TMP_InputField>();
            if (inputField != null)
            {
                inputField.caretColor = UiPaperKitCommon.Cobalt;
                inputField.customCaretColor = true;
                inputField.selectionColor = new Color(UiPaperKitCommon.Cobalt.r, UiPaperKitCommon.Cobalt.g, UiPaperKitCommon.Cobalt.b, 0.22f);

                if (inputField.textComponent != null)
                {
                    RectTransform txtRt = inputField.textComponent.rectTransform;
                    txtRt.anchorMin = Vector2.zero;
                    txtRt.anchorMax = Vector2.one;
                    txtRt.offsetMin = new Vector2(4f, 4f);
                    txtRt.offsetMax = new Vector2(-4f, -4f);
                    UiPaperKitCommon.StyleTmpText(inputField.textComponent, regularFont, 15f, UiPaperKitCommon.InkPrimary, TextAlignmentOptions.MidlineLeft, false);
                }

                BootSetupCommon.DestroyChildIfFound(addressTr, "Placeholder");
                TMP_Text placeholder = BootSetupCommon.CreateTmpChild(
                    addressTr,
                    "Placeholder",
                    "输入房主 IP",
                    regularFont,
                    14f,
                    UiPaperKitCommon.InkMuted,
                    TextAlignmentOptions.MidlineLeft);
                AssignUiLayer(placeholder.gameObject);
                placeholder.rectTransform.anchorMin = Vector2.zero;
                placeholder.rectTransform.anchorMax = Vector2.one;
                placeholder.rectTransform.offsetMin = new Vector2(4f, 4f);
                placeholder.rectTransform.offsetMax = new Vector2(-4f, -4f);
                inputField.placeholder = placeholder;
            }

            UiPaperKitCommon.ApplyPaperFocusHighlight(addressTr);
        }

        private static void StyleLightIconTextButton(
            Transform btnTr,
            Transform parent,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            Sprite iconSprite,
            Color normalTint,
            Color hoverTint,
            TMP_FontAsset font,
            string labelText)
        {
            btnTr.SetParent(parent, false);
            AssignUiLayer(btnTr.gameObject);
            UiPaperKitCommon.CenterRect(btnTr as RectTransform, anchoredPos, sizeDelta);
            UiPaperKitCommon.StyleGhostButton(btnTr, font, normalTint, hoverTint, 13f, TextAlignmentOptions.MidlineLeft);

            BootSetupCommon.DestroyChildIfFound(btnTr, "ButtonIcon");
            Image icon = BootSetupCommon.CreateImageChild(btnTr, "ButtonIcon", normalTint, iconSprite);
            AssignUiLayer(icon.gameObject);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            icon.rectTransform.pivot = new Vector2(0f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(10f, 0f);
            icon.rectTransform.sizeDelta = new Vector2(15f, 15f);

            var lbl = btnTr.GetComponentInChildren<TMP_Text>(true);
            if (lbl != null)
            {
                lbl.text = labelText;
                lbl.characterSpacing = 4f;
                lbl.rectTransform.anchorMin = Vector2.zero;
                lbl.rectTransform.anchorMax = Vector2.one;
                lbl.rectTransform.offsetMin = new Vector2(31f, 0f);
                lbl.rectTransform.offsetMax = new Vector2(-6f, 0f);
            }
        }

        private static void StyleFramelessParamButton(
            Transform btnTr,
            TMP_FontAsset font,
            float fontSize,
            bool showDropdownArrow,
            UiPaperKitCommon.PaperKitSprites kit)
        {
            if (btnTr == null) return;

            UiPaperKitCommon.StyleGhostButton(
                btnTr,
                font,
                UiPaperKitCommon.InkPrimary,
                UiPaperKitCommon.Cobalt,
                fontSize,
                TextAlignmentOptions.Center);

            var btn = btnTr.GetComponent<Button>();
            if (btn != null)
            {
                ColorBlock cb = btn.colors;
                cb.disabledColor = new Color(UiPaperKitCommon.InkPrimary.r, UiPaperKitCommon.InkPrimary.g, UiPaperKitCommon.InkPrimary.b, 0.42f);
                btn.colors = cb;
            }

            BootSetupCommon.DestroyChildIfFound(btnTr, "SelectArrowIcon");
            var lbl = btnTr.Find("Label")?.GetComponent<TMP_Text>() ?? btnTr.GetComponentInChildren<TMP_Text>(true);
            if (lbl != null)
            {
                lbl.characterSpacing = 3f;
                lbl.overflowMode = TextOverflowModes.Ellipsis;
                lbl.rectTransform.anchorMin = Vector2.zero;
                lbl.rectTransform.anchorMax = Vector2.one;
                lbl.rectTransform.offsetMin = new Vector2(6f, 0f);
                lbl.rectTransform.offsetMax = new Vector2(showDropdownArrow ? -22f : -6f, 0f);
            }

            if (showDropdownArrow && kit.SelectArrow != null)
            {
                Image arrow = BootSetupCommon.CreateImageChild(btnTr, "SelectArrowIcon", UiPaperKitCommon.InkMuted, kit.SelectArrow);
                AssignUiLayer(arrow.gameObject);
                arrow.preserveAspect = true;
                arrow.raycastTarget = false;
                arrow.rectTransform.anchorMin = new Vector2(1f, 0.5f);
                arrow.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                arrow.rectTransform.pivot = new Vector2(1f, 0.5f);
                arrow.rectTransform.anchoredPosition = new Vector2(-6f, 0f);
                arrow.rectTransform.sizeDelta = new Vector2(10f, 10f);
            }
        }

        private static void CreateVerticalDivider(Transform parent, string name, Vector2 anchoredPos, float height)
        {
            Image div = BootSetupCommon.CreateImageChild(parent, name, UiPaperKitCommon.InkLine, null);
            AssignUiLayer(div.gameObject);
            div.raycastTarget = false;
            UiPaperKitCommon.CenterRect(div.rectTransform, anchoredPos, new Vector2(1f, height));
        }

        private static BootCornerFoldView ReuseButtonAsCornerFold(
            Transform btnTr,
            Transform parentRoot,
            Color paperColor,
            Color inkColor,
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            out TMP_Text mainLabelOut,
            out TMP_Text subLabelOut)
        {
            mainLabelOut = null;
            subLabelOut = null;
            if (btnTr == null) return null;

            btnTr.SetParent(parentRoot, false);
            btnTr.SetAsLastSibling();
            AssignUiLayer(btnTr.gameObject);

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

            mainLabelOut = mainTmp;
            subLabelOut = subTmp;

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

        private static void ReplaceFontsRecursive(Transform rootTr, TMP_FontAsset replacementFont)
        {
            if (rootTr == null || replacementFont == null) return;
            TMP_Text[] texts = rootTr.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] == null) continue;
                texts[i].font = replacementFont;
                texts[i].fontStyle = FontStyles.Normal;
            }
        }

        private static Sprite LoadSprite(string assetPath, Vector4 border)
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
