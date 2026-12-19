// Assets/Editor/ReminderPanelSetup.cs: runs only in the editor, never in the game.
// Two scene fixes, applied once automatically (when Unity is not in Play mode) and
// available again from SuperMaze > Scenes > Fix LoadingPanel + Build ReminderPanel:
//   1. Home, Level, Bootstrap: Canvas/.../LoadingPanel is moved to sit directly under Canvas
//      (next to SafeArea, not inside it), so its background covers the whole screen.
//   2. Home: builds Canvas/SafeArea/ReminderPanel as a copy of SettingsPanel
//      (rows, divider, player id and account button removed; title, message and buttons changed),
//      adds ReminderPrompt with its buttons linked, and leaves it inactive.
// A scene that is open with unsaved changes is skipped (save it and use the menu).
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
static class ReminderPanelSetup
{
    static readonly string[] ScenePaths =
    {
        "Assets/Scenes/Bootstrap.unity",
        "Assets/Scenes/Home.unity",
        "Assets/Scenes/Level.unity",
    };

    static string DoneKey => "SuperMaze.ReminderPanelSetup.v1." + Application.dataPath;

    static ReminderPanelSetup()
    {
        if (EditorPrefs.GetBool(DoneKey, false))
            return;

        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;   // tried again on the next reload after Play mode
            if (Run())
                EditorPrefs.SetBool(DoneKey, true);
        };
    }

    [MenuItem("SuperMaze/Scenes/Fix LoadingPanel + Build ReminderPanel")]
    static void RunFromMenu()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Stop Play mode first: changes made in Play mode are lost.");
            return;
        }
        Run();
    }

    // Returns true when every scene was handled.
    static bool Run()
    {
        bool allDone = true;
        foreach (string path in ScenePaths)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            if (wasLoaded && scene.isDirty)
            {
                Debug.LogWarning($"Scene fix skipped for {path}: it has unsaved changes. Save it and run " +
                                 "SuperMaze > Scenes > Fix LoadingPanel + Build ReminderPanel.");
                allDone = false;
                continue;
            }

            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

            bool changed = MoveLoadingPanel(scene);
            if (path.EndsWith("Home.unity"))
                changed |= BuildReminderPanel(scene);

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("Scene fix applied and saved: " + path);
            }

            if (!wasLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }
        return allDone;
    }

    static Transform FindCanvas(Scene scene) =>
        scene.GetRootGameObjects()
             .FirstOrDefault(g => g.name == "Canvas" && g.GetComponent<Canvas>() != null)?.transform;

    static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform child in root)
        {
            var found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }

    // ---------- 1. LoadingPanel directly under Canvas ----------

    static bool MoveLoadingPanel(Scene scene)
    {
        Transform canvas = FindCanvas(scene);
        if (canvas == null) return false;

        Transform panel = FindDeep(canvas, "LoadingPanel");
        if (panel == null || panel.parent == canvas) return false;

        panel.SetParent(canvas, false);
        var rt = (RectTransform)panel;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        panel.SetAsLastSibling();   // drawn above everything (it also has its own sorting order)
        return true;
    }

    // ---------- 2. ReminderPanel in Home ----------

    static bool BuildReminderPanel(Scene scene)
    {
        Transform canvas = FindCanvas(scene);
        Transform safe = canvas != null ? canvas.Find("SafeArea") : null;
        Transform settings = safe != null ? safe.Find("SettingsPanel") : null;
        if (settings == null)
        {
            Debug.LogWarning("ReminderPanel: Canvas/SafeArea/SettingsPanel not found in Home.");
            return false;
        }

        if (scene.GetRootGameObjects().Any(g => g.GetComponentInChildren<ReminderPrompt>(true) != null))
            return false;   // already there

        GameObject panel = Object.Instantiate(settings.gameObject, safe);
        panel.name = "ReminderPanel";
        panel.transform.SetSiblingIndex(settings.GetSiblingIndex() + 1);
        Transform popup = panel.transform.Find("Popup");

        foreach (string remove in new[] { "VibrationRow", "SoundRow", "Divider", "PlayerId", "AccountButton" })
        {
            Transform t = popup.Find(remove);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        // no leftover clicks wired to the settings panel
        foreach (var button in panel.GetComponentsInChildren<Button>(true))
            button.onClick = new Button.ButtonClickedEvent();

        // title
        var title = popup.Find("HeaderGold/Title")?.GetComponent<TMP_Text>();
        if (title != null) title.text = "REMINDER";

        // message, styled like the title
        if (title != null)
        {
            var message = Object.Instantiate(title.gameObject, popup).GetComponent<TMP_Text>();
            message.name = "Message";
            var mrt = message.rectTransform;
            mrt.anchorMin = mrt.anchorMax = mrt.pivot = new Vector2(0.5f, 0.5f);
            mrt.anchoredPosition = new Vector2(0f, 120f);
            mrt.sizeDelta = new Vector2(700f, 330f);
            message.text = "Want a reminder when your lives are full and your daily gift is ready?";
            message.enableAutoSizing = false;
            message.fontSize = 52f;
            message.characterSpacing = 0f;
            message.textWrappingMode = TextWrappingModes.Normal;
            message.alignment = TextAlignmentOptions.Center;
        }

        // Done -> Yes, and a copy of it -> No thanks
        Transform yes = popup.Find("DoneButton");
        yes.name = "YesButton";
        var yrt = (RectTransform)yes;
        yrt.anchoredPosition = new Vector2(0f, -160f);
        SetLabel(yes, "Yes, remind me!", 62f);

        Transform no = Object.Instantiate(yes.gameObject, popup).transform;
        no.name = "NoThanksButton";
        var nrt = (RectTransform)no;
        nrt.anchoredPosition = new Vector2(0f, -330f);
        nrt.sizeDelta = new Vector2(yrt.sizeDelta.x * 0.8f, yrt.sizeDelta.y * 0.8f);
        SetLabel(no, "No thanks", 52f);

        // the prompt, with its buttons linked
        var prompt = panel.AddComponent<ReminderPrompt>();
        var so = new SerializedObject(prompt);
        so.FindProperty("yesButton").objectReferenceValue = yes.GetComponent<Button>();
        so.FindProperty("noThanksButton").objectReferenceValue = no.GetComponent<Button>();
        so.FindProperty("closeButton").objectReferenceValue = popup.Find("CloseButton")?.GetComponent<Button>();
        so.ApplyModifiedPropertiesWithoutUndo();

        panel.SetActive(false);   // AppLifecycle opens it at the right moment
        return true;
    }

    static void SetLabel(Transform button, string text, float size)
    {
        var label = button.Find("Label")?.GetComponent<TMP_Text>();
        if (label == null) return;
        label.text = text;
        label.enableAutoSizing = false;
        label.fontSize = size;
    }
}
