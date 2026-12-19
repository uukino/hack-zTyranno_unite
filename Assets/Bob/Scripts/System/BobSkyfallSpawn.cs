using UnityEngine;

/// <summary>Shows a landing marker and drops a spawned enemy onto its intended position.</summary>
public sealed class BobSkyfallSpawn : MonoBehaviour
{
    [SerializeField, Min(0f)] private float height = 12f;
    [SerializeField, Min(0.01f)] private float duration = 1.2f;
    [SerializeField, Min(0.1f)] private float warningRadius = 1.2f;

    private Rigidbody body;
    private bool originalKinematic;
    private bool originalGravity;
    private Vector3 landingPosition;
    private float elapsed;
    private LineRenderer warning;

    public bool IsFalling { get; private set; }

    public void BeginFall(Vector3 destination, float fallHeight, float fallDuration, float radius)
    {
        landingPosition = destination;
        height = Mathf.Max(0f, fallHeight);
        duration = Mathf.Max(0.01f, fallDuration);
        warningRadius = Mathf.Max(0.1f, radius);
        body = GetComponent<Rigidbody>();
        if (body != null)
        {
            originalKinematic = body.isKinematic;
            originalGravity = body.useGravity;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            body.useGravity = false;
        }

        transform.position = landingPosition + Vector3.up * height;
        elapsed = 0f;
        IsFalling = true;
        warning = CreateWarning();
    }

    private void Update()
    {
        if (!IsFalling) return;
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        // Ease into the landing to make the descent read clearly.
        t = t * t * (3f - 2f * t);
        transform.position = Vector3.Lerp(landingPosition + Vector3.up * height, landingPosition, t);
        if (elapsed < duration) return;

        transform.position = landingPosition;
        IsFalling = false;
        if (body != null)
        {
            body.isKinematic = originalKinematic;
            body.useGravity = originalGravity;
        }
        if (warning != null) Destroy(warning.gameObject);
        Destroy(this);
    }

    private LineRenderer CreateWarning()
    {
        var marker = new GameObject("Enemy landing warning");
        var line = marker.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.loop = true;
        line.positionCount = 40;
        line.startWidth = 0.1f;
        line.endWidth = 0.1f;
        line.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        line.startColor = new Color(1f, 0.55f, 0.08f, 1f);
        line.endColor = line.startColor;
        for (int i = 0; i < line.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / line.positionCount;
            line.SetPosition(i, landingPosition + new Vector3(
                Mathf.Cos(angle) * warningRadius, 0.06f, Mathf.Sin(angle) * warningRadius));
        }
        return line;
    }
}
