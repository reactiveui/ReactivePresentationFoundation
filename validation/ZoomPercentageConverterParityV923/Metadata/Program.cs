using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml.Linq;

if (args[0] == "controls")
{
    var source = JsonNode.Parse(File.ReadAllText(args[1]))!;
    var directory = args[2];
    Directory.CreateDirectory(directory);
    File.WriteAllText(Path.Combine(directory, "whitespace.json"), source.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    var flags = source.DeepClone();
    flags["contract"]!["attributes"] = "Public";
    File.WriteAllText(Path.Combine(directory, "typeflags.json"), flags.ToJsonString());
    var parameter = source.DeepClone();
    parameter["contract"]!["methods"]![0]!["parameters"]![0]!["Name"] = "changedConnectionId";
    File.WriteAllText(Path.Combine(directory, "parameter.json"), parameter.ToJsonString());
    foreach (var mutation in new[] { "missing-method", "target-type", "target-nullability", "return-type", "extra-member" })
    {
        var changed = source.DeepClone();
        var mutatedContract = changed["contract"]!;
        switch (mutation)
        {
            case "missing-method": mutatedContract["methods"]!.AsArray().Clear(); break;
            case "target-type": mutatedContract["methods"]![0]!["parameters"]![1]!["type"] = "System.String"; break;
            case "target-nullability": mutatedContract["methods"]![0]!["parameters"]![1]!["read"] = "Nullable"; break;
            case "return-type": mutatedContract["methods"]![0]!["returns"]!["type"] = "System.Int32"; break;
            case "extra-member": mutatedContract["methods"]!.AsArray().Add(mutatedContract["methods"]![0]!.DeepClone()); break;
        }
        File.WriteAllText(Path.Combine(directory, mutation + ".json"), changed.ToJsonString());
    }
    return;
}

if (args[0] == "compare")
{
    using var left = JsonDocument.Parse(File.ReadAllText(args[1]));
    using var right = JsonDocument.Parse(File.ReadAllText(args[2]));
    var same = JsonElement.DeepEquals(left.RootElement.GetProperty("contract"), right.RootElement.GetProperty("contract"));
    Console.WriteLine(JsonSerializer.Serialize(new { passed = same, scope = "Complete public declared type/member signatures, flags, custom attributes, return and parameter metadata including effective nullability" }));
    Environment.ExitCode = same ? 0 : 1;
    return;
}
var assembly = Path.GetFullPath(args[0]);
var typeName = args.Length > 2 ? args[2] : "System.Windows.Documents.ZoomPercentageConverter";
if (typeName != "System.Windows.Documents.ZoomPercentageConverter")
    throw new ArgumentException($"Unsupported converter type: {typeName}", nameof(args));
var core = "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
var refDir = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
var paths = Directory.GetFiles(Path.GetDirectoryName(assembly)!, "*.dll").Concat(Directory.GetFiles(refDir, "*.dll")).Concat(Directory.GetFiles(core, "*.dll")).GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(g => g.First());
using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
var type = context.LoadFromAssemblyPath(assembly).GetType(typeName, true)!;
var nullability = new NullabilityInfoContext();
object[] Attrs(IEnumerable<CustomAttributeData> attrs) => attrs.OrderBy(a => a.AttributeType.FullName, StringComparer.Ordinal).Select(a => new { type = a.AttributeType.FullName, constructor = a.Constructor.ToString(), arguments = a.ConstructorArguments.Select(v => new { type = v.ArgumentType.FullName, value = v.Value?.ToString() }), named = a.NamedArguments.Select(v => new { name = v.MemberName, type = v.TypedValue.ArgumentType.FullName, value = v.TypedValue.Value?.ToString() }) }).Cast<object>().ToArray();
object Parameter(ParameterInfo p) => new { p.Name, type = p.ParameterType.FullName, attributes = p.Attributes.ToString(), p.HasDefaultValue, defaultValue = p.HasDefaultValue ? p.RawDefaultValue?.ToString() : null, optional = p.IsOptional, requiredModifiers = p.GetRequiredCustomModifiers().Select(t => t.FullName), optionalModifiers = p.GetOptionalCustomModifiers().Select(t => t.FullName), read = nullability.Create(p).ReadState.ToString(), write = nullability.Create(p).WriteState.ToString(), customAttributes = Attrs(p.GetCustomAttributesData()) };
object Method(MethodBase m) => new { m.Name, attributes = m.Attributes.ToString(), implementation = m.GetMethodImplementationFlags().ToString(), callingConvention = m.CallingConvention.ToString(), customAttributes = Attrs(m.GetCustomAttributesData()), parameters = m.GetParameters().Select(Parameter), returns = m is MethodInfo mi ? Parameter(mi.ReturnParameter) : null };
var contract = new { name = type.FullName, attributes = type.Attributes.ToString(), baseType = type.BaseType?.FullName, interfaces = type.GetInterfaces().Select(t => t.FullName), genericArguments = type.GetGenericArguments().Select(t => t.FullName), nestedTypes = type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Select(t => t.FullName), customAttributes = Attrs(type.GetCustomAttributesData()), constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Select(Method), methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).OrderBy(m => m.Name, StringComparer.Ordinal).Select(Method), fields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Select(f => f.Name), properties = type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Select(f => f.Name), events = type.GetEvents(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Select(f => f.Name) };
Console.WriteLine(JsonSerializer.Serialize(new { source = assembly, sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(assembly))), contract }, new JsonSerializerOptions { WriteIndented = true }));
if (args.Length > 1)
{
    var typePrefix = "T:" + typeName;
    var constructorPrefix = "C:" + typeName + ".";
    var methodPrefix = "M:" + typeName + ".";
    var members = XDocument.Load(Path.Combine(refDir, "PresentationFramework.xml")).Descendants("member").Where(m =>
    {
        var name = (string?)m.Attribute("name");
        return name == typePrefix
            || name?.StartsWith(constructorPrefix, StringComparison.Ordinal) == true
            || name?.StartsWith(methodPrefix, StringComparison.Ordinal) == true;
    });
    File.WriteAllText(args[1], new XElement("members", members).ToString());
}
