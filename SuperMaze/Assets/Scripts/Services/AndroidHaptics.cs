#if UNITY_ANDROID
using UnityEngine;
using UnityEngine.Android;

// AndroidHaptics.cs: the slide "AndroidHaptics: four Java calls".
// Calls android.os.Vibrator + VibrationEffect.createPredefined through JNI.
public class AndroidHaptics : IHapticsService
{
    readonly AndroidJavaObject vibrator;                   // ① look up once, keep them
    readonly AndroidJavaClass effects;

    public AndroidHaptics()
    {
        var activity = AndroidApplication.currentActivity; // ②
        vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
        effects = new AndroidJavaClass("android.os.VibrationEffect");
    }

    public void Play(Haptic kind)
    {
        if (!Services.Settings.VibrationOn) return;
        string name = kind switch                            // ③ our enum -> Android's constant
        {
            Haptic.Tap => "EFFECT_TICK",
            Haptic.Win => "EFFECT_HEAVY_CLICK",
            _ => "EFFECT_CLICK",
        };
        int id = effects.GetStatic<int>(name);
        using var effect = effects.CallStatic<AndroidJavaObject>("createPredefined", id);
        vibrator.Call("vibrate", effect);                    // ④ needs the VIBRATE permission
    }
}
#endif
