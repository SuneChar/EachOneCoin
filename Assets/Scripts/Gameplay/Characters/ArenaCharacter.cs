using System.Collections.Generic;
using UnityEngine;

namespace EachOneCoin.Gameplay
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class ArenaCharacter : MonoBehaviour
    {
        [SerializeField] private CharacterAppearanceProfile[] appearanceProfiles;

        private readonly HashSet<Collider> touching = new HashSet<Collider>();
        private readonly List<Collider> released = new List<Collider>();
        private MatchCoordinator match;
        private CharacterController controller;
        private Transform visual;
        private Transform arrow;
        private Vector3 visualScale;
        private Vector3 visualRestPosition;
        private int facing = 1;
        private int desiredFacing = 1;
        private float turnProgress = 1f;
        private bool flipped;
        private GridPosition lastCell;
        private GridPosition lastSafeFallCell;
        private bool hasCell;
        private readonly PaintProgress paintProgress = new PaintProgress();
        private PaintProgressView paintView;
        public PaintProgress PaintProgress => paintProgress;
        public void ApplyPaintProgressReplica(bool active, GridPosition cell, byte percent)
        {
            if (paintView != null) paintView.ApplyReplica(active, cell, percent);
        }
        private bool hasSafeFallCell;
        private float footstepTimer;
        private bool visuallyActive = true;
        private float obstacleProtection;
        private Vector3 pendingKnockback;
        private float knockbackTime;
        private Vector3 attackKnockbackRemaining;
        private float attackKnockbackTime;
        private Vector3 lastMovement;
        private Vector3 movementVelocity;
        private const float NetworkCorrectionSmoothSpeed = 18f;
        private const float NetworkCorrectionSnapDistance = 1f;
        private Transform[] presentationChildren;
        private Vector3 networkPresentationOffset;
        public Vector3 NetworkPresentationOffset => networkPresentationOffset;
        public Vector3 LocalNetworkPresentationOffset => transform.InverseTransformVector(networkPresentationOffset);
        private const float SwingStretchSeconds = 0.16f;
        private float swingStretchTime;
        private float swingStretchAmount;
        private float speedMultiplier = 1f;
        private float speedTimer;
        private float penaltyMultiplier = 1f;
        private float penaltyTimer;
        private float bonusMultiplier = 1f;
        private float bonusTimer;
        private SpriteRenderer[] sprites;
        private Color[] spriteColors;
        private bool flashing;
        private GroundShadow groundShadow;
        private AttackVisual attackVisual;
        private BatSwingVisual batVisual;
        [SerializeField] private CharacterNameplate nameplate;
        public int Id { get; private set; }
        public CharacterAppearanceProfile CurrentAppearanceProfile { get; private set; }
        public int CurrentAppearanceIndex { get; private set; } = -1;
        public int FallbackAppearanceCount => appearanceProfiles != null ? appearanceProfiles.Length : 0;
        public Vector3 MovementVelocity => movementVelocity;
        public Vector3 FacingDirection { get; private set; } = Vector3.forward;
        public void StopNetworkInput() { movementVelocity = Vector3.zero; }
        public float RegionSpeedMultiplier
        {
            get
            {
                if (match == null || match.Model == null || match.Grid == null) return 1f;
                var cell = match.Grid.WorldToCell(transform.position);
                var owner = match.Model.Grid.OwnerAt(cell);
                float region = !owner.HasValue ? 1f : owner.Value == Id ? match.OwnRegionSpeedMultiplier : match.EnemyRegionSpeedMultiplier;
                return region * match.TerrainSpeedMultiplier(cell) * speedMultiplier;
            }
        }
        public bool IsKnockedBack => knockbackTime > 0f || attackKnockbackTime > 0f || lastKnockbackFrame == Time.frameCount;
        // Only an attack shove counts; obstacle knockback keeps its own rules.
        public bool IsAttackKnockbackFlying => attackKnockbackTime > 0f;
        public float CurrentSpeedMultiplier => speedMultiplier;

        // A charge penalty and a hit bonus can overlap; the strongest live effect wins and each refreshes itself.
        public void ApplySpeedModifier(float multiplier, float seconds)
        {
            if (float.IsNaN(multiplier) || float.IsInfinity(multiplier) || multiplier <= 0f) return;
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds <= 0f) return;
            if (multiplier < 1f)
            {
                penaltyMultiplier = multiplier;
                penaltyTimer = Mathf.Max(penaltyTimer, seconds);
            }
            else
            {
                bonusMultiplier = multiplier;
                bonusTimer = Mathf.Max(bonusTimer, seconds);
            }
            RefreshSpeedMultiplier();
        }

        public void ClearSpeedModifiers()
        {
            penaltyTimer = 0f; bonusTimer = 0f;
            penaltyMultiplier = 1f; bonusMultiplier = 1f;
            RefreshSpeedMultiplier();
        }

        private void TickSpeedModifiers(float deltaTime)
        {
            if (penaltyTimer <= 0f && bonusTimer <= 0f) return;
            penaltyTimer = Mathf.Max(0f, penaltyTimer - deltaTime);
            bonusTimer = Mathf.Max(0f, bonusTimer - deltaTime);
            RefreshSpeedMultiplier();
        }

        private void RefreshSpeedMultiplier()
        {
            float penalty = penaltyTimer > 0f ? penaltyMultiplier : 1f;
            float bonus = bonusTimer > 0f ? bonusMultiplier : 1f;
            speedMultiplier = penalty * bonus;
        }
        public int LastTeleportFrame { get; private set; } = -1;
        private int lastKnockbackFrame = -1;

        public void Initialize(MatchCoordinator coordinator, int id, Color color)
        {
            match = coordinator; Id = id;
            paintView = GetComponentInChildren<PaintProgressView>(true);
            if (paintView != null) paintView.Initialize(this, coordinator);
            controller = GetComponent<CharacterController>();
            controller.stepOffset = 0f;
            arrow = transform.Find("Direction Indicator/Arrow");
            visual = transform.Find("Root");
            if (visual != null)
            {
                visualScale = visual.localScale;
                visualRestPosition = visual.localPosition;
                ApplyAppearance(id);
            }
            sprites = GetComponentsInChildren<SpriteRenderer>(true);
            spriteColors = new Color[sprites.Length];
            SpriteRenderer characterSprite = null;
            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i].name == "PlayerSprite") { sprites[i].color = color; characterSprite = sprites[i]; }
                spriteColors[i] = sprites[i].color;
            }
            groundShadow = GroundShadow.Create(gameObject, 0.85f, coordinator);
            attackVisual = gameObject.AddComponent<AttackVisual>();
            attackVisual.Initialize(coordinator, visual);
            batVisual = GetComponentInChildren<BatSwingVisual>(true);
            if (batVisual != null) batVisual.Initialize();
            if (nameplate != null) nameplate.Initialize(coordinator.NameplateFont, controller.height * 0.5f + 1.6f);
            presentationChildren = new Transform[transform.childCount];
            for (int i = 0; i < presentationChildren.Length; i++) presentationChildren[i] = transform.GetChild(i);
            if (characterSprite != null && characterSprite.transform.Find("Outline Outer") == null)
            {
                CreateOutline(characterSprite, "Outline Outer", new Color(0.07f, 0.08f, 0.1f), 1.22f, -2);
                CreateOutline(characterSprite, "Outline Inner", Color.white, 1.1f, -1);
            }
        }

        public CharacterAppearanceProfile GetFallbackProfile(int index)
        {
            if (appearanceProfiles == null || index < 0 || index >= appearanceProfiles.Length) return null;
            return appearanceProfiles[index];
        }

        public void ApplyAppearance(int appearanceIndex)
        {
            ApplyAppearance(GetFallbackProfile(appearanceIndex), appearanceIndex);
        }

        public void ApplyAppearance(CharacterAppearanceProfile profile, int fallbackIndex)
        {
            CurrentAppearanceProfile = profile;
            CurrentAppearanceIndex = fallbackIndex;

            Transform rootVisual = visual != null ? visual : transform.Find("Root");
            if (rootVisual == null) return;
            Transform accessories = rootVisual.Find("Accessories");
            if (accessories == null) return;

            string selectedSlot = ResolveProfileAccessorySlotName(accessories, profile, fallbackIndex);
            foreach (Transform slot in accessories)
            {
                if (slot.name.StartsWith("Slot ", System.StringComparison.Ordinal))
                {
                    bool active = !string.IsNullOrEmpty(selectedSlot) && slot.name == selectedSlot;
                    slot.gameObject.SetActive(active);
                }
            }

            Transform reference = accessories.Find("Reference Capsule");
            if (reference != null) reference.gameObject.SetActive(false);

            if (!visuallyActive)
            {
                foreach (var sprite in accessories.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    sprite.enabled = false;
                }
            }
        }

        private string ResolveProfileAccessorySlotName(Transform accessories, CharacterAppearanceProfile profile, int fallbackIndex)
        {
            if (profile != null)
            {
                string configured = profile.AccessorySlotName;
                if (string.IsNullOrWhiteSpace(configured)) return string.Empty;
                if (configured.StartsWith("Slot ", System.StringComparison.Ordinal))
                {
                    Transform target = accessories.Find(configured);
                    if (target != null && target.parent == accessories) return configured;
                }
            }

            string fallback = "Slot " + fallbackIndex;
            Transform fallbackTarget = accessories.Find(fallback);
            if (fallbackTarget != null && fallbackTarget.parent == accessories) return fallback;
            return "Slot " + Id;
        }

        private string ResolveAccessorySlotName(Transform accessories, int id)
        {
            string fallback = "Slot " + id;
            if (appearanceProfiles == null || id < 0 || id >= appearanceProfiles.Length || appearanceProfiles[id] == null)
                return fallback;

            string configured = appearanceProfiles[id].AccessorySlotName;
            if (string.IsNullOrWhiteSpace(configured))
                return string.Empty;
            if (!configured.StartsWith("Slot ", System.StringComparison.Ordinal))
                return fallback;
            var target = accessories.Find(configured);
            return target != null && target.parent == accessories ? configured : fallback;
        }

        private static void CreateOutline(SpriteRenderer source, string name, Color color, float scale, int orderOffset)
        {
            var outline = new GameObject(name, typeof(SpriteRenderer));
            outline.transform.SetParent(source.transform, false);
            outline.transform.localScale = new Vector3(scale, scale, 1f);
            var renderer = outline.GetComponent<SpriteRenderer>();
            renderer.sprite = source.sprite;
            renderer.sharedMaterial = source.sharedMaterial;
            renderer.sortingLayerID = source.sortingLayerID;
            renderer.sortingOrder = source.sortingOrder + orderOffset;
            renderer.color = color;
            renderer.flipX = source.flipX;
            renderer.flipY = source.flipY;
        }

        public void SetActiveState(bool active)
        {
            if (visuallyActive == active) return;
            visuallyActive = active;
            if (groundShadow != null) groundShadow.SetVisible(active);
            if (nameplate != null) nameplate.SetVisible(active);
            if (!active) ResetNetworkPresentation();
            if (!active && attackVisual != null) attackVisual.Clear();
            if (batVisual != null) { if (active) { batVisual.SetVisible(true); batVisual.ResetPose(); } else batVisual.SetVisible(false); }
            if (!active) { touching.Clear(); movementVelocity = Vector3.zero; pendingKnockback = Vector3.zero; knockbackTime = 0f; attackKnockbackRemaining = Vector3.zero; attackKnockbackTime = 0f; obstacleProtection = 0f; SetFlash(false); }
            if (controller != null) controller.enabled = active;
            foreach (var sprite in GetComponentsInChildren<SpriteRenderer>(true)) sprite.enabled = active;
            foreach (var line in GetComponentsInChildren<LineRenderer>(true)) line.enabled = active;
        }

        public void BeginFall()
        {
            ResetNetworkPresentation();
            movementVelocity = Vector3.zero;
            pendingKnockback = Vector3.zero; knockbackTime = 0f;
            attackKnockbackRemaining = Vector3.zero; attackKnockbackTime = 0f;
            if (controller != null) controller.enabled = false;
            if (groundShadow != null) groundShadow.SetVisible(false);
            if (nameplate != null) nameplate.SetVisible(false);
            if (attackVisual != null) attackVisual.Clear();
            if (batVisual != null) batVisual.SetVisible(false);
            foreach (var line in GetComponentsInChildren<LineRenderer>(true)) line.enabled = false;
        }

        public void SetFallProgress(float progress)
        {
            if (visual != null) visual.localPosition = visualRestPosition + LocalNetworkPresentationOffset + Vector3.down * (2f * Mathf.Clamp01(progress));
        }

        public void ResetFallVisual()
        {
            if (visual != null) visual.localPosition = visualRestPosition + LocalNetworkPresentationOffset;
        }

        public void SetDisplayName(string value)
        {
            if (nameplate != null) nameplate.SetName(value);
        }

        public void SetOverheadHealthBarVisible(bool visible)
        {
            if (nameplate != null) nameplate.SetHealthBarVisible(visible);
        }

        public void SetOverheadHealth(int health, int maxHealth, int initialMaxHealth, bool force = false)
        {
            if (nameplate != null) nameplate.SetHealth(health, maxHealth, initialMaxHealth, force);
        }

        public void ClearReplayAttackPresentation()
        {
            if (attackVisual != null) attackVisual.Clear();
            if (batVisual != null) batVisual.ResetPose();
            swingStretchAmount = 0f;
        }

        public void SetAttackAim(bool visible, Vector3 direction, float range, float angle, float chargeRatio = 0f)
        {
            if (attackVisual != null) attackVisual.SetAim(visible, direction, range, angle, chargeRatio);
            if (batVisual != null) batVisual.SetAim(visible, direction, chargeRatio);
        }

        public void PlayAttack(Vector3 direction, float range, float angle, float chargeRatio = 1f)
        {
            if (match != null) match.PlaySwingAt(Id);
            if (attackVisual != null) attackVisual.Play(direction, range, angle, chargeRatio);
            if (batVisual != null) batVisual.Play(direction, chargeRatio);
            // A short squash-stretch at the contact moment sells the effort of the swing.
            swingStretchTime = SwingStretchSeconds;
            swingStretchAmount = Mathf.Lerp(0.03f, 0.11f, Mathf.Clamp01(chargeRatio));
        }

        public void PlaySwingImpact(float chargeRatio)
        {
            if (batVisual != null) batVisual.PlayImpact(chargeRatio);
        }

        public void Teleport(Vector3 position)
        {
            ResetNetworkPresentation();
            LastTeleportFrame = Time.frameCount;
            controller.enabled = false;
            // CellToWorld returns ground height; leave room for the controller's skin.
            position.y += controller.height * 0.5f - controller.center.y + controller.skinWidth;
            transform.position = position;
            controller.enabled = true;
            touching.Clear(); hasCell = false; hasSafeFallCell = false; paintProgress.Cancel();
            movementVelocity = Vector3.zero;
            pendingKnockback = Vector3.zero; knockbackTime = 0f; attackKnockbackRemaining = Vector3.zero; attackKnockbackTime = 0f; obstacleProtection = 0f; SetFlash(false);
            if (batVisual != null) batVisual.ResetPose();
            ReportCell();
        }

        public void MoveWithVelocity(Vector3 desiredVelocity, float deltaTime)
        {
            if (controller == null || !controller.enabled || match == null || match.Model.Participants[Id].Status != ParticipantStatus.Active || IsKnockedBack)
            {
                movementVelocity = Vector3.zero;
                return;
            }
            desiredVelocity = PlanarVelocity.Cardinal(desiredVelocity, Vector3.zero) * RegionSpeedMultiplier;
            movementVelocity = PlanarVelocity.AdvanceCardinal(movementVelocity, desiredVelocity, match.MovementAcceleration, match.MovementDeceleration, deltaTime);
            MoveInternal(movementVelocity * Mathf.Max(0f, deltaTime), deltaTime);
        }

        // Prediction never paints cells, collects coins or applies damage. Replays suppress presentation.
        public void PredictNetworkMovement(Vector3 desiredVelocity, float deltaTime, bool replay)
        {
            if (controller == null || !controller.enabled || match == null || deltaTime <= 0f) return;
            desiredVelocity = PlanarVelocity.Cardinal(desiredVelocity, Vector3.zero) * RegionSpeedMultiplier;
            movementVelocity = PlanarVelocity.AdvanceCardinal(movementVelocity, desiredVelocity, match.MovementAcceleration, match.MovementDeceleration, deltaTime);
            Vector3 delta = PlanarVelocity.Cardinal(movementVelocity * deltaTime, Vector3.zero);
            int steps = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / 0.2f));
            Vector3 before = transform.position;
            for (int i = 0; i < steps; i++) MoveOnPlane(delta / steps);
            if (replay) return;
            if (delta.sqrMagnitude > 0.000001f)
            {
                FacingDirection = delta.normalized;
                if (arrow != null) arrow.localRotation = Quaternion.LookRotation(FacingDirection, Vector3.up);
                if (delta.x != 0f) desiredFacing = delta.x < 0f ? -1 : 1;
                UpdateFacing(deltaTime);
            }
            if ((transform.position - before).sqrMagnitude > 0.000001f)
            {
                footstepTimer -= deltaTime;
                if (footstepTimer <= 0f) { match.PlayFootstepAt(Id); footstepTimer = 0.35f; }
            }
            else footstepTimer = 0f;
        }

        public void RestoreNetworkMovement(Vector3 position, Vector3 velocity)
        {
            bool wasEnabled = controller != null && controller.enabled;
            if (wasEnabled) controller.enabled = false;
            transform.position = position;
            if (wasEnabled) controller.enabled = true;
            movementVelocity = velocity;
        }

        // Keep presentation continuous while the simulation root is corrected immediately.
        public bool OffsetNetworkPresentation(Vector3 correction, bool snap)
        {
            Vector3 next = networkPresentationOffset - correction;
            bool reset = snap || correction.sqrMagnitude > NetworkCorrectionSnapDistance * NetworkCorrectionSnapDistance ||
                next.sqrMagnitude > NetworkCorrectionSnapDistance * NetworkCorrectionSnapDistance;
            if (reset) next = Vector3.zero;
            SetNetworkPresentationOffset(next);
            return reset;
        }

        public void ResetNetworkPresentation() => SetNetworkPresentationOffset(Vector3.zero);

        private void SetNetworkPresentationOffset(Vector3 value)
        {
            Vector3 localChange = transform.InverseTransformVector(value - networkPresentationOffset);
            networkPresentationOffset = value;
            if (presentationChildren == null) return;
            foreach (var child in presentationChildren) if (child != null) child.localPosition += localChange;
        }

        public void Move(Vector3 delta) => MoveInternal(delta, Time.deltaTime);

        private void MoveInternal(Vector3 delta, float deltaTime)
        {
            if (!controller.enabled || match.Model.Participants[Id].Status != ParticipantStatus.Active || IsKnockedBack) return;
            delta = PlanarVelocity.Cardinal(delta, Vector3.zero);
            if (delta.sqrMagnitude > 0.000001f)
            {
                lastMovement = delta;
                FacingDirection = delta.normalized;
            }
            if (arrow != null && delta.sqrMagnitude > 0.000001f) arrow.localRotation = Quaternion.LookRotation(FacingDirection, Vector3.up);
            if (delta.x != 0f) desiredFacing = delta.x < 0f ? -1 : 1;
            UpdateFacing(Time.deltaTime);
            int steps = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / 0.2f));
            Vector3 before = transform.position;
            for (int i = 0; i < steps; i++)
            {
                MoveOnPlane(delta / steps);
                ReportCell();
                if (!match.IsNetworkMovementTest || Mirror.NetworkServer.active) match.Coins.TryCollect(this);
                if (match.Model.Participants[Id].Status != ParticipantStatus.Active || knockbackTime > 0f) break;
            }
            if ((transform.position - before).sqrMagnitude > 0.000001f)
            {
                footstepTimer -= Mathf.Max(0f, deltaTime);
                if (footstepTimer <= 0f) { match.PlayFootstepAt(Id); footstepTimer = 0.35f; }
            }
            else footstepTimer = 0f;
        }

        public void ApplyNetworkPosition(Vector3 position)
        {
            Vector3 delta = position - transform.position;
            delta.y = 0f;
            if (delta.sqrMagnitude > 0.000001f)
            {
                FacingDirection = delta.normalized;
                if (arrow != null) arrow.localRotation = Quaternion.LookRotation(FacingDirection, Vector3.up);
                if (Mathf.Abs(delta.x) > 0.0001f) desiredFacing = delta.x < 0f ? -1 : 1;
                UpdateFacing(Time.deltaTime);
                if (match != null && match.IsNetworkMovementTest && !Mirror.NetworkServer.active)
                {
                    var network = Mirror.NetworkManager.singleton as EachOneCoin.Networking.LanNetworkManager;
                    if (network != null && Id != network.LocalSlot && visuallyActive && match.NetworkController != null &&
                        match.NetworkController.StatusAt(Id) == ParticipantStatus.Active && delta.sqrMagnitude <= 1f)
                    {
                        footstepTimer -= Time.deltaTime;
                        if (footstepTimer <= 0f) { match.PlayFootstepAt(Id); footstepTimer = 0.35f; }
                    }
                }
            }
            else footstepTimer = 0f;
            transform.position = position;
        }

        public void ApplyReplayPosition(Vector3 position, Vector3 facing)
        {
            if (controller != null) controller.enabled = false;
            transform.position = position;
            facing.y = 0f;
            if (facing.sqrMagnitude > 0.0001f)
            {
                FacingDirection = facing.normalized;
                if (arrow != null) arrow.localRotation = Quaternion.LookRotation(FacingDirection, Vector3.up);
                if (Mathf.Abs(facing.x) > 0.0001f) desiredFacing = facing.x < 0f ? -1 : 1;
                UpdateFacing(Time.deltaTime);
            }
        }

        public void StartAttackKnockback(Vector3 displacement, float duration)
        {
            if (controller == null || !controller.enabled || match.Model.Participants[Id].Status != ParticipantStatus.Active) return;
            displacement.y = 0f;
            if (displacement.sqrMagnitude < 0.000001f || duration <= 0f) return;
            movementVelocity = Vector3.zero;
            pendingKnockback = Vector3.zero;
            knockbackTime = 0f;
            attackKnockbackRemaining = displacement;
            attackKnockbackTime = duration;
        }

        public void TickAttackKnockback(float deltaTime)
        {
            if (attackKnockbackTime <= 0f || deltaTime <= 0f || !controller.enabled || match.Model.Participants[Id].Status != ParticipantStatus.Active) return;
            lastKnockbackFrame = Time.frameCount;
            float stepTime = Mathf.Min(deltaTime, attackKnockbackTime);
            Vector3 movement = attackKnockbackRemaining * (stepTime / attackKnockbackTime);
            attackKnockbackRemaining -= movement;
            attackKnockbackTime -= stepTime;
            int steps = Mathf.Max(1, Mathf.CeilToInt(movement.magnitude / 0.2f));
            Vector3 step = movement / steps;
            bool blocked = false;
            for (int i = 0; i < steps; i++)
            {
                Vector3 before = transform.position;
                CollisionFlags flags = MoveOnPlane(step);
                CheckFallDuringKnockback();
                if (match.Model.Participants[Id].Status != ParticipantStatus.Active) return;
                if (knockbackTime > 0f || (flags & CollisionFlags.Sides) != 0 || Vector3.Dot(transform.position - before, step.normalized) < step.magnitude * 0.5f)
                {
                    blocked = true;
                    break;
                }
            }
            if (!blocked && attackKnockbackTime > 0f) return;
            attackKnockbackTime = 0f;
            attackKnockbackRemaining = Vector3.zero;
            ReportCell();
            match.Coins.TryCollect(this);
        }

        private CollisionFlags MoveOnPlane(Vector3 delta)
        {
            Vector3 before = transform.position;
            if (match == null || match.Grid == null || match.Model == null)
            {
                CollisionFlags planarFlags = controller.Move(delta);
                Vector3 planarAfter = transform.position;
                if (Mathf.Abs(planarAfter.y - before.y) > 0.001f) transform.position = before;
                else if (planarAfter.y != before.y) transform.position = new Vector3(planarAfter.x, before.y, planarAfter.z);
                return planarFlags;
            }
            var from = match.Grid.WorldToCellUnclamped(before);
            var intended = match.Grid.WorldToCellUnclamped(before + delta);
            if (!match.Model.Grid.Contains(intended) || !CanTraverseStep(from, intended, true)) return CollisionFlags.Sides;
            float offset = controller.height * 0.5f - controller.center.y + controller.skinWidth;
            float desiredHeight = match.IsHole(intended) ? before.y : match.Grid.SurfaceHeightAt(before + delta) + offset;
            if (desiredHeight > before.y) transform.position = new Vector3(before.x, desiredHeight, before.z);
            CollisionFlags flags = controller.Move(delta);
            Vector3 after = transform.position;
            var afterCell = match.Grid.WorldToCellUnclamped(after);
            float groundHeight = match.IsHole(afterCell) ? before.y : match.Grid.SurfaceHeightAt(after) + offset;
            transform.position = new Vector3(after.x, groundHeight, after.z);
            return flags;
        }

        private bool CanTraverseStep(GridPosition from, GridPosition intended, bool allowHole)
        {
            if (from.Equals(intended)) return true;
            if (from.X != intended.X && from.Y != intended.Y)
            {
                var cornerX = new GridPosition(intended.X, from.Y);
                var cornerY = new GridPosition(from.X, intended.Y);
                return (match.CanTraverse(from, cornerX, allowHole) && match.CanTraverse(cornerX, intended, allowHole)) ||
                       (match.CanTraverse(from, cornerY, allowHole) && match.CanTraverse(cornerY, intended, allowHole));
            }
            return match.CanTraverse(from, intended, allowHole);
        }

        private void CheckFallDuringKnockback()
        {
            var cell = match.Grid.WorldToCellUnclamped(transform.position);
            if (!match.Model.Grid.Contains(cell)) return;
            if (match.IsHole(cell))
            {
                match.Combat.TryStartFall(Id, hasSafeFallCell ? lastSafeFallCell : match.Spawns[Id]);
                return;
            }
            lastSafeFallCell = cell;
            hasSafeFallCell = true;
        }

        private void ReportCell()
        {
            if (match.IsNetworkMovementTest && (!Mirror.NetworkServer.active || match.NetworkController == null || !match.NetworkController.IsRunning)) return;
            var cell = match.Grid.WorldToCellUnclamped(transform.position);
            if (!match.Model.Grid.Contains(cell)) return;
            if (match.IsHole(cell))
            {
                match.Combat.TryStartFall(Id, hasSafeFallCell ? lastSafeFallCell : match.Spawns[Id]);
                return;
            }
            lastSafeFallCell = cell;
            hasSafeFallCell = true;
            if (hasCell && lastCell.Equals(cell)) return;
            hasCell = true; lastCell = cell;
            if (match.Model.PaintRule != PaintDifficulty.Connected)
            {
                UpdatePaintProgress(cell, 0f);
                return;
            }
            ApplyPaint(cell);
        }

        // Called exactly once per simulation frame after movement, including when stationary.
        public void TickPaintProgress(float deltaTime)
        {
            if (match == null || match.Model == null || match.IsReplay ||
                (match.IsNetworkMovementTest && !Mirror.NetworkServer.active) || match.Model.PaintRule == PaintDifficulty.Connected)
            {
                paintProgress.Cancel();
                return;
            }
            var cell = match.Grid.WorldToCellUnclamped(transform.position);
            if (!controller.enabled || IsKnockedBack || !match.Model.Grid.Contains(cell) || match.IsHole(cell))
            {
                paintProgress.Cancel();
                return;
            }
            UpdatePaintProgress(cell, Mathf.Max(0f, deltaTime));
            match.Coins.TryCollect(this);
        }

        private void UpdatePaintProgress(GridPosition cell, float deltaTime)
        {
            bool canPaint = match.Rules.CanPaint(Id, cell);
            float delay = MatchDifficultySettings.PaintDurationFor(match.Model.PaintRule);
            bool connected = canPaint && match.Model.Grid.HasConnectedNeighbor(Id, cell);
            if (paintProgress.Tick(cell, canPaint, connected, delay, deltaTime)) ApplyPaint(cell);
        }

        private void ApplyPaint(GridPosition cell)
        {
            if (match.Rules.TryPaint(Id, cell))
            {
                match.Grid.Refresh(match.Model.Grid);
                match.NotifyCellPainted(Id);
                if (match.IsNetworkMovementTest) match.NetworkController.BroadcastGridChange(cell, Id);
            }
        }

        private void UpdateFacing(float deltaTime)
        {
            if (visual == null) return;
            if (turnProgress >= 1f && facing != desiredFacing) { turnProgress = 0f; flipped = false; }
            if (turnProgress >= 1f) return;
            turnProgress = Mathf.Min(1f, turnProgress + deltaTime / 0.15f);
            if (!flipped && turnProgress >= 0.5f) { facing = desiredFacing; flipped = true; }
            var scale = visualScale; scale.x = Mathf.Abs(visualScale.x) * facing * Mathf.Max(0.01f, Mathf.Abs(1f - 2f * turnProgress));
            visual.localScale = scale;
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            Vector3 normal = hit.normal; normal.y = 0f;
            if (normal.sqrMagnitude > 0.000001f)
            {
                normal.Normalize();
                float intoSurface = Vector3.Dot(movementVelocity, normal);
                if (intoSurface < 0f) movementVelocity -= normal * intoSurface;
            }
            TryHazard(hit.collider);
        }
        private void OnTriggerEnter(Collider other) => TryHazard(other);
        private void OnTriggerStay(Collider other) => TryHazard(other);
        private void OnTriggerExit(Collider other) => touching.Remove(other);

        private static Component ResolveHazardOwner(Collider collider)
        {
            if (collider == null) return null;
            var spike = collider.GetComponentInParent<TimedSpikeTrap>();
            if (spike != null) return spike;
            return collider.GetComponentInParent<LethalObstacle>();
        }

        private bool IsSameHazardTouching(Collider other)
        {
            if (touching.Count == 0) return false;
            Component owner = ResolveHazardOwner(other);
            if (owner == null) return false;
            foreach (var existing in touching)
            {
                if (existing == null) continue;
                if (ResolveHazardOwner(existing) == owner) return true;
            }
            return false;
        }

        private void TryHazard(Collider other)
        {
            if (match == null || match.IsReplay || (match.IsNetworkMovementTest && (!Mirror.NetworkServer.active || match.NetworkController == null || !match.NetworkController.IsSlotActive(Id))) || other == null || touching.Contains(other) || !match.IsHazard(other)) return;
            if (IsSameHazardTouching(other))
            {
                touching.Add(other);
                return;
            }
            Vector3 center = transform.TransformPoint(controller.center);
            Vector3 direction = center - other.ClosestPoint(center);
            touching.Add(other);
            // While a charged swing is flying the victim, hazards cost current health instead of maximum.
            if (obstacleProtection > 0f) return;
            bool applied = IsAttackKnockbackFlying ? match.HitObstacleWhileKnockedBack(Id, other) : match.HitObstacle(Id, other);
            if (!applied) return;
            if (match.Model.Participants[Id].Status != ParticipantStatus.Active) return;
            obstacleProtection = match.ObstacleInvulnerabilitySeconds;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.000001f) { direction = -lastMovement; direction.y = 0f; }
            if (direction.sqrMagnitude < 0.000001f) { direction = transform.forward; direction.y = 0f; }
            if (direction.sqrMagnitude < 0.000001f) direction = Vector3.back;
            movementVelocity = Vector3.zero;
            pendingKnockback = direction.normalized * match.ObstacleKnockbackDistance;
            knockbackTime = pendingKnockback.sqrMagnitude > 0f ? match.ObstacleKnockbackSeconds : 0f;
        }

        private void Update()
        {
            if (match == null || match.IsPaused || match.Model == null || match.Model.Status != MatchStatus.Playing) return;
            if (obstacleProtection > 0f) obstacleProtection = Mathf.Max(0f, obstacleProtection - Time.deltaTime);
            TickSpeedModifiers(Time.deltaTime);
            SetFlash(obstacleProtection > 0f && Mathf.FloorToInt(obstacleProtection * 10f) % 2 == 0);
        }

        // The visual briefly widens on the contact frame; UpdateFacing owns the horizontal scale sign.
        private void ApplySwingStretch(float deltaTime)
        {
            if (visual == null || swingStretchTime <= 0f) return;
            swingStretchTime = Mathf.Max(0f, swingStretchTime - deltaTime);
            float progress = 1f - swingStretchTime / SwingStretchSeconds;
            float sine = Mathf.Sin(progress * Mathf.PI);
            var scale = visual.localScale;
            scale.x = Mathf.Abs(visualScale.x) * facing * (1f + swingStretchAmount * sine);
            scale.y = visualScale.y * (1f - swingStretchAmount * 0.5f * sine);
            visual.localScale = scale;
        }

        private void SetFlash(bool dim)
        {
            if (flashing == dim || sprites == null) return;
            flashing = dim;
            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] == null) continue;
                Color color = spriteColors[i];
                if (dim) color = Color.Lerp(color, Color.white, 0.85f);
                sprites[i].color = color;
            }
        }

        private void LateUpdate()
        {
            if (networkPresentationOffset.sqrMagnitude > 0f)
            {
                Vector3 next = networkPresentationOffset * Mathf.Exp(-NetworkCorrectionSmoothSpeed * Time.unscaledDeltaTime);
                SetNetworkPresentationOffset(next.sqrMagnitude < 0.00000001f ? Vector3.zero : next);
            }
            ApplySwingStretch(Time.deltaTime);
            if (match != null && !match.IsPaused && match.Model != null && match.Model.Status == MatchStatus.Playing && controller != null && controller.enabled && knockbackTime > 0f)
            {
                lastKnockbackFrame = Time.frameCount;
                float stepTime = Mathf.Min(Time.deltaTime, knockbackTime);
                Vector3 knockback = pendingKnockback * (stepTime / knockbackTime);
                pendingKnockback -= knockback;
                knockbackTime -= stepTime;
                int steps = Mathf.Max(1, Mathf.CeilToInt(knockback.magnitude / 0.2f));
                Vector3 step = knockback / steps;
                for (int i = 0; i < steps; i++)
                {
                    MoveOnPlane(step);
                    ReportCell();
                    if (match.Model.Participants[Id].Status != ParticipantStatus.Active || !controller.enabled) break;
                    if (!match.IsNetworkMovementTest || Mirror.NetworkServer.active) match.Coins.TryCollect(this);
                    if (match.Model.Participants[Id].Status != ParticipantStatus.Active || !controller.enabled) break;
                }
            }
            if (controller == null || !controller.enabled || touching.Count == 0) return;
            var center = transform.TransformPoint(controller.center);
            float threshold = controller.radius + controller.skinWidth + 0.02f;
            float thresholdSqr = threshold * threshold;
            released.Clear();
            foreach (var other in touching)
                if (other == null || !other.enabled || !other.gameObject.activeInHierarchy || (match != null && !match.IsHazard(other)) || (other.ClosestPoint(center) - center).sqrMagnitude > thresholdSqr) released.Add(other);
            for (int i = 0; i < released.Count; i++) touching.Remove(released[i]);
        }
    }
}
