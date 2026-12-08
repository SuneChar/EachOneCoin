using System.Collections.Generic;
using UnityEngine;

namespace EachOneCoin.Gameplay
{
    public sealed class NpcController : MonoBehaviour
    {
        public enum Difficulty { Normal = 0, Easy = 1, Hard = 2 }
        private enum Personality { Explorer, TreasureHunter, Challenger }
        [SerializeField] private Difficulty difficulty = Difficulty.Normal;
        private readonly Personality[] personalities = new Personality[4];
        private readonly bool[] explorationPaths = new bool[4];
        private readonly float[] windup = new float[4];
        private readonly int[] reactionTarget = { -1, -1, -1, -1 };
        private readonly float[] reactionElapsed = new float[4];
        private readonly float[] commitRemaining = new float[4];
        private readonly float[] decisionRecovery = new float[4];
        private readonly float[] coinFocusRemaining = new float[4];
        private readonly GridPosition[] coinFocusTarget = new GridPosition[4];
        private readonly bool[] hasCoinFocus = new bool[4];
        private readonly float[] chaseElapsed = new float[4];
        private readonly float[] chaseCooldown = new float[4];
        private readonly bool[] chasing = new bool[4];
        private readonly Vector3[] windupDirection = new Vector3[4];
        private readonly int[] windupTarget = { -1, -1, -1, -1 };
        private readonly float[] chargeHeld = new float[4];
        private readonly float[] targetOutsideSeconds = new float[4];
        private readonly float[] previousTargetDistance = new float[4];
        private readonly float[] retreatSpeed = new float[4];
        private readonly float[] chaseRepath = new float[4];
        private readonly float[] guardRepath = new float[4];
        private readonly int[] chaseTarget = { -1, -1, -1, -1 };
        private readonly int[] observedChaseTarget = { -1, -1, -1, -1 };
        private readonly float[] chaseObservation = new float[4];
        private readonly bool[] chasePaths = new bool[4];
        private readonly List<GridPosition> coinTargets = new List<GridPosition>();
        private readonly List<GridPosition> warningTargets = new List<GridPosition>();
        [SerializeField, Min(0.1f)] private float windupSeconds = 1f;
        private readonly List<GridPosition>[] paths = { new List<GridPosition>(), new List<GridPosition>(), new List<GridPosition>(), new List<GridPosition>() };
        private readonly GridPosition[] pathOrigins = new GridPosition[4];
        private readonly int[] pathIndices = new int[4];
        private readonly bool[] returningPaths = new bool[4];
        private readonly float[] retries = new float[4];
        private readonly float[] blockedSeconds = new float[4];
        private readonly float[] progressDistance = { -1f, -1f, -1f, -1f };
        // 0 follows the path axis; 1/2 commits to correcting X/Z until aligned.
        private readonly int[] alignmentAxis = new int[4];
        private readonly int[] failedPlans = new int[4];
        private readonly float[] escapeRemaining = new float[4];
        private readonly int[] escapeAttempt = new int[4];
        private readonly Vector3[] escapeOrigin = new Vector3[4];
        private readonly Vector3[] escapeForward = new Vector3[4];
        private readonly GridPosition[] avoidedFrom = new GridPosition[4];
        private readonly GridPosition[] avoidedTo = new GridPosition[4];
        private readonly float[] avoidRemaining = new float[4];
        private readonly RaycastHit[] escapeHits = new RaycastHit[24];
        private const float AlignmentExit = 0.1f;
        private const float ProgressEpsilon = 0.02f;
        private const float ArrivalRadius = 0.15f;
        private const float BlockedTimeout = 0.75f;
        private static readonly int[] Dx = { 1, -1, 0, 0 };
        private static readonly int[] Dy = { 0, 0, 1, -1 };
        private static readonly Difficulty[] DifficultyOrder = { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard };
        private MatchCoordinator match;

        public Difficulty CurrentDifficulty => difficulty;
        public void SetDifficulty(Difficulty value) => difficulty = System.Enum.IsDefined(typeof(Difficulty), value) ? value : Difficulty.Normal;
        public static Difficulty SanitizeDifficulty(byte code)
        {
            switch (code)
            {
                case 1: return Difficulty.Easy;
                case 2: return Difficulty.Hard;
                default: return Difficulty.Normal;
            }
        }
        public static string DifficultyName(Difficulty value)
        {
            switch (value)
            {
                case Difficulty.Easy: return "简单";
                case Difficulty.Hard: return "困难";
                default: return "普通";
            }
        }
        public static Difficulty CycleDifficulty(Difficulty current, int step)
        {
            int index = current == Difficulty.Easy ? 0 : current == Difficulty.Hard ? 2 : 1;
            int next = (index + (step % DifficultyOrder.Length) + DifficultyOrder.Length) % DifficultyOrder.Length;
            return DifficultyOrder[next];
        }

