using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class ScreenTransitionTests
{
    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    [UnityTest]
    public IEnumerator ReturningToTheMenuFromThePauseTurnsTheScreenOffBeforeLoadingAndBackOnAfterwards()
    {
        bool hadTutorial = PlayerPrefs.HasKey("TutorialCompleted_v1");
        int tutorialPreference = PlayerPrefs.GetInt("TutorialCompleted_v1", 0);
        PlayerPrefs.SetInt("TutorialCompleted_v1", 1);
        EditorSceneManager.OpenScene(UIAuthoringTools.Scenes[1], OpenSceneMode.Single);
        yield return new EnterPlayMode();
        try
        {
            yield return new WaitForSecondsRealtime(.25f);
            EnemySpawnManager.Instance?.StopAllCoroutines();
            PauseMenu pause = Object.FindFirstObjectByType<PauseMenu>();
            pause.TogglePause(); yield return null;
            ConfirmDialog dialog = Get<OptionsMenu>(pause, "optionsMenu").Confirmation;
            string level = SceneManager.GetActiveScene().path;
            ScreenTransition transition = Object.FindFirstObjectByType<ScreenTransition>();
            Canvas canvas = Get<Canvas>(transition, "canvas");
            RawImage screen = Get<RawImage>(transition, "screen");

            pause.OnReturnToMainMenuButtonPressed(); yield return null;
            Get<Button>(dialog, "confirmButton").onClick.Invoke();
            yield return null; yield return null;

            Assert.IsTrue(ScreenTransition.IsRunning, "Confirmar inicia la transición de pantalla.");
            Assert.AreEqual(level, SceneManager.GetActiveScene().path, "La escena no cambia mientras la pantalla se apaga.");
            Assert.AreEqual(0f, Time.timeScale, "La partida sigue congelada mientras la pantalla se apaga.");
            Assert.IsTrue(canvas.enabled && screen.gameObject.activeInHierarchy && screen.raycastTarget, "La pantalla de transición cubre y bloquea los clics.");

            float deadline = Time.realtimeSinceStartup + 10f;
            while (ScreenTransition.IsRunning && Time.realtimeSinceStartup < deadline) yield return null;

            Assert.IsFalse(ScreenTransition.IsRunning, "La transición termina.");
            Assert.AreEqual(UIAuthoringTools.Scenes[0], SceneManager.GetActiveScene().path, "Se carga el menú principal.");
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(canvas.enabled, "Al encenderse la pantalla, la transición se oculta.");
            Assert.IsFalse(screen.gameObject.activeSelf);
        }
        finally
        {
            Time.timeScale = 1;
            if (hadTutorial) PlayerPrefs.SetInt("TutorialCompleted_v1", tutorialPreference); else PlayerPrefs.DeleteKey("TutorialCompleted_v1");
            PlayerPrefs.Save();
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator TurningTheScreenOffAndBackOnPlaysItsPowerOffSoundAndThenItsPowerOnSound()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        FieldInfo configInstance = typeof(ScreenTransitionConfig).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);
        object previousConfig = configInstance.GetValue(null);
        ScreenTransitionConfig config = ScriptableObject.CreateInstance<ScreenTransitionConfig>();
        AudioClip powerOff = AudioClip.Create("Power off test", 4410, 1, 44100, false);
        AudioClip powerOn = AudioClip.Create("Power on test", 4410, 1, 44100, false);
        GameObject listener = new GameObject("Listener", typeof(AudioListener));
        try
        {
            config.powerOffSFX = new SFXCue(1f) { clips = new[] { powerOff } };
            config.powerOnSFX = new SFXCue(1f) { clips = new[] { powerOn } };
            ScreenTransitionConfig.OverrideInstance(config);
            ScreenTransition transition = Object.FindFirstObjectByType<ScreenTransition>();
            float start = Time.realtimeSinceStartup;
            float offAt = -1f;
            float onAt = -1f;

            transition.GetType().GetMethod("Preview", Fields).Invoke(transition, null);
            while ((ScreenTransition.IsRunning || offAt < 0f) && Time.realtimeSinceStartup - start < 10f)
            {
                if (offAt < 0f && AnySourceHolds(powerOff)) offAt = Time.realtimeSinceStartup - start;
                if (onAt < 0f && AnySourceHolds(powerOn)) onAt = Time.realtimeSinceStartup - start;
                yield return null;
            }

            Assert.GreaterOrEqual(offAt, 0f, "Al apagarse la pantalla suena su sonido de apagado.");
            Assert.GreaterOrEqual(onAt, 0f, "Al volver a encenderse la pantalla suena su sonido de encendido.");
            Assert.GreaterOrEqual(onAt - offAt, config.PowerOffDuration, "El encendido suena cuando la pantalla ya terminó de apagarse.");
        }
        finally
        {
            configInstance.SetValue(null, previousConfig);
            Object.Destroy(listener);
            Object.Destroy(config);
            Object.Destroy(powerOff);
            Object.Destroy(powerOn);
        }
        yield return new ExitPlayMode();
    }

    private static bool AnySourceHolds(AudioClip clip)
    {
        foreach (AudioSource source in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if (source.clip == clip) return true;
        return false;
    }

    private static T Get<T>(Object component, string name) => (T)component.GetType().GetField(name, Fields).GetValue(component);
}
