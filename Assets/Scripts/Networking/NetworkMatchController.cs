using EachOneCoin.Gameplay;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

namespace EachOneCoin.Networking
{
    public sealed class NetworkMatchController : MonoBehaviour
    {
        private MatchCoordinator match;
        private LanNetworkManager network;
        private LocalPlayerInput localInput;
        private ArenaGameUI gameUI;
        private LinearPatrolObstacle[] patrolObstacles;
        private TimedSpikeTrap[] spikeTraps;
        private uint obstacleSequence, lastObstacleSequence;
        private bool hasObstacleState;
        private float nextObstacleState;
        private readonly Vector3[] inputs = new Vector3[RoomState.Capacity];
        private readonly float[] inputTimes = new float[RoomState.Capacity];
        private readonly bool[] sprintInputs = new bool[RoomState.Capacity];
        private readonly uint[] receivedInputSequence = new uint[RoomState.Capacity];
        private readonly uint[] processedInputSequence = new uint[RoomState.Capacity];
        private readonly Queue<MovementInput>[] serverInputQueues = { new Queue<MovementInput>(), new Queue<MovementInput>(), new Queue<MovementInput>(), new Queue<MovementInput>() };
        private readonly float[] serverInputBudget = new float[RoomState.Capacity];
        private struct PredictedInput { public uint sequence; public Vector3 direction; public bool sprint; public float deltaTime; }
        private readonly List<PredictedInput> pendingInputs = new List<PredictedInput>(128);
        private uint nextMovementSequence;
        private float predictedStamina;
        private bool predictedExhausted, predictionReady, predictionBlocked;
        private readonly uint[] lastAttackSequence = new uint[RoomState.Capacity];
        private readonly bool[] humanAimActive = new bool[RoomState.Capacity];
        private readonly Vector3[] humanAimDirection = new Vector3[RoomState.Capacity];
        private readonly byte[] humanAimCharge = new byte[RoomState.Capacity];
        private readonly uint[] lastHumanAimSequence = new uint[RoomState.Capacity];
        private readonly float[] lastHumanAimTime = new float[RoomState.Capacity];
        private uint nextHumanAimSequence;
        private float nextHumanAimSend;
        private bool localHumanAimSent;
        private const float HumanAimSendInterval = 0.1f;
        private const float HumanAimTimeout = 0.6f;
        private const float RemoteAimSmoothSpeed = 18f;
        private struct RemoteAimVisual
        {
            public bool active;
            public float yaw, targetYaw, charge, targetCharge;
        }
        private readonly RemoteAimVisual[] remoteAimVisuals = new RemoteAimVisual[RoomState.Capacity];
        private sealed class AttackPredictionTracker
        {
            private const int MaximumPending = 64;
            private readonly HashSet<uint> pending = new HashSet<uint>();
            private uint lastEvent;
            public bool TryPredict(uint sequence) => sequence != 0 && pending.Count < MaximumPending && pending.Add(sequence);
            public bool ShouldPlayEvent(uint sequence)
            {
                if (sequence == 0) return true;
                if (sequence <= lastEvent) return false;
                lastEvent = sequence;
                return !pending.Remove(sequence);
            }
            public void Reject(uint sequence) => pending.Remove(sequence);
            public void Reset() { pending.Clear(); lastEvent = 0; }
        }
        private readonly AttackPredictionTracker predictedAttacks = new AttackPredictionTracker();
        private readonly CombatParticipant[] replicaCombat = new CombatParticipant[RoomState.Capacity];
        private readonly double[] respawnCutoff = new double[RoomState.Capacity];
        private readonly bool[] respawnPending = new bool[RoomState.Capacity];
        private uint combatSequence, lastCombatSequence, nextAttackSequence;
        private bool hasCombatState, aiming, aimUsesGamepad, aimUsesTouch;
        private int touchReleaseAtStart;
        private float attackChargeHeld;
        private bool touchSpectatorNext;
        private Vector3 aimDirection = Vector3.forward;
        private float nextCombatState;
        public bool HasCombatState => NetworkServer.active || hasCombatState;
        public bool HasMatchState => NetworkServer.active || hasMatchState;
        public int LocalPlayerSlot => network != null ? network.LocalSlot : -1;
        public int HealthAt(int id) => NetworkServer.active ? match.Model.Participants[id].Health : replicaCombat[id].health;
        public int MaxHealthAt(int id) => NetworkServer.active ? match.Model.Participants[id].MaxHealth : replicaCombat[id].maxHealth;
        public float StaminaAt(int id) => NetworkServer.active ? match.StaminaAt(id).Current : replicaCombat[id].stamina;
        public ParticipantStatus StatusAt(int id)
        {
            if (NetworkServer.active) return match.Model.Participants[id].Status;
            if (hasMatchState && (replicaMatchState.StatusAt(id) == (byte)ParticipantStatus.Won || replicaMatchState.StatusAt(id) == (byte)ParticipantStatus.Lost))
                return (ParticipantStatus)replicaMatchState.StatusAt(id);
            return hasCombatState ? (ParticipantStatus)replicaCombat[id].status : ParticipantStatus.Active;
        }
        private MatchRulesMessage authoritativeRules;
        private bool hasAuthoritativeRules;
        public bool HasAuthoritativeRules => hasAuthoritativeRules;
        public float AuthoritativeDurationSeconds => hasAuthoritativeRules ? authoritativeRules.durationSeconds : MatchModel.DefaultDurationSeconds;
        private MatchStateMessage replicaMatchState;
        private uint matchStateSequence;
        private bool hasMatchState, finalStateSent;
        private float nextMatchState;
        public MatchStatus CurrentMatchStatus => NetworkServer.active ? match.Model.Status : hasMatchState ? (MatchStatus)replicaMatchState.matchStatus : MatchStatus.Waiting;
        public float RemainingTime => NetworkServer.active ? match.Model.RemainingTime : hasMatchState ? replicaMatchState.remaining : AuthoritativeDurationSeconds;
        public bool IsParticipant(int slot) => slot >= 0 && slot < RoomState.Capacity && (NetworkServer.active ? match.Model.Participants[slot].IsParticipating : hasMatchState && (replicaMatchState.participantMask & (1 << slot)) != 0);
        private const double InterpolationDelay = 0.10;
        [SerializeField, Tooltip("开发诊断：每 10 秒输出客户端移动延迟和快照统计。")]
        private bool movementDiagnostics;
        [SerializeField, Tooltip("记录客户端出手画面和服务器命中判定；也可通过环境变量 EACHONECOIN_ATTACK_DIAGNOSTICS=1 启用。")]
        private bool attackDiagnostics;
        public bool AttackDiagnosticsEnabled => attackDiagnostics;
        private readonly float[] diagnosticResponses = new float[128];
        private readonly float[] diagnosticCorrections = new float[256];
        private int diagnosticCorrectionCount, diagnosticCorrectionsTotal, diagnosticCorrectionSnaps;
        private float diagnosticCorrectionMax;
        private int diagnosticResponseCount, diagnosticResponseNext, diagnosticSnapshotCount;
        private float diagnosticStartedAt = -1f, diagnosticNextReport, diagnosticSnapshotIntervalSum, diagnosticSnapshotIntervalMax;
        private float diagnosticLastSnapshotAt = -1f;
        private Vector3 diagnosticStartPosition, diagnosticDirection, diagnosticPreviousInput;
        private bool diagnosticWaiting;
        private const double MaximumBacklog = 0.5;
        private const int MaximumSnapshots = 64;
        private readonly List<MovementSnapshot> snapshots = new List<MovementSnapshot>(MaximumSnapshots);
        private double playbackTime;
        private bool playbackStarted;
        private byte humans;
        private byte connectedHumans;
        private byte visible;
        private bool started;
        private bool startScheduled;
        private double scheduledStartTime;
        public double ScheduledStartTime => scheduledStartTime;
        public bool HasScheduledStart => startScheduled;
        public double StartCountdownRemaining => startScheduled ? System.Math.Max(0d, scheduledStartTime - NetworkTime.time) : 0d;
        private bool hasSnapshot;
        private const float ClientMovementSendInterval = 0.016f;
        private const float ClientIdleSendInterval = 0.032f;
        private const float MaxMovementInputDelta = 0.05f;
        private float clientInputAccumulatedDelta;
        private Vector3 clientInputPendingDirection;
        private bool clientInputPendingSprint;
        private bool clientInputHasPending;
        private Vector3 lastSentInputDirection;
        private bool lastSentInputSprint;
        private bool hasSentMovementInput;
        private float nextInput;
        private float nextSnapshot;
        private uint gridVersion;
        private bool hasGridSnapshot;
        private bool gridResyncPending;
        public bool IsRunning => started;
        public bool IsSlotActive(int slot) => slot >= 0 && slot < RoomState.Capacity && (visible & (1 << slot)) != 0;
        public bool IsLocalPlayerSlot(int slot) => network != null && slot >= 0 && slot < RoomState.Capacity && slot == network.LocalSlot;
        public bool CanRespawn(int slot) => slot >= 0 && slot < RoomState.Capacity && ((humans & (1 << slot)) == 0 || (connectedHumans & (1 << slot)) != 0);
        private uint coinVersion;
        private bool hasCoinSnapshot;
        private bool coinResyncPending;
        private readonly int[] replicaScores = new int[RoomState.Capacity];
        private readonly byte[] appearanceIndices = { 0, 1, 2, 3 };
        private uint mineStatusSequence, lastMineStatusSequence;
        private bool hasMineStatus;
        private float nextMineStatus;
        private uint paintSequence, lastPaintSequence;
        private float nextPaintStatus;
        public int AppearanceCatalogCount => match != null ? match.AppearanceCatalogCount : RoomState.DefaultAppearanceCount;
        public int AppearanceIndexAt(int slot) => slot >= 0 && slot < RoomState.Capacity ? appearanceIndices[slot] : 0;
        public int ScoreAt(int slot) => NetworkServer.active ? match.Model.Participants[slot].Coins : hasMatchState ? replicaMatchState.ScoreAt(slot) : replicaScores[slot];
        public int FinishOrderAt(int slot) => NetworkServer.active ? match.Model.Participants[slot].FinishOrder : hasMatchState ? replicaMatchState.OrderAt(slot) : 0;
        public bool IsHuman(int slot) => slot >= 0 && slot < RoomState.Capacity && (network.MatchOccupied & (1 << slot)) != 0;

