using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
namespace ModifierKeysValidation;
public static class Calls
{
    public static ModifierKeysConverter Converter() => new();
    public static bool CanRead(ITypeDescriptorContext? context, Type? type) => Converter().CanConvertFrom(context: context, sourceType: type);
    public static bool CanWrite(ITypeDescriptorContext? context, Type? type) => Converter().CanConvertTo(context: context, destinationType: type);
    public static object? Read(ITypeDescriptorContext? context, CultureInfo? culture, object? source) => Converter().ConvertFrom(context: context, culture: culture, source: source);
    public static object? Write(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type? type) => Converter().ConvertTo(context: context, culture: culture, value: value, destinationType: type);
    public static bool IsDefined(ModifierKeys value) => ModifierKeysConverter.IsDefinedModifierKeys(modifierKeys: value);
    public static TypeConverter Discover() => TypeDescriptor.GetConverter(typeof(ModifierKeys));
}
