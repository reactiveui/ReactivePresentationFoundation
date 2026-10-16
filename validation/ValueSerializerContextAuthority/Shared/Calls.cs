using System.ComponentModel;
using System.Windows.Markup;

namespace ValueSerializerContextContracts;

// One physical consumer source proposed for both genuine and actual SDK builds.
public static class Calls
{
    public static int Control()
    {
        Require(typeof(ValueSerializer).IsAbstract && typeof(IValueSerializerContext).IsInterface, "Existing contracts.");
        Require(Capture(() => ValueSerializer.GetSerializerFor(type: (Type?)null)) is ArgumentNullException { ParamName: "type" }, "Ordinary null type validation.");
        Require(Capture(() => ValueSerializer.GetSerializerFor(descriptor: (PropertyDescriptor?)null)) is ArgumentNullException { ParamName: "descriptor" }, "Ordinary null property validation.");
        var text = new string('p', 3);
        var serializer = ValueSerializer.GetSerializerFor(type: typeof(string));
        if (serializer is null) throw new InvalidOperationException("Existing string serializer.");
        Require(ReferenceEquals(serializer.ConvertFromString(value: text, context: null), text), "Actual string identity roundtrip.");
        return 31;
    }

    public static int NullTypeOverride()
    {
        Type? type = null;
        var selected = new MarkerSerializer();
        var context = new OwnContext { Selected = selected };
        Require(ReferenceEquals(ValueSerializer.GetSerializerFor(type: type, context: context), selected), "Context authorizes null type with exact selected instance.");
        Require(context.TypeCalls == 1 && context.PropertyCalls == 0 && context.OtherCalls == 0, "Exactly one type override.");
        return 31;
    }

    public static int NullPropertyOverride()
    {
        PropertyDescriptor? descriptor = null;
        var selected = new MarkerSerializer();
        var context = new OwnContext { Selected = selected };
        Require(ReferenceEquals(ValueSerializer.GetSerializerFor(descriptor: descriptor, context: context), selected), "Context authorizes null property with exact selected instance.");
        Require(context.TypeCalls == 0 && context.PropertyCalls == 1 && context.OtherCalls == 0, "Exactly one property override.");
        return 31;
    }

    public static int NonnullFallback()
    {
        var context = new OwnContext();
        Require(ValueSerializer.GetSerializerFor(type: typeof(AttributedValue), context: context) is MarkerSerializer, "Null type override falls through to real type attribute.");
        Require(ValueSerializer.GetSerializerFor(descriptor: ActualProperty(), context: context) is PropertySerializer, "Null property override falls through to real property attribute.");
        Require(context.TypeCalls == 1 && context.PropertyCalls == 1 && context.OtherCalls == 0, "Fallback asks each override once.");
        return 31;
    }

    public static int OriginalThrow()
    {
        var original = new InvalidOperationException("own-context-selection");
        var context = new OwnContext { BeforeSelection = () => throw original };
        Require(ReferenceEquals(Capture(() => ValueSerializer.GetSerializerFor(type: typeof(AttributedValue), context: context)), original), "Original type callback exception.");
        Require(ReferenceEquals(Capture(() => ValueSerializer.GetSerializerFor(descriptor: ActualProperty(), context: context)), original), "Original property callback exception.");
        Require(context.TypeCalls == 1 && context.PropertyCalls == 1 && context.OtherCalls == 0, "Throw does not retry or ask services.");
        return 31;
    }

    public static int BoundedReentry()
    {
        var selected = new MarkerSerializer();
        var nested = false;
        var context = new OwnContext
        {
            Selected = selected,
            BeforeSelection = () =>
            {
                var text = new string('r', 4);
                var serializer = ValueSerializer.GetSerializerFor(type: typeof(string));
                if (serializer is null) throw new InvalidOperationException("Nested ordinary lookup.");
                nested = ReferenceEquals(serializer.ConvertFromString(value: text, context: null), text);
            },
        };
        Require(ReferenceEquals(ValueSerializer.GetSerializerFor(type: typeof(AttributedValue), context: context), selected), "Outer exact selected instance.");
        Require(nested && context.TypeCalls == 1 && context.PropertyCalls == 0 && context.OtherCalls == 0, "Nested ordinary lookup does not retry outer context.");
        return 31;
    }

    public static int Run()
    {
        _ = Control(); _ = NullTypeOverride(); _ = NullPropertyOverride();
        _ = NonnullFallback(); _ = OriginalThrow(); _ = BoundedReentry();
        return 31;
    }

    private static PropertyDescriptor ActualProperty() => TypeDescriptor.GetProperties(typeof(PropertyHost))[nameof(PropertyHost.Value)]
        ?? throw new InvalidOperationException("Real public property descriptor.");
    private static Exception? Capture(Action action)
    {
        try { action(); return null; }
        catch (Exception error) { return error; }
    }
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
    public class MarkerSerializer : ValueSerializer;
    public sealed class PropertySerializer : MarkerSerializer;
    [ValueSerializer(typeof(MarkerSerializer))] public sealed class AttributedValue;
    public sealed class PropertyHost
    {
        [ValueSerializer(typeof(PropertySerializer))] public AttributedValue? Value { get; set; }
    }
    public sealed class OwnContext : IValueSerializerContext
    {
        public ValueSerializer? Selected { get; set; }
        public Action? BeforeSelection { get; set; }
        public int TypeCalls { get; private set; }
        public int PropertyCalls { get; private set; }
        public int OtherCalls { get; private set; }
        public IContainer? Container { get { OtherCalls++; return null; } }
        public object? Instance { get { OtherCalls++; return null; } }
        public PropertyDescriptor? PropertyDescriptor { get { OtherCalls++; return null; } }
        public object? GetService(Type serviceType) { OtherCalls++; return null; }
        public bool OnComponentChanging() { OtherCalls++; return true; }
        public void OnComponentChanged() { OtherCalls++; }
        public ValueSerializer? GetValueSerializerFor(Type? type)
        { TypeCalls++; BeforeSelection?.Invoke(); return Selected; }
        public ValueSerializer? GetValueSerializerFor(PropertyDescriptor? descriptor)
        { PropertyCalls++; BeforeSelection?.Invoke(); return Selected; }
    }
}
