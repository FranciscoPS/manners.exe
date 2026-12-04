using System.Reflection;
using NUnit.Framework;

public class OvertimeAlertTests
{
    private const float AlarmDuration = 4f;
    private const float VisualAlertDuration = 2.5f;
    private const float FadeIn = 0.4f;
    private const float FadeOut = 0.7f;
    private const float TargetVolume = 0.9f;
    private const float Tolerance = 0.0001f;

    [Test]
    public void AlarmKeepsFullVolumeAfterTheVisualAlertEndsUntilItsOwnFadeOut()
    {
        float whenVisualAlertEnds = VolumeAt(VisualAlertDuration);
        float whenFadeOutStarts = VolumeAt(AlarmDuration - FadeOut);

        Assert.That(whenVisualAlertEnds, Is.EqualTo(TargetVolume).Within(Tolerance));
        Assert.That(whenFadeOutStarts, Is.EqualTo(TargetVolume).Within(Tolerance));
    }

    [Test]
    public void AlarmFadesInFromSilenceAndEndsSilentAtItsOwnDuration()
    {
        float start = VolumeAt(0f);
        float halfwayIn = VolumeAt(FadeIn / 2f);
        float halfwayOut = VolumeAt(AlarmDuration - FadeOut / 2f);
        float end = VolumeAt(AlarmDuration);

        Assert.That(start, Is.EqualTo(0f).Within(Tolerance));
        Assert.That(halfwayIn, Is.EqualTo(TargetVolume / 2f).Within(Tolerance));
        Assert.That(halfwayOut, Is.EqualTo(TargetVolume / 2f).Within(Tolerance));
        Assert.That(end, Is.EqualTo(0f).Within(Tolerance));
    }

    private static float VolumeAt(float elapsed)
    {
        MethodInfo method = typeof(OvertimeAlert).GetMethod("AudioVolumeAt", BindingFlags.Static | BindingFlags.NonPublic);
        return (float)method.Invoke(null, new object[] { elapsed, AlarmDuration, FadeIn, FadeOut, TargetVolume });
    }
}
