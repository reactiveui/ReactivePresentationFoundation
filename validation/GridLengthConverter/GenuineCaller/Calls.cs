using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows;

public static class GridLengthReferenceCalls
{
    public static string Run()
    {
        TypeConverter converter = new DerivedConverter();
        var pixel = (GridLength)converter.ConvertFrom(null, CultureInfo.InvariantCulture, "2.5in")!;
        var star = (GridLength)converter.ConvertFrom(null, CultureInfo.GetCultureInfo("fr-FR"), "1,5*")!;
        var auto = (GridLength)converter.ConvertFrom(null, CultureInfo.InvariantCulture, double.NaN)!;
        var descriptor = (InstanceDescriptor)converter.ConvertTo(null, CultureInfo.InvariantCulture, star, typeof(InstanceDescriptor))!;
        var recreated = (GridLength)descriptor.Invoke()!;
        if (!converter.CanConvertFrom(null, typeof(short)) || converter.CanConvertFrom(null, typeof(byte)) || !converter.CanConvertTo(null, typeof(InstanceDescriptor))) throw new InvalidOperationException("Converter capabilities differ.");
        if (pixel.Value != 240 || pixel.GridUnitType != GridUnitType.Pixel || recreated != star || !auto.IsAuto || !descriptor.IsComplete) throw new InvalidOperationException("Reference-compiled conversion differs.");
        if (TypeDescriptor.GetConverter(typeof(GridLength)).GetType() != typeof(GridLengthConverter)) throw new InvalidOperationException("TypeDescriptor converter discovery differs.");
        return string.Join("|", converter.ConvertTo(null, CultureInfo.InvariantCulture, pixel, typeof(string)), converter.ConvertTo(null, CultureInfo.GetCultureInfo("fr-FR"), star, typeof(string)), converter.ConvertTo(null, CultureInfo.InvariantCulture, auto, typeof(string)), descriptor.MemberInfo!.ToString());
    }

    private sealed class DerivedConverter : GridLengthConverter { }
}
