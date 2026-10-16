using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Windows.Markup;

namespace StaticAdmission;

// SOURCE ONLY. Exactly one selected public case per future fresh child.
public static class Matrix
{
    private static readonly object Sentinel = new object();
    private static readonly object OtherSentinel = new object();
    private static readonly Exception ProviderError = new MarkerException("provider");
    private static readonly Exception ResolverError = new MarkerException("resolver");
    private static readonly Exception GetterError = new MarkerException("getter");
    private static readonly Exception InitializerError = new MarkerException("initializer");
    private static readonly List<object> Trace = new List<object>();
    private static readonly List<object> Nested = new List<object>();
    private static Action? propertyCallback;
    private static string phase = "guard";

    public static object Run(string kind, string caseName, string expectedPath, string expectedSha)
    {
        var assembly = typeof(StaticExtension).Assembly;
        var path = Path.GetFullPath(assembly.Location);
        var sha = Hash(path);
        if (path != Path.GetFullPath(expectedPath) || !string.Equals(sha, expectedSha, StringComparison.OrdinalIgnoreCase)
            || assembly.GetCustomAttributesData().Any(attribute =>
                attribute.AttributeType.FullName == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute")
            || AssemblyLoadContext.CurrentContextualReflectionContext != AssemblyLoadContext.GetLoadContext(assembly))
        {
            throw new InvalidDataException("Require exact implementation and its actual contextual reflection scope.");
        }

        StaticExtension? extension = null;
        object observation;
        if (kind == "converter")
        {
            phase = "public-converter-discovery";
            var converter = TypeDescriptor.GetConverter(typeof(StaticExtension));
            if (converter.GetType().FullName != "System.Windows.Markup.StaticExtensionConverter" || converter.GetType().Assembly != assembly)
            {
                throw new InvalidDataException("Contextual attributed-converter identity guard failed.");
            }
            Trace.Add(new { point = "converter", identity = converter.GetType().AssemblyQualifiedName,
                visible = converter.GetType().IsVisible, owner = converter.GetType().Assembly.Location });
            observation = Capture(() => ConverterCase(caseName, converter, out extension));
        }
        else if (kind == "value")
        {
            observation = Capture(() => ValueCase(caseName, out extension));
        }
        else
        {
            throw new ArgumentException("Select converter or value.", nameof(kind));
        }

        return new
        {
            kind,
            caseName,
            assembly = new { path, sha256 = sha, identity = assembly.FullName },
            context = AssemblyLoadContext.CurrentContextualReflectionContext?.Name,
            thread = Environment.CurrentManagedThreadId,
            phase,
            observation,
            memberAfter = extension?.Member,
            memberTypeAfter = extension?.MemberType?.AssemblyQualifiedName,
            trace = Trace.ToArray(),
            nested = Nested.ToArray(),
        };
    }

    private static object? ConverterCase(string name, TypeConverter converter, out StaticExtension? extension)
    {
        extension = null;
        var context = new DescriptorContext();
        if (name == "capabilities")
        {
            return new
            {
                fromString = converter.CanConvertFrom(null, typeof(string)),
                fromDescriptor = converter.CanConvertFrom(null, typeof(InstanceDescriptor)),
                toString = converter.CanConvertTo(null, typeof(string)),
                toDescriptor = converter.CanConvertTo(null, typeof(InstanceDescriptor)),
                toObject = converter.CanConvertTo(null, typeof(object)),
                toNull = Capture(() => converter.CanConvertTo(null, null)),
            };
        }

        phase = "converter-input";
        switch (name)
        {
            case "descriptor-member":
            case "string-member":
            case "descriptor-context":
            case "destination-null":
                extension = new StaticExtension("probe:Members.Reference");
                break;
            case "descriptor-typed":
                extension = Typed("Reference");
                break;
            case "descriptor-unset":
                extension = new StaticExtension();
                break;
            case "descriptor-empty":
                extension = new StaticExtension("");
                break;
            case "string-subclass":
            case "string-subclass-throws":
                extension = new DerivedExtension("probe:Members.Reference", name.EndsWith("throws", StringComparison.Ordinal));
                break;
            case "descriptor-null":
            case "descriptor-wrong":
            case "from-string":
            case "from-null":
                break;
            default:
                throw new ArgumentException("Unreviewed converter case.", nameof(name));
        }

        phase = "public-converter-call";
        if (name == "from-string") return converter.ConvertFrom(null, CultureInfo.InvariantCulture, "probe:Members.Reference");
        if (name == "from-null") return converter.ConvertFrom(null, CultureInfo.InvariantCulture, null!);
        if (name == "destination-null") return converter.ConvertTo(null, CultureInfo.InvariantCulture, extension, null!);
        if (name.StartsWith("string-", StringComparison.Ordinal))
        {
            return converter.ConvertTo(context, CultureInfo.InvariantCulture, extension, typeof(string));
        }

