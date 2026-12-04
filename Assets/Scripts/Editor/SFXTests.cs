using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

public class SFXTests
{
    private const string ProductionDatabasePath = "Assets/Configurations/Production/Resources/SFXDatabase_Production.asset";
    private const string ProductionChestConfigPath = "Assets/Configurations/Production/Resources/ChestOpeningConfig_Production.asset";
    private const string SandboxChestConfigPath = "Assets/Configurations/Sandbox/ChestOpeningConfig_Sandbox.asset";
    private static readonly string[] OverrideFolders = { "Assets/Configurations/Production/Overrides", "Assets/Configurations/Sandbox/Overrides" };

    private readonly List<Object> ownedObjects = new List<Object>();
    private Random.State randomState;

    [SetUp]
    public void SetUp()
    {
        randomState = Random.state;
        Random.InitState(5);
    }

    [TearDown]
    public void TearDown()
    {
        Random.state = randomState;
        foreach (Object owned in ownedObjects)
            Object.DestroyImmediate(owned);
        ownedObjects.Clear();
    }

    [Test]
    public void ConsecutivePlaysNeverRepeatTheSameVariant()
    {
        SFXVoicePlanner planner = new SFXVoicePlanner(4);
        SFXCue cue = Cue(0.1f, 0.1f, 0.1f);
        int previous = -1;

        for (int i = 0; i < 200; i++)
        {
            Assert.IsTrue(planner.TryStart(cue, i, out _, out int clip, out _));

            Assert.AreNotEqual(previous, clip);
            previous = clip;
        }
    }

    [Test]
    public void PlaysInsideTheMinimumIntervalAreIgnored()
    {
        SFXVoicePlanner planner = new SFXVoicePlanner(4);
        SFXCue cue = Cue(0.5f);
        cue.minInterval = 0.1f;

        bool first = planner.TryStart(cue, 0f, out _, out _, out _);
        bool tooSoon = planner.TryStart(cue, 0.05f, out _, out _, out _);
        bool afterInterval = planner.TryStart(cue, 0.1f, out _, out _, out _);

        Assert.IsTrue(first);
        Assert.IsFalse(tooSoon);
        Assert.IsTrue(afterInterval);
    }

    [Test]
    public void ReachingMaxVoicesReusesTheOldestVoiceOfThatCue()
    {
        SFXVoicePlanner planner = new SFXVoicePlanner(8);
        SFXCue cue = Cue(1f, 1f);
        cue.maxVoices = 2;
        planner.TryStart(cue, 0f, out int oldest, out _, out _);
        planner.TryStart(cue, 0.1f, out int newer, out _, out _);

        planner.TryStart(cue, 0.2f, out int third, out _, out _);

        Assert.AreNotEqual(oldest, newer);
        Assert.AreEqual(oldest, third);
        Assert.AreEqual(2, planner.ActiveVoices(cue, 0.2f));
    }

    [Test]
    public void FullPoolReplacesTheOldestVoice()
    {
        SFXVoicePlanner planner = new SFXVoicePlanner(2);
        SFXCue first = Cue(1f);
        SFXCue second = Cue(1f);
        SFXCue third = Cue(1f);
        planner.TryStart(first, 0f, out int firstVoice, out _, out _);
        planner.TryStart(second, 0.1f, out _, out _, out _);

        planner.TryStart(third, 0.2f, out int thirdVoice, out _, out _);

        Assert.AreEqual(firstVoice, thirdVoice);
        Assert.AreEqual(0, planner.ActiveVoices(first, 0.2f));
        Assert.AreEqual(1, planner.ActiveVoices(second, 0.2f));
    }

    [Test]
    public void FinishedVoicesAreFreeAgain()
    {
        SFXVoicePlanner planner = new SFXVoicePlanner(1);
        SFXCue cue = Cue(0.5f);
        planner.TryStart(cue, 0f, out _, out _, out _);

        int whilePlaying = planner.ActiveVoices(cue, 0.4f);
        int afterClipEnds = planner.ActiveVoices(cue, 0.6f);

        Assert.AreEqual(1, whilePlaying);
        Assert.AreEqual(0, afterClipEnds);
    }

