using EachOneCoin.Gameplay;
using Mirror;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

namespace EachOneCoin.Networking
{
    public struct RoomSnapshot : NetworkMessage
    {
        public byte occupiedMask;
        public byte ownSlot;
        public byte hostSlot;
        public bool fillNpcs;
        public byte appearance0, appearance1, appearance2, appearance3;
        public byte npcDifficulty;
        public byte paintDifficulty, coinDifficulty, healthDifficulty;
        public string name0, name1, name2, name3;
        public string selectedMapId;
        public byte AppearanceAt(int slot) => slot == 0 ? appearance0 : slot == 1 ? appearance1 : slot == 2 ? appearance2 : appearance3;
        public string NameAt(int slot) => slot == 0 ? name0 : slot == 1 ? name1 : slot == 2 ? name2 : name3;
    }

    public struct RoomSnapshotRequest : NetworkMessage { }
    public struct NetworkMapSelection : NetworkMessage { public string mapId; public string fingerprint; }

    public sealed class LanNetworkManager : NetworkManager
    {
        private RoomState room;
        private ArenaMapCatalog mapCatalog;
        private string selectedMapId, selectedMapFingerprint;
        public bool HasNetworkMapSelection => !string.IsNullOrEmpty(selectedMapId) && !string.IsNullOrEmpty(selectedMapFingerprint);
        public void ConfigureMapCatalog(ArenaMapCatalog catalog) { mapCatalog = catalog; }

        public bool TryResolveNetworkMap(out ArenaMapDefinition result)
        {
            result = null;
            return HasNetworkMapSelection && mapCatalog != null &&
                mapCatalog.TryResolveNetworkMap(selectedMapId, selectedMapFingerprint, out result);
        }

        private void SendMapSelection(NetworkConnectionToClient conn)
        {
            if (conn != null && conn.isAuthenticated && HasNetworkMapSelection)
                conn.Send(new NetworkMapSelection { mapId = selectedMapId, fingerprint = selectedMapFingerprint });
        }
        private NetworkReplayTransfer replayTransfer;
        public void SendReplay(string path) { if (replayTransfer != null) replayTransfer.SendCompleted(path); }
        public System.Action<string> CaptureReplaySender() => replayTransfer != null ? replayTransfer.CaptureSendCallback() : null;
        public RoomSnapshot Snapshot { get; private set; }
        public bool HasSnapshot { get; private set; }
        public string Status { get; private set; } = "未连接";
        public int AppearanceCatalogCount { get; private set; } = RoomState.DefaultAppearanceCount;
        public byte LocalPreferredAppearanceIndex { get; private set; }
        public string LocalPlayerName { get; private set; } = string.Empty;
        private readonly byte[] matchAppearances = { 0, 1, 2, 3 };
        private readonly byte[] humanRequestedAppearances = new byte[RoomState.Capacity];
        public byte MatchAppearanceAt(int slot) => slot >= 0 && slot < RoomState.Capacity ? matchAppearances[slot] : (byte)0;
        public byte ServerAppearance(int slot) => room != null ? room.AppearanceAt(slot) : RoomState.UnspecifiedAppearance;
        public string ServerPlayerName(int slot) => room != null ? room.NameAt(slot) : string.Empty;
        private bool leaving;
        private float connectDeadline;
        private float oldConnectionRetryDeadline;
        private Coroutine oldConnectionRetryCoroutine;
        private readonly HashSet<int> movementReady = new HashSet<int>();
        private readonly HashSet<int> revealReady = new HashSet<int>();
        private bool revealStarted;
        private double revealScheduledTime;
        private readonly MatchRulesHandshake pendingRules = new MatchRulesHandshake();
        private readonly HashSet<int> reconnecting = new HashSet<int>();
        private readonly HashSet<int> voluntaryLeaving = new HashSet<int>();
        private readonly HashSet<int> returnedConnections = new HashSet<int>();
        private bool returningToRoom;
        public bool MatchFinished { get; private set; }
        public byte ReturnedMask { get; private set; }
        public bool LocalReturned => HasSnapshot && (ReturnedMask & (1 << LocalSlot)) != 0;
        private bool leaveAcknowledged;
        private bool recoveryStorageAvailable = true;
        private string savedAddress;
        private ushort savedPort = 7777;
        private ushort defaultPort = 7777;
        public bool IsReconnectAttempt { get; private set; }
        public string ReconnectToken { get; private set; }
        public bool HasRecoverySession => !string.IsNullOrEmpty(ReconnectToken) && !string.IsNullOrWhiteSpace(savedAddress);
        public bool ClientResuming { get; private set; }
        private float clientResumeDeadline;
        public float ClientResumeSeconds => ClientResuming ? Mathf.Max(0f, clientResumeDeadline - Time.realtimeSinceStartup) : 0f;
        public float ServerRemaining(int slot) => room != null ? (float)room.RemainingSeconds(slot, Time.realtimeSinceStartupAsDouble) : 0f;
        public bool IsGameplayReady(NetworkConnectionToClient conn) => conn != null && conn.isAuthenticated && movementReady.Contains(conn.connectionId) && !reconnecting.Contains(conn.connectionId);
        public bool IsSeatConnected(int slot) => room != null && room.IsConnected(slot);
        public bool CurrentFillNpcs => room != null && room.FillEmptyWithNpcs;
        public byte CurrentNpcDifficulty => room != null ? room.NpcDifficulty : (byte)1;
        public MatchDifficultySettings CurrentDifficultySettings => room != null ? room.DifficultySettings : MatchDifficultySettings.Default;
        public string CurrentSelectedMapId => room != null ? room.SelectedMapId : string.Empty;
        public byte CurrentHostSlot => room != null ? (byte)room.HostSlot : (byte)0;
        public byte HumanSeatMask
        {
            get { if (MatchStarted && MovementRunning) return MatchOccupied; byte mask = 0; if (room != null) for (int i = 0; i < RoomState.Capacity; i++) if (room.IsOccupied(i)) mask |= (byte)(1 << i); return mask; }
        }

        public override void Awake()
        {
            base.Awake();
            LocalPlayerName = PlayerNameStore.LoadPlayerName();
            replayTransfer = gameObject.AddComponent<NetworkReplayTransfer>();
            replayTransfer.Initialize(this);
            if (transport is kcp2k.KcpTransport kcp) defaultPort = kcp.port;
            if (ReconnectSessionStore.TryLoad(out var saved)) { savedAddress = saved.address; savedPort = saved.port == 0 ? defaultPort : saved.port; ReconnectToken = saved.token; Status = "发现可尝试恢复的对局"; }
        }
        public bool MatchStarted { get; private set; }
        public bool MovementRunning { get; private set; }
        public byte MatchOccupied { get; private set; }
        public bool MatchFillNpcs { get; private set; }
        public int LocalSlot => HasSnapshot ? Snapshot.ownSlot : 0;
        public int ServerSlot(int connectionId) => room != null ? room.SlotOf(connectionId) : -1;

