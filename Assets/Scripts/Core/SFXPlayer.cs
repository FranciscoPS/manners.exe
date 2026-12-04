using DG.Tweening;
using UnityEngine;

public sealed class SFXPlayer : MonoBehaviour
{
    private const string SFXVolumeKey = "SFXVolume";
    private const float DefaultSFXVolume = 0.8f;
    private const int DefaultVoiceCount = 20;

    private static SFXPlayer instance;
    private static bool isQuitting;

    private AudioSource[] sources;
    private SFXVoicePlanner planner;
    private float savedSFXVolume = DefaultSFXVolume;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        isQuitting = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        EnsureExists();
    }

    private static void EnsureExists()
    {
        if (isQuitting || instance != null || !Application.isPlaying) return;

        GameObject go = new GameObject("SFXPlayer");
        instance = go.AddComponent<SFXPlayer>();
        DontDestroyOnLoad(go);
    }

    public static SFXHandle Play(SFXCue cue)
    {
        return Play(cue, 1f);
    }

    public static SFXHandle Play(SFXCue cue, float pitchScale)
    {
        if (cue == null || !cue.HasClips) return default;

        EnsureExists();
        return instance != null ? instance.PlayCue(cue, pitchScale) : default;
    }

    public static void Stop(SFXHandle handle, float fadeSeconds = 0f)
    {
        if (instance != null) instance.StopVoice(handle, fadeSeconds);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        planner = new SFXVoicePlanner(SFXDatabase.Instance.voiceCount);
        sources = new AudioSource[planner.VoiceCount];
        for (int i = 0; i < sources.Length; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.priority = 128;
            sources[i] = source;
        }

        ReadSavedVolume();
        AudioSettingsMenu.AudioSettingsChanged += ReadSavedVolume;
    }

    private void OnDestroy()
    {
        AudioSettingsMenu.AudioSettingsChanged -= ReadSavedVolume;
        if (instance == this) instance = null;
    }

    private void OnApplicationQuit()
    {
        isQuitting = true;
    }

    private void ReadSavedVolume()
    {
        savedSFXVolume = PlayerPrefs.GetFloat(SFXVolumeKey, DefaultSFXVolume);
    }

    private float SFXVolume => MusicManager.Instance != null ? MusicManager.Instance.GetSFXVolume() : savedSFXVolume;

    private SFXHandle PlayCue(SFXCue cue, float pitchScale)
    {
        if (!planner.TryStart(cue, Time.unscaledTime, pitchScale, out int voice, out int clip, out float pitch)) return default;

        AudioSource source = sources[voice];
        source.DOKill();
        source.Stop();
        source.clip = cue.clips[clip];
        source.pitch = pitch;
        source.volume = cue.volume * SFXVolume;
        source.Play();
        return new SFXHandle(voice, planner.Generation(voice));
    }

    private void StopVoice(SFXHandle handle, float fadeSeconds)
    {
        if (!planner.Stop(handle.Voice, handle.Generation, Time.unscaledTime, fadeSeconds)) return;

        AudioSource source = sources[handle.Voice];
        source.DOKill();
        if (fadeSeconds <= 0f || !source.isPlaying)
        {
            source.Stop();
            return;
        }

        source.DOFade(0f, fadeSeconds).SetUpdate(true).OnComplete(source.Stop);
    }
}

public readonly struct SFXHandle
{
    public int Voice { get; }
    public int Generation { get; }

    public SFXHandle(int voice, int generation)
    {
        Voice = voice;
        Generation = generation;
    }
}