        public void SetAuthoritativeAppearances(byte a0, byte a1, byte a2, byte a3)
        {
            int catalogCount = AppearanceCatalogCount;
            appearanceIndices[0] = CosmeticAssignmentPolicy.SanitizeIndex(a0, catalogCount, 0);
            appearanceIndices[1] = CosmeticAssignmentPolicy.SanitizeIndex(a1, catalogCount, 1);
            appearanceIndices[2] = CosmeticAssignmentPolicy.SanitizeIndex(a2, catalogCount, 2);
            appearanceIndices[3] = CosmeticAssignmentPolicy.SanitizeIndex(a3, catalogCount, 3);
        }

        public void Initialize(MatchCoordinator coordinator, LanNetworkManager manager, LocalPlayerInput input)
        {
            match = coordinator; network = manager; localInput = input;
            attackDiagnostics |= System.Environment.GetEnvironmentVariable("EACHONECOIN_ATTACK_DIAGNOSTICS") == "1" ||
                System.Array.Exists(System.Environment.GetCommandLineArgs(), arg => arg == "--attack-diagnostics");
            if (NetworkServer.active && coordinator.NetworkRulesValid)
            {
                var settings = manager.CurrentDifficultySettings;
                var rules = new MatchRulesMessage { protocolVersion = MatchRulesProtocol.Version, coinsToWin = coordinator.Model.CoinsToWin,
                    durationSeconds = coordinator.InitialDurationSeconds, mapFingerprint = coordinator.MapDefinition != null ? ArenaMapFingerprint.Compute(coordinator.MapDefinition) : null,
                    paintDifficulty = (byte)settings.paint, coinDifficulty = (byte)settings.coins,
                    healthDifficulty = (byte)settings.health, npcDifficulty = settings.npcDifficulty };
                if (MatchRulesProtocol.IsValid(rules)) { authoritativeRules = rules; hasAuthoritativeRules = true; }
            }
            gameUI = FindObjectOfType<ArenaGameUI>();
            var patrols = new List<LinearPatrolObstacle>();
            var spikes = new List<TimedSpikeTrap>();
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                patrols.AddRange(root.GetComponentsInChildren<LinearPatrolObstacle>(true));
                spikes.AddRange(root.GetComponentsInChildren<TimedSpikeTrap>(true));
            }
            patrolObstacles = patrols.ToArray();
            spikeTraps = spikes.ToArray();
        }

        public bool TryGetAuthoritativeRules(out MatchRulesMessage rules)
        {
            rules = authoritativeRules;
            return hasAuthoritativeRules && MatchRulesProtocol.IsValid(rules);
        }

        public bool ReceiveAuthoritativeRules(MatchRulesMessage rules)
        {
            if (!MatchRulesProtocol.IsValid(rules)) { Debug.LogWarning("[LAN] 房主规则或协议版本无效。"); return false; }
            if (match == null || match.MapDefinition == null) { Debug.LogWarning("[LAN] 客户端对局或地图未初始化。"); return false; }
            if (!string.Equals(rules.mapFingerprint, ArenaMapFingerprint.Compute(match.MapDefinition), System.StringComparison.Ordinal))
            { Debug.LogWarning("[LAN] 房主与客户端地图指纹不一致。"); return false; }
            if (hasAuthoritativeRules)
                return authoritativeRules.protocolVersion == rules.protocolVersion && authoritativeRules.coinsToWin == rules.coinsToWin &&
                    authoritativeRules.durationSeconds == rules.durationSeconds && authoritativeRules.mapFingerprint == rules.mapFingerprint &&
                    authoritativeRules.paintDifficulty == rules.paintDifficulty && authoritativeRules.coinDifficulty == rules.coinDifficulty &&
                    authoritativeRules.healthDifficulty == rules.healthDifficulty && authoritativeRules.npcDifficulty == rules.npcDifficulty;
            var settings = new MatchDifficultySettings { paint = (PaintDifficulty)rules.paintDifficulty, coins = (CoinDifficulty)rules.coinDifficulty,
                health = (HealthDifficulty)rules.healthDifficulty, npcDifficulty = rules.npcDifficulty };
            if (NetworkServer.active || started || !match.ApplyAuthoritativeRulesBeforeStart(rules.coinsToWin, rules.durationSeconds) ||
                !match.ApplyAuthoritativeDifficultyBeforeStart(settings))
            { Debug.LogWarning($"[LAN] 客户端无法应用规则：服务端活动={NetworkServer.active}，对局已启动={started}。"); return false; }
            authoritativeRules = rules;
            hasAuthoritativeRules = true;
            return true;
        }

        public void ScheduleStart(double serverTime)
        {
            if (started || double.IsNaN(serverTime) || double.IsInfinity(serverTime)) return;
            scheduledStartTime = serverTime;
            startScheduled = true;
        }

        public void Begin(byte occupied, bool fillNpcs)
        {
            if (started || match == null || !hasAuthoritativeRules) return;
            started = true; humans = occupied;
            visible = fillNpcs ? (byte)15 : occupied;
            connectedHumans = NetworkServer.active ? (byte)0 : occupied;
            if (NetworkServer.active) for (int i = 0; i < RoomState.Capacity; i++) if ((occupied & (1 << i)) != 0 && network.IsSeatConnected(i)) connectedHumans |= (byte)(1 << i);
            match.Rules.ConfigureParticipants(visible);
            if (NetworkServer.active)
            {
                match.Npcs.SetDifficulty(NpcController.SanitizeDifficulty(network.CurrentNpcDifficulty));
                match.Npcs.AssignPersonalities((byte)(visible & ~humans));
            }
            if (!startScheduled) match.Rules.StartMatch();
            int catalogCount = AppearanceCatalogCount;
            for (int i = 0; i < RoomState.Capacity; i++)
            {
                appearanceIndices[i] = CosmeticAssignmentPolicy.SanitizeIndex(appearanceIndices[i], catalogCount, i);
                match.ApplyParticipantAppearance(i, appearanceIndices[i]);
                bool human = (humans & (1 << i)) != 0;
                byte personality = NetworkServer.active ? match.Npcs.PersonalityCode(i) : hasCombatState ? replicaCombat[i].npcPersonality : (byte)0;
                string humanName = network != null && network.HasSnapshot ? network.Snapshot.NameAt(i) : null;
                string displayName = human
                    ? (!string.IsNullOrEmpty(humanName) ? humanName : "玩家" + (i + 1))
                    : NpcController.PersonalityName(personality);
                match.Characters[i].SetDisplayName(displayName);
                bool active = (visible & (1 << i)) != 0 && StatusAt(i) == ParticipantStatus.Active;
                match.Characters[i].SetActiveState(active);
                inputTimes[i] = float.NegativeInfinity;
            }
            if (NetworkServer.active && !startScheduled) match.BeginReplayRecording(true, network.SendReplay);
        }

        private void SendToReadyClients<T>(T message) where T : struct, NetworkMessage
        {
            foreach (var connection in NetworkServer.connections.Values)
                if (network.IsGameplayReady(connection)) connection.Send(message);
        }

        public void SendObstacleState(NetworkConnectionToClient connection = null)
        {
            if (!NetworkServer.active || !started) return;
            var positions = new Vector3[patrolObstacles.Length];
            var spikes = new SpikeObstacleState[spikeTraps.Length];
            for (int i = 0; i < positions.Length; i++) positions[i] = patrolObstacles[i].NetworkPosition;
            for (int i = 0; i < spikes.Length; i++)
                spikes[i] = new SpikeObstacleState { active = spikeTraps[i].IsActive, remainingFraction = spikeTraps[i].RemainingFraction, spikeHeight = spikeTraps[i].NetworkSpikeHeight };
            var message = new ObstacleStateMessage { sequence = ++obstacleSequence, patrolPositions = positions, spikes = spikes };
            if (connection == null) SendToReadyClients(message); else connection.Send(message);
        }

