using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class HitColorFlash : MonoBehaviour
{
    private static readonly int FlashColor = Shader.PropertyToID("_HitFlashColor");
    private static readonly int FlashAmount = Shader.PropertyToID("_HitFlashAmount");
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorProperty = Shader.PropertyToID("_Color");

    private sealed class Slot
    {
        public Renderer Renderer;
        public int Index;
        public int ColorProperty;
        public bool SupportsFlash;
        public readonly MaterialPropertyBlock Original = new MaterialPropertyBlock();
        public readonly MaterialPropertyBlock Working = new MaterialPropertyBlock();
    }

    private readonly List<Slot> slots = new List<Slot>();
    private bool initialized;
    private bool flashing;
    private float endTime;

    private void Initialize()
    {
        if (initialized) return;
        initialized = true;
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
        {
            if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer)) continue;
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null) continue;
                bool supportsFlash = material.HasProperty(FlashColor) && material.HasProperty(FlashAmount);
                int colorProperty = material.HasProperty(BaseColor) ? BaseColor :
                    material.HasProperty(ColorProperty) ? ColorProperty : -1;
                if (!supportsFlash && colorProperty == -1) continue;
                slots.Add(new Slot { Renderer = renderer, Index = i, ColorProperty = colorProperty,
                    SupportsFlash = supportsFlash });
            }
        }
    }

    public void Flash(Color color, float duration)
    {
        if (duration <= 0f || !isActiveAndEnabled) return;
        Initialize();
        if (!flashing)
        {
            foreach (Slot slot in slots)
            {
                if (slot.Renderer == null) continue;
                slot.Original.Clear();
                slot.Renderer.GetPropertyBlock(slot.Original, slot.Index);
                // Per-material blocks take precedence over renderer-wide blocks.
                slot.Working.Clear();
                if (slot.Original.isEmpty) slot.Renderer.GetPropertyBlock(slot.Working);
                else slot.Renderer.GetPropertyBlock(slot.Working, slot.Index);
            }
            flashing = true;
        }

        Color visibleColor = new Color(color.r, color.g, color.b, 1f);
        foreach (Slot slot in slots)
        {
            if (slot.Renderer == null) continue;
            if (slot.SupportsFlash)
            {
                slot.Working.SetColor(FlashColor, visibleColor);
                slot.Working.SetFloat(FlashAmount, 1f);
            }
            else
            {
                // Shaders without flash properties can still display a tint.
                slot.Working.SetColor(slot.ColorProperty, visibleColor);
            }
            slot.Renderer.SetPropertyBlock(slot.Working, slot.Index);
        }
        endTime = Time.time + duration;
    }

    private void Update()
    {
        if (flashing && Time.time >= endTime) Restore();
    }

    private void OnDisable() => Restore();

    private void Restore()
    {
        if (!flashing) return;
        foreach (Slot slot in slots)
        {
            if (slot.Renderer != null)
                slot.Renderer.SetPropertyBlock(slot.Original.isEmpty ? null : slot.Original, slot.Index);
        }
        flashing = false;
    }
}
