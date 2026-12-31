using System.Collections;
using UnityEngine;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;

public class AdMobAdsService : MonoBehaviour, IAdsService
{
    private const string RewardedAdUnitId = "ca-app-pub-3940256099942544/5224354917";

    // Wait before loading again after a failure: 2, 4, 8, 16, then every 32 seconds
    private const float FirstRetryDelay = 2f;
    private const float MaxRetryDelay = 32f;

    private RewardedAd rewardedAd;
    private float retryDelay = FirstRetryDelay;
    private System.Action onAdClosed;

    public bool IsRewardedReady => rewardedAd != null && rewardedAd.CanShowAd();

    public void Initialize()
    {
        MobileAds.Initialize(initStatus => {
            MobileAdsEventExecutor.ExecuteInUpdate(LoadRewardedAd);
        });
    }

    private void LoadRewardedAd()
    {
        if (rewardedAd != null)
        {
            rewardedAd.Destroy();
            rewardedAd = null;
        }

        var adRequest = new AdRequest();

        RewardedAd.Load(RewardedAdUnitId, adRequest, (ad, error) => {
            // SDK callbacks may arrive on another thread
            MobileAdsEventExecutor.ExecuteInUpdate(() => {
                if (error != null || ad == null)
                {
                    Debug.LogWarning($"Rewarded ad failed to load, retrying in {retryDelay}s: {error}");
                    StartCoroutine(RetryLoad(retryDelay));
                    retryDelay = Mathf.Min(retryDelay * 2f, MaxRetryDelay);
                    return;
                }

                retryDelay = FirstRetryDelay;
                rewardedAd = ad;
                RegisterEventHandlers(rewardedAd);
                Debug.Log("Rewarded ad ready");
            });
        });
    }

    private IEnumerator RetryLoad(float delay)
    {
        // Realtime: keeps counting while the level is paused (timeScale 0)
        yield return new WaitForSecondsRealtime(delay);
        LoadRewardedAd();
    }

    private void HandleAdClosed()
    {
        LoadRewardedAd();

        System.Action closed = onAdClosed;
        onAdClosed = null;
        closed?.Invoke();
    }

    private void RegisterEventHandlers(RewardedAd ad)
    {
        ad.OnAdFullScreenContentClosed += () => {
            MobileAdsEventExecutor.ExecuteInUpdate(HandleAdClosed);
        };

        ad.OnAdFullScreenContentFailed += (AdError error) => {
            MobileAdsEventExecutor.ExecuteInUpdate(() => {
                Debug.LogWarning("Rewarded ad failed to show: " + error);
                HandleAdClosed();
            });
        };
    }

    public void ShowRewarded(System.Action onReward, System.Action onClosed = null)
    {
        if (!IsRewardedReady)
        {
            Debug.LogWarning("Rewarded ad not ready");
            return;
        }

        onAdClosed = onClosed;

       rewardedAd.Show((Reward reward) => {
        MobileAdsEventExecutor.ExecuteInUpdate(() => {
        onReward?.Invoke();
            });
       });
    }
}