        public void ReceiveObstacleState(ObstacleStateMessage message)
        {
            if (NetworkServer.active || match == null || !started || (hasObstacleState && message.sequence <= lastObstacleSequence) ||
                message.patrolPositions == null || message.patrolPositions.Length != patrolObstacles.Length ||
                message.spikes == null || message.spikes.Length != spikeTraps.Length) return;
            foreach (var p in message.patrolPositions)
                if (!Finite(p.x) || !Finite(p.y) || !Finite(p.z)) return;
            foreach (var spike in message.spikes)
                if (!Finite(spike.remainingFraction) || spike.remainingFraction < 0f || spike.remainingFraction > 1f || !Finite(spike.spikeHeight)) return;
            for (int i = 0; i < patrolObstacles.Length; i++) patrolObstacles[i].ApplyNetworkPosition(message.patrolPositions[i]);
            for (int i = 0; i < spikeTraps.Length; i++) spikeTraps[i].ApplyNetworkState(message.spikes[i].active, message.spikes[i].remainingFraction, message.spikes[i].spikeHeight);
            hasObstacleState = true;
            lastObstacleSequence = message.sequence;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        public void SendMatchState(NetworkConnectionToClient connection = null)
        {
            if (!NetworkServer.active || match == null || !started) return;
            var players = match.Model.Participants;
            byte mask = 0;
            for (int i = 0; i < RoomState.Capacity; i++) if (players[i].IsParticipating) mask |= (byte)(1 << i);
            var message = new MatchStateMessage { sequence = ++matchStateSequence, matchStatus = (byte)match.Model.Status,
                participantMask = mask, remaining = match.Model.RemainingTime,
                status0 = (byte)players[0].Status, status1 = (byte)players[1].Status, status2 = (byte)players[2].Status, status3 = (byte)players[3].Status,
                score0 = players[0].Coins, score1 = players[1].Coins, score2 = players[2].Coins, score3 = players[3].Coins,
                order0 = players[0].FinishOrder, order1 = players[1].FinishOrder, order2 = players[2].FinishOrder, order3 = players[3].FinishOrder };
            if (connection == null) SendToReadyClients(message); else connection.Send(message);
        }

        public void ReceiveMatchState(MatchStateMessage message)
        {
            if (NetworkServer.active || match == null || !hasAuthoritativeRules || (hasMatchState && message.sequence <= replicaMatchState.sequence)) return;
            if (message.matchStatus > (byte)MatchStatus.Finished || (message.participantMask & ~15) != 0 || message.participantMask == 0 ||
                float.IsNaN(message.remaining) || float.IsInfinity(message.remaining) || message.remaining < 0f || message.remaining > authoritativeRules.durationSeconds + 0.01f) return;
            for (int i = 0; i < RoomState.Capacity; i++)
                if (message.StatusAt(i) > (byte)ParticipantStatus.Lost || message.ScoreAt(i) < 0 || message.OrderAt(i) < 0 || message.OrderAt(i) > RoomState.Capacity ||
                    (hasMatchState && (replicaMatchState.StatusAt(i) == (byte)ParticipantStatus.Won || replicaMatchState.StatusAt(i) == (byte)ParticipantStatus.Lost) && message.StatusAt(i) != replicaMatchState.StatusAt(i))) return;
            if (hasMatchState && replicaMatchState.matchStatus == (byte)MatchStatus.Finished && message.matchStatus != (byte)MatchStatus.Finished) return;
            replicaMatchState = message; hasMatchState = true;
            if (message.matchStatus == (byte)MatchStatus.Finished)
            {
                match.Coins.ClearReplicaWarnings();
                if (started) for (int i = 0; i < RoomState.Capacity; i++)
                    if (network == null || i != network.LocalSlot) SetRemoteAimTarget(i, false, Vector3.zero, 0f);
                if (network != null) network.ClearRecoverySession();
            }
            if (!started) return;
            for (int i = 0; i < RoomState.Capacity; i++)
                if (StatusAt(i) == ParticipantStatus.Won || StatusAt(i) == ParticipantStatus.Lost)
                {
                    if (network == null || i != network.LocalSlot) SetRemoteAimTarget(i, false, Vector3.zero, 0f);
                    match.Characters[i].SetActiveState(false);
                }
        }

        public void SendGridSnapshot(NetworkConnectionToClient connection = null)
        {
            if (!NetworkServer.active || match == null) return;
            var grid = match.Model.Grid;
            var owners = new byte[grid.Width * grid.Height];
            for (int x = 0; x < grid.Width; x++) for (int y = 0; y < grid.Height; y++)
            {
                int? owner = grid.OwnerAt(new GridPosition(x, y));
                owners[x * grid.Height + y] = owner.HasValue ? (byte)(owner.Value + 1) : (byte)0;
            }
            var snapshot = new GridSnapshotMessage { version = gridVersion, owners = owners };
            if (connection == null) SendToReadyClients(snapshot);
            else connection.Send(snapshot);
        }

        public void BroadcastGridChange(GridPosition position, int owner)
        {
            if (!NetworkServer.active || !started) return;
            unchecked { gridVersion++; }
            SendToReadyClients(new GridChangeMessage { version = gridVersion, x = (ushort)position.X, y = (ushort)position.Y, owner = (byte)(owner + 1) });
        }

        public void ReceiveGridSnapshot(GridSnapshotMessage message)
        {
            if (NetworkServer.active || match == null || (hasGridSnapshot && message.version < gridVersion)) return;
            if (!match.Model.Grid.ApplyReplicaSnapshot(message.owners)) { RequestGridSnapshot(); return; }
            gridVersion = message.version; hasGridSnapshot = true; gridResyncPending = false;
            match.Grid.Refresh(match.Model.Grid);
        }

        public void ReceiveGridChange(GridChangeMessage message)
        {
            if (NetworkServer.active || match == null) return;
            if (hasGridSnapshot && message.version <= gridVersion) return;
            if (!hasGridSnapshot || gridResyncPending || message.version != gridVersion + 1 ||
                !match.Model.Grid.ApplyReplicaOwner(new GridPosition(message.x, message.y), message.owner))
            {
                RequestGridSnapshot();
                return;
            }
            gridVersion = message.version;
            match.Grid.Refresh(match.Model.Grid);
        }

        private void RequestGridSnapshot()
        {
            if (gridResyncPending || !NetworkClient.isConnected) return;
            gridResyncPending = true;
            NetworkClient.Send(new GridSnapshotRequest());
        }

        public void SendCoinSnapshot(NetworkConnectionToClient connection = null)
        {
            if (!NetworkServer.active || match == null) return;
            var scores = match.Model.Participants;
            var message = new CoinSnapshotMessage { version = coinVersion, entries = match.Coins.CaptureReplicaEntries(),
                score0 = scores[0].Coins, score1 = scores[1].Coins,
                score2 = scores[2].Coins, score3 = scores[3].Coins };
            if (connection == null) SendToReadyClients(message); else connection.Send(message);
        }

        public void BroadcastCoinChange(byte operation, CoinEntry entry)
        {
            if (!NetworkServer.active || !started) return;
            unchecked { coinVersion++; }
            var scores = match.Model.Participants;
            SendToReadyClients(new CoinChangeMessage { version = coinVersion, operation = operation, entry = entry,
                score0 = scores[0].Coins, score1 = scores[1].Coins, score2 = scores[2].Coins, score3 = scores[3].Coins });
        }

        public void ReceiveCoinSnapshot(CoinSnapshotMessage message)
        {
            if (NetworkServer.active || match == null || (hasCoinSnapshot && message.version < coinVersion)) return;
            if (!ValidScores(message.score0, message.score1, message.score2, message.score3) ||
                !match.Coins.ApplyReplicaSnapshot(message.entries)) { RequestCoinSnapshot(); return; }
            SetScores(message.score0, message.score1, message.score2, message.score3);
            coinVersion = message.version; hasCoinSnapshot = true; coinResyncPending = false;
        }

        public void ReceiveCoinChange(CoinChangeMessage message)
        {
            if (NetworkServer.active || match == null) return;
            if (hasCoinSnapshot && message.version <= coinVersion) return;
            if (!hasCoinSnapshot || coinResyncPending || message.version != coinVersion + 1 ||
                !ValidScores(message.score0, message.score1, message.score2, message.score3) ||
                !match.Coins.ApplyReplicaChange(message.operation, message.entry))
            { RequestCoinSnapshot(); return; }
            SetScores(message.score0, message.score1, message.score2, message.score3); coinVersion = message.version;
        }

        private static bool ValidScores(int a, int b, int c, int d) => a >= 0 && b >= 0 && c >= 0 && d >= 0;
        private void SetScores(int a, int b, int c, int d) { replicaScores[0] = a; replicaScores[1] = b; replicaScores[2] = c; replicaScores[3] = d; }
        private void RequestCoinSnapshot()
        {
            if (coinResyncPending || !NetworkClient.isConnected) return;
            coinResyncPending = true; NetworkClient.Send(new CoinSnapshotRequest());
        }

        private PaintProgressEntry CapturePaintProgress(int slot)
        {
            var character = match.Characters[slot];
            var state = character.PaintProgress;
            if (!IsSlotActive(slot) || !state.IsActive || !match.Model.Grid.Contains(state.Cell)) return default;
            float duration = MatchDifficultySettings.PaintDurationFor(match.Model.PaintRule);
            return new PaintProgressEntry { active = true, x = (ushort)state.Cell.X, y = (ushort)state.Cell.Y,
                percent = (byte)Mathf.Clamp(Mathf.RoundToInt(state.Elapsed / duration * 100f), 0, 100) };
        }

        public void SendPaintProgress(NetworkConnectionToClient connection = null)
        {
            if (!NetworkServer.active || !started || match == null || match.Characters == null) return;
            var message = new PaintProgressMessage { sequence = ++paintSequence, p0 = CapturePaintProgress(0), p1 = CapturePaintProgress(1),
                p2 = CapturePaintProgress(2), p3 = CapturePaintProgress(3) };
            if (connection == null) SendToReadyClients(message); else connection.Send(message);
        }

        public static bool ValidPaintProgressEntry(PaintProgressEntry entry, int width, int height)
            => !entry.active || (entry.x < width && entry.y < height && entry.percent <= 100);

        public void ReceivePaintProgress(PaintProgressMessage message)
        {
            if (NetworkServer.active || !started || !hasAuthoritativeRules || match == null || match.Model == null ||
                match.Characters == null || message.sequence == 0 || message.sequence <= lastPaintSequence) return;
            for (int i = 0; i < RoomState.Capacity; i++)
                if (!ValidPaintProgressEntry(message.At(i), match.Model.Grid.Width, match.Model.Grid.Height)) return;
            lastPaintSequence = message.sequence;
            for (int i = 0; i < RoomState.Capacity; i++)
            {
                var entry = message.At(i);
                match.Characters[i].ApplyPaintProgressReplica(entry.active, new GridPosition(entry.x, entry.y), entry.percent);
            }
        }

        public void SendMineStatus(NetworkConnectionToClient connection = null)
        {
            if (!NetworkServer.active || !started || match == null) return;
            var message = match.Coins.CaptureSchedule();
            message.sequence = ++mineStatusSequence;
            if (connection == null) SendToReadyClients(message); else connection.Send(message);
        }

        public void ReceiveMineStatus(MineStatusMessage message)
        {
            if (NetworkServer.active || match == null || (hasMatchState && replicaMatchState.matchStatus == (byte)MatchStatus.Finished) || (hasMineStatus && message.sequence <= lastMineStatusSequence)) return;
            if (!match.Coins.ApplyReplicaSchedule(message)) return;
            hasMineStatus = true;
            lastMineStatusSequence = message.sequence;
        }

        public bool TryGetReplayAim(int slot, out Vector3 direction, out float charge)
        {
            direction = Vector3.zero;
            charge = 0f;
            if (network == null || slot < 0 || slot >= RoomState.Capacity) return false;
            if (slot == network.LocalSlot)
            {
                direction = aimDirection;
                charge = CombatController.NormalizeCharge(attackChargeHeld, match.Combat.FullChargeSeconds);
                return aiming;
            }
            direction = humanAimDirection[slot];
            charge = humanAimCharge[slot] / 100f;
            return humanAimActive[slot];
        }

        private void UpdateLocalAim()
        {
            int id = network.LocalSlot;
            if (id < 0 || id >= RoomState.Capacity || StatusAt(id) != ParticipantStatus.Active || CurrentMatchStatus != MatchStatus.Playing)
            {
                CancelLocalAim();
                return;
            }
            bool touchPress = !aiming && localInput.ConsumeTouchAttackPress();
            if (!aiming && (localInput.KeyboardAttackDown || localInput.GamepadAttackDown || touchPress))
            {
                aimUsesTouch = touchPress;
                aimUsesGamepad = !aimUsesTouch && !localInput.KeyboardAttackDown && localInput.GamepadAttackDown;
                touchReleaseAtStart = localInput.TouchAttackReleaseAtPress;
                attackChargeHeld = 0f;
                aiming = true;
                match.BeginChargeAudio();
            }
            if (!aiming) return;
            attackChargeHeld += Time.deltaTime;
            match.UpdateChargeAudio(CombatController.NormalizeCharge(attackChargeHeld, match.Combat.FullChargeSeconds));
            if (aimUsesTouch ? localInput.TryTouchAimDirection(Camera.main, out var direction) : localInput.TryAimDirection(aimUsesGamepad, match.Characters[id].transform.position, Camera.main, out direction))
                aimDirection = aimUsesTouch || aimUsesGamepad ? match.AssistAttackDirection(id, direction) : direction;
            if (aimUsesTouch ? !localInput.TouchAttackHeld : !localInput.AttackHeld(aimUsesGamepad))
            {
                bool attack = !aimUsesTouch || localInput.TouchAttackReleaseCount != touchReleaseAtStart;
                // A release over HUD buttons belongs to the UI when attacking with a mouse button; drop the request instead of firing it.
                if (attack && !aimUsesTouch && !aimUsesGamepad && LocalPlayerInput.IsMouseAttackBinding() && LocalPlayerInput.PointerOverGameplayUI()) attack = false;
                float charge = CombatController.NormalizeCharge(attackChargeHeld, match.Combat.FullChargeSeconds);
                CancelLocalAim();
                if (attack && NetworkClient.isConnected)
                {
                    uint sequence = ++nextAttackSequence;
                    if (attackDiagnostics) LogClientAttack(id, sequence, aimDirection, charge);
                    if (!NetworkServer.active && predictedAttacks.TryPredict(sequence))
                        match.Characters[id].PlayAttack(aimDirection, match.Combat.AttackRange, match.Combat.AttackAngle, charge);
                    NetworkClient.Send(new AttackRequest { sequence = sequence, direction = aimDirection, charge = charge });
                }
                return;
            }
            float aimCharge = CombatController.NormalizeCharge(attackChargeHeld, match.Combat.FullChargeSeconds);
            match.Characters[id].SetAttackAim(true, aimDirection, match.Combat.AttackRange, match.Combat.AttackAngle, aimCharge);
            if (!localHumanAimSent || Time.unscaledTime >= nextHumanAimSend) SendLocalHumanAim(true, aimCharge);
        }

        private void SendLocalHumanAim(bool active, float charge)
        {
            if (!NetworkClient.isConnected) { localHumanAimSent = false; return; }
            NetworkClient.Send(new HumanAimInput { sequence = ++nextHumanAimSequence, aiming = active,
                direction = active ? aimDirection : Vector3.zero, charge = active ? (byte)Mathf.Clamp(Mathf.RoundToInt(charge * 100f), 0, 100) : (byte)0 });
            localHumanAimSent = active;
            nextHumanAimSend = Time.unscaledTime + HumanAimSendInterval;
        }

        private void CancelLocalAim()
        {
            int slot = network != null ? network.LocalSlot : -1;
            if (aiming && slot >= 0 && slot < RoomState.Capacity && match != null)
                match.Characters[slot].SetAttackAim(false, aimDirection, 0f, 0f);
            if (aiming && match != null) match.StopChargeAudio();
            if (localHumanAimSent) SendLocalHumanAim(false, 0f);
            aiming = false; attackChargeHeld = 0f;
        }

        public static bool IsValidHumanAim(HumanAimInput input)
        {
            if (input.sequence == 0 || input.charge > 100 || !Finite(input.direction.x) || !Finite(input.direction.y) || !Finite(input.direction.z)) return false;
            if (!input.aiming) return true;
            Vector3 direction = input.direction; direction.y = 0f;
            return direction.sqrMagnitude >= 0.5f && direction.sqrMagnitude <= 1.5f;
        }

        public void ReceiveHumanAim(int slot, HumanAimInput input)
        {
            if (!NetworkServer.active || !started || slot < 0 || slot >= RoomState.Capacity ||
                (humans & (1 << slot)) == 0 || (connectedHumans & (1 << slot)) == 0 ||
                !IsValidHumanAim(input) || input.sequence <= lastHumanAimSequence[slot]) return;
            lastHumanAimSequence[slot] = input.sequence;
            bool active = input.aiming && IsSlotActive(slot) && match.Model.Status == MatchStatus.Playing &&
                match.Model.Participants[slot].Status == ParticipantStatus.Active;
            bool changed = active != humanAimActive[slot];
            humanAimActive[slot] = active;
            humanAimDirection[slot] = active ? Vector3.ProjectOnPlane(input.direction, Vector3.up).normalized : Vector3.zero;
            humanAimCharge[slot] = active ? input.charge : (byte)0;
            lastHumanAimTime[slot] = Time.unscaledTime;
            if (slot != network.LocalSlot)
                SetRemoteAimTarget(slot, active, humanAimDirection[slot], humanAimCharge[slot] / 100f);
            if (changed) SendCombatState();
        }

        private void ClearHumanAim(int slot)
        {
            if (!humanAimActive[slot]) return;
            humanAimActive[slot] = false; humanAimDirection[slot] = Vector3.zero; humanAimCharge[slot] = 0;
            if (network != null && slot != network.LocalSlot && match != null)
                SetRemoteAimTarget(slot, false, Vector3.zero, 0f);
        }

        private void SetRemoteAimTarget(int slot, bool active, Vector3 direction, float charge)
        {
            if (slot < 0 || slot >= RoomState.Capacity || match == null || match.Characters == null) return;
            var state = remoteAimVisuals[slot];
            if (!active)
            {
                if (state.active) match.Characters[slot].SetAttackAim(false, Vector3.zero, 0f, 0f);
                remoteAimVisuals[slot] = default;
                return;
            }
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.000001f) return;
            float targetYaw = Quaternion.LookRotation(direction, Vector3.up).eulerAngles.y;
            state.targetYaw = targetYaw; state.targetCharge = Mathf.Clamp01(charge);
            if (!state.active)
            {
                state.active = true; state.yaw = targetYaw; state.charge = state.targetCharge;
                match.Characters[slot].SetAttackAim(true, direction.normalized, match.Combat.AttackRange, match.Combat.AttackAngle, state.charge);
            }
            remoteAimVisuals[slot] = state;
        }

