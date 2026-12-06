using EachOneCoin.Gameplay.Boot;
using EachOneCoin.Gameplay.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Editor
{
    /// <summary>
    /// 阶段 2–5 二级界面与弹窗共享纸艺 UI 素材、调色板与控件重塑辅助（1:1 对齐 HTML 原型 1600x900 基准）。
    /// </summary>
    public static class UiPaperKitCommon
    {
        public const string PaperKitArtDir = "Assets/Art/UI/PaperKit";

        public static readonly Vector2 DefaultReferenceSize = new Vector2(1600f, 900f);

        public static readonly Color PaperCenter = new Color(0.953f, 0.941f, 0.906f, 1f);      // #F3F0E7
        public static readonly Color PaperMain = new Color(0.937f, 0.925f, 0.886f, 1f);        // #EFECE2
        public static readonly Color PaperEdge = new Color(0.902f, 0.886f, 0.839f, 1f);        // #E6E2D6
        public static readonly Color ScrimWarmGray = new Color(0.125f, 0.118f, 0.102f, 0.32f);
        public static readonly Color ScrimConfirmWarmGray = new Color(0.110f, 0.102f, 0.086f, 0.36f);
        public static readonly Color CardPaper = new Color(0.969f, 0.957f, 0.925f, 1f);        // #F7F4EC
        public static readonly Color SurfacePaper = new Color(0.980f, 0.973f, 0.949f, 1f);     // #FAF8F2
        public static readonly Color KeycapPaper = new Color(0.925f, 0.910f, 0.863f, 1f);      // #ECE8DC
        public static readonly Color ToggleOffTrack = new Color(0.925f, 0.910f, 0.863f, 1f);   // #ECE8DC
        public static readonly Color InkPrimary = new Color(0.122f, 0.133f, 0.157f, 1f);       // #1F2228
        public static readonly Color InkSecondary = new Color(0.122f, 0.133f, 0.157f, 0.72f);
        public static readonly Color InkMuted = new Color(0.122f, 0.133f, 0.157f, 0.46f);
        public static readonly Color InkFaint = new Color(0.122f, 0.133f, 0.157f, 0.22f);
        public static readonly Color InkLine = new Color(0.122f, 0.133f, 0.157f, 0.12f);
        public static readonly Color InkRowDivider = new Color(0.122f, 0.133f, 0.157f, 0.08f);
        public static readonly Color DebossLine = new Color(0.122f, 0.133f, 0.157f, 0.048f);
        public static readonly Color DogEarHalftoneDot = new Color(1f, 0.992f, 0.973f, 0.22f);
        public static readonly Color Vermilion = new Color(0.878f, 0.196f, 0.275f, 1f);        // #E03246
        public static readonly Color VermilionDeep = new Color(0.710f, 0.125f, 0.200f, 1f);    // #B52033
        public static readonly Color VermilionTint = new Color(1f, 0.945f, 0.949f, 1f);
        public static readonly Color Cobalt = new Color(0.110f, 0.369f, 0.890f, 1f);           // #1C5EE3
        public static readonly Color CobaltDeep = new Color(0.078f, 0.275f, 0.690f, 1f);       // #1446B0
        public static readonly Color Amber = new Color(0.898f, 0.604f, 0.071f, 1f);            // #E59A12
        public static readonly Color AmberDeep = new Color(0.714f, 0.455f, 0.024f, 1f);        // #B67406
        public static readonly Color DifficultyYellow4 = new Color(0.851f, 0.698f, 0.086f, 1f); // #D9B216（4档黄）
        public static readonly Color DifficultyOrange4 = new Color(0.918f, 0.416f, 0.086f, 1f); // #EA6A16（4档橙）
        public static readonly Color Emerald = new Color(0.078f, 0.651f, 0.451f, 1f);          // #14A673
        public static readonly Color InkOnAccent = new Color(0.992f, 0.984f, 0.969f, 1f);      // #FDFBF7

        public struct PaperKitSprites
        {
            public Sprite CardFill;
            public Sprite CardOutline;
            public Sprite CardSmFill;
            public Sprite CardSmOutline;
            public Sprite CardShadow;
            public Sprite CornerFoldSmall;
            public Sprite RuleH;
            public Sprite SelectBg;
            public Sprite SelectArrow;
            public Sprite SliderTrack;
            public Sprite SliderKnob;
            public Sprite SliderKnobRing;
            public Sprite ToggleTrack;
            public Sprite ToggleOutline;
            public Sprite TogglePeg;
            public Sprite KeycapFill;
            public Sprite HexButton;
            public Sprite HexRed;
            public Sprite HexBlue;
            public Sprite HexSheen;
            public Sprite TouchRingFill;
            public Sprite TouchRingBorderSolid;
            public Sprite TouchRingBorderDashed;
            public Sprite TouchRingSelected;
            public Sprite TouchKnobCircle;
            public Sprite TouchRectRounded;
            public Sprite TouchRectOutline;
            public Sprite TouchRectSelected;
        }

        public static PaperKitSprites EnsurePaperKitSprites()
        {
            var kit = new PaperKitSprites
            {
                // 紧凑 9-Slice 边界，确保全项目所有 12px~46px 控件零圆角挤压溢出
                CardFill = LoadSlicedPaperSprite("PaperCard_Fill.png", new Vector4(10f, 10f, 10f, 10f)),
                CardOutline = LoadSlicedPaperSprite("PaperCard_Outline.png", new Vector4(10f, 10f, 10f, 10f)),
                CardSmFill = LoadSlicedPaperSprite("PaperCard_Sm_Fill.png", new Vector4(6f, 6f, 6f, 6f)),
                CardSmOutline = LoadSlicedPaperSprite("PaperCard_Sm_Outline.png", new Vector4(6f, 6f, 6f, 6f)),
                CardShadow = LoadSlicedPaperSprite("PaperCard_Shadow.png", new Vector4(48f, 48f, 48f, 48f)),
                CornerFoldSmall = LoadSlicedPaperSprite("PaperCornerFold_Small.png", Vector4.zero),
                RuleH = LoadSlicedPaperSprite("PaperRule_H.png", new Vector4(4f, 0f, 4f, 0f)),
                SelectBg = LoadSlicedPaperSprite("PaperSelect_Bg.png", new Vector4(8f, 8f, 8f, 8f)),
                SelectArrow = LoadSlicedPaperSprite("PaperSelect_Arrow.png", Vector4.zero),
                SliderTrack = LoadSlicedPaperSprite("PaperSlider_Track.png", new Vector4(4f, 0f, 4f, 0f)),
                SliderKnob = LoadSlicedPaperSprite("PaperSlider_Knob.png", Vector4.zero),
                SliderKnobRing = LoadSlicedPaperSprite("PaperSlider_KnobRing.png", Vector4.zero),
                ToggleTrack = LoadSlicedPaperSprite("PaperToggle_Track.png", new Vector4(6f, 6f, 6f, 6f)),
                ToggleOutline = LoadSlicedPaperSprite("PaperToggle_Outline.png", new Vector4(6f, 6f, 6f, 6f)),
                TogglePeg = LoadSlicedPaperSprite("PaperToggle_Peg.png", Vector4.zero),
                KeycapFill = LoadSlicedPaperSprite("PaperKeycap_Fill.png", new Vector4(8f, 8f, 8f, 8f)),
                HexButton = BootSetupCommon.LoadSlicedBootSprite("HexStartButton_Base.png", new Vector4(44f, 0f, 44f, 0f)),
                // 512x96 @ PPU=200 -> 18 UI px 左右切角安全区 + 2x 高分清晰棱面
                HexRed = LoadSlicedPaperSprite("PaperHex_Red.png", new Vector4(36f, 0f, 36f, 0f), 200f),
                HexBlue = LoadSlicedPaperSprite("PaperHex_Blue.png", new Vector4(36f, 0f, 36f, 0f), 200f),
                HexSheen = LoadSlicedPaperSprite("PaperHex_Sheen.png", Vector4.zero),
                TouchRingFill = LoadSlicedPaperSprite("TouchRing_Fill.png", Vector4.zero),
                TouchRingBorderSolid = LoadSlicedPaperSprite("TouchRing_BorderSolid.png", Vector4.zero),
                TouchRingBorderDashed = LoadSlicedPaperSprite("TouchRing_BorderDashed.png", Vector4.zero),
                TouchRingSelected = LoadSlicedPaperSprite("TouchRing_Selected.png", Vector4.zero),
                TouchKnobCircle = LoadSlicedPaperSprite("TouchKnob_Circle.png", Vector4.zero),
                TouchRectRounded = LoadSlicedPaperSprite("TouchRect_Rounded.png", new Vector4(16f, 16f, 16f, 16f)),
                TouchRectOutline = LoadSlicedPaperSprite("TouchRect_Outline.png", new Vector4(16f, 16f, 16f, 16f)),
                TouchRectSelected = LoadSlicedPaperSprite("TouchRect_Selected.png", new Vector4(18f, 18f, 18f, 18f))
            };
            return kit;
        }

        public static Sprite LoadSlicedPaperSprite(string fileName, Vector4 border, float pixelsPerUnit = 100f)
        {
            string path = PaperKitArtDir + "/" + fileName;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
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
                if (Mathf.Abs(importer.spritePixelsPerUnit - pixelsPerUnit) > 0.01f)
                {
                    importer.spritePixelsPerUnit = pixelsPerUnit;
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
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static void EnsureLetterpressModalShell(
            GameObject root,
            PaperKitSprites kit,
            Vector2 refStageSize,
            Vector2 cardSize,
            Color accentColor,
            out RectTransform stageBox,
            out RectTransform cardRoot,
            out LetterpressModalViewRefs refs)
        {
            BuildLetterpressShell(root, kit, refStageSize, cardSize, accentColor, out stageBox, out cardRoot, out refs);
        }

        public static void BuildLetterpressShell(
            GameObject root,
            PaperKitSprites kit,
            Vector2 refStageSize,
            Vector2 cardSize,
            Color accentColor,
            out RectTransform stageBox,
            out RectTransform cardRoot,
            out LetterpressModalViewRefs refs)
        {
            var scrimImg = EnsureScrimImage(root, ScrimWarmGray);

            BootSetupCommon.DestroyChildIfFound(root.transform, "StageBox");
            var stageGo = new GameObject("StageBox", typeof(RectTransform), typeof(BootProportionalStageFitter));
            stageGo.transform.SetParent(root.transform, false);
            stageGo.transform.SetAsFirstSibling();

            stageBox = stageGo.GetComponent<RectTransform>();
            var fitter = stageGo.GetComponent<BootProportionalStageFitter>();
            fitter.Configure(BootProportionalStageFitter.FitMode.StageBox, refStageSize, 0.55f, 2.0f);
            fitter.ConfigureSafeArea(true);

            var cardGo = new GameObject("ModalCard", typeof(RectTransform));
            cardGo.transform.SetParent(stageBox, false);
            cardRoot = cardGo.GetComponent<RectTransform>();
            CenterRect(cardRoot, Vector2.zero, cardSize);

            CreateCardChromeLayers(
                cardRoot,
                kit,
                accentColor,
                out Image shadowImg,
                out Image bgImg,
                out Image outlineImg,
                out Image stripImg,
                out Image foldImg);

            refs = BindLetterpressModalRefs(
                root,
                scrimImg,
                stageBox,
                fitter,
                cardRoot,
                shadowImg,
                bgImg,
                outlineImg,
                stripImg,
                foldImg);
        }

        /// <summary>
        /// 阶段 3/4 共享 Tier 2 二级桌面公共骨架：
        /// 冷压暖纸底 + BootTableDebossGraphic 盲压几何线 + 1600x900 StageBox + 左上半调网点返回折角 (156x156) + 右下半调网点装饰折角 (146x146)。
        /// 装配完毕后请再调用 PlacePaperReliefOnTop 将纸纹压于最顶层（不拦截射线）。
        /// </summary>
        public static void BuildTier2Shell(
            GameObject root,
            Sprite paperGrain,
            Color topLeftFoldColor,
            Color bottomRightFoldColor,
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            out RectTransform stageBox,
            out BootProportionalStageFitter stageFitter,
            out BootCornerFoldView returnFoldView,
            out TMP_Text returnMainLabel,
            out TMP_Text returnSubLabel)
        {
            BootSetupCommon.DestroyChildIfFound(root.transform, "TableDeboss");
            BootSetupCommon.DestroyChildIfFound(root.transform, "StageBox");
            BootSetupCommon.DestroyChildIfFound(root.transform, "ReturnCornerFold");
            BootSetupCommon.DestroyChildIfFound(root.transform, "BottomRightDecorFold");
            BootSetupCommon.DestroyChildIfFound(root.transform, "PaperReliefOverlay");

            Image rootBg = root.GetComponent<Image>();
            if (rootBg == null) rootBg = root.AddComponent<Image>();
            rootBg.sprite = paperGrain;
            rootBg.type = Image.Type.Simple;
            rootBg.color = paperGrain != null ? Color.white : PaperMain;
            rootBg.raycastTarget = true;

            // 1. 桌面低对比盲压几何线 (.table-deboss-svg)
            var debossGo = new GameObject("TableDeboss", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootTableDebossGraphic));
            debossGo.transform.SetParent(root.transform, false);
            debossGo.layer = root.layer;
            var deboss = debossGo.GetComponent<BootTableDebossGraphic>();
            deboss.Configure(DebossLine, 1.2f);
            BootSetupCommon.StretchFull(deboss.rectTransform);
            debossGo.transform.SetSiblingIndex(0);

            // 2. 1600x900 比例安全区舞台
            var stageGo = new GameObject("StageBox", typeof(RectTransform), typeof(BootProportionalStageFitter));
            stageGo.transform.SetParent(root.transform, false);
            stageGo.layer = root.layer;
            stageBox = stageGo.GetComponent<RectTransform>();
            stageFitter = stageGo.GetComponent<BootProportionalStageFitter>();
            stageFitter.Configure(BootProportionalStageFitter.FitMode.StageBox, DefaultReferenceSize, 0.55f, 2.0f);
            stageFitter.ConfigureSafeArea(true);

            // 3. 左上 156x156 交互式半调网点返回折角
            returnFoldView = CreateHalftoneReturnDogEar(
                root.transform,
                topLeftFoldColor,
                InkOnAccent,
                boldFont,
                regularFont,
                "返回",
                "MAIN",
                out returnMainLabel,
                out returnSubLabel);
            SetLayerRecursive(returnFoldView.gameObject, root.layer);

            // 4. 右下 146x146 装饰性半调网点折角
            GameObject decorFold = CreateHalftoneDecorDogEar(root.transform, bottomRightFoldColor);
            SetLayerRecursive(decorFold, root.layer);
        }

        public static void PlacePaperReliefOnTop(Transform root, Material reliefMaterial)
        {
            if (root == null) return;
            BootSetupCommon.DestroyChildIfFound(root, "PaperReliefOverlay");
            if (reliefMaterial == null) return;

            Image relief = BootSetupCommon.CreateImageChild(root, "PaperReliefOverlay", Color.white, null);
            relief.gameObject.layer = root.gameObject.layer;
            relief.material = reliefMaterial;
            relief.raycastTarget = false;
            BootSetupCommon.StretchFull(relief.rectTransform);
            relief.transform.SetAsLastSibling();
        }

        public static BootCornerFoldView CreateHalftoneReturnDogEar(
            Transform parent,
            Color paperColor,
            Color inkColor,
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            string mainLabel,
            string subLabel,
            out TMP_Text mainTextOut,
            out TMP_Text subTextOut)
        {
            var go = new GameObject("ReturnCornerFold", typeof(RectTransform), typeof(BootProportionalStageFitter), typeof(BootCornerFoldView));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Vector2 tl = new Vector2(0f, 1f);
            rt.anchorMin = tl;
            rt.anchorMax = tl;
            rt.pivot = tl;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(156f, 156f);
            go.GetComponent<BootProportionalStageFitter>().Configure(
                BootProportionalStageFitter.FitMode.CornerProportional,
                DefaultReferenceSize,
                0.70f,
                1.35f);

            var scaler = new GameObject("FoldScaler", typeof(RectTransform));
            scaler.transform.SetParent(go.transform, false);
            var scalerRt = scaler.GetComponent<RectTransform>();
            BootSetupCommon.StretchFull(scalerRt);
            scalerRt.pivot = tl;

            var dogEarGo = new GameObject("DogEarGraphic", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootDogEarGraphic), typeof(Button));
            dogEarGo.transform.SetParent(scaler.transform, false);
            var dogEar = dogEarGo.GetComponent<BootDogEarGraphic>();
            dogEar.Configure(
                BootDogEarGraphic.CornerPlacement.TopLeft,
                paperColor,
                DogEarHalftoneDot,
                true,
                0.766f,
                BootDogEarGraphic.RenderLayerMode.Combined);
            BootSetupCommon.StretchFull(dogEar.rectTransform);

            var btn = dogEarGo.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = dogEar;

            var hintGo = new GameObject("HintLabel", typeof(RectTransform), typeof(CanvasGroup));
            hintGo.transform.SetParent(scaler.transform, false);
            var hintRt = hintGo.GetComponent<RectTransform>();
            hintRt.anchorMin = tl;
            hintRt.anchorMax = tl;
            hintRt.pivot = tl;
            hintRt.sizeDelta = new Vector2(88f, 40f);
            hintRt.anchoredPosition = new Vector2(16f, -14f);
            var hintCg = hintGo.GetComponent<CanvasGroup>();
            hintCg.alpha = 1f;
            hintCg.blocksRaycasts = false;

            var hintTxt = BootSetupCommon.CreateTmpChild(hintGo.transform, "Text", mainLabel, boldFont, 14.5f, inkColor, TextAlignmentOptions.MidlineLeft);
            hintTxt.characterSpacing = 12f;
            hintTxt.enableWordWrapping = false;
            hintTxt.rectTransform.anchorMin = new Vector2(0f, 0.44f);
            hintTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            hintTxt.rectTransform.offsetMin = Vector2.zero;
            hintTxt.rectTransform.offsetMax = Vector2.zero;
            mainTextOut = hintTxt;

            var subFont = regularFont != null ? regularFont : boldFont;
            var subColor = new Color(inkColor.r, inkColor.g, inkColor.b, 0.74f);
            var subTxt = BootSetupCommon.CreateTmpChild(hintGo.transform, "SubText", subLabel, subFont, 9.5f, subColor, TextAlignmentOptions.MidlineLeft);
            subTxt.characterSpacing = 14f;
            subTxt.enableWordWrapping = false;
            subTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            subTxt.rectTransform.anchorMax = new Vector2(1f, 0.48f);
            subTxt.rectTransform.offsetMin = Vector2.zero;
            subTxt.rectTransform.offsetMax = Vector2.zero;
            subTextOut = subTxt;

            var view = go.GetComponent<BootCornerFoldView>();
            var so = new SerializedObject(view);
            BootSetupCommon.AssignObject(so, "button", btn);
            BootSetupCommon.AssignObject(so, "foldScaler", scalerRt);
            BootSetupCommon.AssignObject(so, "dogEarGraphic", dogEar);
            BootSetupCommon.AssignObject(so, "hintLabelGroup", hintCg);
            BootSetupCommon.AssignObject(so, "hintLabelText", hintTxt);
            so.FindProperty("alwaysShowHint").boolValue = true;
            so.FindProperty("hoverScale").floatValue = 1.13f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        public static GameObject CreateHalftoneDecorDogEar(Transform parent, Color paperColor)
        {
            var go = new GameObject("BottomRightDecorFold", typeof(RectTransform), typeof(BootProportionalStageFitter));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Vector2 br = new Vector2(1f, 0f);
            rt.anchorMin = br;
            rt.anchorMax = br;
            rt.pivot = br;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(146f, 146f);
            go.GetComponent<BootProportionalStageFitter>().Configure(
                BootProportionalStageFitter.FitMode.CornerProportional,
                DefaultReferenceSize,
                0.70f,
                1.35f);

            var dogEarGo = new GameObject("DogEarGraphic", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootDogEarGraphic));
            dogEarGo.transform.SetParent(go.transform, false);
            var dogEar = dogEarGo.GetComponent<BootDogEarGraphic>();
            dogEar.Configure(
                BootDogEarGraphic.CornerPlacement.BottomRight,
                paperColor,
                DogEarHalftoneDot,
                true,
                0.69f,
                BootDogEarGraphic.RenderLayerMode.Combined);
            dogEar.raycastTarget = false;
            BootSetupCommon.StretchFull(dogEar.rectTransform);
            return go;
        }

        public static Image EnsureScrimImage(GameObject root, Color scrimColor)
        {
            var scrimImg = root.GetComponent<Image>();
            if (scrimImg == null) scrimImg = root.AddComponent<Image>();
            scrimImg.sprite = null;
            scrimImg.type = Image.Type.Simple;
            scrimImg.color = scrimColor;
            scrimImg.raycastTarget = true;
            return scrimImg;
        }

        public static void CreateCardChromeLayers(
            RectTransform cardRoot,
            PaperKitSprites kit,
            Color accentColor,
            out Image shadowImg,
            out Image bgImg,
            out Image outlineImg,
            out Image stripImg,
            out Image foldImg,
            float stripHeight = 4f,
            float foldSize = 18f)
        {
            BootSetupCommon.DestroyChildIfFound(cardRoot, "CardShadow");
            BootSetupCommon.DestroyChildIfFound(cardRoot, "CardBg");
            BootSetupCommon.DestroyChildIfFound(cardRoot, "CardOutline");
            BootSetupCommon.DestroyChildIfFound(cardRoot, "TopAccentStrip");
            BootSetupCommon.DestroyChildIfFound(cardRoot, "CornerFold");

            shadowImg = BootSetupCommon.CreateImageChild(cardRoot, "CardShadow", Color.white, kit.CardShadow);
            shadowImg.type = kit.CardShadow != null ? Image.Type.Sliced : Image.Type.Simple;
            shadowImg.raycastTarget = false;
            shadowImg.rectTransform.anchorMin = Vector2.zero;
            shadowImg.rectTransform.anchorMax = Vector2.one;
            shadowImg.rectTransform.offsetMin = new Vector2(-30f, -36f);
            shadowImg.rectTransform.offsetMax = new Vector2(30f, 22f);
            EnsureIgnoreLayout(shadowImg.gameObject);
            shadowImg.transform.SetSiblingIndex(0);

            bgImg = BootSetupCommon.CreateImageChild(cardRoot, "CardBg", CardPaper, kit.CardFill);
            bgImg.type = kit.CardFill != null ? Image.Type.Sliced : Image.Type.Simple;
            bgImg.raycastTarget = true;
            BootSetupCommon.StretchFull(bgImg.rectTransform);
            EnsureIgnoreLayout(bgImg.gameObject);
            bgImg.transform.SetSiblingIndex(1);

            outlineImg = BootSetupCommon.CreateImageChild(cardRoot, "CardOutline", InkLine, kit.CardOutline);
            outlineImg.type = kit.CardOutline != null ? Image.Type.Sliced : Image.Type.Simple;
            outlineImg.raycastTarget = false;
            BootSetupCommon.StretchFull(outlineImg.rectTransform);
            EnsureIgnoreLayout(outlineImg.gameObject);
            outlineImg.transform.SetSiblingIndex(2);

            // 全宽贴边主题顶条（左右仅微收 1px 以顺滑贴合 6px 纸角圆弧）
            stripImg = BootSetupCommon.CreateImageChild(cardRoot, "TopAccentStrip", accentColor, null);
            stripImg.raycastTarget = false;
            stripImg.rectTransform.anchorMin = new Vector2(0f, 1f);
            stripImg.rectTransform.anchorMax = new Vector2(1f, 1f);
            stripImg.rectTransform.pivot = new Vector2(0.5f, 1f);
            stripImg.rectTransform.offsetMin = new Vector2(1f, -stripHeight);
            stripImg.rectTransform.offsetMax = new Vector2(-1f, 0f);
            EnsureIgnoreLayout(stripImg.gameObject);
            stripImg.transform.SetSiblingIndex(3);

            // 紧贴右下 (0,0) 的 18x18 / 14x14 折纸微角（原图已烤制 #E6E2D6 + 折影，保持 Color.white）
            foldImg = BootSetupCommon.CreateImageChild(cardRoot, "CornerFold", Color.white, kit.CornerFoldSmall);
            foldImg.preserveAspect = true;
            foldImg.raycastTarget = false;
            foldImg.rectTransform.anchorMin = new Vector2(1f, 0f);
            foldImg.rectTransform.anchorMax = new Vector2(1f, 0f);
            foldImg.rectTransform.pivot = new Vector2(1f, 0f);
            foldImg.rectTransform.anchoredPosition = Vector2.zero;
            foldImg.rectTransform.sizeDelta = new Vector2(foldSize, foldSize);
            EnsureIgnoreLayout(foldImg.gameObject);
            foldImg.transform.SetSiblingIndex(4);
        }

        public static LayoutElement EnsureIgnoreLayout(GameObject go)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
            return le;
        }

        public static LetterpressModalViewRefs BindLetterpressModalRefs(
            GameObject host,
            Image scrimImg,
            RectTransform stageBox,
            BootProportionalStageFitter stageFitter,
            RectTransform cardRoot,
            Image shadowImg,
            Image bgImg,
            Image outlineImg,
            Image stripImg,
            Image foldImg)
        {
            var refs = host.GetComponent<LetterpressModalViewRefs>();
            if (refs == null) refs = host.AddComponent<LetterpressModalViewRefs>();

            var so = new SerializedObject(refs);
            BootSetupCommon.AssignObject(so, "scrimImage", scrimImg);
            BootSetupCommon.AssignObject(so, "stageBox", stageBox);
            BootSetupCommon.AssignObject(so, "stageFitter", stageFitter);
            BootSetupCommon.AssignObject(so, "cardRoot", cardRoot);
            BootSetupCommon.AssignObject(so, "cardShadowImage", shadowImg);
            BootSetupCommon.AssignObject(so, "cardBackgroundImage", bgImg);
            BootSetupCommon.AssignObject(so, "cardOutlineImage", outlineImg);
            BootSetupCommon.AssignObject(so, "topAccentStrip", stripImg);
            BootSetupCommon.AssignObject(so, "bottomRightCornerFold", foldImg);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(refs);
            return refs;
        }

        public static void AssignLetterpressTexts(LetterpressModalViewRefs refs, TMP_Text titleText, TMP_Text statusStampText)
        {
            if (refs == null) return;
            var so = new SerializedObject(refs);
            BootSetupCommon.AssignObject(so, "titleText", titleText);
            BootSetupCommon.AssignObject(so, "statusStampText", statusStampText);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(refs);
        }

        public static void StyleTmpText(
            TMP_Text tmp,
            TMP_FontAsset font,
            float size,
            Color color,
            TextAlignmentOptions align,
            bool wrap = false)
        {
            if (tmp == null) return;
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Normal;
            tmp.color = color;
            tmp.alignment = align;
            tmp.enableWordWrapping = wrap;
            tmp.raycastTarget = false;
        }

        /// <summary>
        /// 1:1 复刻 HTML .mech-slider：2px 锐利轨道 + 11 道 10px 标尺刻度 + 16px 带 2px #FAF8F2 纸白环旋钮。
        /// </summary>
        public static void StylePaperSlider(Transform sliderTr, PaperKitSprites kit, Color accentColor)
        {
            if (sliderTr == null) return;

            var slider = sliderTr.GetComponent<Slider>();
            if (slider != null)
            {
                slider.transition = Selectable.Transition.ColorTint;
                slider.colors = MakePaperControlColors(
                    Color.white,
                    new Color(1f, 0.96f, 0.96f, 1f),
                    new Color(0.90f, 0.85f, 0.85f, 1f),
                    new Color(1f, 0.96f, 0.88f, 1f));
            }

            // 程序化 10% 间隔 10px 垂直标尺刻度
            BootSetupCommon.DestroyChildIfFound(sliderTr, "RulerTicks");
            var ticksGo = new GameObject("RulerTicks", typeof(RectTransform), typeof(CanvasRenderer), typeof(PaperRulerSliderGraphic));
            ticksGo.transform.SetParent(sliderTr, false);
            ticksGo.layer = sliderTr.gameObject.layer;
            var ticksRt = ticksGo.GetComponent<RectTransform>();
            ticksRt.anchorMin = new Vector2(0f, 0.5f);
            ticksRt.anchorMax = new Vector2(1f, 0.5f);
            ticksRt.pivot = new Vector2(0.5f, 0.5f);
            ticksRt.anchoredPosition = Vector2.zero;
            ticksRt.sizeDelta = new Vector2(0f, 10f);
            var ruler = ticksGo.GetComponent<PaperRulerSliderGraphic>();
            ruler.Configure(11, 1.2f, 10f, InkFaint);
            ticksGo.transform.SetSiblingIndex(0);

            Transform bgTr = sliderTr.Find("Background");
            if (bgTr != null)
            {
                var bgRt = bgTr as RectTransform;
                if (bgRt != null)
                {
                    bgRt.anchorMin = new Vector2(0f, 0.5f);
                    bgRt.anchorMax = new Vector2(1f, 0.5f);
                    bgRt.pivot = new Vector2(0.5f, 0.5f);
                    bgRt.anchoredPosition = Vector2.zero;
                    bgRt.sizeDelta = new Vector2(0f, 2f);
                }
                var bgImg = bgTr.GetComponent<Image>();
                if (bgImg != null)
                {
                    bgImg.sprite = null;
                    bgImg.type = Image.Type.Simple;
                    bgImg.color = new Color(0.122f, 0.133f, 0.157f, 0.20f);
                }
                bgTr.SetSiblingIndex(1);
            }

            Transform fillAreaTr = sliderTr.Find("Fill Area");
            if (fillAreaTr != null)
            {
                var faRt = fillAreaTr as RectTransform;
                if (faRt != null)
                {
                    faRt.anchorMin = new Vector2(0f, 0.5f);
                    faRt.anchorMax = new Vector2(1f, 0.5f);
                    faRt.pivot = new Vector2(0.5f, 0.5f);
                    faRt.anchoredPosition = Vector2.zero;
                    faRt.sizeDelta = new Vector2(0f, 2f);
                }

                Transform fillTr = fillAreaTr.Find("Fill");
                if (fillTr != null)
                {
                    var fillRt = fillTr as RectTransform;
                    if (fillRt != null)
                    {
                        fillRt.sizeDelta = Vector2.zero;
                    }
                    var fillImg = fillTr.GetComponent<Image>();
                    if (fillImg != null)
                    {
                        fillImg.sprite = null;
                        fillImg.type = Image.Type.Simple;
                        fillImg.color = accentColor;
                    }
                }
                fillAreaTr.SetSiblingIndex(2);
            }

            Transform handleAreaTr = sliderTr.Find("Handle Slide Area");
            if (handleAreaTr != null)
            {
                var haRt = handleAreaTr as RectTransform;
                if (haRt != null)
                {
                    haRt.anchorMin = Vector2.zero;
                    haRt.anchorMax = Vector2.one;
                    haRt.anchoredPosition = Vector2.zero;
                    haRt.sizeDelta = Vector2.zero;
                }

                Transform handleTr = handleAreaTr.Find("Handle");
                if (handleTr != null)
                {
                    var hRt = handleTr as RectTransform;
                    if (hRt != null)
                    {
                        hRt.anchoredPosition = Vector2.zero;
                        // 64x64 纹理中 r_outer=24px (75%) -> 22x22 RectTransform 对应精确 16.5px 视觉旋钮且阴影零裁切
                        hRt.sizeDelta = new Vector2(22f, 22f);
                    }
                    var handleImg = handleTr.GetComponent<Image>();
                    if (handleImg != null)
                    {
                        handleImg.sprite = kit.SliderKnob;
                        handleImg.type = Image.Type.Simple;
                        handleImg.preserveAspect = true;
                        handleImg.color = accentColor;
                    }

                    BootSetupCommon.DestroyChildIfFound(handleTr, "KnobRing");
                    if (kit.SliderKnobRing != null)
                    {
                        Image ring = BootSetupCommon.CreateImageChild(handleTr, "KnobRing", Color.white, kit.SliderKnobRing);
                        ring.gameObject.layer = handleTr.gameObject.layer;
                        ring.type = Image.Type.Simple;
                        ring.preserveAspect = true;
                        ring.raycastTarget = false;
                        BootSetupCommon.StretchFull(ring.rectTransform);
                    }
                }
                handleAreaTr.SetAsLastSibling();
            }

            ApplyPaperFocusHighlight(sliderTr);
        }

        /// <summary>
        /// 兼容入口：保留既有签名供旧调用方及契约测试使用，内部转发至无框平推机械开关。
        /// </summary>
        public static void StylePaperToggle(Transform toggleTr, PaperKitSprites kit, TMP_FontAsset font, Color onColor)
        {
            StylePaperRockerToggle(toggleTr, kit, font, font, "开启", "关闭", true, null);
        }

        /// <summary>
        /// 1:1 复刻 HTML .flat-toggle：无框透明整行，右侧状态字 + 40x20 3px 圆角槽 + 14x14 平移方块滑块。
        /// showRowLabel = false 时不保留左侧行标题（用于触屏工具条紧凑模式）。
        /// </summary>
        public static PaperRockerToggleView StylePaperRockerToggle(
            Transform toggleTr,
            PaperKitSprites kit,
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            string onStateText,
            string offStateText,
            bool showRowLabel = true,
            string overrideRowLabel = null)
        {
            if (toggleTr == null) return null;

            var toggle = toggleTr.GetComponent<Toggle>();
            Image rootImg = toggle != null && toggle.targetGraphic is Image targetImg
                ? targetImg
                : toggleTr.GetComponent<Image>();
            if (rootImg == null) rootImg = toggleTr.gameObject.AddComponent<Image>();

            rootImg.sprite = null;
            rootImg.type = Image.Type.Simple;
            rootImg.color = new Color(1f, 1f, 1f, 0f);
            rootImg.raycastTarget = true;

            if (toggle != null)
            {
                toggle.targetGraphic = rootImg;
                toggle.transition = Selectable.Transition.None;
                // 关闭 UGUI 原生 Checkmark 淡显，由 PaperRockerToggleView 驱动机械滑块
                toggle.graphic = null;
            }

            // 清理旧版卡片外框和轨道残留
            BootSetupCommon.DestroyChildIfFound(toggleTr, "ToggleRowOutline");
            BootSetupCommon.DestroyChildIfFound(toggleTr, "ToggleTrackBase");
            BootSetupCommon.DestroyChildIfFound(toggleTr, "RockerRail");
            BootSetupCommon.DestroyChildIfFound(toggleTr, "RockerStateText");

            // 保留旧 Checkmark 节点并透明化（维持 Prefab 结构兼容）
            Transform checkmarkTr = toggleTr.Find("Checkmark");
            if (checkmarkTr != null)
            {
                BootSetupCommon.DestroyChildIfFound(checkmarkTr, "OnKnob");
                var cmImg = checkmarkTr.GetComponent<Image>();
                if (cmImg != null)
                {
                    cmImg.color = new Color(1f, 1f, 1f, 0f);
                    cmImg.raycastTarget = false;
                }
            }

            // 左侧行标签
            Transform labelTr = toggleTr.Find("Label");
            if (labelTr != null)
            {
                labelTr.gameObject.SetActive(showRowLabel);
                if (showRowLabel)
                {
                    var lblRt = labelTr as RectTransform;
                    if (lblRt != null)
                    {
                        lblRt.anchorMin = Vector2.zero;
                        lblRt.anchorMax = Vector2.one;
                        lblRt.offsetMin = Vector2.zero;
                        lblRt.offsetMax = new Vector2(-120f, 0f);
                    }
                    var labelTmp = labelTr.GetComponent<TMP_Text>();
                    if (labelTmp != null)
                    {
                        if (!string.IsNullOrEmpty(overrideRowLabel))
                        {
                            labelTmp.text = overrideRowLabel;
                        }
                        StyleTmpText(labelTmp, boldFont != null ? boldFont : regularFont, 14.5f, InkPrimary, TextAlignmentOptions.MidlineLeft, false);
                    }
                }
            }

            // 右侧状态文案 (13px Bold InkSecondary)
            TMP_Text stateTmp = BootSetupCommon.CreateTmpChild(
                toggleTr,
                "RockerStateText",
                toggle != null && toggle.isOn ? onStateText : offStateText,
                boldFont != null ? boldFont : regularFont,
                13f,
                InkSecondary,
                TextAlignmentOptions.MidlineRight);
            stateTmp.gameObject.layer = toggleTr.gameObject.layer;
            stateTmp.enableWordWrapping = false;
            var stateRt = stateTmp.rectTransform;
            stateRt.anchorMin = new Vector2(1f, 0.5f);
            stateRt.anchorMax = new Vector2(1f, 0.5f);
            stateRt.pivot = new Vector2(1f, 0.5f);
            stateRt.anchoredPosition = new Vector2(-50f, 0f);
            stateRt.sizeDelta = new Vector2(96f, 24f);

            // 右侧 40x20 矩形拨片槽 + 14x14 平移滑块
            var railGo = new GameObject("RockerRail", typeof(RectTransform));
            railGo.transform.SetParent(toggleTr, false);
            railGo.layer = toggleTr.gameObject.layer;
            var railRt = railGo.GetComponent<RectTransform>();
            railRt.anchorMin = new Vector2(1f, 0.5f);
            railRt.anchorMax = new Vector2(1f, 0.5f);
            railRt.pivot = new Vector2(1f, 0.5f);
            railRt.anchoredPosition = Vector2.zero;
            railRt.sizeDelta = new Vector2(40f, 20f);

            Image railFill = BootSetupCommon.CreateImageChild(railRt, "RailFill", ToggleOffTrack, kit.ToggleTrack);
            railFill.gameObject.layer = toggleTr.gameObject.layer;
            railFill.type = kit.ToggleTrack != null ? Image.Type.Sliced : Image.Type.Simple;
            railFill.raycastTarget = false;
            BootSetupCommon.StretchFull(railFill.rectTransform);

            Image railBorder = BootSetupCommon.CreateImageChild(railRt, "RailBorder", InkFaint, kit.ToggleOutline);
            railBorder.gameObject.layer = toggleTr.gameObject.layer;
            railBorder.type = kit.ToggleOutline != null ? Image.Type.Sliced : Image.Type.Simple;
            railBorder.raycastTarget = false;
            BootSetupCommon.StretchFull(railBorder.rectTransform);

            Image pegImg = BootSetupCommon.CreateImageChild(railRt, "Peg", InkMuted, kit.TogglePeg);
            pegImg.gameObject.layer = toggleTr.gameObject.layer;
            pegImg.type = Image.Type.Simple;
            pegImg.preserveAspect = true;
            pegImg.raycastTarget = false;
            CenterRect(pegImg.rectTransform, new Vector2(-10f, 0f), new Vector2(14f, 14f));

            var rocker = toggleTr.GetComponent<PaperRockerToggleView>();
            if (rocker == null) rocker = toggleTr.gameObject.AddComponent<PaperRockerToggleView>();
            var so = new SerializedObject(rocker);
            BootSetupCommon.AssignObject(so, "toggle", toggle);
            BootSetupCommon.AssignObject(so, "railFillImage", railFill);
            BootSetupCommon.AssignObject(so, "railBorderImage", railBorder);
            BootSetupCommon.AssignObject(so, "pegRect", pegImg.rectTransform);
            BootSetupCommon.AssignObject(so, "pegImage", pegImg);
            BootSetupCommon.AssignObject(so, "stateText", stateTmp);
            so.FindProperty("onText").stringValue = onStateText ?? string.Empty;
            so.FindProperty("offText").stringValue = offStateText ?? string.Empty;
            so.FindProperty("pegOffX").floatValue = -10f;
            so.FindProperty("pegOnX").floatValue = 10f;
            so.FindProperty("offRailColor").colorValue = KeycapPaper;
            so.FindProperty("onRailColor").colorValue = new Color(0.898f, 0.604f, 0.071f, 0.22f);
            so.FindProperty("offBorderColor").colorValue = InkFaint;
            so.FindProperty("onBorderColor").colorValue = AmberDeep;
            so.FindProperty("offPegColor").colorValue = InkMuted;
            so.FindProperty("onPegColor").colorValue = AmberDeep;
            so.ApplyModifiedPropertiesWithoutUndo();
            rocker.RefreshImmediate();
            EditorUtility.SetDirty(rocker);

            ApplyPaperFocusHighlight(toggleTr);
            return rocker;
        }

        public static void StylePaperDropdown(
            Transform dropdownTr,
            PaperKitSprites kit,
            TMP_FontAsset regularFont,
            TMP_FontAsset boldFont)
        {
            if (dropdownTr == null) return;

            var dropdown = dropdownTr.GetComponent<TMP_Dropdown>();
            var rootImg = dropdownTr.GetComponent<Image>();
            if (rootImg != null)
            {
                rootImg.sprite = kit.SelectBg;
                rootImg.type = kit.SelectBg != null ? Image.Type.Sliced : Image.Type.Simple;
                rootImg.color = Color.white;
                rootImg.raycastTarget = true;
            }

            if (dropdown != null)
            {
                dropdown.transition = Selectable.Transition.ColorTint;
                dropdown.colors = MakePaperControlColors(
                    Color.white,
                    new Color(1f, 0.992f, 0.973f, 1f),
                    new Color(0.95f, 0.93f, 0.89f, 1f),
                    new Color(1f, 0.96f, 0.86f, 1f));
            }

            Transform captionTr = dropdownTr.Find("Label");
            if (captionTr != null)
            {
                var capRt = captionTr as RectTransform;
                if (capRt != null)
                {
                    capRt.anchorMin = Vector2.zero;
                    capRt.anchorMax = Vector2.one;
                    capRt.offsetMin = new Vector2(11f, 2f);
                    capRt.offsetMax = new Vector2(-28f, -2f);
                }
                var capTmp = captionTr.GetComponent<TMP_Text>();
                StyleTmpText(capTmp, boldFont != null ? boldFont : regularFont, 13f, InkPrimary, TextAlignmentOptions.MidlineLeft, false);
                if (capTmp != null) capTmp.overflowMode = TextOverflowModes.Ellipsis;
            }

            Transform arrowTr = dropdownTr.Find("Arrow");
            if (arrowTr != null)
            {
                var arrowRt = arrowTr as RectTransform;
                if (arrowRt != null)
                {
                    arrowRt.anchorMin = new Vector2(1f, 0.5f);
                    arrowRt.anchorMax = new Vector2(1f, 0.5f);
                    arrowRt.pivot = new Vector2(0.5f, 0.5f);
                    arrowRt.anchoredPosition = new Vector2(-14f, 0f);
                    arrowRt.sizeDelta = new Vector2(12f, 12f);
                }
                var arrowImg = arrowTr.GetComponent<Image>();
                if (arrowImg != null)
                {
                    arrowImg.sprite = kit.SelectArrow;
                    arrowImg.type = Image.Type.Simple;
                    arrowImg.preserveAspect = true;
                    arrowImg.color = InkMuted;
                    arrowImg.raycastTarget = false;
                }
            }

            Transform templateTr = dropdownTr.Find("Template");
            if (templateTr != null)
            {
                var tplRt = templateTr as RectTransform;
                if (tplRt != null)
                {
                    tplRt.anchorMin = new Vector2(0f, 0f);
                    tplRt.anchorMax = new Vector2(1f, 0f);
                    tplRt.pivot = new Vector2(0.5f, 1f);
                    tplRt.anchoredPosition = new Vector2(0f, -4f);
                    tplRt.sizeDelta = new Vector2(0f, 184f);
                }

                var tplImg = templateTr.GetComponent<Image>();
                if (tplImg != null)
                {
                    tplImg.sprite = kit.SelectBg;
                    tplImg.type = kit.SelectBg != null ? Image.Type.Sliced : Image.Type.Simple;
                    tplImg.color = Color.white;
                }

                Transform viewportTr = templateTr.Find("Viewport");
                if (viewportTr != null)
                {
                    var vpRt = viewportTr as RectTransform;
                    if (vpRt != null)
                    {
                        vpRt.anchorMin = Vector2.zero;
                        vpRt.anchorMax = Vector2.one;
                        vpRt.offsetMin = new Vector2(4f, 4f);
                        vpRt.offsetMax = new Vector2(-12f, -4f);
                    }

                    Transform contentTr = viewportTr.Find("Content");
                    if (contentTr != null)
                    {
                        var contentRt = contentTr as RectTransform;
                        if (contentRt != null)
                        {
                            // Content 高 56、Item 居中高 40 -> 上下精确留白各 8px（契合 DropdownTemplatePaddingTests）
                            contentRt.anchorMin = new Vector2(0f, 1f);
                            contentRt.anchorMax = new Vector2(1f, 1f);
                            contentRt.pivot = new Vector2(0.5f, 1f);
                            contentRt.anchoredPosition = Vector2.zero;
                            contentRt.sizeDelta = new Vector2(0f, 56f);
                            contentRt.localScale = Vector3.one;
                        }
                    }

                    Transform itemTr = viewportTr.Find("Content/Item");
                    if (itemTr != null)
                    {
                        var itemRt = itemTr as RectTransform;
                        if (itemRt != null)
                        {
                            itemRt.anchorMin = new Vector2(0f, 0.5f);
                            itemRt.anchorMax = new Vector2(1f, 0.5f);
                            itemRt.pivot = new Vector2(0.5f, 0.5f);
                            itemRt.anchoredPosition = Vector2.zero;
                            itemRt.sizeDelta = new Vector2(0f, 40f);
                            itemRt.localScale = Vector3.one;
                        }

                        var itemToggle = itemTr.GetComponent<Toggle>();
                        if (itemToggle != null)
                        {
                            itemToggle.colors = MakePaperControlColors(
                                new Color(1f, 1f, 1f, 0f),
                                new Color(0.898f, 0.604f, 0.071f, 0.14f),
                                new Color(0.898f, 0.604f, 0.071f, 0.24f),
                                new Color(0.898f, 0.604f, 0.071f, 0.18f));
                        }

                        Transform itemBgTr = itemTr.Find("Item Background");
                        if (itemBgTr != null)
                        {
                            var itemBgRt = itemBgTr as RectTransform;
                            if (itemBgRt != null)
                            {
                                itemBgRt.anchorMin = Vector2.zero;
                                itemBgRt.anchorMax = Vector2.one;
                                itemBgRt.offsetMin = new Vector2(2f, 2f);
                                itemBgRt.offsetMax = new Vector2(-2f, -2f);
                            }
                            var itemBgImg = itemBgTr.GetComponent<Image>();
                            if (itemBgImg != null)
                            {
                                // 使用 48x48 CardSmFill (border=6,6,6,6) 彻底消除 9-Slice 溢出
                                itemBgImg.sprite = kit.CardSmFill;
                                itemBgImg.type = kit.CardSmFill != null ? Image.Type.Sliced : Image.Type.Simple;
                                itemBgImg.color = Color.white;
                            }
                        }

                        Transform itemCmTr = itemTr.Find("Item Checkmark");
                        if (itemCmTr != null)
                        {
                            var cmRt = itemCmTr as RectTransform;
                            if (cmRt != null)
                            {
                                cmRt.anchorMin = new Vector2(0f, 0.5f);
                                cmRt.anchorMax = new Vector2(0f, 0.5f);
                                cmRt.pivot = new Vector2(0.5f, 0.5f);
                                cmRt.anchoredPosition = new Vector2(10f, 0f);
                                cmRt.sizeDelta = new Vector2(6f, 6f);
                            }
                            var cmImg = itemCmTr.GetComponent<Image>();
                            if (cmImg != null)
                            {
                                cmImg.sprite = kit.SliderKnob;
                                cmImg.type = Image.Type.Simple;
                                cmImg.preserveAspect = true;
                                cmImg.color = AmberDeep;
                            }
                        }

                        Transform itemLblTr = itemTr.Find("Item Label");
                        if (itemLblTr != null)
                        {
                            var ilRt = itemLblTr as RectTransform;
                            if (ilRt != null)
                            {
                                ilRt.anchorMin = Vector2.zero;
                                ilRt.anchorMax = Vector2.one;
                                ilRt.offsetMin = new Vector2(20f, 2f);
                                ilRt.offsetMax = new Vector2(-8f, -2f);
                            }
                            var ilTmp = itemLblTr.GetComponent<TMP_Text>();
                            StyleTmpText(ilTmp, boldFont != null ? boldFont : regularFont, 12.5f, InkPrimary, TextAlignmentOptions.MidlineLeft, false);
                        }
                    }
                }

                // 8px 滚动条不使用 Sliced 贴图，零 9-Slice 溢出
                Transform scrollbarTr = templateTr.Find("Scrollbar");
                if (scrollbarTr != null)
                {
                    var sbRt = scrollbarTr as RectTransform;
                    if (sbRt != null)
                    {
                        sbRt.anchorMin = new Vector2(1f, 0f);
                        sbRt.anchorMax = Vector2.one;
                        sbRt.pivot = new Vector2(1f, 0.5f);
                        sbRt.anchoredPosition = new Vector2(-3f, 0f);
                        sbRt.sizeDelta = new Vector2(6f, -8f);
                    }
                    var sbImg = scrollbarTr.GetComponent<Image>();
                    if (sbImg != null)
                    {
                        sbImg.sprite = null;
                        sbImg.type = Image.Type.Simple;
                        sbImg.color = new Color(0.122f, 0.133f, 0.157f, 0.08f);
                    }
                    Transform sbHandleTr = scrollbarTr.Find("Sliding Area/Handle");
                    if (sbHandleTr != null)
                    {
                        var sbHandleImg = sbHandleTr.GetComponent<Image>();
                        if (sbHandleImg != null)
                        {
                            sbHandleImg.sprite = null;
                            sbHandleImg.type = Image.Type.Simple;
                            sbHandleImg.color = new Color(0.122f, 0.133f, 0.157f, 0.32f);
                        }
                    }
                }

                templateTr.gameObject.SetActive(false);
            }

            ApplyPaperFocusHighlight(dropdownTr);
        }

        public static readonly string[] PaintDifficultyOptions = { "轻松 0.2 秒", "简单 0.5 秒", "正常 1 秒", "困难 强制连通" };
        public static readonly string[] CoinDifficultyOptions = { "轻松 每次 4 枚", "简单 每次 3 枚", "困难 每次 2 枚" };
        public static readonly string[] HealthDifficultyOptions = { "轻松 9", "简单 6", "正常 3", "困难3（双倍障碍物伤害）" };
        public static readonly string[] AiDifficultyOptions = { "简单", "普通", "困难" };

        /// <summary>
        /// 创建一个完整装配并样式化的纸艺 TMP_Dropdown（含 8px 上下留白与 40px 选项行高，满足 DropdownTemplatePaddingTests）。
        /// </summary>
        public static TMP_Dropdown CreatePaperDropdown(
            Transform parent,
            string name,
            PaperKitSprites kit,
            TMP_FontAsset regularFont,
            TMP_FontAsset boldFont,
            string[] options,
            int defaultValue,
            float fontSize = 13f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(TMP_Dropdown), typeof(UIFocusHighlight));
            go.transform.SetParent(parent, false);
            var rootImg = go.GetComponent<Image>();
            var dropdown = go.GetComponent<TMP_Dropdown>();

            // Caption Label
            TMP_Text captionTmp = BootSetupCommon.CreateTmpChild(go.transform, "Label", string.Empty, boldFont != null ? boldFont : regularFont, fontSize, InkPrimary, TextAlignmentOptions.MidlineLeft);

            // Arrow
            Image arrowImg = BootSetupCommon.CreateImageChild(go.transform, "Arrow", InkMuted, kit.SelectArrow);
            arrowImg.raycastTarget = false;

            // Template
            var tplGo = new GameObject("Template", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ScrollRect));
            tplGo.transform.SetParent(go.transform, false);
            var tplRt = tplGo.GetComponent<RectTransform>();
            var scrollRect = tplGo.GetComponent<ScrollRect>();

            // Viewport
            var vpGo = new GameObject("Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
            vpGo.transform.SetParent(tplGo.transform, false);
            var vpRt = vpGo.GetComponent<RectTransform>();
            var vpImg = vpGo.GetComponent<Image>();
            vpImg.color = Color.white;
            vpImg.raycastTarget = true;
            vpGo.GetComponent<Mask>().showMaskGraphic = false;

            // Content
            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(vpGo.transform, false);
            var contentRt = contentGo.GetComponent<RectTransform>();

            // Item
            var itemGo = new GameObject("Item", typeof(RectTransform), typeof(Toggle));
            itemGo.transform.SetParent(contentGo.transform, false);
            var itemToggle = itemGo.GetComponent<Toggle>();
            itemToggle.isOn = true;
            itemToggle.transition = Selectable.Transition.ColorTint;

            Image itemBgImg = BootSetupCommon.CreateImageChild(itemGo.transform, "Item Background", Color.white, kit.CardSmFill);
            itemBgImg.raycastTarget = true;
            BootSetupCommon.StretchFull(itemBgImg.rectTransform);

            Image itemCmImg = BootSetupCommon.CreateImageChild(itemGo.transform, "Item Checkmark", AmberDeep, kit.SliderKnob);
            itemCmImg.raycastTarget = false;

            TMP_Text itemLblTmp = BootSetupCommon.CreateTmpChild(itemGo.transform, "Item Label", string.Empty, boldFont != null ? boldFont : regularFont, 12.5f, InkPrimary, TextAlignmentOptions.MidlineLeft);

            itemToggle.targetGraphic = itemBgImg;
            itemToggle.graphic = itemCmImg;

            // Scrollbar
            var sbGo = new GameObject("Scrollbar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Scrollbar));
            sbGo.transform.SetParent(tplGo.transform, false);
            var scrollbar = sbGo.GetComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;

            var slidingAreaGo = new GameObject("Sliding Area", typeof(RectTransform));
            slidingAreaGo.transform.SetParent(sbGo.transform, false);
            BootSetupCommon.StretchFull(slidingAreaGo.GetComponent<RectTransform>());

            Image sbHandleImg = BootSetupCommon.CreateImageChild(slidingAreaGo.transform, "Handle", InkMuted, null);
            sbHandleImg.raycastTarget = true;
            BootSetupCommon.StretchFull(sbHandleImg.rectTransform);
            scrollbar.handleRect = sbHandleImg.rectTransform;
            scrollbar.targetGraphic = sbHandleImg;
            scrollbar.size = 0.2f;

            scrollRect.content = contentRt;
            scrollRect.viewport = vpRt;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.elasticity = 0.1f;
            scrollRect.inertia = true;
            scrollRect.decelerationRate = 0.135f;
            scrollRect.scrollSensitivity = 20f;
            scrollRect.verticalScrollbar = scrollbar;
            scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            scrollRect.verticalScrollbarSpacing = -3f;

            dropdown.targetGraphic = rootImg;
            dropdown.template = tplRt;
            dropdown.captionText = captionTmp;
            dropdown.itemText = itemLblTmp;

            dropdown.options.Clear();
            if (options != null)
            {
                for (int i = 0; i < options.Length; i++)
                {
                    dropdown.options.Add(new TMP_Dropdown.OptionData(options[i]));
                }
            }
            int clamped = dropdown.options.Count > 0 ? Mathf.Clamp(defaultValue, 0, dropdown.options.Count - 1) : 0;
            dropdown.SetValueWithoutNotify(clamped);
            dropdown.RefreshShownValue();

            StylePaperDropdown(go.transform, kit, regularFont, boldFont);
            if (Mathf.Abs(fontSize - 13f) > 0.01f)
            {
                captionTmp.fontSize = fontSize;
                itemLblTmp.fontSize = Mathf.Min(12.5f, fontSize);
            }
            tplGo.SetActive(false);
            SetLayerRecursive(go, parent.gameObject.layer);
            return dropdown;
        }

        public static void StylePaperHexButton(Transform btnTr, PaperKitSprites kit, TMP_FontAsset boldFont, Color bgColor, Color txtColor)
        {
            StyleHexButton(btnTr, kit, boldFont, bgColor, txtColor);
        }

        /// <summary>
        /// 兼容旧 5 参数签名：自动按主色识别朱红/钴蓝并解析已有文本为双语六边形按钮。
        /// </summary>
        public static void StyleHexButton(Transform btnTr, PaperKitSprites kit, TMP_FontAsset boldFont, Color bgColor, Color txtColor)
        {
            if (btnTr == null) return;
            bool isBlue = bgColor.b > bgColor.r + 0.2f;
            TMP_Text existing = btnTr.GetComponentInChildren<TMP_Text>(true);
            string raw = existing != null ? existing.text : string.Empty;
            string zh = raw;
            string en = string.Empty;
            int sep = raw.IndexOf('·');
            if (sep > 0)
            {
                zh = raw.Substring(0, sep).Trim();
                en = raw.Substring(sep + 1).Trim();
            }
            var rt = btnTr as RectTransform;
            bool isSmall = rt != null && rt.sizeDelta.y > 1f && rt.sizeDelta.y <= 44f;
            StyleHexButton(btnTr, kit, boldFont, boldFont, zh, en, isBlue, isSmall);
        }

        /// <summary>
        /// 1:1 复刻 HTML .btn-hex-red / .btn-hex-blue：
        /// 118° 斜向棱面渐变 + 双段中英文排版 + 悬停微抬/放大/420ms 斜向扫光 + 禁用降透明。
        /// 原地保留既有 Label 节点为 ZhLabel（维护 fileID 与所有运行态字段引用）。
        /// </summary>
        public static PaperHexButtonFxView StyleHexButton(
            Transform btnTr,
            PaperKitSprites kit,
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            string zhText,
            string enText,
            bool isBlue,
            bool isSmall = false)
        {
            if (btnTr == null) return null;

            // 先救出既有主标签，防止幂等重建时销毁 serialized Label 引用
            TMP_Text existingLabel = FindPrimaryHexLabel(btnTr);
            if (existingLabel != null && existingLabel.transform.parent != btnTr)
            {
                existingLabel.transform.SetParent(btnTr, false);
            }
            BootSetupCommon.DestroyChildIfFound(btnTr, "VisualRoot");

            var rootImg = btnTr.GetComponent<Image>();
            if (rootImg == null) rootImg = btnTr.gameObject.AddComponent<Image>();
            rootImg.sprite = null;
            rootImg.type = Image.Type.Simple;
            rootImg.color = new Color(1f, 1f, 1f, 0f);
            rootImg.raycastTarget = true;

            var btn = btnTr.GetComponent<Button>();
            if (btn != null)
            {
                btn.targetGraphic = rootImg;
                btn.transition = Selectable.Transition.None;
            }

            var cg = btnTr.GetComponent<CanvasGroup>();
            if (cg == null) cg = btnTr.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 1f;

            var visualGo = new GameObject("VisualRoot", typeof(RectTransform));
            visualGo.transform.SetParent(btnTr, false);
            visualGo.layer = btnTr.gameObject.layer;
            var visualRt = visualGo.GetComponent<RectTransform>();
            BootSetupCommon.StretchFull(visualRt);

            Sprite hexSprite = isBlue
                ? (kit.HexBlue != null ? kit.HexBlue : kit.HexButton)
                : (kit.HexRed != null ? kit.HexRed : kit.HexButton);
            Color hexTint = (isBlue && kit.HexBlue != null) || (!isBlue && kit.HexRed != null)
                ? Color.white
                : (isBlue ? Cobalt : Vermilion);

            Image hexBg = BootSetupCommon.CreateImageChild(visualRt, "HexBg", hexTint, hexSprite);
            hexBg.gameObject.layer = btnTr.gameObject.layer;
            hexBg.type = hexSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            hexBg.raycastTarget = false;
            BootSetupCommon.StretchFull(hexBg.rectTransform);

            // 斜向扫光层（RectMask2D 裁剪）
            var sheenClipGo = new GameObject("SheenClip", typeof(RectTransform), typeof(RectMask2D));
            sheenClipGo.transform.SetParent(visualRt, false);
            sheenClipGo.layer = btnTr.gameObject.layer;
            var sheenClipRt = sheenClipGo.GetComponent<RectTransform>();
            BootSetupCommon.StretchFull(sheenClipRt);
            sheenClipRt.offsetMin = new Vector2(14f, 0f);
            sheenClipRt.offsetMax = new Vector2(-14f, 0f);

            Image sheenImg = BootSetupCommon.CreateImageChild(sheenClipRt, "Sheen", Color.white, kit.HexSheen);
            sheenImg.gameObject.layer = btnTr.gameObject.layer;
            sheenImg.type = Image.Type.Simple;
            sheenImg.raycastTarget = false;
            CenterRect(sheenImg.rectTransform, Vector2.zero, new Vector2(108f, 96f));
            sheenImg.gameObject.SetActive(false);

            // 双段中英文居中排布
            var contentGo = new GameObject("ContentRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            contentGo.transform.SetParent(visualRt, false);
            contentGo.layer = btnTr.gameObject.layer;
            var contentRt = contentGo.GetComponent<RectTransform>();
            BootSetupCommon.StretchFull(contentRt);
            contentRt.offsetMin = new Vector2(isSmall ? 18f : 24f, 0f);
            contentRt.offsetMax = new Vector2(isSmall ? -18f : -24f, 0f);

            var hlg = contentGo.GetComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = isSmall ? 8f : 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            if (existingLabel == null)
            {
                existingLabel = BootSetupCommon.CreateTmpChild(contentRt, "Label", zhText ?? string.Empty, boldFont, isSmall ? 15f : 16f, InkOnAccent, TextAlignmentOptions.Center);
            }
            else
            {
                existingLabel.transform.SetParent(contentRt, false);
                existingLabel.text = zhText ?? string.Empty;
            }
            existingLabel.gameObject.layer = btnTr.gameObject.layer;
            var oldZhFitter = existingLabel.GetComponent<ContentSizeFitter>();
            if (oldZhFitter != null) Object.DestroyImmediate(oldZhFitter);
            CenterRect(existingLabel.rectTransform, Vector2.zero, Vector2.zero);
            StyleTmpText(existingLabel, boldFont, isSmall ? 15f : 16f, InkOnAccent, TextAlignmentOptions.Center, false);
            existingLabel.characterSpacing = 12f;
            existingLabel.overflowMode = TextOverflowModes.Overflow;

            TMP_Text enTmp = BootSetupCommon.CreateTmpChild(
                contentRt,
                "EnLabel",
                enText ?? string.Empty,
                regularFont != null ? regularFont : boldFont,
                9.5f,
                new Color(InkOnAccent.r, InkOnAccent.g, InkOnAccent.b, 0.78f),
                TextAlignmentOptions.Center);
            enTmp.gameObject.layer = btnTr.gameObject.layer;
            CenterRect(enTmp.rectTransform, Vector2.zero, Vector2.zero);
            enTmp.enableWordWrapping = false;
            enTmp.characterSpacing = 18f;
            enTmp.overflowMode = TextOverflowModes.Overflow;
            enTmp.gameObject.SetActive(!string.IsNullOrEmpty(enText));

            var fx = btnTr.GetComponent<PaperHexButtonFxView>();
            if (fx == null) fx = btnTr.gameObject.AddComponent<PaperHexButtonFxView>();
            var so = new SerializedObject(fx);
            BootSetupCommon.AssignObject(so, "selectable", btn);
            BootSetupCommon.AssignObject(so, "visualRoot", visualRt);
            BootSetupCommon.AssignObject(so, "sheenRect", sheenImg.rectTransform);
            BootSetupCommon.AssignObject(so, "canvasGroup", cg);
            BootSetupCommon.AssignObject(so, "zhLabel", existingLabel);
            BootSetupCommon.AssignObject(so, "enLabel", enTmp);
            BootSetupCommon.AssignObject(so, "contentRowRect", contentRt);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(fx);

            ApplyPaperFocusHighlight(btnTr);
            return fx;
        }

        private static TMP_Text FindPrimaryHexLabel(Transform btnTr)
        {
            TMP_Text[] all = btnTr.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name != "EnLabel")
                {
                    return all[i];
                }
            }
            return all.Length > 0 ? all[0] : null;
        }

        public static void StylePaperGhostButton(Transform btnTr, TMP_FontAsset font, Color txtColor)
        {
            StyleGhostButton(btnTr, font, txtColor);
        }

        /// <summary>
        /// 1:1 复刻 HTML .lp-cancel-btn / .pager-link / 无框文字操作钮：
        /// 背景完全透明（零灰盒子），悬停通过按钮文字变色反馈。
        /// </summary>
        public static void StyleGhostButton(
            Transform btnTr,
            TMP_FontAsset font,
            Color txtColor,
            Color? hoverTxtColor = null,
            float fontSize = 14f,
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            if (btnTr == null) return;

            // 若按钮此前曾挂过六边形 VisualRoot，先救出主标签并清理
            TMP_Text label = FindPrimaryHexLabel(btnTr);
            if (label != null && label.transform.parent != btnTr)
            {
                label.transform.SetParent(btnTr, false);
            }
            BootSetupCommon.DestroyChildIfFound(btnTr, "VisualRoot");
            BootSetupCommon.DestroyChildIfFound(btnTr, "RowOutline");
            var oldFx = btnTr.GetComponent<PaperHexButtonFxView>();
            if (oldFx != null) Object.DestroyImmediate(oldFx);

            var img = btnTr.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = null;
                img.type = Image.Type.Simple;
                img.color = new Color(1f, 1f, 1f, 0f);
                img.raycastTarget = true;
            }

            if (label != null)
            {
                BootSetupCommon.StretchFull(label.rectTransform);
                StyleTmpText(label, font, fontSize, Color.white, align, false);
                label.characterSpacing = 6f;
            }

            var btn = btnTr.GetComponent<Button>();
            if (btn != null)
            {
                Color hoverCol = hoverTxtColor ?? InkPrimary;
                Color pressCol = new Color(hoverCol.r, hoverCol.g, hoverCol.b, Mathf.Max(0.75f, hoverCol.a));
                Color disabledCol = new Color(txtColor.r, txtColor.g, txtColor.b, 0.30f);

                if (label != null)
                {
                    btn.targetGraphic = label;
                    btn.transition = Selectable.Transition.ColorTint;
                    btn.colors = new ColorBlock
                    {
                        normalColor = txtColor,
                        highlightedColor = hoverCol,
                        pressedColor = pressCol,
                        selectedColor = hoverCol,
                        disabledColor = disabledCol,
                        colorMultiplier = 1f,
                        fadeDuration = 0.08f
                    };
                }
                else
                {
                    btn.transition = Selectable.Transition.None;
                }
            }

            ApplyPaperFocusHighlight(btnTr);
        }

        public static void StylePaperSecondaryButton(Transform btnTr, PaperKitSprites kit, TMP_FontAsset font, Color bgColor, Color txtColor)
        {
            StylePaperRowButton(btnTr, kit, font, bgColor, txtColor);
        }

        /// <summary>
        /// 1:1 复刻 HTML .lp-action-btn / .sp-float-btn：使用 48x48 CardSmFill/CardSmOutline (border=6,6,6,6)，零 9-Slice 溢出。
        /// </summary>
        public static void StylePaperRowButton(
            Transform btnTr,
            PaperKitSprites kit,
            TMP_FontAsset font,
            Color bgColor,
            Color txtColor,
            float fontSize = 14.5f,
            Color? hoverBgColor = null)
        {
            if (btnTr == null) return;

            var img = btnTr.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = kit.CardSmFill != null ? kit.CardSmFill : kit.CardFill;
                img.type = img.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
                img.color = bgColor;
                img.raycastTarget = true;
            }

            BootSetupCommon.DestroyChildIfFound(btnTr, "RowOutline");
            Sprite outlineSprite = kit.CardSmOutline != null ? kit.CardSmOutline : kit.CardOutline;
            var outline = BootSetupCommon.CreateImageChild(btnTr, "RowOutline", new Color(0.122f, 0.133f, 0.157f, 0.15f), outlineSprite);
            outline.gameObject.layer = btnTr.gameObject.layer;
            outline.type = outlineSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            outline.raycastTarget = false;
            BootSetupCommon.StretchFull(outline.rectTransform);
            outline.transform.SetAsFirstSibling();

            var btn = btnTr.GetComponent<Button>();
            if (btn != null)
            {
                btn.targetGraphic = img;
                btn.transition = Selectable.Transition.ColorTint;
                Color hBg = hoverBgColor ?? new Color(1f, 0.992f, 0.973f, 1f);
                btn.colors = MakePaperControlColors(
                    Color.white,
                    hBg,
                    new Color(0.92f, 0.90f, 0.86f, 1f),
                    new Color(1f, 0.97f, 0.90f, 1f));
            }

            var label = btnTr.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = new Vector2(12f, 0f);
                label.rectTransform.offsetMax = new Vector2(-12f, 0f);
                StyleTmpText(label, font, fontSize, txtColor, TextAlignmentOptions.Center, false);
                label.characterSpacing = 6f;
            }

            ApplyPaperFocusHighlight(btnTr);
        }

        public static Image StylePaperKeycapRow(Transform btnTr, PaperKitSprites kit, TMP_FontAsset font, out TMP_Text labelOut)
        {
            labelOut = null;
            if (btnTr == null) return null;

            var bgImg = btnTr.GetComponent<Image>();
            if (bgImg != null)
            {
                bgImg.sprite = kit.KeycapFill;
                bgImg.type = kit.KeycapFill != null ? Image.Type.Sliced : Image.Type.Simple;
                bgImg.color = KeycapPaper;
                bgImg.raycastTarget = true;
            }

            var btn = btnTr.GetComponent<Button>();
            if (btn != null)
            {
                btn.transition = Selectable.Transition.ColorTint;
                btn.colors = MakePaperControlColors(
                    Color.white,
                    new Color(0.96f, 0.95f, 0.92f, 1f),
                    new Color(0.90f, 0.88f, 0.84f, 1f),
                    new Color(1f, 0.96f, 0.86f, 1f));
            }

            labelOut = btnTr.GetComponentInChildren<TMP_Text>(true);
            if (labelOut != null)
            {
                labelOut.rectTransform.anchorMin = Vector2.zero;
                labelOut.rectTransform.anchorMax = Vector2.one;
                labelOut.rectTransform.offsetMin = new Vector2(16f, 2f);
                labelOut.rectTransform.offsetMax = new Vector2(-16f, -2f);
                StyleTmpText(labelOut, font, 14f, InkPrimary, TextAlignmentOptions.MidlineLeft, false);
            }

            ApplyPaperFocusHighlight(btnTr);
            return bgImg;
        }

        /// <summary>
        /// 1px 锐利活版分割细线（彻底消除 8px 模糊粗线）。
        /// </summary>
        public static Image CreateDivider(Transform parent, string name, PaperKitSprites kit, Vector2 anchoredPos, float width, Color? customColor = null)
        {
            BootSetupCommon.DestroyChildIfFound(parent, name);
            var line = BootSetupCommon.CreateImageChild(parent, name, customColor ?? InkLine, null);
            line.gameObject.layer = parent.gameObject.layer;
            line.type = Image.Type.Simple;
            line.raycastTarget = false;
            CenterRect(line.rectTransform, anchoredPos, new Vector2(width, 1f));
            return line;
        }

        /// <summary>
        /// 供 VerticalLayoutGroup 使用的 1px 满宽分割细线。
        /// </summary>
        public static Image CreateLayoutDivider(Transform parent, string name, Color? customColor = null)
        {
            BootSetupCommon.DestroyChildIfFound(parent, name);
            var line = BootSetupCommon.CreateImageChild(parent, name, customColor ?? InkLine, null);
            line.gameObject.layer = parent.gameObject.layer;
            line.type = Image.Type.Simple;
            line.raycastTarget = false;
            var le = line.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 1f;
            le.preferredHeight = 1f;
            le.flexibleWidth = 1f;
            return line;
        }

        public static void CenterRect(RectTransform rt, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            if (rt == null) return;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            rt.localScale = Vector3.one;
        }

        public static void ApplyPaperFocusHighlight(Transform tr)
        {
            if (tr == null) return;
            var focus = tr.GetComponent<UIFocusHighlight>();
            if (focus == null) return;
            var so = new SerializedObject(focus);
            var borderColorProp = so.FindProperty("borderColor");
            if (borderColorProp != null) borderColorProp.colorValue = Amber;
            var borderWidthProp = so.FindProperty("borderWidth");
            if (borderWidthProp != null) borderWidthProp.floatValue = 3f;
            var paddingProp = so.FindProperty("padding");
            if (paddingProp != null) paddingProp.floatValue = 4f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetLayerRecursive(GameObject go, int layer)
        {
            if (go == null) return;
            go.layer = layer;
            Transform tr = go.transform;
            for (int i = 0; i < tr.childCount; i++)
            {
                SetLayerRecursive(tr.GetChild(i).gameObject, layer);
            }
        }

        private static ColorBlock MakePaperControlColors(Color normal, Color highlighted, Color pressed, Color selected)
        {
            return new ColorBlock
            {
                normalColor = normal,
                highlightedColor = highlighted,
                pressedColor = pressed,
                selectedColor = selected,
                disabledColor = new Color(0.88f, 0.86f, 0.82f, 0.55f),
                colorMultiplier = 1f,
                fadeDuration = 0.08f
            };
        }
    }
}
