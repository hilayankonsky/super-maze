public interface IAdsService {
    bool IsRewardedReady { get; }
    void Initialize();
    // calls onReward only if the player earned it
    // calls onClosed when the ad is over, with or without a reward
    void ShowRewarded(System.Action onReward, System.Action onClosed = null);
}
