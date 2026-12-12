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

		return builder.Build();
	}
}
