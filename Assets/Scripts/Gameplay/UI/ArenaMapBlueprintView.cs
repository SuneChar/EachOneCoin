using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.UI
{
    public sealed class ArenaMapBlueprintView : MonoBehaviour
    {
        private struct LegendSlot
        {
            public RectTransform Root;
            public Image Icon;
            public TMP_Text Label;
        }

        private struct LegendLayoutMetrics
        {
            public int TierColumns;
            public int ActualColumns;
            public int Rows;
            public float ContentWidth;
            public float CellWidth;
            public float CellHeight;
            public float SpacingX;
            public float SpacingY;
            public float LegendHeight;
            public float IconSize;
            public float IconLeftPad;
            public float TextOffsetLeft;
            public float FontSizeMax;
            public float FontSizeMin;
        }

        [SerializeField] private ArenaMapBlueprintIconCatalog iconCatalog;
        [SerializeField] private RectTransform boardPlateRect;
        [SerializeField] private ArenaMapBlueprintOverlayGraphic overlayGraphic;
        [SerializeField] private RectTransform iconLayer;
        [SerializeField] private Image iconSlotTemplate;
        [SerializeField] private RectTransform legendContainer;
        [SerializeField] private RectTransform legendItemTemplate;
        [SerializeField] private Vector2 maxBoardArea = new Vector2(540f, 400f);
        [SerializeField] private float maxCellSize = 22f;

        [Header("可选自适应蓝图纸框与切纸轻弹动效")]
        [SerializeField] private RectTransform sheetFrameRect;
        [SerializeField] private CanvasGroup sheetCanvasGroup;
        [SerializeField] private float sheetPadHorizontal = 26f;
        [SerializeField] private float sheetPadTop = 24f;
        [SerializeField] private float sheetPadBottom = 16f;
        [SerializeField] private float legendGap = 12f;
        [SerializeField] private float maxSheetHeight = 532f;
        [SerializeField] private float baseSheetTiltDeg = -1.2f;

        private readonly List<Image> iconPool = new List<Image>();
        private readonly List<LegendSlot> legendPool = new List<LegendSlot>();

        private Vector2 baseSheetPosition;
        private bool baseSheetPositionCaptured;
        private float flickTimer = -1f;
        private int flickDirection = 1;
        private const float FlickDuration = 0.32f;

        public BlueprintLayoutResult LastLayout { get; private set; }
        public ArenaMapBlueprintIconCatalog IconCatalog => iconCatalog;
        public int CurrentLegendColumns { get; private set; }
        public int CurrentLegendRows { get; private set; }
        public float CurrentLegendFontSizeMax { get; private set; }

        public static int ResolveLegendColumnCount(int legendCount)
        {
            if (legendCount <= 0) return 0;
            if (legendCount <= 6) return 3;
            if (legendCount <= 12) return 4;
            return 5;
        }

        private void OnDisable()
        {
            ResetSwapFlick();
        }

        public void BindSheetFrame(RectTransform frame, CanvasGroup canvasGroup)
        {
            sheetFrameRect = frame;
            sheetCanvasGroup = canvasGroup;
            baseSheetPositionCaptured = false;
            CaptureBaseSheetPos();
        }

        public void PlaySwapFlick(int direction)
        {
            if (!Application.isPlaying || !isActiveAndEnabled || sheetFrameRect == null) return;
            CaptureBaseSheetPos();
            flickDirection = direction >= 0 ? 1 : -1;
            flickTimer = 0f;
        }

        public BlueprintLayoutResult Render(ArenaMapDefinition map)
        {
            EnsureTemplatesInactive();

            Vector2 areaLimit = maxBoardArea.x > 1f && maxBoardArea.y > 1f
                ? maxBoardArea
                : new Vector2(540f, 400f);
            float cellLimit = maxCellSize > 0f ? maxCellSize : 22f;

            BlueprintLayoutResult layout = ArenaMapBlueprintLayout.Build(map, iconCatalog, areaLimit, cellLimit);
            int legendCount = layout.LegendItems != null ? layout.LegendItems.Count : 0;
            LegendLayoutMetrics legendMetrics = ComputeLegendMetrics(layout.BoardSize.x, legendCount);

            if (sheetFrameRect != null && maxSheetHeight > 0f && layout.BoardSize.y > 1f)
            {
                float legendBlockH = legendMetrics.LegendHeight > 0f ? legendGap + legendMetrics.LegendHeight : 0f;
                float projectedSheetH = sheetPadTop + layout.BoardSize.y + legendBlockH + sheetPadBottom;
                if (projectedSheetH > maxSheetHeight)
                {
                    float reducedBoardH = Mathf.Max(160f, maxSheetHeight - sheetPadTop - legendBlockH - sheetPadBottom);
                    if (reducedBoardH < areaLimit.y)
                    {
                        layout = ArenaMapBlueprintLayout.Build(map, iconCatalog, new Vector2(areaLimit.x, reducedBoardH), cellLimit);
                        legendCount = layout.LegendItems != null ? layout.LegendItems.Count : 0;
                        legendMetrics = ComputeLegendMetrics(layout.BoardSize.x, legendCount);
                    }
                }
            }

            LastLayout = layout;

            if (boardPlateRect != null)
            {
                boardPlateRect.sizeDelta = layout.BoardSize;
            }

            if (overlayGraphic != null)
            {
                overlayGraphic.raycastTarget = false;
                overlayGraphic.SetBlueprintData(layout.Width, layout.Height, layout.CellSize, layout.PatrolTracks);
            }

            RenderPlacements(layout.Placements);
            FitSheetToBoardAndLegend(layout.BoardSize, legendCount, legendMetrics);
            RenderLegend(layout.LegendItems, legendMetrics);

            if (legendContainer != null && legendCount > 0 && legendContainer.gameObject.activeInHierarchy)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(legendContainer);
            }

            return layout;
        }

        private void Update()
        {
            if (flickTimer < 0f || sheetFrameRect == null) return;

            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            flickTimer += dt;
            float t = Mathf.Clamp01(flickTimer / FlickDuration);

            // 1:1 复刻 HTML @keyframes sheetFlickNext / sheetFlickPrev (0% -> 35% 轻弹 -> 100% 归位)
            float peakT = 0.35f;
            float envelope;
            if (t <= peakT)
            {
                float k = t / peakT;
                envelope = 1f - (1f - k) * (1f - k);
            }
            else
            {
                float k = (t - peakT) / (1f - peakT);
                envelope = (1f - k) * (1f - k) * (1f - k);
            }

            float tiltDelta = flickDirection >= 0 ? -2.0f : 2.0f;
            float shiftX = flickDirection >= 0 ? -18f : 18f;
            float scale = Mathf.Lerp(1f, 0.985f, envelope);
            float alpha = Mathf.Lerp(1f, 0.45f, envelope);

            sheetFrameRect.localEulerAngles = new Vector3(0f, 0f, baseSheetTiltDeg + tiltDelta * envelope);
            sheetFrameRect.anchoredPosition = new Vector2(baseSheetPosition.x + shiftX * envelope, baseSheetPosition.y);
            sheetFrameRect.localScale = new Vector3(scale, scale, 1f);
            if (sheetCanvasGroup != null)
            {
                sheetCanvasGroup.alpha = alpha;
            }

            if (t >= 1f)
            {
                ResetSwapFlick();
            }
        }

        private void CaptureBaseSheetPos()
        {
            if (!baseSheetPositionCaptured && sheetFrameRect != null)
            {
                baseSheetPosition = sheetFrameRect.anchoredPosition;
                baseSheetPositionCaptured = true;
            }
        }

        private void ResetSwapFlick()
        {
            flickTimer = -1f;
            if (sheetFrameRect != null)
            {
                sheetFrameRect.localEulerAngles = new Vector3(0f, 0f, baseSheetTiltDeg);
                if (baseSheetPositionCaptured)
                {
                    sheetFrameRect.anchoredPosition = baseSheetPosition;
                }
                sheetFrameRect.localScale = Vector3.one;
            }
            if (sheetCanvasGroup != null)
            {
                sheetCanvasGroup.alpha = 1f;
            }
        }

        private LegendLayoutMetrics ComputeLegendMetrics(float boardWidth, int legendCount)
        {
            int tierCols = ResolveLegendColumnCount(legendCount);
            if (tierCols <= 0)
            {
                return new LegendLayoutMetrics
                {
                    TierColumns = 0,
                    ActualColumns = 0,
                    Rows = 0,
                    ContentWidth = Mathf.Max(boardWidth, 260f),
                    CellWidth = 90f,
                    CellHeight = 20f,
                    SpacingX = 8f,
                    SpacingY = 4f,
                    LegendHeight = 0f,
                    IconSize = 14f,
                    IconLeftPad = 2f,
                    TextOffsetLeft = 19f,
                    FontSizeMax = 11.5f,
                    FontSizeMin = 8.5f
                };
            }

            float minContentW;
            float spacingX;
            float spacingY;
            float cellH;
            float iconSize;
            float iconLeftPad;
            float textOffsetLeft;
            float fontMax;
            float fontMin;

            if (tierCols <= 3)
            {
                minContentW = 286f;
                spacingX = 8f;
                spacingY = 4f;
                cellH = 20f;
                iconSize = 14f;
                iconLeftPad = 2f;
                textOffsetLeft = 19f;
                fontMax = 11.5f;
                fontMin = 8.5f;
            }
            else if (tierCols == 4)
            {
                minContentW = 348f;
                spacingX = 6f;
                spacingY = 4f;
                cellH = 19f;
                iconSize = 13f;
                iconLeftPad = 2f;
                textOffsetLeft = 17.5f;
                fontMax = 10.5f;
                fontMin = 8.0f;
            }
            else
            {
                minContentW = 400f;
                spacingX = 4f;
                spacingY = 3f;
                cellH = 18f;
                iconSize = 12f;
                iconLeftPad = 1.5f;
                textOffsetLeft = 15.5f;
                fontMax = 9.5f;
                fontMin = 7.0f;
            }

            float contentW = Mathf.Max(boardWidth, minContentW);
            float effectiveLegendW = contentW;
            if (sheetFrameRect == null)
            {
                var selfRt = transform as RectTransform;
                if (selfRt != null)
                {
                    if (selfRt.rect.width > 1f) effectiveLegendW = selfRt.rect.width;
                    else if (selfRt.sizeDelta.x > 1f) effectiveLegendW = selfRt.sizeDelta.x;
                }
            }

            int padH = 4;
            int padV = 4;
            if (legendContainer != null)
            {
                var grid = legendContainer.GetComponent<GridLayoutGroup>();
                if (grid != null && grid.padding != null)
                {
                    padH = grid.padding.left + grid.padding.right;
                    padV = grid.padding.top + grid.padding.bottom;
                }
            }

            int actualCols = Mathf.Max(1, Mathf.Min(tierCols, legendCount));
            float availW = Mathf.Max(40f, effectiveLegendW - padH);
            float cellW = Mathf.Max(24f, Mathf.Floor((availW - spacingX * (tierCols - 1)) / tierCols));
            int rows = Mathf.CeilToInt((float)legendCount / actualCols);
            float legendH = rows * cellH + Mathf.Max(0, rows - 1) * spacingY + padV;

            return new LegendLayoutMetrics
            {
                TierColumns = tierCols,
                ActualColumns = actualCols,
                Rows = rows,
                ContentWidth = contentW,
                CellWidth = cellW,
                CellHeight = cellH,
                SpacingX = spacingX,
                SpacingY = spacingY,
                LegendHeight = legendH,
                IconSize = iconSize,
                IconLeftPad = iconLeftPad,
                TextOffsetLeft = textOffsetLeft,
                FontSizeMax = fontMax,
                FontSizeMin = fontMin
            };
        }

        private void FitSheetToBoardAndLegend(Vector2 boardSize, int legendCount, LegendLayoutMetrics metrics)
        {
            CurrentLegendColumns = metrics.TierColumns;
            CurrentLegendRows = metrics.Rows;
            CurrentLegendFontSizeMax = metrics.FontSizeMax;

            float contentW = metrics.ContentWidth;
            float legendH = 0f;

            if (legendContainer != null)
            {
                bool showLegend = legendCount > 0;
                if (legendContainer.gameObject.activeSelf != showLegend)
                {
                    legendContainer.gameObject.SetActive(showLegend);
                }

                if (showLegend)
                {
                    var grid = legendContainer.GetComponent<GridLayoutGroup>();
                    if (grid != null)
                    {
                        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                        grid.constraintCount = metrics.ActualColumns;
                        grid.cellSize = new Vector2(metrics.CellWidth, metrics.CellHeight);
                        grid.spacing = new Vector2(metrics.SpacingX, metrics.SpacingY);
                        grid.childAlignment = TextAnchor.MiddleCenter;
                    }

                    legendH = metrics.LegendHeight;
                    if (sheetFrameRect == null)
                    {
                        legendContainer.sizeDelta = new Vector2(legendContainer.sizeDelta.x, legendH);
                    }
                }
            }

            float contentH = boardSize.y + (legendH > 0f ? legendGap + legendH : 0f);
            var selfRt = transform as RectTransform;
            if (selfRt != null && sheetFrameRect != null)
            {
                selfRt.sizeDelta = new Vector2(contentW, contentH);
                // 蓝图纸垂直边距：上 24px、下 16px -> 内容框在纸框中向上微偏 (16 - 24)/2 = -4px
                selfRt.anchoredPosition = new Vector2(0f, (sheetPadBottom - sheetPadTop) * 0.5f);

                if (boardPlateRect != null)
                {
                    boardPlateRect.anchorMin = new Vector2(0.5f, 1f);
                    boardPlateRect.anchorMax = new Vector2(0.5f, 1f);
                    boardPlateRect.pivot = new Vector2(0.5f, 1f);
                    boardPlateRect.anchoredPosition = Vector2.zero;
                }

                if (legendContainer != null && legendH > 0f)
                {
                    legendContainer.anchorMin = new Vector2(0f, 0f);
                    legendContainer.anchorMax = new Vector2(1f, 0f);
                    legendContainer.pivot = new Vector2(0.5f, 0f);
                    legendContainer.anchoredPosition = Vector2.zero;
                    legendContainer.sizeDelta = new Vector2(0f, legendH);
                }

                sheetFrameRect.sizeDelta = new Vector2(
                    contentW + sheetPadHorizontal * 2f,
                    contentH + sheetPadTop + sheetPadBottom);
            }
        }

        private void EnsureTemplatesInactive()
        {
            if (iconSlotTemplate != null && iconSlotTemplate.gameObject.activeSelf)
            {
                iconSlotTemplate.gameObject.SetActive(false);
            }

            if (legendItemTemplate != null && legendItemTemplate.gameObject.activeSelf)
            {
                legendItemTemplate.gameObject.SetActive(false);
            }
        }

        private void RenderPlacements(List<BlueprintIconPlacement> placements)
        {
            int count = placements != null ? placements.Count : 0;
            int siblingOffset = iconSlotTemplate != null && iconSlotTemplate.transform.parent == iconLayer ? 1 : 0;

            if (iconLayer != null && iconSlotTemplate != null)
            {
                for (int i = 0; i < count; i++)
                {
                    Image slot = GetOrCreateIconSlot(i);
                    BlueprintIconPlacement placement = placements[i];

                    if (!slot.gameObject.activeSelf)
                    {
                        slot.gameObject.SetActive(true);
                    }

                    RectTransform rt = slot.rectTransform;
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = placement.LocalPosition;
                    rt.sizeDelta = placement.Size;
                    rt.localEulerAngles = new Vector3(0f, 0f, placement.RotationZ);
                    rt.localScale = Vector3.one;
                    rt.SetSiblingIndex(i + siblingOffset);

                    slot.sprite = placement.Icon;
                    slot.color = placement.Tint;
                    slot.preserveAspect = false;
                    slot.raycastTarget = false;
                }
            }

            for (int i = count; i < iconPool.Count; i++)
            {
                if (iconPool[i] != null && iconPool[i].gameObject.activeSelf)
                {
                    iconPool[i].gameObject.SetActive(false);
                }
            }
        }

        private void RenderLegend(List<BlueprintLegendItem> items, LegendLayoutMetrics metrics)
        {
            int count = items != null ? items.Count : 0;
            int siblingOffset = legendItemTemplate != null && legendItemTemplate.transform.parent == legendContainer ? 1 : 0;

            if (legendContainer != null && legendItemTemplate != null)
            {
                for (int i = 0; i < count; i++)
                {
                    LegendSlot slot = GetOrCreateLegendSlot(i);
                    BlueprintLegendItem item = items[i];

                    if (!slot.Root.gameObject.activeSelf)
                    {
                        slot.Root.gameObject.SetActive(true);
                    }

                    slot.Root.localScale = Vector3.one;
                    slot.Root.SetSiblingIndex(i + siblingOffset);

                    if (slot.Icon != null)
                    {
                        RectTransform iconRt = slot.Icon.rectTransform;
                        iconRt.anchorMin = new Vector2(0f, 0.5f);
                        iconRt.anchorMax = new Vector2(0f, 0.5f);
                        iconRt.pivot = new Vector2(0f, 0.5f);
                        iconRt.anchoredPosition = new Vector2(metrics.IconLeftPad, 0f);
                        iconRt.sizeDelta = new Vector2(metrics.IconSize, metrics.IconSize);

                        slot.Icon.sprite = item.Icon;
                        slot.Icon.color = item.Tint;
                        slot.Icon.preserveAspect = true;
                        slot.Icon.raycastTarget = false;
                    }

                    if (slot.Label != null)
                    {
                        RectTransform labelRt = slot.Label.rectTransform;
                        labelRt.anchorMin = Vector2.zero;
                        labelRt.anchorMax = Vector2.one;
                        labelRt.offsetMin = new Vector2(metrics.TextOffsetLeft, 0f);
                        labelRt.offsetMax = new Vector2(-1f, 0f);

                        slot.Label.fontStyle = FontStyles.Normal;
                        slot.Label.enableWordWrapping = false;
                        slot.Label.overflowMode = TextOverflowModes.Ellipsis;
                        slot.Label.enableAutoSizing = true;
                        slot.Label.fontSizeMax = metrics.FontSizeMax;
                        slot.Label.fontSizeMin = metrics.FontSizeMin;
                        slot.Label.fontSize = metrics.FontSizeMax;
                        slot.Label.text = item.Label;
                        slot.Label.raycastTarget = false;
                    }
                }
            }

            for (int i = count; i < legendPool.Count; i++)
            {
                if (legendPool[i].Root != null && legendPool[i].Root.gameObject.activeSelf)
                {
                    legendPool[i].Root.gameObject.SetActive(false);
                }
            }
        }

        private Image GetOrCreateIconSlot(int index)
        {
            while (iconPool.Count <= index)
            {
                Image instance = Instantiate(iconSlotTemplate, iconLayer);
                instance.name = "BlueprintIcon_" + iconPool.Count;
                instance.raycastTarget = false;
                instance.preserveAspect = false;
                iconPool.Add(instance);
            }

            return iconPool[index];
        }

        private LegendSlot GetOrCreateLegendSlot(int index)
        {
            while (legendPool.Count <= index)
            {
                RectTransform root = Instantiate(legendItemTemplate, legendContainer);
                root.name = "LegendItem_" + legendPool.Count;
                Image icon = root.GetComponentInChildren<Image>(true);
                TMP_Text label = root.GetComponentInChildren<TMP_Text>(true);
                if (icon != null)
                {
                    icon.raycastTarget = false;
                }
                if (label != null)
                {
                    label.raycastTarget = false;
                }

                legendPool.Add(new LegendSlot
                {
                    Root = root,
                    Icon = icon,
                    Label = label
                });
            }

            return legendPool[index];
        }
    }
}