        var value = name == "descriptor-wrong" ? new object() : extension;
        return converter.ConvertTo(name == "descriptor-context" ? context : null,
            CultureInfo.InvariantCulture, value, typeof(InstanceDescriptor));
    }

    private static object? ValueCase(string name, out StaticExtension? extension)
    {
        extension = null;
        phase = "input";
        IServiceProvider? services = new Services();
        switch (name)
        {
            case "constructor-null": return new StaticExtension(null!);
            case "set-member-null": extension = new StaticExtension("kept"); extension.Member = null!; return 31;
            case "set-type-null": extension = Typed("Reference"); extension.MemberType = null!; return 31;
            case "default-state": extension = new StaticExtension(); return State(extension);
            case "unset-null-provider": extension = new StaticExtension(); services = null; break;
            case "qualified-null-provider": extension = Qualified("Reference"); services = null; break;
            case "typed-null-provider": extension = Typed("Reference"); services = null; break;
            case "qualified-field": extension = Qualified("Reference"); break;
            case "typed-field": extension = Typed("Reference"); break;
            case "constant": extension = Typed("Number"); break;
            case "property": extension = Typed("Property"); break;
            case "null-value": extension = Typed("NullValue"); break;
            case "inherited-field": extension = Typed("Inherited", typeof(DerivedMembers)); break;
            case "inherited-property": extension = Typed("InheritedProperty", typeof(DerivedMembers)); break;
            case "hidden-name": extension = Typed("Number", typeof(DerivedMembers)); break;
            case "nested-type": extension = new StaticExtension("probe:Members+Nested.Reference"); break;
            case "enum-name": extension = Typed("A", typeof(Flags)); break;
            case "enum-composite": extension = Typed("A, B", typeof(Flags)); break;
            case "enum-numeric": extension = Typed("1", typeof(Flags)); break;
            case "enum-missing": extension = Typed("Missing", typeof(Flags)); break;
            case "empty": extension = new StaticExtension(""); break;
            case "space": extension = new StaticExtension(" "); break;
            case "dot": extension = new StaticExtension("."); break;
            case "no-dot": extension = new StaticExtension("probe:Members"); break;
            case "empty-member": extension = new StaticExtension("probe:Members."); break;
            case "empty-type": extension = new StaticExtension(".Reference"); break;
            case "extra-dot": extension = new StaticExtension("probe:Members.Reference.More"); break;
            case "missing-member": extension = Qualified("Missing"); break;
            case "private-field": extension = Typed("Hidden"); break;
            case "instance-property": extension = Typed("Instance"); break;
            case "write-only-property": extension = Typed("WriteOnly"); break;
            case "missing-service": extension = Qualified("Reference"); services = new Services("none"); break;
            case "wrong-service": extension = Qualified("Reference"); services = new Services("wrong"); break;
            case "provider-throws": extension = Qualified("Reference"); services = new Services("throw"); break;
            case "typed-provider-throws": extension = Typed("Reference"); services = new Services("throw"); break;
            case "resolver-throws": extension = Qualified("Reference"); services = new Services("resolver-throw"); break;
            case "resolver-null": extension = Qualified("Reference"); services = new Services("resolver-null"); break;
            case "resolver-other-type": extension = Qualified("Reference"); services = new Services("other-type"); break;
            case "getter-throws": extension = Typed("Throwing"); break;
            case "initializer-throws": extension = Typed("Value", typeof(BrokenInitializer)); break;
            case "provider-mutates-member":
            {
                var target = extension = Qualified("Reference");
                services = new Services(onService: () => target.Member = "probe:Members.Number");
                break;
            }
            case "resolver-mutates-member":
            {
                var target = extension = Qualified("Reference");
                services = new Services(onResolve: () => target.Member = "probe:Members.Number");
                break;
            }
            case "resolver-mutates-type":
            {
                var target = extension = Qualified("Reference");
                services = new Services(onResolve: () => target.MemberType = typeof(OtherMembers));
                break;
            }
            case "resolver-nested-same":
            case "resolver-nested-rejected":
            {
                var target = extension = Qualified("Reference");
                services = new Services(onResolve: () => RecordNested(() => target.ProvideValue(
                    new Services(name == "resolver-nested-rejected" ? "none" : "normal"))));
                break;
            }
            case "getter-mutates-member":
            {
                var target = extension = Typed("Property");
                propertyCallback = () => target.Member = "Number";
                break;
            }
            case "getter-nested-same":
            {
                var target = extension = Typed("Property");
                propertyCallback = () => RecordNested(() => target.ProvideValue(new Services()));
                break;
            }
            case "getter-repeated": extension = Typed("Property"); break;
            case "provider-member-shorter-prefix":
            case "provider-member-no-dot":
            {
                var target = extension = Qualified("Reference");
                services = new Services(onService: () => target.Member = name == "provider-member-no-dot" ? "x" : "x.Padding12345Number");
                break;
            }
            case "resolver-member-shorter-prefix":
            case "resolver-member-no-dot":
            {
                var target = extension = Qualified("Reference");
                services = new Services(onResolve: () => target.Member = name == "resolver-member-no-dot" ? "x" : "x.Padding12345Number");
                break;
            }
            case "provider-mutates-type":
            {
                var target = extension = Qualified("Reference");
                services = new Services(onService: () => target.MemberType = typeof(OtherMembers));
                break;
            }
            case "derived-property-hides-field": extension = Typed("Conflict", typeof(DerivedPropertyMembers)); break;
            case "derived-field-hides-property": extension = Typed("Conflict", typeof(DerivedFieldMembers)); break;
            case "public-property-private-getter": extension = Typed("Restricted", typeof(PrivateGetterMembers)); break;
            default: throw new ArgumentException("Unreviewed value case.", nameof(name));
        }

