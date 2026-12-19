using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;

public class CloudSaveService : ISaveService
{
    private readonly ISaveService localSave;
    private const string DirtyKey = "cloud_save_dirty";

    private const string LevelKeysKey = "cloud_level_keys";

    private readonly HashSet<string> levelKeys = new HashSet<string>();


    private bool isDirty;
    private bool isSyncing;
    private bool isResolvingSync;
    private int changeRevision;
    private bool isAccountSwitching = false;
    private bool isAutoSyncRunning = false;

    private const string ProgressKey = "progress";

    private const string LocalPlayerIdKey = "cloud_local_player_id";

    private string localPlayerId;

    public bool IsDirty => isDirty;
    public bool IsAccountSwitching => isAccountSwitching;
    public bool HasAccountMismatch
    {
        get
        {
            if (UnityServices.State !=
                ServicesInitializationState.Initialized)
                return false;

            if (!AuthenticationService.Instance.IsSignedIn)
                return false;

            if (string.IsNullOrEmpty(localPlayerId))
                return false;

            return localPlayerId !=
                AuthenticationService.Instance.PlayerId;
        }
    }

    private static readonly HashSet<string> CloudKeys = new HashSet<string>
    {
        "coins",
        "upgrade_shoes_level",
        "upgrade_flashlight_level",
        "boost_extra_time_quantity",
        "boost_defense_bubble_quantity",
        "boost_remove_item_quantity",
        "settings_vibration_on",
        "settings_sound_on",
        "daily_last_day"
    };

    private static readonly Dictionary<string, int> DefaultValues =
    new Dictionary<string, int>
    {
        { "coins", 0 },
        { "upgrade_shoes_level", 1 },
        { "upgrade_flashlight_level", 1 },
        { "boost_extra_time_quantity", 0 },
        { "boost_defense_bubble_quantity", 0 },
        { "boost_remove_item_quantity", 0 },
        { "settings_vibration_on", 1 },
        { "settings_sound_on", 1 },
        { "daily_last_day", -1 }
    };

    public event Action<string> OnValueChanged;

