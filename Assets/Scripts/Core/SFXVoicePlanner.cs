using System.Collections.Generic;
using UnityEngine;

public sealed class SFXVoicePlanner
{
    private const float MinPitch = 0.1f;

    private readonly SFXCue[] owners;
    private readonly float[] startTimes;
    private readonly float[] endTimes;
    private readonly int[] generations;
    private readonly Dictionary<SFXCue, int> lastClips = new Dictionary<SFXCue, int>();
    private readonly Dictionary<SFXCue, float> lastStarts = new Dictionary<SFXCue, float>();

    public SFXVoicePlanner(int voiceCount)
    {
        int count = Mathf.Max(1, voiceCount);
        owners = new SFXCue[count];
        startTimes = new float[count];
        endTimes = new float[count];
        generations = new int[count];
    }

    public int VoiceCount => owners.Length;

    public int Generation(int voice) => generations[voice];

    public bool TryStart(SFXCue cue, float now, out int voice, out int clip, out float pitch)
    {
        return TryStart(cue, now, 1f, out voice, out clip, out pitch);
    }

    public bool TryStart(SFXCue cue, float now, float pitchScale, out int voice, out int clip, out float pitch)
    {
        voice = -1;
        clip = -1;
        pitch = 1f;

        if (cue == null || !cue.HasClips || !IntervalElapsed(cue, now)) return false;

        clip = PickClip(cue);
        AudioClip audioClip = cue.clips[clip];
        if (audioClip == null) return false;

        pitch = PickPitch(cue, pitchScale);
        voice = PickVoice(cue, now);

        owners[voice] = cue;
        startTimes[voice] = now;
        endTimes[voice] = now + audioClip.length / pitch;
        generations[voice]++;
        lastClips[cue] = clip;
        lastStarts[cue] = now;
        return true;
    }

    public bool Stop(int voice, int generation, float now, float fadeSeconds)
    {
        if (voice < 0 || voice >= generations.Length || generation <= 0 || generations[voice] != generation) return false;

        endTimes[voice] = Mathf.Min(endTimes[voice], now + Mathf.Max(0f, fadeSeconds));
        return true;
    }

    public int ActiveVoices(SFXCue cue, float now)
    {
        int count = 0;
        for (int i = 0; i < owners.Length; i++)
            if (owners[i] == cue && endTimes[i] > now) count++;
        return count;
    }

    private bool IntervalElapsed(SFXCue cue, float now)
    {
        return cue.minInterval <= 0f || !lastStarts.TryGetValue(cue, out float last) || now - last >= cue.minInterval;
    }

    private int PickClip(SFXCue cue)
    {
        int count = cue.clips.Length;
        if (count == 1) return 0;

        int index = Random.Range(0, count);
        if (lastClips.TryGetValue(cue, out int last) && index == last)
            index = (index + Random.Range(1, count)) % count;
        return index;
    }

    private static float PickPitch(SFXCue cue, float pitchScale)
    {
        float min = Mathf.Min(cue.pitchRange.x, cue.pitchRange.y);
        float max = Mathf.Max(cue.pitchRange.x, cue.pitchRange.y);
        return Mathf.Max(MinPitch, Random.Range(min, max) * pitchScale);
    }

    private int PickVoice(SFXCue cue, float now)
    {
        if (cue.maxVoices > 0 && ActiveVoices(cue, now) >= cue.maxVoices)
            return OldestVoice(cue, now);

        int oldest = 0;
        for (int i = 0; i < owners.Length; i++)
        {
            if (endTimes[i] <= now) return i;
            if (startTimes[i] < startTimes[oldest]) oldest = i;
        }

        return oldest;
    }

    private int OldestVoice(SFXCue cue, float now)
    {
        int oldest = -1;
        for (int i = 0; i < owners.Length; i++)
        {
            if (owners[i] != cue || endTimes[i] <= now) continue;
            if (oldest < 0 || startTimes[i] < startTimes[oldest]) oldest = i;
        }

        return oldest;
    }
}