        private void TickRemoteAimVisuals(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            float blend = 1f - Mathf.Exp(-RemoteAimSmoothSpeed * deltaTime);
            for (int i = 0; i < RoomState.Capacity; i++)
            {
                var state = remoteAimVisuals[i];
                if (!state.active) continue;
                state.yaw = Mathf.LerpAngle(state.yaw, state.targetYaw, blend);
                state.charge = Mathf.Lerp(state.charge, state.targetCharge, blend);
                remoteAimVisuals[i] = state;
                Vector3 direction = Quaternion.Euler(0f, state.yaw, 0f) * Vector3.forward;
                match.Characters[i].SetAttackAim(true, direction, match.Combat.AttackRange, match.Combat.AttackAngle, state.charge);
            }
        }

        private void ClearRemoteAimVisuals()
        {
            for (int i = 0; i < RoomState.Capacity; i++) SetRemoteAimTarget(i, false, Vector3.zero, 0f);
        }

        private bool PruneHumanAims(float now)
        {
            bool changed = false;
            for (int i = 0; i < RoomState.Capacity; i++)
            {
                if (!humanAimActive[i]) continue;
                if ((connectedHumans & (1 << i)) != 0 && match.Model.Status == MatchStatus.Playing &&
                    match.Model.Participants[i].Status == ParticipantStatus.Active && now - lastHumanAimTime[i] <= HumanAimTimeout) continue;
                ClearHumanAim(i); changed = true;
            }
            return changed;
        }

        private void LogClientAttack(int slot, uint sequence, Vector3 direction, float charge)
        {
            var attacker = match.Characters[slot];
            Vector3 origin = attacker.transform.position + attacker.NetworkPresentationOffset;
            Debug.Log($"[LAN Attack] side=client phase=release slot={slot} seq={sequence} localTime={NetworkTime.localTime:F3} rttMs={NetworkTime.rtt * 1000d:F1} originView={origin.ToString("F3")} originSimulation={attacker.transform.position.ToString("F3")} aim={direction.ToString("F3")} charge={charge:F3} range={match.Combat.AttackRange:F3} angle={match.Combat.AttackAngle:F1}", this);
            for (int i = 0; i < RoomState.Capacity; i++)
            {
                if (i == slot) continue;
                var target = match.Characters[i];
                Vector3 shown = target.transform.position + target.NetworkPresentationOffset;
                Vector3 relative = shown - origin; relative.y = 0f;
                bool within = CombatController.IsWithinAttackWithCloseRadius(relative, direction, match.Combat.AttackRange, match.Combat.AttackAngle, match.Combat.CloseAttackRadius);
                Debug.Log($"[LAN Attack] side=client phase=target slot={slot} seq={sequence} target={i} active={IsSlotActive(i)} status={StatusAt(i)} targetView={shown.ToString("F3")} distance={relative.magnitude:F3} angle={Vector3.Angle(direction, relative):F1} visibleWithin={within}", this);
            }
        }

        public void LogServerAttackTarget(int attacker, uint sequence, int target, Vector3 origin, Vector3 aim, Vector3 targetPosition, string outcome)
        {
            if (!attackDiagnostics || sequence == 0) return;
            Vector3 relative = targetPosition - origin; relative.y = 0f;
            Debug.Log($"[LAN Attack] side=server phase=target slot={attacker} seq={sequence} target={target} origin={origin.ToString("F3")} targetPosition={targetPosition.ToString("F3")} distance={relative.magnitude:F3} angle={Vector3.Angle(aim, relative):F1} range={match.Combat.AttackRange:F3} limitAngle={match.Combat.AttackAngle:F1} outcome={outcome}", this);
        }

