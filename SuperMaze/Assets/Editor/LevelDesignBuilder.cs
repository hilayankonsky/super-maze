// Assets/Editor/LevelDesignBuilder.cs — TEMPORARY editor tool used to apply the Level HUD redesign
// and capture verification screenshots. Visual changes only. Remove after the redesign is approved.
using System;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
static partial class LevelDesignBuilder
{
    const string TriggerPath = "Temp/claude_level_trigger.txt";
    const string ResultPath = "Temp/claude_level_result.txt";
    const string LevelScenePath = "Assets/Scenes/Level.unity";

    static double nextPoll;
    static StringBuilder log = new StringBuilder();

    static LevelDesignBuilder() { EditorApplication.update += Poll; }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup < nextPoll) return;
        nextPoll = EditorApplication.timeSinceStartup + 1.0;
        if (!File.Exists(TriggerPath)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string[] parts = File.ReadAllText(TriggerPath).Trim().Split('|');
        File.Delete(TriggerPath);
        log.Clear();
        try
        {
            switch (parts[0])
            {
                case "dump": Dump(parts.Length > 1 ? parts[1] : null, parts.Length > 2 ? parts[2] : null); break;
                default: Extra(parts); break;
            }
        }
        catch (Exception e) { Log("EXCEPTION: " + e); }
        File.WriteAllText(ResultPath, log.ToString());
    }

    static partial void ExtraImpl(string[] parts, ref bool handled);
    static void Extra(string[] parts)
    {
        bool handled = false;
        ExtraImpl(parts, ref handled);
        if (!handled) Log("unknown command " + parts[0]);
    }

    static void Log(string s) { log.AppendLine(s); }
    static string GetPath(Transform t) => t.parent == null ? t.name : GetPath(t.parent) + "/" + t.name;

    static bool OpenLevel(out string previous)
    {
        previous = SceneManager.GetActiveScene().path;
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty) { Log("ABORT: scene '" + SceneManager.GetSceneAt(i).path + "' has unsaved changes."); return false; }
        if (previous != LevelScenePath || SceneManager.sceneCount > 1)
            EditorSceneManager.OpenScene(LevelScenePath, OpenSceneMode.Single);
        return true;
    }

    static void Dump(string scenePath, string filter)
    {
        Log("active scene before: " + SceneManager.GetActiveScene().path);
        if (!OpenLevel(out string prev)) return;
        if (!string.IsNullOrEmpty(scenePath)) EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                if (!string.IsNullOrEmpty(filter) && !GetPath(tr).Contains(filter)) continue;
                var sb = new StringBuilder();
                sb.Append(GetPath(tr)).Append(tr.gameObject.activeSelf ? "" : " [inactive]");
                if (tr is RectTransform rt)
                    sb.Append($" aMin{rt.anchorMin} aMax{rt.anchorMax} piv{rt.pivot} pos{rt.anchoredPosition} size{rt.sizeDelta} scale{rt.localScale}");
                else sb.Append($" wpos{tr.position} scale{tr.localScale}");
                sb.Append(" :: ");
                foreach (var c in tr.GetComponents<Component>())
                {
                    if (c == null) { sb.Append("MISSING,"); continue; }
                    if (c is Transform) continue;
                    sb.Append(c.GetType().Name);
                    if (c is Image im) sb.Append("(" + (im.sprite ? AssetDatabase.GetAssetPath(im.sprite) : "none") + "," + im.type + "," + im.color + ")");
                    if (c is TMP_Text t) sb.Append("('" + t.text.Replace("\n", "\\n") + "'," + t.fontSize + "," + (t.font ? t.font.name : "") + "," + t.color + ")");
                    if (c is Canvas cv) sb.Append("(" + cv.renderMode + ",order " + cv.sortingOrder + ")");
                    if (c is CanvasScaler cs) sb.Append("(" + cs.uiScaleMode + "," + cs.referenceResolution + ",match " + cs.matchWidthOrHeight + ")");
                    if (c is SpriteRenderer sr) sb.Append("(" + (sr.sprite ? sr.sprite.name : "none") + ",order " + sr.sortingOrder + ")");
                    if (c is Camera cam) sb.Append("(ortho " + cam.orthographic + " size " + cam.orthographicSize + ")");
                    if (c is Button b)
                    {
                        sb.Append("[onClick:");
                        for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++) sb.Append(b.onClick.GetPersistentMethodName(i) + ";");
                        sb.Append("]");
                    }
                    sb.Append(",");
                }
                Log(sb.ToString());
            }
        if (!string.IsNullOrEmpty(scenePath)) EditorSceneManager.OpenScene(LevelScenePath, OpenSceneMode.Single);
    }
}
