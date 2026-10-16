using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows;

namespace FontStyleConverterValidation;

public static class Calls
{
    public static FontStyleConverter Create() => new();
    public static bool CanRead(ITypeDescriptorContext? context, Type? type) => new FontStyleConverter().CanConvertFrom(td: context, t: type);
    public static bool CanWrite(ITypeDescriptorContext? context, Type? type) => new FontStyleConverter().CanConvertTo(context: context, destinationType: type);
    public static object? Read(ITypeDescriptorContext? context, CultureInfo? culture, object? value) => new FontStyleConverter().ConvertFrom(td: context, ci: culture, value: value);
    public static object? Write(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type? type) => new FontStyleConverter().ConvertTo(context: context, culture: culture, value: value, destinationType: type);
    public static FontStyle Normal() => FontStyles.Normal;
    public static FontStyle Italic() => FontStyles.Italic;
    public static FontStyle Oblique() => FontStyles.Oblique;
    public static TypeConverter Discover() => TypeDescriptor.GetConverter(typeof(FontStyle));
    public static string? Text(FontStyle value) => (string?)Write(null, CultureInfo.InvariantCulture, value, typeof(string));
    public static InstanceDescriptor? Descriptor(FontStyle value) => (InstanceDescriptor?)Write(null, null, value, typeof(InstanceDescriptor));
}
