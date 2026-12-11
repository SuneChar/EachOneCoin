using UnityEngine;

namespace EachOneCoin.Gameplay
{
    public sealed class CombatController : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float attackCooldown = 0.8f;
        [SerializeField, Min(0.1f)] private float attackRange = 2f;
        [SerializeField, Min(0f)] private float closeAttackRadius = 0.7f;
        [SerializeField, Range(1f, 360f)] private float attackAngle = 100f;
        [SerializeField, Min(1)] private int damage = 1;
        [SerializeField, Min(0)] private int droppedCoins = 1;
        [SerializeField, Min(0.1f)] private float respawnSeconds = 2f;
        [SerializeField, Min(0.01f)] private float attackKnockbackSeconds = 0.35f;
        [SerializeField, Min(0.05f)] private float fallAnimationSeconds = 0.6f;
        [SerializeField, Min(0.1f)] private float fullChargeSeconds = 1f;
        [SerializeField, Min(0)] private int minimumKnockbackCells = 2;
        [SerializeField, Min(0)] private int maximumKnockbackCells = 6;
        [SerializeField, Range(0.1f, 1f)] private float fullChargeSlowMultiplier = 0.7f;
        [SerializeField, Min(0f)] private float fullChargeSlowSeconds = 1.5f;
        [SerializeField, Min(1f)] private float hitSpeedBonusMinimum = 1.1f;
        [SerializeField, Min(1f)] private float hitSpeedBonusMaximum = 1.4f;
        [SerializeField, Min(0f)] private float hitSpeedBonusSeconds = 1.5f;
        [SerializeField, Min(1f)] private float corpseFlightDistanceScale = 2f;
        private const float FullChargeThreshold = 0.999f;
        private readonly float[] cooldowns = new float[4];
        private readonly float[] respawns = new float[4];
        private readonly float[] fallElapsed = new float[4];
        private readonly bool[] falling = new bool[4];
        private readonly bool[] holeKnockout = new bool[4];
        private RaycastHit[] wallHits = new RaycastHit[16];
        public bool IsFalling(int id) => id >= 0 && id < falling.Length && falling[id];
        public bool IsHoleKnockout(int id) => id >= 0 && id < holeKnockout.Length && holeKnockout[id];
        public float FallProgress(int id) => IsFalling(id) ? Mathf.Clamp01(fallElapsed[id] / Mathf.Max(0.05f, fallAnimationSeconds)) : 0f;
        private MatchCoordinator match;
        public float AttackRange => Mathf.Max(0.1f, attackRange);
        public float CloseAttackRadius => Mathf.Max(0f, closeAttackRadius);
        public float AttackAngle => Mathf.Clamp(attackAngle, 1f, 360f);
        public float FullChargeSeconds => Mathf.Max(0.1f, fullChargeSeconds);
        public int MinimumKnockbackCells => Mathf.Max(0, minimumKnockbackCells);
        public int MaximumKnockbackCells => Mathf.Max(MinimumKnockbackCells, maximumKnockbackCells);
        public float FullChargeSlowMultiplier => Mathf.Clamp(fullChargeSlowMultiplier, 0.1f, 1f);
        public float FullChargeSlowSeconds => Mathf.Max(0f, fullChargeSlowSeconds);
        public float HitSpeedBonusSeconds => Mathf.Max(0f, hitSpeedBonusSeconds);

        // The bonus grows with the charge so a full-force hit rewards more than a light shove.
        public float HitSpeedBonusFor(float chargeRatio)
        {
            float ratio = float.IsNaN(chargeRatio) ? 0f : Mathf.Clamp01(chargeRatio);
            float minimum = Mathf.Max(1f, hitSpeedBonusMinimum);
            float maximum = Mathf.Max(minimum, hitSpeedBonusMaximum);
            return Mathf.Lerp(minimum, maximum, ratio);
        }

        public void Initialize(MatchCoordinator coordinator) { match = coordinator; }

