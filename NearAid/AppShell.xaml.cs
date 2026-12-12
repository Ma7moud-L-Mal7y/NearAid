using NearAid.Views;

namespace NearAid;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        Routing.RegisterRoute(Routes.SignUp, typeof(SignUpPage));
        Routing.RegisterRoute(Routes.SignIn, typeof(SignInPage));
        Routing.RegisterRoute(Routes.Authentication, typeof(AuthenticationPage));
        Routing.RegisterRoute(Routes.Profile, typeof(ProfilePage));
        Routing.RegisterRoute(Routes.RequestHelp, typeof(RequestHelpPage));
        Routing.RegisterRoute(Routes.RequesterStatus, typeof(RequesterStatusPage));
        Routing.RegisterRoute(Routes.MedicStatus, typeof(MedicStatusPage));
        Routing.RegisterRoute(Routes.Settings, typeof(SettingsPage));
        Routing.RegisterRoute(Routes.AvailabilitySchedule, typeof(AvailabilitySchedulePage));
    }
}