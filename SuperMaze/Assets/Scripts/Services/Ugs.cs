using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using Unity.Services.RemoteConfig;
using UnityEngine;

// Ugs.cs: starts Unity Gaming Services, signs in and loads Remote Config (L06, slides 42 and 30)
public static class Ugs
{
    public static async Task<bool> StartAsync()
    {
        try
        {
            var options = new InitializationOptions()
                .SetEnvironmentName("development");

            await UnityServices.InitializeAsync(options);

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance
                    .SignInAnonymouslyAsync();
            }

            Debug.Log($"Player {AuthenticationService.Instance.PlayerId}");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Offline: {e.Message}");
            return false;
        }
    }

    struct UserAttributes { }
    struct AppAttributes { }

    public static async Task LoadConfigAsync(EconomyConfig so)
    {
        try
        {
            await RemoteConfigService.Instance.FetchConfigsAsync(
                new UserAttributes(), new AppAttributes());
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Config offline: {e.Message}");
        }

        var rc = RemoteConfigService.Instance.appConfig;
        so.dailyReward = rc.GetInt("dailyReward", so.dailyReward);
        so.levelDuration = rc.GetFloat("levelDuration", so.levelDuration);
        so.defenseBubblePrice = rc.GetInt("defenseBubblePrice", so.defenseBubblePrice);
        so.extraTimePrice = rc.GetInt("extraTimePrice", so.extraTimePrice);
        so.removeItemPrice = rc.GetInt("removeItemPrice", so.removeItemPrice);
        so.extraLifePrice = rc.GetInt("extraLifePrice", so.extraLifePrice);
        so.dailyLifePurchaseLimit = rc.GetInt("dailyLifePurchaseLimit", so.dailyLifePurchaseLimit);
        so.oneStarReward = rc.GetInt("oneStarReward", so.oneStarReward);
        so.twoStarReward = rc.GetInt("twoStarReward", so.twoStarReward);
        so.threeStarReward = rc.GetInt("threeStarReward", so.threeStarReward);
        so.upgradeBasePrice = rc.GetInt("upgradeBasePrice", so.upgradeBasePrice);
        so.upgradeGrowthFactor = rc.GetFloat("upgradeGrowthFactor", so.upgradeGrowthFactor);

        Services.Analytics?.ConfigAssigned(
            rc.assignmentId ?? string.Empty,
            Mathf.RoundToInt(so.levelDuration));
    }
}