        public void HostRoom()
        {
            if (NetworkClient.active || NetworkServer.active) return;
            leaving = false;
            ClearRecoverySession();
            if (transport is kcp2k.KcpTransport hostTransport) hostTransport.port = defaultPort;
            Status = "正在创建房间…";
            StartHost();
        }

        public void JoinRoom(string address) => JoinRoom(address, defaultPort);

        public void JoinRoom(string address, ushort port)
        {
            if (NetworkClient.active || NetworkServer.active) return;
            if (string.IsNullOrWhiteSpace(address)) { Status = "请输入房主 IP 地址"; return; }
            if (port == 0) { Status = "无效的端口"; return; }
            if (transport is kcp2k.KcpTransport clientTransport) clientTransport.port = port;
            leaving = false;
            ClearRecoverySession();
            networkAddress = address.Trim();
            Status = "正在连接…";
            connectDeadline = Time.realtimeSinceStartup + 12f;
            StartClient();
            StartCoroutine(CheckTimeout());
        }

        public void Reconnect()
        {
            if (NetworkClient.active || NetworkServer.active || !HasRecoverySession) return;
            if (oldConnectionRetryCoroutine != null)
            {
                StopCoroutine(oldConnectionRetryCoroutine);
                oldConnectionRetryCoroutine = null;
            }
            leaving = false; IsReconnectAttempt = true; ClientResuming = false;
            networkAddress = savedAddress;
            if (transport is kcp2k.KcpTransport reconnectTransport) reconnectTransport.port = savedPort;
            Status = "正在恢复原席位…";
            connectDeadline = Time.realtimeSinceStartup + 12f;
            StartClient(); StartCoroutine(CheckTimeout());
        }

        public void ConfigureAppearanceCatalog(int catalogCount)
        {
            if (catalogCount <= 0) return;
            AppearanceCatalogCount = catalogCount;
            if (room != null) room.ConfigureAppearances(AppearanceCatalogCount, true);
        }

        public void SetLocalPreferredAppearance(byte index)
        {
            LocalPreferredAppearanceIndex = index < AppearanceCatalogCount ? index : (byte)0;
            if (NetworkClient.isConnected && !MatchStarted) RequestSelectAppearance(LocalPreferredAppearanceIndex);
        }

        public void RequestSelectAppearance(byte index)
        {
            if (!NetworkClient.isConnected || MatchStarted) return;
            byte sanitized = index < AppearanceCatalogCount ? index : (byte)0;
            NetworkClient.Send(new SelectAppearanceRequest { appearanceIndex = sanitized });
        }

        public void SetLocalPlayerName(string playerName)
        {
            LocalPlayerName = PlayerNameStore.SanitizeForStorage(playerName);
            if (NetworkClient.isConnected && !MatchStarted) RequestSelectPlayerName(LocalPlayerName);
        }

        public void RequestSelectPlayerName(string playerName)
        {
            if (!NetworkClient.isConnected || MatchStarted) return;
            NetworkClient.Send(new SelectPlayerNameRequest { playerName = PlayerNameStore.SanitizeForStorage(playerName) });
        }

        public void RequestMoveSeat(byte targetSlot)
        {
            if (!NetworkClient.isConnected || MatchStarted || targetSlot >= RoomState.Capacity) return;
            NetworkClient.Send(new MoveSeatRequest { targetSlot = targetSlot });
        }

        public byte AuthenticateConnection(NetworkConnectionToClient conn, bool resume, string token, byte requestedAppearance, out byte slot, out string issued, out bool resumed)
            => AuthenticateConnection(conn, resume, token, requestedAppearance, string.Empty, out slot, out issued, out resumed);

        public byte AuthenticateConnection(NetworkConnectionToClient conn, bool resume, string token, byte requestedAppearance, string playerName, out byte slot, out string issued, out bool resumed)
        {
            slot = 0; issued = null; resumed = false;
            if (room == null || leaving) return 1;
            int id;
            if (resume)
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                if (!MatchStarted || (controller != null && controller.CurrentMatchStatus == MatchStatus.Finished)) return 2;
                id = room.Reclaim(conn.connectionId, token, Time.realtimeSinceStartupAsDouble);
                if (id < 0) return room.IsTokenConnected(token) ? (byte)3 : (byte)2;
                resumed = true; reconnecting.Add(conn.connectionId);
            }
            else
            {
                if (MatchStarted) return 1;
                id = room.AddWithProfile(conn.connectionId, requestedAppearance, playerName);
                if (id < 0) return 1;
            }
            slot = (byte)id; issued = room.TokenAt(id); return 0;
        }

        public void OnAuthenticationAccepted(byte slot, string token, bool resumed, byte occupied, bool fillNpcs, float secondsRemaining,
            byte appearance0, byte appearance1, byte appearance2, byte appearance3, byte npcDifficulty = 0,
            string name0 = null, string name1 = null, string name2 = null, string name3 = null, string selectedMapId = null,
            byte paintDifficulty = 0, byte coinDifficulty = 0, byte healthDifficulty = 0, byte hostSlot = 0)
        {
            Snapshot = new RoomSnapshot
            {
                ownSlot = slot,
                hostSlot = hostSlot,
                occupiedMask = occupied,
                fillNpcs = fillNpcs,
                appearance0 = appearance0,
                appearance1 = appearance1,
                appearance2 = appearance2,
                appearance3 = appearance3,
                npcDifficulty = npcDifficulty,
                paintDifficulty = paintDifficulty, coinDifficulty = coinDifficulty, healthDifficulty = healthDifficulty,
                name0 = name0 ?? string.Empty,
                name1 = name1 ?? string.Empty,
                name2 = name2 ?? string.Empty,
                name3 = name3 ?? string.Empty,
                selectedMapId = selectedMapId ?? string.Empty
            };
            HasSnapshot = true; ClientResuming = resumed;
            StopOldConnectionRetry();
            clientResumeDeadline = Time.realtimeSinceStartup + (resumed && !float.IsNaN(secondsRemaining) && !float.IsInfinity(secondsRemaining) ? Mathf.Clamp(secondsRemaining, 0f, (float)RoomState.ReconnectSeconds) : 0f);
            if (!NetworkServer.active)
            {
                savedAddress = networkAddress; savedPort = transport is kcp2k.KcpTransport clientTransport ? clientTransport.port : defaultPort; ReconnectToken = token;
                recoveryStorageAvailable = ReconnectSessionStore.Save(savedAddress, token, savedPort);
                if (!recoveryStorageAvailable) Status = "已连接，但无法保存重启恢复信息";
            }
        }

