namespace NearAid.Services;

/// <summary>
/// Manages the hourly check-in notification and alarm cycle.
/// When a medic marks themselves as available, the service:
///   1. Shows a persistent notification with "Update location" and "Dismiss" actions.
///   2. Schedules an hourly alarm to re-show the notification.
///   3. On "Update location": gets a GPS fix and posts it to the availability endpoint.
///   4. On "Dismiss" or sign-out: cancels the alarm and removes the notification.
/// </summary>
public interface ICheckInService
{
    /// <summary>Start the hourly check-in cycle (called when availability is toggled on).</summary>
    void StartCheckIn();

    /// <summary>Stop the hourly check-in cycle and clear the notification.</summary>
    void StopCheckIn();

    /// <summary>Whether the check-in alarm is currently active.</summary>
    bool IsRunning { get; }
}
