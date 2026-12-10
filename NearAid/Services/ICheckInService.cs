namespace NearAid.Services;

public interface ICheckInService
{
    void StartCheckIn();
    void StopCheckIn();
    bool IsRunning { get; }
}
