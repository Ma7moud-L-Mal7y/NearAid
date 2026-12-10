using Microsoft.Extensions.Logging;
using NearAid.Services;
using NearAid.ViewModels;
using NearAid.Views;

namespace NearAid;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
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

		// Student C – M2: SignalR real-time connection and FCM device token registration
		builder.Services.AddSingleton<ISignalRService, SignalRService>();
		builder.Services.AddSingleton<IDeviceTokenService, DeviceTokenService>();

		// ViewModels
		builder.Services.AddTransient<HelpViewModel>();
		builder.Services.AddTransient<MedicViewViewModel>();
		builder.Services.AddTransient<SignUpViewModel>();
		builder.Services.AddTransient<SignInViewModel>();
		builder.Services.AddTransient<AuthenticationViewModel>();
		builder.Services.AddTransient<ProfileViewModel>();
		builder.Services.AddTransient<RequesterStatusViewModel>();
		builder.Services.AddTransient<MedicStatusViewModel>();

		// Pages
		builder.Services.AddTransient<HelpPage>();
		builder.Services.AddTransient<MedicViewPage>();
		builder.Services.AddTransient<SignUpPage>();
		builder.Services.AddTransient<SignInPage>();
		builder.Services.AddTransient<AuthenticationPage>();
		builder.Services.AddTransient<ProfilePage>();
		builder.Services.AddTransient<RequesterStatusPage>();
		builder.Services.AddTransient<MedicStatusPage>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
