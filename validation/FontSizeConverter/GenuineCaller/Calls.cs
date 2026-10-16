using System.ComponentModel;
using System.Globalization;
using System.Windows;
public static class FontSizeReferenceCalls
{
    public static string Run()
    {
        TypeConverter converter = new FontSizeConverter();
        var culture = CultureInfo.GetCultureInfo("fr-FR");
        return string.Join("|", converter.CanConvertFrom(typeof(string)), converter.CanConvertFrom(typeof(float)), converter.CanConvertFrom(typeof(decimal)), converter.CanConvertTo(typeof(string)), converter.CanConvertTo(typeof(double)), ((double)converter.ConvertFrom(null,culture,"12,5pt")!).ToString("R",CultureInfo.InvariantCulture), converter.ConvertTo(null,culture,12.5d,typeof(string)), converter.ConvertTo(null,culture,12.5d,typeof(int)));
    }
}