        // Charge is a 0-1 ratio so local input, network messages and replays all agree on it.
        public static float NormalizeCharge(float heldSeconds, float chargeSeconds)
        {
            if (chargeSeconds <= 0f) return 1f;
            if (float.IsNaN(heldSeconds) || float.IsNaN(chargeSeconds)) return 0f;
            return Mathf.Clamp01(heldSeconds / chargeSeconds);
        }

        public static bool IsFullCharge(float chargeRatio) => !float.IsNaN(chargeRatio) && chargeRatio >= FullChargeThreshold;

        // Cells are one world unit wide, so a knockback distance in cells is the same number in units.
        public float KnockbackDistanceFor(float chargeRatio)
        {
            float ratio = float.IsNaN(chargeRatio) ? 0f : Mathf.Clamp01(chargeRatio);
            return Mathf.Lerp(MinimumKnockbackCells, MaximumKnockbackCells, ratio);
        }

        public void Tick(float deltaTime)
        {
            for (int i = 0; i < match.Characters.Length; i++)
            {
                if (match.IsNetworkMovementTest && !match.NetworkController.IsSlotActive(i)) continue;
                cooldowns[i] = Mathf.Max(0f, cooldowns[i] - deltaTime);
                if (match.Model.Participants[i].Status != ParticipantStatus.Respawning) continue;
                respawns[i] = Mathf.Max(0f, respawns[i] - deltaTime);
                if (falling[i])
                {
                    fallElapsed[i] += Mathf.Max(0f, deltaTime);
                    float duration = Mathf.Max(0.05f, fallAnimationSeconds);
                    match.Characters[i].SetFallProgress(fallElapsed[i] / duration);
                    if (fallElapsed[i] >= duration)
                    {
                        falling[i] = false;
                        // The body stays where the participant fell instead of vanishing outright.
                        match.SpawnCorpse(i, match.Grid.WorldToCell(match.Characters[i].transform.position), Vector3.zero, 0f, KnockoutReason.Hole);
                        match.Characters[i].SetActiveState(false);
                    }
                }
                if (respawns[i] > 0f || (match.IsNetworkMovementTest && !match.NetworkController.CanRespawn(i)) || !match.Rules.TryRespawn(i)) continue;
                holeKnockout[i] = false;
                match.EndKnockoutView(i);
                match.Characters[i].ResetFallVisual();
                match.Characters[i].SetActiveState(true);
                match.Characters[i].Teleport(match.Grid.CellToWorld(match.Spawns[i]));
                match.NotifyRespawned(i);
            }
        }

        public bool TryStartFall(int participantId, GridPosition lastSafeCell)
        {
            if (match == null || match.IsReplay || participantId < 0 || participantId >= respawns.Length ||
                falling[participantId] ||
                (match.IsNetworkMovementTest && (!Mirror.NetworkServer.active || match.NetworkController == null || !match.NetworkController.IsSlotActive(participantId))) ||
                !match.Rules.TryFall(participantId, out int dropped)) return false;
            if (dropped > 0) match.Coins.Drop(lastSafeCell, dropped);
            respawns[participantId] = Mathf.Max(Mathf.Max(0.1f, respawnSeconds), Mathf.Max(0.05f, fallAnimationSeconds));
            fallElapsed[participantId] = 0f;
            falling[participantId] = true;
            holeKnockout[participantId] = true;
            match.Characters[participantId].BeginFall();
            match.Npcs.ResetPath(participantId);
            match.BeginKnockoutView(participantId, KnockoutReason.Hole);
            match.NotifyFall(participantId, dropped);
            if (match.IsNetworkMovementTest)
            {
                match.NetworkController.SendCombatState();
            }
            return true;
        }

        public bool CanAttack(int attacker) => match != null && attacker >= 0 && attacker < cooldowns.Length && match.Model.Status == MatchStatus.Playing && match.Model.Participants[attacker].Status == ParticipantStatus.Active && cooldowns[attacker] <= 0f && (!match.IsNetworkMovementTest || (Mirror.NetworkServer.active && match.NetworkController.IsSlotActive(attacker)));

