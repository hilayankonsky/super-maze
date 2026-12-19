using System.Collections;

// INotificationService.cs: the "come back" reminder.
public interface INotificationService
{
    // True until the player answered our "Want a reminder?" prompt once (we never ask twice).
    bool ShouldAsk { get; }

    // In Bootstrap, once. No channel = nothing shows.
    void Init();

    // After our own "Want a reminder?" screen: the Android permission dialog.
    IEnumerator AskForPermission();

    // Player tapped "No thanks" in our prompt.
    void Decline();

    // From OnApplicationPause(true)
    void ScheduleReminder();

    // From OnApplicationPause(false): on return
    void CancelAll();
}
