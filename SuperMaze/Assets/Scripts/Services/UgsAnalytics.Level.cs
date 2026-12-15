using Unity.Services.Analytics;

// UgsAnalytics.Level.cs: the level events (Milestone 7).
public partial class UgsAnalytics
{
    public void LevelStarted(int level)
    {
        if (!Ready) return;
        AnalyticsService.Instance.RecordEvent(new LevelStartedEvent
        {
            LevelIndex = level
        });
    }

    public void LevelCompleted(int level, bool won, int secs, int stars)
    {
        if (!Ready) return;
        AnalyticsService.Instance.RecordEvent(new LevelCompletedEvent
        {
            LevelIndex = level,
            Result = won ? "won" : "lost",
            TimeSec = secs,
            Stars = stars
        });
    }

    public void BoostUsed(string boostId, int level)
    {
        if (!Ready) return;
        AnalyticsService.Instance.RecordEvent(new BoostUsedEvent
        {
            BoostId = boostId,
            LevelIndex = level
        });
    }
}