    public CloudSaveService(ISaveService localSave)
    {
        this.localSave = localSave;
        localPlayerId = PlayerPrefs.GetString(LocalPlayerIdKey, "");

        isDirty = PlayerPrefs.GetInt(DirtyKey, 0) == 1;
        string savedKeys = PlayerPrefs.GetString(LevelKeysKey, "");

        foreach (string key in savedKeys.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
        {
            levelKeys.Add(key);
        }

        this.localSave.OnValueChanged += key =>
            OnValueChanged?.Invoke(key);
    }

    public int GetInt(string key, int fallback = 0)
    {
        return localSave.GetInt(key, fallback);
    }

    public void SetInt(string key, int value)
    {
        if (HasAccountMismatch)
        {
            Debug.LogWarning(
                "Cloud Save: write blocked due to account mismatch."
            );

            return;
        }

        if (IsCloudKey(key))
        {
            RegisterLevelKey(key);
            changeRevision++;
            SetDirty(true);
        }

        localSave.SetInt(key, value);
    }

    // Save locally first (the process may be killed right after pause),
    // then push a pending change to the cloud in the background without waiting.
    // If the push does not finish, the dirty flag stays set and auto sync retries later.
    public void SaveNow()
    {
        localSave.SaveNow();

        if (isDirty)
        {
            _ = PushAsync();
        }
    }

    private bool IsCloudKey(string key)
    {
        if (CloudKeys.Contains(key))
            return true;

        return key.StartsWith("level_", StringComparison.Ordinal) &&
               (key.EndsWith("_best_stars", StringComparison.Ordinal) ||
                key.EndsWith("_best_time", StringComparison.Ordinal));
    }

    private void SetDirty(bool value)
    {
        isDirty = value;

        PlayerPrefs.SetInt(DirtyKey, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void RegisterLevelKey(string key)
    {
        if (!key.StartsWith("level_", StringComparison.Ordinal))
            return;

        if (levelKeys.Add(key))
        {
            PlayerPrefs.SetString(
                LevelKeysKey,
                string.Join(",", levelKeys)
            );

            PlayerPrefs.Save();
        }
    }

    private Dictionary<string, object> BuildSnapshot()
    {
        var data = new Dictionary<string, object>();

        foreach (var entry in DefaultValues)
        {
            data[entry.Key] =
                localSave.GetInt(entry.Key, entry.Value);
        }

        foreach (string key in levelKeys)
        {
            data[key] = localSave.GetInt(key);
        }

        data["version"] = 1;

        return data;
    }

    private bool CanSync()
    {
        return UnityServices.State ==
               ServicesInitializationState.Initialized &&
               AuthenticationService.Instance.IsSignedIn &&
               Application.internetReachability !=
               NetworkReachability.NotReachable;
    }

    public async Task PushAsync()
    {
        if (!isDirty || isSyncing || !CanSync() || !IsSamePlayer())
            return;

        isSyncing = true;

        int revisionAtStart = changeRevision;

        try
        {
            var snapshot = BuildSnapshot();

            snapshot["savedAt"] =
                DateTime.UtcNow.ToString("O");

            var data = new Dictionary<string, object>
        {
            { ProgressKey, snapshot }
        };

            await Unity.Services.CloudSave.CloudSaveService
                .Instance.Data.Player.SaveAsync(data);

            if (changeRevision == revisionAtStart)
            {
                SetDirty(false);
            }

            Debug.Log("Cloud Save: progress uploaded");
        }
        catch (Exception e)
        {
            Debug.LogWarning(
                $"Cloud Save: upload failed: {e.Message}"
            );
        }
        finally
        {
            isSyncing = false;
        }
    }

    public async Task<Dictionary<string, object>> PullAsync()
    {
        if (isSyncing || !CanSync())
            return null;

        isSyncing = true;

        try
        {
            var keys = new HashSet<string>
        {
            ProgressKey
        };

            var result = await Unity.Services.CloudSave
                .CloudSaveService.Instance.Data.Player
                .LoadAsync(keys);

            if (!result.TryGetValue(ProgressKey, out var item))
            {
                Debug.Log("Cloud Save: no cloud progress found");
                return new Dictionary<string, object>();
            }

            var snapshot = item.Value
                .GetAs<Dictionary<string, object>>();

            Debug.Log("Cloud Save: progress downloaded");

            return snapshot;
        }
        catch (Exception e)
        {
            Debug.LogWarning(
                $"Cloud Save: download failed: {e.Message}"
            );

            return null;
        }
        finally
        {
            isSyncing = false;
        }
    }

    private bool ApplySnapshot(Dictionary<string, object> snapshot)
    {
        if (snapshot == null || snapshot.Count == 0)
            return false;

        var values = new Dictionary<string, int>();

        foreach (var entry in snapshot)
        {
            if (!IsCloudKey(entry.Key))
                continue;

            if (!int.TryParse(entry.Value?.ToString(), out int value))
            {
                Debug.LogWarning(
                    $"Cloud Save: invalid value for {entry.Key}"
                );

                return false;
            }

            values[entry.Key] = value;
        }

        foreach (var entry in DefaultValues)
        {
            if (!values.ContainsKey(entry.Key))
                return false;
        }

        ResetLocalProgress();

        foreach (var entry in values)
        {
            RegisterLevelKey(entry.Key);
            localSave.SetInt(entry.Key, entry.Value);
        }

        SetDirty(false);

        Debug.Log("Cloud Save: local progress restored");

        return true;
    }

    private void SetLocalPlayerId(string playerId)
    {
        localPlayerId = playerId;

        PlayerPrefs.SetString(LocalPlayerIdKey, playerId);
        PlayerPrefs.Save();
    }

    private bool IsSamePlayer()
    {
        if (!CanSync())
            return false;

        return !string.IsNullOrEmpty(localPlayerId) &&
               localPlayerId ==
               AuthenticationService.Instance.PlayerId;
    }

    public async Task<bool> SyncAsync()
    {
        if (isResolvingSync || isSyncing || !CanSync())
            return false;

        isResolvingSync = true;

        try
        {
            string playerId = AuthenticationService.Instance.PlayerId;

            var cloudSnapshot = await PullAsync();

            if (cloudSnapshot == null)
                return false;

            if (!CanSync() ||
                AuthenticationService.Instance.PlayerId != playerId)
                return false;

            // First account binding
            if (string.IsNullOrEmpty(localPlayerId))
            {
                if (cloudSnapshot.Count == 0)
                {
                    if (!BindFirstPlayer())
                        return false;

                    SetDirty(true);
                    await PushAsync();

                    return !isDirty;
                }

                if (!ApplySnapshot(cloudSnapshot))
                    return false;

                SetLocalPlayerId(playerId);

                return true;
            }

            // Different account
            if (!IsSamePlayer())
            {
                Debug.Log("Cloud Save: account switch required");
                return false;
            }

            // Same account
            if (cloudSnapshot.Count == 0 || isDirty)
            {
                SetDirty(true);
                await PushAsync();

                return !isDirty;
            }

            return ApplySnapshot(cloudSnapshot);
        }
        catch (Exception e)
        {
            Debug.LogWarning(
                $"Cloud Save: sync failed: {e.Message}"
            );

            return false;
        }
        finally
        {
            isResolvingSync = false;
        }
    }

    private void ResetLocalProgress()
    {
        foreach (var entry in DefaultValues)
        {
            localSave.SetInt(entry.Key, entry.Value);
        }

        foreach (string key in levelKeys)
        {
            PlayerPrefs.DeleteKey(key);
        }

        levelKeys.Clear();

        PlayerPrefs.DeleteKey(LevelKeysKey);
        PlayerPrefs.Save();

        changeRevision++;

        SetDirty(false);
    }

    private bool BindFirstPlayer()
    {
        if (!CanSync())
            return false;

        if (!string.IsNullOrEmpty(localPlayerId))
            return false;

        SetLocalPlayerId(
            AuthenticationService.Instance.PlayerId
        );

        return true;
    }

    public void RegisterExistingLevelKeys(int totalLevels)
    {
        for (int level = 1; level <= totalLevels; level++)
        {
            string starsKey = $"level_{level}_best_stars";
            string timeKey = $"level_{level}_best_time";

            if (PlayerPrefs.HasKey(starsKey))
            {
                RegisterLevelKey(starsKey);
            }

            if (PlayerPrefs.HasKey(timeKey))
            {
                RegisterLevelKey(timeKey);
            }
        }
    }

    public async Task<bool> PrepareAccountSwitchAsync()
    {
        if (isResolvingSync || isSyncing || !CanSync() || !IsSamePlayer())
            return false;

        if (isDirty)
        {
            await SyncAsync();
        }

        return !isDirty && !isSyncing && IsSamePlayer();
    }

    public async Task<bool> LoadAccountProgressAsync()
    {
        if (isResolvingSync || isSyncing || !CanSync())
            return false;

        string playerId = AuthenticationService.Instance.PlayerId;

        if (localPlayerId == playerId)
        {
            return await SyncAsync();
        }

        if (isDirty)
            return false;

        var cloudSnapshot = await PullAsync();

        if (cloudSnapshot == null)
            return false;

        if (!CanSync() ||
            AuthenticationService.Instance.PlayerId != playerId ||
            isDirty)
        {
            return false;
        }

        if (cloudSnapshot.Count == 0)
        {
            ResetLocalProgress();
        }
        else
        {
            if (!ApplySnapshot(cloudSnapshot))
                return false;
        }

        SetLocalPlayerId(playerId);

        if (cloudSnapshot.Count == 0)
        {
            SetDirty(true);
            await PushAsync();

            // If upload fails, the new local progress
            // remains dirty and will be synced later.
        }

        return true;
    }

    public bool TryBeginAccountSwitch()
    {
        if (isAccountSwitching || isSyncing ||
            isResolvingSync || isAutoSyncRunning)
            return false;

        isAccountSwitching = true;

        return true;
    }

    public void EndAccountSwitch()
    {
        isAccountSwitching = false;
    }

    public bool TryBeginAutoSync()
    {
        if (isAccountSwitching || isAutoSyncRunning ||
            isSyncing || isResolvingSync)
            return false;

        isAutoSyncRunning = true;

        return true;
    }

    public void EndAutoSync()
    {
        isAutoSyncRunning = false;
    }
}