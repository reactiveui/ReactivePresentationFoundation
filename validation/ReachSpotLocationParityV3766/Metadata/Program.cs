using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length < 4)
{
    throw new ArgumentException("Usage: Metadata <label> <assembly> <output.json> <resolver-directory> [...]");
}

var label = args[0];
var assemblyPath = Path.GetFullPath(args[1]);
var output = Path.GetFullPath(args[2]);
var resolverPaths = new[] { assemblyPath }
    .Concat(args.Skip(3).Select(Path.GetFullPath).SelectMany(path => Directory.GetFiles(path, "*.dll")))
    .GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase)
    .Select(group => group.First())
    .ToArray();
using var context = new MetadataLoadContext(new PathAssemblyResolver(resolverPaths), "System.Runtime");
var assembly = context.LoadFromAssemblyPath(assemblyPath);
var nullable = new NullabilityInfoContext();
Func<Type, string?> typeName = Name;
var type = assembly.GetType("System.Windows.Xps.Packaging.SpotLocation", throwOnError: true)!;
var document = new
{
    label,
    source = assemblyPath,
    sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assemblyPath))),
    length = new FileInfo(assemblyPath).Length,
    assembly = assembly.FullName,
    mvid = assembly.ManifestModule.ModuleVersionId,
    types = new[] { Snapshot(type) },
};
Directory.CreateDirectory(Path.GetDirectoryName(output)!);
File.WriteAllText(output, JsonSerializer.Serialize(document, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine);

object Snapshot(Type selectedType)
{
    const BindingFlags declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
    var methods = selectedType.GetConstructors(declared).Cast<MethodBase>()
        .Concat(selectedType.GetMethods(declared))
        .Where(PublicOrProtected)
        .OrderBy(MethodKey, StringComparer.Ordinal)
        .Select(Method)
        .ToArray();
    var properties = selectedType.GetProperties(declared)
        .Where(property => property.GetAccessors(nonPublic: true).Any(PublicOrProtected))
        .OrderBy(property => property.Name, StringComparer.Ordinal)
        .Select(Property)
        .ToArray();
    var publicFields = selectedType.GetFields(declared)
        .Where(field => field.IsPublic | field.IsFamily | field.IsFamilyOrAssembly)
        .OrderBy(field => field.Name, StringComparer.Ordinal)
        .Select(Field)
        .ToArray();
    var events = selectedType.GetEvents(declared)
        .Where(eventInfo => IsAccessible(eventInfo.GetAddMethod(nonPublic: true))
            | IsAccessible(eventInfo.GetRemoveMethod(nonPublic: true))
            | IsAccessible(eventInfo.GetRaiseMethod(nonPublic: true)))
        .OrderBy(eventInfo => eventInfo.Name, StringComparer.Ordinal)
        .Select(Event)
        .ToArray();
    var nestedTypes = selectedType.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic)
        .Where(NestedPublicOrProtected)
        .OrderBy(nested => nested.FullName, StringComparer.Ordinal)
        .Select(nested => new
        {
            name = nested.FullName,
            flags = nested.Attributes.ToString(),
            attributes = Attributes(nested.GetCustomAttributesData()),
        })
        .ToArray();
    var privateFields = selectedType.GetFields(declared)
        .Where(field => !field.IsPublic & !field.IsFamily & !field.IsFamilyOrAssembly)
        .OrderBy(field => field.Name, StringComparer.Ordinal)
        .Select(Field)
        .ToArray();
    return new
    {
        name = selectedType.FullName,
        publicContract = new
        {
            flags = selectedType.Attributes.ToString(),
            baseType = Name(selectedType.BaseType),
            attributes = Attributes(selectedType.GetCustomAttributesData()),
            interfaces = selectedType.GetInterfaces().Select(typeName).Order(StringComparer.Ordinal).ToArray(),
            methods,
            properties,
            fields = publicFields,
            events,
            nestedTypes,
            genericParameters = Array.Empty<object>(),
        },
        privateFields,
    };
}