        phase = "public-provide-value";
        var first = extension.ProvideValue(serviceProvider: services!);
        if (name != "getter-repeated") return first;
        var second = extension.ProvideValue(serviceProvider: services!);
        return new { first = Describe(first), second = Describe(second), same = ReferenceEquals(first, second) };
    }

    private static StaticExtension Qualified(string member) => new StaticExtension("probe:Members." + member);
    private static StaticExtension Typed(string member, Type? type = null) => new StaticExtension(member) { MemberType = type ?? typeof(Members) };
    private static object State(StaticExtension extension) => new { extension.Member, type = extension.MemberType?.AssemblyQualifiedName };

    private static void RecordNested(Func<object?> action)
    {
        Trace.Add(new { point = "nested-enter", thread = Environment.CurrentManagedThreadId });
        Nested.Add(Capture(action));
        Trace.Add(new { point = "nested-exit", thread = Environment.CurrentManagedThreadId });
    }

    private static object Capture(Func<object?> action)
    {
        try { return new { success = true, result = Describe(action()) }; }
        catch (Exception error) { return new { success = false, error = Error(error) }; }
    }

    private static object? Describe(object? value) => value switch
    {
        null => new { kind = "null" } as object,
        InstanceDescriptor descriptor => DescribeDescriptor(descriptor),
        Type type => new { kind = "type", value = type.AssemblyQualifiedName },
        string text => new { kind = "string", value = text },
        int number => new { kind = "int32", value = number },
        bool boolean => new { kind = "boolean", value = boolean },
        Flags flags => new { kind = "own-flags", value = (int)flags },
        _ when ReferenceEquals(value, Sentinel) => new { kind = "own-sentinel" },
        _ when ReferenceEquals(value, OtherSentinel) => new { kind = "own-other-sentinel" },
        // Own anonymous evidence objects are returned directly; no arbitrary ToString call.
        _ when value.GetType().Assembly == typeof(Matrix).Assembly => value,
        _ => new { kind = "object", type = value.GetType().AssemblyQualifiedName },
    };

    private static object DescribeDescriptor(InstanceDescriptor descriptor)
    {
        if (descriptor.MemberInfo is not ConstructorInfo constructor || !constructor.IsPublic)
        {
            throw new GuardException("Expected a public constructor descriptor, never invoke an unexpected member.");
        }
        return new
        {
            kind = "instance-descriptor",
            declaringType = constructor.DeclaringType?.AssemblyQualifiedName,
            publicConstructor = constructor.IsPublic,
            parameterTypes = constructor.GetParameters().Select(parameter => parameter.ParameterType.AssemblyQualifiedName).ToArray(),
            descriptor.IsComplete,
            arguments = descriptor.Arguments.Cast<object?>().Select(Describe).ToArray(),
        };
    }

    private static object Error(Exception error) => new
    {
        type = error.GetType().AssemblyQualifiedName,
        guardFailure = error is GuardException,
        error.HResult,
        parameter = (error as ArgumentException)?.ParamName,
        error.Message,
        original = ReferenceEquals(error, ProviderError) ? "provider" : ReferenceEquals(error, ResolverError) ? "resolver"
            : ReferenceEquals(error, GetterError) ? "getter" : ReferenceEquals(error, InitializerError) ? "initializer" : null,
        inner = error.InnerException is { } inner ? Error(inner) : null,
    };

