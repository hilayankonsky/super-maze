// Assets/Editor/ReminderPanelInstaller.cs: runs only in the editor, never in the game.
// SuperMaze > Reminder > Build Reminder Panel In Home (run once, with Play mode stopped):
//  1. Copies Canvas/SafeArea/SettingsPanel to ReminderPanel, removes the settings rows,
//     Player ID and Account button, writes the reminder title/text, turns Done into
//     "Yes, remind me", adds a "No thanks" button, adds ReminderPrompt and links the buttons.
//     The panel is left inactive; after that it is yours to edit in the scene.
//  2. Moves LoadingPanel out of SafeArea to sit directly under Canvas (full-screen backdrop).
// Saves the Home scene. Running it again replaces ReminderPanel (your edits to it are lost).
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ReminderPanelInstaller
{
    const string HomeScene = "Assets/Scenes/Home.unity";

    [MenuItem("SuperMaze/Reminder/Build Reminder Panel In Home")]
    static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Reminder panel", "Stop Play mode first.", "OK");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Scene scene = EditorSceneManager.OpenScene(HomeScene, OpenSceneMode.Single);

        var settings = Object.FindAnyObjectByType<SettingsPanelController>(FindObjectsInactive.Include);
        Transform source = settings != null ? settings.transform.Find("SettingsPanel") : null;
        if (source == null)
        {
            Debug.LogError("ReminderPanelInstaller: SettingsPanel not found in Home");
            return;
        }

        Transform safeArea = source.parent;

        BuildReminderPanel(source, safeArea);
        MoveLoadingPanel(safeArea);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("ReminderPanelInstaller: ReminderPanel built (inactive) and LoadingPanel moved under Canvas. Home saved.");
    }

    static void BuildReminderPanel(Transform source, Transform safeArea)
    {
        var old = safeArea.Find("ReminderPanel");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var panel = Object.Instantiate(source.gameObject, safeArea, false);
        panel.name = "ReminderPanel";
        panel.transform.SetSiblingIndex(source.GetSiblingIndex() + 1);

        var group = panel.GetComponent<CanvasGroup>();
        if (group != null)
        {
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
        }

        var popup = (RectTransform)panel.transform.Find("Popup");
        popup.anchoredPosition = new Vector2(0f, -40f);
        popup.sizeDelta = new Vector2(popup.sizeDelta.x, 820f);

        // Same font and colour as the settings row labels
        var rowLabel = popup.Find("VibrationRow/Label").GetComponent<TMP_Text>();
        TMP_FontAsset font = rowLabel.font;
        Color textColor = rowLabel.color;

        foreach (var name in new[] { "VibrationRow", "SoundRow", "Divider", "PlayerId", "AccountButton" })
        {
            var child = popup.Find(name);
            if (child != null) Object.DestroyImmediate(child.gameObject);
        }

        var title = popup.Find("HeaderGold/Title").GetComponent<TMP_Text>();
        title.text = "WANT A REMINDER?";
        title.characterSpacing = 0f;
        title.enableAutoSizing = true;
        title.fontSizeMin = 36f;
        title.fontSizeMax = 64f;

        var body = NewText("Body", popup, font, textColor,
            "We can send you one reminder when your lives are full. Never at night.", 52f);
        Place(body.rectTransform, new Vector2(0f, 70f), new Vector2(680f, 280f));

        var yes = popup.Find("DoneButton");
        yes.name = "YesButton";
        ((RectTransform)yes).anchoredPosition = new Vector2(0f, -200f);
        var yesLabel = yes.GetComponentInChildren<TMP_Text>(true);
        yesLabel.text = "Yes, remind me";
        yesLabel.enableAutoSizing = true;
        yesLabel.fontSizeMin = 36f;
        yesLabel.fontSizeMax = 64f;

        var noGo = new GameObject("NoThanksButton", typeof(RectTransform), typeof(Image), typeof(Button));
        noGo.layer = popup.gameObject.layer;
        noGo.transform.SetParent(popup, false);
        Place((RectTransform)noGo.transform, new Vector2(0f, -340f), new Vector2(420f, 90f));
        var noImage = noGo.GetComponent<Image>();
        noImage.color = new Color(1f, 1f, 1f, 0f);   // invisible hit area
        var noButton = noGo.GetComponent<Button>();
        noButton.targetGraphic = noImage;
        var noLabel = NewText("Label", noGo.transform, font, textColor, "<u>No thanks</u>", 46f);
        Stretch(noLabel.rectTransform);

        // Drop the copied Inspector OnClick entries from Settings; ReminderPrompt adds its own in code
        var yesButton = yes.GetComponent<Button>();
        yesButton.onClick = new Button.ButtonClickedEvent();
        var closeButton = popup.Find("CloseButton").GetComponent<Button>();
        closeButton.onClick = new Button.ButtonClickedEvent();

        var prompt = panel.AddComponent<ReminderPrompt>();
        var so = new SerializedObject(prompt);
        so.FindProperty("yesButton").objectReferenceValue = yesButton;
        so.FindProperty("noThanksButton").objectReferenceValue = noButton;
        so.FindProperty("closeButton").objectReferenceValue = closeButton;
        so.ApplyModifiedPropertiesWithoutUndo();

        panel.SetActive(false);
    }

    static void MoveLoadingPanel(Transform safeArea)
    {
        var loading = safeArea.Find("LoadingPanel");
        if (loading == null) return;   // already under Canvas

        Transform canvas = safeArea.parent;
        loading.SetParent(canvas, false);
        loading.SetAsLastSibling();    // on top of everything while loading

        var rect = (RectTransform)loading;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static TextMeshProUGUI NewText(string name, Transform parent, TMP_FontAsset font, Color color, string text, float size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.font = font;
        t.color = color;
        t.text = text;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