    [Test]
    public void StoppingAVoiceFreesItWhenItsFadeEnds()
    {
        SFXVoicePlanner planner = new SFXVoicePlanner(1);
        SFXCue cue = Cue(1f);
        planner.TryStart(cue, 0f, out int voice, out _, out _);

        bool stopped = planner.Stop(voice, planner.Generation(voice), 0.2f, 0.1f);

        Assert.IsTrue(stopped);
        Assert.AreEqual(1, planner.ActiveVoices(cue, 0.25f));
        Assert.AreEqual(0, planner.ActiveVoices(cue, 0.31f));
    }

    [Test]
    public void AnOldHandleCannotStopTheSoundThatReusedItsVoice()
    {
        SFXVoicePlanner planner = new SFXVoicePlanner(1);
        SFXCue held = Cue(1f);
        SFXCue replacement = Cue(1f);
        planner.TryStart(held, 0f, out int voice, out _, out _);
        int oldGeneration = planner.Generation(voice);
        planner.TryStart(replacement, 0.1f, out _, out _, out _);

        bool stoppedWithOldHandle = planner.Stop(voice, oldGeneration, 0.2f, 0f);

        Assert.IsFalse(stoppedWithOldHandle);
        Assert.AreEqual(1, planner.ActiveVoices(replacement, 0.2f));
    }

    [Test]
    public void PitchStaysInsideTheConfiguredRange()
    {
        SFXVoicePlanner planner = new SFXVoicePlanner(4);
        SFXCue cue = Cue(0.1f, 0.1f);
        cue.pitchRange = new Vector2(0.9f, 1.1f);

        for (int i = 0; i < 100; i++)
        {
            planner.TryStart(cue, i, out _, out _, out float pitch);

            Assert.That(pitch, Is.InRange(0.9f, 1.1f));
        }
    }

    [Test]
    public void PitchScaleMultipliesTheCuePitchAndShortensTheVoice()
    {
        SFXVoicePlanner planner = new SFXVoicePlanner(2);
        SFXCue cue = Cue(1.3f);

        planner.TryStart(cue, 0f, 1.3f, out _, out _, out float pitch);

        Assert.AreEqual(1.3f, pitch, 0.0001f);
        Assert.AreEqual(1, planner.ActiveVoices(cue, 0.99f));
        Assert.AreEqual(0, planner.ActiveVoices(cue, 1.01f));
    }

    [Test]
    public void HoldRepeatsAreSpreadAcrossTheHoldAndTheLastOneLandsOnTheSelection()
    {
        SFXHoldCue hold = new SFXHoldCue(1f, 0f, 0, 3, 1f, 1.3f);

        int[] due = { hold.RepeatsDue(0f), hold.RepeatsDue(0.3f), hold.RepeatsDue(0.34f), hold.RepeatsDue(0.67f), hold.RepeatsDue(1f), hold.RepeatsDue(1.5f) };

        CollectionAssert.AreEqual(new[] { 0, 0, 1, 2, 3, 3 }, due);
    }

    [Test]
    public void HoldPitchRisesEvenlyFromTheFirstPlayToTheLastRepeat()
    {
        SFXHoldCue hold = new SFXHoldCue(1f, 0f, 0, 3, 1f, 1.3f);

        float[] pitches = { hold.PitchAt(0), hold.PitchAt(1), hold.PitchAt(2), hold.PitchAt(3) };

        Assert.That(pitches, Is.EqualTo(new[] { 1f, 1.1f, 1.2f, 1.3f }).Within(0.0001f));
    }

    [Test]
    public void HoldWithoutRepeatsPlaysOnceAtItsFirstPitch()
    {
        SFXHoldCue hold = new SFXHoldCue(1f, 0f, 1, 0, 1f, 1.5f);

        int due = hold.RepeatsDue(1f);
        float pitch = hold.PitchAt(0);

        Assert.AreEqual(0, due);
        Assert.AreEqual(1f, pitch);
    }

    [Test]
    public void CueWithoutClipsNeverStarts()
    {
        SFXVoicePlanner planner = new SFXVoicePlanner(4);
        SFXCue empty = new SFXCue();

        bool started = planner.TryStart(empty, 0f, out int voice, out _, out _);

        Assert.IsFalse(started);
        Assert.AreEqual(-1, voice);
    }