    private static string Hash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant(); }

    public class Members
    {
        private static readonly object Hidden = Sentinel;
        public static readonly object Reference = Sentinel;
        public static readonly object Inherited = Sentinel;
        public const int Number = 31;
        public const int Padding12345Number = 47;
        public static object? NullValue => null;
        public static object InheritedProperty => Sentinel;
        public object Instance => Sentinel;
        public static bool OwnPrivateControl() => ReferenceEquals(Hidden, Sentinel);
        public static object WriteOnly { set { Trace.Add(new { point = "unexpected-write", same = ReferenceEquals(value, Sentinel) }); } }
        public static object Throwing => throw GetterError;
        public static object Property
        {
            get
            {
                Trace.Add(new { point = "property", thread = Environment.CurrentManagedThreadId });
                var callback = propertyCallback;
                propertyCallback = null;
                callback?.Invoke();
                return Sentinel;
            }
        }

        public static class Nested { public static readonly object Reference = Sentinel; }
    }

    public class BaseFieldMembers { public static readonly int Conflict = 41; }
    public sealed class DerivedPropertyMembers : BaseFieldMembers
    {
        public new static int Conflict
        {
            get { Trace.Add(new { point = "derived-property" }); return 42; }
        }
    }

    public class BasePropertyMembers
    {
        public static int Conflict
        {
            get { Trace.Add(new { point = "base-property" }); return 51; }
        }
    }
    public sealed class DerivedFieldMembers : BasePropertyMembers { public new static readonly int Conflict = 52; }

    public static class PrivateGetterMembers
    {
        public static int Restricted
        {
            private get { Trace.Add(new { point = "own-private-getter" }); return 61; }
            set { Trace.Add(new { point = "unexpected-public-setter", value }); }
        }
    }

    public sealed class DerivedMembers : Members { public new const int Number = 32; }
    public static class OtherMembers { public static readonly object Reference = OtherSentinel; }
    [System.Flags] public enum Flags { A = 1, B = 2 }
    public static class BrokenInitializer
    {
        static BrokenInitializer() => throw InitializerError;
        public static readonly int Value = 31;
    }

    private sealed class DerivedExtension(string member, bool throws) : StaticExtension(member)
    {
        public override string ToString()
        {
            Trace.Add(new { point = "derived-tostring", thread = Environment.CurrentManagedThreadId });
            if (throws) throw GetterError;
            return "own-derived-string";
        }
    }

    private sealed class Services(string mode = "normal", Action? onService = null, Action? onResolve = null) : IServiceProvider, IXamlTypeResolver
    {
        private Action? serviceCallback = onService;
        private Action? resolveCallback = onResolve;

        public object? GetService(Type serviceType)
        {
            Trace.Add(new { point = "service", requested = serviceType.AssemblyQualifiedName, thread = Environment.CurrentManagedThreadId });
            var callback = serviceCallback;
            serviceCallback = null;
            callback?.Invoke();
            if (mode == "throw") throw ProviderError;
            return mode == "none" ? null : mode == "wrong" ? new object() : serviceType == typeof(IXamlTypeResolver) ? this : null;
        }

        public Type Resolve(string qualifiedTypeName)
        {
            Trace.Add(new { point = "resolve", qualifiedTypeName, thread = Environment.CurrentManagedThreadId });
            var callback = resolveCallback;
            resolveCallback = null;
            callback?.Invoke();
            if (mode == "resolver-throw") throw ResolverError;
            if (mode == "resolver-null") return null!;
            if (mode == "other-type") return typeof(OtherMembers);
            return qualifiedTypeName == "probe:Members+Nested" ? typeof(Members.Nested) : typeof(Members);
        }
    }

    private sealed class DescriptorContext : ITypeDescriptorContext
    {
        public IContainer? Container { get { Trace.Add(new { point = "context-container" }); return null; } }
        public object? Instance { get { Trace.Add(new { point = "context-instance" }); return null; } }
        public PropertyDescriptor? PropertyDescriptor { get { Trace.Add(new { point = "context-property" }); return null; } }
        public object? GetService(Type serviceType) { Trace.Add(new { point = "context-service", requested = serviceType.AssemblyQualifiedName }); return null; }
        public bool OnComponentChanging() { Trace.Add(new { point = "context-changing" }); return true; }
        public void OnComponentChanged() => Trace.Add(new { point = "context-changed" });
    }

    private sealed class GuardException(string message) : Exception(message) { }
    private sealed class MarkerException(string message) : Exception(message) { }
}
