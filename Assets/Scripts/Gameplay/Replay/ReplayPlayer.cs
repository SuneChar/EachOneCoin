using System;
using EachOneCoin.Networking;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EachOneCoin.Gameplay.Replay
{
    [DefaultExecutionOrder(-50)]
    public sealed class ReplayPlayer : MonoBehaviour
    {
        private MatchCoordinator match;
        private ReplayData data;
        private LinearPatrolObstacle[] patrols;
        private TimedSpikeTrap[] spikes;
        private readonly ReplayParticipantState[] participantBuffer = new ReplayParticipantState[4];
        private ReplayCoin[] lastCoins;
        private int frameIndex, eventIndex;
        private float elapsed;
        private bool paused, failed;
        private float previousTimeScale;
        private ReplayControlsView controls;
        private readonly bool[] viewParticipants = new bool[4];
        private int viewSlot;
        private bool freeView;
        public bool FreeView => freeView;
        public string ViewName => freeView ? "自由镜头" : match != null && viewSlot >= 0 ? match.GetParticipantDisplayName(viewSlot) : "";

        public void Initialize(MatchCoordinator coordinator, ReplayData recording)
        {
            match = coordinator; data = recording;
            foreach (var frame in data.frames)
                if (frame != null && frame.participants != null)
                    for (int i = 0; i < Math.Min(4, frame.participants.Length); i++) viewParticipants[i] |= frame.participants[i].participating;
            match.ReplayHasRecordedAudio = recording.hasRecordedAudio;
            previousTimeScale = Time.timeScale;
            var patrolList = new System.Collections.Generic.List<LinearPatrolObstacle>();
            var spikeList = new System.Collections.Generic.List<TimedSpikeTrap>();
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                patrolList.AddRange(root.GetComponentsInChildren<LinearPatrolObstacle>(true));
                spikeList.AddRange(root.GetComponentsInChildren<TimedSpikeTrap>(true));
                if (controls == null) controls = root.GetComponentInChildren<ReplayControlsView>(true);
            }
            patrols = patrolList.ToArray(); spikes = spikeList.ToArray();
            if (controls != null) { controls.Bind(this); controls.Refresh(elapsed, paused, failed); }
            else Debug.LogWarning("录像播放控件未配置。");
            ApplyFrame(data.frames[0]);
            viewSlot = NextViewSlot(viewParticipants, -1, 1);
            if (viewSlot >= 0) match.SetViewTarget(viewSlot);
            ApplyEvents();
        }

        private void Update()
        {
            if (failed || data == null) return;
            if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();
            if (!paused) elapsed = Mathf.Min(data.frames[data.frames.Length - 1].time, elapsed + Time.unscaledDeltaTime);
            while (frameIndex + 1 < data.frames.Length && data.frames[frameIndex + 1].time <= elapsed)
            {
                frameIndex++;
                if (!ApplyFrame(data.frames[frameIndex])) return;
            }
            ApplyEvents();
            var a = data.frames[frameIndex];
            var b = data.frames[Math.Min(frameIndex + 1, data.frames.Length - 1)];
            float t = b.time > a.time ? Mathf.Clamp01((elapsed - a.time) / (b.time - a.time)) : 0f;
            for (int i = 0; i < 4; i++)
            {
                // A status change may be a teleport; never interpolate across it.
                bool continuous = a.participants[i].status == b.participants[i].status && a.participants[i].visible == b.participants[i].visible;
                Vector3 position = continuous ? Vector3.Lerp(a.participants[i].position, b.participants[i].position, t) : a.participants[i].position;
                match.Characters[i].ApplyReplayPosition(position, a.participants[i].facing);
            }
            if (freeView) MoveFreeCamera(controls != null ? controls.PanInput : Vector2.zero, Time.unscaledDeltaTime);
            if (controls != null) controls.Refresh(elapsed, paused, failed);
            match.Coins.Tick(paused ? 0f : Time.unscaledDeltaTime);
        }

        private bool ApplyFrame(ReplayFrame frame)
        {
            if (frame.participants == null || frame.participants.Length != 4 || frame.patrolPositions == null || frame.patrolPositions.Length != patrols.Length || frame.spikes == null || frame.spikes.Length != spikes.Length)
                return Fail();
            for (int i = 0; i < 4; i++)
            {
                var p = frame.participants[i];
                participantBuffer[i] = new ReplayParticipantState { participating = p.participating, health = p.health, maxHealth = p.maxHealth,
                    coins = p.coins, finishOrder = p.finishOrder, status = p.status, stamina = p.stamina };
            }
            if (!match.Rules.ApplyReplayState(frame.remaining, frame.matchStatus, participantBuffer)) return Fail();
            uint revision = match.Model.Grid.Revision;
            if (!match.Model.Grid.ApplyReplicaSnapshot(frame.gridOwners)) return Fail();
            if (revision != match.Model.Grid.Revision) match.Grid.Refresh(match.Model.Grid);
            for (int i = 0; i < 4; i++)
            {
                var p = frame.participants[i];
                match.SetReplayParticipantName(i, p.displayName);
                match.Characters[i].SetActiveState(p.visible);
                match.Characters[i].SetAttackAim(p.visible && p.aiming, p.aimDirection, match.Combat.AttackRange, match.Combat.AttackAngle, p.aimCharge);
                match.Characters[i].ApplyReplayPosition(p.position, p.facing);
            }
            if (!CoinsEqual(lastCoins, frame.coins))
            {
                var entries = new CoinEntry[frame.coins.Length];
                for (int i = 0; i < entries.Length; i++)
                {
                    var coin = frame.coins[i];
                    if (coin.x < 0 || coin.x >= ArenaGridView.Size || coin.y < 0 || coin.y >= ArenaGridView.Size) return Fail();
                    entries[i] = new CoinEntry { id = coin.id, kind = coin.kind, x = (ushort)coin.x, y = (ushort)coin.y };
                }
                if (!match.Coins.ApplyReplicaSnapshot(entries)) return Fail();
                lastCoins = frame.coins;
            }
            var schedule = new MineStatusMessage { elapsed = frame.mineElapsed, nextEvent = frame.nextMineEvent, warningMine = frame.warningMine,
                warningX = frame.warningX, warningY = frame.warningY };
            if (!match.Coins.ApplyReplicaSchedule(schedule)) return Fail();
            for (int i = 0; i < patrols.Length; i++) patrols[i].ApplyNetworkPosition(frame.patrolPositions[i]);
            for (int i = 0; i < spikes.Length; i++) spikes[i].ApplyNetworkState(frame.spikes[i].active, frame.spikes[i].remainingFraction, frame.spikes[i].height);
            return true;
        }

        private static bool CoinsEqual(ReplayCoin[] a, ReplayCoin[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i].id != b[i].id || a[i].kind != b[i].kind || a[i].x != b[i].x || a[i].y != b[i].y) return false;
            return true;
        }

        private void ApplyEvents()
        {
            while (eventIndex < data.events.Length && data.events[eventIndex].time <= elapsed)
            {
                var evt = data.events[eventIndex++];
                if (evt.type == "attack" && evt.actor >= 0 && evt.actor < 4)
                    match.Characters[evt.actor].PlayAttack(evt.direction, match.Combat.AttackRange, match.Combat.AttackAngle,
                        evt.charge > 0f ? Mathf.Clamp01(evt.charge) : 1f);
                else if (evt.type == "corpse" && evt.actor >= 0 && evt.actor < 4)
                    match.SpawnReplayCorpse(evt.actor, new Vector3(evt.value / 100f, 0f, evt.detail / 100f), evt.direction, evt.charge);
                else if (evt.type == "sound" && match.ReplayAudio != null)
                    match.ReplayAudio.PlayReplaySound(evt.value, evt.detail);
                else if (evt.type == "feed" && evt.detail >= 0 && evt.detail <= (int)MatchFeedEventType.PlayerRespawned)
                    match.RaiseNetworkFeedEvent(new MatchFeedEvent { Type = (MatchFeedEventType)evt.detail, PrimarySlot = evt.actor,
                        SecondarySlot = evt.target, Value = evt.value, MineIndex = (int)evt.direction.x, Reason = (EliminationReason)(int)evt.direction.y });
            }
        }

        internal static int NextViewSlot(bool[] participants, int current, int step)
        {
            if (participants == null || participants.Length == 0) return -1;
            int direction = step < 0 ? -1 : 1;
            int start = current >= 0 && current < participants.Length ? current : direction > 0 ? participants.Length - 1 : 0;
            for (int i = 1; i <= participants.Length; i++)
            {
                int candidate = (start + direction * i + participants.Length * 2) % participants.Length;
                if (participants[candidate]) return candidate;
            }
            return -1;
        }

        public void PreviousView() => SelectRelativeView(-1);
        public void NextView() => SelectRelativeView(1);

        private void SelectRelativeView(int step)
        {
            int next = NextViewSlot(viewParticipants, viewSlot, step);
            if (next < 0 || match == null) return;
            freeView = false;
            match.SetReplayFreeCameraActive(false);
            viewSlot = next;
            match.SetViewTarget(viewSlot);
        }

        public void ToggleFreeView()
        {
            if (match == null || match.ReplayFreeCamera == null) return;
            if (freeView)
            {
                freeView = false;
                match.SetReplayFreeCameraActive(false);
                if (viewSlot >= 0) match.SetViewTarget(viewSlot);
                return;
            }
            Camera current = Camera.main;
            if (current == null) return;
            var freeCamera = match.ReplayFreeCamera;
            freeCamera.transform.SetPositionAndRotation(current.transform.position, current.transform.rotation);
            freeView = true;
            match.SetReplayFreeCameraActive(true);
        }

        internal void MoveFreeCamera(Vector2 touch, float deltaTime)
        {
            if (!freeView || match == null || match.ReplayFreeCamera == null || deltaTime <= 0f) return;
            Vector2 input = touch;
            if (Application.isFocused || Application.isEditor)
            {
                input.x += (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                input.y += (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
                var stick = new Vector2(Input.GetAxisRaw("GamepadLeftHorizontal"), Input.GetAxisRaw("GamepadLeftVertical"));
                if (stick.sqrMagnitude >= 0.0625f) input += stick;
            }
            input = Vector2.ClampMagnitude(input, 1f);
            var cameraTransform = match.ReplayFreeCamera.transform;
            Vector3 right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            Vector3 forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
            Vector3 position = cameraTransform.position + (right * input.x + forward * input.y) * (8f * deltaTime);
            float halfWidth = match.Grid != null ? match.Grid.Width * 0.5f + 8f : 20f;
            float halfHeight = match.Grid != null ? match.Grid.Height * 0.5f + 8f : 20f;
            position.x = Mathf.Clamp(position.x, -halfWidth, halfWidth);
            position.z = Mathf.Clamp(position.z, -halfHeight, halfHeight);
            cameraTransform.position = position;
        }

        public void TogglePause()
        {
            paused = !paused;
            Time.timeScale = paused ? 0f : previousTimeScale;
            if (match != null && match.ReplayAudio != null) match.ReplayAudio.SetReplayPaused(paused);
            if (controls != null) controls.Refresh(elapsed, paused, failed);
        }

        private void OnDestroy()
        {
            if (match != null) match.SetReplayFreeCameraActive(false);
            if (match != null && match.ReplayAudio != null) match.ReplayAudio.SetReplayPaused(false);
            Time.timeScale = previousTimeScale;
        }

        private bool Fail() { failed = true; if (controls != null) controls.Refresh(elapsed, paused, true); Debug.LogWarning("录像状态无效，已停止播放。"); return false; }
    }
}
