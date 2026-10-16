using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace BooleanVisibility.Genuine;

public static class Calls
{
    public static object Forward(object? value, Type? targetType, object? parameter, CultureInfo? culture)
    {
        IValueConverter converter = new BooleanToVisibilityConverter();
        return converter.Convert(value!, targetType!, parameter!, culture!);
    }

    public static object Back(object? value, Type? targetType, object? parameter, CultureInfo? culture)
    {
        IValueConverter converter = new BooleanToVisibilityConverter();
        return converter.ConvertBack(value!, targetType!, parameter!, culture!);
    }

    public static bool RoundTrip(bool? value)
    {
        var converter = new BooleanToVisibilityConverter();
        var visibility = (Visibility)converter.Convert(value!, typeof(Visibility), null!, CultureInfo.InvariantCulture);
        return (bool)converter.ConvertBack(visibility, typeof(bool), null!, CultureInfo.InvariantCulture);
    }
}
