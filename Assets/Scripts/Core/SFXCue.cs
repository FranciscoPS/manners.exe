using System;
using UnityEngine;

[Serializable]
public class SFXCue
{
    [Tooltip("Variantes del sonido. En cada reproducción se elige una al azar, sin repetir la anterior.")]
    public AudioClip[] clips;
    [Tooltip("Volumen de este sonido. Se multiplica por el volumen de SFX de Opciones.")]
    [Range(0f, 1f)] public float volume = 1f;
    [Tooltip("Tono aleatorio entre X (mínimo) e Y (máximo) en cada reproducción. 1 = tono original.")]
    public Vector2 pitchRange = Vector2.one;
    [Tooltip("Segundos mínimos entre dos reproducciones. Lo que llegue antes se ignora, para que muchos impactos en el mismo instante no saturen la mezcla. 0 = sin límite.")]
    [Min(0f)] public float minInterval;
    [Tooltip("Copias de este sonido que pueden sonar a la vez. Al superarlo se corta la más antigua. 0 = sin límite.")]
    [Min(0)] public int maxVoices;

    public SFXCue()
    {
    }

    public SFXCue(float volume, float minInterval = 0f, int maxVoices = 0)
    {
        this.volume = volume;
        this.minInterval = minInterval;
        this.maxVoices = maxVoices;
    }

    public bool HasClips => clips != null && clips.Length > 0;
}
