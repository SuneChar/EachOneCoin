using System;
using System.Collections.Generic;
using EachOneCoin;
using EachOneCoin.Gameplay;
using EachOneCoin.Gameplay.Boot;
using EachOneCoin.Networking;
using Mirror;
using QFramework;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class WardrobeUI : MonoBehaviour
{
    private static readonly Color[] FactionPreviewColors =
    {
        new Color(0.878f, 0.196f, 0.275f, 1f), // 朱砂红 #E03246
        new Color(0.110f, 0.369f, 0.890f, 1f), // 钴蓝   #1C5EE3
        new Color(0.078f, 0.651f, 0.451f, 1f), // 翠绿   #14A673
        new Color(0.925f, 0.627f, 0.078f, 1f)  // 暖金   #ECA014
    };

    private static readonly string[] FactionDisplayNames = { "朱砂红", "钴蓝", "翠绿", "暖金" };
    private static readonly Color[] FactionHalftoneDots =
    {
        new Color(1f, 0.910f, 0.925f, 0.16f),
        new Color(1f, 1f, 1f, 0.16f),
        new Color(0.910f, 1f, 0.961f, 0.16f),
        new Color(0.122f, 0.133f, 0.157f, 0.11f)
    };

    private static readonly string[] FallbackIds = { "slot_0", "slot_1", "slot_2", "slot_3" };
    private static readonly string[] FallbackDisplayNames = { "运动帽围巾", "遮阳帽", "运动耳机", "荣誉绶带" };
    private static readonly string[] OutfitEnglishTags = { "SPORT CAP & SCARF", "SUN VISOR", "HEADSET", "MEDAL SASH" };
    private static readonly string[] FallbackSlotNames = { "Slot 0", "Slot 1", "Slot 2", "Slot 3" };

    private static readonly Color PaperWarmWhite = new Color(0.937f, 0.925f, 0.886f, 1f); // #EFECE2
    private static readonly Color CharcoalInk = new Color(0.122f, 0.133f, 0.157f, 1f);    // #1F2228
    private static readonly Color LightInk = new Color(1f, 0.992f, 0.973f, 1f);           // #FFFDF8
    private static readonly Color DarkCardBg = new Color(1f, 0.992f, 0.973f, 0.12f);
    private static readonly Color DarkCardBorder = new Color(1f, 0.992f, 0.973f, 0.30f);
    private static readonly Color GoldCardBg = new Color(0.122f, 0.133f, 0.157f, 0.08f);
    private static readonly Color GoldCardBorder = new Color(0.122f, 0.133f, 0.157f, 0.24f);
    private static readonly int DotColorShaderId = Shader.PropertyToID("_DotColor");

    [SerializeField] private GameObject panel;
    [SerializeField] private CharacterAppearanceCatalog catalog;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text outfitNameText;
    [SerializeField] private TMP_Text indexIndicatorText;
    [SerializeField] private Image circleBackdropImage;
    [SerializeField] private Image circleFrameImage;
    [SerializeField] private Image bodyPreviewImage;
    [SerializeField] private RectTransform accessoryPreviewRoot;
    [SerializeField] private Image previewSportScarf;
    [SerializeField] private Image previewSportCap;
    [SerializeField] private Image previewSportVisor;
    [SerializeField] private Image previewHeadset;
    [SerializeField] private Image previewMedalSash;
    [SerializeField] private Button prevButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button[] presetButtons;
    [SerializeField] private TMP_Text[] presetLabels;
    [SerializeField] private Image[] presetBackgrounds;
    [SerializeField] private Image[] presetIcons;
    [SerializeField] private Button[] colorPreviewButtons;
    [SerializeField] private Image[] colorPreviewRings;
    [SerializeField] private Button backButton;

    private const int PinnedSlotIndex = 0;

    private BootMenu menu;
    private IBootUiAudioService audioService;
    private LanRoomUI lanRoom;
    private BootMenuThemeConfig themeConfig;
    private IBootTransitionHost transitionHost;
    private WardrobePaperViewRefs paperViewRefs;
    private Image halftoneBackground;
    private Material halftoneRuntimeMaterial;
    private BootCornerFoldView returnCornerFold;
    private TMP_Text returnFoldSubText;
    private TMP_Text headerSubtitleText;
    private TMP_Text escHintText;
    private TMP_Text sectionHeaderText;
    private TMP_Text pageIndicatorText;
    private Image[] presetBorders;
    private Shadow[] presetShadows;
    private TMP_Text[] presetTagLabels;
    private BootWardrobeOptionHoverView[] colorHoverViews;
    private Image prevBtnBg;
    private Image prevBtnBorder;
    private TMP_Text prevBtnLabel;
    private Image nextBtnBg;
    private Image nextBtnBorder;
    private TMP_Text nextBtnLabel;
    private Image backBtnBg;
    private TMP_Text backBtnLabel;
    private bool paperCraftResolved;
    private Color currentHalftoneColor;
    private Color currentDotColor;
    private bool halftoneInitialized;
    private WardrobePlayerNameView playerNameView;
    private bool listenersBound;
    private bool returnToLanRoom;
    private int selectedIndex;
    private int previewColorIndex;
    private int currentPage;
    private int emptyOutfitIndex = -1;
    private readonly List<int> pagedOutfitIndices = new List<int>();
    private int[] slotCatalogIndices;
    private UnityAction[] presetCallbacks;
    private UnityAction[] colorCallbacks;

    public int SelectedIndex => selectedIndex;
    public int PreviewColorIndex => previewColorIndex;
    public int CurrentPage => currentPage;
    public int TotalPages => Mathf.Max(1, Mathf.CeilToInt(pagedOutfitIndices.Count / (float)PageSlotCount));
    public Color CurrentFactionBackgroundColor => ResolveTargetFactionColor();
    public bool IsOpen => panel != null && panel.activeSelf;
    public bool IsEditingName => ResolvePlayerNameView() != null && playerNameView.IsEditingName;

    private int OutfitCount => catalog != null && catalog.Count > 0 ? catalog.Count : FallbackIds.Length;
    private int PageSlotCount => presetButtons != null && presetButtons.Length > 0
        ? Mathf.Max(1, presetButtons.Length - (emptyOutfitIndex >= 0 ? 1 : 0)) : 4;
    private bool UsingGamepad => menu != null ? menu.UsingGamepad : (InputDeviceTracker.Instance != null && InputDeviceTracker.Instance.UsingGamepad);

    public void Initialize(BootMenu owner, LanRoomUI roomUi)
    {
        menu = owner;
        audioService = owner;
        lanRoom = roomUi;
        BindListeners();
        selectedIndex = ResolveSavedIndex();
        if (panel != null) panel.SetActive(false);
        RefreshPreview();
    }

    private void OnDestroy()
    {
        UnbindListeners();
        if (halftoneRuntimeMaterial != null)
        {
            Destroy(halftoneRuntimeMaterial);
            halftoneRuntimeMaterial = null;
        }
    }

    public void Open(bool fromLanRoom = false)
    {
        if (panel == null) return;
        BindListeners();
        ResolvePaperCraftVisuals();
        returnToLanRoom = fromLanRoom;

        var network = NetworkManager.singleton as LanNetworkManager;
        if (fromLanRoom && network != null && network.HasSnapshot)
        {
            int ownSlot = network.Snapshot.ownSlot;
            if (ownSlot >= 0 && ownSlot < FactionPreviewColors.Length)
                previewColorIndex = ownSlot;
            byte netAppearance = network.Snapshot.AppearanceAt(ownSlot);
            if (netAppearance != RoomState.UnspecifiedAppearance && netAppearance < OutfitCount)
                selectedIndex = netAppearance;
            else
                selectedIndex = ResolveSavedIndex();
        }
        else
        {
            selectedIndex = ResolveSavedIndex();
        }

        if (menu != null) menu.SetWardrobeOpen(true);
        panel.SetActive(true);
        if (ResolvePlayerNameView() != null) playerNameView.LoadSavedName();
        RebuildOutfitBuckets();
        SyncPageToSelectedIndex();
        UpdateReturnControlsForEntry(fromLanRoom);
        ApplyHalftoneColorImmediate();
        RefreshPreview();
        GamepadNavigation.Configure(panel);
        FocusCurrentSelection();
    }

    public void ConfigureVisualTheme(BootMenuThemeConfig theme, IBootTransitionHost nav, IBootUiAudioService audio = null)
    {
        themeConfig = theme;
        transitionHost = nav;
        if (audio != null) audioService = audio;
        ResolvePaperCraftVisuals();
        ApplyHalftoneColorImmediate();
        RefreshPreview();
    }

    private void PlayUiSound(string key)
    {
        if (!IsOpen) return;
        if (audioService != null) audioService.PlayUiSound(key);
        else if (menu != null) menu.PlayUiSound(key);
    }

    private void ResolvePaperCraftVisuals()
    {
        if (panel == null) return;

        if (paperViewRefs == null)
        {
            paperViewRefs = panel.GetComponent<WardrobePaperViewRefs>();
        }

        if (paperViewRefs != null)
        {
            if (!paperCraftResolved)
            {
                paperCraftResolved = true;
                halftoneBackground = paperViewRefs.HalftoneBackground;
                BindReturnCornerFold(paperViewRefs.ReturnCornerFold, paperViewRefs.ReturnFoldSubText);
                headerSubtitleText = paperViewRefs.HeaderSubtitleText;
                escHintText = paperViewRefs.EscHintText;
                sectionHeaderText = paperViewRefs.SectionHeaderText;
                pageIndicatorText = paperViewRefs.PageIndicatorText;
                presetBorders = paperViewRefs.PresetBorders;
                presetShadows = paperViewRefs.PresetShadows;
                presetTagLabels = paperViewRefs.PresetTagLabels;
                colorHoverViews = paperViewRefs.ColorHoverViews;
                prevBtnBg = paperViewRefs.PrevBtnBg;
                prevBtnBorder = paperViewRefs.PrevBtnBorder;
                prevBtnLabel = paperViewRefs.PrevBtnLabel;
                nextBtnBg = paperViewRefs.NextBtnBg;
                nextBtnBorder = paperViewRefs.NextBtnBorder;
                nextBtnLabel = paperViewRefs.NextBtnLabel;
                backBtnBg = paperViewRefs.BackBtnBg;
                backBtnLabel = paperViewRefs.BackBtnLabel;
            }
            EnsureHalftoneRuntimeMaterial();
            return;
        }

        ResolveLegacyPaperCraftVisualsByName();
        EnsureHalftoneRuntimeMaterial();
    }

    private void BindReturnCornerFold(BootCornerFoldView fold, TMP_Text subText)
    {
        if (fold == null) return;
        returnCornerFold = fold;
        returnCornerFold.Clicked -= Close;
        returnCornerFold.Clicked += Close;
        returnCornerFold.HoverChanged -= HandleReturnFoldHover;
        returnCornerFold.HoverChanged += HandleReturnFoldHover;
        if (subText != null) returnFoldSubText = subText;
    }

    private void EnsureHalftoneRuntimeMaterial()
    {
        if (halftoneBackground == null || halftoneRuntimeMaterial != null) return;
        Material sourceMat = themeConfig != null && themeConfig.halftoneWardrobeMaterial != null
            ? themeConfig.halftoneWardrobeMaterial
            : halftoneBackground.material;
        if (sourceMat != null && sourceMat.HasProperty(DotColorShaderId))
        {
            halftoneRuntimeMaterial = new Material(sourceMat);
            halftoneBackground.material = halftoneRuntimeMaterial;
        }
    }

    private void ResolveLegacyPaperCraftVisualsByName()
    {
        if (halftoneBackground == null)
        {
            Transform bg = panel.transform.Find("HalftoneBackdrop");
            if (bg != null) halftoneBackground = bg.GetComponent<Image>();
        }
        if (returnCornerFold == null)
        {
            var fold = panel.GetComponentInChildren<BootCornerFoldView>(true);
            if (fold != null)
            {
                Transform subTr = FindDeepChild(fold.transform, "SubText");
                BindReturnCornerFold(fold, subTr != null ? subTr.GetComponent<TMP_Text>() : null);
            }
        }

        if (paperCraftResolved) return;
        paperCraftResolved = true;

        Transform subHdr = FindDeepChild(panel.transform, "HeaderSubtitle");
        if (subHdr != null) headerSubtitleText = subHdr.GetComponent<TMP_Text>();
        Transform escHint = FindDeepChild(panel.transform, "EscHintText");
        if (escHint != null) escHintText = escHint.GetComponent<TMP_Text>();
        Transform secHdr = FindDeepChild(panel.transform, "OptionsHeader");
        if (secHdr != null) sectionHeaderText = secHdr.GetComponent<TMP_Text>();
        Transform pageInd = FindDeepChild(panel.transform, "PageIndicatorText");
        if (pageInd != null) pageIndicatorText = pageInd.GetComponent<TMP_Text>();

        if (presetButtons != null && presetButtons.Length > 0)
        {
            presetBorders = new Image[presetButtons.Length];
            presetShadows = new Shadow[presetButtons.Length];
            presetTagLabels = new TMP_Text[presetButtons.Length];
            for (int i = 0; i < presetButtons.Length; i++)
            {
                if (presetButtons[i] == null) continue;
                Transform tr = presetButtons[i].transform;
                Transform borderTr = tr.Find("Border");
                if (borderTr != null) presetBorders[i] = borderTr.GetComponent<Image>();
                presetShadows[i] = presetButtons[i].GetComponent<Shadow>();
                Transform tagTr = tr.Find("TagLabel");
                if (tagTr != null) presetTagLabels[i] = tagTr.GetComponent<TMP_Text>();
            }
        }

        if (colorPreviewButtons != null && colorPreviewButtons.Length > 0)
        {
            colorHoverViews = new BootWardrobeOptionHoverView[colorPreviewButtons.Length];
            for (int i = 0; i < colorPreviewButtons.Length; i++)
            {
                if (colorPreviewButtons[i] == null) continue;
                colorHoverViews[i] = colorPreviewButtons[i].GetComponent<BootWardrobeOptionHoverView>();
            }
        }

        if (prevButton != null)
        {
            prevBtnBg = prevButton.GetComponent<Image>();
            Transform b = prevButton.transform.Find("Border");
            if (b != null) prevBtnBorder = b.GetComponent<Image>();
            prevBtnLabel = prevButton.GetComponentInChildren<TMP_Text>(true);
        }
        if (nextButton != null)
        {
            nextBtnBg = nextButton.GetComponent<Image>();
            Transform b = nextButton.transform.Find("Border");
            if (b != null) nextBtnBorder = b.GetComponent<Image>();
            nextBtnLabel = nextButton.GetComponentInChildren<TMP_Text>(true);
        }
        if (backButton != null)
        {
            backBtnBg = backButton.GetComponent<Image>();
            backBtnLabel = backButton.GetComponentInChildren<TMP_Text>(true);
        }
    }

    private void UpdateReturnControlsForEntry(bool fromLanRoom)
    {
        if (escHintText != null)
        {
            escHintText.text = fromLanRoom
                ? "点击右下折角或按 Esc 返回联机房间"
                : "点击右下折角或按 Esc 翻回主界面";
        }
        if (returnFoldSubText != null)
        {
            returnFoldSubText.text = fromLanRoom ? "ROOM" : "MAIN";
        }
        if (backButton != null)
        {
            bool showFallbackBack = fromLanRoom || returnCornerFold == null;
            if (backButton.gameObject.activeSelf != showFallbackBack)
            {
                backButton.gameObject.SetActive(showFallbackBack);
            }
            if (backBtnLabel != null)
            {
                backBtnLabel.text = fromLanRoom ? "返回房间" : "返回";
            }
        }
    }

    private static Transform FindDeepChild(Transform parent, string targetName)
    {
        if (parent == null) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == targetName) return child;
            Transform nested = FindDeepChild(child, targetName);
            if (nested != null) return nested;
        }
        return null;
    }

    private Color ResolveTargetFactionColor()
    {
        if (themeConfig != null) return themeConfig.GetFactionColor(previewColorIndex);
        return FactionPreviewColors[Mathf.Clamp(previewColorIndex, 0, FactionPreviewColors.Length - 1)];
    }

    private Color ResolveTargetDotColor()
    {
        return FactionHalftoneDots[Mathf.Clamp(previewColorIndex, 0, FactionHalftoneDots.Length - 1)];
    }

    private Color ResolveTargetInkColor()
    {
        if (themeConfig != null) return themeConfig.GetInkForFaction(previewColorIndex);
        return previewColorIndex == 3 ? CharcoalInk : LightInk;
    }

    private Color ResolvePaperColor()
    {
        return themeConfig != null ? themeConfig.paperBackground : PaperWarmWhite;
    }

    private void ApplyHalftoneColorImmediate()
    {
        currentHalftoneColor = ResolveTargetFactionColor();
        currentDotColor = ResolveTargetDotColor();
        halftoneInitialized = true;
        if (halftoneBackground != null) halftoneBackground.color = currentHalftoneColor;
        if (halftoneRuntimeMaterial != null) halftoneRuntimeMaterial.SetColor(DotColorShaderId, currentDotColor);
        ApplyInkContrast();
    }

    private void ApplyInkContrast()
    {
        bool isGold = previewColorIndex == 3;
        Color ink = ResolveTargetInkColor();
        Color mutedInk = isGold ? new Color(CharcoalInk.r, CharcoalInk.g, CharcoalInk.b, 0.72f) : new Color(LightInk.r, LightInk.g, LightInk.b, 0.76f);
        Color cardBg = isGold ? GoldCardBg : DarkCardBg;
        Color cardBorder = isGold ? GoldCardBorder : DarkCardBorder;
        Color paper = ResolvePaperColor();

        if (halftoneBackground != null)
        {
            if (titleText != null) titleText.color = ink;
            if (outfitNameText != null) outfitNameText.color = ink;
            if (indexIndicatorText != null) indexIndicatorText.color = mutedInk;
        }
        if (headerSubtitleText != null) headerSubtitleText.color = mutedInk;
        if (escHintText != null) escHintText.color = mutedInk;
        if (sectionHeaderText != null) sectionHeaderText.color = mutedInk;
        if (pageIndicatorText != null) pageIndicatorText.color = mutedInk;

        float navAlphaMul = TotalPages > 1 ? 1f : 0.48f;
        Color navBg = cardBg;
        navBg.a *= navAlphaMul;
        Color navBorder = cardBorder;
        navBorder.a *= navAlphaMul;
        Color navInk = ink;
        navInk.a *= navAlphaMul;

        if (prevBtnBg != null) prevBtnBg.color = navBg;
        if (prevBtnBorder != null) prevBtnBorder.color = navBorder;
        if (prevBtnLabel != null) prevBtnLabel.color = navInk;
        if (nextBtnBg != null) nextBtnBg.color = navBg;
        if (nextBtnBorder != null) nextBtnBorder.color = navBorder;
        if (nextBtnLabel != null) nextBtnLabel.color = navInk;

        if (backBtnBg != null) backBtnBg.color = isGold ? CharcoalInk : paper;
        if (backBtnLabel != null) backBtnLabel.color = isGold ? paper : CharcoalInk;

        if (ResolvePlayerNameView() != null)
        {
            playerNameView.ApplyPaperTheme(isGold, ink, mutedInk, cardBg, cardBorder, paper);
        }
    }

    public void Close()
    {
        CancelNameEditing();
        bool backToLan = returnToLanRoom;
        if (!backToLan && transitionHost != null)
        {
            transitionHost.RequestCloseWardrobe(CloseImmediate);
            return;
        }
        CloseImmediate();
    }

    private void CloseImmediate()
    {
        if (panel != null) panel.SetActive(false);
        bool backToLan = returnToLanRoom;
        returnToLanRoom = false;
        if (menu != null) menu.SetWardrobeOpen(false);
        if (backToLan && lanRoom != null) lanRoom.ReturnFromWardrobe();
    }

    public void CancelNameEditing()
    {
        if (ResolvePlayerNameView() != null) playerNameView.CancelEditing();
    }

    public bool SavePlayerName()
    {
        return ResolvePlayerNameView() != null && playerNameView.SavePlayerName();
    }

    private WardrobePlayerNameView ResolvePlayerNameView()
    {
        if (playerNameView == null && panel != null)
            playerNameView = panel.GetComponentInChildren<WardrobePlayerNameView>(true);
        return playerNameView;
    }

    public void SelectAppearance(int index)
    {
        int count = OutfitCount;
        if (count <= 0) return;

        int normalized = ((index % count) + count) % count;
        selectedIndex = normalized;

        string appearanceId = ResolveAppearanceId(normalized);
        CosmeticPreferenceStore.SaveSelectedAppearanceId(appearanceId);

        var network = NetworkManager.singleton as LanNetworkManager;
        if (network != null)
        {
            network.ConfigureAppearanceCatalog(count);
            network.SetLocalPreferredAppearance((byte)normalized);
        }

        var progression = GameArchitecture.Interface.GetSystem<ProgressionSystem>();
        ProjectProgression.RecordWardrobeChange(progression);

        PlayUiSound(BootAudioKeys.TabSwitch);
        RebuildOutfitBuckets();
        if (normalized != emptyOutfitIndex)
        {
            SyncPageToSelectedIndex();
        }
        RefreshPreview();
    }

    public void SelectPrevious()
    {
        SelectAppearance(selectedIndex - 1);
    }

    public void SelectNext()
    {
        SelectAppearance(selectedIndex + 1);
    }

    public void PreviousPage()
    {
        RebuildOutfitBuckets();
        int pages = TotalPages;
        if (pages <= 1) return;
        currentPage = (currentPage - 1 + pages) % pages;
        PlayUiSound(BootAudioKeys.TabSwitch);
        RefreshPreview();
        if (UsingGamepad) FocusCurrentSelection();
    }

    public void NextPage()
    {
        RebuildOutfitBuckets();
        int pages = TotalPages;
        if (pages <= 1) return;
        currentPage = (currentPage + 1) % pages;
        PlayUiSound(BootAudioKeys.TabSwitch);
        RefreshPreview();
        if (UsingGamepad) FocusCurrentSelection();
    }

    private void OnPresetSlotClicked(int slotIndex)
    {
        if (slotCatalogIndices == null || slotIndex < 0 || slotIndex >= slotCatalogIndices.Length) return;
        int catalogIndex = slotCatalogIndices[slotIndex];
        if (catalogIndex >= 0)
        {
            SelectAppearance(catalogIndex);
        }
    }

    private void RebuildOutfitBuckets()
    {
        int count = OutfitCount;
        emptyOutfitIndex = -1;
        pagedOutfitIndices.Clear();

        for (int i = 0; i < count; i++)
        {
            if (emptyOutfitIndex < 0 && IsEmptyOutfitIndex(i))
            {
                emptyOutfitIndex = i;
            }
            else
            {
                pagedOutfitIndices.Add(i);
            }
        }

        int pages = TotalPages;
        currentPage = ((currentPage % pages) + pages) % pages;
    }

    private void SyncPageToSelectedIndex()
    {
        int pageSlots = PageSlotCount;
        if (selectedIndex == emptyOutfitIndex || pagedOutfitIndices.Count == 0)
        {
            currentPage = Mathf.Clamp(currentPage, 0, TotalPages - 1);
            return;
        }

        int pos = pagedOutfitIndices.IndexOf(selectedIndex);
        if (pos >= 0)
        {
            currentPage = pos / pageSlots;
        }
        else
        {
            currentPage = Mathf.Clamp(currentPage, 0, TotalPages - 1);
        }
    }

    private bool IsEmptyOutfitIndex(int catalogIndex)
    {
        if (catalog != null && catalog.Count > 0)
        {
            CharacterAppearanceProfile profile = catalog.GetProfile(catalogIndex);
            if (profile != null) return profile.IsEmptyOutfit;
        }
        return catalogIndex >= 0 && catalogIndex < FallbackSlotNames.Length && string.IsNullOrWhiteSpace(FallbackSlotNames[catalogIndex]);
    }

    private string ResolveEnglishTag(int catalogIndex)
    {
        if (catalogIndex >= 0 && catalogIndex < OutfitEnglishTags.Length)
            return OutfitEnglishTags[catalogIndex];
        CharacterAppearanceProfile profile = catalog != null ? catalog.GetProfile(catalogIndex) : null;
        return profile != null ? profile.DisplayName : "OUTFIT " + (catalogIndex + 1);
    }

    public void SelectPreviewColor(int colorIndex)
    {
        if (colorIndex < 0 || colorIndex >= FactionPreviewColors.Length) return;
        bool changed = previewColorIndex != colorIndex;
        previewColorIndex = colorIndex;
        if (changed) PlayUiSound(BootAudioKeys.WardrobeFaction);
        RefreshPreview();
    }

    private void HandleReturnFoldHover(bool hovering)
    {
        if (hovering) PlayUiSound(BootAudioKeys.FoldHop);
    }

    private void HandleNameSaveAttempted(bool saved)
    {
        PlayUiSound(BootAudioKeys.TabSwitch);
    }

    public void RefreshPreview()
    {
        int count = OutfitCount;
        if (count <= 0) return;
        if (selectedIndex < 0 || selectedIndex >= count) selectedIndex = 0;

        int factionIdx = Mathf.Clamp(previewColorIndex, 0, FactionPreviewColors.Length - 1);
        bool isGold = factionIdx == 3;
        Color factionColor = ResolveTargetFactionColor();
        Color paper = ResolvePaperColor();
        Color ink = ResolveTargetInkColor();
        Color mutedInk = isGold ? new Color(CharcoalInk.r, CharcoalInk.g, CharcoalInk.b, 0.72f) : new Color(LightInk.r, LightInk.g, LightInk.b, 0.76f);
        Color unselectedBg = isGold ? GoldCardBg : DarkCardBg;
        Color unselectedBorder = isGold ? GoldCardBorder : DarkCardBorder;

        if (bodyPreviewImage != null)
            bodyPreviewImage.color = factionColor;

        if (circleBackdropImage != null)
        {
            circleBackdropImage.color = paper;
        }

        if (circleFrameImage != null)
        {
            circleFrameImage.color = isGold
                ? new Color(CharcoalInk.r, CharcoalInk.g, CharcoalInk.b, 0.28f)
                : new Color(1f, 0.992f, 0.973f, 0.88f);
        }

        string slotName = ResolveAccessorySlotName(selectedIndex);
        UpdateAccessoryLayers(slotName);

        if (outfitNameText != null)
            outfitNameText.text = ResolveDisplayName(selectedIndex);

        if (indexIndicatorText != null)
            indexIndicatorText.text = $"预览阵营：{FactionDisplayNames[factionIdx]}";

        RebuildOutfitBuckets();
        int totalPages = TotalPages;
        int pageSlots = PageSlotCount;
        bool hasPinnedEmpty = emptyOutfitIndex >= 0;
        bool wearingEmpty = hasPinnedEmpty && selectedIndex == emptyOutfitIndex;

        if (pageIndicatorText != null)
            pageIndicatorText.text = $"{currentPage + 1} / {totalPages}";

        if (prevButton != null) prevButton.interactable = totalPages > 1;
        if (nextButton != null) nextButton.interactable = totalPages > 1;

        if (presetButtons != null)
        {
            if (slotCatalogIndices == null || slotCatalogIndices.Length != presetButtons.Length)
                slotCatalogIndices = new int[presetButtons.Length];

            int pageStart = currentPage * pageSlots;
            for (int slot = 0; slot < presetButtons.Length; slot++)
            {
                int catalogIndex = -1;
                bool isPinnedSlot = hasPinnedEmpty && slot == PinnedSlotIndex;
                if (isPinnedSlot)
                {
                    catalogIndex = emptyOutfitIndex;
                }
                else
                {
                    int listOffset = hasPinnedEmpty ? (slot - 1) : slot;
                    int listIdx = pageStart + listOffset;
                    if (listOffset >= 0 && listIdx < pagedOutfitIndices.Count)
                        catalogIndex = pagedOutfitIndices[listIdx];
                }

                slotCatalogIndices[slot] = catalogIndex;
                bool active = catalogIndex >= 0;
                Button btn = presetButtons[slot];
                if (btn != null && btn.gameObject.activeSelf != active)
                    btn.gameObject.SetActive(active);

                if (!active) continue;

                bool isSelected = catalogIndex == selectedIndex;
                if (presetBackgrounds != null && slot < presetBackgrounds.Length && presetBackgrounds[slot] != null)
                    presetBackgrounds[slot].color = isSelected ? paper : unselectedBg;

                if (presetBorders != null && slot < presetBorders.Length && presetBorders[slot] != null)
                    presetBorders[slot].color = isSelected ? paper : unselectedBorder;

                if (presetShadows != null && slot < presetShadows.Length && presetShadows[slot] != null)
                    presetShadows[slot].enabled = isSelected;

                if (presetLabels != null && slot < presetLabels.Length && presetLabels[slot] != null)
                {
                    presetLabels[slot].text = isPinnedSlot
                        ? (wearingEmpty ? "无配饰" : "取消配饰")
                        : ResolveDisplayName(catalogIndex);
                    presetLabels[slot].color = isSelected ? CharcoalInk : ink;
                }

                if (presetTagLabels != null && slot < presetTagLabels.Length && presetTagLabels[slot] != null)
                {
                    string tag = isPinnedSlot && !wearingEmpty
                        ? "UNEQUIP"
                        : ResolveEnglishTag(catalogIndex);
                    presetTagLabels[slot].text = isSelected ? "已穿戴 · " + tag : tag;
                    presetTagLabels[slot].color = isSelected
                        ? new Color(CharcoalInk.r, CharcoalInk.g, CharcoalInk.b, 0.70f)
                        : mutedInk;
                }

                if (presetIcons != null && slot < presetIcons.Length && presetIcons[slot] != null)
                {
                    Sprite icon = ResolvePreviewIcon(catalogIndex);
                    presetIcons[slot].sprite = icon;
                    presetIcons[slot].enabled = icon != null;
                }
            }
        }

        if (colorPreviewRings != null)
        {
            Color ringColor = isGold ? CharcoalInk : paper;
            for (int i = 0; i < colorPreviewRings.Length; i++)
            {
                if (colorPreviewRings[i] != null)
                {
                    colorPreviewRings[i].enabled = i == factionIdx;
                    colorPreviewRings[i].color = ringColor;
                }
            }
        }
        if (colorHoverViews != null)
        {
            for (int i = 0; i < colorHoverViews.Length; i++)
            {
                if (colorHoverViews[i] != null)
                    colorHoverViews[i].SetSelected(i == factionIdx);
            }
        }
        ApplyInkContrast();
    }

    private void Update()
    {
        if (panel == null || !panel.activeInHierarchy || halftoneBackground == null) return;
        Color target = ResolveTargetFactionColor();
        Color targetDot = ResolveTargetDotColor();
        if (!halftoneInitialized)
        {
            currentHalftoneColor = target;
            currentDotColor = targetDot;
            halftoneInitialized = true;
            halftoneBackground.color = target;
            if (halftoneRuntimeMaterial != null) halftoneRuntimeMaterial.SetColor(DotColorShaderId, targetDot);
            return;
        }
        float diff = Mathf.Abs(currentHalftoneColor.r - target.r)
            + Mathf.Abs(currentHalftoneColor.g - target.g)
            + Mathf.Abs(currentHalftoneColor.b - target.b)
            + Mathf.Abs(currentHalftoneColor.a - target.a)
            + Mathf.Abs(currentDotColor.r - targetDot.r)
            + Mathf.Abs(currentDotColor.g - targetDot.g)
            + Mathf.Abs(currentDotColor.b - targetDot.b)
            + Mathf.Abs(currentDotColor.a - targetDot.a);
        if (diff <= 0.001f)
        {
            if (currentHalftoneColor != target || currentDotColor != targetDot)
            {
                currentHalftoneColor = target;
                currentDotColor = targetDot;
                halftoneBackground.color = target;
                if (halftoneRuntimeMaterial != null) halftoneRuntimeMaterial.SetColor(DotColorShaderId, targetDot);
            }
            return;
        }
        float speed = themeConfig != null ? themeConfig.colorLerpSpeed : 8f;
        float k = 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime);
        currentHalftoneColor = Color.Lerp(currentHalftoneColor, target, k);
        currentDotColor = Color.Lerp(currentDotColor, targetDot, k);
        halftoneBackground.color = currentHalftoneColor;
        if (halftoneRuntimeMaterial != null) halftoneRuntimeMaterial.SetColor(DotColorShaderId, currentDotColor);
    }

    private void LateUpdate()
    {
        if (panel != null && panel.activeInHierarchy && !IsEditingName)
            GamepadNavigation.EnsureFocus(panel, UsingGamepad);
    }

    private void UpdateAccessoryLayers(string slotName)
    {
        bool empty = string.IsNullOrWhiteSpace(slotName);
        bool slot0 = !empty && string.Equals(slotName, "Slot 0", StringComparison.Ordinal);
        bool slot1 = !empty && string.Equals(slotName, "Slot 1", StringComparison.Ordinal);
        bool slot2 = !empty && string.Equals(slotName, "Slot 2", StringComparison.Ordinal);
        bool slot3 = !empty && string.Equals(slotName, "Slot 3", StringComparison.Ordinal);

        SetImageActive(previewSportScarf, slot0);
        SetImageActive(previewSportCap, slot0);
        SetImageActive(previewSportVisor, slot1);
        SetImageActive(previewHeadset, slot2);
        SetImageActive(previewMedalSash, slot3);

        Image extra = paperViewRefs != null ? paperViewRefs.ExtraAccessoryPreview : null;
        CharacterAppearanceProfile profile = catalog != null ? catalog.GetProfile(selectedIndex) : null;
        WardrobeAccessoryPreview[] previews = paperViewRefs != null ? paperViewRefs.AccessoryPreviews : null;
        bool hasStaticPreview = false;
        if (previews != null)
        {
            for (int i = 0; i < previews.Length; i++)
            {
                bool active = profile != null && previews[i].profile == profile && previews[i].image != null;
                SetImageActive(previews[i].image, active);
                hasStaticPreview |= active;
            }
        }

        PortraitOverlayLayer[] layers = profile != null ? profile.PortraitOverlayLayers : null;
        bool showExtra = !hasStaticPreview && !empty && !slot0 && !slot1 && !slot2 && !slot3 && layers != null && layers.Length > 0 && layers[0].Sprite != null;
        if (extra != null && showExtra)
        {
            PortraitOverlayLayer layer = layers[0];
            RectTransform rt = extra.rectTransform;
            Vector2 half = layer.NormalizedSize * 0.5f;
            rt.anchorMin = layer.NormalizedCenter - half;
            rt.anchorMax = layer.NormalizedCenter + half;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localRotation = Quaternion.Euler(0f, 0f, layer.RotationZ);
            extra.sprite = layer.Sprite;
            extra.color = layer.UseFactionTint ? ResolveTargetFactionColor() : Color.white;
        }
        SetImageActive(extra, showExtra);
    }

    private static void SetImageActive(Image image, bool active)
    {
        if (image == null) return;
        if (image.gameObject.activeSelf != active)
            image.gameObject.SetActive(active);
    }

    private void FocusCurrentSelection()
    {
        if (!UsingGamepad || EventSystem.current == null) return;
        if (presetButtons != null && slotCatalogIndices != null)
        {
            int len = Mathf.Min(presetButtons.Length, slotCatalogIndices.Length);
            for (int slot = 0; slot < len; slot++)
            {
                if (slotCatalogIndices[slot] != selectedIndex) continue;
                Button btn = presetButtons[slot];
                if (btn != null && btn.gameObject.activeInHierarchy && btn.IsInteractable())
                {
                    EventSystem.current.SetSelectedGameObject(btn.gameObject);
                    return;
                }
            }
            for (int slot = 0; slot < len; slot++)
            {
                Button btn = presetButtons[slot];
                if (btn != null && btn.gameObject.activeInHierarchy && btn.IsInteractable())
                {
                    EventSystem.current.SetSelectedGameObject(btn.gameObject);
                    return;
                }
            }
        }
        GamepadNavigation.EnsureFocus(panel, true);
    }

    private int ResolveSavedIndex()
    {
        string savedId = CosmeticPreferenceStore.LoadSelectedAppearanceId();
        if (catalog != null && catalog.Count > 0)
            return catalog.ResolveIndexOrDefault(savedId, 0);

        for (int i = 0; i < FallbackIds.Length; i++)
        {
            if (string.Equals(FallbackIds[i], savedId, StringComparison.Ordinal))
                return i;
        }
        return 0;
    }

    private string ResolveAppearanceId(int index)
    {
        if (catalog != null && catalog.Count > 0)
        {
            string id = catalog.GetId(index);
            if (!string.IsNullOrWhiteSpace(id)) return id;
        }
        return index >= 0 && index < FallbackIds.Length ? FallbackIds[index] : CosmeticPreferenceStore.DefaultAppearanceId;
    }

    private string ResolveDisplayName(int index)
    {
        if (catalog != null && catalog.Count > 0)
            return catalog.GetDisplayName(index);
        return index >= 0 && index < FallbackDisplayNames.Length ? FallbackDisplayNames[index] : "装扮 " + (index + 1);
    }

    private string ResolveAccessorySlotName(int index)
    {
        if (catalog != null && catalog.Count > 0)
        {
            CharacterAppearanceProfile profile = catalog.GetProfile(index);
            if (profile != null)
                return profile.IsEmptyOutfit ? string.Empty : profile.AccessorySlotName;
        }
        return index >= 0 && index < FallbackSlotNames.Length ? FallbackSlotNames[index] : string.Empty;
    }

    private Sprite ResolvePreviewIcon(int index)
    {
        if (catalog != null && catalog.Count > 0)
        {
            CharacterAppearanceProfile profile = catalog.GetProfile(index);
            if (profile != null) return profile.PreviewIcon;
        }
        return null;
    }

    private void BindListeners()
    {
        if (listenersBound) return;
        listenersBound = true;

        if (prevButton != null) prevButton.onClick.AddListener(PreviousPage);
        if (nextButton != null) nextButton.onClick.AddListener(NextPage);
        if (backButton != null) backButton.onClick.AddListener(Close);
        if (ResolvePlayerNameView() != null)
        {
            playerNameView.BindListeners();
            playerNameView.NameSaveAttempted -= HandleNameSaveAttempted;
            playerNameView.NameSaveAttempted += HandleNameSaveAttempted;
        }

        if (presetButtons != null)
        {
            presetCallbacks = new UnityAction[presetButtons.Length];
            for (int i = 0; i < presetButtons.Length; i++)
            {
                Button btn = presetButtons[i];
                if (btn == null) continue;
                int capturedSlot = i;
                UnityAction callback = () => OnPresetSlotClicked(capturedSlot);
                presetCallbacks[i] = callback;
                btn.onClick.AddListener(callback);
            }
        }

        if (colorPreviewButtons != null)
        {
            colorCallbacks = new UnityAction[colorPreviewButtons.Length];
            for (int i = 0; i < colorPreviewButtons.Length; i++)
            {
                Button btn = colorPreviewButtons[i];
                if (btn == null) continue;
                int capturedColor = i;
                UnityAction callback = () => SelectPreviewColor(capturedColor);
                colorCallbacks[i] = callback;
                btn.onClick.AddListener(callback);
            }
        }
    }

    private void UnbindListeners()
    {
        if (!listenersBound) return;
        listenersBound = false;

        if (prevButton != null) prevButton.onClick.RemoveListener(PreviousPage);
        if (nextButton != null) nextButton.onClick.RemoveListener(NextPage);
        if (backButton != null) backButton.onClick.RemoveListener(Close);
        if (returnCornerFold != null)
        {
            returnCornerFold.Clicked -= Close;
            returnCornerFold.HoverChanged -= HandleReturnFoldHover;
        }
        if (playerNameView != null)
        {
            playerNameView.NameSaveAttempted -= HandleNameSaveAttempted;
            playerNameView.UnbindListeners();
        }

        if (presetButtons != null && presetCallbacks != null)
        {
            int len = Mathf.Min(presetButtons.Length, presetCallbacks.Length);
            for (int i = 0; i < len; i++)
            {
                if (presetButtons[i] != null && presetCallbacks[i] != null)
                    presetButtons[i].onClick.RemoveListener(presetCallbacks[i]);
            }
        }
        presetCallbacks = null;

        if (colorPreviewButtons != null && colorCallbacks != null)
        {
            int len = Mathf.Min(colorPreviewButtons.Length, colorCallbacks.Length);
            for (int i = 0; i < len; i++)
            {
                if (colorPreviewButtons[i] != null && colorCallbacks[i] != null)
                    colorPreviewButtons[i].onClick.RemoveListener(colorCallbacks[i]);
            }
        }
        colorCallbacks = null;
    }
}
