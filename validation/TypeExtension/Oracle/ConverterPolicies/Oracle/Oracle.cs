using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows.Markup;

namespace TypeConverterAdmission;

// SOURCE-ONLY: root must approve this public observation matrix before execution.
public static class Oracle
{
    private static readonly Exception ContextError = new ProbeException("context-service");
    private static readonly Exception TextError = new ProbeException("own-ToString");

    public static object Run(string caseId, string expectedPath, string expectedSha)
    {
        var assembly = typeof(TypeExtension).Assembly;
        var actualPath = Path.GetFullPath(assembly.Location);
        var actualSha = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actualPath)));
        if (actualPath != Path.GetFullPath(expectedPath) || actualSha != expectedSha
            || assembly.GetCustomAttributesData().Any(attribute =>
                attribute.AttributeType.FullName == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute"))
        {
            throw new InvalidOperationException("Official implementation path/hash/reference guard failed.");
        }

        // Sole acquisition path: no private converter constructor or reflection.
        TypeConverter converter = TypeDescriptor.GetConverter(typeof(TypeExtension));
        if (converter.GetType().Assembly != assembly
            || converter.GetType().FullName != "System.Windows.Markup.TypeExtensionConverter")
        {
            throw new InvalidOperationException("Contextual public converter discovery did not select the official converter.");
        }

        var context = new Context();
        var services = new Services();
        var extension = CreateState(caseId.Split(':')[0], services);
        context.InstanceValue = extension;
        object observation;
        if (caseId is "capabilities" or "capabilities-context")
        {
            var usedContext = caseId == "capabilities-context" ? context : null;
            var types = new Type?[] { null, typeof(string), typeof(Type), typeof(InstanceDescriptor), typeof(object), typeof(int) };
            observation = types.Select(type => new
            {
                type = type?.AssemblyQualifiedName,
                from = Capture(() => converter.CanConvertFrom(usedContext, type!)),
                to = Capture(() => converter.CanConvertTo(usedContext, type)),
            }).ToArray();
        }
        else if (caseId.Contains(':', StringComparison.Ordinal))
        {
            var operation = caseId.Split(':')[1];
            Type? destination = operation switch
            {
                "descriptor" or "descriptor-context" or "descriptor-context-throws" => typeof(InstanceDescriptor),
                "string" or "string-context" => typeof(string),
                "object" => typeof(object),
                "int" => typeof(int),
                "null-destination" => null,
                _ => throw new ArgumentException("Unknown reviewed operation.", nameof(caseId)),
            };
            context.ThrowOnService = operation == "descriptor-context-throws";
            var usedContext = operation.Contains("context", StringComparison.Ordinal) ? context : null;
            observation = Capture(() => converter.ConvertTo(usedContext, CultureInfo.InvariantCulture, extension, destination!));
        }
        else
        {
            observation = caseId switch
            {
                "null-value-descriptor" => Capture(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, null, typeof(InstanceDescriptor))),
                "null-value-string" => Capture(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, null, typeof(string))),
                "null-value-null-destination" => Capture(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, null, null!)),
                "wrong-value-descriptor" => Capture(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, new NamedObject(), typeof(InstanceDescriptor))),
                "wrong-value-string" => Capture(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, new NamedObject(), typeof(string))),
                "wrong-value-null-destination" => Capture(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, new NamedObject(), null!)),
                "throwing-value-string" => Capture(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, new ThrowingObject(), typeof(string))),
                "from-string" => Capture(() => converter.ConvertFrom(null, CultureInfo.InvariantCulture, "probe:Members")),
                "from-type" => Capture(() => converter.ConvertFrom(null, CultureInfo.InvariantCulture, typeof(Oracle))),
                "from-null" => Capture(() => converter.ConvertFrom(null, CultureInfo.InvariantCulture, null!)),
                "from-descriptor" => Capture(() => converter.ConvertFrom(null, CultureInfo.InvariantCulture,
                    new InstanceDescriptor(typeof(NamedObject).GetConstructor(Type.EmptyTypes)!, Array.Empty<object>()))),
                _ => throw new ArgumentException("Unknown reviewed case.", nameof(caseId)),
            };
        }

        return new
        {
            caseId,
            assembly = new { path = actualPath, sha256 = actualSha, identity = assembly.FullName },
            converter = converter.GetType().AssemblyQualifiedName,
            observation,
            state = extension is null ? null : new { type = extension.Type?.AssemblyQualifiedName, extension.TypeName },
            services = new { services.GetServiceCalls, services.ResolveCalls, trace = services.Trace.ToArray() },
            context = context.Counters(),
        };
    }

    private static TypeExtension? CreateState(string state, Services services)
    {
        if (state is "default") return new TypeExtension();
        if (state is "named") return new TypeExtension("probe:Members");
        if (state is "direct" or "healthy") return new TypeExtension(typeof(Oracle));
        if (state is "resolved" or "reset-name" or "reset-type")
        {
            var value = new TypeExtension("probe:Members");
            _ = value.ProvideValue(services);
            if (state == "reset-name") value.TypeName = "changed:Name";
            if (state == "reset-type") value.Type = typeof(int);
            return value;
        }

        if (state == "derived") return new DerivedExtension(typeof(Oracle));
        return null;
    }

    private static object Capture(Func<object?> action)
    {
        try { return new { success = true, result = Describe(action()) }; }
        catch (Exception error) { return new { success = false, error = Error(error) }; }
    }

    private static object Describe(object? value)
    {
        if (value is InstanceDescriptor descriptor)
        {
            // Read only the public constructor identity/arguments. Never Invoke.
            if (descriptor.MemberInfo is not ConstructorInfo { IsPublic: true } constructor)
            {
                throw new GuardException("Unexpected descriptor member; no nonpublic metadata will be inspected.");
            }

            return new
            {
                kind = "instance-descriptor",
                declaringType = constructor.DeclaringType?.AssemblyQualifiedName,
                name = constructor.Name,
                parameters = constructor.GetParameters().Select(parameter => parameter.ParameterType.AssemblyQualifiedName).ToArray(),
                arguments = descriptor.Arguments.Cast<object?>().Select(Describe).ToArray(),
                descriptor.IsComplete,
                invoked = false,
            };
        }

        return value switch
        {
            null => new { kind = "null" } as object,
            Type type => new { kind = "type", value = type.AssemblyQualifiedName },
            string text => new { kind = "string", value = text },
            bool boolean => new { kind = "boolean", value = boolean },
            int number => new { kind = "int32", value = number },
            _ => new { kind = "object", type = value.GetType().AssemblyQualifiedName },
        };
    }

    private static object Error(Exception error) => new
    {
        type = error.GetType().AssemblyQualifiedName,
        error.Message,
        error.HResult,
        parameter = (error as ArgumentException)?.ParamName,
        originalContext = ReferenceEquals(error, ContextError),
        originalToString = ReferenceEquals(error, TextError),
        guardFailure = error is GuardException,
        inner = error.InnerException is { } inner ? Error(inner) : null,
    };

    private sealed class Services : IServiceProvider, IXamlTypeResolver
    {
        public int GetServiceCalls { get; private set; }
        public int ResolveCalls { get; private set; }
        public List<string> Trace { get; } = [];
        public object? GetService(Type serviceType)
        {
            GetServiceCalls++;
            Trace.Add("GetService:" + serviceType.FullName);
            return serviceType == typeof(IXamlTypeResolver) ? this : null;
        }

        public Type Resolve(string qualifiedTypeName)
        {
            ResolveCalls++;
            Trace.Add("Resolve:" + qualifiedTypeName);
            return typeof(Oracle);
        }
    }

    private sealed class Context : ITypeDescriptorContext
    {
        private int instanceReads;
        private int propertyReads;
        private int containerReads;
        private int serviceCalls;
        private int changingCalls;
        private int changedCalls;

        public object? InstanceValue { get; set; }
        public bool ThrowOnService { get; set; }
        public IContainer? Container { get { containerReads++; return null; } }
        public object? Instance { get { instanceReads++; return InstanceValue; } }
        public PropertyDescriptor? PropertyDescriptor
        {
            get { propertyReads++; return TypeDescriptor.GetProperties(typeof(ContextPayload))[nameof(ContextPayload.Value)]; }
        }

        public object? GetService(Type serviceType)
        {
            serviceCalls++;
            if (ThrowOnService) throw ContextError;
            return null;
        }

        public bool OnComponentChanging() { changingCalls++; return true; }
        public void OnComponentChanged() { changedCalls++; }
        public object Counters() => new { instanceReads, propertyReads, containerReads, serviceCalls, changingCalls, changedCalls };
    }

    public sealed class ContextPayload { public Type? Value { get; set; } }
    public class NamedObject { public override string ToString() => "own-object-text"; }
    private sealed class ThrowingObject { public override string ToString() => throw TextError; }
    private sealed class DerivedExtension(Type type) : TypeExtension(type)
    {
        public override string ToString() => "own-derived-type-text";
    }

    private sealed class ProbeException(string message) : Exception(message);
    private sealed class GuardException(string message) : Exception(message);
}