        public string AttackUnavailableReason(int attacker)
        {
            if (match == null || match.Model == null || match.Model.Status != MatchStatus.Playing) return "match_not_playing";
            if (attacker < 0 || attacker >= match.Characters.Length) return "invalid_attacker";
            if (match.Model.Participants[attacker].Status != ParticipantStatus.Active) return "participant_inactive";
            if (cooldowns[attacker] > 0f) return "cooldown";
            if (match.IsNetworkMovementTest && !match.NetworkController.IsSlotActive(attacker)) return "slot_inactive";
            return "invalid_aim_or_state";
        }

        public void Attack(int attacker, Vector3 aimDirection) => TrySwing(attacker, aimDirection, 1f);

        // Callers that do not track charge (legacy replays, other scripts) keep the old full-force swing.
        public bool TryAttack(int attacker, Vector3 aimDirection) => TrySwing(attacker, aimDirection, 1f);

        public bool TrySwing(int attacker, Vector3 aimDirection, float chargeRatio) => TrySwingInternal(attacker, aimDirection, chargeRatio, 0);

        // Only server-received player requests carry a sequence; NPC and offline swings remain uncorrelated.
        public bool TryNetworkSwing(int attacker, Vector3 aimDirection, float chargeRatio, uint requestSequence)
            => TrySwingInternal(attacker, aimDirection, chargeRatio, requestSequence);

