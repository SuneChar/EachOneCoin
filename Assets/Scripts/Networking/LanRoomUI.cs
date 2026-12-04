using System;
using System.Collections.Generic;
using System.Text;
using EachOneCoin.Gameplay;
using EachOneCoin.Networking;
using kcp2k;
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class LanRoomUI : MonoBehaviour
{
    private static readonly string[] FallbackAppearanceNames = { "运动帽围巾", "遮阳帽", "运动耳机", "荣誉绶带" };
    private static readonly string[] FallbackAppearanceIds = { "slot_0", "slot_1", "slot_2", "slot_3" };

    private BootMenu menu;
    private LanNetworkManager network;
    private LanRoomMapSelectView mapSelectView;
    private MatchDifficultyDropdownView difficultyView;
    private ArenaMapDefinition[] compatibleMaps = Array.Empty<ArenaMapDefinition>();
    private int lastNavigationMask = -1;
    private readonly StringBuilder seatsBuilder = new StringBuilder(192);
    private string lastSeatsText;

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

    public void Initialize(BootMenu owner)
    {
        menu = owner;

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

        network.ConfigureMapCatalog(owner.MapCatalog);
        compatibleMaps = CollectCompatibleMaps(owner.MapCatalog);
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
        if (qrUI != null) qrUI.Initialize(network);

        if (panel != null) panel.SetActive(false);
        if ((network.HasRecoverySession && !NetworkClient.active && !NetworkServer.active) || (network.HasSnapshot && NetworkClient.isConnected)) Open();
    }

    private void OnDestroy()
    {
        if (difficultyView != null) difficultyView.RemoveListener(OnDifficultyChanged);
        if (wardrobeButton != null)
            wardrobeButton.onClick.RemoveListener(OpenWardrobe);
        if (npcDifficultyButton != null)
            npcDifficultyButton.onClick.RemoveListener(CycleNpcDifficulty);
        if (mapSelectView != null && mapSelectView.Button != null)
            mapSelectView.Button.onClick.RemoveListener(CycleSelectedMap);
    }

    public void Host() => network.HostRoom();
    public void Join() => network.JoinRoom(address.text);
    public void ToggleNpcFill() => network.SetNpcFill(!network.Snapshot.fillNpcs);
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
    public void StartMatch() => network.StartMovementTest();
    public void Reconnect() => network.Reconnect();

    public void OpenWardrobe()
    {
        if (wardrobe == null || (network != null && network.MatchStarted)) return;
        if (panel != null) panel.SetActive(false);
        wardrobe.Open(true);
    }

    public void ReturnFromWardrobe()
    {
        if (panel == null) return;
        panel.SetActive(true);
        lastNavigationMask = -1;
        lastSeatsText = null;
        GamepadNavigation.Configure(panel);
        bool usingGamepad = InputDeviceTracker.Instance != null && InputDeviceTracker.Instance.UsingGamepad;
        if (usingGamepad && wardrobeButton != null && wardrobeButton.gameObject.activeInHierarchy && wardrobeButton.IsInteractable() && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(wardrobeButton.gameObject);
        else
            GamepadNavigation.EnsureFocus(panel, usingGamepad);
    }

    public void Open()
    {
        SyncLocalAppearanceToNetwork();
        menu.SetLanRoomOpen(true);
        panel.SetActive(true);
        lastNavigationMask = -1;
        lastSeatsText = null;
        GamepadNavigation.Configure(panel);
        GamepadNavigation.EnsureFocus(panel, InputDeviceTracker.Instance != null && InputDeviceTracker.Instance.UsingGamepad);
    }

    public void Close() { network.LeaveRoom(); panel.SetActive(false); menu.SetLanRoomOpen(false); }

    private void LateUpdate()
    {
        if (panel != null && panel.activeInHierarchy)
            GamepadNavigation.EnsureFocus(panel, InputDeviceTracker.Instance != null && InputDeviceTracker.Instance.UsingGamepad);
    }

    private void Update()
    {
        if (panel == null || !panel.activeSelf || network == null) return;
        status.text = network.Status;
        bool active = NetworkClient.active || NetworkServer.active;
        hostButton.interactable = !active; joinButton.interactable = !active; address.interactable = !active;
        reconnectButton.interactable = !active && network.HasRecoverySession;
        fillButton.interactable = NetworkServer.active && network.HasSnapshot && !network.MatchStarted;
        startButton.interactable = NetworkServer.active && network.HasSnapshot && !network.MatchStarted;
        if (wardrobeButton != null) wardrobeButton.interactable = wardrobe != null && !network.MatchStarted;
        if (npcDifficultyButton != null)
            npcDifficultyButton.interactable = NetworkServer.active && network.HasSnapshot && !network.MatchStarted && network.Snapshot.fillNpcs;
        bool difficultyEditable = NetworkServer.active && network.HasSnapshot && !network.MatchStarted;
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
            else difficultyView.SetSettings(EachOneCoin.MatchDifficultySettings.Default);
        }
        var mapView = ResolveMapSelectView();
        if (mapView != null && mapView.Button != null)
            mapView.Button.interactable = NetworkServer.active && network.HasSnapshot && !network.MatchStarted && compatibleMaps != null && compatibleMaps.Length > 1;

        int navigationMask = (hostButton.interactable ? 1 : 0) | (joinButton.interactable ? 2 : 0) | (fillButton.interactable ? 4 : 0) |
            (startButton.interactable ? 8 : 0) | (reconnectButton.interactable ? 16 : 0) |
            (wardrobeButton != null && wardrobeButton.interactable ? 32 : 0) |
            (npcDifficultyButton != null && npcDifficultyButton.interactable ? 64 : 0) |
            (mapView != null && mapView.Button != null && mapView.Button.interactable ? 128 : 0) |
            (difficultyView != null && difficultyView.IsConfigured && difficultyEditable ? 256 : 0);
        if (lastNavigationMask != navigationMask) { lastNavigationMask = navigationMask; GamepadNavigation.Configure(panel); }

        fillLabel.text = network.HasSnapshot && network.Snapshot.fillNpcs ? "空位补 NPC：开" : "空位补 NPC：关";
        if (npcDifficultyLabel != null)
        {
            NpcController.Difficulty diff = network.HasSnapshot
                ? NpcController.SanitizeDifficulty(network.Snapshot.npcDifficulty)
                : NpcController.Difficulty.Normal;
            npcDifficultyLabel.text = "AI 难度：" + NpcController.DifficultyName(diff) +
                (network.HasSnapshot && !network.Snapshot.fillNpcs ? "（补位关）" : "");
        }
        if (mapView != null && mapView.Label != null)
            mapView.Label.text = "地图：" + ResolveSelectedMapDisplayName();
        if (!network.HasSnapshot)
        {
            SetSeatsText("尚未进入房间");
            return;
        }

        var snapshot = network.Snapshot;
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
                    if (i == 0) seatsBuilder.Append("（房主）");
                }
                else
                {
                    seatsBuilder.Append(i == 0 ? "房主" : "玩家");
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
