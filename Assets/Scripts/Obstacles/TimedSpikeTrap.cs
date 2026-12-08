using UnityEngine;

public class TimedSpikeTrap : ObstacleBehaviour
{
    [SerializeField] private GameObject visual;
    [SerializeField, Min(0.01f)] private float visibleDuration = 2f;
    [SerializeField, Min(0.01f)] private float hiddenDuration = 2f;
    [SerializeField] private bool initiallyVisible = true;
    [SerializeField] private Transform spikes;
    [SerializeField, Min(0.01f)] private float transitionDuration = 0.25f;
    [SerializeField] private float raisedOffset = 0.15f;
    [SerializeField] private float retractedOffset = 0.02f;
    // The spike mesh is shorter than the protrusion the design wants, so the spikes stretch along
    // their length as they rise. Keeping the bases inside the plate means they never float away
    // from it; getting the same visible height by translating alone would leave a gap.
    [SerializeField, Min(0.1f)] private float raisedLengthScale = 1f;
    [SerializeField, Min(0.1f)] private float retractedLengthScale = 1f;
    // The spikes tint between these two colours so the extended state reads at a distance.
    [SerializeField] private Color extendedTint = new Color(1f, 0.23f, 0.19f, 1f);
    [SerializeField] private Color retractedTint = Color.white;
    // How far the raise animation must get before the spikes become lethal.
    [SerializeField, Range(0.1f, 1f)] private float dangerExtensionFraction = 0.6f;

    private const string BaseColorProperty = "_BaseColor";
    private const string LegacyColorProperty = "_Color";
    private bool isVisible;
    private float remaining;
    private Vector3 basePosition;
    private Vector3 animationFrom;
    private Vector3 animationTo;
    private float animationElapsed;
    private bool animating;
    private bool hasReplica;
    private float replicaSpikeHeight;
    private float replicaRemaining;
    private float lastReplicaTime;
    private MaterialPropertyBlock tintBlock;
    private MeshRenderer spikeRenderer;
    private int tintPropertyId;
    private float tintFraction = -1f;
    private Vector3 spikeRestScale = Vector3.one;
    private float scaleFraction = -1f;
    private bool spikesInitialized;
    private const float ReplicaTimeout = 0.35f;
    public float NetworkSpikeHeight => spikes != null ? spikes.localPosition.y : 0f;
    public float ConfiguredVisibleDuration => visibleDuration;
    public float ConfiguredHiddenDuration => hiddenDuration;
    public bool ConfiguredInitiallyVisible => initiallyVisible;
    public float ConfiguredTransitionDuration => transitionDuration;
    public float ConfiguredRaisedOffset => raisedOffset;
    public float ConfiguredRetractedOffset => retractedOffset;
    public float ConfiguredRaisedLengthScale => raisedLengthScale;
    public float ConfiguredRetractedLengthScale => retractedLengthScale;

    public void ApplyNetworkState(bool active, float fraction, float spikeHeight, bool snap = false)
    {
        EnsureInitialized();
        bool stateChanged = !hasReplica || isVisible != active;
        isVisible = active;
        replicaRemaining = Mathf.Clamp01(fraction) * Duration;
        if (stateChanged || snap) remaining = replicaRemaining;
        lastReplicaTime = Time.unscaledTime;
        replicaSpikeHeight = spikeHeight;
        if ((!hasReplica || snap) && spikes != null)
        {
            var position = spikes.localPosition;
            position.y = spikeHeight;
            spikes.localPosition = position;
        }
        hasReplica = true;
        SyncSpikeVisuals();
    }

    public bool IsActive => isVisible;
    public bool IsVisible => IsActive;
    public float RemainingFraction => Mathf.Clamp01(remaining / Duration);

    /// <summary>0 while the spikes are fully retracted, 1 when they are fully raised.</summary>
    public float RaiseFraction
    {
        get
        {
            if (spikes == null) return isVisible ? 1f : 0f;
            float from = basePosition.y + retractedOffset;
            float to = basePosition.y + raisedOffset;
            if (Mathf.Approximately(from, to)) return isVisible ? 1f : 0f;
            return Mathf.Clamp01((spikes.localPosition.y - from) / (to - from));
        }
    }

    /// <summary>True once the rising spikes have cleared the danger threshold, so a trap that is
    /// only starting to extend can no longer kill instantly.</summary>
    public bool DangerActive => RaiseFraction >= dangerExtensionFraction;

