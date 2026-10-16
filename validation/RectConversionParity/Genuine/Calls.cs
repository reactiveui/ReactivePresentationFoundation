using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Converters;
using System.Windows.Markup;
namespace RectConversionValidation;
public static class Calls
{
    public static RectConverter Converter() => new();
    public static RectValueSerializer Serializer() => new();
    public static Rect Parse(string? source) => Rect.Parse(source: source);
    public static bool CanFrom(Type? source, ITypeDescriptorContext? context) => Converter().CanConvertFrom(context: context, sourceType: source!);
    public static bool CanTo(Type? destination, ITypeDescriptorContext? context) => Converter().CanConvertTo(context: context, destinationType: destination);
    public static object? From(object? value, CultureInfo? culture, ITypeDescriptorContext? context) => Converter().ConvertFrom(context: context, culture: culture, value: value!);
    public static object? To(object? value, Type? destination, CultureInfo? culture, ITypeDescriptorContext? context) => Converter().ConvertTo(context: context, culture: culture, value: value, destinationType: destination!);
    public static bool CanRead(string? value, IValueSerializerContext? context) => Serializer().CanConvertFromString(value: value, context: context);
    public static bool CanWrite(object? value, IValueSerializerContext? context) => Serializer().CanConvertToString(value: value, context: context);
    public static object? Read(string? value, IValueSerializerContext? context) => Serializer().ConvertFromString(value: value, context: context);
    public static string? Write(object? value, IValueSerializerContext? context) => Serializer().ConvertToString(value: value, context: context);
    public static ValueSerializer? Discover() => ValueSerializer.GetSerializerFor(typeof(Rect));
}
