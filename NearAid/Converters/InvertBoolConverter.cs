using System.Globalization;

namespace NearAid.Converters;

/// <summary>
/// Inverts a boolean value. Used in XAML to show/hide elements
/// based on the negation of a binding (e.g. IsVisible when NOT IsEnRoute).
/// </summary>
public class InvertBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is bool b ? !b : value!;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is bool b ? !b : value!;
}
