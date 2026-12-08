using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class LinearPatrolObstacle : ObstacleBehaviour
{
    [SerializeField] private Vector3 endOffset = new Vector3(3f, 0f, 0f);
    [SerializeField, Min(0f)] private float speed = 1.5f;

    private Rigidbody body;
    private Vector3 startPoint;
    private Vector3 endPoint;
    private bool headingToEnd = true;
    private bool hasReplicaPosition;
    private Vector3 replicaPosition;
    private float initialPhase;
    public Vector3 NetworkPosition => body.position;
    public Vector3 ConfiguredEndOffset => endOffset;
    public float ConfiguredSpeed => speed;

    public void ApplyNetworkPosition(Vector3 position, bool snap = false)
    {
        replicaPosition = position;
        if (!hasReplicaPosition || snap)
        {
            if (body != null) body.position = position;
            transform.position = position;
            hasReplicaPosition = true;
        }
    }

    private void Update()
    {
        if (hasReplicaPosition) body.position = Vector3.Lerp(body.position, replicaPosition, 1f - Mathf.Exp(-12f * Time.deltaTime));
    }

    public void ConfigureEndOffsetBeforeActivation(Vector3 value) => endOffset = value;

    public void ConfigurePhaseBeforeActivation(float value) => initialPhase = Mathf.Repeat(value, 1f);

    public void ConfigureSpeedBeforeActivation(float value)
    {
        speed = Mathf.Max(0f, value);
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        startPoint = body.position;
        endPoint = startPoint + endOffset;
        float progress = initialPhase < 0.5f ? initialPhase * 2f : (1f - initialPhase) * 2f;
        headingToEnd = initialPhase < 0.5f;
        body.position = Vector3.Lerp(startPoint, endPoint, progress);
    }

    private void FixedUpdate()
    {
        if (!CanRun || speed <= 0f || startPoint == endPoint) return;
        Vector3 target = headingToEnd ? endPoint : startPoint;
        Vector3 nextPosition = Vector3.MoveTowards(body.position, target, speed * Time.fixedDeltaTime);
        body.MovePosition(nextPosition);
        if (nextPosition == target) headingToEnd = !headingToEnd;
    }
}
