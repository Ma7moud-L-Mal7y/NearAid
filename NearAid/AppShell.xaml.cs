using NearAid.Views;

namespace NearAid;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        Routing.RegisterRoute(Routes.SignUp, typeof(SignUpPage));
        Routing.RegisterRoute(Routes.Authentication, typeof(AuthenticationPage));
        Routing.RegisterRoute(Routes.Profile, typeof(ProfilePage));
    }
}