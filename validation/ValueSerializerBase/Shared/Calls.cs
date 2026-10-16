using System.ComponentModel;
using System.Windows.Markup;

namespace ValueSerializerBaseContracts;

// SAME physical source is proposed for genuine and actual SDK builds; not yet compiled.
public static class Calls
{
    private static readonly Exception CallbackFailure = new InvalidOperationException("own-forbidden-context-or-text");

    public static int Control()
    {
        var serializer = new ProbeSerializer();
        Require(typeof(ValueSerializer).IsPublic && typeof(ValueSerializer).IsAbstract, "Existing public abstract base.");
        Require(!serializer.CanConvertFromString(value: null, context: null), "Existing base capability.");
        return 31;
    }

    public static int Defaults()
    {
        var serializer = new ProbeSerializer();
        var context = new PoisonContext();
        Require(!serializer.CanConvertFromString(value: null, context: context), "Null text is unsupported.");
        Require(!serializer.CanConvertFromString(value: "text", context: context), "Text is unsupported.");
        Require(!serializer.CanConvertToString(value: null, context: context), "Null object is unsupported.");
        Require(!serializer.CanConvertToString(value: new object(), context: context), "Object is unsupported.");
        foreach (var value in new object?[] { null, new object() })
        {
            var references = serializer.TypeReferences(value: value, context: context);
            if (references is null) throw new InvalidOperationException("Empty sequence is available.");
            using var iterator = references.GetEnumerator();
            Require(!iterator.MoveNext(), "Default sequence is empty.");
        }
        Require(context.Calls == 0, "Base defaults do not inspect the caller's context.");
        return 31;
    }

    public static int Helpers()
    {
        var serializer = new ProbeSerializer();
        var text = new ThrowingText();
        foreach (var value in new object?[] { null, "text", new object(), text })
        {
            var from = serializer.FromError(value);
            var to = serializer.ToError(value, typeof(string));
            Require(from.GetType() == typeof(NotSupportedException), "From helper returns NotSupportedException.");
            Require(to.GetType() == typeof(NotSupportedException), "To helper returns NotSupportedException.");
            Require(from.Message == FromMessage(serializer, value), "From helper preserves derived/input type message.");
            Require(to.Message == ToMessage(serializer, value, typeof(string)), "To helper preserves derived/input/destination message.");
        }
        Require(text.Calls == 0, "Helper diagnostics do not invoke input ToString.");
        return 31;
    }

    public static int Conversions()
    {
        var serializer = new ProbeSerializer();
        var context = new PoisonContext();
        foreach (var value in new string?[] { null, "text" })
        {
            var failure = Capture(() => serializer.ConvertFromString(value: value, context: context));
            Require(failure.GetType() == typeof(NotSupportedException), "Base conversion-from throws NotSupportedException.");
            Require(failure.Message == FromMessage(serializer, value), "Base conversion-from uses helper message.");
        }
        var text = new ThrowingText();
        foreach (var value in new object?[] { null, new object(), text })
        {
            var failure = Capture(() => serializer.ConvertToString(value: value, context: context));
            Require(failure.GetType() == typeof(NotSupportedException), "Base conversion-to throws NotSupportedException.");
            Require(failure.Message == ToMessage(serializer, value, typeof(string)), "Base conversion-to uses helper message.");
        }
        Require(text.Calls == 0 && context.Calls == 0, "Unsupported base conversions do not execute arbitrary callbacks.");
        return 31;
    }

    public static int NullDestination()
    {
        var serializer = new ProbeSerializer();
        foreach (var value in new object?[] { null, new object() })
        {
            var failure = Capture(() => serializer.ToError(value, destinationType: null));
            Require(failure.GetType() == typeof(ArgumentNullException), "Null helper destination throws.");
            Require(((ArgumentNullException)failure).ParamName == "destinationType", "Canonical helper ParamName.");
        }
        return 31;
    }

    public static int ExtensibilityAndIdentity()
    {
        var derived = new OwnSerializer();
        var value = new ThrowingText();
        var from = Capture(() => derived.ConvertFromString(value: "input", context: null));
        Require(ReferenceEquals(from, derived.Published), "Own serializer throws the exact returned helper exception.");
        Require(from.GetType() == typeof(NotSupportedException) && from.Message == FromMessage(derived, "input"), "Derived helper message uses actual subclass.");
        var to = Capture(() => derived.ConvertToString(value: value, context: null));
        Require(ReferenceEquals(to, derived.Published), "Own output helper exception is not wrapped.");
        Require(to.GetType() == typeof(NotSupportedException) && to.Message == ToMessage(derived, value, typeof(string)), "Derived output helper state.");
        Require(value.Calls == 0, "Derived failure diagnostics preserve callback authority.");
        return 31;
    }

    public static int Run()
    {
        _ = Control(); _ = Defaults(); _ = Helpers(); _ = Conversions();
        _ = NullDestination(); _ = ExtensibilityAndIdentity();
        return 31;
    }

    private static string FromMessage(ValueSerializer serializer, object? value) =>
        $"'{serializer.GetType().Name}' ValueSerializer cannot convert from '{value?.GetType().FullName ?? "(null)"}'.";
    private static string ToMessage(ValueSerializer serializer, object? value, Type destination) =>
        $"'{serializer.GetType().Name}' ValueSerializer cannot convert '{value?.GetType().FullName ?? "(null)"}' to '{destination.FullName}'.";
    private static Exception Capture(Action action)
    {
        try { action(); }
        catch (Exception failure) { return failure; }
        throw new InvalidOperationException("Expected public conversion/helper exception.");
    }
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public class ProbeSerializer : ValueSerializer
    {
        public Exception FromError(object? value) => GetConvertFromException(value: value);
        public Exception ToError(object? value, Type? destinationType) => GetConvertToException(value: value, destinationType: destinationType);
    }
    public sealed class OwnSerializer : ProbeSerializer
    {
        public Exception? Published { get; private set; }
        public override object ConvertFromString(string? value, IValueSerializerContext? context)
        { Published = FromError(value); throw Published; }
        public override string ConvertToString(object? value, IValueSerializerContext? context)
        { Published = ToError(value, typeof(string)); throw Published; }
    }
    private sealed class ThrowingText
    {
        public int Calls { get; private set; }
        public override string ToString() { Calls++; throw CallbackFailure; }
    }
    private sealed class PoisonContext : IValueSerializerContext
    {
        public int Calls { get; private set; }
        public IContainer? Container => Fail<IContainer?>();
        public object? Instance => Fail<object?>();
        public PropertyDescriptor? PropertyDescriptor => Fail<PropertyDescriptor?>();
        public object? GetService(Type serviceType) => Fail<object?>();
        public bool OnComponentChanging() => Fail<bool>();
        public void OnComponentChanged() => Fail<object?>();
        public ValueSerializer GetValueSerializerFor(Type type) => Fail<ValueSerializer>();
        public ValueSerializer GetValueSerializerFor(PropertyDescriptor descriptor) => Fail<ValueSerializer>();
        private T Fail<T>() { Calls++; throw CallbackFailure; }
    }
}
