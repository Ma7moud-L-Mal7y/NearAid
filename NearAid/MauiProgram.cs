using Microsoft.Extensions.Logging;
using NearAid.Services;
using NearAid.ViewModels;
using NearAid.Views;
using SkiaSharp.Views.Maui.Controls.Hosting;

namespace NearAid;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseSkiaSharp()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		// Services
		builder.Services.AddSingleton<INavigationService, ShellNavigationService>();
		builder.Services.AddSingleton<ISessionService, SessionService>();
		builder.Services.AddSingleton<IAuthService, AuthService>();
		builder.Services.AddSingleton<ILocationService, LocationService>();
		builder.Services.AddSingleton<IRoutingService, RoutingService>();
		builder.Services.AddSingleton<ICheckInService, CheckInService>();
		builder.Services.AddSingleton<IAvailabilityApi, AvailabilityApi>();
		builder.Services.AddSingleton<ISignalRService, SignalRService>();
		builder.Services.AddSingleton<IDeviceTokenService, DeviceTokenService>();
		builder.Services.AddSingleton<IDialogService, DialogService>();
		builder.Services.AddSingleton<IAlertTimingService, AlertTimingService>();
		if (ApiConfig.UseMockAlerts)
			builder.Services.AddSingleton<NearAid.Shared.Services.IAlertService, NearAid.Shared.Services.MockAlertService>();
		else
			builder.Services.AddSingleton<NearAid.Shared.Services.IAlertService, RealAlertService>();

		// ViewModels
		builder.Services.AddTransient<HelpViewModel>();
		builder.Services.AddTransient<RequestHelpViewModel>();
		builder.Services.AddTransient<MedicViewViewModel>();
		builder.Services.AddTransient<SignUpViewModel>();
		builder.Services.AddTransient<SignInViewModel>();
		builder.Services.AddTransient<AuthenticationViewModel>();
		builder.Services.AddTransient<ProfileViewModel>();
		builder.Services.AddTransient<RequesterStatusViewModel>();
		builder.Services.AddTransient<MedicStatusViewModel>();
		builder.Services.AddTransient<SettingsViewModel>();
		builder.Services.AddTransient<AvailabilityScheduleViewModel>();

		// Pages
		builder.Services.AddTransient<HelpPage>();
		builder.Services.AddTransient<RequestHelpPage>();
		builder.Services.AddTransient<MedicViewPage>();
		builder.Services.AddTransient<SignUpPage>();
		builder.Services.AddTransient<SignInPage>();
		builder.Services.AddTransient<AuthenticationPage>();
		builder.Services.AddTransient<ProfilePage>();
		builder.Services.AddTransient<RequesterStatusPage>();
		builder.Services.AddTransient<MedicStatusPage>();
		builder.Services.AddTransient<SettingsPage>();
		builder.Services.AddTransient<AvailabilitySchedulePage>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

#if ANDROID
		Microsoft.Maui.Handlers.SwitchHandler.Mapper.AppendToMapping(nameof(ISwitch.ThumbColor), (handler, view) => ApplyAndroidSwitchColors(handler.PlatformView, view));
		Microsoft.Maui.Handlers.SwitchHandler.Mapper.AppendToMapping(nameof(ISwitch.TrackColor), (handler, view) => ApplyAndroidSwitchColors(handler.PlatformView, view));
		Microsoft.Maui.Handlers.SwitchHandler.Mapper.AppendToMapping(nameof(ISwitch.IsOn), (handler, view) => ApplyAndroidSwitchColors(handler.PlatformView, view));
		Microsoft.Maui.Handlers.TimePickerHandler.Mapper.AppendToMapping(nameof(ITimePicker.Time), (handler, view) => ApplyAndroidTimePickerFormat(handler.PlatformView, view));
		Microsoft.Maui.Handlers.TimePickerHandler.Mapper.AppendToMapping(nameof(ITimePicker.Format), (handler, view) => ApplyAndroidTimePickerFormat(handler.PlatformView, view));
#endif

		return builder.Build();
	}

#if ANDROID
	private static void ApplyAndroidSwitchColors(AndroidX.AppCompat.Widget.SwitchCompat platformView, ISwitch view)
	{
		var states = new int[][]
		{
			[global::Android.Resource.Attribute.StateChecked],
			[]
		};

		var onTrackColor = view.TrackColor is not null
			? Microsoft.Maui.Platform.ColorExtensions.ToPlatform(view.TrackColor).ToArgb()
			: global::Android.Graphics.Color.ParseColor("#15803D").ToArgb();
		var offTrackColor = global::Android.Graphics.Color.ParseColor("#CBD5E1").ToArgb();
		var onThumbColor = global::Android.Graphics.Color.White.ToArgb();
		var offThumbColor = global::Android.Graphics.Color.ParseColor("#64748B").ToArgb();

		platformView.TrackTintList = new global::Android.Content.Res.ColorStateList(states, [onTrackColor, offTrackColor]);
		platformView.ThumbTintList = new global::Android.Content.Res.ColorStateList(states, [onThumbColor, offThumbColor]);
	}

	private static void ApplyAndroidTimePickerFormat(global::Android.Widget.EditText platformView, ITimePicker view)
	{
		TimeSpan? time = view.Time;
		var dt = DateTime.Today.Add(time ?? TimeSpan.Zero);
		var format = string.IsNullOrWhiteSpace(view.Format) ? "t" : view.Format;
		platformView.Text = dt.ToString(format, NearAid.Resources.Strings.AppResources.Culture);
	}
#endif
}
