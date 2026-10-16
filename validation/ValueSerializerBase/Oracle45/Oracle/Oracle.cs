using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows.Markup;

namespace ValueSerializerAdmission;

// SOURCE ONLY. No policy assertion or product algorithm is embedded in this oracle.
public static class Oracle
{
    internal static readonly List<string> Trace = [];
    internal static readonly Exception Sentinel = new ProbeException("own-public-callback");
    private static readonly EmptySerializer Empty = new();

    public static object Run(string caseId, string expectedPath, string expectedSha)
    {
        var assembly = typeof(ValueSerializer).Assembly;
        var actualPath = Path.GetFullPath(assembly.Location);
        var actualSha = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actualPath)));
        if (actualPath != Path.GetFullPath(expectedPath) || actualSha != expectedSha
            || assembly.GetCustomAttributesData().Any(attribute =>
                attribute.AttributeType.FullName == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute"))
        {
            throw new InvalidOperationException("Official implementation path/hash/reference guard failed.");
        }

        Trace.Clear();
        var context = new Context();
        object observation = caseId switch
        {
            "healthy:base" => Capture(() => Empty.CanConvertFromString("probe", context)),
            "healthy:factory" => Capture(() => ValueSerializer.GetSerializerFor(typeof(Attributed))),
            "base:can-from-null" => Capture(() => Empty.CanConvertFromString(null!, context)),
            "base:can-to-null" => Capture(() => Empty.CanConvertToString(null!, context)),
            "base:can-to-object" => Capture(() => Empty.CanConvertToString(new object(), context)),
            "base:from-null" => Capture(() => Empty.ConvertFromString(null!, context)),
            "base:from-text" => Capture(() => Empty.ConvertFromString("probe", context)),
            "base:to-null" => Capture(() => Empty.ConvertToString(null!, context)),
            "base:to-object" => Capture(() => Empty.ConvertToString(new object(), context)),
            "base:references-null" => Capture(() => References(Empty.TypeReferences(null!, context))),
            "base:references-object" => Capture(() => References(Empty.TypeReferences(new object(), context))),
            "base:helper-from-null" => Capture(() => Empty.FromError(null!)),
            "base:helper-from-object" => Capture(() => Empty.FromError(new object())),
            "base:helper-to-null" => Capture(() => Empty.ToError(null!, typeof(string))),
            "base:helper-to-object" => Capture(() => Empty.ToError(new object(), typeof(string))),
            "base:helper-to-null-destination" => Capture(() => Empty.ToError(new object(), null!)),
            "type:string" => Capture(() => Exercise(ValueSerializer.GetSerializerFor(typeof(string)), "probe", context)),
            "type:datetime" => Capture(() => ValueSerializer.GetSerializerFor(typeof(DateTime))),
            "type:int" => Capture(() => ValueSerializer.GetSerializerFor(typeof(int))),
            "type:object" => Capture(() => ValueSerializer.GetSerializerFor(typeof(object))),
            "type:attributed" => Capture(() => ValueSerializer.GetSerializerFor(typeof(Attributed))),
            "type:null-attribute" => Capture(() => ValueSerializer.GetSerializerFor(typeof(NullAttributed))),
            "type:wrong-attribute" => Capture(() => ValueSerializer.GetSerializerFor(typeof(WrongAttributed))),
            "type:throwing-ctor" => Capture(() => ValueSerializer.GetSerializerFor(typeof(ThrowAttributed))),
            "type:null" => Capture(() => ValueSerializer.GetSerializerFor((Type)null!)),
            "property:null" => Capture(() => ValueSerializer.GetSerializerFor((PropertyDescriptor)null!)),
            "context:type-return" => ContextSelection(context, "type", "return"),
            "context:type-fallback" => ContextSelection(context, "type", "fallback"),
            "context:type-throw" => ContextSelection(context, "type", "throw"),
            "context:type-null" => ContextSelection(context, "null-type", "return"),
            "context:property-return" => ContextSelection(context, "property", "return"),
            "context:property-fallback" => ContextSelection(context, "property", "fallback"),
            "context:property-throw" => ContextSelection(context, "property", "throw"),
            "context:property-null" => ContextSelection(context, "null-property", "return"),
            "context:type-reenter" => ContextSelection(context, "type", "reenter"),
            "property:serializer" => Capture(() => ValueSerializer.GetSerializerFor(Property(nameof(Properties.Explicit)))),
            "property:type-only" => Capture(() => ValueSerializer.GetSerializerFor(Property(nameof(Properties.TypeOnly)))),
            "property:converter" => Capture(() => ValueSerializer.GetSerializerFor(Property(nameof(Properties.Converted)))),
            "property:serializer-over-converter" => Capture(() => ValueSerializer.GetSerializerFor(Property(nameof(Properties.Both)))),
            "converter:both" => Capture(() => ValueSerializer.GetSerializerFor(typeof(BothConverted))),
            "converter:from-only" => Capture(() => ValueSerializer.GetSerializerFor(typeof(FromConverted))),
            "converter:to-only" => Capture(() => ValueSerializer.GetSerializerFor(typeof(ToConverted))),
            "converter:context-flow" => Capture(() => Exercise(ValueSerializer.GetSerializerFor(typeof(BothConverted)), "probe", context)),
            "repeat:attribute" => Repeat(),
            "provider:replace" => ReplaceProvider(),
            _ => throw new ArgumentException("Unreviewed finite selector.", nameof(caseId)),
        };

        return new
        {
            caseId,
            assembly = new { path = actualPath, sha256 = actualSha, identity = assembly.FullName },
            attributeOwner = typeof(ValueSerializerAttribute).AssemblyQualifiedName,
            observation,
            trace = Trace.ToArray(),
            context = context.Counters(),
        };
    }

    private static object ContextSelection(Context context, string target, string mode)
    {
        context.Mode = mode;
        return Capture(() => target switch
        {
            "type" => ValueSerializer.GetSerializerFor(typeof(Attributed), context),
            "property" => ValueSerializer.GetSerializerFor(Property(nameof(Properties.Explicit)), context),
            "null-type" => ValueSerializer.GetSerializerFor((Type)null!, context),
            "null-property" => ValueSerializer.GetSerializerFor((PropertyDescriptor)null!, context),
            _ => throw new ArgumentException("Own target"),
        });
    }

    private static PropertyDescriptor Property(string name) =>
        TypeDescriptor.GetProperties(typeof(Properties))[name] ?? throw new InvalidOperationException("Own public property missing.");

    private static object Repeat()
    {
        ValueSerializer? first = null;
        ValueSerializer? second = null;
        var firstResult = Capture(() => first = ValueSerializer.GetSerializerFor(typeof(Attributed)));
        var secondResult = Capture(() => second = ValueSerializer.GetSerializerFor(typeof(Attributed)));
        return new { firstResult, secondResult, sameInstance = ReferenceEquals(first, second) };
    }

    private static object ReplaceProvider()
    {
        var first = Capture(() => ValueSerializer.GetSerializerFor(typeof(ProviderPayload)));
        TypeDescriptionProvider? provider = null;
        object? installed = null;
        object? removal = null;
        try
        {
            provider = TypeDescriptor.AddAttributes(typeof(ProviderPayload), new ValueSerializerAttribute(typeof(AlternateSerializer)));
            installed = Capture(() => ValueSerializer.GetSerializerFor(typeof(ProviderPayload)));
        }
        finally
        {
            // Remove precisely our own public provider registration even if discovery throws.
            if (provider is not null) TypeDescriptor.RemoveProvider(provider, typeof(ProviderPayload));
            removal = Capture(() => ValueSerializer.GetSerializerFor(typeof(ProviderPayload)));
        }
        return new { first, installed, removal };
    }

    private static object Exercise(ValueSerializer? serializer, string text, Context context)
    {
        if (serializer is null) return new { selected = false };
        return new
        {
            selected = true,
            serializer = serializer.GetType().AssemblyQualifiedName,
            canFrom = Capture(() => serializer.CanConvertFromString(text, context)),
            canTo = Capture(() => serializer.CanConvertToString(text, context)),
            from = Capture(() => serializer.ConvertFromString(text, context)),
            to = Capture(() => serializer.ConvertToString(text, context)),
            references = Capture(() => References(serializer.TypeReferences(text, context))),
        };
    }

    private static object References(IEnumerable<Type>? values) => values is null
        ? new { isNull = true, values = Array.Empty<string?>() }
        : new { isNull = false, values = values.Take(16).Select(type => type?.AssemblyQualifiedName).ToArray() };

    private static object Capture(Func<object?> operation)
    {
        try { return new { success = true, result = Describe(operation()) }; }
        catch (Exception error) { return new { success = false, error = Error(error) }; }
    }

    private static object Describe(object? value) => value switch
    {
        null => new { kind = "null" } as object,
        Exception error => new { kind = "returned-exception", error = Error(error) },
        ValueSerializer serializer => new { kind = "serializer", type = serializer.GetType().AssemblyQualifiedName },
        Type type => new { kind = "type", value = type.AssemblyQualifiedName },
        bool boolean => new { kind = "boolean", value = boolean },
        string text => new { kind = "string", value = text },
        _ => value,
    };

    private static object Error(Exception error) => new
    {
        type = error.GetType().AssemblyQualifiedName,
        error.Message,
        error.HResult,
        parameter = (error as ArgumentException)?.ParamName,
        originalSentinel = ReferenceEquals(error, Sentinel),
        inner = error.InnerException is { } inner ? Error(inner) : null,
    };

    // These are OWN public types. Protected helpers are called through an ordinary derived type.
    public sealed class EmptySerializer : ValueSerializer
    {
        public Exception FromError(object value) => GetConvertFromException(value);
        public Exception ToError(object value, Type destinationType) => GetConvertToException(value, destinationType);
    }

    public class ChosenSerializer : ValueSerializer
    {
        public ChosenSerializer() => Trace.Add("Chosen.ctor");
    }
    public sealed class AlternateSerializer : ValueSerializer
    {
        public AlternateSerializer() => Trace.Add("Alternate.ctor");
    }
    public sealed class ThrowingSerializer : ValueSerializer
    {
        public ThrowingSerializer() { Trace.Add("Throwing.ctor"); throw Sentinel; }
    }

    [ValueSerializer(typeof(ChosenSerializer))] public sealed class Attributed;
    [ValueSerializer((Type)null!)] public sealed class NullAttributed;
    [ValueSerializer(typeof(object))] public sealed class WrongAttributed;
    [ValueSerializer(typeof(ThrowingSerializer))] public sealed class ThrowAttributed;
    public sealed class ProviderPayload;

    public sealed class Properties
    {
        [ValueSerializer(typeof(AlternateSerializer))] public Attributed? Explicit { get; set; }
        public Attributed? TypeOnly { get; set; }
        [TypeConverter(typeof(BothConverter))] public object? Converted { get; set; }
        [ValueSerializer(typeof(AlternateSerializer)), TypeConverter(typeof(BothConverter))] public Attributed? Both { get; set; }
    }

    [TypeConverter(typeof(BothConverter))] public sealed class BothConverted;
    [TypeConverter(typeof(FromConverter))] public sealed class FromConverted;
    [TypeConverter(typeof(ToConverter))] public sealed class ToConverted;
    public class BothConverter : TypeConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        { Trace.Add("converter.can-from:" + (context is Context ? "own-context:" : "no-context:") + sourceType.FullName); return sourceType == typeof(string); }
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        { Trace.Add("converter.can-to:" + (context is Context ? "own-context:" : "no-context:") + destinationType?.FullName); return destinationType == typeof(string); }
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        { Trace.Add("converter.from:" + (context is Context) + ":" + ReferenceEquals(culture, CultureInfo.InvariantCulture)); return "from:" + value; }
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        { Trace.Add("converter.to:" + (context is Context) + ":" + ReferenceEquals(culture, CultureInfo.InvariantCulture)); return "to:" + value; }
    }
    public sealed class FromConverter : BothConverter
    {
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        { Trace.Add("from-only.can-to"); return false; }
    }
    public sealed class ToConverter : BothConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        { Trace.Add("to-only.can-from"); return false; }
    }

    private sealed class Context : IValueSerializerContext
    {
        private int typeCalls, propertyCalls, serviceCalls, instanceReads, propertyReads, containerReads, changingCalls, changedCalls;
        public string Mode { get; set; } = "fallback";
        public IContainer? Container { get { containerReads++; Trace.Add("context.Container"); return null; } }
        public object? Instance { get { instanceReads++; Trace.Add("context.Instance"); return null; } }
        public PropertyDescriptor? PropertyDescriptor { get { propertyReads++; Trace.Add("context.Property"); return null; } }
        public object? GetService(Type serviceType) { serviceCalls++; Trace.Add("context.Service:" + serviceType.FullName); return null; }
        public bool OnComponentChanging() { changingCalls++; Trace.Add("context.Changing"); return true; }
        public void OnComponentChanged() { changedCalls++; Trace.Add("context.Changed"); }
        public ValueSerializer GetValueSerializerFor(Type type)
        {
            typeCalls++; Trace.Add("context.Type:" + type?.FullName);
            if (Mode == "throw") throw Sentinel;
            if (Mode == "reenter")
            {
                // Bounded nested public lookup omits this context, so cannot recurse unboundedly.
                _ = ValueSerializer.GetSerializerFor(typeof(string));
                Trace.Add("context.nested-returned");
            }
            return Mode is "return" or "reenter" ? new AlternateSerializer() : null!;
        }
        public ValueSerializer GetValueSerializerFor(PropertyDescriptor descriptor)
        {
            propertyCalls++; Trace.Add("context.Descriptor:" + descriptor?.Name);
            if (Mode == "throw") throw Sentinel;
            return Mode == "return" ? new AlternateSerializer() : null!;
        }
        public object Counters() => new { typeCalls, propertyCalls, serviceCalls, instanceReads, propertyReads, containerReads, changingCalls, changedCalls };
    }
    private sealed class ProbeException(string message) : Exception(message);
}
