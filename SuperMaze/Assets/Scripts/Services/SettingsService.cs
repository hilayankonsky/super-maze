public class SettingsService : ISettingsService
{
    const string VibrationKey = "settings_vibration_on";
    const string SoundKey = "settings_sound_on";
    const string RemindersKey = "settings_reminders_on";

    readonly ISaveService save;

    public SettingsService(ISaveService saveService)
    {
        save = saveService;
    }

    public bool VibrationOn
    {
        get => save.GetInt(VibrationKey, 1) != 0;
        set => save.SetInt(VibrationKey, value ? 1 : 0);
    }

    public bool SoundOn
    {
        get => save.GetInt(SoundKey, 1) != 0;
        set => save.SetInt(SoundKey, value ? 1 : 0);
    }

    // Off until the player says yes in "Want a reminder?" AND Android allows notifications
    public bool RemindersOn
    {
        get => save.GetInt(RemindersKey, 0) != 0;
        set => save.SetInt(RemindersKey, value ? 1 : 0);
    }



}
