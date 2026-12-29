using UnityEngine;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;

public class AdMobAdsService : MonoBehaviour, IAdsService
{
    private const string RewardedAdUnitId = "ca-app-pub-3940256099942544/5224354917";

    private RewardedAd rewardedAd;

    public bool IsRewardedReady => rewardedAd != null && rewardedAd.CanShowAd();

    public void Initialize()
    {
        MobileAds.Initialize(initStatus => {
            LoadRewardedAd();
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
            if (error != null || ad == null)
            {
                Debug.LogWarning("Rewarded ad failed to load: " + error);
                return;
            }

            rewardedAd = ad;
            RegisterEventHandlers(rewardedAd);
        });
    }

    private void RegisterEventHandlers(RewardedAd ad)
    {
        ad.OnAdFullScreenContentClosed += () => {
            MobileAdsEventExecutor.ExecuteInUpdate(() => {
                LoadRewardedAd();
            });
        };

        ad.OnAdFullScreenContentFailed += (AdError error) => {
            MobileAdsEventExecutor.ExecuteInUpdate(() => {
                LoadRewardedAd();
            });
        };
    }

    public void ShowRewarded(System.Action onReward)
    {
        if (!IsRewardedReady)
        {
            Debug.LogWarning("Rewarded ad not ready");
            return;
        }

       rewardedAd.Show((Reward reward) => {
        MobileAdsEventExecutor.ExecuteInUpdate(() => {
        onReward?.Invoke();
            });
       });
    }
}