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
		ThemeService.ApplySavedTheme();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		LocalizationService.ApplySavedLanguage();
		var shell = new AppShell
		{
			FlowDirection = LocalizationService.CurrentFlowDirection
		};
		return new Window(shell);
	}

	protected override async void OnStart()
	{
		base.OnStart();

		var services = IPlatformApplication.Current?.Services;
		var session = services?.GetService<ISessionService>();
		var signalR = services?.GetService<ISignalRService>();
		var deviceTokens = services?.GetService<IDeviceTokenService>();

		if (session is not null)
		{
			await session.LoadSessionAsync();

			if (Shell.Current is not null)
			{
				if (!session.IsSignedIn)
					await MainThread.InvokeOnMainThreadAsync(() => Shell.Current.GoToAsync($"//{Routes.SignIn}"));
				else if (session.Role == NearAid.Shared.Constants.AppRoles.Medic)
					await MainThread.InvokeOnMainThreadAsync(() => Shell.Current.GoToAsync($"//{Routes.MedicView}"));
				else
					await MainThread.InvokeOnMainThreadAsync(() => Shell.Current.GoToAsync($"//{Routes.Help}"));
			}

			if (session.IsSignedIn && !string.IsNullOrWhiteSpace(session.Token) && signalR is not null)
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
				if (deviceTokens is not null && session?.IsSignedIn == true && !string.IsNullOrWhiteSpace(session.Token))
				{
					await deviceTokens.RegisterCurrentTokenAsync(session.Token);
				}
			};
			CrossFirebaseCloudMessaging.Current.NotificationReceived += (_, e) =>
			{
				LogFcm($"NotificationReceived: {e.Notification.Title} - {e.Notification.Body}");
				HandleAlertFcmData(e.Notification.Data);
			};
			CrossFirebaseCloudMessaging.Current.NotificationTapped += (_, e) =>
			{
				LogFcm($"NotificationTapped: {e.Notification.Title}");
				HandleAlertFcmData(e.Notification.Data);
			};

			await CrossFirebaseCloudMessaging.Current.CheckIfValidAsync();
			var token = await CrossFirebaseCloudMessaging.Current.GetTokenAsync();
			LogFcm($"Device Token: {token}");

			if (!string.IsNullOrWhiteSpace(token) && deviceTokens is not null && session?.IsSignedIn == true && !string.IsNullOrWhiteSpace(session.Token))
			{
				await deviceTokens.RegisterCurrentTokenAsync(session.Token);
			}
		}
		catch (Exception ex)
		{
			LogFcm($"FCM init error: {ex.Message}");
		}
#endif
	}

#if ANDROID
	private static void HandleAlertFcmData(IDictionary<string, string>? data)
	{
		if (data is null || !data.TryGetValue("type", out var type))
			return;

		var context = global::Android.App.Application.Context;
		if (!data.TryGetValue("alertId", out var idStr) || !int.TryParse(idStr, out var alertId) || alertId <= 0)
			return;

		if (string.Equals(type, "emergency_alert", StringComparison.OrdinalIgnoreCase))
		{
			var emergencyType = data.TryGetValue("emergencyType", out var et) && !string.IsNullOrWhiteSpace(et) ? et : "Emergency";
			var distance = data.TryGetValue("distanceMeters", out var dStr) && double.TryParse(dStr, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : 250;
			NearAid.Platforms.Android.AlertNotificationHelper.ShowIncomingAlert(context, alertId, emergencyType, distance);
		}
		else if (string.Equals(type, "alert_released", StringComparison.OrdinalIgnoreCase))
		{
			NearAid.Platforms.Android.AlertNotificationHelper.Cancel(context, alertId);
		}
	}

	private static void LogFcm(string message)
	{
		System.Diagnostics.Debug.WriteLine($"[NearAid.FCM] {message}");
		global::Android.Util.Log.Info("NearAid.FCM", message);
	}
#endif
}
