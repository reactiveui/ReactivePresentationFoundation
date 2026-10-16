using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
using System.Windows.Markup;
namespace MouseActionValidation;
public static class Calls
{
    public static MouseActionConverter Converter() => new();
    public static MouseActionValueSerializer Serializer() => new();
    public static bool CanRead(ITypeDescriptorContext? context, Type? type) => Converter().CanConvertFrom(context: context, sourceType: type);
    public static bool CanWrite(ITypeDescriptorContext? context, Type? type) => Converter().CanConvertTo(context: context, destinationType: type);
    public static object? Read(ITypeDescriptorContext? context, CultureInfo? culture, object? source) => Converter().ConvertFrom(context: context, culture: culture, source: source);
    public static object? Write(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type? type) => Converter().ConvertTo(context: context, culture: culture, value: value, destinationType: type);
    public static bool CanDeserialize(string? value, IValueSerializerContext? context) => Serializer().CanConvertFromString(value: value, context: context);
    public static bool CanSerialize(object? value, IValueSerializerContext? context) => Serializer().CanConvertToString(value: value, context: context);
    public static object? Deserialize(string? value, IValueSerializerContext? context) => Serializer().ConvertFromString(value: value, context: context);
    public static string? Serialize(object? value, IValueSerializerContext? context) => Serializer().ConvertToString(value: value, context: context);
    public static TypeConverter DiscoverConverter() => TypeDescriptor.GetConverter(typeof(MouseAction));
    public static ValueSerializer? DiscoverSerializer() => ValueSerializer.GetSerializerFor(typeof(MouseAction));
}
