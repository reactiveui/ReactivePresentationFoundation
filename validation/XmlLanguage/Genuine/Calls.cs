using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;
namespace XmlLanguageValidation;
public static class Calls
{
    public static XmlLanguage Get(string? tag) => XmlLanguage.GetLanguage(tag!);
    public static XmlLanguage Empty() => XmlLanguage.Empty;
    public static string Tag(XmlLanguage language) => language.IetfLanguageTag;
    public static string Text(XmlLanguage language) => language.ToString();
    public static CultureInfo Equivalent(XmlLanguage language) => language.GetEquivalentCulture();
    public static CultureInfo Specific(XmlLanguage language) => language.GetSpecificCulture();
    public static bool CanRead(ITypeDescriptorContext? context, Type? source) => new XmlLanguageConverter().CanConvertFrom(context, source!);
    public static bool CanWrite(ITypeDescriptorContext? context, Type? destination) => new XmlLanguageConverter().CanConvertTo(context, destination);
    public static object? Read(ITypeDescriptorContext? context, CultureInfo? culture, object? value) => new XmlLanguageConverter().ConvertFrom(context, culture, value!);
    public static object? Write(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type? destination) => new XmlLanguageConverter().ConvertTo(context, culture, value, destination!);
}
