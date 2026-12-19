using System.Collections.Generic;
using UnityEngine;

namespace ShowArena
{
    // Visual-only shield contact. Local +Z points away from the contacted surface.
    public sealed class GuardHitVisual : MonoBehaviour
    {
        [SerializeField] private Material glowMaterial;
        [SerializeField, Min(.1f)] private float duration = .72f;
        [SerializeField, Min(.1f)] private float effectSize = 1.25f;

        private static Material sharedMaterial;
        private static Mesh fieldMesh, haloMesh, arcMesh, shardMesh, flashMesh;
        private static readonly int Tint = Shader.PropertyToID("_Tint");
        private MaterialPropertyBlock properties;
        private MeshRenderer field, halo, arcs, shards, flash;
        private Camera view;
        private float elapsed;

        public static GuardHitVisual Spawn(GuardHitVisual prefab, Vector3 point, Vector3 normal)
        {
            if (prefab == null) return null;
            if (normal.sqrMagnitude < .0001f) normal = Vector3.forward;
            return Instantiate(prefab, point, Quaternion.FromToRotation(Vector3.forward, normal.normalized));
        }

        private void Awake()
        {
            EnsureArtwork();
            if (sharedMaterial == null) sharedMaterial = glowMaterial;
            if (sharedMaterial == null) return;
            properties = new MaterialPropertyBlock();
            field = Layer("Hexagonal field", fieldMesh, 1);
            halo = Layer("Expanding halos", haloMesh, 2);
            arcs = Layer("Electric arcs", arcMesh, 3);
            shards = Layer("Prismatic fragments", shardMesh, 4);
            flash = Layer("Contact flash", flashMesh, 5);
            field.transform.localPosition = Vector3.forward * .025f;
            halo.transform.localPosition = Vector3.forward * .045f;
            arcs.transform.localPosition = Vector3.forward * .06f;
            shards.transform.localPosition = Vector3.forward * .08f;
        }

        private MeshRenderer Layer(string label, Mesh mesh, int order)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = sharedMaterial;
            r.sortingOrder = order;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        private void OnEnable()
        {
            elapsed = 0;
            Draw();
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            Draw();
            if (elapsed >= duration) Destroy(gameObject);
        }

        private void LateUpdate()
        {
            if (flash == null) return;
            if (view == null) view = Camera.main;
            if (view != null) flash.transform.rotation = view.transform.rotation;
            flash.transform.position = transform.position + transform.forward * .16f;
        }

