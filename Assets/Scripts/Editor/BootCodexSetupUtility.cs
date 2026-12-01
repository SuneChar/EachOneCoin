using EachOneCoin.Gameplay.Boot;
using EachOneCoin.Gameplay.Codex;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Editor
{
    /// <summary>
    /// 成就与图鉴（CodexEntryCard / CodexPanel）预制体装配工具。
    /// </summary>
    public static class BootCodexSetupUtility
    {
        public static GameObject UpsertCodexEntryCardPrefab(TMP_FontAsset boldFont, TMP_FontAsset regularFont, BootMenuThemeConfig theme)
        {
            var root = new GameObject("CodexEntryCard", typeof(RectTransform), typeof(Image), typeof(Button), typeof(CodexEntryCardView));
            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(340f, 108f);

            var bg = root.GetComponent<Image>();
            bg.color = new Color(0.953f, 0.941f, 0.906f, 0.95f);

            var bar = BootSetupCommon.CreateImageChild(root.transform, "AccentBar", theme.factionBlue, null);
            bar.raycastTarget = false;
            bar.rectTransform.anchorMin = new Vector2(0f, 0f);
            bar.rectTransform.anchorMax = new Vector2(0f, 1f);
            bar.rectTransform.pivot = new Vector2(0f, 0.5f);
            bar.rectTransform.sizeDelta = new Vector2(7f, 0f);

            var icon = BootSetupCommon.CreateImageChild(root.transform, "Icon", Color.white, null);
            icon.raycastTarget = false;
            icon.preserveAspect = true;
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            icon.rectTransform.pivot = new Vector2(0f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(16f, 0f);
            icon.rectTransform.sizeDelta = new Vector2(58f, 58f);

            var badge = BootSetupCommon.CreateTmpChild(root.transform, "StatusBadge", "已解锁", boldFont, 12f, theme.factionBlue, TextAlignmentOptions.TopRight);
            badge.rectTransform.anchorMin = new Vector2(0.65f, 1f);
            badge.rectTransform.anchorMax = new Vector2(1f, 1f);
            badge.rectTransform.pivot = new Vector2(1f, 1f);
            badge.rectTransform.anchoredPosition = new Vector2(-12f, -10f);
            badge.rectTransform.sizeDelta = new Vector2(0f, 20f);

            var title = BootSetupCommon.CreateTmpChild(root.transform, "Title", "条目标题", boldFont, 18f, theme.inkPrimary, TextAlignmentOptions.TopLeft);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(0.72f, 1f);
            title.rectTransform.pivot = new Vector2(0f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(80f, -10f);
            title.rectTransform.sizeDelta = new Vector2(-62f, 24f);

            var subtitle = BootSetupCommon.CreateTmpChild(root.transform, "Subtitle", "副标题", regularFont, 12f, theme.inkSecondary, TextAlignmentOptions.TopLeft);
            subtitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            subtitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            subtitle.rectTransform.pivot = new Vector2(0f, 1f);
            subtitle.rectTransform.anchoredPosition = new Vector2(80f, -38f);
            subtitle.rectTransform.sizeDelta = new Vector2(-92f, 18f);

            var desc = BootSetupCommon.CreateTmpChild(root.transform, "Description", "条目简介。", regularFont, 13f, new Color(0.122f, 0.133f, 0.157f, 0.78f), TextAlignmentOptions.TopLeft);
            desc.enableWordWrapping = true;
            desc.overflowMode = TextOverflowModes.Ellipsis;
            desc.rectTransform.anchorMin = Vector2.zero;
            desc.rectTransform.anchorMax = Vector2.one;
            desc.rectTransform.offsetMin = new Vector2(80f, 8f);
            desc.rectTransform.offsetMax = new Vector2(-12f, -58f);

            var view = root.GetComponent<CodexEntryCardView>();
            var so = new SerializedObject(view);
            BootSetupCommon.AssignObject(so, "selectButton", root.GetComponent<Button>());
            BootSetupCommon.AssignObject(so, "cardBackground", bg);
            BootSetupCommon.AssignObject(so, "accentBar", bar);
            BootSetupCommon.AssignObject(so, "iconImage", icon);
            BootSetupCommon.AssignObject(so, "titleText", title);
            BootSetupCommon.AssignObject(so, "subtitleText", subtitle);
            BootSetupCommon.AssignObject(so, "descriptionText", desc);
            BootSetupCommon.AssignObject(so, "statusBadgeText", badge);
            so.ApplyModifiedPropertiesWithoutUndo();

            return BootSetupCommon.SaveAndDestroyTemp(root, BootSetupCommon.CodexEntryCardPrefabPath);
        }

        public static GameObject UpsertCodexPanelPrefab(TMP_FontAsset boldFont, TMP_FontAsset regularFont, BootMenuThemeConfig theme, GameObject cardPrefab)
        {
            var root = new GameObject("CodexPanel", typeof(RectTransform), typeof(CodexUI));
            BootSetupCommon.StretchFull(root.GetComponent<RectTransform>());

            var bg = BootSetupCommon.CreateImageChild(root.transform, "HalftoneBackdrop", theme.factionBlue, null);
            if (theme.halftoneCodexMaterial != null) bg.material = theme.halftoneCodexMaterial;
            BootSetupCommon.StretchFull(bg.rectTransform);

            var stageGo = new GameObject("CodexStageBox", typeof(RectTransform), typeof(BootProportionalStageFitter));
            stageGo.transform.SetParent(root.transform, false);
            stageGo.GetComponent<BootProportionalStageFitter>().Configure(BootProportionalStageFitter.FitMode.StageBox, new Vector2(1600f, 900f), 0.55f, 2f);

            var header = BootSetupCommon.CreateTmpChild(stageGo.transform, "HeaderTitle", "成就与图鉴", boldFont, 38f, theme.inkOnDarkAccent, TextAlignmentOptions.MidlineLeft);
            header.rectTransform.anchorMin = new Vector2(0f, 1f);
            header.rectTransform.anchorMax = new Vector2(0f, 1f);
            header.rectTransform.pivot = new Vector2(0f, 1f);
            header.rectTransform.anchoredPosition = new Vector2(210f, -48f);
            header.rectTransform.sizeDelta = new Vector2(420f, 52f);

            var summary = BootSetupCommon.CreateTmpChild(stageGo.transform, "SummaryText", "成就进度：0 / 10", regularFont, 15f, new Color(1f, 0.992f, 0.973f, 0.82f), TextAlignmentOptions.MidlineRight);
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
                tabButtons[i] = BootSetupCommon.CreateButtonChild(tabRow.transform, "Tab_" + i, tabTitles[i], boldFont, 15f, theme.paperBackground, theme.factionBlue, out tabBgs[i], out tabLabels[i]);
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

            var detailCard = BootSetupCommon.CreateImageChild(stageGo.transform, "RightDetailCard", new Color(0.937f, 0.925f, 0.886f, 0.97f), null);
            detailCard.rectTransform.anchorMin = new Vector2(0f, 0f);
            detailCard.rectTransform.anchorMax = new Vector2(1f, 1f);
            detailCard.rectTransform.offsetMin = new Vector2(912f, 56f);
            detailCard.rectTransform.offsetMax = new Vector2(-120f, -184f);

            var dTag = BootSetupCommon.CreateTmpChild(detailCard.transform, "DetailTag", "ACHIEVEMENT · 成就记录", boldFont, 12.5f, theme.factionBlue, TextAlignmentOptions.TopLeft);
            dTag.rectTransform.anchorMin = new Vector2(0f, 1f);
            dTag.rectTransform.anchorMax = new Vector2(1f, 1f);
            dTag.rectTransform.pivot = new Vector2(0f, 1f);
            dTag.rectTransform.anchoredPosition = new Vector2(30f, -28f);
            dTag.rectTransform.sizeDelta = new Vector2(-60f, 22f);

            var dTitle = BootSetupCommon.CreateTmpChild(detailCard.transform, "DetailTitle", "请选择左侧条目", boldFont, 28f, theme.inkPrimary, TextAlignmentOptions.TopLeft);
            dTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            dTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            dTitle.rectTransform.pivot = new Vector2(0f, 1f);
            dTitle.rectTransform.anchoredPosition = new Vector2(30f, -58f);
            dTitle.rectTransform.sizeDelta = new Vector2(-150f, 44f);

            var dDesc = BootSetupCommon.CreateTmpChild(detailCard.transform, "DetailDesc", "点击左侧任意图鉴或成就卡片查看详细说明。", regularFont, 16f, new Color(0.122f, 0.133f, 0.157f, 0.84f), TextAlignmentOptions.TopLeft);
            dDesc.enableWordWrapping = true;
            dDesc.rectTransform.anchorMin = new Vector2(0f, 0.44f);
            dDesc.rectTransform.anchorMax = new Vector2(1f, 1f);
            dDesc.rectTransform.offsetMin = new Vector2(30f, 0f);
            dDesc.rectTransform.offsetMax = new Vector2(-30f, -130f);

            var dImage = BootSetupCommon.CreateImageChild(detailCard.transform, "DetailImage", Color.white, null);
            dImage.raycastTarget = false;
            dImage.preserveAspect = true;
            dImage.rectTransform.anchorMin = dImage.rectTransform.anchorMax = new Vector2(1f, 1f);
            dImage.rectTransform.pivot = new Vector2(1f, 1f);
            dImage.rectTransform.anchoredPosition = new Vector2(-28f, -28f);
            dImage.rectTransform.sizeDelta = new Vector2(96f, 96f);
            var dLore = BootSetupCommon.CreateTmpChild(detailCard.transform, "DetailLore", string.Empty, regularFont, 16f, new Color(0.122f, 0.133f, 0.157f, 0.84f), TextAlignmentOptions.TopLeft);
            dLore.raycastTarget = false;
            dLore.enableWordWrapping = true;
            dLore.rectTransform.anchorMin = new Vector2(0f, 0.17f);
            dLore.rectTransform.anchorMax = new Vector2(1f, 0.38f);
            dLore.rectTransform.offsetMin = new Vector2(30f, 0f);
            dLore.rectTransform.offsetMax = new Vector2(-30f, 0f);

            var dStats = BootSetupCommon.CreateTmpChild(detailCard.transform, "DetailStats", string.Empty, regularFont, 14f, theme.inkSecondary, TextAlignmentOptions.TopLeft);
            dStats.enableWordWrapping = true;
            dStats.rectTransform.anchorMin = new Vector2(0f, 0f);
            dStats.rectTransform.anchorMax = new Vector2(1f, 0.16f);
            dStats.rectTransform.offsetMin = new Vector2(30f, 10f);
            dStats.rectTransform.offsetMax = new Vector2(-30f, 0f);

            var returnFoldObj = BootSetupCommon.CreateInlineReturnDogEar(
                root.transform,
                BootDogEarGraphic.CornerPlacement.TopLeft,
                theme.paperBackground,
                theme.inkPrimary,
                boldFont,
                regularFont,
                "返回",
                "MAIN",
                out _);

            var codexUi = root.GetComponent<CodexUI>();
            var so = new SerializedObject(codexUi);
            BootSetupCommon.AssignObject(so, "panel", root);
            BootSetupCommon.AssignObject(so, "halftoneBackground", bg);
            BootSetupCommon.AssignObject(so, "headerTitleText", header);
            BootSetupCommon.AssignObject(so, "summaryText", summary);
            BootSetupCommon.AssignObject(so, "contentRoot", contentGo.transform);
            BootSetupCommon.AssignObject(so, "cardPrefab", cardPrefab.GetComponent<CodexEntryCardView>());
            BootSetupCommon.AssignObject(so, "detailTagText", dTag);
            BootSetupCommon.AssignObject(so, "detailTitleText", dTitle);
            BootSetupCommon.AssignObject(so, "detailDescText", dDesc);
            BootSetupCommon.AssignObject(so, "detailStatsText", dStats);
            BootSetupCommon.AssignObject(so, "detailImage", dImage);
            BootSetupCommon.AssignObject(so, "detailLoreText", dLore);
            BootSetupCommon.AssignObject(so, "returnCornerFold", returnFoldObj);
            BootSetupCommon.AssignArray(so, "tabButtons", tabButtons);
            BootSetupCommon.AssignArray(so, "tabBackgrounds", tabBgs);
            BootSetupCommon.AssignArray(so, "tabLabels", tabLabels);
            so.ApplyModifiedPropertiesWithoutUndo();

            return BootSetupCommon.SaveAndDestroyTemp(root, BootSetupCommon.CodexPanelPrefabPath);
        }
    }
}
