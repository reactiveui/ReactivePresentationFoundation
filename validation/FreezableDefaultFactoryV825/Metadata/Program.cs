using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

if (args[0] == "controls")
{
    var source = JsonNode.Parse(File.ReadAllText(args[1]))!;
    var directory = args[2];
    Directory.CreateDirectory(directory);
    var receipts = new List<object>();
    void Control(string name, bool expected, Action<JsonNode> mutate)
    {
        var candidate = source.DeepClone();
        mutate(candidate);
        var rawExact = JsonNode.DeepEquals(source["contract"], candidate["contract"]);
        var semanticEqual = JsonNode.DeepEquals(SemanticContract(source["contract"]), SemanticContract(candidate["contract"]));
        if (semanticEqual != expected || rawExact)
            throw new InvalidOperationException($"Control {name} did not distinguish the expected contract difference.");
        File.WriteAllText(Path.Combine(directory, name + ".json"), candidate.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        receipts.Add(new { name, rawExact, semanticEqual, expected, passed = semanticEqual == expected });
    }
    Control("nullable-encoding", true, node => ((JsonArray)node["contract"]![0]!["attributes"]!).Add(JsonSerializer.SerializeToNode(new
    {
        type = "System.Runtime.CompilerServices.NullableContextAttribute",
        constructor = "System.Void .ctor(System.Byte)",
        arguments = new[] { new { type = "System.Byte", value = "1" } },
        named = Array.Empty<object>()
    })));
    Control("effective-nullability", false, node =>
    {
        var value = Objects(node["contract"]!).First(x => x.ContainsKey("read"));
        value["read"] = value["read"]!.GetValue<string>() == "Nullable" ? "NotNull" : "Nullable";
    });
    Control("member-flags", false, node =>
    {
        var method = Objects(node["contract"]!).First(x => x.ContainsKey("implementation"));
        method["flags"] = method["flags"]!.GetValue<string>() + ", Final";
    });
    Control("extra-protected", false, node =>
    {
        var methods = (JsonArray)node["contract"]![0]!["methods"]!;
        var method = methods[0]!.DeepClone();
        method["Name"] = "ExtraProtectedControl";
        method["flags"] = "Family, HideBySig";
        methods.Add(method);
    });
    Control("parameter-name", false, node =>
    {
        var method = Objects(node["contract"]!).First(x => x["parameters"] is JsonArray parameters && parameters.Count > 0);
        method["parameters"]![0]!["Name"] = "ChangedParameterControl";
    });
    Control("type-identity", false, node => node["contract"]![0]!["name"] = "System.Windows.ChangedTypeControl");
    Console.WriteLine(JsonSerializer.Serialize(new { passed = true, controls = receipts }));
    return;
}

if (args[0] == "compare")
{
    var left = JsonNode.Parse(File.ReadAllText(args[1]))!;
    var right = JsonNode.Parse(File.ReadAllText(args[2]))!;
    var rawExact = JsonNode.DeepEquals(left["contract"], right["contract"]);
    var semanticEqual = JsonNode.DeepEquals(SemanticContract(left["contract"]), SemanticContract(right["contract"]));
    Console.WriteLine(JsonSerializer.Serialize(new { passed = semanticEqual, rawExact, semanticEqual, scope = "All declared public/protected metadata, including RPF infrastructure overrides; only compiler NullableAttribute and NullableContextAttribute encoding excluded from semantic comparison; effective read/write nullability retained; no API delta filtering; baseline provenance is defined by the input captures" }));
    Environment.ExitCode = semanticEqual ? 0 : 1;
    return;
}
var assemblyPath = Path.GetFullPath(args[0]);
var core = "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
var desktop = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
var paths = Directory.GetFiles(Path.GetDirectoryName(assemblyPath)!, "*.dll").Concat(Directory.GetFiles(desktop, "*.dll")).Concat(Directory.GetFiles(core, "*.dll")).GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(g => g.First());
using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
var assembly = context.LoadFromAssemblyPath(assemblyPath);
var contracts = new List<object>();
foreach (var name in new[] { "System.Windows.PropertyMetadata", "System.Windows.DependencyObject", "System.Windows.Freezable" })
{
var type = assembly.GetType(name, true)!;
var nullable = new NullabilityInfoContext();
const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
bool Visible(MethodBase m) => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly;
object[] Attributes(IEnumerable<CustomAttributeData> data) => data.OrderBy(a => a.AttributeType.FullName, StringComparer.Ordinal).Select(a => new { type = a.AttributeType.FullName, constructor = a.Constructor.ToString(), arguments = a.ConstructorArguments.Select(x => new { type = x.ArgumentType.FullName, value = x.Value?.ToString() }), named = a.NamedArguments.OrderBy(x => x.MemberName, StringComparer.Ordinal).Select(x => new { name = x.MemberName, type = x.TypedValue.ArgumentType.FullName, value = x.TypedValue.Value?.ToString() }) }).Cast<object>().ToArray();
object Parameter(ParameterInfo p) => new { p.Name, type = p.ParameterType.FullName, flags = p.Attributes.ToString(), p.HasDefaultValue, defaultValue = p.HasDefaultValue ? p.RawDefaultValue?.ToString() : null, requiredModifiers = p.GetRequiredCustomModifiers().Select(t => t.FullName), optionalModifiers = p.GetOptionalCustomModifiers().Select(t => t.FullName), read = nullable.Create(p).ReadState.ToString(), write = nullable.Create(p).WriteState.ToString(), attributes = Attributes(p.GetCustomAttributesData()) };
object Method(MethodBase m) => new { m.Name, flags = m.Attributes.ToString(), implementation = m.GetMethodImplementationFlags().ToString(), convention = m.CallingConvention.ToString(), attributes = Attributes(m.GetCustomAttributesData()), parameters = m.GetParameters().Select(Parameter), returns = m is MethodInfo mi ? Parameter(mi.ReturnParameter) : null };
var contract = new {
    name = type.FullName, flags = type.Attributes.ToString(), baseType = type.BaseType?.FullName,
    interfaces = type.GetInterfaces().Select(t => t.FullName).OrderBy(x => x, StringComparer.Ordinal), attributes = Attributes(type.GetCustomAttributesData()),
    constructors = type.GetConstructors(Flags).Where(Visible).OrderBy(m => m.ToString(), StringComparer.Ordinal).Select(Method),
    methods = type.GetMethods(Flags).Where(Visible).OrderBy(m => m.ToString(), StringComparer.Ordinal).Select(Method),
    fields = type.GetFields(Flags).Where(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly).OrderBy(f => f.Name, StringComparer.Ordinal).Select(f => new { f.Name, type = f.FieldType.FullName, flags = f.Attributes.ToString(), attributes = Attributes(f.GetCustomAttributesData()), read = nullable.Create(f).ReadState.ToString(), write = nullable.Create(f).WriteState.ToString() }),
    properties = type.GetProperties(Flags).Where(p => p.GetAccessors(true).Any(Visible)).OrderBy(p => p.Name, StringComparer.Ordinal).Select(p => new { p.Name, type = p.PropertyType.FullName, flags = p.Attributes.ToString(), attributes = Attributes(p.GetCustomAttributesData()), accessors = p.GetAccessors(true).Where(Visible).Select(Method), indexes = p.GetIndexParameters().Select(Parameter), read = nullable.Create(p).ReadState.ToString(), write = nullable.Create(p).WriteState.ToString() }),
    events = type.GetEvents(Flags).Where(e => e.GetAddMethod(true) is { } add && Visible(add)).OrderBy(e => e.Name, StringComparer.Ordinal).Select(e => new { e.Name, type = e.EventHandlerType!.FullName, flags = e.Attributes.ToString(), attributes = Attributes(e.GetCustomAttributesData()) })
};
contracts.Add(contract);
}
Console.WriteLine(JsonSerializer.Serialize(new { source = assemblyPath, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assemblyPath))), contract = contracts }, new JsonSerializerOptions { WriteIndented = true }));

static JsonNode? SemanticContract(JsonNode? contract)
{
    var normalized = contract?.DeepClone();
    if (normalized is null) return null;
    foreach (var value in Objects(normalized))
    {
        if (value["attributes"] is not JsonArray attributes) continue;
        for (var index = attributes.Count - 1; index >= 0; index--)
        {
            if (attributes[index] is JsonObject attribute && attribute["type"]?.GetValue<string>() is
                "System.Runtime.CompilerServices.NullableAttribute" or "System.Runtime.CompilerServices.NullableContextAttribute")
                attributes.RemoveAt(index);
        }
    }
    return normalized;
}

static IEnumerable<JsonObject> Objects(JsonNode node)
{
    if (node is JsonObject value)
    {
        yield return value;
        foreach (var child in value.Select(pair => pair.Value).Where(child => child is not null))
            foreach (var descendant in Objects(child!)) yield return descendant;
    }
    else if (node is JsonArray array)
    {
        foreach (var child in array.Where(child => child is not null))
            foreach (var descendant in Objects(child!)) yield return descendant;
    }
}
