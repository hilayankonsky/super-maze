using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// AppLifecycle.cs: added once by Bootstrap to its DontDestroyOnLoad object, so it lives in every scene.
// Android does not reliably call OnApplicationQuit (swiping the app away just kills the process),
// so we save every time the app loses focus or goes to the background.
public class AppLifecycle : MonoBehaviour
{
    void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            SaveNow("focus lost");
            PauseActiveLevel();
        }
    }

    void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            SaveNow("paused");
            PauseActiveLevel();
            Services.Notifications?.ScheduleReminder();
        }
        else
        {
            Services.Notifications?.CancelAll();
        }
    }

    private void PauseActiveLevel()
    {
        if (SceneManager.GetActiveScene().name != "Level")
            return;

        var levelManager = FindAnyObjectByType<LevelGameManager>();

        if (levelManager != null)
            levelManager.PauseGame();
    }

    static void SaveNow(string reason)
    {
        if (Services.Save == null)
        {
            return;
        }

        Services.Save.SaveNow();
        Debug.Log($"AppLifecycle: saved ({reason})");
    }

    // "Want a reminder?" at a good moment: back on Home after finishing level 1.
    // Never at launch, and only once (ShouldAsk turns false after any answer).
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AddTapToButtons(scene);

        if (scene.name != "Home") return;
        if (Services.Notifications == null || !Services.Notifications.ShouldAsk) return;
        if (LevelProgression.BestStars(1) <= 0) return;

        Invoke(nameof(ShowReminderPrompt), 1f);
    }

    // Haptics: every button in every scene gets EFFECT_TICK on click,
    // except buttons that already have their own vibration (upgrade, win = EFFECT_CLICK).
    // Otherwise the TICK fires right after and replaces the stronger CLICK.
    static void AddTapToButtons(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                if (HasOwnHaptic(button)) continue;
                button.onClick.AddListener(PlayTap);
            }
        }
    }

    static bool HasOwnHaptic(Button button)
    {
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
        {
            string method = button.onClick.GetPersistentMethodName(i);

            if (method == nameof(HomeShopController.BuyUpgrade) ||
                method == nameof(LevelGameManager.WinLevel))
                return true;
        }

        return false;
    }

    static void PlayTap() => Services.Haptics?.Play(Haptic.Tap);

    void ShowReminderPrompt()
    {
        if (SceneManager.GetActiveScene().name == "Home" && Services.Notifications.ShouldAsk)
        {
            ReminderPrompt.Show();
        }
    }
}
