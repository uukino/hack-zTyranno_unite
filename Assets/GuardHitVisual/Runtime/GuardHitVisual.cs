using System.Collections.Generic;
using UnityEngine;

namespace ShowArena
{
    // A short, visual-only impact at a world-space contact point.
    public sealed class GuardHitVisual : MonoBehaviour
    {
        [SerializeField] private Material glowMaterial;
        [SerializeField, Min(0.1f)] private float duration = 0.48f;
        [SerializeField, Min(0.1f)] private float effectSize = 0.8f;

        private struct Piece
        {
            public Transform transform;
            public MeshRenderer renderer;
            public Vector3 origin, direction;
            public Quaternion rotation;
            public Color color;
            public float size, delay, life, spin;
            public bool ring;
        }

        private readonly List<Piece> pieces = new List<Piece>();
        private MaterialPropertyBlock properties;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private Mesh ringMesh, shardMesh, starMesh;
        private float elapsed;

        public static GuardHitVisual Spawn(GuardHitVisual prefab, Vector3 point, Vector3 normal)
        {
            if (prefab == null) return null;
            if (normal.sqrMagnitude < 0.0001f) normal = Vector3.forward;
            return Instantiate(prefab, point, Quaternion.FromToRotation(Vector3.forward, normal.normalized));
        }

        private void Start()
        {
            if (glowMaterial == null)
            {
                Destroy(gameObject);
                return;
            }
            EnsureMeshes();
            properties = new MaterialPropertyBlock();
            var random = new System.Random(184);
            float Next(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
            Color cream = new Color(1f, .94f, .65f);
            Color gold = new Color(1f, .57f, .12f);
            Color coral = new Color(1f, .23f, .14f);

            Add(ringMesh, Vector3.zero, .78f, 0f, .32f, cream, 0f, true);
            Add(ringMesh, new Vector3(0, 0, .15f), .55f, .035f, .36f, gold, 25f, true);
            Add(starMesh, Vector3.zero, .32f, 0f, .23f, cream, 60f, false);
            for (int i = 0; i < 12; i++)
            {
                float angle = (i + Next(-.25f, .25f)) * Mathf.PI * 2f / 12f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), Next(.15f, .65f));
                Add(shardMesh, dir * Next(.08f, .2f), Next(.13f, .26f),
                    Next(0f, .035f), Next(.22f, .38f), i % 3 == 0 ? cream : gold, 0f, false, dir * Next(.55f, .95f));
            }
            for (int i = 0; i < 7; i++)
            {
                float angle = Next(0f, Mathf.PI * 2f);
                Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), Next(.1f, .6f));
                Add(starMesh, dir * .13f, Next(.035f, .075f), Next(.02f, .07f),
                    Next(.26f, .4f), i % 2 == 0 ? gold : coral, Next(-180f, 180f), false, dir * Next(.4f, .75f));
            }
            Animate(0f);
        }

        private void Add(Mesh mesh, Vector3 origin, float size, float delay, float life,
            Color color, float spin, bool ring, Vector3 travel = default)
        {
            var go = new GameObject("Impact piece");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = origin;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = glowMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Quaternion rotation = mesh == shardMesh && travel.sqrMagnitude > 0f
                ? Quaternion.FromToRotation(Vector3.up, travel.normalized) : Quaternion.identity;
            pieces.Add(new Piece { transform = go.transform, renderer = renderer, origin = origin, direction = travel,
                rotation = rotation, size = size, delay = delay, life = life, color = color, spin = spin, ring = ring });
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            Animate(elapsed);
            if (elapsed >= duration) Destroy(gameObject);
        }

        private void Animate(float time)
        {
            foreach (var p in pieces)
            {
                float t = (time - p.delay) / p.life;
                bool visible = t >= 0f && t < 1f;
                p.renderer.enabled = visible;
                if (!visible) continue;
                t = Mathf.Clamp01(t);
                float spread = 1f - Mathf.Pow(1f - t, 3f);
                p.transform.localPosition = (p.origin + p.direction * spread) * effectSize;
                p.transform.localRotation = p.rotation * Quaternion.Euler(0f, 0f, p.spin * t);
                float scale = p.ring ? Mathf.Lerp(.08f, p.size, spread) :
                    p.size * Mathf.Sin(Mathf.PI * Mathf.Pow(t, .45f));
                p.transform.localScale = Vector3.one * Mathf.Max(.001f, scale * effectSize);
                Color tint = p.color;
                tint.a *= 1f - Mathf.SmoothStep(0f, 1f, t);
                p.renderer.GetPropertyBlock(properties);
                properties.SetColor(BaseColor, tint);
                p.renderer.SetPropertyBlock(properties);
            }
        }

        private static Mesh MakeMesh(string name, List<Vector3> vertices, List<int> triangles)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            var colors = new Color[vertices.Count];
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
            mesh.colors = colors;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void OnDestroy()
        {
            if (ringMesh != null) Destroy(ringMesh);
            if (shardMesh != null) Destroy(shardMesh);
            if (starMesh != null) Destroy(starMesh);
        }

        private void EnsureMeshes()
        {
            if (ringMesh != null) return;
            var v = new List<Vector3>();
            var f = new List<int>();
            const int segments = 48;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                v.Add(d * .78f);
                v.Add(d * (i % 4 == 0 ? 1.15f : 1f));
                int j = i * 2, k = ((i + 1) % segments) * 2;
                f.AddRange(new[] { j, k, j + 1, j + 1, k, k + 1 });
            }
            ringMesh = MakeMesh("Impact ring", v, f);
            v = new List<Vector3> { new Vector3(-.24f, 0, 0), new Vector3(0, .24f, 0),
                new Vector3(.24f, 0, 0), new Vector3(0, -.24f, 0), new Vector3(0, 1f, 0) };
            f = new List<int> { 0, 1, 2, 0, 2, 3, 0, 4, 1, 1, 4, 2 };
            shardMesh = MakeMesh("Impact shard", v, f);
            v = new List<Vector3> { Vector3.zero };
            f = new List<int>();
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * .5f + i * Mathf.PI / 5f;
                float r = i % 2 == 0 ? 1f : .4f;
                v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0));
                f.AddRange(new[] { 0, i + 1, (i + 1) % 10 + 1 });
            }
            starMesh = MakeMesh("Impact star", v, f);
        }
    }
}
