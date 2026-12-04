using System;
using UnityEngine;

[Serializable]
public class SFXHoldCue : SFXCue
{
    [Tooltip("Veces que vuelve a sonar mientras se mantiene pulsada la tarjeta, repartidas a lo largo de la pulsación: la última coincide con la selección. 0 = suena una sola vez, al empezar.")]
    [Min(0)] public int repeats;
    [Tooltip("Tono de la primera vez que suena (X) y de la última repetición (Y); las intermedias suben de forma pareja. Se multiplica por el tono aleatorio de 'Pitch Range'.")]
    public Vector2 pitchRamp = Vector2.one;

    public SFXHoldCue()
    {
    }

    public SFXHoldCue(float volume, float minInterval, int maxVoices, int repeats, float firstPitch, float lastPitch) : base(volume, minInterval, maxVoices)
    {
        this.repeats = repeats;
        pitchRamp = new Vector2(firstPitch, lastPitch);
    }

    public int RepeatsDue(float holdProgress)
    {
        if (repeats <= 0 || holdProgress <= 0f) return 0;
        return Mathf.Min(repeats, Mathf.FloorToInt(holdProgress * repeats));
    }

    public float PitchAt(int repeat)
    {
        if (repeats <= 0) return pitchRamp.x;
        return Mathf.Lerp(pitchRamp.x, pitchRamp.y, (float)repeat / repeats);
    }
}