    public void ConfigureInitialVisibilityBeforeStart(bool value) => initiallyVisible = value;

    internal void RefreshSpikeTint()
    {
        tintPropertyId = 0;
        tintFraction = -1f;
        SyncSpikeTint(RaiseFraction);
    }

    private void Awake()
    {
        EnsureInitialized();
    }

    private void EnsureInitialized()
    {
        if (visual != null && !visual.activeSelf) visual.SetActive(true);
        if (spikesInitialized || spikes == null) return;
        spikesInitialized = true;
        basePosition = spikes.localPosition;
        spikeRestScale = spikes.localScale;
        spikeRenderer = spikes.GetComponent<MeshRenderer>();
    }

    private void Start()
    {
        EnsureInitialized();
        if (hasReplica) return;
        isVisible = initiallyVisible;
        remaining = Duration;
        if (spikes != null)
        {
            spikes.localPosition = PositionForState(isVisible);
            SyncSpikeVisuals();
        }
    }

    private float Duration => Mathf.Max(0.01f, isVisible ? visibleDuration : hiddenDuration);

    private void Update()
    {
        if (!CanRun)
        {
            if (hasReplica && Time.unscaledTime - lastReplicaTime <= ReplicaTimeout)
            {
                remaining = Mathf.Max(0f, remaining - Time.deltaTime);
                replicaRemaining = Mathf.Max(0f, replicaRemaining - Time.deltaTime);
                remaining = Mathf.MoveTowards(remaining, replicaRemaining, 0.5f * Time.deltaTime);
            }
            if (hasReplica && spikes != null)
            {
                var position = spikes.localPosition;
                position.y = Mathf.Lerp(position.y, replicaSpikeHeight, 1f - Mathf.Exp(-16f * Time.deltaTime));
                spikes.localPosition = position;
                SyncSpikeVisuals();
            }
            return;
        }
        remaining -= Time.deltaTime;
        if (remaining <= 0f)
        {
            isVisible = !isVisible;
            remaining = Duration;
            if (spikes != null)
            {
                animationFrom = spikes.localPosition;
                animationTo = PositionForState(isVisible);
                animationElapsed = 0f;
                animating = true;
            }
        }
        if (!animating || spikes == null) return;
        animationElapsed += Time.deltaTime;
        float t = Mathf.Clamp01(animationElapsed / Mathf.Max(0.01f, transitionDuration));
        spikes.localPosition = Vector3.Lerp(animationFrom, animationTo, t);
        if (t >= 1f) animating = false;
        SyncSpikeVisuals();
    }

    // Stretches the spikes along their length and tints them as they rise. Both follow the same
    // raise fraction, so the bases stay inside the plate and the tips reach the designed height.
    private void SyncSpikeVisuals()
    {
        if (spikes == null) return;
        float fraction = RaiseFraction;
        if (Mathf.Abs(fraction - scaleFraction) >= 0.01f)
        {
            scaleFraction = fraction;
            float length = Mathf.Lerp(retractedLengthScale, raisedLengthScale, fraction);
            spikes.localScale = new Vector3(spikeRestScale.x, spikeRestScale.y * length, spikeRestScale.z);
        }
        SyncSpikeTint(fraction);
    }

    // Tints the spike renderer through a property block so the shared material asset is untouched.
    private void SyncSpikeTint(float fraction)
    {
        if (spikeRenderer == null) return;
        if (Mathf.Abs(fraction - tintFraction) < 0.01f) return;
        tintFraction = fraction;
        if (tintPropertyId == 0)
        {
            var material = spikeRenderer.sharedMaterial;
            tintPropertyId = Shader.PropertyToID(material != null && material.HasProperty(BaseColorProperty) ? BaseColorProperty : LegacyColorProperty);
        }
        if (tintBlock == null) tintBlock = new MaterialPropertyBlock();
        spikeRenderer.GetPropertyBlock(tintBlock);
        tintBlock.SetColor(tintPropertyId, Color.Lerp(retractedTint, extendedTint, fraction));
        spikeRenderer.SetPropertyBlock(tintBlock);
    }

    private Vector3 PositionForState(bool active)
    {
        return basePosition + Vector3.up * (active ? raisedOffset : retractedOffset);
    }
}
