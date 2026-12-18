using UnityEngine;

// AppLifecycle.cs: added once by Bootstrap to its DontDestroyOnLoad object, so it lives in every scene.
// Android does not reliably call OnApplicationQuit (swiping the app away just kills the process),
// so we save every time the app loses focus or goes to the background.
public class AppLifecycle : MonoBehaviour
{
    void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            SaveNow("focus lost");
        }
    }

    void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            SaveNow("paused");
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
}
