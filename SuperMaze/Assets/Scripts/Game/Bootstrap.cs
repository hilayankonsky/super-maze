using UnityEngine;
using UnityEngine.SceneManagement;

public class Bootstrap : MonoBehaviour
{
    [SerializeField] private EconomyConfig economyConfig;

    void Awake()
    {
        Application.targetFrameRate = 30;
        DontDestroyOnLoad(gameObject);

        Services.Save = new PlayerPrefsSaveService();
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

        // Cloud Save (slide 42, CloudSaveService) is added here by its owner.

        // L06 slide 30: Remote Config after sign-in, before Home.
        await Ugs.LoadConfigAsync(economyConfig);

        SceneManager.LoadScene("Home");
    }
}
