using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine.UnityConsent;          

public class Bootstrap : MonoBehaviour
{
    [SerializeField] private EconomyConfig economyConfig;
    [SerializeField] private int totalLevels = 6;
    private CloudSaveService cloudSave;
    private const float SyncInterval = 5f;

    private float syncTimer = 0f;

    private bool isAutoSyncRunning = false;

    private bool needsInitialSync = true;
    private bool bootstrapCompleted = false;

    void Awake()
    {
        Application.targetFrameRate = 30;
        DontDestroyOnLoad(gameObject);

        cloudSave = new CloudSaveService(new PlayerPrefsSaveService());
        Services.Save = cloudSave;
        Services.CloudSave = cloudSave;

        cloudSave.RegisterExistingLevelKeys(totalLevels);
        Services.Config = new ConfigService(economyConfig);
        Services.Settings = new SettingsService(Services.Save);

        Services.Upgrades = new UpgradeService(
            Services.Save,
            Services.Config.Economy
        );

        Services.Boosts = new BoostService(
            Services.Save,
            Services.Config.Economy
        );

        Services.Lives = new LifeService(Services.Save, Services.Config.Economy);

        Services.Analytics = new UgsAnalytics();

        // Notifications: the channel is registered at start, the question comes later (ReminderPrompt)
        Services.Notifications = new NotificationService(Services.Save, Services.Settings);
        Services.Notifications.Init();

        // Saves on focus lost / pause (Android may never call OnApplicationQuit)
        gameObject.AddComponent<AppLifecycle>();

        // Loading screen on app launch: stays up until the Home scene is running
        LoadingScreen.Show(0.1f, 0.33f);

        Debug.Log("Bootstrap: services ready");
    }

    async void Start()
    {
        bool online = await Ugs.StartAsync();
        LoadingScreen.SetProgress(0.35f, 0.53f);

        if (online)
        {
            EndUserConsent.SetConsentState(new ConsentState
             {AnalyticsIntent = ConsentStatus.Granted});

            bool syncSucceeded = await cloudSave.SyncAsync();

            needsInitialSync = !syncSucceeded;
            LoadingScreen.SetProgress(0.55f, 0.68f);

            await Ugs.LoadConfigAsync(economyConfig);
        }

        // last 30% of the slider follows the real async load of Home
        LoadingScreen.LoadScene("Home", 0.7f);
        bootstrapCompleted = true;
    }

    void Update()
    {
        if (!bootstrapCompleted)
            return;

        syncTimer += Time.unscaledDeltaTime;

        if (syncTimer < SyncInterval)
            return;

        syncTimer = 0f;

        if (isAutoSyncRunning)
            return;

        if (Application.internetReachability ==
            NetworkReachability.NotReachable)
        {
            needsInitialSync = true;
            return;
        }

        TryAutoSync();
    }

    private async void TryAutoSync()
    {
        if (!cloudSave.TryBeginAutoSync())
            return;

        isAutoSyncRunning = true;

        try
        {
            if (UnityServices.State != ServicesInitializationState.Initialized ||
                !AuthenticationService.Instance.IsSignedIn)
            {
                needsInitialSync = true;

                bool online = await Ugs.StartAsync();

                if (!online)
                    return;
            }

            if (cloudSave.HasAccountMismatch)
            {
                bool progressLoaded =
                    await cloudSave.LoadAccountProgressAsync();

                needsInitialSync = !progressLoaded;

                return;
            }

            if (needsInitialSync || cloudSave.IsDirty)
            {
                bool syncSucceeded = await cloudSave.SyncAsync();

                needsInitialSync = !syncSucceeded;
            }
        }
        catch (System.Exception e)
        {
            needsInitialSync = true;

            Debug.LogWarning(
                $"Auto Sync failed: {e.Message}"
            );
        }
        finally
        {
            isAutoSyncRunning = false;
            cloudSave.EndAutoSync();
        }
    }
}