        public void Initialize(MatchCoordinator coordinator) { match = coordinator; }
        public void AssignPersonalities(byte npcMask)
        {
            var choices = new[] { Personality.Explorer, Personality.TreasureHunter, Personality.Challenger };
            for (int i = choices.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                var temp = choices[i]; choices[i] = choices[j]; choices[j] = temp;
            }
            int next = 0;
            for (int i = 0; i < personalities.Length; i++)
                if ((npcMask & (1 << i)) != 0) personalities[i] = choices[next++ % choices.Length];
        }
        public byte PersonalityCode(int id) => (byte)((int)personalities[id] + 1);
        public static string PersonalityName(byte code)
        {
            switch (code)
            {
                case 1: return "拓荒者";
                case 2: return "寻宝者";
                case 3: return "挑战者";
                default: return "NPC";
            }
        }
        private float ReactionSeconds => difficulty == Difficulty.Easy ? 0.45f : difficulty == Difficulty.Hard ? 0.08f : 0.22f;
        private float CommitSeconds => difficulty == Difficulty.Easy ? 0.30f : difficulty == Difficulty.Hard ? 0.12f : 0.22f;
        private float RecoverySeconds => difficulty == Difficulty.Easy ? 0.65f : difficulty == Difficulty.Hard ? 0.15f : 0.4f;
        // Fully charged attacks cannot release before the shared combat charge time.
        private float FullChargeSeconds => match != null && match.Combat != null ? match.Combat.FullChargeSeconds : 1f;
        private float WindupDuration => Mathf.Max(FullChargeSeconds,
            Mathf.Max(difficulty == Difficulty.Hard ? 0.3f : 0.1f, windupSeconds * (difficulty == Difficulty.Easy ? 1.5f : difficulty == Difficulty.Hard ? 0.7f : 1f)));
        private float ExplorerExplorationChance => difficulty == Difficulty.Easy ? 0.7f : difficulty == Difficulty.Hard ? 0.35f : 0.55f;
        private void ClearReaction(int id) { reactionTarget[id] = -1; reactionElapsed[id] = 0f; }
        private void ResetWaypointTracking(int id) { blockedSeconds[id] = 0f; progressDistance[id] = -1f; alignmentAxis[id] = 0; }
        private void ClearPath(int id) { paths[id].Clear(); pathIndices[id] = 0; retries[id] = 0f; ResetWaypointTracking(id); explorationPaths[id] = false; chasePaths[id] = false; }
        public void ResetPath(int id) { ClearPath(id); StopChase(id, false); CancelWindup(id); ClearReaction(id); escapeRemaining[id] = 0f; failedPlans[id] = 0; avoidRemaining[id] = 0f; coinFocusRemaining[id] = 0f; hasCoinFocus[id] = false; decisionRecovery[id] = 0f; }
        public bool IsWindingUp(int id) => windup[id] > 0f;
        public Vector3 WindupDirection(int id) => windupDirection[id];
        // Present the same actual held-time ratio that CombatController receives.
        public float WindupCharge(int id) => IsWindingUp(id) ? CombatController.NormalizeCharge(chargeHeld[id], FullChargeSeconds) : 1f;
        internal bool HasWaypoint(int id) => pathIndices[id] < paths[id].Count;
        private bool NeedsReconnectReturn(int id, GridPosition cell)
            => match.Model.PaintRule == PaintDifficulty.Connected && !match.Model.Grid.IsConnected(id, cell);

