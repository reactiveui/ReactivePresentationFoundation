using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace ValueSerializerPolicy;

public static class StringContract
{
    public static int Check() => Caller.Control() == 31 && CheckCore() ? 31 : 0;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool CheckCore()
    {
        var serializer = ValueSerializer.GetSerializerFor(type: typeof(string)) ?? throw new InvalidOperationException("Missing string serializer.");
        string? missing = null;
        var text = new string('x', 7);
        var wrong = new UnsupportedValue();
        return serializer.CanConvertFromString(value: missing, context: null) && serializer.CanConvertFromString(value: text, context: null) &&
            serializer.CanConvertToString(value: missing, context: null) && serializer.CanConvertToString(value: text, context: null) &&
            !serializer.CanConvertToString(value: wrong, context: null) &&
            serializer.ConvertFromString(value: missing, context: null) is null && serializer.ConvertToString(value: missing, context: null) is null &&
            ReferenceEquals(serializer.ConvertFromString(value: text, context: null), text) && ReferenceEquals(serializer.ConvertToString(value: text, context: null), text) &&
            !serializer.TypeReferences(value: text, context: null).Any() && RejectsUnsupported(serializer, wrong) && wrong.ToStringCalls == 0;
    }

    private static bool RejectsUnsupported(ValueSerializer serializer, UnsupportedValue value)
    {
        try { _ = serializer.ConvertToString(value: value, context: null); return false; }
        catch (InvalidOperationException) { return true; }
    }

    private sealed class UnsupportedValue
    {
        public int ToStringCalls { get; private set; }
        public override string ToString()
        {
            ToStringCalls++;
            throw new InvalidOperationException("Unsupported object must not be serialized through ToString.");
        }
    }
}
