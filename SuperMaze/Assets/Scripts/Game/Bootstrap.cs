using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Services.Authentication;
using Unity.Services.Core;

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

        Debug.Log("Bootstrap: services ready");
    }

    // L06 slide 42: start UGS and sign in before Home.
    async void Start()
    {
        bool online = await Ugs.StartAsync();

        if (online)
        {
            // L06 slide 42: Cloud Save after sign-in.
            bool syncSucceeded = await cloudSave.SyncAsync();

            needsInitialSync = !syncSucceeded;

            // L06 slide 30: Remote Config after sign-in, before Home.
            await Ugs.LoadConfigAsync(economyConfig);
        }

        SceneManager.LoadScene("Home");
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
