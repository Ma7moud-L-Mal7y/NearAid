namespace NearAid.Shared.Enums;

/// <summary>
/// Lifecycle states for an emergency alert.
/// </summary>
public enum AlertStatus
{
    Created,
    Searching,
    Notified,
    Accepted,
    EnRoute,
    Arrived,
    Closed,
    Cancelled,
    FalseAlarm
}
