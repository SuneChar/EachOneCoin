using System;
using System.Collections.Generic;
using System.Text;
using EachOneCoin.Gameplay;
using EachOneCoin.Gameplay.Boot;
using EachOneCoin.Gameplay.UI;
using EachOneCoin.Networking;
using kcp2k;
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class LanRoomUI : MonoBehaviour
{
    private const int PaneIdle = 0;
    private const int PaneHost = 1;
    private const int PaneScan = 2;
    private const int PaneGuest = 3;

    private const float StampNoticeDuration = 3.0f;
    private const float StampNoticeFadeDuration = 0.8f;

    private static readonly string[] FallbackAppearanceNames = { "运动帽围巾", "遮阳帽", "运动耳机", "荣誉绶带" };
    private static readonly string[] FallbackAppearanceIds = { "slot_0", "slot_1", "slot_2", "slot_3" };
    private static readonly string[] FallbackSeatNames = { "玩家 1", "玩家 2", "玩家 3", "玩家 4" };

    private static readonly Color EmeraldColor = new Color(0.078f, 0.651f, 0.451f, 1f);
    private static readonly Color AmberColor = new Color(0.898f, 0.604f, 0.071f, 1f);
    private static readonly Color VermilionColor = new Color(0.878f, 0.196f, 0.275f, 1f);

    private IBootLanRoomHost host;
    private LanNetworkManager network;
    private LanRoomMapSelectView mapSelectView;
    private LanRoomPaperViewRefs paperRefs;
    private MatchDifficultyDropdownView difficultyView;
    private ArenaMapDefinition[] compatibleMaps = Array.Empty<ArenaMapDefinition>();
    private int lastNavigationMask = -1;
    private int lastPaneMode = -1;
    private int lastFoldMode = -1;
    private int lastMountedWardrobeSlot = -1;
    private float stampNoticeTimer;
    private bool paperListenersBound;
    private bool subscribedReturnCornerFold;
    private UnityAction[] seatClickCallbacks;
    private readonly StringBuilder seatsBuilder = new StringBuilder(192);
    private string lastSeatsText;
    private string lastGuestAddressText;
    private string lastGuestRawAddress;
    private ushort lastGuestPort;

    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text status;
    [SerializeField] private TMP_Text seats;
    [SerializeField] private Button hostButton;
    [SerializeField] private Button joinButton;
    [SerializeField] private Button fillButton;
    [SerializeField] private Button startButton;
    [SerializeField] private Button reconnectButton;
    [SerializeField] private TMP_Text fillLabel;
    [SerializeField] private TMP_InputField address;
    [SerializeField] private CharacterAppearanceCatalog appearanceCatalog;
    [SerializeField] private Button wardrobeButton;
    [SerializeField] private WardrobeUI wardrobe;
    [SerializeField] private LanQrUI qrUI;
    [SerializeField] private Button npcDifficultyButton;
    [SerializeField] private TMP_Text npcDifficultyLabel;

    private bool UsingGamepad => host != null
        ? host.UsingGamepad
        : (InputDeviceTracker.Instance != null && InputDeviceTracker.Instance.UsingGamepad);

    public void Initialize(IBootLanRoomHost owner)
    {
        host = owner;

        network = NetworkManager.singleton as LanNetworkManager;
        if (network == null)
        {
            var networkObject = new GameObject("LAN Network Manager");
            networkObject.SetActive(false);
            var transport = networkObject.AddComponent<KcpTransport>();
            network = networkObject.AddComponent<LanNetworkManager>();
            network.authenticator = networkObject.AddComponent<LanReconnectAuthenticator>();
            network.transport = transport;
            network.maxConnections = RoomState.Capacity * 2;
            network.autoCreatePlayer = false;
            network.dontDestroyOnLoad = true;
            networkObject.SetActive(true);
        }

        ArenaMapCatalog catalog = host != null ? host.MapCatalog : null;
        network.ConfigureMapCatalog(catalog);
        compatibleMaps = CollectCompatibleMaps(catalog);
        SyncLocalAppearanceToNetwork();
        difficultyView = panel != null ? panel.GetComponent<MatchDifficultyDropdownView>() : null;
        if (difficultyView != null)
        {
            difficultyView.RemoveListener(OnDifficultyChanged);
            difficultyView.AddListener(OnDifficultyChanged);
        }

        if (wardrobeButton != null)
        {
            wardrobeButton.onClick.RemoveListener(OpenWardrobe);
            wardrobeButton.onClick.AddListener(OpenWardrobe);
        }
        if (npcDifficultyButton != null)
        {
            npcDifficultyButton.onClick.RemoveListener(CycleNpcDifficulty);
            npcDifficultyButton.onClick.AddListener(CycleNpcDifficulty);
        }
        if (ResolveMapSelectView() != null && mapSelectView.Button != null)
        {
            mapSelectView.Button.onClick.RemoveListener(CycleSelectedMap);
            mapSelectView.Button.onClick.AddListener(CycleSelectedMap);
        }
        ResolvePaperRefs();
        if (qrUI != null)
        {
            qrUI.Initialize(network);
            qrUI.ScanError -= OnQrScanError;
            qrUI.ScanError += OnQrScanError;
            if (paperRefs != null) qrUI.BindPaperViews(paperRefs.ScanCameraRawImage, paperRefs.ScanStatusText);
        }
        BindPaperListeners();
        if (paperRefs != null && paperRefs.StampNoticeGroup != null)
        {
            paperRefs.StampNoticeGroup.alpha = 0f;
        }

        if (panel != null) panel.SetActive(false);
        if ((network.HasRecoverySession && !EachOneCoin.Gameplay.Replay.ReplaySelection.ReturnToList && !NetworkClient.active && !NetworkServer.active) || (network.HasSnapshot && NetworkClient.isConnected)) Open();
    }

    private void OnDestroy()
    {
        if (qrUI != null) qrUI.ScanError -= OnQrScanError;
        if (difficultyView != null) difficultyView.RemoveListener(OnDifficultyChanged);
        if (wardrobeButton != null)
            wardrobeButton.onClick.RemoveListener(OpenWardrobe);
        if (npcDifficultyButton != null)
            npcDifficultyButton.onClick.RemoveListener(CycleNpcDifficulty);
        if (mapSelectView != null && mapSelectView.Button != null)
            mapSelectView.Button.onClick.RemoveListener(CycleSelectedMap);
        UnbindPaperListeners();
    }

    public void Host()
    {
        if (SceneTransitionOverlay.BlocksGameplay) return;
        if (network != null) network.HostRoom();
    }

    public void Join()
    {
        if (SceneTransitionOverlay.BlocksGameplay) return;
        if (network != null && address != null) network.JoinRoom(address.text);
    }

    public void ToggleNpcFill()
    {
        if (network != null) network.SetNpcFill(!network.Snapshot.fillNpcs);
    }

    public void CycleNpcDifficulty()
    {
        if (network == null || !NetworkServer.active || !network.HasSnapshot || network.MatchStarted || !network.Snapshot.fillNpcs) return;
        NpcController.Difficulty current = NpcController.SanitizeDifficulty(network.Snapshot.npcDifficulty);
        NpcController.Difficulty next = NpcController.CycleDifficulty(current, 1);
        network.SetNpcDifficulty((byte)next);
    }

    private void OnDifficultyChanged(int ignored)
    {
        if (difficultyView == null || network == null || !NetworkServer.active || !network.HasSnapshot || network.MatchStarted) return;
        network.SetDifficultySettings(difficultyView.GetSettings());
    }

    public void CycleSelectedMap()
    {
        if (network == null || !NetworkServer.active || !network.HasSnapshot || network.MatchStarted) return;
        if (compatibleMaps == null || compatibleMaps.Length == 0) return;
        string currentId = network.Snapshot.selectedMapId;
        int currentIndex = FindCompatibleMapIndex(currentId);
        int nextIndex = currentIndex >= 0 ? (currentIndex + 1) % compatibleMaps.Length : 0;
        network.SetSelectedMap(compatibleMaps[nextIndex].MapId);
    }

    public static ArenaMapDefinition[] CollectCompatibleMaps(ArenaMapCatalog catalog)
    {
        if (catalog == null || catalog.Maps == null) return Array.Empty<ArenaMapDefinition>();
        var list = new List<ArenaMapDefinition>(catalog.Maps.Length);
        for (int i = 0; i < catalog.Maps.Length; i++)
        {
            var map = catalog.Maps[i];
            if (map != null && ArenaMapFingerprint.IsFixedProtocolCompatible(map)) list.Add(map);
        }
        return list.ToArray();
    }

    private LanRoomMapSelectView ResolveMapSelectView()
    {
        if (mapSelectView == null && panel != null)
            mapSelectView = panel.GetComponentInChildren<LanRoomMapSelectView>(true);
        return mapSelectView;
    }

    private LanRoomPaperViewRefs ResolvePaperRefs()
    {
        if (paperRefs == null && panel != null)
            paperRefs = panel.GetComponent<LanRoomPaperViewRefs>();
        return paperRefs;
    }

    private int FindCompatibleMapIndex(string mapId)
    {
        if (compatibleMaps == null || string.IsNullOrWhiteSpace(mapId)) return -1;
        for (int i = 0; i < compatibleMaps.Length; i++)
            if (string.Equals(compatibleMaps[i].MapId, mapId, StringComparison.Ordinal)) return i;
        return -1;
    }

    private string ResolveSelectedMapDisplayName()
    {
        string mapId = network != null && network.HasSnapshot ? network.Snapshot.selectedMapId : null;
        int index = FindCompatibleMapIndex(mapId);
        if (index >= 0) return FormatMapLabel(compatibleMaps[index]);
        if (compatibleMaps != null && compatibleMaps.Length > 0) return FormatMapLabel(compatibleMaps[0]);
        return "无可用地图";
    }

    private static string FormatMapLabel(ArenaMapDefinition map)
    {
        if (map == null) return "默认竞技场";
        return !string.IsNullOrWhiteSpace(map.DisplayName) ? map.DisplayName : map.name;
    }

    public void StartMatch()
    {
        if (SceneTransitionOverlay.BlocksGameplay) return;
        if (network != null) network.StartMovementTest();
    }

    public void Reconnect()
    {
        if (SceneTransitionOverlay.BlocksGameplay) return;
        if (network != null) network.Reconnect();
    }

    public void OpenWardrobe()
    {
        if (wardrobe == null || (network != null && network.MatchStarted)) return;
        if (panel != null) panel.SetActive(false);
        wardrobe.Open(true);
    }

    public void ReturnFromWardrobe()
    {
        if (panel == null) return;
        SyncLocalAppearanceToNetwork();
        panel.SetActive(true);
        lastNavigationMask = -1;
        lastSeatsText = null;
        lastGuestAddressText = null;
        lastGuestRawAddress = null;
        lastGuestPort = 0;
        GamepadNavigation.Configure(panel);
        bool usingGamepad = UsingGamepad;
        if (usingGamepad && wardrobeButton != null && wardrobeButton.gameObject.activeInHierarchy && wardrobeButton.IsInteractable() && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(wardrobeButton.gameObject);
        else
            GamepadNavigation.EnsureFocus(panel, usingGamepad);
    }

    public void Open()
    {
        SyncLocalAppearanceToNetwork();
        ResolvePaperRefs();
        if (qrUI != null && paperRefs != null)
        {
            qrUI.BindPaperViews(paperRefs.ScanCameraRawImage, paperRefs.ScanStatusText);
        }
        BindPaperListeners();
        if (host != null) host.SetLanRoomOpen(true);
        if (panel != null) panel.SetActive(true);
        lastNavigationMask = -1;
        lastSeatsText = null;
        lastGuestAddressText = null;
        lastGuestRawAddress = null;
        lastGuestPort = 0;
        lastPaneMode = -1;
        lastFoldMode = -1;
        lastMountedWardrobeSlot = -1;
        if (panel != null)
        {
            GamepadNavigation.Configure(panel);
            GamepadNavigation.EnsureFocus(panel, UsingGamepad);
        }
    }

    public void Close()
    {
        if (SceneTransitionOverlay.BlocksGameplay || (network != null && network.MatchStarted)) return;
        if (host != null && host.IsTransitionLocked) return;
        if (panel == null) return;

        if (qrUI != null && qrUI.IsScanning)
        {
            qrUI.CancelScan();
            return;
        }

        if (network != null && (NetworkClient.active || NetworkServer.active))
        {
            LeaveCurrentRoomToIdle();
            return;
        }

        if (host != null && Application.isPlaying)
        {
            host.RequestCloseLanRoom(CloseImmediate);
            return;
        }
        CloseImmediate();
    }

    public void LeaveCurrentRoomToIdle()
    {
        if (SceneTransitionOverlay.BlocksGameplay || (network != null && network.MatchStarted)) return;
        if (network == null) return;
        if (NetworkClient.active || NetworkServer.active)
        {
            network.LeaveRoom();
            ShowStampNotice("已离开房间");
        }
    }

    private void CloseImmediate()
    {
        if (panel != null) panel.SetActive(false);
        if (host != null) host.SetLanRoomOpen(false);
    }

    private void LateUpdate()
    {
        if (panel != null && panel.activeInHierarchy)
            GamepadNavigation.EnsureFocus(panel, UsingGamepad);
    }

    private void Update()
    {
        if (panel == null || !panel.activeSelf || network == null) return;

        if (status != null) status.text = network.Status;

        bool active = NetworkClient.active || NetworkServer.active;
        bool isHostPane = NetworkServer.active && network.HasSnapshot;
        bool isHosting = isHostPane && !network.MatchStarted;
        bool isGuest = !NetworkServer.active && NetworkClient.isConnected && network.HasSnapshot;
        bool isScanning = qrUI != null && qrUI.IsScanning;

        if (hostButton != null) hostButton.interactable = !active;
        if (joinButton != null) joinButton.interactable = !active;
        if (address != null) address.interactable = !active;
        if (reconnectButton != null) reconnectButton.interactable = !active && network.HasRecoverySession;
        if (fillButton != null) fillButton.interactable = isHosting;
        if (startButton != null)
        {
            startButton.interactable = isHosting;
            if (paperRefs != null && startButton.gameObject.activeSelf != isHostPane)
            {
                startButton.gameObject.SetActive(isHostPane);
            }
        }
        if (wardrobeButton != null) wardrobeButton.interactable = wardrobe != null && !network.MatchStarted;
        if (npcDifficultyButton != null)
            npcDifficultyButton.interactable = isHosting && network.Snapshot.fillNpcs;
        bool difficultyEditable = isHosting;
        if (difficultyView != null && difficultyView.IsConfigured)
        {
            difficultyView.SetInteractable(difficultyEditable, network.HasSnapshot && network.Snapshot.fillNpcs);
            if (network.HasSnapshot)
            {
                var roomSnapshot = network.Snapshot;
                var settings = new EachOneCoin.MatchDifficultySettings
                {
                    paint = (EachOneCoin.PaintDifficulty)roomSnapshot.paintDifficulty,
                    coins = (EachOneCoin.CoinDifficulty)roomSnapshot.coinDifficulty,
                    health = (EachOneCoin.HealthDifficulty)roomSnapshot.healthDifficulty,
                    npcDifficulty = roomSnapshot.npcDifficulty
                };
                difficultyView.SetSettings(settings);
            }
            else
            {
                difficultyView.SetSettings(EachOneCoin.MatchDifficultySettings.Default);
            }
        }
        var mapView = ResolveMapSelectView();
        if (mapView != null && mapView.Button != null)
            mapView.Button.interactable = isHosting && compatibleMaps != null && compatibleMaps.Length > 1;

        int paneMode = isHostPane ? PaneHost : (isGuest ? PaneGuest : (isScanning ? PaneScan : PaneIdle));
        UpdatePaperPanes(paneMode, active, isScanning);
        UpdateStatusDot(paneMode, active, isScanning);
        UpdateStampNotice();
        UpdateDifficultyDiamonds();
        UpdateScanBeam(paneMode);

        if (fillLabel != null)
            fillLabel.text = network.HasSnapshot && network.Snapshot.fillNpcs ? "空位补 AI：开启" : "空位补 AI：关闭";
        if (npcDifficultyLabel != null)
        {
            NpcController.Difficulty diff = network.HasSnapshot
                ? NpcController.SanitizeDifficulty(network.Snapshot.npcDifficulty)
                : NpcController.SanitizeDifficulty(EachOneCoin.MatchDifficultySettings.Default.npcDifficulty);
            npcDifficultyLabel.text = "AI 难度：" + NpcController.DifficultyName(diff);
        }
        if (mapView != null && mapView.Label != null)
            mapView.Label.text = "地图：" + ResolveSelectedMapDisplayName();

        UpdateSeatStickyViews();
        UpdateLegacySeatsText();

        int navigationMask = (hostButton != null && hostButton.interactable ? 1 : 0)
            | (joinButton != null && joinButton.interactable ? 2 : 0)
            | (fillButton != null && fillButton.interactable ? 4 : 0)
            | (startButton != null && startButton.interactable ? 8 : 0)
            | (reconnectButton != null && reconnectButton.interactable ? 16 : 0)
            | (wardrobeButton != null && wardrobeButton.interactable ? 32 : 0)
            | (npcDifficultyButton != null && npcDifficultyButton.interactable ? 64 : 0)
            | (mapView != null && mapView.Button != null && mapView.Button.interactable ? 128 : 0)
            | (difficultyView != null && difficultyView.IsConfigured && difficultyEditable ? 256 : 0)
            | (difficultyView != null && difficultyView.IsConfigured && difficultyEditable && network.Snapshot.fillNpcs ? 512 : 0)
            | (paneMode << 10);
        if (lastNavigationMask != navigationMask)
        {
            lastNavigationMask = navigationMask;
            GamepadNavigation.Configure(panel);
        }
    }

    private void UpdatePaperPanes(int paneMode, bool networkActive, bool isScanning)
    {
        if (paperRefs == null) return;

        if (lastPaneMode != paneMode)
        {
            lastPaneMode = paneMode;
            if (paperRefs.IdlePaneRoot != null) paperRefs.IdlePaneRoot.SetActive(paneMode == PaneIdle);
            if (paperRefs.HostPaneRoot != null) paperRefs.HostPaneRoot.SetActive(paneMode == PaneHost);
            if (paperRefs.ScanPaneRoot != null) paperRefs.ScanPaneRoot.SetActive(paneMode == PaneScan);
            if (paperRefs.GuestPaneRoot != null) paperRefs.GuestPaneRoot.SetActive(paneMode == PaneGuest);
            if (paperRefs.QrStickerRoot != null) paperRefs.QrStickerRoot.SetActive(paneMode == PaneHost);

            if (paperRefs.TicketBandTitleText != null)
            {
                switch (paneMode)
                {
                    case PaneHost: paperRefs.TicketBandTitleText.text = "房间邀请函"; break;
                    case PaneScan: paperRefs.TicketBandTitleText.text = "扫码检票口"; break;
                    case PaneGuest: paperRefs.TicketBandTitleText.text = "访客入场券"; break;
                    default: paperRefs.TicketBandTitleText.text = "派对入场券"; break;
                }
            }

            if (paperRefs.TicketBandCodeText != null)
            {
                switch (paneMode)
                {
                    case PaneHost: paperRefs.TicketBandCodeText.text = "HOST QR"; break;
                    case PaneScan: paperRefs.TicketBandCodeText.text = "SCANNER"; break;
                    case PaneGuest: paperRefs.TicketBandCodeText.text = "JOINED"; break;
                    default: paperRefs.TicketBandCodeText.text = "LAN · 4P"; break;
                }
            }

            if (paperRefs.FooterHintText != null)
            {
                switch (paneMode)
                {
                    case PaneHost: paperRefs.FooterHintText.text = "点击自己便利贴右上角可随时换装 · 点击席位可自由换位"; break;
                    case PaneScan: paperRefs.FooterHintText.text = "将房主二维码置于框内 · 按 Esc 取消扫码"; break;
                    case PaneGuest: paperRefs.FooterHintText.text = "点击自己便利贴右上角可随时换装 · 等待房主开始对局"; break;
                    default: paperRefs.FooterHintText.text = "建房或输入地址加入 · 点击左上折角或按 Esc 返回"; break;
                }
            }
        }

        if (paneMode == PaneGuest)
        {
            if (paperRefs.GuestAddressText != null)
            {
                string rawAddr = string.IsNullOrWhiteSpace(network.networkAddress) ? "localhost" : network.networkAddress;
                ushort port = network.transport is KcpTransport kcp ? kcp.port : (ushort)0;
                if (lastGuestAddressText == null
                    || !string.Equals(lastGuestRawAddress, rawAddr, StringComparison.Ordinal)
                    || lastGuestPort != port)
                {
                    lastGuestRawAddress = rawAddr;
                    lastGuestPort = port;
                    lastGuestAddressText = port > 0 ? rawAddr + ":" + port : rawAddr;
                    paperRefs.GuestAddressText.text = lastGuestAddressText;
                }
            }
            if (paperRefs.GuestLeaveButton != null)
                paperRefs.GuestLeaveButton.interactable = !network.MatchStarted;
        }

        int foldMode = networkActive ? 1 : (isScanning ? 2 : 0);
        if (lastFoldMode != foldMode)
        {
            lastFoldMode = foldMode;
            if (paperRefs.ReturnFoldMainLabel != null)
            {
                paperRefs.ReturnFoldMainLabel.text = foldMode == 1 ? "离开" : (foldMode == 2 ? "取消" : "返回");
            }
            if (paperRefs.ReturnFoldSubLabel != null)
            {
                paperRefs.ReturnFoldSubLabel.text = foldMode == 1 ? "ROOM" : (foldMode == 2 ? "SCAN" : "MAIN");
            }
        }
    }

    private void UpdateStatusDot(int paneMode, bool networkActive, bool isScanning)
    {
        if (paperRefs == null || paperRefs.StatusDotImage == null) return;

        Color targetColor;
        if (paneMode == PaneHost || paneMode == PaneGuest)
        {
            targetColor = EmeraldColor;
        }
        else if (IsErrorStatus(network.Status))
        {
            targetColor = VermilionColor;
        }
        else
        {
            targetColor = AmberColor;
        }

        if (paperRefs.StatusDotImage.color != targetColor)
        {
            paperRefs.StatusDotImage.color = targetColor;
        }
    }

    private static bool IsErrorStatus(string statusText)
    {
        if (string.IsNullOrEmpty(statusText)) return false;
        return statusText.IndexOf("失败", StringComparison.Ordinal) >= 0
            || statusText.IndexOf("超时", StringComparison.Ordinal) >= 0
            || statusText.IndexOf("已满", StringComparison.Ordinal) >= 0
            || statusText.IndexOf("不匹配", StringComparison.Ordinal) >= 0
            || statusText.IndexOf("无效", StringComparison.Ordinal) >= 0
            || statusText.IndexOf("失效", StringComparison.Ordinal) >= 0;
    }

    private void OnQrScanError(string errorMessage)
    {
        if (!string.IsNullOrEmpty(errorMessage))
        {
            ShowStampNotice(errorMessage);
        }
    }

    private void ShowStampNotice(string message)
    {
        if (paperRefs == null) return;
        if (paperRefs.StampNoticeText != null) paperRefs.StampNoticeText.text = message ?? string.Empty;
        stampNoticeTimer = StampNoticeDuration;
        if (paperRefs.StampNoticeGroup != null) paperRefs.StampNoticeGroup.alpha = 1f;
    }

    private void UpdateStampNotice()
    {
        if (paperRefs == null || paperRefs.StampNoticeGroup == null) return;
        if (stampNoticeTimer <= 0f)
        {
            if (paperRefs.StampNoticeGroup.alpha > 0f) paperRefs.StampNoticeGroup.alpha = 0f;
            return;
        }

        stampNoticeTimer = Mathf.Max(0f, stampNoticeTimer - Time.unscaledDeltaTime);
        paperRefs.StampNoticeGroup.alpha = stampNoticeTimer < StampNoticeFadeDuration
            ? Mathf.Clamp01(stampNoticeTimer / StampNoticeFadeDuration)
            : 1f;
    }

    private void UpdateScanBeam(int paneMode)
    {
        if (paneMode != PaneScan || paperRefs == null || paperRefs.ScanBeamRect == null) return;
        float phase = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * (Mathf.PI * 2f / 2.1f));
        float y = Mathf.Lerp(50f, -50f, phase);
        paperRefs.ScanBeamRect.anchoredPosition = new Vector2(0f, y);
    }

    private void UpdateDifficultyDiamonds()
    {
        if (difficultyView != null && difficultyView.HasPaperViews) return;
        if (paperRefs == null || paperRefs.DifficultyDiamondIcons == null) return;
        Image[] icons = paperRefs.DifficultyDiamondIcons;
        if (icons.Length == 0) return;

        bool fillEnabled = network.HasSnapshot && network.Snapshot.fillNpcs;
        NpcController.Difficulty diff = network.HasSnapshot
            ? NpcController.SanitizeDifficulty(network.Snapshot.npcDifficulty)
            : NpcController.SanitizeDifficulty(EachOneCoin.MatchDifficultySettings.Default.npcDifficulty);

        int litCount;
        Color activeColor;
        switch (diff)
        {
            case NpcController.Difficulty.Easy:
                litCount = 1;
                activeColor = EmeraldColor;
                break;
            case NpcController.Difficulty.Hard:
                litCount = 3;
                activeColor = VermilionColor;
                break;
            default:
                litCount = 2;
                activeColor = AmberColor;
                break;
        }

        Color targetColor = fillEnabled
            ? activeColor
            : new Color(activeColor.r, activeColor.g, activeColor.b, 0.38f);

        int count = Mathf.Min(3, icons.Length);
        for (int i = 0; i < count; i++)
        {
            if (icons[i] == null) continue;
            bool shouldShow = i < litCount;
            if (icons[i].gameObject.activeSelf != shouldShow)
            {
                icons[i].gameObject.SetActive(shouldShow);
            }
            if (shouldShow && icons[i].color != targetColor)
            {
                icons[i].color = targetColor;
            }
        }
    }

    private void UpdateSeatStickyViews()
    {
        if (paperRefs == null || paperRefs.SeatSlots == null || paperRefs.SeatSlots.Length == 0) return;
        LanRoomSeatStickyView[] slots = paperRefs.SeatSlots;
        int count = Mathf.Min(RoomState.Capacity, slots.Length);

        if (!network.HasSnapshot)
        {
            for (int i = 0; i < count; i++)
            {
                if (slots[i] != null)
                {
                    slots[i].BindEmpty(i, false, false);
                    slots[i].AttachWardrobeBadge(null);
                }
            }
            if (wardrobeButton != null && wardrobeButton.gameObject.activeSelf)
            {
                wardrobeButton.gameObject.SetActive(false);
            }
            lastMountedWardrobeSlot = -1;
            return;
        }

        RoomSnapshot snapshot = network.Snapshot;
        int ownSlot = Mathf.Clamp(snapshot.ownSlot, 0, RoomState.Capacity - 1);
        int hostSlot = Mathf.Clamp(snapshot.hostSlot, 0, RoomState.Capacity - 1);
        bool canSwitchSeat = NetworkClient.isConnected && !network.MatchStarted;

        for (int i = 0; i < count; i++)
        {
            LanRoomSeatStickyView view = slots[i];
            if (view == null) continue;

            bool occupied = (snapshot.occupiedMask & (1 << i)) != 0;
            bool isSelf = i == ownSlot;
            bool isHost = i == hostSlot;
            bool canClickSeat = canSwitchSeat && !isSelf;

            if (occupied)
            {
                string customName = snapshot.NameAt(i);
                string displayName = !string.IsNullOrEmpty(customName)
                    ? customName
                    : (isHost ? "房主" : FallbackSeatNames[i]);
                byte appIndex = snapshot.AppearanceAt(i);
                CharacterAppearanceProfile profile = ResolveAppearanceProfile(appIndex);
                string outfitName = appIndex != RoomState.UnspecifiedAppearance
                    ? ResolveAppearanceName(appIndex)
                    : string.Empty;
                view.BindOccupied(i, displayName, outfitName, profile, isHost, isSelf, canClickSeat);
            }
            else
            {
                view.BindEmpty(i, snapshot.fillNpcs, canClickSeat);
            }

            if (paperRefs.WardrobeBadgeView != null)
            {
                view.AttachWardrobeBadge(occupied && isSelf ? paperRefs.WardrobeBadgeView : null);
            }
        }

        if (wardrobeButton != null && !wardrobeButton.gameObject.activeSelf)
        {
            wardrobeButton.gameObject.SetActive(true);
        }
        MountWardrobeButtonToSlot(ownSlot);
    }

    private void MountWardrobeButtonToSlot(int slotIndex)
    {
        if (wardrobeButton == null || paperRefs == null || paperRefs.SeatSlots == null) return;
        if (slotIndex < 0 || slotIndex >= paperRefs.SeatSlots.Length) return;
        if (lastMountedWardrobeSlot == slotIndex) return;

        LanRoomSeatStickyView targetView = paperRefs.SeatSlots[slotIndex];
        RectTransform mount = targetView != null ? targetView.WardrobeBadgeMount : null;
        if (mount == null) return;

        lastMountedWardrobeSlot = slotIndex;
        RectTransform buttonRect = wardrobeButton.GetComponent<RectTransform>();
        if (buttonRect != null)
        {
            buttonRect.SetParent(mount, false);
            buttonRect.anchorMin = new Vector2(1f, 1f);
            buttonRect.anchorMax = new Vector2(1f, 1f);
            buttonRect.pivot = new Vector2(1f, 1f);
            buttonRect.anchoredPosition = Vector2.zero;
            buttonRect.localScale = Vector3.one;
            buttonRect.localRotation = Quaternion.identity;
        }
    }

    private void UpdateLegacySeatsText()
    {
        if (!network.HasSnapshot)
        {
            SetSeatsText("尚未进入房间");
            return;
        }

        var snapshot = network.Snapshot;
        int hostSlot = Mathf.Clamp(snapshot.hostSlot, 0, RoomState.Capacity - 1);
        seatsBuilder.Length = 0;
        for (int i = 0; i < RoomState.Capacity; i++)
        {
            bool occupied = (snapshot.occupiedMask & (1 << i)) != 0;
            seatsBuilder.Append("席位 ").Append(i + 1).Append("：");
            if (occupied)
            {
                string customName = snapshot.NameAt(i);
                if (!string.IsNullOrEmpty(customName))
                {
                    seatsBuilder.Append(customName);
                    if (i == hostSlot) seatsBuilder.Append("（房主）");
                }
                else
                {
                    seatsBuilder.Append(i == hostSlot ? "房主" : "玩家");
                }
                byte appearanceIndex = snapshot.AppearanceAt(i);
                if (appearanceIndex != RoomState.UnspecifiedAppearance)
                    seatsBuilder.Append(" · ").Append(ResolveAppearanceName(appearanceIndex));
                if (snapshot.ownSlot == i)
                    seatsBuilder.Append("（你）");
            }
            else
            {
                seatsBuilder.Append(snapshot.fillNpcs ? "空位（将补 NPC）" : "空位");
            }
            seatsBuilder.Append('\n');
        }
        SetSeatsText(seatsBuilder.ToString());
    }

    private void OnSeatClicked(int targetSlot)
    {
        if (network == null || !NetworkClient.isConnected || !network.HasSnapshot || network.MatchStarted) return;
        if (targetSlot < 0 || targetSlot >= RoomState.Capacity) return;
        if (targetSlot == network.Snapshot.ownSlot) return;
        network.RequestMoveSeat((byte)targetSlot);
    }

    private void BindPaperListeners()
    {
        if (paperListenersBound || paperRefs == null) return;
        paperListenersBound = true;

        if (paperRefs.ReturnCornerFold != null)
        {
            bool hasPersistentClick = paperRefs.ReturnCornerFold.Button != null
                && paperRefs.ReturnCornerFold.Button.onClick.GetPersistentEventCount() > 0;
            if (!hasPersistentClick)
            {
                paperRefs.ReturnCornerFold.Clicked += Close;
                subscribedReturnCornerFold = true;
            }
        }
        if (paperRefs.GuestLeaveButton != null)
        {
            paperRefs.GuestLeaveButton.onClick.AddListener(LeaveCurrentRoomToIdle);
        }
        if (paperRefs.SeatSlots != null && paperRefs.SeatSlots.Length > 0)
        {
            seatClickCallbacks = new UnityAction[paperRefs.SeatSlots.Length];
            for (int i = 0; i < paperRefs.SeatSlots.Length; i++)
            {
                LanRoomSeatStickyView view = paperRefs.SeatSlots[i];
                if (view == null || view.SeatButton == null) continue;
                int slotIndex = i;
                UnityAction callback = () => OnSeatClicked(slotIndex);
                seatClickCallbacks[i] = callback;
                view.SeatButton.onClick.AddListener(callback);
            }
        }
    }

    private void UnbindPaperListeners()
    {
        if (!paperListenersBound) return;
        paperListenersBound = false;

        if (paperRefs != null)
        {
            if (subscribedReturnCornerFold && paperRefs.ReturnCornerFold != null)
            {
                paperRefs.ReturnCornerFold.Clicked -= Close;
            }
            subscribedReturnCornerFold = false;
            if (paperRefs.GuestLeaveButton != null)
            {
                paperRefs.GuestLeaveButton.onClick.RemoveListener(LeaveCurrentRoomToIdle);
            }
            if (paperRefs.SeatSlots != null && seatClickCallbacks != null)
            {
                int count = Mathf.Min(paperRefs.SeatSlots.Length, seatClickCallbacks.Length);
                for (int i = 0; i < count; i++)
                {
                    LanRoomSeatStickyView view = paperRefs.SeatSlots[i];
                    if (view != null && view.SeatButton != null && seatClickCallbacks[i] != null)
                    {
                        view.SeatButton.onClick.RemoveListener(seatClickCallbacks[i]);
                    }
                }
            }
        }

        seatClickCallbacks = null;
    }

    private void SetSeatsText(string value)
    {
        if (string.Equals(lastSeatsText, value, StringComparison.Ordinal)) return;
        lastSeatsText = value;
        if (seats != null) seats.text = value;
    }

    private void SyncLocalAppearanceToNetwork()
    {
        if (network == null) return;
        network.SetLocalPlayerName(PlayerNameStore.LoadPlayerName());
        int catalogCount = appearanceCatalog != null && appearanceCatalog.Count > 0
            ? appearanceCatalog.Count
            : RoomState.DefaultAppearanceCount;
        network.ConfigureAppearanceCatalog(catalogCount);

        string savedId = CosmeticPreferenceStore.LoadSelectedAppearanceId();
        int preferredIndex = appearanceCatalog != null && appearanceCatalog.Count > 0
            ? appearanceCatalog.ResolveIndexOrDefault(savedId, 0)
            : ResolveFallbackIndex(savedId);
        network.SetLocalPreferredAppearance((byte)preferredIndex);
    }

    private CharacterAppearanceProfile ResolveAppearanceProfile(byte index)
    {
        if (appearanceCatalog == null || appearanceCatalog.Count <= 0 || index == RoomState.UnspecifiedAppearance)
            return null;
        return appearanceCatalog.GetProfile(index);
    }

    private string ResolveAppearanceName(byte index)
    {
        if (appearanceCatalog != null && appearanceCatalog.Count > 0)
            return appearanceCatalog.GetDisplayName(index);
        return index < FallbackAppearanceNames.Length ? FallbackAppearanceNames[index] : "装扮 " + (index + 1);
    }

    private static int ResolveFallbackIndex(string appearanceId)
    {
        for (int i = 0; i < FallbackAppearanceIds.Length; i++)
        {
            if (string.Equals(FallbackAppearanceIds[i], appearanceId, StringComparison.Ordinal))
                return i;
        }
        return 0;
    }
}
