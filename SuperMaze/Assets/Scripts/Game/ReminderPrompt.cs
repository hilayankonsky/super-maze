using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// ReminderPrompt.cs: our own "Want a reminder?" popup, shown BEFORE the Android permission dialog.
// Put this on the ReminderPanel object in the Home scene (a copy of SettingsPanel that you design
// yourself in the Editor) and keep that object inactive. AppLifecycle opens it at the right moment.
// "Yes" -> Services.Notifications.AskForPermission() -> Android dialog.
// "No thanks" / X -> Services.Notifications.Decline(). Either way we never ask again.
public class ReminderPrompt : MonoBehaviour
{
    [SerializeField] Button yesButton;
    [SerializeField] Button noThanksButton;
    [SerializeField] Button closeButton;

    bool answered;

    void Awake()
    {
        yesButton.onClick.AddListener(Yes);
        noThanksButton.onClick.AddListener(No);
        if (closeButton != null) closeButton.onClick.AddListener(No);
    }

    void OnDestroy()
    {
        if (yesButton != null) yesButton.onClick.RemoveListener(Yes);
        if (noThanksButton != null) noThanksButton.onClick.RemoveListener(No);
        if (closeButton != null) closeButton.onClick.RemoveListener(No);
    }

    // Finds the (inactive) ReminderPanel in the open scene and shows it.
    public static void Show()
    {
        var prompt = FindAnyObjectByType<ReminderPrompt>(FindObjectsInactive.Include);
        if (prompt == null)
        {
            Debug.LogWarning("ReminderPrompt: no ReminderPanel with a ReminderPrompt component in this scene");
            return;
        }

        prompt.Open();
    }

    // Right-click the component in Play mode > "Preview" to open it without finishing a level.
    [ContextMenu("Preview")]
    void Open()
    {
        answered = false;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();

        var group = GetComponent<CanvasGroup>();
        if (group != null)
        {
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
        }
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
        gameObject.SetActive(false);
    }

    void No()
    {
        if (answered) return;
        answered = true;
        Services.Notifications.Decline();
        gameObject.SetActive(false);
    }
}