    [Test]
    public void EverySoundFromTheSFXGuideHasItsClipsAssigned()
    {
        SFXDatabase database = AssetDatabase.LoadAssetAtPath<SFXDatabase>(ProductionDatabasePath);
        Assert.IsNotNull(database, ProductionDatabasePath);
        var cues = new Dictionary<string, SFXCue>
        {
            { "hoverSFX", database.hoverSFX },
            { "clickSFX", database.clickSFX },
            { "holdUpgradeSFX", database.holdUpgradeSFX },
            { "holdChestUpgradeSFX", database.holdChestUpgradeSFX },
            { "completeUpgradeSFX", database.completeUpgradeSFX },
            { "completeChestUpgradeSFX", database.completeChestUpgradeSFX },
            { "playerMoveSFX", database.playerMoveSFX },
            { "playerDamageSFX", database.playerDamageSFX },
            { "playerDeathSFX", database.playerDeathSFX },
            { "shootSFX", database.shootSFX },
            { "enemyHitSFX", database.enemyHitSFX },
            { "enemyDeathSFX", database.enemyDeathSFX },
            { "buildingDestroySFX", database.buildingDestroySFX },
            { "coinCollectSFX", database.coinCollectSFX }
        };

        foreach (string folder in OverrideFolders)
        {
            foreach (CryoFieldConfig cryo in LoadAll<CryoFieldConfig>(folder))
            {
                cues.Add($"{cryo.name}.activationSFX", cryo.activationSFX);
                cues.Add($"{cryo.name}.iceHitSFX", cryo.iceHitSFX);
            }

            foreach (LaserBeamConfig laser in LoadAll<LaserBeamConfig>(folder))
                cues.Add($"{laser.name}.fireSFX", laser.fireSFX);

            foreach (EmpPulseConfig emp in LoadAll<EmpPulseConfig>(folder))
                cues.Add($"{emp.name}.pulseSFX", emp.pulseSFX);
        }

        foreach (string path in new[] { ProductionChestConfigPath, SandboxChestConfigPath })
        {
            ChestOpeningConfig chest = AssetDatabase.LoadAssetAtPath<ChestOpeningConfig>(path);
            Assert.IsNotNull(chest, path);
            cues.Add($"{chest.name}.burstSFX", chest.burstSFX);
        }

        foreach (string path in new[] { SandboxSetupTools.ProductionScreenTransitionConfigPath, SandboxSetupTools.ScreenTransitionConfigPath })
        {
            ScreenTransitionConfig transition = AssetDatabase.LoadAssetAtPath<ScreenTransitionConfig>(path);
            Assert.IsNotNull(transition, path);
            cues.Add($"{transition.name}.powerOffSFX", transition.powerOffSFX);
            cues.Add($"{transition.name}.powerOnSFX", transition.powerOnSFX);
        }

        Assert.AreEqual(14 + 2 * 4 + 2 + 2 * 2, cues.Count, "Faltan configs de sobrecarga en producción o en el sandbox.");
        foreach (KeyValuePair<string, SFXCue> entry in cues)
        {
            Assert.IsTrue(entry.Value != null && entry.Value.HasClips, $"{entry.Key} no tiene clips.");
            foreach (AudioClip clip in entry.Value.clips)
                Assert.IsNotNull(clip, $"{entry.Key} tiene una variante vacía.");
        }
    }

    private SFXCue Cue(params float[] clipLengths)
    {
        SFXCue cue = new SFXCue { clips = new AudioClip[clipLengths.Length] };
        for (int i = 0; i < clipLengths.Length; i++)
        {
            AudioClip clip = AudioClip.Create($"SFX test clip {i}", Mathf.Max(1, Mathf.RoundToInt(clipLengths[i] * 1000f)), 1, 1000, false);
            ownedObjects.Add(clip);
            cue.clips[i] = clip;
        }

        return cue;
    }

    private static List<T> LoadAll<T>(string folder) where T : Object
    {
        var result = new List<T>();
        foreach (string guid in AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { folder }))
            result.Add(AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)));
        return result;
    }
}
