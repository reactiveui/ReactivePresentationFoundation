using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows;
public static class LengthReferenceCalls
{
    public static string Run()
    {
        TypeConverter converter = new LengthConverter();
        var culture = CultureInfo.GetCultureInfo("fr-FR");
        var descriptor = (InstanceDescriptor)converter.ConvertTo(null, culture, 12.5d, typeof(InstanceDescriptor))!;
        return string.Join("|", converter.CanConvertFrom(typeof(string)), converter.CanConvertFrom(typeof(byte)), converter.CanConvertFrom(typeof(decimal)), converter.CanConvertTo(typeof(string)), converter.CanConvertTo(typeof(double)), ((double)converter.ConvertFrom(null,culture,"12,5pt")!).ToString("R",CultureInfo.InvariantCulture), converter.ConvertTo(null,culture,12.5d,typeof(string)), converter.ConvertTo(null,culture,double.NaN,typeof(string)), descriptor.MemberInfo is null, descriptor.Arguments.Cast<double>().Single().ToString(CultureInfo.InvariantCulture));
    }
}
