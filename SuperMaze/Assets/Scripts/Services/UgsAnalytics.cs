using Unity.Services.Core;

// UgsAnalytics.cs: sends events through the UGS SDK. One partial class, split by area
// (economy in UgsAnalytics.Economy.cs, levels in UgsAnalytics.Level.cs).
public partial class UgsAnalytics : IAnalyticsService
{
    // Nothing is sent before UGS finished initializing (the game also runs offline).
    static bool Ready =>
        UnityServices.State == ServicesInitializationState.Initialized;
}
