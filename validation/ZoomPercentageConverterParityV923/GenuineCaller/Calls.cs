using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Documents;

public static class ZoomPercentageConverterReferenceCalls
{
    public static string Run()
    {
        var prior = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            IValueConverter converter = new ZoomPercentageConverter();
            if (!Equals(converter.Convert(12.345, typeof(string), null!, CultureInfo.GetCultureInfo("fr-FR")), "12.35%")
                || !Equals(converter.ConvertBack(" 12.5% ", typeof(double), null!, CultureInfo.GetCultureInfo("en-US")), 12.5)
                || !ReferenceEquals(converter.Convert(null!, typeof(string), null!, null!), DependencyProperty.UnsetValue)
                || !ReferenceEquals(converter.ConvertBack("bad", typeof(double), null!, CultureInfo.InvariantCulture), DependencyProperty.UnsetValue))
                throw new InvalidOperationException("Reference-compiled converter contract failed.");
            return "reference-converter-and-unset-identity-preserved";
        }
        finally { CultureInfo.CurrentCulture = prior; }
    }
}
