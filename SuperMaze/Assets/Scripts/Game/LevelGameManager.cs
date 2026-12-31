
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class LevelGameManager : MonoBehaviour
{
    [Header("Pause UI")]
    [SerializeField] private GameObject pauseOverlay;
    private bool isPaused;

    [Header("Timer")]
    private float levelDuration;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text levelTitleText;

    [Header("End Game UI")]
    [SerializeField] private GameObject endGameOverlay;
    [SerializeField] private GameObject winPanel;
    [SerializeField] private GameObject losePanel;
    [SerializeField] private TMP_Text completionTimeText;

    [Header("Win Rewards")]
    [SerializeField] private GameObject star1;
    [SerializeField] private GameObject star2;
    [SerializeField] private GameObject star3;
    [SerializeField] private TMP_Text rewardText;
    [Header("Rewarded Ads")]
    [SerializeField] private Button watchAdButton;
    private const int AdRewardCoins = 25;
    private const int AdLevelInterval = 3;   // the button is offered on levels 3, 6, 9...
    private const string AdLoadingText = "LOADING AD...";
    private TMP_Text watchAdText;
    private string watchAdLabel;
    private bool adRewardClaimed;
    private bool adInProgress;
    private int levelEarnedCoins;

    private float timeRemaining;
    private bool gameEnded;
    private bool isLeavingLevel;
    private EconomyConfig economy;
    private int levelId;
    private Button retryButton;
    private float nextRetryRefresh;
    private int lastPulseSecond = -1;

    private bool CanRetry => Services.Lives != null && Services.Lives.CurrentLives > 0;

    private void Start()
    {
        economy = Services.Config.Economy;
        levelDuration = economy.levelDuration;

        levelId = LevelProgression.SelectedLevel;

        if (levelTitleText != null)
            levelTitleText.text = $"LEVEL {levelId}";

        timeRemaining = levelDuration;
        gameEnded = false;

        isPaused = false;
        Time.timeScale = 1f;
        pauseOverlay.SetActive(false);

        winPanel.SetActive(false);
        losePanel.SetActive(false);
        endGameOverlay.SetActive(false);
        adRewardClaimed = false;

        if (watchAdButton != null)
        {
            watchAdButton.interactable = false;
            watchAdButton.gameObject.SetActive(levelId % AdLevelInterval == 0);

            watchAdText = watchAdButton.GetComponentInChildren<TMP_Text>(true);
            if (watchAdText != null)
                watchAdLabel = watchAdText.text;
        }

        retryButton = losePanel.transform.Find("RetryButton")?.GetComponent<Button>();
        UpdateTimerText();

        // Retry reloads the scene, so every attempt is counted.
        Services.Analytics?.LevelStarted(levelId);
    }

    private void Update()
    {
        if (isPaused)
            return;

        if (gameEnded)
        {
            if (losePanel.activeSelf && Time.unscaledTime >= nextRetryRefresh)
            {
                RefreshRetryButton();
            }

            if (winPanel.activeSelf)
            {
                RefreshWatchAdButton();
            }

            return;
        }

        timeRemaining -= Time.deltaTime;

        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            LoseLevel();
        }

        UpdateTimerText();
        PulseLastSeconds();

        // Temporary testing shortcuts (New Input System)
        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.wasPressedThisFrame)
                WinLevel();

            if (Keyboard.current.lKey.wasPressedThisFrame)
                LoseLevel();
        }
    }

    // Last 3 seconds: one EFFECT_CLICK each time the timer shows 3, 2, 1 (nothing at 0: losing has no vibration)
    private void PulseLastSeconds()
    {
        if (gameEnded)
            return;

        int shownSeconds = Mathf.CeilToInt(timeRemaining);

        if (shownSeconds >= 1 && shownSeconds <= 3 && shownSeconds != lastPulseSecond)
        {
            lastPulseSecond = shownSeconds;
            Services.Haptics?.Play(Haptic.Click);
        }
    }

    private void UpdateTimerText()
    {
        int seconds = Mathf.CeilToInt(timeRemaining);
        int minutes = seconds / 60;
        int remainingSeconds = seconds % 60;

        timerText.text = $"{minutes:00}:{remainingSeconds:00}";
    }

    public void WinLevel()
    {
        if (gameEnded)
            return;

        gameEnded = true;
        Services.Haptics?.Play(Haptic.Click);

        float completionTime = levelDuration - timeRemaining;

        int completionTimeCs = Mathf.Max(
        1, Mathf.RoundToInt(completionTime * 100)
    );

        string bestTimeKey = LevelProgression.BestTimeKey(levelId);

        int previousBestTime = Services.Save.GetInt(bestTimeKey, 0);

        if (previousBestTime == 0 ||
            completionTimeCs < previousBestTime)
        {
            Services.Save.SetInt(bestTimeKey, completionTimeCs);
        }

        int seconds = Mathf.FloorToInt(completionTime);
        int minutes = seconds / 60;
        int remainingSeconds = seconds % 60;

        completionTimeText.text =
            $"COMPLETION TIME: {minutes:00}:{remainingSeconds:00}";

        // Calculate stars and rewards using EconomyConfig
        int stars;
        int coins;

        if (completionTime <= economy.threeStarTime)
        {
            stars = 3;
            coins = economy.threeStarReward;
        }
        else if (completionTime <= economy.twoStarTime)
        {
            stars = 2;
            coins = economy.twoStarReward;
        }
        else
        {
            stars = 1;
            coins = economy.oneStarReward;
        }

        // Show the correct number of stars
        star1.SetActive(stars >= 1);
        star2.SetActive(stars >= 2);
        star3.SetActive(stars >= 3);

        // Load the best previous result
        string levelKey = LevelProgression.BestStarsKey(levelId);
        int bestStars = LevelProgression.BestStars(levelId);

        // Calculate the previous reward
        int previousReward = 0;

        switch (bestStars)
        {
            case 1:
                previousReward = economy.oneStarReward;
                break;

            case 2:
                previousReward = economy.twoStarReward;
                break;

            case 3:
                previousReward = economy.threeStarReward;
                break;
        }

        // Reward only improvements
        int earnedCoins = 0;

        if (stars > bestStars)
        {
            earnedCoins = Mathf.Max(0, coins - previousReward);

            int currentCoins = Services.Save.GetInt("coins");

            Services.Save.SetInt("coins", currentCoins + earnedCoins);
            Services.Save.SetInt(levelKey, stars);
        }

        // Display the actual earned reward
        levelEarnedCoins = earnedCoins;
        rewardText.text = $"+{levelEarnedCoins} COINS";

        Services.Analytics?.LevelCompleted(levelId, true, seconds, stars);

        endGameOverlay.SetActive(true);
        winPanel.SetActive(true);
        RefreshWatchAdButton();
    }

    public void LoseLevel()
    {
        if (gameEnded)
            return;

        gameEnded = true;
        Services.Lives?.TryLoseLife();
        RefreshRetryButton();

        int seconds = Mathf.FloorToInt(levelDuration - timeRemaining);
        Services.Analytics?.LevelCompleted(levelId, false, seconds, 0);

        endGameOverlay.SetActive(true);
        losePanel.SetActive(true);
    }

    public void RetryLevel()
    {
        if (!isLeavingLevel && CanRetry)
        {
            isLeavingLevel = true;
            SceneManager.LoadScene("Level");
        }
    }

    private void RefreshRetryButton()
    {
        nextRetryRefresh = Time.unscaledTime + 1f;
        if (retryButton != null)
        {
            retryButton.interactable = CanRetry;
        }
    }

    private void RefreshWatchAdButton()
    {
        if (watchAdButton == null)
            return;

        bool adReady = Services.Ads != null && Services.Ads.IsRewardedReady;

        watchAdButton.interactable =
            !adRewardClaimed &&
            !adInProgress &&
            !isLeavingLevel &&
            adReady;

        if (watchAdText != null)
        {
            bool waitingForAd = !adRewardClaimed && !adInProgress && !adReady;
            watchAdText.text = waitingForAd ? AdLoadingText : watchAdLabel;
        }
    }

    public void WatchRewardedAd()
    {
        if (!gameEnded ||
            !winPanel.activeInHierarchy ||
            adRewardClaimed ||
            adInProgress ||
            isLeavingLevel ||
            Services.Ads == null ||
            !Services.Ads.IsRewardedReady)
            return;

        adInProgress = true;
        RefreshWatchAdButton();

        Services.Ads.ShowRewarded(() =>
        {
            if (adRewardClaimed)
                return;

            adRewardClaimed = true;
            adInProgress = false;

            int currentCoins = Services.Save.GetInt("coins");

            Services.Save.SetInt(
                "coins", currentCoins + AdRewardCoins);

            if (this != null)
            {
                rewardText.text =
                    $"+{levelEarnedCoins + AdRewardCoins} COINS";

                RefreshWatchAdButton();
            }
        },
        () =>
        {
            // Closed early or failed to show: the player can try again with the next ad
            adInProgress = false;
        });
    }

    public void ContinueToNextLevel()
    {
        if (isLeavingLevel)
            return;

        isLeavingLevel = true;
        int nextLevel = levelId + 1;

        LevelProgression.RequestLevelPopup(nextLevel);

        LoadingScreen.LoadScene("Home");   // loading screen until Home is ready
    }

    public void GoHome()
    {
        if (isLeavingLevel)
            return;

        isLeavingLevel = true;
        LoadingScreen.LoadScene("Home");   // loading screen until Home is ready
    }

    public void PauseGame()
    {
        if (gameEnded || isPaused || isLeavingLevel)
            return;

        isPaused = true;
        Time.timeScale = 0f;
        pauseOverlay.SetActive(true);
    }

    public void ResumeGame()
    {
        if (!isPaused)
            return;

        isPaused = false;
        Time.timeScale = 1f;
        pauseOverlay.SetActive(false);
    }

    private void OnDestroy()
    {
        if (isPaused)
            Time.timeScale = 1f;
    }
}
