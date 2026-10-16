using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace ValueSerializerPolicy;

public static class Edges
{
    public static int ConstructorPolicy() => Caller.Control() == 31 && ConstructorCore() ? 31 : 0;
    public static int NullAttributePolicy() => Caller.Control() == 31 && NullAttributeCore() ? 31 : 0;
    public static int NullArgumentBeforeContextPolicy() => Caller.Control() == 31 && NullArgumentBeforeContextCore() ? 31 : 0;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool ConstructorCore() => Failure(() => ValueSerializer.GetSerializerFor(type: typeof(InvalidSerializerValue))) is ArgumentException &&
        Failure(() => ValueSerializer.GetSerializerFor(type: typeof(AbstractSerializerValue))) is ArgumentException &&
        ReferenceEquals(Failure(() => ValueSerializer.GetSerializerFor(type: typeof(ThrowingSerializerValue))), ThrowingParcelSerializer.Failure);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool NullAttributeCore()
    {
        var constructor = typeof(ValueSerializerAttribute).GetConstructor([typeof(Type)]) ?? throw new InvalidOperationException("Missing BCL attribute constructor.");
        var explicitNone = (ValueSerializerAttribute)constructor.Invoke([null]);
        var descriptor = TypeDescriptor.CreateProperty(typeof(PropertyHost), nameof(PropertyHost.Explicit), typeof(Parcel), explicitNone);
        return ValueSerializer.GetSerializerFor(descriptor: descriptor) is null;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool NullArgumentBeforeContextCore()
    {
        var context = new ExampleContext(new ContextParcelSerializer());
        Type? type = null;
        PropertyDescriptor? descriptor = null;
        var probe = new BaseProbe();
        return Failure(() => ValueSerializer.GetSerializerFor(type: type, context: context)) is ArgumentNullException &&
            Failure(() => ValueSerializer.GetSerializerFor(descriptor: descriptor, context: context)) is ArgumentNullException &&
            context.TypeCalls == 0 && context.PropertyCalls == 0 &&
            probe.FromError(value: null) is InvalidOperationException && probe.ToError(value: null, destinationType: null) is InvalidOperationException;
    }

    private static Exception? Failure(Func<object?> action)
    {
        try { _ = action(); return null; }
        catch (Exception error) { return error; }
    }
}
