// EconomyEvents.cs: analytics events for the economy flow (Milestone 7).
// One class per event; several non-MonoBehaviour classes can live in one file.
// Write Unity.Services.Analytics.Event in full: UnityEngine also has a class called Event.

public class UpgradeBoughtEvent : Unity.Services.Analytics.Event
{
    public UpgradeBoughtEvent() : base("upgrade_bought") { }

    public string UpgradeId { set { SetParameter("upgrade_id", value); } }
    public int NewLevel { set { SetParameter("new_level", value); } }
    public int Price { set { SetParameter("price", value); } }
}

public class BoostBoughtEvent : Unity.Services.Analytics.Event
{
    public BoostBoughtEvent() : base("boost_bought") { }

    public string BoostId { set { SetParameter("boost_id", value); } }
    public int Price { set { SetParameter("price", value); } }
}

public class LifeBoughtEvent : Unity.Services.Analytics.Event
{
    public LifeBoughtEvent() : base("life_bought") { }

    public int Price { set { SetParameter("price", value); } }
    public int PurchasesToday { set { SetParameter("purchases_today", value); } }
}

public class DailyRewardClaimedEvent : Unity.Services.Analytics.Event
{
    public DailyRewardClaimedEvent() : base("daily_reward_claimed") { }

    public int Coins { set { SetParameter("coins", value); } }
}

public class ConfigAssignedEvent : Unity.Services.Analytics.Event
{
    public ConfigAssignedEvent() : base("config_assigned") { }

    public string AssignmentId { set { SetParameter("assignment_id", value); } }
    public int LevelDuration { set { SetParameter("level_duration", value); } }
}
