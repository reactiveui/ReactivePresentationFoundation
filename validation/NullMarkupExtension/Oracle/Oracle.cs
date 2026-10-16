using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Windows.Markup;

namespace NullMarkupNarrow;

// SOURCE ONLY. Finite public observations; no runtime type implementation, private reflection or descriptor Invoke.
public static class Oracle
{
    private static readonly object First = new();
    private static readonly object Second = new();
    private static readonly Exception ProviderError = new MarkerException("provider");
    private static readonly List<object> Trace = new();

    public static object Run(string kind, string name, string expectedPath, string expectedSha)
    {
        if (kind != "null") throw new GuardException("This new narrowed actor observes only NullExtension.");
        var owner = typeof(MarkupExtension).Assembly;
        var path = Path.GetFullPath(owner.Location);
        var sha = System.Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
        if (path != Path.GetFullPath(expectedPath) || sha != expectedSha
            || AssemblyLoadContext.CurrentContextualReflectionContext != AssemblyLoadContext.GetLoadContext(owner))
        {
            throw new GuardException("Require exact implementation and actual owning contextual scope.");
        }

        object? outcome;
        if (name == "identity") outcome = Identity(typeof(NullExtension));
        else outcome = Capture(() => NullCase(name));
        return new { kind, caseName = name, assembly = new { path, sha256 = sha, identity = owner.FullName },
            context = AssemblyLoadContext.CurrentContextualReflectionContext?.Name, thread = Environment.CurrentManagedThreadId,
            outcome, trace = Trace.ToArray() };
    }

    private static object NullCase(string name)
    {
        var extension = new NullExtension();
        var provider = new Services();
        return name switch
        {
            "provide-null" => Describe(extension.ProvideValue(null!)),
            "provider-count" => Describe(extension.ProvideValue(provider)),
            "provider-throws" => Describe(extension.ProvideValue(new Services { Throw = true })),
            "repeated" => new { first = Describe(extension.ProvideValue(provider)), second = Describe(extension.ProvideValue(provider)) },
            "virtual-slot" => Describe(((MarkupExtension)new DerivedNull()).ProvideValue(provider)),
            "descriptor-default" => Convert(typeof(NullExtension), extension, typeof(InstanceDescriptor)),
            "descriptor-wrong" => Convert(typeof(NullExtension), new object(), typeof(InstanceDescriptor)),
            "descriptor-destination-null" => Convert(typeof(NullExtension), extension, null!),
            "from-string" => Describe(TypeDescriptor.GetConverter(typeof(NullExtension)).ConvertFromInvariantString("sample")),
            "to-string" => Convert(typeof(NullExtension), extension, typeof(string)),
            _ => throw new GuardException("Unreviewed null case."),
        };
    }

    private static object Identity(Type type)
    {
        var converter = TypeDescriptor.GetConverter(type);
        return new { type = type.AssemblyQualifiedName, flags = type.Attributes.ToString(), baseType = type.BaseType?.AssemblyQualifiedName,
            interfaces = type.GetInterfaces().Select(value => value.AssemblyQualifiedName).ToArray(),
            attributes = Attributes(type.GetCustomAttributesData()),
            properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(property => new
            { property.Name, type = property.PropertyType.AssemblyQualifiedName, attributes = Attributes(property.GetCustomAttributesData()),
                converter = TypeDescriptor.GetProperties(type)[property.Name]?.Converter.GetType().AssemblyQualifiedName }).ToArray(),
            converter = new { identity = converter.GetType().AssemblyQualifiedName, owner = converter.GetType().Assembly.Location,
                visible = converter.GetType().IsVisible, fromString = converter.CanConvertFrom(typeof(string)),
                fromDescriptor = converter.CanConvertFrom(typeof(InstanceDescriptor)), toString = converter.CanConvertTo(typeof(string)),
                toDescriptor = converter.CanConvertTo(typeof(InstanceDescriptor)) } };
    }

    private static object Convert(Type type, object value, Type destination) =>
        Describe(TypeDescriptor.GetConverter(type).ConvertTo(null, CultureInfo.InvariantCulture, value, destination));