object Method(MethodBase method) => new
{
    method.Name,
    signature = method.ToString(),
    flags = method.Attributes.ToString(),
    implementation = method.GetMethodImplementationFlags().ToString(),
    attributes = Attributes(method.GetCustomAttributesData()),
    parameters = method.GetParameters().Select(Parameter).ToArray(),
    returns = method is MethodInfo info ? Parameter(info.ReturnParameter) : null,
};

object Property(PropertyInfo property) => new
{
    property.Name,
    type = Name(property.PropertyType),
    flags = property.Attributes.ToString(),
    attributes = Attributes(property.GetCustomAttributesData()),
    requiredModifiers = property.GetRequiredCustomModifiers().Select(typeName).ToArray(),
    optionalModifiers = property.GetOptionalCustomModifiers().Select(typeName).ToArray(),
    accessors = property.GetAccessors(nonPublic: true).Where(PublicOrProtected).OrderBy(MethodKey, StringComparer.Ordinal).Select(Method).ToArray(),
    indexes = property.GetIndexParameters().Select(Parameter).ToArray(),
    nullability = Nullability(nullable.Create(property)),
};

object Field(FieldInfo field) => new
{
    field.Name,
    type = Name(field.FieldType),
    flags = field.Attributes.ToString(),
    attributes = Attributes(field.GetCustomAttributesData()),
    requiredModifiers = field.GetRequiredCustomModifiers().Select(typeName).ToArray(),
    optionalModifiers = field.GetOptionalCustomModifiers().Select(typeName).ToArray(),
};

object Event(EventInfo eventInfo) => new
{
    eventInfo.Name,
    type = Name(eventInfo.EventHandlerType),
    flags = eventInfo.Attributes.ToString(),
    attributes = Attributes(eventInfo.GetCustomAttributesData()),
    add = AccessibleMethod(eventInfo.GetAddMethod(nonPublic: true)),
    remove = AccessibleMethod(eventInfo.GetRemoveMethod(nonPublic: true)),
    raise = AccessibleMethod(eventInfo.GetRaiseMethod(nonPublic: true)),
};

object Parameter(ParameterInfo parameter) => new
{
    parameter.Name,
    parameter.Position,
    type = Name(parameter.ParameterType),
    flags = parameter.Attributes.ToString(),
    parameter.IsIn,
    parameter.IsOut,
    parameter.IsOptional,
    parameter.HasDefaultValue,
    defaultValue = parameter.HasDefaultValue ? parameter.RawDefaultValue?.ToString() : null,
    requiredModifiers = parameter.GetRequiredCustomModifiers().Select(typeName).ToArray(),
    optionalModifiers = parameter.GetOptionalCustomModifiers().Select(typeName).ToArray(),
    attributes = Attributes(parameter.GetCustomAttributesData()),
    nullability = Nullability(nullable.Create(parameter)),
};

object Nullability(NullabilityInfo value) => new
{
    type = Name(value.Type),
    read = value.ReadState.ToString(),
    write = value.WriteState.ToString(),
    element = value.ElementType is null ? null : Nullability(value.ElementType),
    arguments = value.GenericTypeArguments.Select(Nullability).ToArray(),
};

static bool PublicOrProtected(MethodBase method) => method.IsPublic | method.IsFamily | method.IsFamilyOrAssembly;
static bool IsAccessible(MethodBase? method) => method is not null && PublicOrProtected(method);
static bool NestedPublicOrProtected(Type type) => type.IsNestedPublic | type.IsNestedFamily | type.IsNestedFamORAssem;
static string MethodKey(MethodBase method) => string.Concat(method.Name, "|", method.ToString());
static string? Name(Type? type) => type?.AssemblyQualifiedName;
object? AccessibleMethod(MethodInfo? method) => method is not null && PublicOrProtected(method) ? Method(method) : null;
static object[] Attributes(IEnumerable<CustomAttributeData> attributes) => attributes
    .Select(attribute => (object)new
    {
        type = attribute.AttributeType.AssemblyQualifiedName,
        constructor = attribute.Constructor.ToString(),
        arguments = attribute.ConstructorArguments.Select(value => value.ToString()).ToArray(),
        named = attribute.NamedArguments.Select(value => value.ToString()).ToArray(),
    })
    .ToArray();