        public void Tick(int id, float deltaTime)
        {
            if (match.Model.Participants[id].Status != ParticipantStatus.Active) { ResetPath(id); ClearReaction(id); return; }
            var character = match.Characters[id];
            if (character.IsKnockedBack) { ResetPath(id); ClearReaction(id); return; }
            chaseCooldown[id] = Mathf.Max(0f, chaseCooldown[id] - deltaTime);
            coinFocusRemaining[id] = Mathf.Max(0f, coinFocusRemaining[id] - Mathf.Max(0f, deltaTime));
            decisionRecovery[id] = Mathf.Max(0f, decisionRecovery[id] - Mathf.Max(0f, deltaTime));
            avoidRemaining[id] = Mathf.Max(0f, avoidRemaining[id] - Mathf.Max(0f, deltaTime));
            if (escapeRemaining[id] > 0f) { TickAttack(id, deltaTime); TickEscape(id, deltaTime); return; }
            var cell = match.Grid.WorldToCell(character.transform.position);
            bool returning = NeedsReconnectReturn(id, cell);
            TickAttack(id, deltaTime);
            if (match.Model.PaintRule != PaintDifficulty.Connected &&
                character.PaintProgress.IsActive &&
                character.PaintProgress.Cell.Equals(cell) &&
                match.Coins.IsCoinTarget(cell))
            {
                character.MoveWithVelocity(Vector3.zero, deltaTime);
                return;
            }
            UpdateChase(id, returning, deltaTime);
            retries[id] = Mathf.Max(0f, retries[id] - deltaTime);
            var path = paths[id];
            guardRepath[id] = Mathf.Max(0f, guardRepath[id] - Mathf.Max(0f, deltaTime));
            if (!returning && HasWaypoint(id) && !chasePaths[id] && !explorationPaths[id] && GuardTendency(id) > 0.05f && guardRepath[id] <= 0f)
            {
                ClearPath(id);
                guardRepath[id] = 1f;
            }
            if (HasWaypoint(id) && (returning != returningPaths[id] || (!returning && !explorationPaths[id] && !chasePaths[id] && !match.Coins.IsCoinTarget(path[path.Count - 1])))) ClearPath(id);
            bool continuedExploration = false;
        ChoosePath:
            if (!HasWaypoint(id))
            {
                if (retries[id] > 0f) { character.MoveWithVelocity(Vector3.zero, deltaTime); return; }
                pathOrigins[id] = cell;
                bool found = FindPath(id, returning, path);
                explorationPaths[id] = false;
                if (!returning && (!found || personalities[id] != Personality.TreasureHunter))
                {
                    var alternative = new List<GridPosition>();
                    if (FindAlternativePath(id, alternative) && (!found || (personalities[id] == Personality.Explorer && Random.value < ExplorerExplorationChance * (1f - GuardTendency(id)))))
                    {
                        path.Clear(); path.AddRange(alternative); found = true; explorationPaths[id] = true;
                    }
                }
                if (!found)
                {
                    match.Telemetry?.NpcEvent(id, "path_failed"); retries[id] = 0.25f;
                    if (++failedPlans[id] >= 2) BeginEscape(id, character.MovementVelocity);
                    character.MoveWithVelocity(Vector3.zero, deltaTime); return;
                }
                if (!returning && !explorationPaths[id] && path.Count > 0 && (!hasCoinFocus[id] || !coinFocusTarget[id].Equals(path[path.Count - 1])))
                {
                    coinFocusTarget[id] = path[path.Count - 1]; hasCoinFocus[id] = true;
                    coinFocusRemaining[id] = personalities[id] == Personality.TreasureHunter ? 1.2f : personalities[id] == Personality.Explorer ? 0.7f : 0.3f;
                }
                returningPaths[id] = returning;
                pathIndices[id] = 0;
                ResetWaypointTracking(id);
            }

            if (HasWaypoint(id) && match.IsBlocked(path[pathIndices[id]]))
            {
                ClearPath(id); retries[id] = 0.25f;
                if (++failedPlans[id] >= 2) BeginEscape(id, character.MovementVelocity);
                character.MoveWithVelocity(Vector3.zero, deltaTime); return;
            }
            Vector3 target = match.Grid.CellToWorld(path[pathIndices[id]]);
            target.y = character.transform.position.y;
            Vector3 offset = target - character.transform.position;
            Vector3 previous = match.Grid.CellToWorld(pathIndices[id] > 0 ? path[pathIndices[id] - 1] : pathOrigins[id]);
            Vector3 segment = target - previous;
            segment.y = 0f;
            float lateral = Mathf.Abs(segment.x) > 0.5f ? Mathf.Abs(offset.z) : Mathf.Abs(offset.x);
            bool passed = segment.sqrMagnitude > 0.01f && lateral <= ArrivalRadius && Vector3.Dot(character.transform.position - target, segment) >= 0f;
            if (offset.sqrMagnitude <= ArrivalRadius * ArrivalRadius || passed)
            {
                pathIndices[id]++;
                ResetWaypointTracking(id);
                if (!HasWaypoint(id))
                {
                    // Exploration is continuous: pick the next goal now rather than inserting a stop frame.
                    if (explorationPaths[id] && !continuedExploration)
                    {
                        explorationPaths[id] = false;
                        continuedExploration = true;
                        cell = match.Grid.WorldToCell(character.transform.position);
                        returning = NeedsReconnectReturn(id, cell);
                        goto ChoosePath;
                    }
                    character.MoveWithVelocity(Vector3.zero, deltaTime); return;
                }
                target = match.Grid.CellToWorld(path[pathIndices[id]]);
                target.y = character.transform.position.y;
                offset = target - character.transform.position;
            }

            float speed = match.MoveSpeed;
            bool needsBraking = pathIndices[id] == path.Count - 1 && !explorationPaths[id];
            if (pathIndices[id] < path.Count - 1)
            {
                var next = match.Grid.CellToWorld(path[pathIndices[id] + 1]);
                var incoming = target - match.Grid.CellToWorld(pathIndices[id] > 0 ? path[pathIndices[id] - 1] : pathOrigins[id]);
                var outgoing = next - target;
                // CellToWorld is on the ground, while target was raised to the character's height.
                // Turning is a planar decision; including that height makes a straight line look bent.
                incoming.y = 0f;
                outgoing.y = 0f;
                needsBraking = Vector3.Dot(incoming.normalized, outgoing.normalized) < 0.99f;
            }
            if (needsBraking) speed = Mathf.Min(speed, Mathf.Sqrt(2f * match.MovementDeceleration * Mathf.Max(0f, offset.magnitude - ArrivalRadius * 0.5f)) / character.RegionSpeedMultiplier);
            Vector3 segmentStart = match.Grid.CellToWorld(pathIndices[id] > 0 ? path[pathIndices[id] - 1] : pathOrigins[id]);
            Vector3 travel = target - segmentStart;
            int mainAxis = Mathf.Abs(travel.x) > 0.5f ? 1 : Mathf.Abs(travel.z) > 0.5f ? 2 : 0;
            int correction = alignmentAxis[id];
            if (correction != 0 && Mathf.Abs(correction == 1 ? offset.x : offset.z) <= AlignmentExit) correction = 0;
            if (correction == 0)
            {
                if (mainAxis == 1 && Mathf.Abs(offset.z) > ArrivalRadius) correction = 2;
                else if (mainAxis == 2 && Mathf.Abs(offset.x) > ArrivalRadius) correction = 1;
                else if (mainAxis == 0) correction = Mathf.Abs(offset.x) >= Mathf.Abs(offset.z) ? 1 : 2;
            }
            alignmentAxis[id] = correction;
            int axis = correction != 0 ? correction : mainAxis;
            Vector3 desired = axis == 1 ? new Vector3(Mathf.Sign(offset.x) * speed, 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(offset.z) * speed);
            float beforeDistance = Mathf.Abs(offset.x) + Mathf.Abs(offset.z);
            if (progressDistance[id] < 0f) progressDistance[id] = beforeDistance;
            character.MoveWithVelocity(desired, deltaTime);
            Vector3 remaining = target - character.transform.position;
            float remainingDistance = Mathf.Abs(remaining.x) + Mathf.Abs(remaining.z);
            if (remainingDistance <= progressDistance[id] - ProgressEpsilon)
            {
                progressDistance[id] = remainingDistance;
                blockedSeconds[id] = 0f;
                failedPlans[id] = 0;
            }
            else if (desired.sqrMagnitude > 0.04f) blockedSeconds[id] += Mathf.Max(0f, deltaTime);
            if (blockedSeconds[id] >= BlockedTimeout)
            {
                match.Telemetry?.NpcEvent(id, "blocked_retry");
                var failedFrom = match.Grid.WorldToCell(character.transform.position);
                var failedTo = path[pathIndices[id]];
                if (!failedFrom.Equals(failedTo)) { avoidedFrom[id] = failedFrom; avoidedTo[id] = failedTo; avoidRemaining[id] = 3f; }
                ClearPath(id); retries[id] = 0.25f;
                BeginEscape(id, desired);
            }
        }

