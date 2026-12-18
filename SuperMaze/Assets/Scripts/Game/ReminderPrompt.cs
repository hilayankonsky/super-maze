using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ReminderPrompt.cs: our own "Want a reminder?" screen, shown BEFORE the Android permission dialog.
// It builds its UI in code (an overlay canvas on top of Home), so no scene changes are needed.
// "Yes" -> Services.Notifications.AskForPermission() -> Android dialog.
// "No thanks" -> Services.Notifications.Decline(). Either way we never ask again.
public class ReminderPrompt : MonoBehaviour
{
    static readonly Color Dim = new Color(0f, 0f, 0f, 0.6f);
    static readonly Color PanelColor = new Color32(255, 248, 230, 255);
    static readonly Color TextColor = new Color32(60, 40, 20, 255);
    static readonly Color YesColor = new Color32(255, 200, 69, 255);
    static readonly Color NoColor = new Color32(215, 215, 215, 255);

    static ReminderPrompt current;
    bool answered;

    public static void Show()
    {
        if (current != null) return;

        var root = new GameObject("ReminderPrompt", typeof(RectTransform));
        current = root.AddComponent<ReminderPrompt>();
        current.Build();
    }

    void OnDestroy()
    {
        if (current == this) current = null;
    }

    void Yes()
    {
        if (answered) return;
        answered = true;
        StartCoroutine(AskThenClose());
    }

    IEnumerator AskThenClose()
    {
        yield return Services.Notifications.AskForPermission();
        Destroy(gameObject);
    }

    void No()
    {
        if (answered) return;
        answered = true;
        Services.Notifications.Decline();
        Destroy(gameObject);
    }

    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        var dim = CreateImage("Dim", transform, Dim);
        Stretch(dim.rectTransform);

        var panel = CreateImage("Panel", dim.transform, PanelColor);
        panel.rectTransform.sizeDelta = new Vector2(860, 620);

        var title = CreateText("Title", panel.transform, "Want a reminder?", 72, FontStyles.Bold);
        Place(title.rectTransform, new Vector2(0, 190), new Vector2(780, 110));

        var body = CreateText("Body", panel.transform,
            "We can send you one reminder when your lives are full. Never at night.",
            42, FontStyles.Normal);
        Place(body.rectTransform, new Vector2(0, 30), new Vector2(760, 200));

        CreateButton("NoButton", panel.transform, "No thanks", NoColor, new Vector2(-200, -200), No);
        CreateButton("YesButton", panel.transform, "Yes, remind me", YesColor, new Vector2(200, -200), Yes);
    }

    static Image CreateImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        return image;
    }

    static TMP_Text CreateText(string name, Transform parent, string text, float size, FontStyles style)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var label = go.GetComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.fontStyle = style;
        label.color = TextColor;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    static void CreateButton(string name, Transform parent, string text, Color color,
        Vector2 position, UnityEngine.Events.UnityAction onClick)
    {
        var image = CreateImage(name, parent, color);
        Place(image.rectTransform, position, new Vector2(360, 130));
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);

        var label = CreateText("Label", image.transform, text, 40, FontStyles.Bold);
        Stretch(label.rectTransform);
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
