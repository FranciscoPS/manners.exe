using System;
using UnityEngine;

[Serializable]
public class SlowTint
{
    [Tooltip("Color del enemigo según cuánto se frena: a la izquierda, a velocidad normal; a la derecha, detenido del todo. El alfa es la fuerza del tinte: 0 conserva su color y 1 lo pinta entero del color del degradado.")]
    public Gradient color = DefaultColor();
    [Tooltip("Segundos que tarda el tinte en aparecer cuando el enemigo empieza a frenarse y en desaparecer cuando deja de estarlo.")]
    [Min(0f)] public float fadeSeconds = 0.25f;

    public Color Evaluate(float slowStrength, float presence)
    {
        Color tint = color != null ? color.Evaluate(Mathf.Clamp01(slowStrength)) : Color.clear;
        tint.a *= Mathf.Clamp01(presence);
        return tint;
    }

    public float StepPresence(float presence, bool slowed, float deltaTime)
    {
        float target = slowed ? 1f : 0f;
        return fadeSeconds > 0f ? Mathf.MoveTowards(presence, target, deltaTime / fadeSeconds) : target;
    }

    private static Gradient DefaultColor()
    {
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(new Color(0.55f, 0.85f, 1f), 0f), new GradientColorKey(new Color(0.3f, 0.6f, 1f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.7f, 0.4f), new GradientAlphaKey(0.9f, 1f) });
        return gradient;
    }
}
