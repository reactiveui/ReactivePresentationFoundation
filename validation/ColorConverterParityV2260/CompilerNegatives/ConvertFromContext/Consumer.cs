using System.Globalization;
using System.Windows.Media;

public static class Consumer
{
    public static object Run(ColorConverter converter) =>
        converter.ConvertFrom(context: null, culture: CultureInfo.InvariantCulture, value: "Red");
}