        public bool ReceiveAttack(int slot, AttackRequest request)
        {
            if (!NetworkServer.active || !started || match.Model.Status != MatchStatus.Playing || !IsSlotActive(slot) || (humans & (1 << slot)) == 0 || (connectedHumans & (1 << slot)) == 0 || request.sequence <= lastAttackSequence[slot])
            {
                if (attackDiagnostics)
                {
                    string reason = !NetworkServer.active ? "not_server" : !started ? "match_not_started" :
                        slot < 0 || slot >= RoomState.Capacity ? "invalid_slot" : !IsSlotActive(slot) ? "slot_inactive" :
                        (humans & (1 << slot)) == 0 ? "not_human" : (connectedHumans & (1 << slot)) == 0 ? "disconnected" : "stale_sequence";
                    Debug.Log($"[LAN Attack] side=server phase=request slot={slot} seq={request.sequence} accepted=false reason={reason}", this);
                }
                return false;
            }
            lastAttackSequence[slot] = request.sequence;
            var d = request.direction;
            if (!Finite(d.x) || !Finite(d.y) || !Finite(d.z))
            {
                if (attackDiagnostics) Debug.Log($"[LAN Attack] side=server phase=request slot={slot} seq={request.sequence} accepted=false reason=invalid_direction", this);
                return false;
            }
            d.y = 0f;
            if (d.sqrMagnitude < 0.000001f || d.sqrMagnitude > 4f)
            {
                if (attackDiagnostics) Debug.Log($"[LAN Attack] side=server phase=request slot={slot} seq={request.sequence} accepted=false reason=invalid_direction", this);
                return false;
            }
            // Charge only scales knockback, and an invalid value must not escalate into a damaging hit.
            float charge = float.IsNaN(request.charge) || float.IsInfinity(request.charge) ? 0f : Mathf.Clamp01(request.charge);
            bool accepted = match.Combat.TryNetworkSwing(slot, d.normalized, charge, request.sequence);
            if (attackDiagnostics) Debug.Log($"[LAN Attack] side=server phase=request slot={slot} seq={request.sequence} localTime={NetworkTime.localTime:F3} accepted={accepted} reason={(accepted ? "accepted" : match.Combat.AttackUnavailableReason(slot))} charge={charge:F3}", this);
            return accepted;
        }

        public void BroadcastAttack(int slot, Vector3 direction, float chargeRatio, uint requestSequence)
        {
            if (NetworkServer.active) SendToReadyClients(new AttackEvent { slot = (byte)slot, requestSequence = requestSequence, direction = direction, charge = Mathf.Clamp01(chargeRatio) });
        }

        public void ReceiveAttackResponse(AttackResponse response)
        {
            if (NetworkServer.active || response.sequence == 0) return;
            if (attackDiagnostics) Debug.Log($"[LAN Attack] side=client phase=response slot={network.LocalSlot} seq={response.sequence} accepted={response.accepted}", this);
            // An accepted request is cleared by its broadcast event. A rejected visual finishes
            // naturally: clearing it could cancel a newer predicted swing already in progress.
            if (!response.accepted) predictedAttacks.Reject(response.sequence);
        }

        public void BroadcastDamage(int slot, bool obstacle)
        {
            if (NetworkServer.active && started && slot >= 0 && slot < RoomState.Capacity)
                SendToReadyClients(new DamageEvent { slot = (byte)slot, kind = obstacle ? (byte)0 : (byte)1 });
        }

        public void ReceiveDamageEvent(DamageEvent message)
        {
            if (NetworkServer.active || !started || match == null || network == null || network.ClientResuming ||
                message.slot >= RoomState.Capacity || message.kind > 1) return;
            match.NotifyNetworkDamage(message.slot, message.kind == 0);
        }

        public void ReceiveAttackEvent(AttackEvent message)
        {
            if (NetworkServer.active || match == null || network == null || message.slot >= RoomState.Capacity) return;
            if (message.slot == network.LocalSlot && !predictedAttacks.ShouldPlayEvent(message.requestSequence)) return;
            if (message.slot != network.LocalSlot) SetRemoteAimTarget(message.slot, false, Vector3.zero, 0f);
            float charge = float.IsNaN(message.charge) || float.IsInfinity(message.charge) ? 0f : Mathf.Clamp01(message.charge);
            match.Characters[message.slot].PlayAttack(message.direction, match.Combat.AttackRange, match.Combat.AttackAngle, charge);
        }

        public void BroadcastCorpse(int slot, Vector3 position, Vector3 direction, float distance, byte reason)
        {
            if (!NetworkServer.active || started == false) return;
            if (float.IsNaN(distance) || float.IsInfinity(distance) || distance < 0f || distance > 64f) return;
            SendToReadyClients(new CorpseEvent { slot = (byte)slot, position = position, flight = direction, distance = distance, reason = reason });
        }

        public void ReceiveCorpseEvent(CorpseEvent message)
        {
            if (NetworkServer.active || match == null || message.slot >= RoomState.Capacity) return;
            if (!Finite(message.position.x) || !Finite(message.position.y) || !Finite(message.position.z) ||
                !Finite(message.flight.x) || !Finite(message.flight.y) || !Finite(message.flight.z)) return;
            if (message.flight.sqrMagnitude > 400f) return;
            if (float.IsNaN(message.distance) || float.IsInfinity(message.distance) || message.distance < 0f || message.distance > 64f) return;
            if (message.reason > (byte)KnockoutReason.Wall) return;
            match.SpawnCorpse(message.slot, match.Grid.WorldToCell(message.position), message.flight, message.distance, (KnockoutReason)message.reason);
        }

        public void BroadcastCombatHit(int attacker, int target, float charge)
        {
            if (!NetworkServer.active || !started) return;
            float value = float.IsNaN(charge) || float.IsInfinity(charge) ? 0f : Mathf.Clamp01(charge);
            SendToReadyClients(new CombatHitEvent { attacker = (byte)attacker, target = (byte)target, charge = value });
        }

        public void ReceiveCombatHitEvent(CombatHitEvent message)
        {
            if (NetworkServer.active || match == null) return;
            if (message.attacker >= RoomState.Capacity || message.target >= RoomState.Capacity) return;
            float charge = float.IsNaN(message.charge) || float.IsInfinity(message.charge) ? 0f : Mathf.Clamp01(message.charge);
            match.RaiseAttackLanded(message.attacker, message.target, charge);
        }

        public void BroadcastFeedEvent(MatchFeedEvent feedEvent)
        {
            if (!NetworkServer.active || !started || network == null) return;
            var message = new MatchFeedEventMessage
            {
                eventType = (byte)feedEvent.Type,
                primarySlot = feedEvent.PrimarySlot,
                secondarySlot = feedEvent.SecondarySlot,
                mineIndex = feedEvent.MineIndex,
                value = feedEvent.Value,
                reason = (byte)feedEvent.Reason
            };
            SendToReadyClients(message);
        }

        public void ReceiveFeedEvent(MatchFeedEventMessage message)
        {
            if (NetworkServer.active || !started || match == null || network == null || network.ClientResuming) return;
            if (message.eventType > (byte)MatchFeedEventType.PlayerRespawned ||
                message.reason > (byte)EliminationReason.Forfeit ||
                message.primarySlot < -1 || message.primarySlot >= RoomState.Capacity ||
                message.secondarySlot < -1 || message.secondarySlot >= RoomState.Capacity ||
                message.mineIndex < -1 || message.mineIndex >= 4 ||
                message.value < 0) return;
            var feedEvent = new MatchFeedEvent
            {
                Type = (MatchFeedEventType)message.eventType,
                PrimarySlot = message.primarySlot,
                SecondarySlot = message.secondarySlot,
                MineIndex = message.mineIndex,
                Value = message.value,
                Reason = (EliminationReason)message.reason
            };
            match.RaiseNetworkFeedEvent(feedEvent);
        }

        private CombatParticipant CaptureCombatParticipant(int slot)
        {
            var p = match.Model.Participants[slot];
            return new CombatParticipant { status = (byte)p.Status, health = p.Health, maxHealth = p.MaxHealth,
                stamina = match.StaminaAt(slot).Current, position = match.Characters[slot].transform.position,
                holeKnockout = p.Status == ParticipantStatus.Respawning && match.Combat.IsHoleKnockout(slot),
                falling = p.Status == ParticipantStatus.Respawning && match.Combat.IsFalling(slot),
                fallProgress = p.Status == ParticipantStatus.Respawning ? (byte)Mathf.Clamp(Mathf.RoundToInt(match.Combat.FallProgress(slot) * 100f), 0, 100) : (byte)0,
                npcPersonality = (humans & (1 << slot)) == 0 && (visible & (1 << slot)) != 0 ? match.Npcs.PersonalityCode(slot) : (byte)0,
                npcWindup = match.Npcs.IsWindingUp(slot), npcWindupDirection = match.Npcs.WindupDirection(slot),
                npcWindupCharge = (byte)Mathf.Clamp(Mathf.RoundToInt(match.Npcs.WindupCharge(slot) * 100f), 0, 100),
                humanAiming = humanAimActive[slot], humanAimDirection = humanAimDirection[slot], humanAimCharge = humanAimCharge[slot] };
        }

        public void SendCombatState(NetworkConnectionToClient connection = null)
        {
            if (!NetworkServer.active || match == null) return;
            var message = new CombatStateMessage { sequence = ++combatSequence, serverTime = NetworkTime.localTime, p0 = CaptureCombatParticipant(0),
                p1 = CaptureCombatParticipant(1), p2 = CaptureCombatParticipant(2), p3 = CaptureCombatParticipant(3) };
            if (connection == null) SendToReadyClients(message); else connection.Send(message);
        }