        private bool CanPlanStep(int id, GridPosition from, GridPosition to)
        {
            return match.CanTraverse(from, to) && !(avoidRemaining[id] > 0f && avoidedFrom[id].Equals(from) && avoidedTo[id].Equals(to));
        }

        private void BeginEscape(int id, Vector3 blockedDirection)
        {
            blockedDirection.y = 0f;
            if (blockedDirection.sqrMagnitude < 0.001f) blockedDirection = match.Characters[id].MovementVelocity;
            if (blockedDirection.sqrMagnitude < 0.001f) blockedDirection = Vector3.forward;
            escapeForward[id] = Mathf.Abs(blockedDirection.x) >= Mathf.Abs(blockedDirection.z)
                ? new Vector3(Mathf.Sign(blockedDirection.x), 0f, 0f)
                : new Vector3(0f, 0f, Mathf.Sign(blockedDirection.z));
            escapeOrigin[id] = match.Characters[id].transform.position;
            escapeAttempt[id] = 0;
            escapeRemaining[id] = 0.45f;
            failedPlans[id] = 0;
        }

        private void TickEscape(int id, float deltaTime)
        {
            float dt = Mathf.Max(0f, deltaTime);
            var character = match.Characters[id];
            Vector3 displacement = character.transform.position - escapeOrigin[id]; displacement.y = 0f;
            if (displacement.sqrMagnitude >= 0.65f * 0.65f)
            {
                escapeRemaining[id] = 0f; ClearPath(id); return;
            }
            Vector3 forward = escapeForward[id];
            Vector3 side = new Vector3(-forward.z, 0f, forward.x);
            Vector3 direction = escapeAttempt[id] == 0 ? side : escapeAttempt[id] == 1 ? -side : escapeAttempt[id] == 2 ? -forward : forward;
            Vector3 position = character.transform.position;
            float travel = Mathf.Max(0.15f, match.MoveSpeed * dt + 0.1f);
            var from = match.Grid.WorldToCell(position);
            var to = match.Grid.WorldToCell(position + direction * travel);
            bool safe = match.Model.Grid.Contains(to) && !match.IsHole(to) &&
                (from.Equals(to) || (match.CanTraverse(from, to) && !match.IsOtherSpawn(id, to) && !match.IsBlocked(to)));
            // Never deliberately move through a lethal trigger while escaping, including inside the same cell.
            if (safe)
            {
                int hits = Physics.SphereCastNonAlloc(position + Vector3.up * 0.5f, 0.25f, direction, escapeHits, travel, ~0, QueryTriggerInteraction.Collide);
                for (int i = 0; i < hits; i++)
                    if (match.IsHazard(escapeHits[i].collider)) { safe = false; break; }
            }
            // Stop residual velocity before a direction change or unsafe step; acceleration otherwise
            // can carry the controller toward the previous direction even with zero desired input.
            Vector3 velocity = character.MovementVelocity;
            if (!safe || (velocity.sqrMagnitude > 0.0001f && Vector3.Dot(velocity, direction) < velocity.magnitude * 0.99f))
                character.StopNetworkInput();
            character.MoveWithVelocity(safe ? direction * match.MoveSpeed : Vector3.zero, dt);
            escapeRemaining[id] -= dt;
            if (escapeRemaining[id] > 0f) return;
            if (++escapeAttempt[id] < 4) { escapeRemaining[id] = 0.45f; return; }
            escapeRemaining[id] = 0f; ClearPath(id); retries[id] = 0.25f;
        }