    private static object Capture(Func<object?> action)
    {
        try { return new { success = true, result = action() }; }
        catch (Exception error) { return new { success = false, error = Error(error) }; }
    }

    private static object Error(Exception error) => new { type = error.GetType().AssemblyQualifiedName,
        guardFailure = error is GuardException, error.HResult, parameter = (error as ArgumentException)?.ParamName,
        error.Message, originalProviderError = ReferenceEquals(error, ProviderError), inner = error.InnerException is null ? null : Error(error.InnerException) };

    private static object Describe(object? value)
    {
        if (value is null) return new { kind = "null" };
        if (ReferenceEquals(value, First)) return new { kind = "first-sentinel" };
        if (ReferenceEquals(value, Second)) return new { kind = "second-sentinel" };
        if (value is Type type) return new { kind = "type", identity = type.AssemblyQualifiedName };
        if (value is string text) return new { kind = "string", value = text };
        if (value is int number) return new { kind = "int32", value = number };
        if (value is Array array) return new { kind = "array", type = array.GetType().AssemblyQualifiedName,
            array.Rank, lengths = Enumerable.Range(0, array.Rank).Select(array.GetLength).ToArray(),
            lowerBounds = Enumerable.Range(0, array.Rank).Select(array.GetLowerBound).ToArray(), items = array.Cast<object?>().Select(Describe).ToArray() };
        if (value is InstanceDescriptor descriptor)
        {
            var member = descriptor.MemberInfo;
            object signature = member switch
            {
                ConstructorInfo ctor when ctor.IsPublic => new { kind = "constructor", declaringType = ctor.DeclaringType?.AssemblyQualifiedName,
                    parameters = ctor.GetParameters().Select(parameter => parameter.ParameterType.AssemblyQualifiedName).ToArray() } as object,
                MethodInfo method when method.IsPublic && method.IsStatic => new { kind = "static-method", declaringType = method.DeclaringType?.AssemblyQualifiedName,
                    method.Name, returns = method.ReturnType.AssemblyQualifiedName, parameters = method.GetParameters().Select(parameter => parameter.ParameterType.AssemblyQualifiedName).ToArray() },
                _ => throw new GuardException("Unexpected descriptor member; only public construction/static factory metadata is in scope."),
            };
            return new { kind = "descriptor", signature, descriptor.IsComplete, arguments = descriptor.Arguments.Cast<object?>().Select(Describe).ToArray() };
        }
        return new { kind = "other-public-type", type = value.GetType().AssemblyQualifiedName };
    }

    private static object[] Attributes(IList<CustomAttributeData> attributes) => attributes.Select(attribute => new
    { type = attribute.AttributeType.AssemblyQualifiedName, constructor = attribute.Constructor.ToString(),
        arguments = attribute.ConstructorArguments.Select(argument => new { type = argument.ArgumentType.AssemblyQualifiedName,
            value = argument.Value is Type type ? type.AssemblyQualifiedName : argument.Value }).ToArray(),
        named = attribute.NamedArguments.Select(argument => new { argument.MemberName, argument.IsField, type = argument.TypedValue.ArgumentType.AssemblyQualifiedName,
            value = argument.TypedValue.Value is Type type ? type.AssemblyQualifiedName : argument.TypedValue.Value }).ToArray() }).Cast<object>().ToArray();

    private sealed class Services : IServiceProvider
    {
        public bool Throw { get; init; }
        public object? GetService(Type serviceType)
        {
            Trace.Add(new { point = "service", requested = serviceType.AssemblyQualifiedName, thread = Environment.CurrentManagedThreadId });
            if (Throw) throw ProviderError;
            return null;
        }
    }
    private sealed class DerivedNull : NullExtension
    {
        public override object ProvideValue(IServiceProvider serviceProvider) { Trace.Add(new { point = "derived-null" }); return 31; }
    }
    public sealed class MarkerException(string message) : Exception(message);
    public sealed class GuardException(string message) : Exception(message);
}
