// IAnalyticsService.cs: one door for analytics. Screens call this, never the SDK directly.
// Partial interface so each path owns its own file: the economy methods are here,
// the level methods will live in IAnalyticsService.Level.cs.
public partial interface IAnalyticsService
{
    void UpgradeBought(string upgradeId, int newLevel, int price);
    void BoostBought(string boostId, int price);
    void LifeBought(int price, int purchasesToday);
    void DailyRewardClaimed(int coins);
    void ConfigAssigned(string assignmentId, int levelDuration);
}