        public void CancelAllWindups()
        {
            for (int i = 0; i < windup.Length; i++) { CancelWindup(i); ClearReaction(i); }
        }

        private void CancelWindup(int id)
        {
            if (windup[id] <= 0f) return;
            windup[id] = 0f;
            windupTarget[id] = -1;
            commitRemaining[id] = 0f;
            chargeHeld[id] = 0f;
            targetOutsideSeconds[id] = 0f;
            match.Characters[id].SetAttackAim(false, Vector3.zero, 0f, 0f);
            if (match.IsNetworkMovementTest && Mirror.NetworkServer.active && match.NetworkController != null) match.NetworkController.SendCombatState();
        }

        private bool ValidTarget(int id, int target)
        {
            return target >= 0 && target < match.Characters.Length && target != id &&
                match.Model.Participants[target].IsParticipating && match.Model.Participants[target].Status == ParticipantStatus.Active &&
                (!match.IsNetworkMovementTest || match.NetworkController.IsSlotActive(target));
        }

        // Guarding is driven by progress, not time alone: a timeout is not a coin-count victory.
        private float GuardTendency(int id)
        {
            float progress = (float)match.Model.Participants[id].Coins / Mathf.Max(1, match.Model.CoinsToWin);
            float urgency = 1f - Mathf.Clamp01(match.Model.RemainingTime / Mathf.Max(1f, match.InitialDurationSeconds * 0.25f));
            float personality = personalities[id] == Personality.TreasureHunter ? 1f : personalities[id] == Personality.Explorer ? 0.7f : 0.4f;
            return Mathf.Clamp01((progress - 0.5f) * 2f) * personality * (1f - urgency * 0.6f);
        }

        private int NearestTarget(int id, float range)
        {
            int target = -1;
            float nearest = range * range;
            Vector3 origin = match.Characters[id].transform.position;
            for (int i = 0; i < match.Characters.Length; i++)
            {
                if (!ValidTarget(id, i)) continue;
                Vector3 offset = match.Characters[i].transform.position - origin;
                offset.y = 0f;
                if (offset.sqrMagnitude > nearest) continue;
                nearest = offset.sqrMagnitude; target = i;
            }
            return target;
        }

        private void StopChase(int id, bool cooldown)
        {
            if (chasePaths[id]) ClearPath(id);
            chasing[id] = false; chaseTarget[id] = -1; observedChaseTarget[id] = -1; chaseObservation[id] = 0f; chaseElapsed[id] = 0f; chaseRepath[id] = 0f;
            if (cooldown) chaseCooldown[id] = 3f;
        }

        private void UpdateChase(int id, bool returning, float deltaTime)
        {
            float dt = Mathf.Max(0f, deltaTime);
            float guard = GuardTendency(id);
            float difficultyFactor = difficulty == Difficulty.Easy ? 0.75f : difficulty == Difficulty.Hard ? 1.2f : 1f;
            float radius = (personalities[id] == Personality.Challenger ? 6f : personalities[id] == Personality.Explorer ? 3.5f : 2.5f) * (1f - guard * 0.5f) * difficultyFactor;
            if (returning || !match.Combat.CanAttack(id) || decisionRecovery[id] > 0f)
            {
                if (chasing[id]) StopChase(id, true);
                return;
            }
            if (!chasing[id])
            {
                if (chaseCooldown[id] > 0f) return;
                if (coinFocusRemaining[id] > 0f && NearestTarget(id, match.Combat.AttackRange * 0.55f) < 0) return;
                int target = IsWindingUp(id) ? windupTarget[id] : NearestTarget(id, radius);
                if (!ValidTarget(id, target)) { observedChaseTarget[id] = -1; chaseObservation[id] = 0f; return; }
                if (observedChaseTarget[id] != target) { observedChaseTarget[id] = target; chaseObservation[id] = 0f; }
                chaseObservation[id] += dt;
                if (!IsWindingUp(id) && chaseObservation[id] < ReactionSeconds) return;
                chasing[id] = true; chaseTarget[id] = target; chaseElapsed[id] = 0f; chaseRepath[id] = 0f;
            }
            int tracked = chaseTarget[id];
            chaseElapsed[id] += dt;
            Vector3 offset = ValidTarget(id, tracked) ? match.Characters[tracked].transform.position - match.Characters[id].transform.position : Vector3.one * 999f;
            offset.y = 0f;
            float limit = (personalities[id] == Personality.Challenger ? 5f : 2f) * (1f - guard * 0.5f) * difficultyFactor;
            if (!ValidTarget(id, tracked) || offset.magnitude > radius + 1f || chaseElapsed[id] >= limit)
            {
                StopChase(id, true); return;
            }
            // Keep a comfortable attack distance; do not repeatedly path into the opponent.
            if (offset.magnitude <= match.Combat.AttackRange * 0.65f)
            {
                if (chasePaths[id]) ClearPath(id);
                return;
            }
            chaseRepath[id] -= dt;
            if (chaseRepath[id] > 0f && HasWaypoint(id) && chasePaths[id]) return;
            chaseRepath[id] = difficulty == Difficulty.Easy ? 0.75f : difficulty == Difficulty.Hard ? 0.35f : 0.5f;
            ClearPath(id);
            pathOrigins[id] = match.Grid.WorldToCell(match.Characters[id].transform.position);
            if (!FindChasePath(id, tracked, paths[id])) { StopChase(id, true); return; }
            chasePaths[id] = true; returningPaths[id] = false;
        }

