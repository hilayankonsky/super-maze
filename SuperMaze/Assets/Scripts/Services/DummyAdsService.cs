using UnityEngine;
using System.Collections;

public class DummyAdsService : MonoBehaviour, IAdsService
{
    private const float FakeAdDelaySeconds = 1.5f;

    public bool IsRewardedReady => true;

    public void Initialize()
    {
        // No real SDK in the Editor, nothing to initialize
    }

    public void ShowRewarded(System.Action onReward)
    {
        StartCoroutine(FakeAd(onReward));
    }

    private IEnumerator FakeAd(System.Action onReward)
    {
        yield return new WaitForSeconds(FakeAdDelaySeconds);
        onReward?.Invoke();
    }
}