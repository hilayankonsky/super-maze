using UnityEngine;
using UnityEngine.SceneManagement;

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
            SaveNow("focus lost");                          // 1
        }
    }

    void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            SaveNow("paused");                              // 2
            Services.Notifications?.ScheduleReminder();
        }
        else
        {
            Services.Notifications?.CancelAll();            // 3
        }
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
        if (scene.name != "Home") return;
        if (Services.Notifications == null || !Services.Notifications.ShouldAsk) return;
        if (LevelProgression.BestStars(1) <= 0) return;

        Invoke(nameof(ShowReminderPrompt), 1f);
    }

    void ShowReminderPrompt()
    {
        if (SceneManager.GetActiveScene().name == "Home" && Services.Notifications.ShouldAsk)
        {
            ReminderPrompt.Show();
        }
    }
}
