using TMPro;
using UnityEngine;
using UnityEngine.UI;

// LevelHudTimerBar.cs: drives the yellow bar under the Level timer.
// View only: it reads the "mm:ss" that LevelGameManager already writes into TimerText
// and the level length from EconomyConfig, so it never touches the timer logic.
public class LevelHudTimerBar : MonoBehaviour
{
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private Image fill;

    private float total;
    private string lastText;

    private void Start()
    {
        total = Services.Config?.Economy != null ? Services.Config.Economy.levelDuration : 0f;
    }

    private void Update()
    {
        if (timerText == null || fill == null || total <= 0f || timerText.text == lastText)
            return;

        lastText = timerText.text;
        string[] parts = lastText.Split(':');
        if (parts.Length == 2 && int.TryParse(parts[0], out int m) && int.TryParse(parts[1], out int s))
            fill.fillAmount = Mathf.Clamp01((m * 60 + s) / total);
    }
}
