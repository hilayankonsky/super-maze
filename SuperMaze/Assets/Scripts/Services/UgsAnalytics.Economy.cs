using Unity.Services.Analytics;

// UgsAnalytics.Economy.cs: the economy events (Milestone 7).
public partial class UgsAnalytics
{
    public void UpgradeBought(string upgradeId, int newLevel, int price)
    {
        if (!Ready) return;
        AnalyticsService.Instance.RecordEvent(new UpgradeBoughtEvent
        {
            UpgradeId = upgradeId,
            NewLevel = newLevel,
            Price = price
        });
    }

    public void BoostBought(string boostId, int price)
    {
        if (!Ready) return;
        AnalyticsService.Instance.RecordEvent(new BoostBoughtEvent
        {
            BoostId = boostId,
            Price = price
        });
    }

    public void LifeBought(int price, int purchasesToday)
    {
        if (!Ready) return;
        AnalyticsService.Instance.RecordEvent(new LifeBoughtEvent
        {
            Price = price,
            PurchasesToday = purchasesToday
        });
    }

    public void DailyRewardClaimed(int coins)
    {
        if (!Ready) return;
        AnalyticsService.Instance.RecordEvent(new DailyRewardClaimedEvent
        {
            Coins = coins
        });
    }

    public void ConfigAssigned(string assignmentId, int levelDuration)
    {
        if (!Ready) return;
        AnalyticsService.Instance.RecordEvent(new ConfigAssignedEvent
        {
            AssignmentId = assignmentId,
            LevelDuration = levelDuration
        });
    }
}
