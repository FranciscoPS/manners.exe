using UnityEngine;

[CreateAssetMenu(fileName = "SFXDatabase", menuName = "Game/SFX Database")]
public class SFXDatabase : ScriptableObject
{
    [Header("Interfaz")]
    [Tooltip("Al pasar el cursor por encima de un botón.")]
    public SFXCue hoverSFX = new SFXCue(0.25f, 0.04f, 2);
    [Tooltip("Al hacer clic en un botón.")]
    public SFXCue clickSFX = new SFXCue(0.8f, 0.05f, 2);

    [Header("Mejoras")]
    [Tooltip("Mientras se mantiene pulsada una tarjeta de mejora al subir de nivel o en la tienda: suena al empezar y vuelve a sonar las veces de 'Repeats', con el tono de 'Pitch Ramp'. Si se suelta antes de completarla se corta; al completarla termina de sonar.")]
    public SFXHoldCue holdUpgradeSFX = new SFXHoldCue(0.8f, 0f, 4, 3, 1f, 1.3f);
    [Tooltip("Mientras se mantiene pulsada la tarjeta del objeto de un cofre: suena al empezar y vuelve a sonar las veces de 'Repeats', con el tono de 'Pitch Ramp'. Si se suelta antes de completarla se corta; al completarla termina de sonar.")]
    public SFXHoldCue holdChestUpgradeSFX = new SFXHoldCue(0.7f, 0f, 1, 0, 1f, 1f);
    [Tooltip("Al completar la selección de una mejora al subir de nivel o en la tienda.")]
    public SFXCue completeUpgradeSFX = new SFXCue(0.8f, 0.05f, 3);
    [Tooltip("Al completar la selección del objeto de un cofre.")]
    public SFXCue completeChestUpgradeSFX = new SFXCue(0.8f, 0.05f, 2);
    [Tooltip("Segundos del fundido con el que se corta el sonido de mantener pulsada una tarjeta cuando se suelta antes de completarla.")]
    [Min(0f)] public float holdSFXFadeOut = 0.12f;
    public AudioClip levelUpSFX;

    [Header("Jugador")]
    [Tooltip("Pasos del robot mientras camina.")]
    public SFXCue playerMoveSFX = new SFXCue(0.35f, 0f, 3);
    [Tooltip("Segundos entre pasos a velocidad base. Con mejoras de velocidad los pasos se aceleran en la misma proporción.")]
    [Range(0.1f, 1f)] public float moveSoundInterval = 0.3f;
    [Tooltip("Cuando el robot recibe daño.")]
    public SFXCue playerDamageSFX = new SFXCue(1f, 0.15f, 2);
    [Tooltip("Cuando el robot muere y se pierde la partida.")]
    public SFXCue playerDeathSFX = new SFXCue(1f, 0f, 1);

    [Header("Combate")]
    [Tooltip("En cada ráfaga del disparo automático: una vez por ráfaga, aunque salgan varias balas.")]
    public SFXCue shootSFX = new SFXCue(0.3f, 0.05f, 4);
    [Tooltip("Cuando una bala impacta a un enemigo.")]
    public SFXCue enemyHitSFX = new SFXCue(0.3f, 0.05f, 3);
    [Tooltip("Cuando un enemigo muere y explota.")]
    public SFXCue enemyDeathSFX = new SFXCue(0.4f, 0.06f, 5);
    [Tooltip("Cuando se destruye un edificio.")]
    public SFXCue buildingDestroySFX = new SFXCue(0.6f, 0.1f, 3);

    [Header("Recolectables")]
    [Tooltip("Al recoger una moneda.")]
    public SFXCue coinCollectSFX = new SFXCue(0.85f, 0.05f, 4);
    public AudioClip expOrbCollectSFX;
    public AudioClip diamondCollectSFX;
    [Range(0f, 1f)] public float collectibleVolume = 0.6f;

    [Header("Overtime")]
    [Tooltip("Audio que suena al entrar en OVERTIME. Se reproduce solo unos segundos con fade in/out.")]
    public AudioClip overtimeAlertSFX;
    [Range(0f, 1f)] public float overtimeAlertVolume = 0.9f;

    [Header("Reproducción")]
    [Tooltip("Fuentes de audio que reparte el reproductor de SFX. Si todas están sonando, la más antigua se corta para dar paso al sonido nuevo. Se lee al iniciar el juego.")]
    [Range(8, 32)] public int voiceCount = 20;

    private static SFXDatabase instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
    }

    public static SFXDatabase Instance
    {
        get
        {
            if (instance == null)
            {
                instance = Resources.Load<SFXDatabase>("SFXDatabase_Production");

                if (instance == null)
                {
                    instance = CreateInstance<SFXDatabase>();
                    Debug.LogWarning("[SFXDatabase] No se encontró 'Resources/SFXDatabase_Production'. Los SFX no sonarán hasta que exista ese asset.");
                }
            }

            return instance;
        }
    }
}