        private void StopOldConnectionRetry()
        {
            if (oldConnectionRetryCoroutine != null)
            {
                StopCoroutine(oldConnectionRetryCoroutine);
                oldConnectionRetryCoroutine = null;
            }
            oldConnectionRetryDeadline = 0f;
        }

        public void OnAuthenticationRejected(byte code)
        {
            if (code == 3)
            {
                Status = "旧连接尚未释放，正在重试…";
                if (oldConnectionRetryDeadline <= 0f) oldConnectionRetryDeadline = Time.realtimeSinceStartup + (float)RoomState.ReconnectSeconds;
                if (oldConnectionRetryCoroutine != null) StopCoroutine(oldConnectionRetryCoroutine);
                oldConnectionRetryCoroutine = StartCoroutine(RetryAfterOldConnection());
                return;
            }
            Status = code == 2 ? "重连已失效、超时或对局已结束" : "房间已满或正在对局";
            if (code == 2) ClearRecoverySession();
        }

        private System.Collections.IEnumerator RetryAfterOldConnection()
        {
            yield return new WaitForSecondsRealtime(1f);
            while (NetworkClient.active && !leaving && Time.realtimeSinceStartup < oldConnectionRetryDeadline) yield return null;
            oldConnectionRetryCoroutine = null;
            if (leaving || !HasRecoverySession) yield break;
            if (Time.realtimeSinceStartup >= oldConnectionRetryDeadline) { oldConnectionRetryDeadline = 0f; Status = "旧连接未及时释放，请重新加入房间"; yield break; }
            if (!NetworkClient.active && !NetworkServer.active) Reconnect();
        }

        public void ClearRecoverySession()
        {
            StopOldConnectionRetry();
            savedAddress = null; ReconnectToken = null; IsReconnectAttempt = false; ClientResuming = false;
            ReconnectSessionStore.Clear();
        }

        public void LeaveRoom()
        {
            if (leaving) return;
            leaving = true;
            ClearRecoverySession();
            if (NetworkServer.active && NetworkClient.active)
            {
                foreach (var conn in NetworkServer.connections.Values)
                    if (conn.connectionId != 0 && conn.isAuthenticated) conn.Send(new HostClosing());
                StartCoroutine(FinishHostLeave());
                return;
            }
            if (!NetworkServer.active && NetworkClient.isConnected)
            {
                leaveAcknowledged = false;
                NetworkClient.Send(new VoluntaryLeaveRequest());
                StartCoroutine(FinishVoluntaryLeave());
                return;
            }
            FinishLeave();
        }

        private System.Collections.IEnumerator FinishHostLeave()
        {
            yield return new WaitForSecondsRealtime(.25f);
            FinishLeave();
        }

        private System.Collections.IEnumerator FinishVoluntaryLeave()
        {
            float deadline = Time.realtimeSinceStartup + 1f;
            while (NetworkClient.active && !leaveAcknowledged && Time.realtimeSinceStartup < deadline) yield return null;
            FinishLeave();
        }

        private void FinishLeave()
        {
            if (NetworkServer.active && NetworkClient.active) StopHost();
            else if (NetworkClient.active) StopClient();
            else if (NetworkServer.active) StopServer();
            HasSnapshot = false;
            MatchStarted = false;
            MovementRunning = false;
            MatchFinished = false;
            ReturnedMask = 0;
            revealStarted = false;
            returningToRoom = false;
            movementReady.Clear();
            revealReady.Clear();
            returnedConnections.Clear();
            voluntaryLeaving.Clear();
            pendingRules.Clear();
            reconnecting.Clear();
            Status = "已退出房间";
        }

        public void SetNpcFill(bool enabled)
        {
            if (!NetworkServer.active || room == null || MatchStarted) return;
            room.SetNpcFill(enabled);
            BroadcastSnapshot();
        }

        public void SetNpcDifficulty(byte difficulty)
        {
            if (!NetworkServer.active || room == null || MatchStarted) return;
            room.SetNpcDifficulty(difficulty);
            BroadcastSnapshot();
        }

        public bool SetDifficultySettings(MatchDifficultySettings settings)
        {
            if (!NetworkServer.active || room == null || MatchStarted || !room.SetDifficultySettings(settings)) return false;
            BroadcastSnapshot();
            return true;
        }

        public bool SetSelectedMap(string mapId)
        {
            if (!NetworkServer.active || room == null || MatchStarted) return false;
            var resolved = ResolveCompatibleMap(mapId);
            if (resolved == null) return false;
            room.SetSelectedMapId(resolved.MapId);
            BroadcastSnapshot();
            return true;
        }

        private ArenaMapDefinition ResolveCompatibleMap(string mapId)
        {
            if (mapCatalog == null || mapCatalog.Maps == null || string.IsNullOrWhiteSpace(mapId)) return null;
            for (int i = 0; i < mapCatalog.Maps.Length; i++)
            {
                var map = mapCatalog.Maps[i];
                if (map == null || !ArenaMapFingerprint.IsFixedProtocolCompatible(map)) continue;
                if (string.Equals(map.MapId, mapId.Trim(), System.StringComparison.Ordinal)) return map;
            }
            return null;
        }

        private ArenaMapDefinition ResolveFirstCompatibleMap()
        {
            if (mapCatalog == null || mapCatalog.Maps == null) return null;
            for (int i = 0; i < mapCatalog.Maps.Length; i++)
            {
                var map = mapCatalog.Maps[i];
                if (map != null && ArenaMapFingerprint.IsFixedProtocolCompatible(map)) return map;
            }
            return null;
        }

        private System.Collections.IEnumerator CheckTimeout()
        {
            while (NetworkClient.active && !NetworkClient.isConnected && !NetworkServer.active && Time.realtimeSinceStartup < connectDeadline)
                yield return null;
            if (NetworkClient.active && !NetworkClient.isConnected && !NetworkServer.active && Time.realtimeSinceStartup >= connectDeadline)
            {
                leaving = true;
                StopClient();
                Status = "连接超时，请检查 IP、防火墙和房主状态";
            }
        }

