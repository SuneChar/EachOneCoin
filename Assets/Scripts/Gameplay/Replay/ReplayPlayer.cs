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
        private readonly float[] replayFootstepTimers = new float[4];
        private ReplayCoin[] lastCoins;
        private int frameIndex, eventIndex;
        private float elapsed;
        private bool paused, failed;
        private float previousTimeScale;
        private float playbackSpeed = 1f;
        private ArenaGameUI arenaUI;
        public float Duration => data != null && data.frames.Length > 0 ? data.frames[data.frames.Length - 1].time : 0f;
        public float Elapsed => elapsed;
        public float PlaybackSpeed => playbackSpeed;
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
            paused = true;
            Time.timeScale = 0f;
            var patrolList = new System.Collections.Generic.List<LinearPatrolObstacle>();
            var spikeList = new System.Collections.Generic.List<TimedSpikeTrap>();
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                patrolList.AddRange(root.GetComponentsInChildren<LinearPatrolObstacle>(true));
                spikeList.AddRange(root.GetComponentsInChildren<TimedSpikeTrap>(true));
                if (controls == null) controls = root.GetComponentInChildren<ReplayControlsView>(true);
                if (arenaUI == null) arenaUI = root.GetComponentInChildren<ArenaGameUI>(true);
            }
            patrols = patrolList.ToArray(); spikes = spikeList.ToArray();
            SetPlaybackSpeed(1f);
            if (controls != null) { controls.Bind(this); controls.Refresh(elapsed, paused, failed); }
            else Debug.LogWarning("录像播放控件未配置。");
            ApplyFrame(data.frames[0], true);
            viewSlot = NextViewSlot(viewParticipants, -1, 1);
            if (viewSlot >= 0) match.SetViewTarget(viewSlot);
            ApplyEvents();
            if (match.ReplayAudio != null) match.ReplayAudio.SetReplayPaused(true);
        }

        private void Update()
        {
            if (failed || data == null) return;
            if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();
            if (!paused) elapsed = Mathf.Min(Duration, elapsed + Time.unscaledDeltaTime * playbackSpeed);
            bool wasFinished = data.frames[frameIndex].matchStatus == (int)MatchStatus.Finished;
            while (frameIndex + 1 < data.frames.Length && data.frames[frameIndex + 1].time <= elapsed)
            {
                frameIndex++;
                if (!ApplyFrame(data.frames[frameIndex])) return;
            }
            if (!wasFinished && data.frames[frameIndex].matchStatus == (int)MatchStatus.Finished && viewSlot >= 0 && viewSlot < 4 && match.ReplayAudio != null)
            {
                if (data.frames[frameIndex].participants[viewSlot].status == (int)ParticipantStatus.Won) match.ReplayAudio.PlayWin();
                else match.ReplayAudio.PlayLose();
            }
            ApplyEvents();
            ApplyInterpolatedPositions();
            if (!paused) TickReplayFootsteps(Time.unscaledDeltaTime * playbackSpeed);
            if (freeView) MoveFreeCamera(controls != null ? controls.PanInput : Vector2.zero, Time.unscaledDeltaTime);
            if (controls != null) controls.Refresh(elapsed, paused, failed);
            match.Coins.Tick(paused ? 0f : Time.unscaledDeltaTime * playbackSpeed);
        }

        internal static bool IsReplayWalking(ReplayParticipant a, ReplayParticipant b, float interval)
        {
            if (!a.participating || !a.visible || !b.visible || a.status != (int)ParticipantStatus.Active || a.status != b.status || interval <= 0f || interval > 0.5f) return false;
            Vector3 delta = b.position - a.position;
            delta.y = 0f;
            float distance = delta.magnitude;
            return distance > interval * 0.03f && distance <= Mathf.Max(0.3f, interval * 12f);
        }

        private void TickReplayFootsteps(float deltaTime)
        {
            var a = data.frames[frameIndex];
            var b = data.frames[Math.Min(frameIndex + 1, data.frames.Length - 1)];
            float interval = b.time - a.time;
            for (int i = 0; i < replayFootstepTimers.Length; i++)
            {
                if (!IsReplayWalking(a.participants[i], b.participants[i], interval)) { replayFootstepTimers[i] = 0f; continue; }
                replayFootstepTimers[i] -= deltaTime;
                if (replayFootstepTimers[i] <= 0f)
                {
                    match.PlayFootstepAt(i);
                    replayFootstepTimers[i] = 0.35f;
                }
            }
        }

        private void ApplyInterpolatedPositions()
        {
            var a = data.frames[frameIndex];
            var b = data.frames[Math.Min(frameIndex + 1, data.frames.Length - 1)];
            float t = b.time > a.time ? Mathf.Clamp01((elapsed - a.time) / (b.time - a.time)) : 0f;
            for (int i = 0; i < 4; i++)
            {
                bool continuous = a.participants[i].status == b.participants[i].status && a.participants[i].visible == b.participants[i].visible;
                Vector3 position = continuous ? Vector3.Lerp(a.participants[i].position, b.participants[i].position, t) : a.participants[i].position;
                match.Characters[i].ApplyReplayPosition(position, a.participants[i].facing);
            }
        }

        internal static int FrameAt(ReplayFrame[] frames, float time)
        {
            int low = 0, high = frames.Length;
            while (low < high) { int middle = low + (high - low) / 2; if (frames[middle].time <= time) low = middle + 1; else high = middle; }
            return Math.Max(0, low - 1);
        }

        internal static int EventAfter(ReplayEvent[] events, float time)
        {
            int low = 0, high = events.Length;
            while (low < high) { int middle = low + (high - low) / 2; if (events[middle].time <= time) low = middle + 1; else high = middle; }
            return low;
        }

        public void SetPlaybackSpeed(float speed)
        {
            if (float.IsNaN(speed) || float.IsInfinity(speed)) return;
            playbackSpeed = Mathf.Clamp(speed, 0.25f, 4f);
            if (!paused) Time.timeScale = playbackSpeed;
            if (match != null && match.ReplayAudio != null) match.ReplayAudio.SetReplaySpeed(playbackSpeed);
        }

        public void Seek(float time)
        {
            if (data == null || failed || float.IsNaN(time) || float.IsInfinity(time)) return;
            elapsed = Mathf.Clamp(time, 0f, Duration);
            frameIndex = FrameAt(data.frames, elapsed);
            eventIndex = EventAfter(data.events, elapsed);
            if (match.ReplayAudio != null) match.ReplayAudio.StopReplaySounds();
            Array.Clear(replayFootstepTimers, 0, replayFootstepTimers.Length);
            match.ClearReplayCorpses();
            foreach (var character in match.Characters) if (character != null) character.ClearReplayAttackPresentation();
            lastCoins = null;
            if (!ApplyFrame(data.frames[frameIndex], true)) return;
            ApplyInterpolatedPositions();
            if (arenaUI != null) arenaUI.ResetReplayPresentation();
            float feedTime = Mathf.Max(0f, elapsed - 30f);
            int start = EventAfter(data.events, feedTime - 0.0001f);
            for (int i = start; i < eventIndex; i++)
            {
                var evt = data.events[i];
                float age = elapsed - evt.time;
                if (evt.type == "corpse" && evt.actor >= 0 && evt.actor < 4 && age < match.ReplayCorpseLifespan)
                    match.SpawnReplayCorpse(evt.actor, CorpsePosition(evt), evt.direction, evt.charge, age);
                else if (arenaUI != null && evt.type == "feed" && evt.detail >= 0 && evt.detail <= (int)MatchFeedEventType.PlayerRespawned)
                {
                    arenaUI.AdvanceReplayFeed(evt.time - feedTime);
                    arenaUI.RestoreReplayFeed(ToFeed(evt));
                    feedTime = evt.time;
                }
            }
            if (arenaUI != null) arenaUI.AdvanceReplayFeed(elapsed - feedTime);
            if (controls != null) controls.Refresh(elapsed, paused, failed);
        }

        private static MatchFeedEvent ToFeed(ReplayEvent evt) => new MatchFeedEvent { Type = (MatchFeedEventType)evt.detail,
            PrimarySlot = evt.actor, SecondarySlot = evt.target, Value = evt.value, MineIndex = (int)evt.direction.x, Reason = (EliminationReason)(int)evt.direction.y };

        private bool ApplyFrame(ReplayFrame frame, bool snap = false)
        {
            if (frame.participants == null || frame.participants.Length != 4 || (frame.paintProgress != null && frame.paintProgress.Length != 0 && frame.paintProgress.Length != 4) ||
                frame.patrolPositions == null || frame.patrolPositions.Length != patrols.Length || frame.spikes == null || frame.spikes.Length != spikes.Length)
                return Fail();
            for (int i = 0; i < 4; i++)
            {
                var p = frame.participants[i];
                participantBuffer[i] = new ReplayParticipantState { participating = p.participating, health = p.health, maxHealth = p.maxHealth,
                    coins = p.coins, finishOrder = p.finishOrder, status = p.status, stamina = p.stamina };
            }
            if (!match.Rules.ApplyReplayState(frame.remaining, frame.matchStatus, participantBuffer)) return Fail();
            uint revision = match.Model.Grid.Revision;
            byte[] owners = frame.gridOwners;
            if (data.formatVersion >= ReplayData.CurrentFormat && !ReplayGridCodec.TryDecode(frame.packedGridOwners, match.Model.Grid.Width * match.Model.Grid.Height, out owners)) return Fail();
            if (!match.Model.Grid.ApplyReplicaSnapshot(owners)) return Fail();
            if (revision != match.Model.Grid.Revision) match.Grid.Refresh(match.Model.Grid);
            for (int i = 0; i < 4; i++)
            {
                var p = frame.participants[i];
                match.SetReplayParticipantName(i, p.displayName);
                match.Characters[i].SetActiveState(p.visible);
                match.Characters[i].SetAttackAim(p.visible && p.aiming, p.aimDirection, match.Combat.AttackRange, match.Combat.AttackAngle, p.aimCharge);
                match.Characters[i].ApplyReplayPosition(p.position, p.facing);
                var paint = frame.paintProgress != null && frame.paintProgress.Length == 4 ? frame.paintProgress[i] : default;
                if (paint.active && (paint.x < 0 || paint.x >= match.Model.Grid.Width || paint.y < 0 || paint.y >= match.Model.Grid.Height || paint.percent > 100)) return Fail();
                match.Characters[i].ApplyPaintProgressReplica(paint.active, new GridPosition(paint.x, paint.y), paint.percent);
            }
            if (!CoinsEqual(lastCoins, frame.coins))
            {
                var entries = new CoinEntry[frame.coins.Length];
                for (int i = 0; i < entries.Length; i++)
                {
                    var coin = frame.coins[i];
                    if (coin.x < 0 || coin.x >= match.Model.Grid.Width || coin.y < 0 || coin.y >= match.Model.Grid.Height || coin.x > ushort.MaxValue || coin.y > ushort.MaxValue) return Fail();
                    entries[i] = new CoinEntry { id = coin.id, kind = coin.kind, x = (ushort)coin.x, y = (ushort)coin.y };
                }
                if (!match.Coins.ApplyReplaySnapshot(entries)) return Fail();
                lastCoins = frame.coins;
            }
            var schedule = new MineStatusMessage { elapsed = frame.mineElapsed, nextEvent = frame.nextMineEvent, warningMine = frame.warningMine,
                warningX = frame.warningX, warningY = frame.warningY };
            if (!match.Coins.ApplyReplaySchedule(schedule)) return Fail();
            for (int i = 0; i < patrols.Length; i++) patrols[i].ApplyNetworkPosition(frame.patrolPositions[i], snap);
            for (int i = 0; i < spikes.Length; i++) spikes[i].ApplyNetworkState(frame.spikes[i].active, frame.spikes[i].remainingFraction, frame.spikes[i].height, snap);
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
                {
                    var position = CorpsePosition(evt);
                    match.PlayKnockoutAt(position);
                    match.SpawnReplayCorpse(evt.actor, position, evt.direction, evt.charge);
                }
                else if (evt.type == "feed" && evt.detail >= 0 && evt.detail <= (int)MatchFeedEventType.PlayerRespawned)
                    match.RaiseNetworkFeedEvent(ToFeed(evt));
            }
        }

        private Vector3 CorpsePosition(ReplayEvent evt) => data.formatVersion >= ReplayData.CurrentFormat ? evt.corpsePosition : new Vector3(evt.value / 100f, 0f, evt.detail / 100f);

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
            Time.timeScale = paused ? 0f : playbackSpeed;
            if (match != null && match.ReplayAudio != null) match.ReplayAudio.SetReplayPaused(paused);
            if (controls != null) controls.Refresh(elapsed, paused, failed);
        }

        private void OnDestroy()
        {
            if (match != null) match.SetReplayFreeCameraActive(false);
            if (match != null && match.ReplayAudio != null) match.ReplayAudio.RestoreReplayAudio();
            Time.timeScale = previousTimeScale;
        }

        private bool Fail() { failed = true; if (controls != null) controls.Refresh(elapsed, paused, true); Debug.LogWarning("录像状态无效，已停止播放。"); return false; }
    }
}
