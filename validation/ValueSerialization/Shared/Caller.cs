using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Markup;

namespace ValueSerializerPolicy;

public static class Caller
{
    public static int Control()
    {
        var owner = new FrameworkElement();
        owner.SetValue(dp: FrameworkElement.DataContextProperty, value: "policy-control");
        return owner.CheckAccess() && Equals(owner.GetValue(dp: FrameworkElement.DataContextProperty), "policy-control") ? 31 : 0;
    }

    public static int DirectExample() => Run(DirectExampleCore);
    public static int ContextExample() => Run(ContextExampleCore);
    public static int BaseContract() => Run(BaseContractCore);
    public static int DiscoveryContract() => Run(DiscoveryContractCore);
    public static int NullContract() => Run(NullContractCore);
    public static int ConverterContract() => Run(ConverterContractCore);
    public static int IntrinsicPolicy() => Run(IntrinsicPolicyCore);

    private static int Run(Func<bool> action) => Control() == 31 && action() ? 31 : 0;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool DirectExampleCore()
    {
        ValueSerializer serializer = new ParcelSerializer();
        var input = new Parcel(37);
        var valid = serializer.CanConvertToString(value: input, context: null) && serializer.CanConvertFromString(value: "37", context: null) &&
            serializer.ConvertToString(value: input, context: null) == "37" && Equals(serializer.ConvertFromString(value: "37", context: null), input) &&
            serializer.TypeReferences(value: input, context: null).SequenceEqual([typeof(Parcel)]);
        return valid && ((ParcelSerializer)serializer).Calls.SequenceEqual(["can-to", "can-from", "to", "from", "references"]);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool ContextExampleCore()
    {
        var selected = new ContextParcelSerializer();
        var descriptor = Property(nameof(PropertyHost.Explicit));
        var context = new ExampleContext(selected, descriptor);
        var typeSerializer = ValueSerializer.GetSerializerFor(type: typeof(Parcel), context: context);
        var propertySerializer = ValueSerializer.GetSerializerFor(descriptor: descriptor, context: context);
        return ReferenceEquals(typeSerializer, selected) && ReferenceEquals(propertySerializer, selected) &&
            propertySerializer.ConvertToString(value: new Parcel(11), context: context) == "11" &&
            context.TypeCalls == 1 && context.PropertyCalls == 1 && ReferenceEquals(context.GetService(typeof(IValueSerializerContext)), context);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool BaseContractCore()
    {
        var probe = new BaseProbe();
        ValueSerializer serializer = probe;
        return !serializer.CanConvertFromString(value: null, context: null) && !serializer.CanConvertToString(value: null, context: null) &&
            IsFailure<NotSupportedException>(() => serializer.ConvertFromString(value: "unsupported", context: null)) &&
            IsFailure<NotSupportedException>(() => serializer.ConvertToString(value: new object(), context: null)) &&
            probe.FromError(value: "unsupported") is InvalidOperationException && probe.ToError(value: "unsupported", destinationType: typeof(string)) is InvalidOperationException &&
            !serializer.TypeReferences(value: null, context: null).Any();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool DiscoveryContractCore()
    {
        var context = new ExampleContext(null);
        return ValueSerializer.GetSerializerFor(type: typeof(Parcel)) is ParcelSerializer &&
            ValueSerializer.GetSerializerFor(type: typeof(NamedParcel)) is NamedParcelSerializer &&
            ValueSerializer.GetSerializerFor(descriptor: Property(nameof(PropertyHost.Explicit))) is PropertyParcelSerializer &&
            ValueSerializer.GetSerializerFor(descriptor: Property(nameof(PropertyHost.Inherited))) is ParcelSerializer &&
            ValueSerializer.GetSerializerFor(descriptor: Property(nameof(PropertyHost.Named))) is NamedParcelSerializer &&
            ValueSerializer.GetSerializerFor(type: typeof(Parcel), context: context) is ParcelSerializer &&
            ValueSerializer.GetSerializerFor(descriptor: Property(nameof(PropertyHost.Explicit)), context: context) is PropertyParcelSerializer &&
            ValueSerializer.GetSerializerFor(type: typeof(Parcel), context: null) is ParcelSerializer &&
            ValueSerializer.GetSerializerFor(descriptor: Property(nameof(PropertyHost.Explicit)), context: null) is PropertyParcelSerializer &&
            ValueSerializer.GetSerializerFor(type: typeof(object)) is null && context.TypeCalls == 1 && context.PropertyCalls == 1;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool NullContractCore()
    {
        Type? type = null;
        PropertyDescriptor? descriptor = null;
        IValueSerializerContext? context = null;
        ValueSerializer serializer = new ParcelSerializer();
        string? value = null;
        object? item = null;
        return IsFailure<ArgumentNullException>(() => ValueSerializer.GetSerializerFor(type: type)) &&
            IsFailure<ArgumentNullException>(() => ValueSerializer.GetSerializerFor(type: type, context: context)) &&
            IsFailure<ArgumentNullException>(() => ValueSerializer.GetSerializerFor(descriptor: descriptor)) &&
            IsFailure<ArgumentNullException>(() => ValueSerializer.GetSerializerFor(descriptor: descriptor, context: context)) &&
            !serializer.CanConvertFromString(value: value, context: context) && !serializer.CanConvertToString(value: item, context: context) &&
            serializer.TypeReferences(value: item, context: context).SequenceEqual([typeof(Parcel)]);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool ConverterContractCore()
    {
        BothConverter.ResetCalls();
        var serializer = ValueSerializer.GetSerializerFor(type: typeof(ConvertibleParcel));
        var propertySerializer = ValueSerializer.GetSerializerFor(descriptor: Property(nameof(PropertyHost.ConverterBoth)));
        return BothConverter.ConversionCalls == 0 && serializer is not null && serializer.CanConvertFromString(value: "14", context: null) && serializer.CanConvertToString(value: new ConvertibleParcel(14), context: null) &&
            Equals(serializer.ConvertFromString(value: "14", context: null), new ConvertibleParcel(14)) && serializer.ConvertToString(value: new ConvertibleParcel(14), context: null) == "14" &&
            propertySerializer is not null && propertySerializer.ConvertToString(value: new ConvertibleParcel(14), context: null) == "14" &&
            ValueSerializer.GetSerializerFor(type: typeof(FromOnlyParcel)) is null && ValueSerializer.GetSerializerFor(type: typeof(ToOnlyParcel)) is null &&
            ValueSerializer.GetSerializerFor(descriptor: Property(nameof(PropertyHost.ConverterFromOnly))) is null &&
            ValueSerializer.GetSerializerFor(descriptor: Property(nameof(PropertyHost.ConverterToOnly))) is null;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IntrinsicPolicyCore() => ValueSerializer.GetSerializerFor(type: typeof(int)) is null && ValueSerializer.GetSerializerFor(type: typeof(bool)) is null && ValueSerializer.GetSerializerFor(type: typeof(double)) is null && ValueSerializer.GetSerializerFor(type: typeof(Uri)) is null && ValueSerializer.GetSerializerFor(type: typeof(DayOfWeek)) is null && ValueSerializer.GetSerializerFor(type: typeof(string)) is not null;

    private static PropertyDescriptor Property(string name) => TypeDescriptor.GetProperties(typeof(PropertyHost))[name] ?? throw new InvalidOperationException(name);
    private static bool IsFailure<T>(Func<object?> action) where T : Exception
    {
        try { _ = action(); return false; }
        catch (T) { return true; }
    }
}
