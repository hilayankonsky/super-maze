// IAnalyticsService.Level.cs: the level methods of the analytics door (Milestone 7).
public partial interface IAnalyticsService
{
    void LevelStarted(int level);
    void LevelCompleted(int level, bool won, int secs, int stars);
    void BoostUsed(string boostId, int level);
}
