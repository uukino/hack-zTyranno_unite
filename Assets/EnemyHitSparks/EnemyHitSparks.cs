using UnityEngine;

// A short, world-space burst of sparks for an enemy damage response.
public sealed class EnemyHitSparks : MonoBehaviour
{
    private const int Count = 48;
    private const int FlashPlanes = 3;
    private const int FlashPoints = 16;
    private const int SparkVertices = 8;
    private const int FlashVertices = FlashPlanes * FlashPoints * 3;
    private const float Lifetime = .72f;
    private static Material sharedMaterial;
    private static int sequence;

    private struct Spark
    {
        public Vector3 direction, side, crossSide;
        public float speed, life, width, length, offset;
    }

    private readonly Spark[] sparks = new Spark[Count];
    private Vector3[] vertices;
    private Color[] colors;
    private Mesh mesh;
    private float elapsed, size;

    public static void SpawnAt(Transform target, float scale = 1f)
    {
        if (target == null) return;
        var collider = target.GetComponent<Collider>();
        Vector3 center = collider != null ? collider.bounds.center : target.position + Vector3.up;
        var go = new GameObject("Enemy hit sparks");
        go.transform.position = center;
        var burst = go.AddComponent<EnemyHitSparks>();
        burst.Initialize(Mathf.Max(.1f, scale));
    }

    private void Initialize(float scale)
    {
        if (sharedMaterial == null)
        {
            var shader = Resources.Load<Shader>("EnemyHitSparksUnlit");
            if (shader == null)
            {
                Destroy(gameObject);
                return;
            }
            sharedMaterial = new Material(shader) { hideFlags = HideFlags.DontSave };
        }

        size = scale;
        var random = new System.Random(unchecked(++sequence * 7919));
        float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        Quaternion rotation = Quaternion.Euler(Next(0, 360), Next(0, 360), Next(0, 360));
        const float goldenAngle = 2.39996323f;
        for (int i = 0; i < Count; i++)
        {
            // Fibonacci sphere distributes sparks over the entire solid angle.
            float y = 1f - 2f * (i + .5f) / Count;
            float radial = Mathf.Sqrt(1f - y * y);
            float angle = i * goldenAngle;
            Vector3 direction = rotation * new Vector3(radial * Mathf.Cos(angle), y, radial * Mathf.Sin(angle));
            Vector3 side = Vector3.Cross(direction, Mathf.Abs(direction.y) > .9f ? Vector3.right : Vector3.up).normalized;
            sparks[i] = new Spark
            {
                direction = direction, side = side, crossSide = Vector3.Cross(direction, side).normalized,
                speed = Next(3.2f, 7.4f), life = Next(.34f, Lifetime), width = Next(.025f, .065f),
                length = Next(.055f, .11f), offset = Next(.08f, .27f)
            };
        }

        vertices = new Vector3[Count * SparkVertices + FlashVertices];
        colors = new Color[vertices.Length];
        var triangles = new int[Count * 12 + FlashVertices];
        int index = 0;
        for (int i = 0; i < Count; i++)
        {
            int v = i * SparkVertices;
            for (int plane = 0; plane < 2; plane++, v += 4)
            {
                triangles[index++] = v; triangles[index++] = v + 1; triangles[index++] = v + 2;
                triangles[index++] = v; triangles[index++] = v + 2; triangles[index++] = v + 3;
            }
        }
        int flashStart = Count * SparkVertices;
        for (int i = 0; i < FlashVertices; i++) triangles[index++] = flashStart + i;

        mesh = new Mesh { name = "Spherical spark burst", hideFlags = HideFlags.DontSave };
        mesh.MarkDynamic();
        mesh.vertices = vertices;
        mesh.colors = colors;
        mesh.triangles = triangles;
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (size * 16f + 2f));
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = sharedMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Draw();
    }

    private void Update()
    {
        if (mesh == null) return;
        elapsed += Time.deltaTime;
        if (elapsed >= Lifetime)
        {
            Destroy(gameObject);
            return;
        }
        Draw();
    }

    private void Draw()
    {
        for (int i = 0; i < Count; i++)
        {
            Spark s = sparks[i];
            float t = Mathf.Clamp01(elapsed / s.life);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.25f, 1f, t));
            float travel = s.speed * elapsed;
            Vector3 head = (s.direction * (s.offset + travel) + Vector3.down * (2.1f * elapsed * elapsed)) * size;
            Vector3 tail = head - s.direction * (s.speed * s.length * (1f - .45f * t) * size);
            float width = s.width * (1f - .7f * t) * size;
            Color hot = new Color(1f, .96f, .69f, fade);
            Color warm = new Color(1f, .46f, .08f, fade * .85f);
            Color end = new Color(1f, .16f, .025f, 0f);
            Diamond(i * SparkVertices, tail, head, s.side * width, end, warm, hot);
            Diamond(i * SparkVertices + 4, tail, head, s.crossSide * width, end, warm, hot);
        }

        float flash = Mathf.Clamp01(1f - elapsed / .16f);
        float radius = size * (.12f + .5f * Mathf.Sin((1f - flash) * Mathf.PI * .75f)) * flash;
        int v = Count * SparkVertices;
        for (int plane = 0; plane < FlashPlanes; plane++)
        {
            Vector3 x = plane == 0 ? Vector3.right : plane == 1 ? Vector3.up : Vector3.forward;
            Vector3 y = plane == 0 ? Vector3.up : plane == 1 ? Vector3.forward : Vector3.right;
            for (int k = 0; k < FlashPoints; k++)
            {
                float a = k * Mathf.PI * 2f / FlashPoints;
                float b = (k + 1) * Mathf.PI * 2f / FlashPoints;
                float ra = radius * (k % 2 == 0 ? 1f : .35f);
                float rb = radius * (k % 2 == 0 ? .35f : 1f);
                vertices[v] = Vector3.zero;
                vertices[v + 1] = (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * ra;
                vertices[v + 2] = (x * Mathf.Cos(b) + y * Mathf.Sin(b)) * rb;
                colors[v] = new Color(1, 1, .85f, flash);
                colors[v + 1] = colors[v + 2] = new Color(1, .58f, .12f, 0);
                v += 3;
            }
        }
        mesh.vertices = vertices;
        mesh.colors = colors;
    }

    private void Diamond(int i, Vector3 tail, Vector3 head, Vector3 side, Color end, Color warm, Color hot)
    {
        Vector3 middle = Vector3.Lerp(tail, head, .72f);
        vertices[i] = tail; vertices[i + 1] = middle + side;
        vertices[i + 2] = head; vertices[i + 3] = middle - side;
        colors[i] = end; colors[i + 1] = warm; colors[i + 2] = hot; colors[i + 3] = warm;
    }

    private void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
    }
}
