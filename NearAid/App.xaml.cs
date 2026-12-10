using NearAid.Services;
#if ANDROID
using Plugin.Firebase.CloudMessaging;
#endif

namespace NearAid;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		return new Window(new AppShell());
	}

	protected override async void OnStart()
	{
		base.OnStart();

		// Restore a previously saved session so the user stays signed in across restarts.
		var services = IPlatformApplication.Current?.Services;
		var session = services?.GetService<ISessionService>();
		var signalR = services?.GetService<ISignalRService>();
		var deviceTokens = services?.GetService<IDeviceTokenService>();

		if (session is not null)
		{
			await session.LoadSessionAsync();

			if (session.IsSignedIn && !string.IsNullOrEmpty(session.Token) && signalR is not null)
			{
				try
				{
					await signalR.ConnectAsync(session.Token);
				}
				catch (Exception ex)
				{
					System.Diagnostics.Debug.WriteLine($"[NearAid.SignalR] Startup connect error: {ex.Message}");
				}
			}
		}

#if ANDROID
		try
		{
			if (!CrossFirebaseCloudMessaging.IsSupported)
				return;

			CrossFirebaseCloudMessaging.Current.TokenChanged += async (_, e) =>
			{
				LogFcm($"TokenChanged: {e.Token}");
				if (deviceTokens is not null && session?.IsSignedIn == true)
				{
					await deviceTokens.RegisterTokenAsync(e.Token);
				}
			};
			CrossFirebaseCloudMessaging.Current.NotificationReceived += (_, e) =>
				LogFcm($"NotificationReceived: {e.Notification.Title} - {e.Notification.Body}");
			CrossFirebaseCloudMessaging.Current.NotificationTapped += (_, e) =>
				LogFcm($"NotificationTapped: {e.Notification.Title}");

			await CrossFirebaseCloudMessaging.Current.CheckIfValidAsync();
			var token = await CrossFirebaseCloudMessaging.Current.GetTokenAsync();
			LogFcm($"Device Token: {token}");

			if (!string.IsNullOrWhiteSpace(token) && deviceTokens is not null && session?.IsSignedIn == true)
			{
				await deviceTokens.RegisterTokenAsync(token);
			}
		}
		catch (Exception ex)
		{
			LogFcm($"FCM init error: {ex.Message}");
		}
#endif
	}

#if ANDROID
	private static void LogFcm(string message)
	{
		System.Diagnostics.Debug.WriteLine($"[NearAid.FCM] {message}");
		Android.Util.Log.Info("NearAid.FCM", message);
	}
#endif
}