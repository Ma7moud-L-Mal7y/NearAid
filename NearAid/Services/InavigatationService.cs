namespace NearAid.Services;

/// <summary>
/// Lets ViewModels navigate without touching Shell directly,
/// so they can be unit tested with a fake implementation.
/// </summary>
public interface INavigationService
{
    Task GoToAsync(string route);
}