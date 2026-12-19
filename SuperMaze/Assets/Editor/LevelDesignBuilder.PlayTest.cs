// TEMPORARY: play-mode check of the loading panel flows (cold start -> Home -> Level -> Home).
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class LoadingPlayTest
{
    const string Key = "claude.loadingtest.step";
    const string LogFile = "Temp/claude_loadingtest_log.txt";
    static float stepStart, nextTrace;

    static LoadingPlayTest()
    {
        EditorApplication.update += Tick;
        SceneManager.activeSceneChanged += (a, b) =>
        {
            if (SessionState.GetInt(Key, 0) == 0 || !Application.isPlaying) return;
            var ls = Object.FindFirstObjectByType<LoadingScreen>();
            var content = ls != null ? ls.transform.Find("Content") : null;
            Write($"t={Time.realtimeSinceStartup:F2} scene -> {b.name}: panel {(ls != null ? "found" : "MISSING")}, visible={(content != null && content.gameObject.activeSelf)}, alpha={(ls != null ? ls.GetComponent<CanvasGroup>().alpha : -1):F2}");
        };
    }

    public static void Begin()
    {
        File.WriteAllText(LogFile, "");
        stepStart = 0; nextTrace = 0;
        EditorSceneManager.OpenScene("Assets/Scenes/Bootstrap.unity", OpenSceneMode.Single);
        SessionState.SetInt(Key, 1);
        EditorApplication.isPlaying = true;
    }

    static void Write(string s) => File.AppendAllText(LogFile, s + "\n");

    static void Tick()
    {
        int step = SessionState.GetInt(Key, 0);
        if (step == 0) return;
        if (!EditorApplication.isPlaying)
        {
            if (step == 99) { SessionState.SetInt(Key, 0); Write("stopped. " + HomeDesignBuilder.ConsoleCounts()); }
            return;
        }
        Application.runInBackground = true;   // runtime only: keeps the game running while Unity is not focused
        string scene = SceneManager.GetActiveScene().name;
        bool loading = LoadingScreen.IsLoading;
        var ls = Object.FindFirstObjectByType<LoadingScreen>();
        bool visible = ls != null && ls.transform.Find("Content").gameObject.activeSelf;
        if (stepStart == 0) stepStart = Time.realtimeSinceStartup;
        if (Time.realtimeSinceStartup - stepStart > 90f) { Write("TIMEOUT at step " + step + " scene " + scene); Finish(); return; }

        if (Time.realtimeSinceStartup > nextTrace)
        {
            nextTrace = Time.realtimeSinceStartup + 5f;
            var f = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            string st = ls == null ? "no panel" : $"target={typeof(LoadingScreen).GetField("target", f).GetValue(ls)} shown={typeof(LoadingScreen).GetField("shown", f).GetValue(ls)}";
            Write($"  trace t={Time.realtimeSinceStartup:F1} step={step} scene={scene} loading={loading} visible={visible} {st}");
        }
        switch (step)
        {
            case 1: // cold start: Bootstrap -> Home
                if (scene == "Home" && !loading && !visible) { Write($"step1 OK: Home ready, panel hidden ({Time.realtimeSinceStartup - stepStart:F1}s)"); Next(2); LoadingScreen.LoadScene("Level"); }
                break;
            case 2: // play a level
                if (scene == "Level" && !loading && !visible)
                {
                    Write("step2 OK: Level ready, panel hidden");
                    Next(3);
                    Object.FindFirstObjectByType<LevelGameManager>().GoHome();
                }
                break;
            case 3: // back to Home
                if (scene == "Home" && !loading && !visible) { Write("step3 OK: back in Home, panel hidden"); Finish(); }
                break;
        }
    }

    static void Next(int s) { SessionState.SetInt(Key, s); stepStart = Time.realtimeSinceStartup; }
    static void Finish() { SessionState.SetInt(Key, 99); EditorApplication.isPlaying = false; }
}
