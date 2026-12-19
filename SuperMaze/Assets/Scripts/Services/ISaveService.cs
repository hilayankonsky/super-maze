using System;

public interface ISaveService
{
    event Action<string> OnValueChanged;

    int GetInt(string key, int fallback = 0);
    void SetInt(string key, int value);

    // Flush everything to disk right now (called on pause / focus lost).
    void SaveNow();
}