        public void ReceiveCombatState(CombatStateMessage message)
        {
            if (NetworkServer.active || match == null || (hasCombatState && message.sequence <= lastCombatSequence) ||
                double.IsNaN(message.serverTime) || double.IsInfinity(message.serverTime) || message.serverTime < 0d) return;
            for (int i = 0; i < RoomState.Capacity; i++)
            {
                var p = message.Participant(i);
                if (p.status > (byte)ParticipantStatus.Lost || p.npcPersonality > 3 || p.health < 0 || p.maxHealth < 0 || p.health > p.maxHealth ||
                    float.IsNaN(p.stamina) || float.IsInfinity(p.stamina) || p.stamina < 0f ||
                    float.IsNaN(p.position.x) || float.IsInfinity(p.position.x) || float.IsNaN(p.position.y) || float.IsInfinity(p.position.y) ||
                    float.IsNaN(p.position.z) || float.IsInfinity(p.position.z) || !Finite(p.npcWindupDirection.x) || !Finite(p.npcWindupDirection.y) || !Finite(p.npcWindupDirection.z) ||
                    p.npcWindupCharge > 100 || p.humanAimCharge > 100 || p.fallProgress > 100 ||
                    (p.falling && (!p.holeKnockout || p.status != (byte)ParticipantStatus.Respawning)) ||
                    (p.holeKnockout && p.status != (byte)ParticipantStatus.Respawning) ||
                    !Finite(p.humanAimDirection.x) || !Finite(p.humanAimDirection.y) || !Finite(p.humanAimDirection.z) ||
                    (p.humanAiming && (p.humanAimDirection.sqrMagnitude < 0.5f || p.humanAimDirection.sqrMagnitude > 1.5f)) ||
                    (p.npcWindup && (p.npcWindupDirection.sqrMagnitude < 0.5f || p.npcWindupDirection.sqrMagnitude > 1.5f))) return;
            }
            bool hadCombatState = hasCombatState;
            hasCombatState = true;
            for (int i = 0; i < RoomState.Capacity; i++)
            {
                var p = message.Participant(i);
                bool wasFalling = hadCombatState && replicaCombat[i].falling;
                bool respawned = hadCombatState && replicaCombat[i].status != (byte)ParticipantStatus.Active && p.status == (byte)ParticipantStatus.Active;
                bool knockedOutNow = (!hadCombatState || replicaCombat[i].status == (byte)ParticipantStatus.Active) && p.status == (byte)ParticipantStatus.Respawning;
                replicaCombat[i] = p;
                if (!started) continue;
                if (respawned)
                {
                    if (i == network.LocalSlot) { pendingInputs.Clear(); predictionReady = false; match.Characters[i].ResetNetworkPresentation(); }
                    respawnCutoff[i] = message.serverTime;
                    respawnPending[i] = true;
                    match.Characters[i].SetActiveState(false);
                    match.Characters[i].ResetFallVisual();
                    match.Characters[i].ApplyNetworkPosition(p.position);
                    match.SyncKnockoutViewFromReplica(i, false);
                }
                else if (knockedOutNow) match.SyncKnockoutViewFromReplicaReason(i, true, p.holeKnockout ? KnockoutReason.Hole : KnockoutReason.Swing);
                bool showFalling = p.falling && (visible & (1 << i)) != 0;
                match.Characters[i].SetActiveState(showFalling || ((visible & (1 << i)) != 0 && StatusAt(i) == ParticipantStatus.Active));
                if (showFalling)
                {
                    if (!wasFalling)
                    {
                        if (i == network.LocalSlot) { pendingInputs.Clear(); predictionReady = false; }
                        match.Characters[i].ApplyNetworkPosition(p.position);
                        match.Characters[i].BeginFall();
                    }
                    match.Characters[i].SetFallProgress(p.fallProgress / 100f);
                }
                if ((humans & (1 << i)) == 0)
                {
                    match.Characters[i].SetDisplayName(NpcController.PersonalityName(p.npcPersonality));
                    SetRemoteAimTarget(i, p.npcWindup && p.status == (byte)ParticipantStatus.Active && CurrentMatchStatus != MatchStatus.Finished,
                        p.npcWindupDirection, p.npcWindupCharge / 100f);
                }
                else if (i != network.LocalSlot)
                {
                    SetRemoteAimTarget(i, p.humanAiming && p.status == (byte)ParticipantStatus.Active && CurrentMatchStatus != MatchStatus.Finished,
                        p.humanAimDirection, p.humanAimCharge / 100f);
                }
            }
            hasCombatState = true; lastCombatSequence = message.sequence;
        }

        public bool ReceiveInput(int slot, MovementInput input)
        {
            if (!started || (startScheduled && (match == null || match.Model == null || match.Model.Status != MatchStatus.Playing)) || slot < 0 || slot >= RoomState.Capacity || (humans & (1 << slot)) == 0 || (connectedHumans & (1 << slot)) == 0 || input.sequence == 0 || input.sequence <= receivedInputSequence[slot]) return true;
            Vector2 direction = input.direction;
            if (float.IsNaN(direction.x) || float.IsInfinity(direction.x) || float.IsNaN(direction.y) || float.IsInfinity(direction.y) ||
                !Finite(input.deltaTime) || input.deltaTime <= 0f || input.deltaTime > 0.05f) return true;
            // Do not acknowledge a later input after silently dropping an earlier command.
            if (slot != network.LocalSlot && serverInputQueues[slot].Count >= 128) return false;
            receivedInputSequence[slot] = input.sequence;
            inputs[slot] = Vector3.ClampMagnitude(new Vector3(direction.x, 0f, direction.y), 1f);
            sprintInputs[slot] = input.sprint;
            inputTimes[slot] = Time.unscaledTime;
            if (slot != network.LocalSlot) serverInputQueues[slot].Enqueue(input);
            return true;
        }

        public void SuspendPlayer(int slot)
        {
            if (slot < 0 || slot >= RoomState.Capacity || !started || (humans & (1 << slot)) == 0) return;
            connectedHumans = (byte)(connectedHumans & ~(1 << slot));
            ClearHumanAim(slot);
            inputs[slot] = Vector3.zero; sprintInputs[slot] = false; inputTimes[slot] = float.NegativeInfinity;
            if (NetworkServer.active) SendCombatState();
            serverInputQueues[slot].Clear(); serverInputBudget[slot] = 0f;
            match.Characters[slot].StopNetworkInput();
        }

        public void RestorePlayer(int slot)
        {
            if (slot < 0 || slot >= RoomState.Capacity || !started || (humans & (1 << slot)) == 0) return;
            connectedHumans |= (byte)(1 << slot);
            inputs[slot] = Vector3.zero; sprintInputs[slot] = false; inputTimes[slot] = float.NegativeInfinity;
            lastHumanAimSequence[slot] = 0;
            ClearHumanAim(slot);
            lastAttackSequence[slot] = 0;
            receivedInputSequence[slot] = 0; processedInputSequence[slot] = 0;
            serverInputQueues[slot].Clear(); serverInputBudget[slot] = 0f;
        }

        public void RemovePlayer(int slot)
        {
            if (slot < 0 || slot >= RoomState.Capacity || !started) return;
            humans = (byte)(humans & ~(1 << slot));
            ClearHumanAim(slot);
            connectedHumans = (byte)(connectedHumans & ~(1 << slot));
            visible = (byte)(visible & ~(1 << slot));
            inputs[slot] = Vector3.zero;
            sprintInputs[slot] = false;
            match.Characters[slot].SetActiveState(false);
            if (NetworkServer.active && match.Model.Status == MatchStatus.Playing)
            {
                if (match.Rules.Forfeit(slot))
                {
                    var evt = MatchFeedEvent.CreatePlayerEliminated(slot, EliminationReason.Forfeit);
                    match.RaiseNetworkFeedEvent(evt);
                    BroadcastFeedEvent(evt);
                }
                SendMatchState();
                SendCombatState();
            }
        }

        public void ReceiveSnapshot(MovementSnapshot snapshot)
        {
            if (!started || NetworkServer.active) return;
            if (snapshots.Count > 0 && snapshot.serverTime <= snapshots[snapshots.Count - 1].serverTime) return;
            if (movementDiagnostics)
            {
                float now = Time.unscaledTime;
                if (diagnosticLastSnapshotAt >= 0f)
                {
                    float interval = now - diagnosticLastSnapshotAt;
                    diagnosticSnapshotIntervalSum += interval;
                    diagnosticSnapshotIntervalMax = Mathf.Max(diagnosticSnapshotIntervalMax, interval);
                    diagnosticSnapshotCount++;
                }
                diagnosticLastSnapshotAt = now;
            }
            if (snapshots.Count == MaximumSnapshots) snapshots.RemoveAt(0);
            snapshots.Add(snapshot);
            if (!hasSnapshot)
            {
                ApplySnapshot(snapshot, snapshot, 0f);
                hasSnapshot = true;
            }
            ReconcileLocalMovement(snapshot);
        }

        private int spectateSlot = -1;
        public int SpectateSlot => spectateSlot;
        public bool IsSpectating => started && CurrentMatchStatus == MatchStatus.Playing && StatusAt(network.LocalSlot) == ParticipantStatus.Lost;

        public void NextSpectatorTarget() { touchSpectatorNext = true; }