        private static float Fade(float a, float b, float t) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));

        private void Draw()
        {
            if (properties == null) return;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(.1f, duration));
            float spread = 1f - Mathf.Pow(1f - t, 3f);
            float size = Mathf.Max(.1f, effectSize);
            Set(field, size * Mathf.Lerp(.65f, 1.18f, spread), 1f - Fade(.28f, .92f, t));
            Set(halo, size * Mathf.Lerp(.45f, 1.65f, spread), 1f - Fade(.35f, 1f, t));
            Set(arcs, size * Mathf.Lerp(.65f, 1.32f, spread), 1f - Fade(.18f, .72f, t));
            Set(shards, size * Mathf.Lerp(.60f, 1.62f, spread), 1f - Fade(.42f, 1f, t));
            Set(flash, size * Mathf.Lerp(.72f, 1.42f, Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 3f))),
                1f - Fade(.04f, .39f, t));
            if (halo != null) halo.transform.localRotation = Quaternion.Euler(0, 0, t * 20f);
            if (shards != null) shards.transform.localRotation = Quaternion.Euler(0, 0, -t * 12f);
        }

        private void Set(MeshRenderer r, float scale, float alpha)
        {
            if (r == null) return;
            r.enabled = alpha > .002f;
            r.transform.localScale = Vector3.one * scale;
            properties.SetColor(Tint, new Color(1, 1, 1, alpha));
            r.SetPropertyBlock(properties);
        }

        private sealed class Art
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Color> colors = new List<Color>();
            private readonly List<int> triangles = new List<int>();

            public void Tri(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
            {
                int i = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                colors.Add(ca); colors.Add(cb); colors.Add(cc);
                triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
            }

            public void Line(Vector3 a, Vector3 b, float width, Color color)
            {
                Vector3 side = Vector3.Cross(Vector3.forward, b - a).normalized * width * .5f;
                Tri(a - side, b - side, a + side, color, color, color);
                Tri(a + side, b - side, b + side, color, color, color);
            }

            public void Ring(float radius, float width, float z, float start, float end, Color color)
            {
                const int steps = 48;
                for (int i = 0; i < steps; i++)
                {
                    float a = Mathf.Lerp(start, end, i / (float)steps);
                    float b = Mathf.Lerp(start, end, (i + 1f) / steps);
                    Line(Point(a, radius, z), Point(b, radius, z), width, color);
                }
            }

            public void Star(Vector3 center, int points, float outer, float inner, Color middle, Color edge)
            {
                for (int i = 0; i < points * 2; i++)
                {
                    float a = i * Mathf.PI / points;
                    float b = (i + 1) * Mathf.PI / points;
                    Vector3 p = center + Point(a, i % 2 == 0 ? outer : inner, 0);
                    Vector3 q = center + Point(b, i % 2 == 0 ? inner : outer, 0);
                    Tri(center, p, q, middle, edge, edge);
                }
            }

            public Mesh Finish(string label)
            {
                var mesh = new Mesh { name = label, hideFlags = HideFlags.DontSave };
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        private static Vector3 Point(float a, float r, float z) =>
            new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);

        private static Vector3 Dome(float x, float y)
        {
            float r2 = x * x + y * y;
            return new Vector3(x, y, .42f * Mathf.Sqrt(Mathf.Max(0, 1f - r2)));
        }

        private static readonly Color Ice = new Color(.63f, .98f, 1f, 1f);
        private static readonly Color Cyan = new Color(.06f, .78f, 1f, .95f);
        private static readonly Color Violet = new Color(.58f, .30f, 1f, .85f);
        private static readonly Color Gold = new Color(1f, .75f, .22f, 1f);
        private static readonly Color White = Color.white;

        private static void EnsureArtwork()
        {
            if (fieldMesh != null) return;
            var shader = Resources.Load<Shader>("GuardHitUnlit");
            if (shader != null) sharedMaterial = new Material(shader) { hideFlags = HideFlags.DontSave };

            var field = new Art();
            const float hex = .17f;
            for (int row = -4; row <= 4; row++)
            for (int col = -4; col <= 4; col++)
            {
                float x = hex * 1.5f * col;
                float y = hex * Mathf.Sqrt(3f) * (row + col * .5f);
                float distance = Mathf.Sqrt(x * x + y * y);
                if (distance > .78f) continue;
                Color c = Color.Lerp(Ice, Violet, Mathf.Clamp01(distance));
                c.a = .8f;
                Vector3 center = Dome(x, y);
                for (int k = 0; k < 6; k++)
                {
                    float a = k * Mathf.PI / 3f, b = (k + 1) * Mathf.PI / 3f;
                    Vector3 p = Dome(x + hex * Mathf.Cos(a), y + hex * Mathf.Sin(a));
                    Vector3 q = Dome(x + hex * Mathf.Cos(b), y + hex * Mathf.Sin(b));
                    Color fill = c; fill.a = .075f;
                    field.Tri(center, p, q, fill, fill, fill);
                    field.Line(p, q, .018f, c);
                }
            }
            fieldMesh = field.Finish("Shield hexes");

            var rings = new Art();
            rings.Ring(.94f, .047f, .02f, 0, Mathf.PI * 2, Cyan);
            rings.Ring(.88f, .013f, .03f, 0, Mathf.PI * 2, Ice);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                rings.Ring(1.08f, .038f, 0, a + .07f, a + .55f, i % 2 == 0 ? Gold : Violet);
                rings.Ring(1.18f, .014f, 0, a + .18f, a + .42f, Ice);
            }
            haloMesh = rings.Finish("Shield rings");

            var random = new System.Random(431);
            var electric = new Art();
            var fragments = new Art();
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f;
                Vector3 p = Point(a, .35f, .27f);
                for (int k = 1; k <= 4; k++)
                {
                    float bend = a + (float)(random.NextDouble() - .5) * .30f;
                    Vector3 q = Point(bend, .35f + k * .19f, .27f - k * .05f);
                    electric.Line(p, q, .055f, Violet);
                    electric.Line(p, q, .019f, Ice);
                    p = q;
                }
            }
            for (int i = 0; i < 30; i++)
            {
                float a = i * Mathf.PI * 2f / 30f + (float)random.NextDouble() * .12f;
                float r = 1.03f + (float)random.NextDouble() * .48f;
                Vector3 c = Point(a, r, .04f + (float)random.NextDouble() * .3f);
                Vector3 d = Point(a, .12f + (float)random.NextDouble() * .22f, 0);
                Vector3 w = Point(a + Mathf.PI / 2f, .035f + (float)random.NextDouble() * .055f, 0);
                Color col = i % 3 == 0 ? Gold : i % 2 == 0 ? Ice : Violet;
                fragments.Tri(c + d, c + w, c, col, col, White);
                fragments.Tri(c + w, c - d * .55f, c, col, col, White);
                fragments.Tri(c - d * .55f, c - w, c, col, col, White);
                fragments.Tri(c - w, c + d, c, col, col, White);
            }
            arcMesh = electric.Finish("Shield lightning");
            shardMesh = fragments.Finish("Shield fragments");

            var flash = new Art();
            Color clear = Cyan; clear.a = 0;
            flash.Star(Vector3.zero, 12, .88f, .30f, White, clear);
            flash.Star(Vector3.zero, 8, .52f, .19f, White, Ice);
            flash.Ring(.23f, .035f, .01f, 0, Mathf.PI * 2f, Gold);
            flashMesh = flash.Finish("Shield flash");
        }
    }
}