        private bool FindChasePath(int id, int target, List<GridPosition> path)
        {
            var start = match.Grid.WorldToCell(match.Characters[id].transform.position);
            var visited = new bool[match.Model.Grid.Width, match.Model.Grid.Height];
            var parent = new GridPosition[match.Model.Grid.Width, match.Model.Grid.Height];
            var queue = new Queue<GridPosition>();
            queue.Enqueue(start); visited[start.X, start.Y] = true;
            Vector3 targetPosition = match.Characters[target].transform.position;
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                Vector3 offset = match.Grid.CellToWorld(cell) - targetPosition; offset.y = 0f;
                if (!cell.Equals(start) && offset.sqrMagnitude <= match.Combat.AttackRange * match.Combat.AttackRange * 0.49f)
                {
                    while (!cell.Equals(start)) { path.Add(cell); cell = parent[cell.X, cell.Y]; }
                    path.Reverse(); return true;
                }
                for (int i = 0; i < 4; i++)
                {
                    var next = new GridPosition(cell.X + Dx[i], cell.Y + Dy[i]);
                    if (!match.Model.Grid.Contains(next) || visited[next.X, next.Y] || match.IsOtherSpawn(id, next) || !CanPlanStep(id, cell, next) || match.IsBlocked(next)) continue;
                    visited[next.X, next.Y] = true; parent[next.X, next.Y] = cell; queue.Enqueue(next);
                }
            }
            return false;
        }

        private bool TickAttack(int id, float deltaTime)
        {
            float dt = Mathf.Max(0f, deltaTime);
            if (windup[id] > 0f)
            {
                if (commitRemaining[id] > 0f)
                {
                    commitRemaining[id] -= dt;
                    chargeHeld[id] += dt;
                    if (commitRemaining[id] > 0f)
                    {
                        match.Characters[id].SetAttackAim(true, windupDirection[id], match.Combat.AttackRange, match.Combat.AttackAngle, WindupCharge(id));
                        return true;
                    }
                    Vector3 lockedDirection = windupDirection[id];
                    float committedCharge = WindupCharge(id);
                    CancelWindup(id);
                    match.Combat.TrySwing(id, lockedDirection, committedCharge);
                    decisionRecovery[id] = RecoverySeconds;
                    return true;
                }
                int target = windupTarget[id];
                if (!ValidTarget(id, target)) { CancelWindup(id); return false; }
                Vector3 offset = match.Characters[target].transform.position - match.Characters[id].transform.position;
                offset.y = 0f;
                float distance = offset.magnitude;
                float range = match.Combat.AttackRange;
                targetOutsideSeconds[id] = distance > range ? targetOutsideSeconds[id] + dt : 0f;
                if (distance > range * 1.35f || targetOutsideSeconds[id] > 0.4f) { CancelWindup(id); return false; }
                if (distance > 0.001f)
                {
                    float degreesPerSecond = difficulty == Difficulty.Easy ? 120f : difficulty == Difficulty.Hard ? 360f : 220f;
                    windupDirection[id] = Vector3.RotateTowards(windupDirection[id], offset / distance, degreesPerSecond * Mathf.Deg2Rad * dt, 0f);
                }
                chargeHeld[id] += dt;
                windup[id] = Mathf.Max(0.00001f, windup[id] - dt);
                float charge = CombatController.NormalizeCharge(chargeHeld[id], FullChargeSeconds);
                bool inSector = CombatController.IsWithinAttackWithCloseRadius(offset, windupDirection[id], range, match.Combat.AttackAngle, match.Combat.CloseAttackRadius);
                if (dt > 0f)
                    retreatSpeed[id] = Mathf.Lerp(retreatSpeed[id], (distance - previousTargetDistance[id]) / dt, 1f - Mathf.Exp(-8f * dt));
                bool escaping = distance > range * 0.7f && retreatSpeed[id] > 0.3f;
                bool defensive = GuardTendency(id) > 0.35f && distance < range * 0.45f;
                previousTargetDistance[id] = distance;
                bool readyFull = charge >= 1f && chargeHeld[id] >= WindupDuration;
                bool readyLight = charge >= 0.15f && charge < 0.999f && (escaping || defensive);
                if (inSector && (readyFull || readyLight))
                {
                    // Commit to this direction; charge continues until the swing is released.
                    commitRemaining[id] = CommitSeconds;
                    match.Characters[id].SetAttackAim(true, windupDirection[id], range, match.Combat.AttackAngle, charge);
                    return true;
                }
                match.Characters[id].SetAttackAim(true, windupDirection[id], range, match.Combat.AttackAngle, charge);
                return true;
            }
            if (!match.Combat.CanAttack(id) || decisionRecovery[id] > 0f) { ClearReaction(id); return false; }
            int nearest = NearestTarget(id, match.Combat.AttackRange);
            if (nearest < 0 || (coinFocusRemaining[id] > 0f && NearestTarget(id, match.Combat.AttackRange * 0.55f) < 0)) { ClearReaction(id); return false; }
            if (reactionTarget[id] != nearest) { reactionTarget[id] = nearest; reactionElapsed[id] = 0f; }
            if (reactionElapsed[id] < ReactionSeconds)
            {
                reactionElapsed[id] += dt;
                if (reactionElapsed[id] < ReactionSeconds) return false;
            }
            ClearReaction(id);
            Vector3 directionToTarget = match.Characters[nearest].transform.position - match.Characters[id].transform.position;
            directionToTarget.y = 0f;
            previousTargetDistance[id] = directionToTarget.magnitude;
            windupDirection[id] = directionToTarget.sqrMagnitude < 0.000001f ? Vector3.forward : directionToTarget.normalized;
            windupTarget[id] = nearest; chargeHeld[id] = 0f; targetOutsideSeconds[id] = 0f; retreatSpeed[id] = 0f;
            windup[id] = WindupDuration;
            match.Characters[id].SetAttackAim(true, windupDirection[id], match.Combat.AttackRange, match.Combat.AttackAngle);
            if (match.IsNetworkMovementTest && Mirror.NetworkServer.active && match.NetworkController != null) match.NetworkController.SendCombatState();
            return true;
        }

