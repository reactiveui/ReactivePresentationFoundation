using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

if (args.Length > 0 && args[0] is "--compare" or "--compare-source")
{
    var expected = JsonNode.Parse(File.ReadAllText(args[1]))!["rows"]!;
    var actual = JsonNode.Parse(File.ReadAllText(args[2]))!["rows"]!;
    if (args[0] == "--compare-source") actual[0]!["owner"] = expected[0]!["owner"]!.DeepClone();
    Normalize(expected);
    Normalize(actual);
    bool equal = JsonNode.DeepEquals(expected, actual);
    Console.WriteLine((args[0] == "--compare-source" ? "Full canonical source contract (assembly owner exempt): " : "Full canonical actual-assembly contract: ") + (equal ? "PASS" : "FAIL"));
    Environment.ExitCode = equal ? 0 : 1;
    return;
}

var desktop = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
var core = "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
var file = args.Length == 0 ? Path.Combine(desktop, "PresentationFramework.dll") : Path.GetFullPath(args[0]);
var paths = Directory.GetFiles(Path.GetDirectoryName(file)!, "*.dll").Concat(Directory.GetFiles(core, "*.dll")).Concat(Directory.GetFiles(desktop, "*.dll")).GroupBy(Path.GetFileName).Select(group => group.First());
using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
var assembly = context.LoadFromAssemblyPath(file);
var nullable = new NullabilityInfoContext();
var rows = new[] { "System.Windows.Data.CollectionViewGroup" }.Select(name =>
{
    var type = assembly.GetType(name, true)!;
    const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
    return new
    {
        type = type.FullName, owner = assembly.GetName().Name, type.Attributes, baseType = type.BaseType?.FullName,
        interfaces = type.GetInterfaces().Select(item => item.FullName).Order().ToArray(), attributes = Attributes(type.GetCustomAttributesData()),
        constructors = type.GetConstructors(flags).Where(Accessible).Select(method => new { method.Attributes, parameters = method.GetParameters().Select(Parameter).ToArray(), attributes = Attributes(method.GetCustomAttributesData()) }).ToArray(),
        methods = type.GetMethods(flags).Where(Accessible).Select(method => new { method.Name, method.Attributes, implementation = method.MethodImplementationFlags, returns = Parameter(method.ReturnParameter), parameters = method.GetParameters().Select(Parameter).ToArray(), attributes = Attributes(method.GetCustomAttributesData()) }).ToArray(),
        explicitMethods = type.GetMethods(flags).Where(method => method.Name.StartsWith("System.ComponentModel.INotifyPropertyChanged.", StringComparison.Ordinal)).Select(method => new { method.Name, method.Attributes, implementation = method.MethodImplementationFlags, returns = Parameter(method.ReturnParameter), parameters = method.GetParameters().Select(Parameter).ToArray(), attributes = Attributes(method.GetCustomAttributesData()) }).ToArray(),
        events = type.GetEvents(flags).Where(value => value.GetAddMethod(true) is MethodInfo method && Accessible(method)).Select(value => new { value.Name, type = value.EventHandlerType?.FullName, value.Attributes, attributes = Attributes(value.GetCustomAttributesData()) }).ToArray(),
        properties = type.GetProperties(flags).Where(property => property.GetAccessors(true).Any(Accessible)).Select(property => new { property.Name, type = property.PropertyType.FullName, attributes = Attributes(property.GetCustomAttributesData()), nullable = Describe(nullable.Create(property)) }).ToArray(),
        fields = type.GetFields(flags).Where(field => field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly).Select(field => new { field.Name, type = field.FieldType.FullName, field.Attributes, constant = field.IsLiteral ? field.GetRawConstantValue() : null, attributes = Attributes(field.GetCustomAttributesData()) }).ToArray(),
    };
}).ToArray();
Console.WriteLine(JsonSerializer.Serialize(new { file, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file))), rows, scope = "Public/protected metadata only; no method bodies read or Microsoft code execution." }, new JsonSerializerOptions { WriteIndented = true }));

static bool Accessible(MethodBase method) => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly;
object Parameter(ParameterInfo parameter) => new { parameter.Name, type = parameter.ParameterType.FullName, parameter.Attributes, nullable = Describe(nullable.Create(parameter)), attributes = Attributes(parameter.GetCustomAttributesData()) };
static object Describe(NullabilityInfo value) => new { read = value.ReadState.ToString(), write = value.WriteState.ToString(), element = value.ElementType is null ? null : Describe(value.ElementType), generic = value.GenericTypeArguments.Select(Describe).ToArray() };
static object[] Attributes(IList<CustomAttributeData> values) => values.Select(value => (object)new { type = value.AttributeType.FullName, signature = value.Constructor.ToString(), constructor = value.ConstructorArguments.Select(Argument).ToArray(), named = value.NamedArguments.Select(argument => new { argument.MemberName, argument.IsField, value = Argument(argument.TypedValue) }).ToArray() }).ToArray();
static object Argument(CustomAttributeTypedArgument value) => new { type = value.ArgumentType.FullName, value = value.Value switch { Type type => type.FullName, IList<CustomAttributeTypedArgument> array => (object)array.Select(Argument).ToArray(), _ => value.Value } };
static void Normalize(JsonNode node)
{
    if (node is JsonObject obj)
    {
        foreach (var property in obj.ToArray())
        {
            if (property.Value is null) continue;
            Normalize(property.Value);
            if (property.Key is "methods" or "constructors" or "properties" or "fields" or "explicitMethods" or "events")
                obj[property.Key] = new JsonArray(property.Value.AsArray().Select(value => value!.DeepClone()).OrderBy(value => value.ToJsonString(), StringComparer.Ordinal).ToArray());
        }
    }
    else if (node is JsonArray array) foreach (var child in array) if (child is not null) Normalize(child);
}