        private bool TrySwingInternal(int attacker, Vector3 aimDirection, float chargeRatio, uint requestSequence)
        {
            if (match.IsNetworkMovementTest && !Mirror.NetworkServer.active) return false;
            if (match.Model.Status != MatchStatus.Playing || attacker < 0 || attacker >= match.Characters.Length || match.Model.Participants[attacker].Status != ParticipantStatus.Active || cooldowns[attacker] > 0f || (match.IsNetworkMovementTest && !match.NetworkController.IsSlotActive(attacker))) return false;
            aimDirection.y = 0f;
            if (aimDirection.sqrMagnitude < 0.000001f) return false;
            aimDirection.Normalize();
            float charge = float.IsNaN(chargeRatio) ? 0f : Mathf.Clamp01(chargeRatio);
            bool fullCharge = IsFullCharge(charge);
            cooldowns[attacker] = Mathf.Max(0.1f, attackCooldown);
            var attackerCharacter = match.Characters[attacker];
            attackerCharacter.PlayAttack(aimDirection, AttackRange, AttackAngle, charge);
            // Committing to a full swing costs momentum until the recovery finishes.
            if (fullCharge && fullChargeSlowSeconds > 0f) attackerCharacter.ApplySpeedModifier(FullChargeSlowMultiplier, fullChargeSlowSeconds);
            if (match.Recorder != null) match.Recorder.RecordAttack(attacker, aimDirection, charge);
            if (match.IsNetworkMovementTest) match.NetworkController.BroadcastAttack(attacker, aimDirection, charge, requestSequence);
            Vector3 origin = attackerCharacter.transform.position;
            float knockback = KnockbackDistanceFor(charge);
            for (int target = 0; target < match.Characters.Length; target++)
            {
                if (target == attacker) continue;
                if (match.Model.Participants[target].Status != ParticipantStatus.Active || (match.IsNetworkMovementTest && !match.NetworkController.IsSlotActive(target)))
                {
                    if (match.IsNetworkMovementTest && match.NetworkController.AttackDiagnosticsEnabled)
                        match.NetworkController.LogServerAttackTarget(attacker, requestSequence, target, origin, aimDirection, match.Characters[target].transform.position, "inactive");
                    continue;
                }
                Vector3 direction = match.Characters[target].transform.position - origin;
                direction.y = 0f;
                if (!IsWithinAttackWithCloseRadius(direction, aimDirection, AttackRange, AttackAngle, CloseAttackRadius))
                {
                    if (match.IsNetworkMovementTest && match.NetworkController.AttackDiagnosticsEnabled)
                        match.NetworkController.LogServerAttackTarget(attacker, requestSequence, target, origin, aimDirection, match.Characters[target].transform.position,
                            direction.sqrMagnitude > Mathf.Max(AttackRange, CloseAttackRadius) * Mathf.Max(AttackRange, CloseAttackRadius) + 0.000001f ? "out_of_range" : "outside_angle");
                    continue;
                }
                if (IsAttackBlockedByWall(attackerCharacter, match.Characters[target]))
                {
                    if (match.IsNetworkMovementTest && match.NetworkController.AttackDiagnosticsEnabled)
                        match.NetworkController.LogServerAttackTarget(attacker, requestSequence, target, origin, aimDirection, match.Characters[target].transform.position, "blocked_by_wall");
                    continue;
                }
                if (direction.sqrMagnitude < 0.000001f) direction = aimDirection;
                // Any connect rewards the attacker with a burst of speed that scales with the charge.
                if (hitSpeedBonusSeconds > 0f) attackerCharacter.ApplySpeedModifier(HitSpeedBonusFor(charge), hitSpeedBonusSeconds);
                // Only a fully charged swing damages; a lighter swing just shoves the target away.
                if (!fullCharge)
                {
                    if (match.IsNetworkMovementTest && match.NetworkController.AttackDiagnosticsEnabled)
                        match.NetworkController.LogServerAttackTarget(attacker, requestSequence, target, origin, aimDirection, match.Characters[target].transform.position, "light_hit_no_damage");
                    match.Characters[target].StartAttackKnockback(direction.normalized * knockback, Mathf.Max(0.01f, attackKnockbackSeconds));
                    match.Npcs.ResetPath(target);
                    match.NotifyAttackHit(target);
                    match.NotifyAttackLanded(attacker, target, charge, false);
                    attackerCharacter.PlaySwingImpact(charge);
                    continue;
                }
                if (!match.Rules.TryDamage(target, match.Model.AttackDamageOverride ?? Mathf.Max(1, damage), Mathf.Max(0, droppedCoins), out int dropped))
                {
                    if (match.IsNetworkMovementTest && match.NetworkController.AttackDiagnosticsEnabled)
                        match.NetworkController.LogServerAttackTarget(attacker, requestSequence, target, origin, aimDirection, match.Characters[target].transform.position, "damage_rejected");
                    continue;
                }
                if (match.IsNetworkMovementTest && match.NetworkController.AttackDiagnosticsEnabled)
                    match.NetworkController.LogServerAttackTarget(attacker, requestSequence, target, origin, aimDirection, match.Characters[target].transform.position, "full_hit_damage");
                bool knockedOut = match.Model.Participants[target].Status == ParticipantStatus.Respawning;
                match.NotifyAttackHit(attacker, target, dropped, knockedOut);
                attackerCharacter.PlaySwingImpact(charge);
                if (!knockedOut)
                {
                    match.Characters[target].StartAttackKnockback(direction.normalized * knockback, Mathf.Max(0.01f, attackKnockbackSeconds));
                    match.Npcs.ResetPath(target);
                    match.NotifyAttackLanded(attacker, target, charge, false);
                    continue;
                }
                // A full-charge knockout launches the body along the swing direction, twice the living knockback.
                BeginKnockout(target, match.Grid.WorldToCell(match.Characters[target].transform.position), dropped, true,
                    direction.normalized, Mathf.Max(0f, knockback * corpseFlightDistanceScale), KnockoutReason.Swing);
                match.NotifyAttackLanded(attacker, target, charge, true);
            }
            return true;
        }

