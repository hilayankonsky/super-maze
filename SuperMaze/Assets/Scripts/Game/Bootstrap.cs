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

        SceneManager.LoadScene("Home");
    }
}
