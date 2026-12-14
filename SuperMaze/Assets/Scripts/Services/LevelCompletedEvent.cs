using Unity.Services.Analytics;

public class LevelCompletedEvent : Event
{
    public LevelCompletedEvent() : base("level_completed") { }

    public int LevelIndex { set { SetParameter("levelIndex", value); } }
    public string Result { set { SetParameter("result", value); } }
    public int TimeSec { set { SetParameter("time_sec", value); } }
}