        private bool FindAlternativePath(int id, List<GridPosition> path)
        {
            var start = match.Grid.WorldToCell(match.Characters[id].transform.position);
            var visited = new bool[match.Model.Grid.Width, match.Model.Grid.Height];
            var parent = new GridPosition[match.Model.Grid.Width, match.Model.Grid.Height];
            var distance = new int[match.Model.Grid.Width, match.Model.Grid.Height];
            var queue = new Queue<GridPosition>();
            queue.Enqueue(start); visited[start.X, start.Y] = true;
            GridPosition best = start; float bestScore = float.NegativeInfinity;
            Vector3 opponent = Vector3.zero; float nearest = float.PositiveInfinity; bool hasOpponent = false;
            if (GuardTendency(id) > 0f)
                for (int i = 0; i < match.Characters.Length; i++)
                {
                    if (!ValidTarget(id, i)) continue;
                    Vector3 p = match.Characters[i].transform.position;
                    float d = (p - match.Characters[id].transform.position).sqrMagnitude;
                    if (d < nearest) { nearest = d; opponent = p; hasOpponent = true; }
                }
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue(); int dist = distance[cell.X, cell.Y];
                if (dist > 0 && dist <= 6)
                {
                    int? owner = match.Model.Grid.OwnerAt(cell);
                    // Prefer a modest multi-cell excursion instead of repeatedly stopping at adjacent cells.
                    float score = (owner == id ? 0f : 4f) + Mathf.Min(dist, 4) * 0.55f - Mathf.Max(0, dist - 4) * 0.3f + Random.value * 0.2f;
                    Vector3 travel = match.Grid.CellToWorld(cell) - match.Grid.CellToWorld(start);
                    Vector3 velocity = match.Characters[id].MovementVelocity;
                    if (velocity.sqrMagnitude > 0.01f) score += Vector3.Dot(travel.normalized, velocity.normalized) * 0.5f;
                    if (hasOpponent) score += Mathf.Min(4f, Vector3.Distance(match.Grid.CellToWorld(cell), opponent)) * GuardTendency(id);
                    if (score > bestScore) { bestScore = score; best = cell; }
                }
                if (dist >= 6) continue;
                for (int i = 0; i < 4; i++)
                {
                    var candidate = new GridPosition(cell.X + Dx[i], cell.Y + Dy[i]);
                    if (!match.Model.Grid.Contains(candidate) || visited[candidate.X, candidate.Y] || match.IsOtherSpawn(id, candidate) || !CanPlanStep(id, cell, candidate) || match.IsBlocked(candidate)) continue;
                    visited[candidate.X, candidate.Y] = true; parent[candidate.X, candidate.Y] = cell; distance[candidate.X, candidate.Y] = dist + 1; queue.Enqueue(candidate);
                }
            }
            if (float.IsNegativeInfinity(bestScore)) return false;
            path.Clear();
            while (!best.Equals(start)) { path.Add(best); best = parent[best.X, best.Y]; }
            path.Reverse(); return path.Count > 0;
        }

        // Weighted search is only used while guarding coins and only when a new path is needed.
        // Active hazards are blocked by IsBlocked; adjacent hazards and holes add a soft cost.
        private bool FindGuardedCoinPath(int id, List<GridPosition> path)
        {
            match.Coins.CopyActiveCoins(coinTargets);
            match.Coins.CopyWarningCells(warningTargets);
            if (coinTargets.Count == 0 && warningTargets.Count == 0) return false;
            var grid = match.Model.Grid;
            int width = grid.Width, height = grid.Height;
            var start = match.Grid.WorldToCell(match.Characters[id].transform.position);
            var cost = new float[width, height];
            var parent = new GridPosition[width, height];
            var queued = new bool[width, height];
            var blocked = new byte[width, height]; // 0 unknown, 1 passable, 2 blocked
            var risk = new float[width, height];
            var riskKnown = new bool[width, height];
            for (int x = 0; x < width; x++) for (int y = 0; y < height; y++) cost[x, y] = float.PositiveInfinity;
            var queue = new Queue<GridPosition>();
            queue.Enqueue(start); queued[start.X, start.Y] = true; cost[start.X, start.Y] = 0f;
            float guard = GuardTendency(id);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue(); queued[cell.X, cell.Y] = false;
                for (int i = 0; i < 4; i++)
                {
                    var next = new GridPosition(cell.X + Dx[i], cell.Y + Dy[i]);
                    if (!grid.Contains(next) || match.IsOtherSpawn(id, next) || !CanPlanStep(id, cell, next)) continue;
                    if (blocked[next.X, next.Y] == 0) blocked[next.X, next.Y] = match.IsBlocked(next) ? (byte)2 : (byte)1;
                    if (blocked[next.X, next.Y] == 2) continue;
                    if (!riskKnown[next.X, next.Y])
                    {
                        risk[next.X, next.Y] = GuardCellRisk(id, next);
                        riskKnown[next.X, next.Y] = true;
                    }
                    float nextCost = cost[cell.X, cell.Y] + 1f + guard * risk[next.X, next.Y];
                    if (nextCost >= cost[next.X, next.Y] - 0.0001f) continue;
                    cost[next.X, next.Y] = nextCost; parent[next.X, next.Y] = cell;
                    if (!queued[next.X, next.Y]) { queue.Enqueue(next); queued[next.X, next.Y] = true; }
                }
            }
            GridPosition best = start;
            float bestCost = float.PositiveInfinity;
            for (int i = 0; i < coinTargets.Count + warningTargets.Count; i++)
            {
                var candidate = i < coinTargets.Count ? coinTargets[i] : warningTargets[i - coinTargets.Count];
                if (grid.Contains(candidate) && cost[candidate.X, candidate.Y] < bestCost)
                {
                    best = candidate; bestCost = cost[candidate.X, candidate.Y];
                }
            }
            if (float.IsPositiveInfinity(bestCost)) return false;
            while (!best.Equals(start)) { path.Add(best); best = parent[best.X, best.Y]; }
            path.Reverse();
            if (path.Count == 0) path.Add(start);
            return true;
        }

        private float GuardCellRisk(int id, GridPosition cell)
        {
            Vector3 position = match.Grid.CellToWorld(cell);
            float risk = 0f;
            for (int i = 0; i < match.Characters.Length; i++)
            {
                if (!ValidTarget(id, i)) continue;
                Vector3 delta = match.Characters[i].transform.position - position; delta.y = 0f;
                risk += Mathf.Max(0f, 3f - delta.magnitude) * 1.5f;
            }
            for (int i = 0; i < 4; i++)
            {
                var adjacent = new GridPosition(cell.X + Dx[i], cell.Y + Dy[i]);
                if (!match.Model.Grid.Contains(adjacent)) continue;
                if (match.IsHole(adjacent)) risk += 1.5f;
                else if (match.IsObstacleBlockingBody(adjacent)) risk += 0.5f;
            }
            return risk;
        }

        private bool FindPath(int id, bool returning, List<GridPosition> path)
        {
            path.Clear();
            if (!returning && GuardTendency(id) > 0.05f) return FindGuardedCoinPath(id, path);
            var start = match.Grid.WorldToCell(match.Characters[id].transform.position);
            var visited = new bool[match.Model.Grid.Width, match.Model.Grid.Height];
            var parent = new GridPosition[match.Model.Grid.Width, match.Model.Grid.Height];
            var queue = new Queue<GridPosition>();
            queue.Enqueue(start); visited[start.X, start.Y] = true;
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                if (returning ? cell.Equals(match.Spawns[id]) : match.Coins.IsCoinTarget(cell))
                {
                    while (!cell.Equals(start)) { path.Add(cell); cell = parent[cell.X, cell.Y]; }
                    path.Reverse();
                    if (path.Count == 0) path.Add(start);
                    return true;
                }
                for (int i = 0; i < 4; i++)
                {
                    var candidate = new GridPosition(cell.X + Dx[i], cell.Y + Dy[i]);
                    if (!match.Model.Grid.Contains(candidate) || visited[candidate.X, candidate.Y] || match.IsOtherSpawn(id, candidate) || !CanPlanStep(id, cell, candidate) || match.IsBlocked(candidate)) continue;
                    visited[candidate.X, candidate.Y] = true; parent[candidate.X, candidate.Y] = cell; queue.Enqueue(candidate);
                }
            }
            return false;
        }
    }
}
