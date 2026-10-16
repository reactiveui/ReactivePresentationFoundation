using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;

namespace ValueSerializerPolicy;

[ValueSerializer(typeof(ParcelSerializer))]
public sealed record Parcel(int Units);

public class ParcelSerializer : ValueSerializer
{
    public List<string> Calls { get; } = [];
    public override bool CanConvertFromString(string? value, IValueSerializerContext? context)
    {
        Calls.Add("can-from");
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
    }

    public override bool CanConvertToString(object? value, IValueSerializerContext? context)
    {
        Calls.Add("can-to");
        return value is Parcel;
    }

    public override object ConvertFromString(string? value, IValueSerializerContext? context)
    {
        Calls.Add("from");
        return new Parcel(int.Parse(value ?? throw new FormatException("A parcel needs units."), CultureInfo.InvariantCulture));
    }

    public override string ConvertToString(object? value, IValueSerializerContext? context)
    {
        Calls.Add("to");
        return value is Parcel parcel ? parcel.Units.ToString(CultureInfo.InvariantCulture) : throw new NotSupportedException("Expected a parcel.");
    }

    public override IEnumerable<Type> TypeReferences(object? value, IValueSerializerContext? context)
    {
        Calls.Add("references");
        return [typeof(Parcel)];
    }
}

public sealed class PropertyParcelSerializer : ParcelSerializer;

public sealed class ContextParcelSerializer : ParcelSerializer;

[ValueSerializer("ValueSerializerPolicy.NamedParcelSerializer, ValueSerializer.PolicyCalls")]
public sealed record NamedParcel(int Units);

public sealed class NamedParcelSerializer : ParcelSerializer;

public sealed class PropertyHost
{
    [ValueSerializer(typeof(PropertyParcelSerializer))]
    public Parcel Explicit { get; set; } = new(1);

    public Parcel Inherited { get; set; } = new(2);

    [ValueSerializer("ValueSerializerPolicy.NamedParcelSerializer, ValueSerializer.PolicyCalls")]
    public Parcel Named { get; set; } = new(3);

    [TypeConverter(typeof(BothConverter))]
    public object ConverterBoth { get; set; } = new ConvertibleParcel(4);

    [TypeConverter(typeof(FromOnlyConverter))]
    public ConvertibleParcel ConverterFromOnly { get; set; } = new(5);

    [TypeConverter(typeof(ToOnlyConverter))]
    public ConvertibleParcel ConverterToOnly { get; set; } = new(6);
}

public sealed class ExampleContext(ValueSerializer? serializer, PropertyDescriptor? descriptor = null) : IValueSerializerContext
{
    public int TypeCalls { get; private set; }
    public int PropertyCalls { get; private set; }
    public IContainer? Container => null;
    public object? Instance => null;
    public PropertyDescriptor? PropertyDescriptor => descriptor;
    public object? GetService(Type serviceType) => serviceType == typeof(IValueSerializerContext) ? this : null;
    public bool OnComponentChanging() => true;
    public void OnComponentChanged() { }
    public ValueSerializer? GetValueSerializerFor(Type? type)
    {
        TypeCalls++;
        return serializer;
    }

    public ValueSerializer? GetValueSerializerFor(PropertyDescriptor? property)
    {
        PropertyCalls++;
        return serializer;
    }
}

public sealed class BaseProbe : ValueSerializer
{
    public Exception FromError(object? value) => GetConvertFromException(value: value);
    public Exception ToError(object? value, Type? destinationType) => GetConvertToException(value: value, destinationType: destinationType);
}

[ValueSerializer(typeof(string))]
public sealed class InvalidSerializerValue;

[ValueSerializer(typeof(AbstractParcelSerializer))]
public sealed class AbstractSerializerValue;

public abstract class AbstractParcelSerializer : ValueSerializer;

[ValueSerializer(typeof(ThrowingParcelSerializer))]
public sealed class ThrowingSerializerValue;

public sealed class ThrowingParcelSerializer : ValueSerializer
{
    public static Exception Failure { get; } = new InvalidOperationException("serializer-constructor");
    public ThrowingParcelSerializer() => throw Failure;
}
