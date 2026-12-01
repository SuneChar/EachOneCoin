using System.IO;
using EachOneCoin.Gameplay.Boot;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Editor
{
    /// <summary>
    /// 装扮工坊（WardrobePanel.prefab）HTML 纸艺重塑与强引用序列化工具。
    /// 仅修改源预制体内部布局与内置 ViewRefs，严禁销毁重建受 BootScene.unity 引用的既有节点，零改动 BootScene.unity。
    /// </summary>
    public static class BootWardrobeSetupUtility
    {
        public static void UpdateWardrobePanelPrefab(TMP_FontAsset boldFont, TMP_FontAsset regularFont, BootMenuThemeConfig theme)
        {
            if (!File.Exists(BootSetupCommon.WardrobePanelPath)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(BootSetupCommon.WardrobePanelPath);
            try
            {
                var rootImg = root.GetComponent<Image>();
                if (rootImg != null)
                {
                    rootImg.color = new Color(1f, 1f, 1f, 0f);
                    rootImg.raycastTarget = false;
                }

                // 加载并配置 5 张装扮工坊高清抗锯齿贴图（卡片 9-slice 边框 14px，安全适配 500x54 卡片与 38x30 翻页钮）
                var cardBorder = new Vector4(14f, 14f, 14f, 14f);
                Sprite cardFill = BootSetupCommon.LoadSlicedBootSprite("WardrobeCard_Fill.png", cardBorder);
                Sprite cardOutline = BootSetupCommon.LoadSlicedBootSprite("WardrobeCard_Outline.png", cardBorder);
                Sprite circleFill = BootSetupCommon.LoadSlicedBootSprite("WardrobeCircle_Fill.png", Vector4.zero);
                Sprite circleRing = BootSetupCommon.LoadSlicedBootSprite("WardrobeCircle_Ring.png", Vector4.zero);
                Sprite softShadow = BootSetupCommon.LoadSlicedBootSprite("WardrobeSoftShadow.png", Vector4.zero);

                // 先救出所有受 BootScene.unity 与 PlayerNameWardrobeTests 引用的既有节点（绝不销毁重建以保持 fileID 完整）
                Transform titleTr = BootSetupCommon.FindDeepChild(root.transform, "Title");
                Transform previewCardTr = BootSetupCommon.FindDeepChild(root.transform, "PreviewCard");
                Transform optionsColTr = BootSetupCommon.FindDeepChild(root.transform, "OptionsColumn");
                Transform playerNameRowTr = BootSetupCommon.FindDeepChild(root.transform, "PlayerNameRow");
                Transform playerNameStatusTr = BootSetupCommon.FindDeepChild(root.transform, "PlayerNameStatusText");
                Transform backBtnTr = BootSetupCommon.FindDeepChild(root.transform, "BackButton");

                if (titleTr != null) titleTr.SetParent(root.transform, false);
                if (previewCardTr != null) previewCardTr.SetParent(root.transform, false);
                if (optionsColTr != null) optionsColTr.SetParent(root.transform, false);
                if (playerNameRowTr != null) playerNameRowTr.SetParent(root.transform, false);
                if (playerNameStatusTr != null) playerNameStatusTr.SetParent(root.transform, false);
                if (backBtnTr != null) backBtnTr.SetParent(root.transform, false);

                BootSetupCommon.DestroyChildIfFound(root.transform, "WardrobeStageBox");
                BootSetupCommon.DestroyChildIfFound(root.transform, "HalftoneBackdrop");
                BootSetupCommon.DestroyChildIfFound(root.transform, "ReturnCornerFold");

                Color paper = theme.paperBackground;
                Color inkDark = theme.inkPrimary;
                Color inkLight = theme.inkOnDarkAccent;
                Color mutedLight = new Color(inkLight.r, inkLight.g, inkLight.b, 0.76f);
                Color darkCardBg = new Color(inkLight.r, inkLight.g, inkLight.b, 0.12f);
                Color darkCardBorder = new Color(inkLight.r, inkLight.g, inkLight.b, 0.30f);

                // 强引用收集变量（末尾一次性写入 WardrobePaperViewRefs）
                TMP_Text secHdrTmp = null;
                TMP_Text pageTxt = null;
                var presetBorders = new Image[5];
                var presetShadows = new Shadow[5];
                var presetTagLabels = new TMP_Text[5];
                var colorHoverViews = new BootWardrobeOptionHoverView[4];
                Image prevBtnBg = null, prevBtnBorder = null;
                TMP_Text prevBtnLabel = null;
                Image nextBtnBg = null, nextBtnBorder = null;
                TMP_Text nextBtnLabel = null;
                Image backBtnBg = null;
                TMP_Text backBtnLabel = null;

                // 0. 全屏阵营色动态半色调波点底纸
                var backdrop = BootSetupCommon.CreateImageChild(root.transform, "HalftoneBackdrop", theme.factionRed, null);
                backdrop.raycastTarget = false;
                if (theme.halftoneWardrobeMaterial != null) backdrop.material = theme.halftoneWardrobeMaterial;
                BootSetupCommon.StretchFull(backdrop.rectTransform);
                backdrop.transform.SetAsFirstSibling();

                // 1. 1280×720 等比缩放舞台容器（对齐 HTML 原型纸艺两栏排版）
                var stageGo = new GameObject("WardrobeStageBox", typeof(RectTransform), typeof(BootProportionalStageFitter));
                stageGo.transform.SetParent(root.transform, false);
                stageGo.transform.SetSiblingIndex(1);
                var stageRt = stageGo.GetComponent<RectTransform>();
                stageRt.anchorMin = new Vector2(0.5f, 0.5f);
                stageRt.anchorMax = new Vector2(0.5f, 0.5f);
                stageRt.pivot = new Vector2(0.5f, 0.5f);
                stageRt.anchoredPosition = Vector2.zero;
                stageRt.sizeDelta = new Vector2(1280f, 720f);
                stageRt.localScale = Vector3.one;
                stageGo.GetComponent<BootProportionalStageFitter>().Configure(
                    BootProportionalStageFitter.FitMode.StageBox,
                    new Vector2(1280f, 720f),
                    0.55f,
                    2.5f);

                // 2. 顶栏 HeaderRow（装扮工坊 + WARDROBE WORKSHOP + 右侧 Esc 提示）
                var headerRow = new GameObject("HeaderRow", typeof(RectTransform));
                headerRow.transform.SetParent(stageGo.transform, false);
                var headerRt = headerRow.GetComponent<RectTransform>();
                headerRt.anchorMin = new Vector2(0.5f, 0.5f);
                headerRt.anchorMax = new Vector2(0.5f, 0.5f);
                headerRt.pivot = new Vector2(0.5f, 0.5f);
                headerRt.anchoredPosition = new Vector2(0f, 286f);
                headerRt.sizeDelta = new Vector2(1100f, 58f);

                if (titleTr != null)
                {
                    titleTr.SetParent(headerRow.transform, false);
                    var trt = titleTr as RectTransform;
                    trt.anchorMin = new Vector2(0f, 0.5f);
                    trt.anchorMax = new Vector2(0f, 0.5f);
                    trt.pivot = new Vector2(0f, 0.5f);
                    trt.anchoredPosition = Vector2.zero;
                    trt.sizeDelta = new Vector2(230f, 56f);
                    var tmp = titleTr.GetComponent<TMP_Text>();
                    if (tmp != null)
                    {
                        tmp.text = "装扮工坊";
                        tmp.font = boldFont;
                        tmp.fontSize = 36f;
                        tmp.fontStyle = FontStyles.Normal;
                        tmp.characterSpacing = 12f;
                        tmp.alignment = TextAlignmentOptions.MidlineLeft;
                        tmp.color = inkLight;
                        tmp.enableWordWrapping = false;
                        tmp.raycastTarget = false;
                    }
                }

                var subHdr = BootSetupCommon.CreateTmpChild(headerRow.transform, "HeaderSubtitle", "WARDROBE WORKSHOP", regularFont, 12f, mutedLight, TextAlignmentOptions.MidlineLeft);
                subHdr.characterSpacing = 18f;
                subHdr.enableWordWrapping = false;
                subHdr.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                subHdr.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                subHdr.rectTransform.pivot = new Vector2(0f, 0.5f);
                subHdr.rectTransform.anchoredPosition = new Vector2(212f, -8f);
                subHdr.rectTransform.sizeDelta = new Vector2(360f, 24f);

                var escHint = BootSetupCommon.CreateTmpChild(headerRow.transform, "EscHintText", "点击右下折角或按 Esc 翻回主界面", regularFont, 12.5f, mutedLight, TextAlignmentOptions.MidlineRight);
                escHint.characterSpacing = 6f;
                escHint.enableWordWrapping = false;
                escHint.rectTransform.anchorMin = new Vector2(1f, 0.5f);
                escHint.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                escHint.rectTransform.pivot = new Vector2(1f, 0.5f);
                escHint.rectTransform.anchoredPosition = new Vector2(-18f, -6f);
                escHint.rectTransform.sizeDelta = new Vector2(440f, 24f);

                // 3. 左栏 PreviewCard（头像放大 25% 至 345×345 + 下沉文字与选色区）
                if (previewCardTr != null)
                {
                    previewCardTr.SetParent(stageGo.transform, false);
                    var pRt = previewCardTr as RectTransform;
                    pRt.anchorMin = new Vector2(0.5f, 0.5f);
                    pRt.anchorMax = new Vector2(0.5f, 0.5f);
                    pRt.pivot = new Vector2(0.5f, 0.5f);
                    pRt.anchoredPosition = new Vector2(-264f, -24f);
                    pRt.sizeDelta = new Vector2(480f, 580f);
                    var cardBg = previewCardTr.GetComponent<Image>();
                    if (cardBg != null)
                    {
                        cardBg.color = new Color(1f, 1f, 1f, 0f);
                        cardBg.raycastTarget = false;
                    }

                    Transform portraitRoot = previewCardTr.Find("PortraitRoot");
                    if (portraitRoot != null)
                    {
                        var prt = portraitRoot as RectTransform;
                        prt.anchorMin = new Vector2(0.5f, 0.5f);
                        prt.anchorMax = new Vector2(0.5f, 0.5f);
                        prt.pivot = new Vector2(0.5f, 0.5f);
                        prt.anchoredPosition = new Vector2(0f, 94f);
                        prt.sizeDelta = new Vector2(345f, 345f);

                        BootSetupCommon.DestroyChildIfFound(portraitRoot, "PortraitShadow");
                        if (softShadow != null)
                        {
                            var shadowImg = BootSetupCommon.CreateImageChild(portraitRoot, "PortraitShadow", new Color(1f, 1f, 1f, 0.90f), softShadow);
                            shadowImg.raycastTarget = false;
                            shadowImg.preserveAspect = true;
                            shadowImg.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                            shadowImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                            shadowImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                            shadowImg.rectTransform.anchoredPosition = new Vector2(0f, -20f);
                            shadowImg.rectTransform.sizeDelta = new Vector2(420f, 420f);
                            shadowImg.transform.SetAsFirstSibling();
                        }

                        Transform circleMaskTr = portraitRoot.Find("CircleMaskRoot");
                        if (circleMaskTr != null)
                        {
                            var cmRt = circleMaskTr as RectTransform;
                            cmRt.anchorMin = Vector2.zero;
                            cmRt.anchorMax = Vector2.one;
                            cmRt.offsetMin = new Vector2(4f, 4f);
                            cmRt.offsetMax = new Vector2(-4f, -4f);
                            var cmImg = circleMaskTr.GetComponent<Image>();
                            if (cmImg != null)
                            {
                                cmImg.color = paper;
                                cmImg.raycastTarget = false;
                            }
                            circleMaskTr.SetSiblingIndex(softShadow != null ? 1 : 0);
                        }

                        Transform frameTr = portraitRoot.Find("FrameImage");
                        if (frameTr != null)
                        {
                            BootSetupCommon.StretchFull(frameTr as RectTransform);
                            var fImg = frameTr.GetComponent<Image>();
                            if (fImg != null)
                            {
                                fImg.color = new Color(1f, 0.992f, 0.973f, 0.88f);
                                fImg.raycastTarget = false;
                            }
                            frameTr.SetAsLastSibling();
                        }
                    }

                    Transform outfitNameTr = previewCardTr.Find("OutfitNameText");
                    if (outfitNameTr != null)
                    {
                        var ort = outfitNameTr as RectTransform;
                        ort.anchorMin = new Vector2(0.5f, 0.5f);
                        ort.anchorMax = new Vector2(0.5f, 0.5f);
                        ort.pivot = new Vector2(0.5f, 0.5f);
                        ort.anchoredPosition = new Vector2(0f, -132f);
                        ort.sizeDelta = new Vector2(440f, 38f);
                        var tmp = outfitNameTr.GetComponent<TMP_Text>();
                        if (tmp != null)
                        {
                            tmp.text = "运动帽围巾";
                            tmp.font = boldFont;
                            tmp.fontSize = 24f;
                            tmp.fontStyle = FontStyles.Normal;
                            tmp.characterSpacing = 10f;
                            tmp.alignment = TextAlignmentOptions.Center;
                            tmp.color = inkLight;
                            tmp.raycastTarget = false;
                        }
                    }

                    Transform idxTr = previewCardTr.Find("IndexIndicatorText");
                    if (idxTr != null)
                    {
                        var irt = idxTr as RectTransform;
                        irt.anchorMin = new Vector2(0.5f, 0.5f);
                        irt.anchorMax = new Vector2(0.5f, 0.5f);
                        irt.pivot = new Vector2(0.5f, 0.5f);
                        irt.anchoredPosition = new Vector2(0f, -168f);
                        irt.sizeDelta = new Vector2(460f, 26f);
                        var tmp = idxTr.GetComponent<TMP_Text>();
                        if (tmp != null)
                        {
                            tmp.text = "预览阵营：朱砂红";
                            tmp.font = regularFont;
                            tmp.fontSize = 12.5f;
                            tmp.fontStyle = FontStyles.Normal;
                            tmp.characterSpacing = 5f;
                            tmp.alignment = TextAlignmentOptions.Center;
                            tmp.color = mutedLight;
                            tmp.raycastTarget = false;
                        }
                    }

                    BootSetupCommon.SetChildActiveIfFound(previewCardTr, "ColorHintLabel", false);

                    Transform colorRow = previewCardTr.Find("ColorRow");
                    if (colorRow != null)
                    {
                        var crRt = colorRow as RectTransform;
                        crRt.anchorMin = new Vector2(0.5f, 0.5f);
                        crRt.anchorMax = new Vector2(0.5f, 0.5f);
                        crRt.pivot = new Vector2(0.5f, 0.5f);
                        crRt.anchoredPosition = new Vector2(0f, -220f);
                        crRt.sizeDelta = new Vector2(240f, 56f);

                        for (int i = 0; i < 4; i++)
                        {
                            Transform cb = colorRow.Find("ColorButton_" + i);
                            if (cb == null) continue;
                            cb.SetSiblingIndex(i);
                            var cbrt = cb as RectTransform;
                            cbrt.anchorMin = new Vector2(0.5f, 0.5f);
                            cbrt.anchorMax = new Vector2(0.5f, 0.5f);
                            cbrt.pivot = new Vector2(0.5f, 0.5f);
                            cbrt.anchoredPosition = new Vector2(-78f + i * 52f, 0f);
                            cbrt.sizeDelta = new Vector2(36f, 36f);
                            cbrt.localScale = Vector3.one;

                            var cbImg = cb.GetComponent<Image>();
                            if (cbImg != null)
                            {
                                cbImg.sprite = circleFill;
                                cbImg.type = Image.Type.Simple;
                                cbImg.preserveAspect = true;
                                cbImg.color = theme.GetFactionColor(i);
                            }

                            var cbBtn = cb.GetComponent<Button>();
                            if (cbBtn != null) cbBtn.transition = Selectable.Transition.None;

                            var dotShadow = cb.GetComponent<Shadow>() ?? cb.gameObject.AddComponent<Shadow>();
                            dotShadow.effectColor = new Color(0.08f, 0.06f, 0.04f, 0.28f);
                            dotShadow.effectDistance = new Vector2(0f, -3f);
                            dotShadow.useGraphicAlpha = true;
                            dotShadow.enabled = true;

                            BootSetupCommon.DestroyChildIfFound(cb, "DotBorder");
                            if (circleRing != null)
                            {
                                var borderImg = BootSetupCommon.CreateImageChild(cb, "DotBorder", new Color(1f, 0.992f, 0.973f, 0.80f), circleRing);
                                borderImg.raycastTarget = false;
                                borderImg.preserveAspect = true;
                                borderImg.rectTransform.anchorMin = Vector2.zero;
                                borderImg.rectTransform.anchorMax = Vector2.one;
                                borderImg.rectTransform.offsetMin = new Vector2(-1.5f, -1.5f);
                                borderImg.rectTransform.offsetMax = new Vector2(1.5f, 1.5f);
                                borderImg.transform.SetAsFirstSibling();
                            }

                            Transform ringTr = cb.Find("SelectedRing");
                            if (ringTr != null)
                            {
                                var rrt = ringTr as RectTransform;
                                rrt.anchorMin = Vector2.zero;
                                rrt.anchorMax = Vector2.one;
                                rrt.offsetMin = new Vector2(-6f, -6f);
                                rrt.offsetMax = new Vector2(6f, 6f);
                                var rImg = ringTr.GetComponent<Image>();
                                if (rImg != null)
                                {
                                    rImg.sprite = circleRing;
                                    rImg.type = Image.Type.Simple;
                                    rImg.preserveAspect = true;
                                    rImg.color = paper;
                                    rImg.raycastTarget = false;
                                    rImg.enabled = i == 0;
                                }
                                ringTr.SetAsLastSibling();
                            }

                            colorHoverViews[i] = ConfigureWardrobeOptionHover(cb.gameObject, BootWardrobeOptionHoverView.HoverStyle.FactionDotScale, 5f, 1.14f, 1.22f);
                        }
                    }
                }

                // 4. 右栏 OptionsColumn（昵称锚点槽 + 选择装扮 + 翻页钮 + 装扮槽位 + 右下页码）
                RectTransform playerNameSlotRt = null;
                RectTransform playerNameStatusSlotRt = null;
                if (optionsColTr != null)
                {
                    optionsColTr.SetParent(stageGo.transform, false);
                    var oRt = optionsColTr as RectTransform;
                    oRt.anchorMin = new Vector2(0.5f, 0.5f);
                    oRt.anchorMax = new Vector2(0.5f, 0.5f);
                    oRt.pivot = new Vector2(0.5f, 0.5f);
                    oRt.anchoredPosition = new Vector2(248f, -22f);
                    oRt.sizeDelta = new Vector2(516f, 526f);
                    var colBg = optionsColTr.GetComponent<Image>();
                    if (colBg != null)
                    {
                        colBg.color = new Color(1f, 1f, 1f, 0f);
                        colBg.raycastTarget = false;
                    }

                    BootSetupCommon.DestroyChildIfFound(optionsColTr, "PlayerNameSlot");
                    BootSetupCommon.DestroyChildIfFound(optionsColTr, "PlayerNameStatusSlot");

                    var nameSlotGo = new GameObject("PlayerNameSlot", typeof(RectTransform));
                    nameSlotGo.transform.SetParent(optionsColTr, false);
                    playerNameSlotRt = nameSlotGo.GetComponent<RectTransform>();
                    playerNameSlotRt.anchorMin = new Vector2(0.5f, 0.5f);
                    playerNameSlotRt.anchorMax = new Vector2(0.5f, 0.5f);
                    playerNameSlotRt.pivot = new Vector2(0.5f, 0.5f);
                    playerNameSlotRt.anchoredPosition = new Vector2(0f, 224f);
                    playerNameSlotRt.sizeDelta = new Vector2(500f, 40f);

                    var statusSlotGo = new GameObject("PlayerNameStatusSlot", typeof(RectTransform));
                    statusSlotGo.transform.SetParent(optionsColTr, false);
                    playerNameStatusSlotRt = statusSlotGo.GetComponent<RectTransform>();
                    playerNameStatusSlotRt.anchorMin = new Vector2(0.5f, 0.5f);
                    playerNameStatusSlotRt.anchorMax = new Vector2(0.5f, 0.5f);
                    playerNameStatusSlotRt.pivot = new Vector2(0.5f, 0.5f);
                    playerNameStatusSlotRt.anchoredPosition = new Vector2(0f, 192f);
                    playerNameStatusSlotRt.sizeDelta = new Vector2(500f, 20f);

                    Transform secHdrTr = optionsColTr.Find("OptionsHeader");
                    if (secHdrTr != null)
                    {
                        var hrt = secHdrTr as RectTransform;
                        hrt.anchorMin = new Vector2(0.5f, 0.5f);
                        hrt.anchorMax = new Vector2(0.5f, 0.5f);
                        hrt.pivot = new Vector2(0.5f, 0.5f);
                        hrt.anchoredPosition = new Vector2(-62f, 152f);
                        hrt.sizeDelta = new Vector2(376f, 26f);
                        secHdrTmp = secHdrTr.GetComponent<TMP_Text>();
                        if (secHdrTmp != null)
                        {
                            secHdrTmp.text = "选择装扮";
                            secHdrTmp.font = boldFont;
                            secHdrTmp.fontSize = 13f;
                            secHdrTmp.fontStyle = FontStyles.Normal;
                            secHdrTmp.characterSpacing = 12f;
                            secHdrTmp.alignment = TextAlignmentOptions.MidlineLeft;
                            secHdrTmp.color = mutedLight;
                            secHdrTmp.enableWordWrapping = false;
                            secHdrTmp.raycastTarget = false;
                        }
                    }

                    StyleWardrobeSmallNavButton(optionsColTr.Find("PrevButton"), new Vector2(190f, 152f), "<", boldFont, cardFill, cardOutline, darkCardBg, darkCardBorder, inkLight, out prevBtnBg, out prevBtnBorder, out prevBtnLabel);
                    StyleWardrobeSmallNavButton(optionsColTr.Find("NextButton"), new Vector2(232f, 152f), ">", boldFont, cardFill, cardOutline, darkCardBg, darkCardBorder, inkLight, out nextBtnBg, out nextBtnBorder, out nextBtnLabel);

                    string[] defaultNames = { "运动帽围巾", "遮阳帽", "运动耳机", "荣誉绶带", "预留" };
                    string[] defaultTags = { "SPORT CAP & SCARF", "SUN VISOR", "HEADSET", "MEDAL SASH", "RESERVED" };
                    Color selectedTagColor = new Color(inkDark.r, inkDark.g, inkDark.b, 0.70f);

                    for (int i = 0; i < 5; i++)
                    {
                        Transform pb = optionsColTr.Find("PresetButton_" + i);
                        if (pb == null) continue;
                        pb.gameObject.SetActive(i < 4);
                        var pbrt = pb as RectTransform;
                        pbrt.anchorMin = new Vector2(0.5f, 0.5f);
                        pbrt.anchorMax = new Vector2(0.5f, 0.5f);
                        pbrt.pivot = new Vector2(0.5f, 0.5f);
                        pbrt.anchoredPosition = new Vector2(0f, 94f - i * 64f);
                        pbrt.sizeDelta = new Vector2(500f, 54f);
                        pbrt.localScale = Vector3.one;

                        bool isSel = i == 0;
                        var pbImg = pb.GetComponent<Image>();
                        if (pbImg != null)
                        {
                            pbImg.sprite = cardFill;
                            pbImg.type = cardFill != null ? Image.Type.Sliced : Image.Type.Simple;
                            pbImg.pixelsPerUnitMultiplier = 1f;
                            pbImg.color = isSel ? paper : darkCardBg;
                        }

                        var pbBtn = pb.GetComponent<Button>();
                        if (pbBtn != null) pbBtn.transition = Selectable.Transition.None;

                        var cardShadow = pb.GetComponent<Shadow>() ?? pb.gameObject.AddComponent<Shadow>();
                        cardShadow.effectColor = new Color(0.08f, 0.06f, 0.04f, 0.22f);
                        cardShadow.effectDistance = new Vector2(0f, -5f);
                        cardShadow.useGraphicAlpha = true;
                        cardShadow.enabled = isSel;
                        presetShadows[i] = cardShadow;

                        BootSetupCommon.DestroyChildIfFound(pb, "Shadow");
                        BootSetupCommon.DestroyChildIfFound(pb, "Border");
                        if (cardOutline != null)
                        {
                            var bImg = BootSetupCommon.CreateImageChild(pb, "Border", isSel ? paper : darkCardBorder, cardOutline);
                            bImg.type = Image.Type.Sliced;
                            bImg.pixelsPerUnitMultiplier = 1f;
                            bImg.raycastTarget = false;
                            BootSetupCommon.StretchFull(bImg.rectTransform);
                            presetBorders[i] = bImg;
                        }

                        Transform iconTr = pb.Find("Icon");
                        if (iconTr != null)
                        {
                            var irt = iconTr as RectTransform;
                            irt.anchorMin = new Vector2(0f, 0.5f);
                            irt.anchorMax = new Vector2(0f, 0.5f);
                            irt.pivot = new Vector2(0.5f, 0.5f);
                            irt.anchoredPosition = new Vector2(30f, 0f);
                            irt.sizeDelta = new Vector2(30f, 30f);
                            var iImg = iconTr.GetComponent<Image>();
                            if (iImg != null)
                            {
                                iImg.preserveAspect = true;
                                iImg.raycastTarget = false;
                                iImg.enabled = i < 4;
                            }
                        }

                        Transform lblTr = pb.Find("Label");
                        if (lblTr != null)
                        {
                            var lrt = lblTr as RectTransform;
                            lrt.anchorMin = new Vector2(0f, 0f);
                            lrt.anchorMax = new Vector2(0.58f, 1f);
                            lrt.pivot = new Vector2(0f, 0.5f);
                            lrt.offsetMin = new Vector2(56f, 0f);
                            lrt.offsetMax = Vector2.zero;
                            var tmp = lblTr.GetComponent<TMP_Text>();
                            if (tmp != null)
                            {
                                tmp.text = defaultNames[i];
                                tmp.font = boldFont;
                                tmp.fontSize = 16.5f;
                                tmp.fontStyle = FontStyles.Normal;
                                tmp.characterSpacing = 6f;
                                tmp.alignment = TextAlignmentOptions.MidlineLeft;
                                tmp.enableWordWrapping = false;
                                tmp.color = isSel ? inkDark : inkLight;
                                tmp.raycastTarget = false;
                            }
                        }

                        BootSetupCommon.DestroyChildIfFound(pb, "TagLabel");
                        string tagText = isSel ? "已穿戴 · " + defaultTags[i] : defaultTags[i];
                        var tagTmp = BootSetupCommon.CreateTmpChild(pb, "TagLabel", tagText, regularFont, 11f, isSel ? selectedTagColor : mutedLight, TextAlignmentOptions.MidlineRight);
                        tagTmp.characterSpacing = 10f;
                        tagTmp.enableWordWrapping = false;
                        tagTmp.rectTransform.anchorMin = new Vector2(0.54f, 0f);
                        tagTmp.rectTransform.anchorMax = new Vector2(1f, 1f);
                        tagTmp.rectTransform.pivot = new Vector2(1f, 0.5f);
                        tagTmp.rectTransform.offsetMin = Vector2.zero;
                        tagTmp.rectTransform.offsetMax = new Vector2(-18f, 0f);
                        presetTagLabels[i] = tagTmp;

                        ConfigureWardrobeOptionHover(pb.gameObject, BootWardrobeOptionHoverView.HoverStyle.CardSlideRight, 5f, 1.14f, 1.22f);
                        pb.SetAsLastSibling();
                    }

                    BootSetupCommon.DestroyChildIfFound(optionsColTr, "PageIndicatorText");
                    pageTxt = BootSetupCommon.CreateTmpChild(optionsColTr, "PageIndicatorText", "1 / 1", regularFont, 12f, mutedLight, TextAlignmentOptions.MidlineRight);
                    pageTxt.characterSpacing = 6f;
                    pageTxt.enableWordWrapping = false;
                    pageTxt.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                    pageTxt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    pageTxt.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    pageTxt.rectTransform.anchoredPosition = new Vector2(180f, -206f);
                    pageTxt.rectTransform.sizeDelta = new Vector2(140f, 22f);
                }

                // 5. 严格保持 PlayerNameRow 与 PlayerNameStatusText 为 WardrobePanel 直接子节点（满足 PlayerNameWardrobeTests 契约）
                if (playerNameRowTr != null)
                {
                    playerNameRowTr.SetParent(root.transform, false);
                    playerNameRowTr.SetAsLastSibling();
                    var rowRt = playerNameRowTr as RectTransform;
                    rowRt.anchorMin = new Vector2(0.5f, 0.5f);
                    rowRt.anchorMax = new Vector2(0.5f, 0.5f);
                    rowRt.pivot = new Vector2(0.5f, 0.5f);
                    rowRt.anchoredPosition = new Vector2(248f, 202f);
                    rowRt.sizeDelta = new Vector2(500f, 40f);
                    rowRt.localScale = Vector3.one;

                    if (playerNameSlotRt != null)
                    {
                        var rowFollower = playerNameRowTr.GetComponent<BootAnchorFollower>() ?? playerNameRowTr.gameObject.AddComponent<BootAnchorFollower>();
                        var fso = new SerializedObject(rowFollower);
                        BootSetupCommon.AssignObject(fso, "targetSlot", playerNameSlotRt);
                        fso.ApplyModifiedPropertiesWithoutUndo();
                    }

                    TMP_Text nameLblTmp = null;
                    Image inputBgImg = null;
                    Image inputBorderImg = null;
                    Image saveBtnBgImg = null;
                    TMP_Text saveBtnLblTmp = null;

                    Transform nameLblTr = playerNameRowTr.Find("NameLabel");
                    if (nameLblTr != null)
                    {
                        var nlrt = nameLblTr as RectTransform;
                        nlrt.anchorMin = new Vector2(0f, 0.5f);
                        nlrt.anchorMax = new Vector2(0f, 0.5f);
                        nlrt.pivot = new Vector2(0f, 0.5f);
                        nlrt.anchoredPosition = Vector2.zero;
                        nlrt.sizeDelta = new Vector2(80f, 38f);
                        nameLblTmp = nameLblTr.GetComponent<TMP_Text>();
                        if (nameLblTmp != null)
                        {
                            nameLblTmp.text = "玩家昵称";
                            nameLblTmp.font = boldFont;
                            nameLblTmp.fontSize = 13f;
                            nameLblTmp.fontStyle = FontStyles.Normal;
                            nameLblTmp.characterSpacing = 8f;
                            nameLblTmp.alignment = TextAlignmentOptions.MidlineLeft;
                            nameLblTmp.enableWordWrapping = false;
                            nameLblTmp.color = mutedLight;
                            nameLblTmp.raycastTarget = false;
                        }
                    }

                    Transform inputTr = playerNameRowTr.Find("PlayerNameInput");
                    if (inputTr != null)
                    {
                        var irt = inputTr as RectTransform;
                        irt.anchorMin = new Vector2(0f, 0.5f);
                        irt.anchorMax = new Vector2(1f, 0.5f);
                        irt.pivot = new Vector2(0.5f, 0.5f);
                        irt.offsetMin = new Vector2(86f, -19f);
                        irt.offsetMax = new Vector2(-104f, 19f);

                        inputBgImg = inputTr.GetComponent<Image>();
                        if (inputBgImg != null)
                        {
                            inputBgImg.sprite = cardFill;
                            inputBgImg.type = cardFill != null ? Image.Type.Sliced : Image.Type.Simple;
                            inputBgImg.pixelsPerUnitMultiplier = 1f;
                            inputBgImg.color = darkCardBg;
                        }

                        BootSetupCommon.DestroyChildIfFound(inputTr, "Border");
                        if (cardOutline != null)
                        {
                            inputBorderImg = BootSetupCommon.CreateImageChild(inputTr, "Border", darkCardBorder, cardOutline);
                            inputBorderImg.type = Image.Type.Sliced;
                            inputBorderImg.pixelsPerUnitMultiplier = 1f;
                            inputBorderImg.raycastTarget = false;
                            BootSetupCommon.StretchFull(inputBorderImg.rectTransform);
                        }

                        var inputField = inputTr.GetComponent<TMP_InputField>();
                        if (inputField != null)
                        {
                            inputField.characterLimit = 0; // 禁止截断输入法拼音预输入
                            inputField.transition = Selectable.Transition.None;
                            inputField.caretColor = inkLight;
                            inputField.selectionColor = new Color(paper.r, paper.g, paper.b, 0.30f);
                        }

                        Transform textAreaTr = inputTr.Find("Text Area");
                        if (textAreaTr != null)
                        {
                            var tart = textAreaTr as RectTransform;
                            tart.anchorMin = Vector2.zero;
                            tart.anchorMax = Vector2.one;
                            tart.offsetMin = new Vector2(12f, 4f);
                            tart.offsetMax = new Vector2(-12f, -4f);

                            Transform inputTextTr = textAreaTr.Find("Text");
                            if (inputTextTr != null)
                            {
                                var tmp = inputTextTr.GetComponent<TMP_Text>();
                                if (tmp != null)
                                {
                                    tmp.font = regularFont;
                                    tmp.fontSize = 15f;
                                    tmp.fontStyle = FontStyles.Normal;
                                    tmp.alignment = TextAlignmentOptions.MidlineLeft;
                                    tmp.color = inkLight;
                                }
                            }

                            Transform phTr = textAreaTr.Find("Placeholder");
                            if (phTr != null)
                            {
                                var tmp = phTr.GetComponent<TMP_Text>();
                                if (tmp != null)
                                {
                                    tmp.font = regularFont;
                                    tmp.fontSize = 14f;
                                    tmp.fontStyle = FontStyles.Normal;
                                    tmp.alignment = TextAlignmentOptions.MidlineLeft;
                                    tmp.color = new Color(inkLight.r, inkLight.g, inkLight.b, 0.65f);
                                }
                            }
                        }
                    }

                    Transform saveBtnTr = playerNameRowTr.Find("SaveNameButton");
                    if (saveBtnTr != null)
                    {
                        var srt = saveBtnTr as RectTransform;
                        srt.anchorMin = new Vector2(1f, 0.5f);
                        srt.anchorMax = new Vector2(1f, 0.5f);
                        srt.pivot = new Vector2(1f, 0.5f);
                        srt.anchoredPosition = Vector2.zero;
                        srt.sizeDelta = new Vector2(94f, 38f);

                        saveBtnBgImg = saveBtnTr.GetComponent<Image>();
                        if (saveBtnBgImg != null)
                        {
                            saveBtnBgImg.sprite = cardFill;
                            saveBtnBgImg.type = cardFill != null ? Image.Type.Sliced : Image.Type.Simple;
                            saveBtnBgImg.pixelsPerUnitMultiplier = 1f;
                            saveBtnBgImg.color = paper;
                        }

                        var sBtn = saveBtnTr.GetComponent<Button>();
                        if (sBtn != null) sBtn.transition = Selectable.Transition.None;

                        var sShadow = saveBtnTr.GetComponent<Shadow>() ?? saveBtnTr.gameObject.AddComponent<Shadow>();
                        sShadow.effectColor = new Color(0.08f, 0.06f, 0.04f, 0.18f);
                        sShadow.effectDistance = new Vector2(0f, -3f);
                        sShadow.useGraphicAlpha = true;

                        saveBtnLblTmp = saveBtnTr.GetComponentInChildren<TMP_Text>(true);
                        if (saveBtnLblTmp != null)
                        {
                            BootSetupCommon.StretchFull(saveBtnLblTmp.rectTransform);
                            saveBtnLblTmp.text = "保存";
                            saveBtnLblTmp.font = boldFont;
                            saveBtnLblTmp.fontSize = 14f;
                            saveBtnLblTmp.fontStyle = FontStyles.Normal;
                            saveBtnLblTmp.characterSpacing = 8f;
                            saveBtnLblTmp.alignment = TextAlignmentOptions.Center;
                            saveBtnLblTmp.color = inkDark;
                            saveBtnLblTmp.raycastTarget = false;
                        }
                    }

                    // 序列化绑定 WardrobePlayerNameView 主题强引用（消除运行时 Find）
                    var nameView = playerNameRowTr.GetComponent<WardrobePlayerNameView>();
                    if (nameView != null)
                    {
                        var nvSo = new SerializedObject(nameView);
                        BootSetupCommon.AssignObject(nvSo, "nameLabelText", nameLblTmp);
                        BootSetupCommon.AssignObject(nvSo, "inputBgImage", inputBgImg);
                        BootSetupCommon.AssignObject(nvSo, "inputBorderImage", inputBorderImg);
                        BootSetupCommon.AssignObject(nvSo, "saveButtonBgImage", saveBtnBgImg);
                        BootSetupCommon.AssignObject(nvSo, "saveButtonLabelText", saveBtnLblTmp);
                        nvSo.ApplyModifiedPropertiesWithoutUndo();
                    }
                }

                if (playerNameStatusTr != null)
                {
                    playerNameStatusTr.SetParent(root.transform, false);
                    playerNameStatusTr.SetAsLastSibling();
                    var stRt = playerNameStatusTr as RectTransform;
                    stRt.anchorMin = new Vector2(0.5f, 0.5f);
                    stRt.anchorMax = new Vector2(0.5f, 0.5f);
                    stRt.pivot = new Vector2(0.5f, 0.5f);
                    stRt.anchoredPosition = new Vector2(248f, 170f);
                    stRt.sizeDelta = new Vector2(500f, 20f);
                    stRt.localScale = Vector3.one;

                    if (playerNameStatusSlotRt != null)
                    {
                        var stFollower = playerNameStatusTr.GetComponent<BootAnchorFollower>() ?? playerNameStatusTr.gameObject.AddComponent<BootAnchorFollower>();
                        var fso = new SerializedObject(stFollower);
                        BootSetupCommon.AssignObject(fso, "targetSlot", playerNameStatusSlotRt);
                        fso.ApplyModifiedPropertiesWithoutUndo();
                    }

                    var stTmp = playerNameStatusTr.GetComponent<TMP_Text>();
                    if (stTmp != null)
                    {
                        stTmp.text = string.Empty;
                        stTmp.font = regularFont;
                        stTmp.fontSize = 12.5f;
                        stTmp.fontStyle = FontStyles.Normal;
                        stTmp.characterSpacing = 3f;
                        stTmp.alignment = TextAlignmentOptions.MidlineLeft;
                        stTmp.margin = new Vector4(86f, 0f, 0f, 0f);
                        stTmp.raycastTarget = false;
                    }
                }

                // 6. 兜底 BackButton（主菜单进入时由 WardrobeUI 自动隐藏，仅联机房间进入或无折角时在左下角呈现）
                if (backBtnTr != null)
                {
                    backBtnTr.SetParent(root.transform, false);
                    backBtnTr.SetAsLastSibling();
                    var brt = backBtnTr as RectTransform;
                    brt.anchorMin = Vector2.zero;
                    brt.anchorMax = Vector2.zero;
                    brt.pivot = Vector2.zero;
                    brt.anchoredPosition = new Vector2(36f, 28f);
                    brt.sizeDelta = new Vector2(132f, 40f);
                    brt.localScale = Vector3.one;

                    backBtnBg = backBtnTr.GetComponent<Image>();
                    if (backBtnBg != null)
                    {
                        backBtnBg.sprite = cardFill;
                        backBtnBg.type = cardFill != null ? Image.Type.Sliced : Image.Type.Simple;
                        backBtnBg.pixelsPerUnitMultiplier = 1f;
                        backBtnBg.color = paper;
                    }

                    var bBtn = backBtnTr.GetComponent<Button>();
                    if (bBtn != null) bBtn.transition = Selectable.Transition.None;

                    var bShadow = backBtnTr.GetComponent<Shadow>() ?? backBtnTr.gameObject.AddComponent<Shadow>();
                    bShadow.effectColor = new Color(0.08f, 0.06f, 0.04f, 0.20f);
                    bShadow.effectDistance = new Vector2(0f, -4f);
                    bShadow.useGraphicAlpha = true;

                    backBtnLabel = backBtnTr.GetComponentInChildren<TMP_Text>(true);
                    if (backBtnLabel != null)
                    {
                        BootSetupCommon.StretchFull(backBtnLabel.rectTransform);
                        backBtnLabel.text = "返回房间";
                        backBtnLabel.font = boldFont;
                        backBtnLabel.fontSize = 15f;
                        backBtnLabel.fontStyle = FontStyles.Normal;
                        backBtnLabel.characterSpacing = 8f;
                        backBtnLabel.alignment = TextAlignmentOptions.Center;
                        backBtnLabel.color = inkDark;
                        backBtnLabel.raycastTarget = false;
                    }

                    backBtnTr.gameObject.SetActive(false);
                }

                // 7. 右下暖纸返回折角（双行 返回 + MAIN，悬停微放 1.12x）
                var returnFoldView = BootSetupCommon.CreateInlineReturnDogEar(
                    root.transform,
                    BootDogEarGraphic.CornerPlacement.BottomRight,
                    paper,
                    inkDark,
                    boldFont,
                    regularFont,
                    "返回",
                    "MAIN",
                    out TMP_Text returnFoldSubTxt);

                // 8. 根节点写入 WardrobePaperViewRefs 强引用绑定（消除 WardrobeUI 运行时 FindDeepChild）
                var viewRefs = root.GetComponent<WardrobePaperViewRefs>() ?? root.AddComponent<WardrobePaperViewRefs>();
                var refSo = new SerializedObject(viewRefs);
                BootSetupCommon.AssignObject(refSo, "halftoneBackground", backdrop);
                BootSetupCommon.AssignObject(refSo, "returnCornerFold", returnFoldView);
                BootSetupCommon.AssignObject(refSo, "returnFoldSubText", returnFoldSubTxt);
                BootSetupCommon.AssignObject(refSo, "headerSubtitleText", subHdr);
                BootSetupCommon.AssignObject(refSo, "escHintText", escHint);
                BootSetupCommon.AssignObject(refSo, "sectionHeaderText", secHdrTmp);
                BootSetupCommon.AssignObject(refSo, "pageIndicatorText", pageTxt);
                BootSetupCommon.AssignArray(refSo, "presetBorders", presetBorders);
                BootSetupCommon.AssignArray(refSo, "presetShadows", presetShadows);
                BootSetupCommon.AssignArray(refSo, "presetTagLabels", presetTagLabels);
                BootSetupCommon.AssignArray(refSo, "colorHoverViews", colorHoverViews);
                BootSetupCommon.AssignObject(refSo, "prevBtnBg", prevBtnBg);
                BootSetupCommon.AssignObject(refSo, "prevBtnBorder", prevBtnBorder);
                BootSetupCommon.AssignObject(refSo, "prevBtnLabel", prevBtnLabel);
                BootSetupCommon.AssignObject(refSo, "nextBtnBg", nextBtnBg);
                BootSetupCommon.AssignObject(refSo, "nextBtnBorder", nextBtnBorder);
                BootSetupCommon.AssignObject(refSo, "nextBtnLabel", nextBtnLabel);
                BootSetupCommon.AssignObject(refSo, "backBtnBg", backBtnBg);
                BootSetupCommon.AssignObject(refSo, "backBtnLabel", backBtnLabel);
                refSo.ApplyModifiedPropertiesWithoutUndo();

                // 9. 兜底清扫：确保全部 TMP 文本均为思源黑体且严禁合成假粗体
                var allTexts = root.GetComponentsInChildren<TMP_Text>(true);
                for (int i = 0; i < allTexts.Length; i++)
                {
                    if (allTexts[i] == null) continue;
                    if (allTexts[i].font == null) allTexts[i].font = regularFont != null ? regularFont : boldFont;
                    allTexts[i].fontStyle = FontStyles.Normal;
                }

                PrefabUtility.SaveAsPrefabAsset(root, BootSetupCommon.WardrobePanelPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void StyleWardrobeSmallNavButton(
            Transform btnTr,
            Vector2 anchoredPos,
            string symbol,
            TMP_FontAsset boldFont,
            Sprite cardFill,
            Sprite cardOutline,
            Color bgColor,
            Color borderColor,
            Color labelColor,
            out Image bgOut,
            out Image borderOut,
            out TMP_Text labelOut)
        {
            bgOut = null;
            borderOut = null;
            labelOut = null;
            if (btnTr == null) return;

            var rt = btnTr as RectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(38f, 30f);
            rt.localScale = Vector3.one;

            bgOut = btnTr.GetComponent<Image>();
            if (bgOut != null)
            {
                bgOut.sprite = cardFill;
                bgOut.type = cardFill != null ? Image.Type.Sliced : Image.Type.Simple;
                bgOut.pixelsPerUnitMultiplier = 1f;
                bgOut.color = bgColor;
            }

            var btn = btnTr.GetComponent<Button>();
            if (btn != null) btn.transition = Selectable.Transition.None;

            BootSetupCommon.DestroyChildIfFound(btnTr, "Border");
            if (cardOutline != null)
            {
                borderOut = BootSetupCommon.CreateImageChild(btnTr, "Border", borderColor, cardOutline);
                borderOut.type = Image.Type.Sliced;
                borderOut.pixelsPerUnitMultiplier = 1f;
                borderOut.raycastTarget = false;
                BootSetupCommon.StretchFull(borderOut.rectTransform);
            }

            labelOut = btnTr.GetComponentInChildren<TMP_Text>(true);
            if (labelOut != null)
            {
                BootSetupCommon.StretchFull(labelOut.rectTransform);
                labelOut.text = symbol;
                labelOut.font = boldFont;
                labelOut.fontSize = 15f;
                labelOut.fontStyle = FontStyles.Normal;
                labelOut.alignment = TextAlignmentOptions.Center;
                labelOut.color = labelColor;
                labelOut.raycastTarget = false;
            }
        }

        private static BootWardrobeOptionHoverView ConfigureWardrobeOptionHover(
            GameObject go,
            BootWardrobeOptionHoverView.HoverStyle style,
            float slideOffsetX,
            float hoverScale,
            float selectedScale)
        {
            var view = go.GetComponent<BootWardrobeOptionHoverView>() ?? go.AddComponent<BootWardrobeOptionHoverView>();
            view.Configure(style);
            var so = new SerializedObject(view);
            so.FindProperty("style").enumValueIndex = (int)style;
            so.FindProperty("slideOffsetX").floatValue = slideOffsetX;
            so.FindProperty("hoverScale").floatValue = hoverScale;
            so.FindProperty("selectedScale").floatValue = selectedScale;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }
    }
}
