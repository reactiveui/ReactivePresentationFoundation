using System.ComponentModel;
using System.Windows.Input;
using System.Windows.Markup;
namespace ModifierKeysSerializerValidation;
public static class Calls
{
    public static ModifierKeysValueSerializer Serializer() => new();
    public static bool CanRead(string? value, IValueSerializerContext? context) => Serializer().CanConvertFromString(value: value, context: context);
    public static bool CanWrite(object? value, IValueSerializerContext? context) => Serializer().CanConvertToString(value: value, context: context);
    public static object? Read(string? value, IValueSerializerContext? context) => Serializer().ConvertFromString(value: value, context: context);
    public static string? Write(object? value, IValueSerializerContext? context) => Serializer().ConvertToString(value: value, context: context);
    public static ValueSerializer? Discover() => ValueSerializer.GetSerializerFor(typeof(ModifierKeys));
    public static TypeConverter Converter() => TypeDescriptor.GetConverter(typeof(ModifierKeys));
}
