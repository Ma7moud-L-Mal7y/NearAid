using System.Globalization;
using NearAid.Shared.Constants;

namespace NearAid.Services;

/// <summary>
/// Manages runtime switching between English ("en", LTR) and Arabic ("ar", RTL),
/// persisted via Preferences just like a Light/Dark theme switch.
/// Keeps the user on the exact same page when toggling languages.
/// </summary>
public static class LocalizationService
{
    private const string LanguageKey = "app_language";

    public static string CurrentLanguage => Preferences.Default.Get(LanguageKey, "en");
    public static bool IsArabic => string.Equals(CurrentLanguage, "ar", StringComparison.OrdinalIgnoreCase);
    public static string ToggleButtonLabel => IsArabic ? "EN" : "عربي";

    public static FlowDirection CurrentFlowDirection =>
        IsArabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    public static void ApplySavedLanguage()
    {
        var code = CurrentLanguage;
        var culture = new CultureInfo(code);
        Resources.Strings.AppResources.Culture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
#if ANDROID
        var javaLocale = new Java.Util.Locale(code);
        Java.Util.Locale.Default = javaLocale;
#endif
    }

    public static Task ToggleLanguageAsync() =>
        SetLanguageAsync(IsArabic ? "en" : "ar", reloadShell: true);

    public static async Task SetLanguageAsync(string languageCode, bool reloadShell = true)
    {
        var normalized = string.Equals(languageCode, "ar", StringComparison.OrdinalIgnoreCase) ? "ar" : "en";
        Preferences.Default.Set(LanguageKey, normalized);
        ApplySavedLanguage();

        if (!reloadShell || Application.Current is null)
            return;

        // Capture the current Shell route BEFORE recreating AppShell so we stay on the exact same page.
        var previousLocation = Shell.Current?.CurrentState?.Location?.OriginalString;

        var services = IPlatformApplication.Current?.Services;
        var session = services?.GetService<ISessionService>();
        if (session is not null)
            await session.LoadSessionAsync();

        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            var newShell = new AppShell
            {
                FlowDirection = CurrentFlowDirection
            };

            if (Application.Current.Windows.Count > 0)
            {
                Application.Current.Windows[0].Page = newShell;
            }

            // Pick the fallback home route only if we don't have a valid previous location.
            string fallbackRoute;
            if (session?.IsSignedIn != true)
                fallbackRoute = $"//{Routes.SignIn}";
            else if (session.Role == AppRoles.Medic)
                fallbackRoute = $"//{Routes.MedicView}";
            else
                fallbackRoute = $"//{Routes.Help}";

            var targetRoute = !string.IsNullOrWhiteSpace(previousLocation)
                ? previousLocation
                : fallbackRoute;

            try
            {
                await newShell.GoToAsync(targetRoute, animate: false);
            }
            catch
            {
                await newShell.GoToAsync(fallbackRoute, animate: false);
            }
        });
    }
}
