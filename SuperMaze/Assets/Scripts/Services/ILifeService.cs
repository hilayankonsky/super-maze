public interface ILifeService
{
    int CurrentLives { get; }
    int MaxLives { get; }
    int PurchasesToday { get; }
    int DailyPurchaseLimit { get; }
    int SecondsUntilNextLife { get; }
    int SecondsUntilFull { get; }   // 0 when lives are already full
    int Price { get; }
    bool CanBuyLife { get; }

    bool TryBuyLife();
    bool TryLoseLife();
}
