using EachOneCoin.Gameplay.Boot;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.UI
{
    public sealed class LanRoomPaperViewRefs : MonoBehaviour
    {
        [SerializeField] private RectTransform stageBox;
        [SerializeField] private BootProportionalStageFitter stageFitter;
        [SerializeField] private BootCornerFoldView returnCornerFold;
        [SerializeField] private TMP_Text returnFoldMainLabel;
        [SerializeField] private TMP_Text returnFoldSubLabel;
        [SerializeField] private Image statusDotImage;
        [SerializeField] private LanRoomSeatStickyView[] seatSlots;
        [SerializeField] private TMP_Text ticketBandTitleText;
        [SerializeField] private TMP_Text ticketBandCodeText;
        [SerializeField] private GameObject idlePaneRoot;
        [SerializeField] private GameObject hostPaneRoot;
        [SerializeField] private GameObject scanPaneRoot;
        [SerializeField] private GameObject guestPaneRoot;
        [SerializeField] private GameObject qrStickerRoot;
        [SerializeField] private TMP_Text guestAddressText;
        [SerializeField] private Button guestLeaveButton;
        [SerializeField] private TMP_Text stampNoticeText;
        [SerializeField] private CanvasGroup stampNoticeGroup;
        [SerializeField] private Image[] difficultyDiamondIcons;
        [SerializeField] private TMP_Text footerHintText;
        [SerializeField] private GameObject legacyBridgeRoot;
        [SerializeField] private RawImage scanCameraRawImage;
        [SerializeField] private TMP_Text scanStatusText;
        [SerializeField] private RectTransform scanBeamRect;
        [SerializeField] private LanWardrobeBadgeView wardrobeBadgeView;

        public RectTransform StageBox => stageBox;
        public BootProportionalStageFitter StageFitter => stageFitter;
        public BootCornerFoldView ReturnCornerFold => returnCornerFold;
        public TMP_Text ReturnFoldMainLabel => returnFoldMainLabel;
        public TMP_Text ReturnFoldSubLabel => returnFoldSubLabel;
        public Image StatusDotImage => statusDotImage;
        public LanRoomSeatStickyView[] SeatSlots => seatSlots;
        public TMP_Text TicketBandTitleText => ticketBandTitleText;
        public TMP_Text TicketBandCodeText => ticketBandCodeText;
        public GameObject IdlePaneRoot => idlePaneRoot;
        public GameObject HostPaneRoot => hostPaneRoot;
        public GameObject ScanPaneRoot => scanPaneRoot;
        public GameObject GuestPaneRoot => guestPaneRoot;
        public GameObject QrStickerRoot => qrStickerRoot;
        public TMP_Text GuestAddressText => guestAddressText;
        public Button GuestLeaveButton => guestLeaveButton;
        public TMP_Text StampNoticeText => stampNoticeText;
        public CanvasGroup StampNoticeGroup => stampNoticeGroup;
        public Image[] DifficultyDiamondIcons => difficultyDiamondIcons;
        public TMP_Text FooterHintText => footerHintText;
        public GameObject LegacyBridgeRoot => legacyBridgeRoot;
        public RawImage ScanCameraRawImage => scanCameraRawImage;
        public TMP_Text ScanStatusText => scanStatusText;
        public RectTransform ScanBeamRect => scanBeamRect;
        public LanWardrobeBadgeView WardrobeBadgeView => wardrobeBadgeView;
    }
}
