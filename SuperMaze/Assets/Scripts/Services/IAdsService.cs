public interface IAdsService {
    bool IsRewardedReady { get; }
    void Initialize();
    // calls onReward only if the player earned it
    void ShowRewarded(System.Action onReward);
}