using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

public static class MenuScrollingVisibilityConverterReferenceCalls
{
    public static string Run()
    {
        IMultiValueConverter converter = new MenuScrollingVisibilityConverter();
        if (!Equals(converter.Convert([Visibility.Visible, 0.0, 200.0, 100.0], null!, "0", CultureInfo.GetCultureInfo("fr-FR")), Visibility.Collapsed)
            || !Equals(converter.Convert([Visibility.Visible, 50.0, 200.0, 100.0], null!, 0.0, null!), Visibility.Visible)
            || !ReferenceEquals(converter.Convert(null!, null!, null!, null!), DependencyProperty.UnsetValue)
            || !ReferenceEquals(converter.ConvertBack(null!, null!, null!, null!)[0], Binding.DoNothing))
            throw new InvalidOperationException("Reference-compiled converter contract failed.");
        return "reference-converter-and-unset-identity-preserved";
    }
}
