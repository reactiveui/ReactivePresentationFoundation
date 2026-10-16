using System.ComponentModel;
using System.Windows.Markup;

namespace ValueSerializerPolicy;

public static class UnknownForwarding
{
    public static object? AllReferencePositions(ValueSerializer serializer, string? text, object? value, Type? type, PropertyDescriptor? descriptor, IValueSerializerContext? context)
    {
        _ = serializer.CanConvertFromString(value: text, context: context);
        _ = serializer.CanConvertToString(value: value, context: context);
        _ = serializer.TypeReferences(value: value, context: context);
        _ = ValueSerializer.GetSerializerFor(type: type);
        _ = ValueSerializer.GetSerializerFor(type: type, context: context);
        _ = ValueSerializer.GetSerializerFor(descriptor: descriptor);
        _ = ValueSerializer.GetSerializerFor(descriptor: descriptor, context: context);
        _ = context?.GetValueSerializerFor(type: type);
        _ = context?.GetValueSerializerFor(descriptor: descriptor);
        _ = serializer.ConvertToString(value: value, context: context);
        return serializer.ConvertFromString(value: text, context: context);
    }
}
