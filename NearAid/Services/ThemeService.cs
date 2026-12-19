namespace NearAid.Services;

/// <summary>
/// Manages runtime switching between Light and Dark themes,
/// persisted via Preferences.
/// </summary>
public static class ThemeService
{
    private const string ThemeKey = "app_theme";

    public static bool IsDarkMode =>
        string.Equals(Preferences.Default.Get(ThemeKey, "light"), "dark", StringComparison.OrdinalIgnoreCase);

    public static void ApplySavedTheme()
    {
        if (Application.Current is null)
            return;

        Application.Current.UserAppTheme = IsDarkMode ? AppTheme.Dark : AppTheme.Light;
    }

    public static void SetTheme(bool isDark)
    {
        Preferences.Default.Set(ThemeKey, isDark ? "dark" : "light");
        ApplySavedTheme();
    }

    public static void ToggleTheme() => SetTheme(!IsDarkMode);
}
