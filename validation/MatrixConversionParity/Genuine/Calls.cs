using System.ComponentModel;
using System.Globalization;
using System.Windows.Media;
using System.Windows.Media.Converters;
using System.Windows.Markup;
namespace MatrixConversionValidation;
public static class Calls
{
    public static MatrixConverter Converter() => new();
    public static MatrixValueSerializer Serializer() => new();
    public static Matrix Parse(string? source) => Matrix.Parse(source: source);
    public static string Format(Matrix value, string? format, IFormatProvider? provider) => ((IFormattable)value).ToString(format: format, formatProvider: provider);
    public static string Text(Matrix value) => value.ToString();
    public static string Text(Matrix value, IFormatProvider? provider) => value.ToString(provider: provider);
    public static bool CanFrom(Type? source, ITypeDescriptorContext? context) => Converter().CanConvertFrom(context: context, sourceType: source!);
    public static bool CanTo(Type? destination, ITypeDescriptorContext? context) => Converter().CanConvertTo(context: context, destinationType: destination);
    public static object? From(object? value, CultureInfo? culture, ITypeDescriptorContext? context) => Converter().ConvertFrom(context: context, culture: culture, value: value!);
    public static object? To(object? value, Type? destination, CultureInfo? culture, ITypeDescriptorContext? context) => Converter().ConvertTo(context: context, culture: culture, value: value, destinationType: destination!);
    public static bool CanRead(string? value, IValueSerializerContext? context) => Serializer().CanConvertFromString(value: value, context: context);
    public static bool CanWrite(object? value, IValueSerializerContext? context) => Serializer().CanConvertToString(value: value, context: context);
    public static object? Read(string? value, IValueSerializerContext? context) => Serializer().ConvertFromString(value: value, context: context);
    public static string? Write(object? value, IValueSerializerContext? context) => Serializer().ConvertToString(value: value, context: context);
    public static ValueSerializer? Discover() => ValueSerializer.GetSerializerFor(typeof(Matrix));
}
