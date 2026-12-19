// IHapticsService.cs: one door for vibration (same idea as INotificationService).
// Screens never call the Android Vibrator directly: Services.Haptics?.Play(Haptic.Tap);
public enum Haptic
{
    Tap,    // EFFECT_TICK: any button
    Click,  // EFFECT_CLICK: last 3 seconds of the timer, level won, upgrade bought, vibration turned on
    Win     // EFFECT_HEAVY_CLICK: not used now (felt too weak on our test phone)
}

public interface IHapticsService
{
    void Play(Haptic kind);
}
