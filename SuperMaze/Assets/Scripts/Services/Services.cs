using UnityEngine;

// Services.cs: where every script finds the services
public static class Services
{
    public static ISaveService Save { get; set; }
    public static CloudSaveService CloudSave { get; set; }
    public static ISettingsService Settings { get; set; }
    public static IConfigService Config { get; set; }
    public static IUpgradeService Upgrades { get; set; }
    public static IBoostService Boosts { get; set; }
    public static ILifeService Lives { get; set; }
    public static IAnalyticsService Analytics { get; set; }
    public static INotificationService Notifications { get; set; }
    public static IHapticsService Haptics { get; set; }
    public static IAdsService Ads { get; set; }
}

