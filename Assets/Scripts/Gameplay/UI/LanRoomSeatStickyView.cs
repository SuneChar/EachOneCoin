using System;
using EachOneCoin.Gameplay.Boot;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.UI
{
    public sealed class LanRoomSeatStickyView : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        ISelectHandler,
        IDeselectHandler
    {
        private const float PasteDuration = 0.31f;

        private static readonly Color[] StickyPaperColors =
        {
            new Color(1.000f, 0.945f, 0.949f, 1f), // 0 红 #FFF1F2
            new Color(0.933f, 0.961f, 1.000f, 1f), // 1 蓝 #EEF5FF
            new Color(0.929f, 0.980f, 0.953f, 1f), // 2 绿 #EDFAF3
            new Color(1.000f, 0.973f, 0.894f, 1f)  // 3 黄 #FFF8E4
        };

        private static readonly Color[] WashiTapeColors =
        {
            new Color(0.878f, 0.196f, 0.275f, 0.24f), // 0 红 #E03246
            new Color(0.110f, 0.369f, 0.890f, 0.22f), // 1 蓝 #1C5EE3
            new Color(0.078f, 0.651f, 0.451f, 0.22f), // 2 绿 #14A673
            new Color(0.898f, 0.604f, 0.071f, 0.30f)  // 3 黄 #E59A12
        };

        private static readonly Color[] FactionColors =
        {
            new Color(0.878f, 0.196f, 0.275f, 1f), // 0 红 #E03246
            new Color(0.110f, 0.369f, 0.890f, 1f), // 1 蓝 #1C5EE3
            new Color(0.078f, 0.651f, 0.451f, 1f), // 2 绿 #14A673
            new Color(0.925f, 0.627f, 0.078f, 1f)  // 3 金 #ECA014（对齐装扮页阵营色）
        };

        private static readonly Color PortraitPaperBackdropColor = new Color(0.937f, 0.925f, 0.886f, 1f); // #EFECE2
        private static readonly Color PortraitFrameColor = new Color(1f, 0.992f, 0.973f, 0.92f);

        private static readonly Color EmptyBorderRest = new Color(0.122f, 0.133f, 0.157f, 0.24f);
        private static readonly Color EmptyFillRest = new Color(0.980f, 0.973f, 0.949f, 0f);
        private static readonly Color EmptyFillHover = new Color(0.980f, 0.973f, 0.949f, 0.72f);
        private static readonly Color InkPrimaryColor = new Color(0.122f, 0.133f, 0.157f, 1f);
        private static readonly Color InkMutedColor = new Color(0.122f, 0.133f, 0.157f, 0.46f);

        [SerializeField] private int seatIndex;
        [SerializeField] private Button seatButton;
        [SerializeField] private GameObject occupiedRoot;
        [SerializeField] private Image stickyPaperImage;
        [SerializeField] private Image washiTapeImage;
        [SerializeField] private Image portraitMaskImage;
        [SerializeField] private Image portraitBackdropImage;
        [SerializeField] private Image portraitBaseImage;
        [SerializeField] private RectTransform portraitOverlayContainer;
        [SerializeField] private Image portraitFrameImage;
        [SerializeField] private Sprite defaultPortraitSprite;
        [SerializeField] private TMP_Text playerNameText;
        [SerializeField] private TMP_Text outfitNameText;
        [SerializeField] private GameObject hostCrownObject;
        [SerializeField] private GameObject selfTagObject;
        [SerializeField] private RectTransform wardrobeBadgeMount;
        [SerializeField] private GameObject emptyPadRoot;
        [SerializeField] private TMP_Text emptyHintText;
        [SerializeField] private TMP_Text emptySubHintText;
        [SerializeField] private Image emptyDashedImage;
        [SerializeField] private Image emptyFillImage;
        [SerializeField] private CanvasGroup swapCueGroup;
        [SerializeField] private CanvasGroup occupiedCanvasGroup;
        [SerializeField] private float baseTiltDeg;

        [Header("装扮页同款静态配饰预览层")]
        [SerializeField] private Image previewSportScarf;
        [SerializeField] private Image previewSportCap;
        [SerializeField] private Image previewSportVisor;
        [SerializeField] private Image previewHeadset;
        [SerializeField] private Image previewMedalSash;
        [SerializeField] private Image extraAccessoryPreview;
        [SerializeField] private WardrobeAccessoryPreview[] accessoryPreviews;

        private RectTransform occupiedRect;
        private RectTransform emptyPadRect;
        private LanWardrobeBadgeView attachedWardrobeBadge;
        private Sprite defaultFrameSprite;
        private bool defaultFrameCaptured;
        private bool hasBoundState;
        private bool cachedOccupied;
        private int cachedSlotIndex = -1;
        private bool cachedFillNpc;
        private bool cachedCanClick;
        private string cachedPlayerName;
        private string cachedOutfitName;
        private bool cachedIsHost;
        private bool cachedIsSelf;
        private CharacterAppearanceProfile cachedProfile;
        private bool isHovered;
        private bool isSelected;
        private float hoverProgress;
        private float pasteTimer;
        private bool animDirty;

        public int SeatIndex => seatIndex;
        public Button SeatButton => seatButton;
        public RectTransform WardrobeBadgeMount => wardrobeBadgeMount;

        private void Awake()
        {
            CacheRects();
            CaptureDefaultFrameSprite();
            ApplyAnimatedState(0f);
        }

        private void OnDisable()
        {
            isHovered = false;
            isSelected = false;
            hoverProgress = 0f;
            pasteTimer = 0f;
            animDirty = false;
            if (attachedWardrobeBadge != null) attachedWardrobeBadge.SetSeatHovered(false);
            ApplyAnimatedState(0f);
        }

        public void AttachWardrobeBadge(LanWardrobeBadgeView badge)
        {
            if (attachedWardrobeBadge == badge) return;
            if (attachedWardrobeBadge != null) attachedWardrobeBadge.SetSeatHovered(false);
            attachedWardrobeBadge = badge;
            if (attachedWardrobeBadge != null)
            {
                attachedWardrobeBadge.SetSeatHovered(cachedOccupied && cachedIsSelf && (isHovered || isSelected));
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            isHovered = true;
            animDirty = true;
            SyncWardrobeHover();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isHovered = false;
            animDirty = true;
            SyncWardrobeHover();
        }

        public void OnSelect(BaseEventData eventData)
        {
            isSelected = true;
            animDirty = true;
            SyncWardrobeHover();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            isSelected = false;
            animDirty = true;
            SyncWardrobeHover();
        }

        private void SyncWardrobeHover()
        {
            if (attachedWardrobeBadge != null)
            {
                attachedWardrobeBadge.SetSeatHovered(cachedOccupied && cachedIsSelf && (isHovered || isSelected));
            }
        }

        private void CacheRects()
        {
            if (occupiedRect == null && occupiedRoot != null)
            {
                occupiedRect = occupiedRoot.GetComponent<RectTransform>();
            }
            if (emptyPadRect == null && emptyPadRoot != null)
            {
                emptyPadRect = emptyPadRoot.GetComponent<RectTransform>();
            }
        }

        public void BindEmpty(int slotIndex, bool fillNpc, bool canClickSeat)
        {
            int clampedSlot = Mathf.Clamp(slotIndex, 0, FactionColors.Length - 1);
            seatIndex = clampedSlot;

            if (hasBoundState
                && !cachedOccupied
                && cachedSlotIndex == clampedSlot
                && cachedFillNpc == fillNpc
                && cachedCanClick == canClickSeat)
            {
                return;
            }

            hasBoundState = true;
            cachedOccupied = false;
            cachedSlotIndex = clampedSlot;
            cachedFillNpc = fillNpc;
            cachedCanClick = canClickSeat;
            cachedPlayerName = null;
            cachedOutfitName = null;
            cachedIsHost = false;
            cachedIsSelf = false;
            cachedProfile = null;
            pasteTimer = 0f;
            animDirty = true;

            if (occupiedRoot != null) occupiedRoot.SetActive(false);
            if (emptyPadRoot != null) emptyPadRoot.SetActive(true);
            if (hostCrownObject != null) hostCrownObject.SetActive(false);
            if (selfTagObject != null) selfTagObject.SetActive(false);
            if (seatButton != null) seatButton.interactable = canClickSeat;
            SyncWardrobeHover();

            if (emptySubHintText != null)
            {
                if (emptyHintText != null)
                {
                    emptyHintText.text = canClickSeat ? "空位 · 点击入座" : "空位";
                }
                bool showSub = canClickSeat && fillNpc;
                emptySubHintText.text = showSub ? "AI 补位" : string.Empty;
                emptySubHintText.gameObject.SetActive(showSub);
            }
            else if (emptyHintText != null)
            {
                if (canClickSeat)
                {
                    emptyHintText.text = fillNpc ? "空位 · 点击入座\nAI 补位" : "空位 · 点击入座";
                }
                else
                {
                    emptyHintText.text = fillNpc ? "空位 · AI 补位" : "空位";
                }
            }

            CacheRects();
            ApplyAnimatedState(hoverProgress);
        }

        public void BindOccupied(
            int slotIndex,
            string playerName,
            string outfitName,
            CharacterAppearanceProfile profile,
            bool isHost,
            bool isSelf,
            bool canClickSeat)
        {
            int clampedSlot = Mathf.Clamp(slotIndex, 0, FactionColors.Length - 1);
            seatIndex = clampedSlot;

            Color factionColor = FactionColors[clampedSlot];
            string safeName = playerName ?? string.Empty;
            string safeOutfit = outfitName ?? string.Empty;

            if (hasBoundState
                && cachedOccupied
                && cachedSlotIndex == clampedSlot
                && cachedIsHost == isHost
                && cachedIsSelf == isSelf
                && cachedCanClick == canClickSeat
                && string.Equals(cachedPlayerName, safeName, StringComparison.Ordinal)
                && string.Equals(cachedOutfitName, safeOutfit, StringComparison.Ordinal)
                && ReferenceEquals(cachedProfile, profile))
            {
                return;
            }

            bool shouldPasteBounce = Application.isPlaying
                && hasBoundState
                && (!cachedOccupied || !string.Equals(cachedPlayerName, safeName, StringComparison.Ordinal));

            hasBoundState = true;
            cachedOccupied = true;
            cachedSlotIndex = clampedSlot;
            cachedFillNpc = false;
            cachedCanClick = canClickSeat;
            cachedPlayerName = safeName;
            cachedOutfitName = safeOutfit;
            cachedIsHost = isHost;
            cachedIsSelf = isSelf;
            cachedProfile = profile;

            if (shouldPasteBounce)
            {
                pasteTimer = PasteDuration;
            }
            animDirty = true;

            if (emptyPadRoot != null) emptyPadRoot.SetActive(false);
            if (occupiedRoot != null) occupiedRoot.SetActive(true);
            if (seatButton != null) seatButton.interactable = canClickSeat;

            if (stickyPaperImage != null) stickyPaperImage.color = StickyPaperColors[clampedSlot];
            if (washiTapeImage != null) washiTapeImage.color = WashiTapeColors[clampedSlot];
            if (portraitBackdropImage != null) portraitBackdropImage.color = PortraitPaperBackdropColor;

            if (portraitBaseImage != null)
            {
                Sprite baseSprite = profile != null && profile.PortraitBaseOverride != null
                    ? profile.PortraitBaseOverride
                    : defaultPortraitSprite;
                portraitBaseImage.sprite = baseSprite;
                portraitBaseImage.enabled = baseSprite != null;
                portraitBaseImage.color = factionColor;
                portraitBaseImage.preserveAspect = true;
            }

            CaptureDefaultFrameSprite();
            if (portraitFrameImage != null)
            {
                Sprite frameSprite = profile != null && profile.PortraitFrameOverride != null
                    ? profile.PortraitFrameOverride
                    : defaultFrameSprite;
                if (frameSprite != null)
                {
                    portraitFrameImage.sprite = frameSprite;
                }
                portraitFrameImage.color = PortraitFrameColor;
            }

            UpdateWardrobeAccessoryLayers(profile, factionColor);

            if (playerNameText != null) playerNameText.text = safeName;
            if (outfitNameText != null) outfitNameText.text = safeOutfit;
            if (hostCrownObject != null) hostCrownObject.SetActive(isHost);
            if (selfTagObject != null) selfTagObject.SetActive(isSelf);
            SyncWardrobeHover();

            CacheRects();
            ApplyAnimatedState(hoverProgress);
        }

        private void CaptureDefaultFrameSprite()
        {
            if (defaultFrameCaptured || portraitFrameImage == null) return;
            defaultFrameSprite = portraitFrameImage.sprite;
            defaultFrameCaptured = true;
        }

        private void UpdateWardrobeAccessoryLayers(CharacterAppearanceProfile profile, Color factionColor)
        {
            bool empty = profile == null || profile.IsEmptyOutfit;
            string slotName = empty ? string.Empty : profile.AccessorySlotName;
            bool slot0 = !empty && string.Equals(slotName, "Slot 0", StringComparison.Ordinal);
            bool slot1 = !empty && string.Equals(slotName, "Slot 1", StringComparison.Ordinal);
            bool slot2 = !empty && string.Equals(slotName, "Slot 2", StringComparison.Ordinal);
            bool slot3 = !empty && string.Equals(slotName, "Slot 3", StringComparison.Ordinal);

            SetImageActive(previewSportScarf, slot0);
            SetImageActive(previewSportCap, slot0);
            SetImageActive(previewSportVisor, slot1);
            SetImageActive(previewHeadset, slot2);
            SetImageActive(previewMedalSash, slot3);

            bool hasStaticPreview = false;
            if (accessoryPreviews != null)
            {
                for (int i = 0; i < accessoryPreviews.Length; i++)
                {
                    bool active = profile != null && accessoryPreviews[i].profile == profile && accessoryPreviews[i].image != null;
                    SetImageActive(accessoryPreviews[i].image, active);
                    hasStaticPreview |= active;
                }
            }

            PortraitOverlayLayer[] layers = profile != null ? profile.PortraitOverlayLayers : null;
            bool showExtra = !hasStaticPreview
                && !empty
                && !slot0
                && !slot1
                && !slot2
                && !slot3
                && layers != null
                && layers.Length > 0
                && layers[0].Sprite != null;
            if (extraAccessoryPreview != null && showExtra)
            {
                PortraitOverlayLayer layer = layers[0];
                RectTransform rt = extraAccessoryPreview.rectTransform;
                Vector2 half = layer.NormalizedSize * 0.5f;
                rt.anchorMin = layer.NormalizedCenter - half;
                rt.anchorMax = layer.NormalizedCenter + half;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                rt.localRotation = Quaternion.Euler(0f, 0f, layer.RotationZ);
                rt.localScale = Vector3.one;
                extraAccessoryPreview.sprite = layer.Sprite;
                extraAccessoryPreview.color = layer.UseFactionTint ? factionColor : Color.white;
            }
            SetImageActive(extraAccessoryPreview, showExtra);
        }

        private static void SetImageActive(Image image, bool active)
        {
            if (image == null) return;
            if (image.gameObject.activeSelf != active)
            {
                image.gameObject.SetActive(active);
            }
        }

        private void Update()
        {
            float targetHover = (isHovered || isSelected) ? 1f : 0f;
            if (!animDirty && pasteTimer <= 0f && Mathf.Approximately(hoverProgress, targetHover))
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            if (pasteTimer > 0f)
            {
                pasteTimer = Mathf.Max(0f, pasteTimer - dt);
            }

            float speed = 1f - Mathf.Exp(-14f * dt);
            hoverProgress = Mathf.Abs(hoverProgress - targetHover) < 0.004f
                ? targetHover
                : Mathf.Lerp(hoverProgress, targetHover, speed);

            ApplyAnimatedState(hoverProgress);
            if (pasteTimer <= 0f && Mathf.Approximately(hoverProgress, targetHover))
            {
                animDirty = false;
            }
        }

        private void ApplyAnimatedState(float hover)
        {
            CacheRects();

            if (cachedOccupied)
            {
                float rot = Mathf.Lerp(baseTiltDeg, 0f, hover);
                float liftY = Mathf.Lerp(0f, 4f, hover);
                float scale = Mathf.Lerp(1f, 1.035f, hover);
                float alpha = 1f;

                if (pasteTimer > 0f)
                {
                    float t = 1f - Mathf.Clamp01(pasteTimer / PasteDuration);
                    float inv = 1f - t;
                    float easeOut = 1f - inv * inv * inv;
                    rot = Mathf.Lerp(baseTiltDeg * 2f, rot, easeOut);
                    liftY = Mathf.Lerp(10f, liftY, easeOut);
                    scale = Mathf.Lerp(1.10f, scale, easeOut);
                    alpha = Mathf.Lerp(0.70f, 1f, easeOut);
                }

                if (occupiedRect != null)
                {
                    occupiedRect.anchoredPosition = new Vector2(0f, liftY);
                    occupiedRect.localEulerAngles = new Vector3(0f, 0f, rot);
                    occupiedRect.localScale = new Vector3(scale, scale, 1f);
                }

                if (occupiedCanvasGroup != null)
                {
                    occupiedCanvasGroup.alpha = alpha;
                }

                if (swapCueGroup != null)
                {
                    swapCueGroup.alpha = (cachedCanClick && !cachedIsSelf) ? hover : 0f;
                }
            }
            else
            {
                float activeHover = cachedCanClick ? hover : 0f;
                int clamped = Mathf.Clamp(seatIndex, 0, FactionColors.Length - 1);

                if (emptyPadRect != null)
                {
                    float scale = Mathf.Lerp(1f, 1.03f, activeHover);
                    emptyPadRect.localEulerAngles = Vector3.zero;
                    emptyPadRect.localScale = new Vector3(scale, scale, 1f);
                }

                if (emptyDashedImage != null)
                {
                    emptyDashedImage.color = Color.Lerp(EmptyBorderRest, FactionColors[clamped], activeHover);
                }

                if (emptyFillImage != null)
                {
                    emptyFillImage.color = Color.Lerp(EmptyFillRest, EmptyFillHover, activeHover);
                }

                if (emptyHintText != null)
                {
                    emptyHintText.color = Color.Lerp(InkMutedColor, InkPrimaryColor, activeHover);
                }

                if (swapCueGroup != null)
                {
                    swapCueGroup.alpha = 0f;
                }
            }
        }
    }
}