        private void UpdateSpectator()
        {
            if (!IsSpectating) return;
            bool next = touchSpectatorNext || Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.JoystickButton5);
            touchSpectatorNext = false;
            bool valid = spectateSlot >= 0 && IsParticipant(spectateSlot) && StatusAt(spectateSlot) == ParticipantStatus.Active && IsSlotActive(spectateSlot);
            if (valid && !next) return;
            int start = spectateSlot < 0 ? network.LocalSlot : spectateSlot;
            spectateSlot = -1;
            for (int n = 1; n <= RoomState.Capacity; n++)
            {
                int candidate = (start + n) % RoomState.Capacity;
                if (candidate == network.LocalSlot || !IsParticipant(candidate) || StatusAt(candidate) != ParticipantStatus.Active || !IsSlotActive(candidate)) continue;
                spectateSlot = candidate;
                break;
            }
            if (spectateSlot >= 0) match.SetViewTarget(spectateSlot);
        }

        private void Update()
        {
            if (network == null || match == null) return;
            if (!started) return;
            if (startScheduled && match.Model.Status == MatchStatus.Waiting && NetworkTime.time >= scheduledStartTime)
            {
                if (match.Rules.StartMatch())
                {
                    match.SuppressGamepadActionsUntilReleased();
                    if (NetworkServer.active) match.BeginReplayRecording(true, network.SendReplay);
                }
            }
            if (!NetworkServer.active && (network.ClientResuming || !NetworkClient.isConnected)) { predictedAttacks.Reset(); ClearRemoteAimVisuals(); }
            else TickRemoteAimVisuals(Time.unscaledDeltaTime);
            bool menuOpen = gameUI != null && gameUI.NetworkMenuOpen;
            if (Application.isFocused && !menuOpen) UpdateSpectator();
            bool canSendLocalInput = !network.ClientResuming && CurrentMatchStatus == MatchStatus.Playing && StatusAt(network.LocalSlot) == ParticipantStatus.Active && NetworkClient.isConnected;
            if (canSendLocalInput)
            {
                if (NetworkServer.active)
                {
                    if (Time.unscaledTime >= nextInput)
                    {
                        nextInput = Time.unscaledTime + 0.01f;
                        Vector3 direction = menuOpen || !Application.isFocused ? Vector3.zero : localInput.Movement;
                        bool sprint = !menuOpen && Application.isFocused && localInput.SprintHeld;
                        SendLocalMovementInput(direction, sprint, Time.deltaTime);
                    }
                }
                else
                {
                    Vector3 direction = menuOpen || !Application.isFocused ? Vector3.zero : localInput.Movement;
                    bool sprint = !menuOpen && Application.isFocused && localInput.SprintHeld;
                    float frameDelta = Mathf.Clamp(Time.deltaTime, 0.0001f, MaxMovementInputDelta);
                    bool stateChanged = !hasSentMovementInput || (direction - lastSentInputDirection).sqrMagnitude > 0.0001f || sprint != lastSentInputSprint;
                    if (stateChanged)
                    {
                        if (clientInputHasPending && clientInputAccumulatedDelta > 0f)
                        {
                            SendLocalMovementInput(clientInputPendingDirection, clientInputPendingSprint, clientInputAccumulatedDelta);
                            clientInputAccumulatedDelta = 0f;
                            clientInputHasPending = false;
                        }
                        SendLocalMovementInput(direction, sprint, frameDelta);
                    }
                    else
                    {
                        if (clientInputHasPending && clientInputAccumulatedDelta + frameDelta > MaxMovementInputDelta)
                        {
                            SendLocalMovementInput(clientInputPendingDirection, clientInputPendingSprint, clientInputAccumulatedDelta);
                            clientInputAccumulatedDelta = 0f;
                            clientInputHasPending = false;
                        }
                        clientInputPendingDirection = direction;
                        clientInputPendingSprint = sprint;
                        clientInputAccumulatedDelta += frameDelta;
                        clientInputHasPending = true;
                        float sendInterval = direction.sqrMagnitude > 0.0001f || sprint ? ClientMovementSendInterval : ClientIdleSendInterval;
                        if (clientInputAccumulatedDelta >= sendInterval)
                        {
                            SendLocalMovementInput(clientInputPendingDirection, clientInputPendingSprint, clientInputAccumulatedDelta);
                            clientInputAccumulatedDelta = 0f;
                            clientInputHasPending = false;
                        }
                    }
                }
            }
            else if (!NetworkServer.active)
            {
                clientInputAccumulatedDelta = 0f;
                clientInputHasPending = false;
                hasSentMovementInput = false;
                pendingInputs.Clear(); predictionReady = false;
                if (network.LocalSlot >= 0 && network.LocalSlot < RoomState.Capacity) match.Characters[network.LocalSlot].ResetNetworkPresentation();
            }
            if (!NetworkServer.active && CurrentMatchStatus == MatchStatus.Finished) { CancelLocalAim(); if (hasSnapshot) UpdatePlayback(); return; }
            if (CurrentMatchStatus == MatchStatus.Playing && Application.isFocused && !network.ClientResuming && !menuOpen) UpdateLocalAim();
            else if (aiming || localHumanAimSent) CancelLocalAim();
            if (CurrentMatchStatus == MatchStatus.Playing) match.Coins.Tick(Time.deltaTime);
            if (NetworkServer.active)
            {
                if (PruneHumanAims(Time.unscaledTime)) SendCombatState();
                float dt = Mathf.Min(Time.deltaTime, match.Model.RemainingTime);
                if (match.Model.Status == MatchStatus.Playing)
                {
                match.Combat.Tick(dt);
                for (int i = 0; i < RoomState.Capacity && match.Model.Status == MatchStatus.Playing; i++)
                {
                    if ((visible & (1 << i)) == 0) continue;
                    bool human = (humans & (1 << i)) != 0;
                    bool active = match.Model.Participants[i].Status == ParticipantStatus.Active;
                    if (human)
                    {
                        if (i == network.LocalSlot)
                        {
                            bool inputFresh = Time.unscaledTime - inputTimes[i] <= 0.3f;
                            Vector3 direction = inputFresh ? inputs[i] : Vector3.zero;
                            TickServerMovement(i, direction, inputFresh && sprintInputs[i], active, dt);
                            if (inputFresh) processedInputSequence[i] = receivedInputSequence[i];
                        }
                        else TickServerInputQueue(i, active, dt);
                    }
                    else
                    {
                        match.Rules.TickStamina(i, dt, active && !match.Characters[i].IsKnockedBack,
                            false, false, match.SprintStaminaPerSecond, match.StaminaRecoveryPerSecond);
                        match.Npcs.Tick(i, dt);
                    }
                    match.Characters[i].TickAttackKnockback(dt);
                }
                for (int i = 0; i < RoomState.Capacity && match.Model.Status == MatchStatus.Playing; i++)
                    if ((visible & (1 << i)) != 0) match.Characters[i].TickPaintProgress(dt);
                match.Coins.AdvanceMatch(dt);
                match.Rules.AdvanceTime(dt);
                }
                for (int i = 0; i < RoomState.Capacity; i++)
                    if (match.Model.Participants[i].Status == ParticipantStatus.Won || match.Model.Participants[i].Status == ParticipantStatus.Lost)
                        match.Characters[i].SetActiveState(false);
                bool finished = match.Model.Status == MatchStatus.Finished;
                if (finished) { match.Npcs.CancelAllWindups(); network.MarkMatchFinished(); }
                if ((finished && !finalStateSent) || (!finished && Time.unscaledTime >= nextMatchState))
                {
                    nextMatchState = Time.unscaledTime + 0.1f;
                    SendMatchState();
                    if (finished) { SendCombatState(); finalStateSent = true; }
                }
                if (finished) return;
                if (Time.unscaledTime >= nextObstacleState) { nextObstacleState = Time.unscaledTime + 0.1f; SendObstacleState(); }
                if (Time.unscaledTime >= nextCombatState) { nextCombatState = Time.unscaledTime + 0.1f; SendCombatState(); }
                if (Time.unscaledTime >= nextMineStatus) { nextMineStatus = Time.unscaledTime + 0.25f; SendMineStatus(); }
                if (Time.unscaledTime >= nextPaintStatus) { nextPaintStatus = Time.unscaledTime + 0.05f; SendPaintProgress(); }
                if (Time.unscaledTime >= nextSnapshot)
                {
                    nextSnapshot = Time.unscaledTime + 0.01f;
                    SendMovementState();
                }
            }
            else if (hasSnapshot) UpdatePlayback();
            if (movementDiagnostics) UpdateMovementDiagnostics();
        }

        private void ObserveDiagnosticInput(Vector3 direction)
        {
            int slot = network.LocalSlot;
            if (slot < 0 || slot >= RoomState.Capacity) return;
            if (diagnosticPreviousInput.sqrMagnitude < 0.001f && direction.sqrMagnitude >= 0.001f)
            {
                diagnosticStartedAt = Time.unscaledTime;
                diagnosticStartPosition = match.Characters[slot].transform.position;
                diagnosticDirection = direction.normalized;
                diagnosticWaiting = true;
            }
            if (direction.sqrMagnitude < 0.001f) diagnosticWaiting = false;
            diagnosticPreviousInput = direction;
        }

        private void UpdateMovementDiagnostics()
        {
            int slot = network.LocalSlot;
            if (slot < 0 || slot >= RoomState.Capacity) return;
            float now = Time.unscaledTime;
            if (diagnosticWaiting)
            {
                Vector3 delta = match.Characters[slot].transform.position - diagnosticStartPosition;
                if (Vector3.Dot(delta, diagnosticDirection) >= 0.01f)
                {
                    diagnosticResponses[diagnosticResponseNext] = (now - diagnosticStartedAt) * 1000f;
                    diagnosticResponseNext = (diagnosticResponseNext + 1) % diagnosticResponses.Length;
                    diagnosticResponseCount = Mathf.Min(diagnosticResponseCount + 1, diagnosticResponses.Length);
                    diagnosticWaiting = false;
                }
                else if (now - diagnosticStartedAt > 2f) diagnosticWaiting = false;
            }
            if (now < diagnosticNextReport) return;
            diagnosticNextReport = now + 10f;
            float p50 = 0f, p95 = 0f;
            if (diagnosticResponseCount > 0)
            {
                var sorted = new float[diagnosticResponseCount];
                System.Array.Copy(diagnosticResponses, sorted, diagnosticResponseCount);
                System.Array.Sort(sorted);
                p50 = sorted[Mathf.CeilToInt(diagnosticResponseCount * 0.50f) - 1];
                p95 = sorted[Mathf.CeilToInt(diagnosticResponseCount * 0.95f) - 1];
            }
            double backlog = playbackStarted && snapshots.Count > 0 ? snapshots[snapshots.Count - 1].serverTime - playbackTime : 0d;
            float meanInterval = diagnosticSnapshotCount > 0 ? diagnosticSnapshotIntervalSum / diagnosticSnapshotCount * 1000f : 0f;
            Debug.Log($"[LAN Movement Diagnostics] role={(NetworkServer.active ? "host" : "client")}; input-to-visible samples={diagnosticResponseCount} p50={p50:F1}ms p95={p95:F1}ms; RTT={NetworkTime.rtt * 1000d:F1}ms; snapshot interval mean={meanInterval:F1}ms max={diagnosticSnapshotIntervalMax * 1000f:F1}ms count={diagnosticSnapshotCount}; playback backlog={backlog * 1000d:F1}ms; frame={Time.unscaledDeltaTime * 1000f:F1}ms", this);
            diagnosticSnapshotIntervalSum = 0f; diagnosticSnapshotIntervalMax = 0f; diagnosticSnapshotCount = 0;
            if (diagnosticCorrectionCount > 0)
            {
                var sorted = new float[diagnosticCorrectionCount];
                System.Array.Copy(diagnosticCorrections, sorted, diagnosticCorrectionCount);
                System.Array.Sort(sorted);
                float p50Correction = sorted[Mathf.CeilToInt(sorted.Length * 0.5f) - 1];
                float p95Correction = sorted[Mathf.CeilToInt(sorted.Length * 0.95f) - 1];
                Debug.Log($"[LAN Correction Diagnostics] samples={diagnosticCorrectionsTotal} p50={p50Correction:F4} p95={p95Correction:F4} max={diagnosticCorrectionMax:F4} units; snaps={diagnosticCorrectionSnaps}; pending={pendingInputs.Count}; blocked={predictionBlocked}", this);
            }
            diagnosticCorrectionCount = 0; diagnosticCorrectionsTotal = 0; diagnosticCorrectionSnaps = 0; diagnosticCorrectionMax = 0f;
        }

        private void SendLocalMovementInput(Vector3 direction, bool sprint, float inputDelta)
        {
            inputDelta = Mathf.Clamp(inputDelta, 0.0001f, MaxMovementInputDelta);
            if (movementDiagnostics) ObserveDiagnosticInput(direction);
            uint sequence = ++nextMovementSequence;
            NetworkClient.Send(new MovementInput { sequence = sequence, direction = new Vector2(direction.x, direction.z), sprint = sprint, deltaTime = inputDelta });
            lastSentInputDirection = direction;
            lastSentInputSprint = sprint;
            hasSentMovementInput = true;
            if (!NetworkServer.active && predictionReady && !predictionBlocked)
            {
                var input = new PredictedInput { sequence = sequence, direction = direction, sprint = sprint, deltaTime = inputDelta };
                if (pendingInputs.Count >= 256) { pendingInputs.Clear(); predictionReady = false; }
                else { pendingInputs.Add(input); SimulatePredictedInput(input, false); }
            }
        }

        private void TickServerMovement(int slot, Vector3 direction, bool sprint, bool active, float deltaTime)
        {
            match.Rules.TickStamina(slot, deltaTime, active && !match.Characters[slot].IsKnockedBack,
                direction.sqrMagnitude > 0f, sprint, match.SprintStaminaPerSecond, match.StaminaRecoveryPerSecond);
            float speed = match.MoveSpeed * (match.StaminaAt(slot).IsSprinting ? match.SprintSpeedMultiplier : 1f);
            match.Characters[slot].MoveWithVelocity(direction * speed, deltaTime);
        }

        private void TickServerInputQueue(int slot, bool active, float deltaTime)
        {
            var queue = serverInputQueues[slot];
            if (Time.unscaledTime - inputTimes[slot] > 0.3f)
            {
                queue.Clear(); serverInputBudget[slot] = 0f;
                TickServerMovement(slot, Vector3.zero, false, active, deltaTime);
                return;
            }
            if (queue.Count >= 48)
            {
                float drainedIdle = 0f;
                while (queue.Count > 16 && drainedIdle < 0.5f)
                {
                    var peek = queue.Peek();
                    if (peek.direction.sqrMagnitude > 0.000001f || peek.sprint) break;
                    queue.Dequeue();
                    drainedIdle += peek.deltaTime;
                    TickServerMovement(slot, Vector3.zero, false, active, peek.deltaTime);
                    processedInputSequence[slot] = peek.sequence;
                }
            }
            float catchUpScale = queue.Count >= 24 ? 1.25f : queue.Count >= 8 ? 1.15f : 1f;
            float budgetCap = queue.Count >= 24 ? 0.25f : queue.Count >= 8 ? 0.15f : 0.1f;
            serverInputBudget[slot] = Mathf.Min(budgetCap, serverInputBudget[slot] + deltaTime * catchUpScale);
            while (queue.Count > 0 && queue.Peek().deltaTime <= serverInputBudget[slot] + 0.000001f)
            {
                var input = queue.Dequeue();
                serverInputBudget[slot] = Mathf.Max(0f, serverInputBudget[slot] - input.deltaTime);
                Vector3 direction = Vector3.ClampMagnitude(new Vector3(input.direction.x, 0f, input.direction.y), 1f);
                TickServerMovement(slot, direction, input.sprint, active, input.deltaTime);
                processedInputSequence[slot] = input.sequence;
            }
        }

        private MovementAuthority CaptureMovementAuthority(int slot)
        {
            var stamina = match.StaminaAt(slot);
            return new MovementAuthority { processedInput = processedInputSequence[slot], velocity = match.Characters[slot].MovementVelocity,
                stamina = stamina.Current, exhausted = stamina.IsExhausted, knockedBack = match.Characters[slot].IsKnockedBack };
        }

        private void SimulatePredictedInput(PredictedInput input, bool replay)
        {
            int slot = network.LocalSlot;
            if (!input.sprint) predictedExhausted = false;
            bool sprinting = input.direction.sqrMagnitude > 0f && input.sprint && !predictedExhausted && predictedStamina > 0f;
            if (sprinting)
            {
                predictedStamina = Mathf.Max(0f, predictedStamina - match.SprintStaminaPerSecond * input.deltaTime);
                if (predictedStamina <= 0f) { sprinting = false; predictedExhausted = true; }
            }
            else predictedStamina = Mathf.Min(match.StaminaAt(slot).Maximum, predictedStamina + match.StaminaRecoveryPerSecond * input.deltaTime);
            float speed = match.MoveSpeed * (sprinting ? match.SprintSpeedMultiplier : 1f);
            match.Characters[slot].PredictNetworkMovement(input.direction * speed, input.deltaTime, replay);
        }

        private void ReconcileLocalMovement(MovementSnapshot snapshot)
        {
            int slot = network.LocalSlot;
            if (slot < 0 || slot >= RoomState.Capacity || network.ClientResuming || (snapshot.visible & (1 << slot)) == 0 ||
                StatusAt(slot) != ParticipantStatus.Active || (respawnPending[slot] && snapshot.serverTime < respawnCutoff[slot])) return;
            MovementAuthority state = snapshot.Authority(slot);
            Vector3 position = snapshot.Position(slot);
            if (!Finite(position.x) || !Finite(position.y) || !Finite(position.z) ||
                !Finite(state.velocity.x) || !Finite(state.velocity.y) || !Finite(state.velocity.z) ||
                !Finite(state.stamina) || state.stamina < 0f || state.stamina > match.StaminaAt(slot).Maximum || state.processedInput > nextMovementSequence) return;
            int acknowledged = 0;
            while (acknowledged < pendingInputs.Count && pendingInputs[acknowledged].sequence <= state.processedInput) acknowledged++;
            if (acknowledged > 0) pendingInputs.RemoveRange(0, acknowledged);
            bool snap = !predictionReady || state.knockedBack || predictionBlocked || respawnPending[slot];
            if (snap) pendingInputs.Clear();
            predictedStamina = state.stamina;
            predictedExhausted = state.exhausted;
            predictionBlocked = state.knockedBack;
            predictionReady = true;
            respawnPending[slot] = false;
            var character = match.Characters[slot];
            Vector3 previousPosition = character.transform.position;
            character.RestoreNetworkMovement(position, state.velocity);
            if (!predictionBlocked)
                for (int i = 0; i < pendingInputs.Count; i++) SimulatePredictedInput(pendingInputs[i], true);
            Vector3 correction = character.transform.position - previousPosition;
            bool snapped = character.OffsetNetworkPresentation(correction, snap);
            if (movementDiagnostics && !snap)
            {
                float magnitude = correction.magnitude;
                diagnosticCorrections[diagnosticCorrectionsTotal % diagnosticCorrections.Length] = magnitude;
                diagnosticCorrectionsTotal++;
                diagnosticCorrectionCount = Mathf.Min(diagnosticCorrectionCount + 1, diagnosticCorrections.Length);
                diagnosticCorrectionMax = Mathf.Max(diagnosticCorrectionMax, magnitude);
                if (snapped) diagnosticCorrectionSnaps++;
            }
        }

        public void SendMovementState(NetworkConnectionToClient connection = null)
        {
            if (!NetworkServer.active || !started) return;
            var message = new MovementSnapshot { visible = visible, serverTime = NetworkTime.localTime,
                p0 = match.Characters[0].transform.position, p1 = match.Characters[1].transform.position,
                p2 = match.Characters[2].transform.position, p3 = match.Characters[3].transform.position,
                a0 = CaptureMovementAuthority(0), a1 = CaptureMovementAuthority(1), a2 = CaptureMovementAuthority(2), a3 = CaptureMovementAuthority(3) };
            if (connection == null) SendToReadyClients(message); else connection.Send(message);
        }

        private void UpdatePlayback()
        {
            if (snapshots.Count == 0) return;
            double newest = snapshots[snapshots.Count - 1].serverTime;
            if (!playbackStarted)
            {
                if (newest - snapshots[0].serverTime < InterpolationDelay) return;
                playbackTime = snapshots[0].serverTime;
                playbackStarted = true;
            }
            else playbackTime += Time.unscaledDeltaTime;
            if (newest - playbackTime > MaximumBacklog) playbackTime = newest - InterpolationDelay;
            if (playbackTime > newest) playbackTime = newest;
            while (snapshots.Count > 2 && snapshots[1].serverTime <= playbackTime) snapshots.RemoveAt(0);
            var from = snapshots[0];
            var to = snapshots.Count > 1 ? snapshots[1] : from;
            double duration = to.serverTime - from.serverTime;
            float fraction = duration > 0 ? Mathf.Clamp01((float)((playbackTime - from.serverTime) / duration)) : 0f;
            ApplySnapshot(from, to, fraction);
        }

        private void ApplySnapshot(MovementSnapshot from, MovementSnapshot to, float fraction)
        {
            byte mask = fraction >= 1f ? to.visible : from.visible;
            visible = mask;
            for (int i = 0; i < RoomState.Capacity; i++)
            {
                bool active = (mask & (1 << i)) != 0 && (StatusAt(i) == ParticipantStatus.Active || (hasCombatState && replicaCombat[i].falling));
                match.Characters[i].SetActiveState(active);
                if (!active || (hasCombatState && replicaCombat[i].falling)) continue;
                if (i == network.LocalSlot && predictionReady && !network.ClientResuming) continue;
                if (respawnPending[i])
                {
                    if (from.serverTime < respawnCutoff[i])
                    {
                        double sampleTime = from.serverTime + (to.serverTime - from.serverTime) * fraction;
                        if (to.serverTime >= respawnCutoff[i] && sampleTime >= respawnCutoff[i])
                            match.Characters[i].ApplyNetworkPosition(to.Position(i));
                        continue;
                    }
                    respawnPending[i] = false;
                }
                bool both = (from.visible & to.visible & (1 << i)) != 0;
                Vector3 position = both ? Vector3.Lerp(from.Position(i), to.Position(i), fraction) :
                    ((from.visible & (1 << i)) != 0 ? from.Position(i) : to.Position(i));
                match.Characters[i].ApplyNetworkPosition(position);
            }
        }

    }
}
