using System.ComponentModel;
using System.Globalization;
using System.Windows;
namespace CultureInfoIetfValidation;
public static class Calls
{
    public static Type ConverterType => typeof(CultureInfoIetfLanguageTagConverter);
    public static TypeConverter New() => new CultureInfoIetfLanguageTagConverter();
    public static bool CanRead(ITypeDescriptorContext? context, Type? source) => new CultureInfoIetfLanguageTagConverter().CanConvertFrom(context, source!);
    public static bool CanWrite(ITypeDescriptorContext? context, Type? destination) => new CultureInfoIetfLanguageTagConverter().CanConvertTo(context, destination);
    public static object? Read(ITypeDescriptorContext? context, CultureInfo? culture, object? value) => new CultureInfoIetfLanguageTagConverter().ConvertFrom(context, culture, value!);
    public static object? Write(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type? destination) => new CultureInfoIetfLanguageTagConverter().ConvertTo(context, culture, value, destination!);
}
