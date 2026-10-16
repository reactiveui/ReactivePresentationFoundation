using System.Reflection;
using System.Text.Json;

var references = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
var core = "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
var names = new[] { "DispatcherOperationCallback" };
foreach (var entry in new[] { (Name: "reference", Path: references, Assembly: "WindowsBase"), (Name: "candidate", Path: Path.GetFullPath(args[0]), Assembly: "RPF.WindowsBase") })
{
    var paths = Directory.GetFiles(entry.Path, "*.dll").Concat(Directory.GetFiles(core, "*.dll")).Concat(Directory.GetFiles(references, "*.dll")).GroupBy(Path.GetFileNameWithoutExtension).Select(group => group.First());
    using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
    var assembly = context.LoadFromAssemblyPath(Path.Combine(entry.Path, entry.Assembly + ".dll"));
    foreach (var name in names)
    {
        var type = assembly.GetType("System.Windows.Threading." + name);
        if (type is null) { Console.WriteLine(JsonSerializer.Serialize(new { snapshot = entry.Name, name, missing = true })); continue; }
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var nullable = new NullabilityInfoContext();
        var methods = type.GetConstructors(flags).Cast<MethodBase>().Concat(type.GetMethods(flags)).Where(PublicOrProtected).OrderBy(method => method.ToString(), StringComparer.Ordinal).Select(method => new
        {
            method.Name, signature = method.ToString(), flags = method.Attributes.ToString(), implementation = method.GetMethodImplementationFlags().ToString(), attributes = Attributes(method.GetCustomAttributesData()),
            returns = method is MethodInfo info ? Parameter(info.ReturnParameter) : null,
            parameters = method.GetParameters().Select(Parameter).ToArray(),
        }).ToArray();
        var events = type.GetEvents(flags).Where(value => value.AddMethod is { } add && PublicOrProtected(add)).Select(value => new { value.Name, type = value.EventHandlerType?.FullName, attributes = Attributes(value.GetCustomAttributesData()), nullable = Nullable(nullable.Create(value)) }).ToArray();
        Console.WriteLine(JsonSerializer.Serialize(new { snapshot = entry.Name, name, type.IsAbstract, type.IsSealed, baseType = type.BaseType?.FullName, interfaces = type.GetInterfaces().Select(value => value.FullName).Order(StringComparer.Ordinal).ToArray(), flags = type.Attributes.ToString(), attributes = Attributes(type.GetCustomAttributesData()), methods, events, fields = entry.Name == "candidate" ? type.GetFields(flags).OrderBy(value => value.Name, StringComparer.Ordinal).Select(value => new { value.Name, type = value.FieldType.FullName, flags = value.Attributes.ToString(), attributes = Attributes(value.GetCustomAttributesData()) }).ToArray() : null }));
        object Parameter(ParameterInfo parameter) => new { parameter.Name, type = parameter.ParameterType.FullName, parameter.ParameterType.IsByRef, parameter.IsIn, parameter.IsOut, parameter.IsOptional, parameter.HasDefaultValue, defaultValue = parameter.HasDefaultValue ? parameter.RawDefaultValue?.ToString() : null, requiredModifiers = parameter.GetRequiredCustomModifiers().Select(value => value.FullName).ToArray(), optionalModifiers = parameter.GetOptionalCustomModifiers().Select(value => value.FullName).ToArray(), flags = parameter.Attributes.ToString(), attributes = Attributes(parameter.GetCustomAttributesData()), nullable = Nullable(nullable.Create(parameter)) };
    }
}

static bool PublicOrProtected(MethodBase method) => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly;
static object[] Attributes(IEnumerable<CustomAttributeData> attributes) => attributes.Select(attribute => new { type = attribute.AttributeType.FullName, arguments = attribute.ConstructorArguments.Select(value => new { type = value.ArgumentType.FullName, value = value.ToString() }).ToArray(), namedArguments = attribute.NamedArguments.Select(value => new { value.MemberName, value.IsField, type = value.TypedValue.ArgumentType.FullName, value = value.TypedValue.ToString() }).ToArray() }).Cast<object>().ToArray();
static object Nullable(NullabilityInfo value) => new { type = value.Type.FullName, read = value.ReadState.ToString(), write = value.WriteState.ToString(), element = value.ElementType is null ? null : Nullable(value.ElementType), generic = value.GenericTypeArguments.Select(Nullable).ToArray() };
