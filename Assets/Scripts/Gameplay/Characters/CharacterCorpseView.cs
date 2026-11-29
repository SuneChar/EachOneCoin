using UnityEngine;

namespace EachOneCoin.Gameplay
{
    // Body left behind by a knocked-out participant. Purely cosmetic: no colliders, no pickups,
    // and it removes itself after a fixed lifespan. A charged knockout launches it forward until an
    // in-arena obstacle stops it; the arena border itself does not stop it.
    public sealed class CharacterCorpseView : MonoBehaviour
    {
        private const float CellProbeStep = 0.2f;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer eyeLeft;
        [SerializeField] private SpriteRenderer eyeRight;
        [SerializeField] private Transform shadow;
        [SerializeField, Min(0.5f)] private float fadeSeconds = 1.2f;
        [SerializeField, Min(0.1f)] private float defaultLifespan = 5f;
        [SerializeField, Min(0.1f)] private float flightHeight = 1.6f;
        [SerializeField, Min(0f)] private float spinDegreesPerSecond = 540f;
        [SerializeField, Min(0.1f)] private float flightSpeed = 7f;
        [SerializeField, Min(0.01f)] private float minimumFlightSeconds = 0.35f;
        private MatchCoordinator match;
        private System.Action hitObstacle;
        private float lifespan;
        private float elapsed;
        private bool flying;
        private Vector3 flightOrigin;
        private Vector3 flightDirection;
        private float flightDistance;
        private float flightTraveled;
        private float flightDuration;
        private float flightGround;

        public bool IsFlying => flying;
        public Vector3 FinalPosition { get; private set; }
        public float FlightDistance => flightDistance;
        public float FlightTraveled => flightTraveled;

        private void Awake()
        {
            if (body == null) body = GetComponentInChildren<SpriteRenderer>(true);
            // Decoration only; a stray collider would block movement, knockback and pickups.
            var colliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = false;
        }

        public void Initialize(MatchCoordinator coordinator, Color color, Vector3 position, Vector3 direction, float distance, float lifespanSeconds, System.Action onHitObstacle = null)
        {
            match = coordinator;
            hitObstacle = onHitObstacle;
            lifespan = lifespanSeconds > 0f ? lifespanSeconds : defaultLifespan;
            elapsed = 0f;
            flightOrigin = position;
            flightDirection = direction;
            flightDirection.y = 0f;
            if (flightDirection.sqrMagnitude > 0.000001f) flightDirection.Normalize();
            flightDistance = Mathf.Max(0f, distance);
            flightTraveled = 0f;
            flightDuration = flightDistance > 0f ? Mathf.Max(minimumFlightSeconds, flightDistance / Mathf.Max(0.1f, flightSpeed)) : 0f;
            flying = flightDistance > 0.0001f;
            flightGround = coordinator != null && coordinator.Grid != null ? coordinator.Grid.SurfaceHeightAt(position) : 0f;
            transform.position = new Vector3(position.x, flightGround, position.z);
            transform.rotation = Quaternion.identity;
            FinalPosition = transform.position;
            ApplyColor(color);
            if (shadow != null) shadow.gameObject.SetActive(true);
        }

        private void ApplyColor(Color color)
        {
            if (body != null) body.color = color;
            var eyeColor = Color.Lerp(color, Color.black, 0.75f);
            if (eyeLeft != null) eyeLeft.color = eyeColor;
            if (eyeRight != null) eyeRight.color = eyeColor;
        }

        private void Update()
        {
            Advance(Time.deltaTime);
        }

        internal void RestoreReplayAge(float age)
        {
            float remaining = Mathf.Max(0f, age);
            while (remaining > 0f && elapsed < lifespan)
            {
                float step = Mathf.Min(remaining, 1f / 60f);
                Advance(step);
                remaining -= step;
            }
        }

        private void Advance(float deltaTime)
        {
            elapsed += deltaTime;
            if (flying && elapsed >= flightDuration) StopFlight(false);
            if (flying) AdvanceFlight(deltaTime);
            UpdateShadow();
            UpdateFade();
        }

        // Moves along the flight direction one cell probe at a time; a solid in-arena cell stops it.
        private void AdvanceFlight(float deltaTime)
        {
            float step = Mathf.Max(0f, flightSpeed * deltaTime);
            if (step <= 0f) return;
            int probes = Mathf.Max(1, Mathf.CeilToInt(step / CellProbeStep));
            float probe = step / probes;
            for (int i = 0; i < probes; i++)
            {
                Vector3 next = flightOrigin + flightDirection * (flightTraveled + probe);
                if (IsBlocked(next)) { StopFlight(true); return; }
                flightTraveled += probe;
            }
            float progress = flightDistance <= 0f ? 1f : Mathf.Clamp01(flightTraveled / flightDistance);
            Vector3 planar = flightOrigin + flightDirection * flightTraveled;
            float ground = GroundAt(planar);
            float height = Mathf.Sin(progress * Mathf.PI) * flightHeight + Mathf.Abs(Mathf.Sin(progress * Mathf.PI * 3f)) * 0.12f * (1f - progress);
            transform.position = new Vector3(planar.x, ground + height, planar.z);
            transform.rotation = Quaternion.Euler(0f, 0f, elapsed * spinDegreesPerSecond);
        }

        private void StopFlight(bool blocked)
        {
            if (!flying) return;
            flying = false;
            Vector3 planar = flightOrigin + flightDirection * flightTraveled;
            FinalPosition = new Vector3(planar.x, GroundAt(planar), planar.z);
            transform.position = FinalPosition;
            transform.rotation = Quaternion.identity;
            if (!blocked) return;
            var callback = hitObstacle;
            hitObstacle = null;
            callback?.Invoke();
        }

        // Cells outside the arena are passable; only in-arena obstacles (walls and hazards) stop the body.
        private bool IsBlocked(Vector3 position)
        {
            if (match == null || match.Grid == null || match.Model == null) return false;
            var cell = match.Grid.WorldToCellUnclamped(position);
            if (!match.Model.Grid.Contains(cell)) return false;
            return match.IsObstacleBlockingBody(cell);
        }

        private float GroundAt(Vector3 position)
        {
            return match != null && match.Grid != null ? match.Grid.SurfaceHeightAt(position) : flightGround;
        }

        private void UpdateShadow()
        {
            if (shadow == null) return;
            float ground = GroundAt(transform.position);
            shadow.position = new Vector3(transform.position.x, ground + 0.04f, transform.position.z);
            float height = Mathf.Max(0f, transform.position.y - ground);
            shadow.localScale = Vector3.one * Mathf.Lerp(1f, 0.45f, Mathf.Clamp01(height / 2f));
        }

        private void UpdateFade()
        {
            float remaining = lifespan - elapsed;
            if (remaining > fadeSeconds) return;
            if (remaining <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            float alpha = Mathf.Clamp01(remaining / Mathf.Max(0.01f, fadeSeconds));
            if (body != null) { var c = body.color; c.a = alpha; body.color = c; }
            if (eyeLeft != null) { var e = eyeLeft.color; e.a = alpha; eyeLeft.color = e; }
            if (eyeRight != null) { var e = eyeRight.color; e.a = alpha; eyeRight.color = e; }
            if (shadow != null) shadow.gameObject.SetActive(alpha > 0.2f);
        }
    }
}
