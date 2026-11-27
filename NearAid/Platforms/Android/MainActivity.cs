using Android;
using Android.App;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.App;
using AndroidX.Core.Content;
using NearAid.Platforms.Android;
using Plugin.Firebase.Core.Platforms.Android;

namespace NearAid;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    private const string AlertChannelId = "nearaid_alerts";

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        CrossFirebase.Initialize(this, () => Platform.CurrentActivity ?? this);
        CreateNotificationChannelIfNeeded();
        CheckInNotificationHelper.CreateChannel(this);
        RequestNotificationPermissionIfNeeded();
    }

    private void CreateNotificationChannelIfNeeded()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26))
            return;

        var manager = (NotificationManager?)GetSystemService(NotificationService);
        if (manager is null || manager.GetNotificationChannel(AlertChannelId) is not null)
            return;

        var channel = new NotificationChannel(
            AlertChannelId,
            "Emergency Alerts",
            NotificationImportance.High);
        manager.CreateNotificationChannel(channel);
    }

    private void RequestNotificationPermissionIfNeeded()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(33))
            return;

        if (ContextCompat.CheckSelfPermission(this, Manifest.Permission.PostNotifications) != Permission.Granted)
        {
            ActivityCompat.RequestPermissions(this, [Manifest.Permission.PostNotifications], 1001);
        }
    }
}
