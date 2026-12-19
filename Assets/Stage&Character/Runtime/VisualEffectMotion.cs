using UnityEngine;

namespace ShowArena
{
    // Visual-only animation for the effect prefabs.
    public sealed class VisualEffectMotion : MonoBehaviour
    {
        public Transform movingShape;
        public float duration = 0.55f;
        public float startScale = 0.65f;
        public float endScale = 1.15f;
        public float rotationDegrees = 0f;
        float elapsed;
        Quaternion initialRotation;
        Vector3 initialScale;
        Renderer[] shapes;
        Color[] tints;
        MaterialPropertyBlock properties;

        void OnEnable()
        {
            elapsed = 0f;
            if (movingShape == null) return;
            initialRotation = movingShape.localRotation;
            initialScale = movingShape.localScale;
            shapes = movingShape.GetComponentsInChildren<Renderer>(true);
            tints = new Color[shapes.Length];
            properties = new MaterialPropertyBlock();
            for (int i = 0; i < shapes.Length; i++)
            {
                var material = shapes[i].sharedMaterial;
                tints[i] = material != null && material.HasProperty("_BaseColor")
                    ? material.GetColor("_BaseColor") : Color.white;
            }
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(duration, 0.01f));
            if (movingShape != null)
            {
                movingShape.localScale = initialScale * Mathf.Lerp(startScale, endScale, 1f - (1f - t) * (1f - t));
                movingShape.localRotation = initialRotation * Quaternion.Euler(0f, rotationDegrees * t, 0f);
                movingShape.gameObject.SetActive(t < 0.95f);
                if (shapes != null)
                {
                    for (int i = 0; i < shapes.Length; i++)
                    {
                        Color tint = tints[i];
                        tint.a *= 1f - Mathf.SmoothStep(0f, 1f, t);
                        shapes[i].GetPropertyBlock(properties);
                        properties.SetColor("_BaseColor", tint);
                        shapes[i].SetPropertyBlock(properties);
                    }
                }
            }
            if (t >= 1f) gameObject.SetActive(false);
        }

        void OnDisable()
        {
            movingShape.localScale = initialScale;
            movingShape.localRotation = initialRotation;
        }
    }
}