        public override void OnStartServer()
        {
            room = new RoomState();
            room.ConfigureAppearances(AppearanceCatalogCount, true);
            var defaultMap = ResolveFirstCompatibleMap();
            if (defaultMap != null) room.SetSelectedMapId(defaultMap.MapId);
            StartCoroutine(ExpireReservations());
            NetworkServer.RegisterHandler<SelectAppearanceRequest>((conn, msg) =>
            {
                if (MatchStarted || room == null || ServerSlot(conn.connectionId) < 0) return;
                if (room.SetAppearance(conn.connectionId, msg.appearanceIndex)) BroadcastSnapshot();
            });
            NetworkServer.RegisterHandler<SelectPlayerNameRequest>((conn, msg) =>
            {
                if (MatchStarted || room == null || ServerSlot(conn.connectionId) < 0) return;
                if (room.SetPlayerName(conn.connectionId, msg.playerName)) BroadcastSnapshot();
            });
            NetworkServer.RegisterHandler<MoveSeatRequest>((conn, msg) =>
            {
                if (MatchStarted || room == null || msg.targetSlot >= RoomState.Capacity) return;
                if (room.TryMoveOrSwapSeat(conn.connectionId, msg.targetSlot)) BroadcastSnapshot();
            });
            NetworkServer.RegisterHandler<VoluntaryLeaveRequest>((conn, _) =>
            {
                int slot = ServerSlot(conn.connectionId);
                if (room == null || slot < 0 || slot == room.HostSlot) return;
                voluntaryLeaving.Add(conn.connectionId);
                movementReady.Remove(conn.connectionId); pendingRules.Remove(conn.connectionId); reconnecting.Remove(conn.connectionId);
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller != null) controller.RemovePlayer(slot);
                room.Remove(conn.connectionId);
                conn.Send(new VoluntaryLeaveAcknowledged());
                BroadcastSnapshot();
            });
            NetworkServer.RegisterHandler<ReturnRoomRequest>((conn, _) =>
            {
                if (!MatchFinished || ServerSlot(conn.connectionId) < 0) return;
                returnedConnections.Add(conn.connectionId);
                BroadcastReturnState();
                TryReturnEveryone();
            });
            NetworkServer.RegisterHandler<RoomSnapshotRequest>((conn, _) => SendSnapshot(conn));
            NetworkServer.RegisterHandler<MovementReady>(OnMovementReady);
            NetworkServer.RegisterHandler<MovementRevealReady>((conn, _) =>
            {
                if (!MatchStarted || MovementRunning || !revealStarted || !movementReady.Contains(conn.connectionId)) return;
                revealReady.Add(conn.connectionId);
                TryBeginMovement();
            });
            NetworkServer.RegisterHandler<MatchRulesAcknowledged>(OnMatchRulesAcknowledged);
            NetworkServer.RegisterHandler<CoinSnapshotRequest>((conn, _) =>
            {
                if (!MatchStarted || ServerSlot(conn.connectionId) < 0) return;
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller != null) controller.SendCoinSnapshot(conn);
            });
            NetworkServer.RegisterHandler<GridSnapshotRequest>((conn, _) =>
            {
                if (!MatchStarted || ServerSlot(conn.connectionId) < 0) return;
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller != null) controller.SendGridSnapshot(conn);
            });
            NetworkServer.RegisterHandler<AttackRequest>((conn, msg) =>
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                bool ready = MovementRunning && IsGameplayReady(conn) && controller != null;
                bool accepted = ready && controller.ReceiveAttack(ServerSlot(conn.connectionId), msg);
                if (!ready && controller != null && controller.AttackDiagnosticsEnabled)
                    Debug.Log($"[LAN Attack] side=server phase=request slot={ServerSlot(conn.connectionId)} seq={msg.sequence} accepted=false reason=not_ready", controller);
                conn.Send(new AttackResponse { sequence = msg.sequence, accepted = accepted });
            });
            NetworkServer.RegisterHandler<HumanAimInput>((conn, msg) =>
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                if (MovementRunning && IsGameplayReady(conn) && controller != null) controller.ReceiveHumanAim(ServerSlot(conn.connectionId), msg);
            });
            NetworkServer.RegisterHandler<MovementInput>((conn, msg) =>
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                if (MovementRunning && IsGameplayReady(conn) && controller != null && !controller.ReceiveInput(ServerSlot(conn.connectionId), msg))
                {
                    Debug.LogWarning("[LAN] 玩家移动输入积压过多，断开连接以避免错误确认。");
                    conn.Disconnect();
                }
            });
        }

        public override void OnStartClient()
        {
            replayTransfer.RegisterClientHandlers();
            NetworkClient.RegisterHandler<HostClosing>(_ => { ClearRecoverySession(); Status = "房主已结束房间"; });
            NetworkClient.RegisterHandler<VoluntaryLeaveAcknowledged>(_ => leaveAcknowledged = true);
            NetworkClient.RegisterHandler<ResumeComplete>(_ =>
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller == null || !controller.HasAuthoritativeRules) { RejectLocalRules(); return; }
                ClientResuming = false; IsReconnectAttempt = false; Status = "已恢复对局";
            });
            NetworkClient.RegisterHandler<ResumeRejected>(_ => OnAuthenticationRejected(2));
            NetworkClient.RegisterHandler<ReturnRoomState>(message => ReturnedMask = message.returnedMask);
            NetworkClient.RegisterHandler<RoomSnapshot>(message => { Snapshot = message; HasSnapshot = true; });
            NetworkClient.RegisterHandler<NetworkMapSelection>(message => { selectedMapId = message.mapId; selectedMapFingerprint = message.fingerprint; });
            NetworkClient.RegisterHandler<MatchRulesMessage>(message =>
            {
                Debug.Log("[LAN] 客户端收到对局规则，开始校验。");
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller == null || !controller.ReceiveAuthoritativeRules(message)) { Debug.LogWarning("[LAN] 客户端规则校验失败：控制器缺失或规则、地图不匹配。"); RejectLocalRules(); return; }
                NetworkClient.Send(new MatchRulesAcknowledged { protocolVersion = message.protocolVersion, coinsToWin = message.coinsToWin,
                    durationSeconds = message.durationSeconds, mapFingerprint = message.mapFingerprint,
                    paintDifficulty = message.paintDifficulty, coinDifficulty = message.coinDifficulty,
                    healthDifficulty = message.healthDifficulty, npcDifficulty = message.npcDifficulty });
            });
            NetworkClient.RegisterHandler<MatchRulesRejected>(_ => RejectLocalRules());
            NetworkClient.RegisterHandler<MovementCover>(message =>
                SceneTransitionOverlay.BeginNetwork(message.enteringArena ? "ArenaScene" : "BootScene", true));
            NetworkClient.RegisterHandler<MovementReveal>(message =>
                SceneTransitionOverlay.RevealNetworkAt(message.revealAt, () => { if (NetworkClient.isConnected) NetworkClient.Send(new MovementRevealReady()); }));
            NetworkClient.RegisterHandler<MovementBegin>(message =>
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller == null || !controller.HasAuthoritativeRules) { RejectLocalRules(); return; }
                MatchOccupied = message.occupied; MatchFillNpcs = message.fillNpcs; MovementRunning = true;
                matchAppearances[0] = message.appearance0;
                matchAppearances[1] = message.appearance1;
                matchAppearances[2] = message.appearance2;
                matchAppearances[3] = message.appearance3;
                controller.SetAuthoritativeAppearances(message.appearance0, message.appearance1, message.appearance2, message.appearance3);
                controller.ScheduleStart(message.startTime);
                controller.Begin(message.occupied, message.fillNpcs);
            });
            NetworkClient.RegisterHandler<MatchStateMessage>(message =>
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller != null && controller.HasAuthoritativeRules) controller.ReceiveMatchState(message);
            });
            NetworkClient.RegisterHandler<CombatStateMessage>(message =>
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller != null && controller.HasAuthoritativeRules) controller.ReceiveCombatState(message);
            });
            NetworkClient.RegisterHandler<AttackEvent>(message =>
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller != null && controller.HasAuthoritativeRules) controller.ReceiveAttackEvent(message);
            });
            NetworkClient.RegisterHandler<AttackResponse>(message =>
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller != null && controller.HasAuthoritativeRules) controller.ReceiveAttackResponse(message);
            });
            NetworkClient.RegisterHandler<CorpseEvent>(message =>
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller != null && controller.HasAuthoritativeRules) controller.ReceiveCorpseEvent(message);
            });
            NetworkClient.RegisterHandler<CombatHitEvent>(message =>
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller != null && controller.HasAuthoritativeRules) controller.ReceiveCombatHitEvent(message);
            });
            NetworkClient.RegisterHandler<DamageEvent>(message =>
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller != null && controller.HasAuthoritativeRules) controller.ReceiveDamageEvent(message);
            });
            NetworkClient.RegisterHandler<MatchFeedEventMessage>(OnFeedEvent);
            NetworkClient.RegisterHandler<PaintProgressMessage>(message =>
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller != null && controller.HasAuthoritativeRules) controller.ReceivePaintProgress(message);
            });
            NetworkClient.RegisterHandler<MineStatusMessage>(message =>
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller != null && controller.HasAuthoritativeRules) controller.ReceiveMineStatus(message);
            });
            NetworkClient.RegisterHandler<CoinSnapshotMessage>(message =>
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller != null && controller.HasAuthoritativeRules) controller.ReceiveCoinSnapshot(message);
            });
            NetworkClient.RegisterHandler<CoinChangeMessage>(message =>
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller != null && controller.HasAuthoritativeRules) controller.ReceiveCoinChange(message);
            });
            NetworkClient.RegisterHandler<GridSnapshotMessage>(message =>
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller != null && controller.HasAuthoritativeRules) controller.ReceiveGridSnapshot(message);
            });
            NetworkClient.RegisterHandler<GridChangeMessage>(message =>
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller != null && controller.HasAuthoritativeRules) controller.ReceiveGridChange(message);
            });
            NetworkClient.RegisterHandler<ObstacleStateMessage>(message =>
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller != null && controller.HasAuthoritativeRules) controller.ReceiveObstacleState(message);
            });
            NetworkClient.RegisterHandler<MovementSnapshot>(message =>
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller != null && controller.HasAuthoritativeRules) controller.ReceiveSnapshot(message);
            });
        }

        private void OnFeedEvent(MatchFeedEventMessage message)
        {
            var controller = FindObjectOfType<NetworkMatchController>();
            if (controller != null && controller.HasAuthoritativeRules) controller.ReceiveFeedEvent(message);
        }

        public override void OnServerConnect(NetworkConnectionToClient conn)
        {
            if (room == null || room.SlotOf(conn.connectionId) < 0) { conn.Disconnect(); return; }
            if (MatchStarted) SendMapSelection(conn);
            BroadcastSnapshot();
        }

        public override void OnServerDisconnect(NetworkConnectionToClient conn)
        {
            int slot = ServerSlot(conn.connectionId);
            Debug.LogWarning($"[LAN] 服务端连接断开：席位={slot}，对局已开始={MatchStarted}，玩法已启动={MovementRunning}。");
            bool voluntary = voluntaryLeaving.Remove(conn.connectionId);
            returnedConnections.Remove(conn.connectionId);
            movementReady.Remove(conn.connectionId); revealReady.Remove(conn.connectionId); pendingRules.Remove(conn.connectionId); reconnecting.Remove(conn.connectionId);
            var controller = FindObjectOfType<NetworkMatchController>();
            if (slot >= 0)
            {
                if (!voluntary && MatchStarted && !MatchFinished && room != null && slot != room.HostSlot && room.Reserve(conn.connectionId, Time.realtimeSinceStartupAsDouble))
                {
                    if (controller != null) controller.SuspendPlayer(slot);
                }
                else
                {
                    room.Remove(conn.connectionId);
                    if (controller != null) controller.RemovePlayer(slot);
                }
            }
            base.OnServerDisconnect(conn);
            if (MatchStarted && !MovementRunning) TryBeginMovement();
            BroadcastSnapshot();
            if (MatchFinished) { BroadcastReturnState(); TryReturnEveryone(); }
        }

        public override void OnClientConnect()
        {
            base.OnClientConnect();
            Status = ClientResuming ? "已连接，正在恢复对局…" : NetworkServer.active ? "房间已创建" : "已连接房间";
            if (!NetworkServer.active && !recoveryStorageAvailable) Status += "（无法保存重启恢复信息）";
            NetworkClient.Send(new RoomSnapshotRequest());
        }

        public override void OnClientDisconnect()
        {
            Debug.LogWarning($"[LAN] 客户端断开：场景={SceneManager.GetActiveScene().name}，主动离开={leaving}，状态={Status}。");
            if (replayTransfer != null) replayTransfer.ResetReceive();
            HasSnapshot = false;
            ReturnedMask = 0;
            MatchFinished = false;
            revealStarted = false;
            revealReady.Clear();
            returnedConnections.Clear();
            voluntaryLeaving.Clear();
            selectedMapId = null; selectedMapFingerprint = null;
            if (!leaving)
            {
                if (!Status.StartsWith("连接失败") && !Status.StartsWith("联机规则") && !Status.StartsWith("重连已失效") && !Status.StartsWith("房间已满") && !Status.StartsWith("房主已结束") && !Status.StartsWith("旧连接尚未释放"))
                    Status = HasRecoverySession ? "连接已断开，可尝试重连" : "连接已断开，房间可能已关闭或已满";
                if (SceneManager.GetActiveScene().name == "ArenaScene") StartCoroutine(ReturnToMenu());
                else SceneTransitionOverlay.CancelNetwork();
            }
        }

        public override void OnClientError(TransportError error, string reason)
        {
            Debug.LogWarning($"[LAN] 客户端传输错误：{error}，场景={SceneManager.GetActiveScene().name}，主动离开={leaving}。");
            if (!leaving) Status = "连接失败：" + error + "（请检查地址及防火墙）";
        }

        public void MarkMatchFinished()
        {
            if (!NetworkServer.active || MatchFinished) return;
            MatchFinished = true;
            returnedConnections.Clear();
            BroadcastReturnState();
        }

        public void RequestReturnToRoom()
        {
            if (NetworkClient.isConnected && !LocalReturned) NetworkClient.Send(new ReturnRoomRequest());
        }

        private void BroadcastReturnState()
        {
            byte mask = 0;
            foreach (int id in returnedConnections)
            {
                int slot = ServerSlot(id);
                if (slot >= 0) mask |= (byte)(1 << slot);
            }
            ReturnedMask = mask;
            foreach (var conn in NetworkServer.connections.Values)
                if (conn != null && conn.isAuthenticated) conn.Send(new ReturnRoomState { returnedMask = mask });
        }

        private void TryReturnEveryone()
        {
            if (!NetworkServer.active || !MatchFinished || returningToRoom) return;
            foreach (var conn in NetworkServer.connections.Values)
                if (conn != null && conn.isAuthenticated && ServerSlot(conn.connectionId) >= 0 && !returnedConnections.Contains(conn.connectionId)) return;
            returningToRoom = true;
            StartCoroutine(ReturnEveryoneToRoom());
        }

        private System.Collections.IEnumerator ReturnEveryoneToRoom()
        {
            yield return new WaitForSecondsRealtime(.2f);
            if (leaving || !NetworkServer.active || room == null) { returningToRoom = false; yield break; }
            NetworkServer.SendToAll(new MovementCover { enteringArena = false });
            yield return new WaitForSecondsRealtime(SceneTransitionOverlay.CoverSeconds + .1f);
            if (leaving || !NetworkServer.active || room == null) { returningToRoom = false; yield break; }
            for (int slot = 0; slot < RoomState.Capacity; slot++) if (slot != room.HostSlot && room.IsReserved(slot)) room.Release(slot);
            MatchStarted = false; MovementRunning = false; MatchFinished = false;
            MatchOccupied = 0; MatchFillNpcs = false; ReturnedMask = 0;
            returnedConnections.Clear(); movementReady.Clear(); revealReady.Clear(); revealStarted = false; pendingRules.Clear(); reconnecting.Clear(); returningToRoom = false;
            ServerChangeScene("BootScene");
            BroadcastSnapshot();
        }

        public void StartMovementTest()
        {
            if (!NetworkServer.active || room == null || MatchStarted) return;
            foreach (var conn in NetworkServer.connections.Values)
                if (!conn.isAuthenticated) { Status = "有连接正在验证，请稍后开始"; return; }
            // [设计边界] 联机开局地图直接从联机房间自身权威状态（room.SelectedMapId）解析，
            // 与 BootMenu 和单机第二菜单（SinglePlayerMenuUI）完全解耦，不通过 FindObjectOfType<BootMenu>() 回查。
            var selected = ResolveCompatibleMap(room.SelectedMapId) ?? ResolveFirstCompatibleMap();
            if (!ArenaMapFingerprint.IsFixedProtocolCompatible(selected))
            {
                Status = "所选地图不支持联机（尺寸最多 21×21，且障碍物数量受限）";
                return;
            }
            selectedMapId = selected.MapId;
            selectedMapFingerprint = ArenaMapFingerprint.Compute(selected);
            if (!TryResolveNetworkMap(out _)) { Status = "地图目录无效或地图 ID 重复"; return; }
            foreach (var conn in NetworkServer.connections.Values) SendMapSelection(conn);
            Debug.Log("[LAN] 房主开始切换竞技场场景。");
            MatchStarted = true;
            MovementRunning = false;
            movementReady.Clear();
            revealReady.Clear();
            revealStarted = false;
            revealScheduledTime = 0d;
            pendingRules.Clear();
            StartCoroutine(CoverAndChangeToArena());
        }

        private System.Collections.IEnumerator CoverAndChangeToArena()
        {
            NetworkServer.SendToAll(new MovementCover { enteringArena = true });
            yield return new WaitForSecondsRealtime(SceneTransitionOverlay.CoverSeconds + .1f);
            if (leaving || !NetworkServer.active || !MatchStarted) yield break;
            ServerChangeScene("ArenaScene");
            StartCoroutine(LoadingTimeout());
        }

        public override void OnServerChangeScene(string newSceneName)
        {
            if (newSceneName == "ArenaScene" || SceneManager.GetActiveScene().name == "ArenaScene")
                SceneTransitionOverlay.BeginNetwork(newSceneName);
        }

        public override void OnClientChangeScene(string newSceneName, SceneOperation sceneOperation, bool customHandling)
        {
            if (sceneOperation == SceneOperation.Normal && (newSceneName == "ArenaScene" || SceneManager.GetActiveScene().name == "ArenaScene"))
                SceneTransitionOverlay.BeginNetwork(newSceneName);
        }

        public override void OnClientSceneChanged()
        {
            base.OnClientSceneChanged();
            Debug.Log($"[LAN] 客户端场景切换完成：{SceneManager.GetActiveScene().name}，已连接={NetworkClient.isConnected}，房间快照={HasSnapshot}。");
            if (SceneManager.GetActiveScene().name == "ArenaScene") StartCoroutine(SendReadyWhenInitialized());
            else if (SceneManager.GetActiveScene().name == "BootScene")
            {
                SceneTransitionOverlay.RevealNetwork();
                MatchStarted = false; MovementRunning = false; MatchFinished = false; ReturnedMask = 0;
                if (NetworkClient.isConnected) NetworkClient.Send(new RoomSnapshotRequest());
            }
        }

        private System.Collections.IEnumerator SendReadyWhenInitialized()
        {
            float deadline = Time.realtimeSinceStartup + 15f;
            while (FindObjectOfType<NetworkMatchController>() == null && Time.realtimeSinceStartup < deadline) yield return null;
            if (!NetworkClient.isConnected || FindObjectOfType<NetworkMatchController>() == null)
            {
                Debug.LogWarning($"[LAN] 客户端等待竞技场初始化失败：已连接={NetworkClient.isConnected}，控制器存在={FindObjectOfType<NetworkMatchController>() != null}。");
                if (NetworkClient.active) ExitMovementTest();
                yield break;
            }

            yield return SceneTransitionOverlay.PrepareNetworkReveal();
            if (!NetworkClient.isConnected) yield break;
            Debug.Log("[LAN] 客户端竞技场及揭幕准备完成，发送 MovementReady。");
            NetworkClient.Send(new MovementReady { protocolVersion = MatchRulesProtocol.Version });
            deadline = Time.realtimeSinceStartup + 15f;
            while (NetworkClient.isConnected && Time.realtimeSinceStartup < deadline)
            {
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller != null && controller.HasAuthoritativeRules) yield break;
                yield return null;
            }
            if (NetworkClient.active && !leaving) RejectLocalRules();
        }

        public void RejectUnsupportedMap() => StartCoroutine(RejectUnsupportedMapNextFrame());

        private System.Collections.IEnumerator RejectUnsupportedMapNextFrame()
        {
            yield return null;
            if (NetworkClient.active || NetworkServer.active) RejectLocalRules();
        }

        private void RejectLocalRules()
        {
            Debug.LogWarning("无法确认房主规则、地图或联机协议版本，已退出对局。");
            ExitMovementTest();
            Status = "联机规则、地图或版本不匹配";
        }

        private void RejectRules(NetworkConnectionToClient connection)
        {
            if (connection == null) return;
            pendingRules.Remove(connection.connectionId);
            if (NetworkServer.active && connection.connectionId == 0)
            {
                Debug.LogWarning("房主对局配置无效或超出联机范围，已取消对局。");
                ExitMovementTest();
                Status = "房主对局规则无效";
                return;
            }
            voluntaryLeaving.Add(connection.connectionId);
            connection.Send(new MatchRulesRejected());
            StartCoroutine(DisconnectRejectedResume(connection));
        }

        private void OnMovementReady(NetworkConnectionToClient conn, MovementReady message)
        {
            int slot = ServerSlot(conn.connectionId);
            if (!MatchStarted || slot < 0 || (MovementRunning && !reconnecting.Contains(conn.connectionId))) return;
            Debug.Log($"[LAN] 服务端收到准备消息：席位={slot}，协议匹配={message.protocolVersion == MatchRulesProtocol.Version}。");
            if (message.protocolVersion != MatchRulesProtocol.Version) { RejectRules(conn); return; }
            if (reconnecting.Contains(conn.connectionId) && room.IsReclaimExpired(slot, Time.realtimeSinceStartupAsDouble))
            {
                RejectResume(conn);
                return;
            }
            var controller = FindObjectOfType<NetworkMatchController>();
            if (controller == null || !controller.TryGetAuthoritativeRules(out var rules))
            {
                Debug.LogWarning("房主对局规则不可用，已取消对局。");
                ExitMovementTest();
                Status = "房主对局规则无效";
                return;
            }
            if (!pendingRules.Offer(conn.connectionId, rules)) { RejectRules(conn); return; }
            conn.Send(rules);
        }

        private void OnMatchRulesAcknowledged(NetworkConnectionToClient conn, MatchRulesAcknowledged message)
        {
            if (!MatchStarted || !pendingRules.IsPending(conn.connectionId)) return;
            Debug.Log($"[LAN] 服务端收到规则确认：席位={ServerSlot(conn.connectionId)}。");
            if (!pendingRules.Confirm(conn.connectionId, message)) { RejectRules(conn); return; }
            CompleteMovementReady(conn);
        }

        private void CompleteMovementReady(NetworkConnectionToClient conn)
        {
            int slot = ServerSlot(conn.connectionId);
            if (!MatchStarted || slot < 0) return;
            if (reconnecting.Contains(conn.connectionId) && room.IsReclaimExpired(slot, Time.realtimeSinceStartupAsDouble))
            {
                RejectResume(conn);
                return;
            }
            if (MovementRunning)
            {
                if (!reconnecting.Contains(conn.connectionId)) return;
                var controller = FindObjectOfType<NetworkMatchController>();
                if (controller == null || controller.CurrentMatchStatus == MatchStatus.Finished) { RejectResume(conn); return; }
                conn.Send(new MovementBegin
                {
                    occupied = MatchOccupied,
                    fillNpcs = MatchFillNpcs,
                    startTime = controller.ScheduledStartTime,
                    appearance0 = matchAppearances[0],
                    appearance1 = matchAppearances[1],
                    appearance2 = matchAppearances[2],
                    appearance3 = matchAppearances[3]
                });
                controller.SendGridSnapshot(conn);
                controller.SendCoinSnapshot(conn);
                controller.SendCombatState(conn);
                controller.SendMatchState(conn);
                controller.SendMineStatus(conn);
                controller.SendMovementState(conn);
                controller.SendObstacleState(conn);
                conn.Send(new ResumeComplete());
                conn.Send(new MovementReveal());
                room.CommitReclaim(slot);
                reconnecting.Remove(conn.connectionId); movementReady.Add(conn.connectionId);
                controller.RestorePlayer(slot);
                return;
            }
            movementReady.Add(conn.connectionId);
            if (revealStarted) conn.Send(new MovementReveal { revealAt = revealScheduledTime });
            TryBeginMovement();
        }

        private void TryBeginMovement()
        {
            if (!MatchStarted || MovementRunning || room == null) return;
            foreach (var conn in NetworkServer.connections.Values)
                if (conn.isAuthenticated && !movementReady.Contains(conn.connectionId)) return;
            if (!revealStarted)
            {
                revealStarted = true;
                revealReady.Clear();
                revealScheduledTime = NetworkTime.time + 0.5d;
                foreach (var conn in NetworkServer.connections.Values)
                    if (conn.isAuthenticated && movementReady.Contains(conn.connectionId)) conn.Send(new MovementReveal { revealAt = revealScheduledTime });
                return;
            }
            foreach (var conn in NetworkServer.connections.Values)
                if (conn.isAuthenticated && !revealReady.Contains(conn.connectionId)) return;
            byte mask = 0;
            for (int i = 0; i < RoomState.Capacity; i++) if (room.IsOccupied(i)) mask |= (byte)(1 << i);
            MatchOccupied = mask; MatchFillNpcs = room.FillEmptyWithNpcs; MovementRunning = true;
            Debug.Log($"[LAN] 所有已连接玩家就绪，开始对局：席位掩码={mask}。");
            var controller = FindObjectOfType<NetworkMatchController>();
            if (controller != null)
            {
                byte visibleMask = MatchFillNpcs ? (byte)15 : mask;
                int catalogCount = controller.AppearanceCatalogCount;
                for (int i = 0; i < RoomState.Capacity; i++) humanRequestedAppearances[i] = room.AppearanceAt(i);
                CosmeticAssignmentPolicy.ResolveMatchAppearances(catalogCount, mask, visibleMask, humanRequestedAppearances, matchAppearances, room.AllowDuplicateAppearances);
                controller.SetAuthoritativeAppearances(matchAppearances[0], matchAppearances[1], matchAppearances[2], matchAppearances[3]);
                controller.ScheduleStart(NetworkTime.time + MatchCoordinator.StartCountdownSeconds + 0.25d);
                controller.Begin(mask, MatchFillNpcs);
                var beginMessage = new MovementBegin
                {
                    occupied = mask,
                    fillNpcs = MatchFillNpcs,
                    startTime = controller.ScheduledStartTime,
                    appearance0 = matchAppearances[0],
                    appearance1 = matchAppearances[1],
                    appearance2 = matchAppearances[2],
                    appearance3 = matchAppearances[3]
                };
                foreach (var conn in new List<NetworkConnectionToClient>(NetworkServer.connections.Values))
                {
                    if (!conn.isAuthenticated || !movementReady.Contains(conn.connectionId)) continue;
                    int slot = ServerSlot(conn.connectionId);
                    if (reconnecting.Contains(conn.connectionId) && room.IsReclaimExpired(slot, Time.realtimeSinceStartupAsDouble)) { RejectResume(conn); continue; }
                    controller.SendGridSnapshot(conn); controller.SendCoinSnapshot(conn); controller.SendCombatState(conn); controller.SendMatchState(conn);
                    conn.Send(beginMessage);
                    controller.SendObstacleState(conn);
                    if (reconnecting.Remove(conn.connectionId)) { room.CommitReclaim(slot); conn.Send(new ResumeComplete()); }
                }
            }
        }

        private void RejectResume(NetworkConnectionToClient connection)
        {
            if (connection == null) return;
            voluntaryLeaving.Add(connection.connectionId);
            connection.Send(new ResumeRejected());
            StartCoroutine(DisconnectRejectedResume(connection));
        }

        private System.Collections.IEnumerator DisconnectRejectedResume(NetworkConnectionToClient connection)
        {
            yield return new WaitForSecondsRealtime(.3f);
            if (NetworkServer.active && connection != null && NetworkServer.connections.TryGetValue(connection.connectionId, out var current) && ReferenceEquals(current, connection)) connection.Disconnect();
        }

        private System.Collections.IEnumerator ExpireReservations()
        {
            var wait = new WaitForSecondsRealtime(.25f);
            while (NetworkServer.active && room != null)
            {
                double now = Time.realtimeSinceStartupAsDouble;
                if (reconnecting.Count > 0)
                {
                    foreach (int id in new List<int>(reconnecting))
                    {
                        int pendingSlot = ServerSlot(id);
                        if (pendingSlot < 0 || !room.IsReclaimExpired(pendingSlot, now)) continue;
                        room.Release(pendingSlot); reconnecting.Remove(id); movementReady.Remove(id);
                        pendingRules.Remove(id); revealReady.Remove(id);
                        var pendingController = FindObjectOfType<NetworkMatchController>();
                        if (pendingController != null) pendingController.RemovePlayer(pendingSlot);
                        if (NetworkServer.connections.TryGetValue(id, out var pendingConnection)) RejectResume(pendingConnection);
                        BroadcastSnapshot();
                    }
                }
                for (int slot = 0; slot < RoomState.Capacity; slot++)
                {
                    if (slot == room.HostSlot || !room.IsExpired(slot, now)) continue;
                    room.Release(slot);
                    var controller = FindObjectOfType<NetworkMatchController>();
                    if (controller != null) controller.RemovePlayer(slot);
                    BroadcastSnapshot();
                }
                yield return wait;
            }
        }

        private System.Collections.IEnumerator LoadingTimeout()
        {
            float deadline = Time.realtimeSinceStartup + 20f;
            while (MatchStarted && !MovementRunning && Time.realtimeSinceStartup < deadline) yield return null;
            if (MatchStarted && !MovementRunning) { Status = "加载超时，房间已关闭"; ExitMovementTest(); }
        }

        public void ExitMovementTest()
        {
            LeaveRoom();
            if (SceneManager.GetActiveScene().name != "BootScene") { SceneTransitionOverlay.Cancel(); SceneTransitionOverlay.Load("BootScene"); }
        }

        private System.Collections.IEnumerator ReturnToMenu()
        {
            yield return null;
            MatchStarted = false; MovementRunning = false;
            if (SceneManager.GetActiveScene().name != "BootScene") { SceneTransitionOverlay.Cancel(); SceneTransitionOverlay.Load("BootScene"); }
            while (SceneTransitionOverlay.BlocksGameplay) yield return null;
            if (!leaving && HasRecoverySession && !NetworkClient.active && !NetworkServer.active) Reconnect();
        }

        public override void OnStopServer() { room = null; selectedMapId = null; selectedMapFingerprint = null; pendingRules.Clear(); reconnecting.Clear(); revealReady.Clear(); revealStarted = false; voluntaryLeaving.Clear(); returnedConnections.Clear(); MatchFinished = false; returningToRoom = false; ReturnedMask = 0; }

        private void BroadcastSnapshot()
        {
            if (room == null) return;
            foreach (var conn in NetworkServer.connections.Values)
                if (conn != null && conn.isAuthenticated) SendSnapshot(conn);
        }

        private void SendSnapshot(NetworkConnectionToClient conn)
        {
            if (room == null) return;
            int slot = room.SlotOf(conn.connectionId);
            if (slot < 0) return;
            byte mask = 0;
            for (int i = 0; i < RoomState.Capacity; i++) if (room.IsOccupied(i)) mask |= (byte)(1 << i);
            conn.Send(new RoomSnapshot
            {
                occupiedMask = mask,
                ownSlot = (byte)slot,
                hostSlot = (byte)room.HostSlot,
                fillNpcs = room.FillEmptyWithNpcs,
                appearance0 = room.AppearanceAt(0),
                appearance1 = room.AppearanceAt(1),
                appearance2 = room.AppearanceAt(2),
                appearance3 = room.AppearanceAt(3),
                npcDifficulty = room.NpcDifficulty,
                paintDifficulty = (byte)room.DifficultySettings.paint,
                coinDifficulty = (byte)room.DifficultySettings.coins,
                healthDifficulty = (byte)room.DifficultySettings.health,
                name0 = room.NameAt(0),
                name1 = room.NameAt(1),
                name2 = room.NameAt(2),
                name3 = room.NameAt(3),
                selectedMapId = room.SelectedMapId
            });
        }
    }
}