        // Sample near the feet: board-piece walls can be shorter than a character's center.
        public bool IsAttackBlockedByWall(ArenaCharacter attacker, ArenaCharacter target)
        {
            Vector3 start = AttackLinePoint(attacker);
            Vector3 end = AttackLinePoint(target);
            Vector3 offset = end - start;
            float distance = offset.magnitude;
            if (distance < 0.000001f) return false;

            int count;
            do
            {
                count = Physics.RaycastNonAlloc(start, offset / distance, wallHits, distance, ~0, QueryTriggerInteraction.Ignore);
                if (count < wallHits.Length) break;
                System.Array.Resize(ref wallHits, wallHits.Length * 2);
            } while (true);
            for (int i = 0; i < count; i++)
            {
                var wall = wallHits[i].collider.GetComponentInParent<ArenaWall>();
                if (wall != null && wall.isActiveAndEnabled) return true;
            }
            return false;
        }

        private static Vector3 AttackLinePoint(ArenaCharacter character)
        {
            var controller = character.GetComponent<CharacterController>();
            var bounds = controller.bounds;
            Vector3 point = bounds.center;
            point.y = bounds.min.y + Mathf.Min(0.2f, bounds.size.y * 0.5f);
            return point;
        }

        // Shared knockout handling: coins, corpse, respawn timer, hidden character and death view.
        public void BeginKnockout(int target, GridPosition deathCell, int dropped, bool flying, Vector3 direction, float distance, KnockoutReason reason)
        {
            if (dropped > 0) match.Coins.Drop(deathCell, dropped);
            match.SpawnCorpse(target, deathCell, flying ? direction : Vector3.zero, flying ? distance : 0f, reason);
            respawns[target] = Mathf.Max(0.1f, respawnSeconds);
            falling[target] = false;
            holeKnockout[target] = false;
            match.Characters[target].SetActiveState(false);
            match.Npcs.ResetPath(target);
            match.BeginKnockoutView(target, reason);
        }

        // Returns the smallest rotation that brings a nearby target just inside the sector.
        public static bool TryGetAimAssistCorrection(Vector3 direction, Vector3 offset, float range, float angle, float closeRadius, float maxCorrection, out float correction)
        {
            correction = 0f;
            direction.y = 0f;
            offset.y = 0f;
            float distanceSquared = offset.sqrMagnitude;
            if (direction.sqrMagnitude < 0.000001f || distanceSquared < 0.000001f || range <= 0f || maxCorrection <= 0f ||
                distanceSquared > range * range || distanceSquared <= Mathf.Max(0f, closeRadius) * Mathf.Max(0f, closeRadius)) return false;
            float signedAngle = Vector3.SignedAngle(direction, offset, Vector3.up);
            float outside = Mathf.Abs(signedAngle) - Mathf.Clamp(angle, 0f, 360f) * 0.5f;
            if (outside <= 0f || outside > maxCorrection + 0.0001f) return false;
            correction = Mathf.Sign(signedAngle) * Mathf.Min(maxCorrection, outside + 0.05f);
            return true;
        }

        public static bool IsWithinAttackWithCloseRadius(Vector3 offset, Vector3 direction, float range, float angle, float closeRadius)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.000001f || range < 0f) return false;
            offset.y = 0f;
            float radius = Mathf.Max(0f, closeRadius);
            return (radius > 0f && offset.sqrMagnitude <= radius * radius + 0.000001f) || IsWithinAttack(offset, direction, range, angle);
        }

        public static bool IsWithinAttack(Vector3 offset, Vector3 direction, float range, float angle)
        {
            offset.y = 0f;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.000001f || range < 0f || offset.sqrMagnitude > range * range + 0.000001f) return false;
            if (offset.sqrMagnitude < 0.000001f || angle >= 360f) return true;
            return Vector3.Dot(offset.normalized, direction.normalized) >= Mathf.Cos(Mathf.Clamp(angle, 0f, 360f) * 0.5f * Mathf.Deg2Rad) - 0.000001f;
        }
    }
}
