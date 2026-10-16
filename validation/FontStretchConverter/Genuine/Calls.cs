using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows;

namespace FontStretchConverterValidation;

public static class Calls
{
    public static FontStretchConverter Create() => new();
    public static bool CanRead(ITypeDescriptorContext? context, Type? type) => new FontStretchConverter().CanConvertFrom(td: context, t: type);
    public static bool CanWrite(ITypeDescriptorContext? context, Type? type) => new FontStretchConverter().CanConvertTo(context: context, destinationType: type);
    public static object? Read(ITypeDescriptorContext? context, CultureInfo? culture, object? value) => new FontStretchConverter().ConvertFrom(td: context, ci: culture, value: value);
    public static object? Write(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type? type) => new FontStretchConverter().ConvertTo(context: context, culture: culture, value: value, destinationType: type);
    public static FontStretch Stretch(int value) => FontStretch.FromOpenTypeStretch(stretchValue: value);
    public static TypeConverter Discover() => TypeDescriptor.GetConverter(typeof(FontStretch));
    public static string? Text(FontStretch value) => (string?)Write(null, CultureInfo.InvariantCulture, value, typeof(string));
    public static InstanceDescriptor? Descriptor(FontStretch value) => (InstanceDescriptor?)Write(null, null, value, typeof(InstanceDescriptor));
}
