using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

internal static class Program
{
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length is not (4 or 5))
            {
                throw new ArgumentException("Use WPF_REFERENCE_DIRECTORY CORE_REFERENCE_DIRECTORY MLC_LIBRARY NEW_OUTPUT [CANDIDATE_SYSTEM_XAML].");
            }

            // Load only our metadata reader dependency into the runtime. Target Microsoft
            // references are loaded exclusively into MetadataLoadContext below.
            _ = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[2]));
            Read(args[0], args[1], args[3], args.Length == 5 ? args[4] : null);
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Read(string wpf, string core, string output, string? candidate)
    {
        var assemblyPath = candidate ?? Path.Combine(wpf, "System.Xaml.dll");
        var paths = new[] { assemblyPath }.Concat(Directory.GetFiles(wpf, "*.dll"))
            .Concat(Directory.GetFiles(core, "*.dll"))
            .GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First());
        using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
        var assembly = context.LoadFromAssemblyPath(assemblyPath);
        var nullable = new NullabilityInfoContext();
        var types = new[] { "System.Xaml.AttachablePropertyServices", "System.Xaml.IAttachedPropertyStore" }
            .Select(name => assembly.GetType(name) is { } type ? Describe(type, nullable) : new { name, missing = true } as object)
            .ToArray();
        using var stream = new FileStream(output, FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(stream, new
        {
            scope = "Selected public reference metadata only; no Microsoft method bodies or target execution.",
            reference = new { path = assemblyPath, sha256 = Hash(assemblyPath) },
            contractSha256 = Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(types))),
            types,
        }, new JsonSerializerOptions { WriteIndented = true });
        Console.WriteLine("Read the public/protected attached-property contracts; target assemblies were metadata-only.");
    }

    private static object Describe(Type type, NullabilityInfoContext nullable) => new
    {
        name = type.FullName,
        assembly = type.Assembly.FullName,
        flags = type.Attributes.ToString(),
        type.IsAbstract,
        type.IsSealed,
        baseType = type.BaseType?.AssemblyQualifiedName,
        interfaces = type.GetInterfaces().Select(value => value.AssemblyQualifiedName).Order(StringComparer.Ordinal).ToArray(),
        attributes = Attributes(type.GetCustomAttributesData()),
        fields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Where(value => value.IsPublic || value.IsFamily || value.IsFamilyOrAssembly).Select(value => new { value.Name, type = value.FieldType.AssemblyQualifiedName, flags = value.Attributes.ToString(), attributes = Attributes(value.GetCustomAttributesData()) }).ToArray(),
        events = type.GetEvents(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Where(value => value.GetAddMethod(true) is { } method && (method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly)).Select(value => new { value.Name, type = value.EventHandlerType?.AssemblyQualifiedName, flags = value.Attributes.ToString(), attributes = Attributes(value.GetCustomAttributesData()) }).ToArray(),
        constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(value => value.IsPublic || value.IsFamily || value.IsFamilyOrAssembly)
            .OrderBy(value => value.ToString(), StringComparer.Ordinal)
            .Select(value => Callable(value, nullable)).ToArray(),
        methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(value => value.IsPublic || value.IsFamily || value.IsFamilyOrAssembly)
            .Select(value => Callable(value, nullable)).ToArray(),
        properties = type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(value => value.GetAccessors(nonPublic: true).Any(accessor => accessor.IsPublic || accessor.IsFamily || accessor.IsFamilyOrAssembly))
            .Select(value => new
            {
                value.Name,
                type = value.PropertyType.AssemblyQualifiedName,
                flags = value.Attributes.ToString(),
                nullable = Tree(nullable.Create(value)),
                attributes = Attributes(value.GetCustomAttributesData()),
                indices = value.GetIndexParameters().Select(parameter => Position(parameter, nullable)).ToArray(),
                getter = value.GetMethod is { } getter ? Callable(getter, nullable) : null,
                setter = value.SetMethod is { } setter ? Callable(setter, nullable) : null,
            }).ToArray(),
    };

    private static object Callable(MethodBase method, NullabilityInfoContext nullable) => new
    {
        method.Name,
        declaringType = method.DeclaringType?.FullName,
        flags = method.Attributes.ToString(),
        implementationFlags = method.GetMethodImplementationFlags().ToString(),
        method.IsStatic,
        method.IsVirtual,
        method.IsFinal,
        method.IsAbstract,
        genericParameters = method.IsGenericMethod ? method.GetGenericArguments().Select(argument => new
        {
            argument.Name,
            flags = argument.GenericParameterAttributes.ToString(),
            constraints = argument.GetGenericParameterConstraints().Select(constraint => constraint.AssemblyQualifiedName).ToArray(),
            attributes = Attributes(argument.GetCustomAttributesData()),
        }).ToArray() : null,
        attributes = Attributes(method.GetCustomAttributesData()),
        result = method is MethodInfo value ? Position(value.ReturnParameter, nullable) : null,
        parameters = method.GetParameters().Select(parameter => Position(parameter, nullable)).ToArray(),
    };

    private static object Position(ParameterInfo parameter, NullabilityInfoContext nullable) => new
    {
        parameter.Position,
        parameter.Name,
        type = parameter.ParameterType.AssemblyQualifiedName,
        parameter.ParameterType.IsByRef,
        parameter.IsIn,
        parameter.IsOut,
        parameter.IsOptional,
        parameter.HasDefaultValue,
        defaultValue = parameter.HasDefaultValue ? parameter.RawDefaultValue?.ToString() : null,
        flags = parameter.Attributes.ToString(),
        nullable = Tree(nullable.Create(parameter)),
        attributes = Attributes(parameter.GetCustomAttributesData()),
        requiredModifiers = parameter.GetRequiredCustomModifiers().Select(value => value.AssemblyQualifiedName).ToArray(),
        optionalModifiers = parameter.GetOptionalCustomModifiers().Select(value => value.AssemblyQualifiedName).ToArray(),
    };

    private static object Tree(NullabilityInfo info) => new
    {
        type = info.Type.AssemblyQualifiedName,
        read = info.ReadState.ToString(),
        write = info.WriteState.ToString(),
        element = info.ElementType is { } element ? Tree(element) : null,
        generic = info.GenericTypeArguments.Select(Tree).ToArray(),
    };

    private static object[] Attributes(IList<CustomAttributeData> attributes) => attributes.Select(value => new
    {
        type = value.AttributeType.AssemblyQualifiedName,
        constructor = value.Constructor.ToString(),
        arguments = value.ConstructorArguments.Select(Argument).ToArray(),
        namedArguments = value.NamedArguments.Select(argument => new
        {
            argument.MemberName,
            argument.IsField,
            value = Argument(argument.TypedValue),
        }).ToArray(),
    }).Cast<object>().ToArray();

    private static object Argument(CustomAttributeTypedArgument value) => new
    {
        type = value.ArgumentType.AssemblyQualifiedName,
        value = value.Value is IEnumerable<CustomAttributeTypedArgument> sequence ? sequence.Select(Argument).ToArray()
            : value.Value is Type type ? (object?)type.AssemblyQualifiedName : value.Value,
    };

    private static string Hash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }
}
