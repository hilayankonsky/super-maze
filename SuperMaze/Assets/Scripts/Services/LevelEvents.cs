// LevelEvents.cs: analytics events for the level flow (Milestone 7).
// One class per event; several non-MonoBehaviour classes can live in one file.
// Write Unity.Services.Analytics.Event in full: UnityEngine also has a class called Event.

public class LevelStartedEvent : Unity.Services.Analytics.Event
{
    public LevelStartedEvent() : base("level_started") { }

    public int LevelIndex { set { SetParameter("levelIndex", value); } }
}

public class LevelCompletedEvent : Unity.Services.Analytics.Event
{
    public LevelCompletedEvent() : base("level_completed") { }

    public int LevelIndex { set { SetParameter("levelIndex", value); } }
    public string Result { set { SetParameter("result", value); } }
    public int TimeSec { set { SetParameter("time_sec", value); } }
    public int Stars { set { SetParameter("stars", value); } }
}

public class BoostUsedEvent : Unity.Services.Analytics.Event
{
    public BoostUsedEvent() : base("boost_used") { }

    public string BoostId { set { SetParameter("boost_id", value); } }
    public int LevelIndex { set { SetParameter("levelIndex", value); } }
}
