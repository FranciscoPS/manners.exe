using UnityEngine;

public sealed class RendererTint
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int OverlayColorId = Shader.PropertyToID("_OverlayColor");
    private static MaterialPropertyBlock block;

    private readonly Renderer[] renderers;
    private readonly int[] firstSlot;
    private readonly Color[] originals;
    private readonly bool[] hasBaseColor;
    private readonly bool[] hasColor;
    private readonly bool[] hasOverlay;
    private bool overridden;

    public RendererTint(Renderer[] targets)
    {
        renderers = targets ?? new Renderer[0];
        firstSlot = new int[renderers.Length + 1];

        int slots = 0;
        for (int i = 0; i < renderers.Length; i++)
        {
            firstSlot[i] = slots;
            if (renderers[i] != null) slots += renderers[i].sharedMaterials.Length;
        }
        firstSlot[renderers.Length] = slots;

        originals = new Color[slots];
        hasBaseColor = new bool[slots];
        hasColor = new bool[slots];
        hasOverlay = new bool[slots];

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;

            Material[] materials = renderers[i].sharedMaterials;
            for (int m = 0; m < materials.Length; m++)
            {
                Material material = materials[m];
                if (material == null) continue;

                int slot = firstSlot[i] + m;
                hasBaseColor[slot] = material.HasProperty(BaseColorId);
                hasColor[slot] = material.HasProperty(ColorId);
                hasOverlay[slot] = material.HasProperty(OverlayColorId);
                originals[slot] = hasBaseColor[slot] ? material.GetColor(BaseColorId)
                    : hasColor[slot] ? material.GetColor(ColorId)
                    : Color.white;
            }
        }
    }

    public bool IsEmpty => originals.Length == 0;

    public static Color Compose(Color original, Color tint, Color flash, float flashAmount)
    {
        Color rest = Color.Lerp(original, new Color(tint.r, tint.g, tint.b, original.a), Mathf.Clamp01(tint.a));
        return flashAmount > 0f ? Color.Lerp(rest, flash, flashAmount) : rest;
    }

    public static Color Overlay(Color tint, float flashAmount)
    {
        return new Color(tint.r, tint.g, tint.b, Mathf.Clamp01(tint.a) * (1f - Mathf.Clamp01(flashAmount)));
    }

    public void Apply(Color tint)
    {
        Apply(tint, Color.clear, 0f);
    }

    public void Apply(Color tint, Color flash, float flashAmount)
    {
        bool tinted = tint.a > 0f;
        bool flashing = flashAmount > 0f;
        if (!tinted && !flashing)
        {
            Clear();
            return;
        }

        if (block == null) block = new MaterialPropertyBlock();

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer target = renderers[i];
            if (target == null) continue;

            for (int slot = firstSlot[i]; slot < firstSlot[i + 1]; slot++)
            {
                block.Clear();
                if (hasOverlay[slot])
                {
                    if (flashing) SetBaseColor(slot, Color.Lerp(originals[slot], flash, flashAmount));
                    if (tinted) block.SetColor(OverlayColorId, Overlay(tint, flashAmount));
                }
                else
                {
                    SetBaseColor(slot, Compose(originals[slot], tint, flash, flashAmount));
                }

                target.SetPropertyBlock(block.isEmpty ? null : block, slot - firstSlot[i]);
            }
        }

        overridden = true;
    }

    private void SetBaseColor(int slot, Color color)
    {
        if (hasBaseColor[slot]) block.SetColor(BaseColorId, color);
        if (hasColor[slot]) block.SetColor(ColorId, color);
    }

    public void Clear()
    {
        if (!overridden) return;

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer target = renderers[i];
            if (target == null) continue;

            for (int slot = firstSlot[i]; slot < firstSlot[i + 1]; slot++)
                target.SetPropertyBlock(null, slot - firstSlot[i]);
        }

        overridden = false;
    }
}
