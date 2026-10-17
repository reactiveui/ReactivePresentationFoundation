using System.Text.Json.Nodes;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

if (args[0] == "controls")
{
    var original = JsonNode.Parse(File.ReadAllText(args[1]))!;
    var contract = original["contract"]!;
    var controls = new Dictionary<string, bool>();
    controls["formatting-positive"] = JsonNode.DeepEquals(contract, JsonNode.Parse(original.ToJsonString(new JsonSerializerOptions { WriteIndented = false }))!["contract"]);
    foreach (var mutation in new[] { "flags", "parameter", "nullability", "discovery", "method", "nested" })
    {
        var copy = contract.DeepClone();
        var first = copy["serializers"]![0]!;
        switch (mutation)
        {
            case "flags": first["flags"] = "Public, Sealed"; break;
            case "parameter": first["methods"]![0]!["parameters"]![0]!["Name"] = "wrong"; break;
            case "nullability": first["methods"]![0]!["parameters"]![0]!["read"] = "Nullable"; break;
            case "discovery": copy["discovery"]![0]!["attributes"] = new JsonArray(); break;
            case "method": first["methods"]!.AsArray().RemoveAt(0); break;
            case "nested": first["nested"] = new JsonArray("unexpected"); break;
        }
        controls[mutation + "-negative"] = !JsonNode.DeepEquals(contract, copy);
    }
    Console.WriteLine(JsonSerializer.Serialize(controls));
    Environment.ExitCode = controls.Values.All(v => v) ? 0 : 1;
    return;
}
if (args[0] == "compare")
{
    using var left = JsonDocument.Parse(File.ReadAllText(args[1]));
    using var right = JsonDocument.Parse(File.ReadAllText(args[2]));
    var same = JsonElement.DeepEquals(left.RootElement.GetProperty("contract"), right.RootElement.GetProperty("contract"));
    Console.WriteLine(JsonSerializer.Serialize(new { passed = same }));
    Environment.ExitCode = same ? 0 : 1;
    return;
}
var assembly = Path.GetFullPath(args[0]);
var reference = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
var core = "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
var paths = Directory.GetFiles(Path.GetDirectoryName(assembly)!, "*.dll").Concat(Directory.GetFiles(reference, "*.dll")).Concat(Directory.GetFiles(core, "*.dll")).GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(g => g.First());
using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
var loaded = context.LoadFromAssemblyPath(assembly);
string TypeName(Type type) => type.IsGenericType ? type.GetGenericTypeDefinition().FullName + "[" + string.Join(",", type.GetGenericArguments().Select(TypeName)) + "]" : type.FullName!;
string[] Attributes(IEnumerable<CustomAttributeData> attributes) => attributes.Where(a => a.AttributeType.FullName != "System.Runtime.CompilerServices.NullableAttribute" && a.AttributeType.FullName != "System.Runtime.CompilerServices.NullableContextAttribute").Select(a => a.ToString()).Order(StringComparer.Ordinal).ToArray();
var nullability = new NullabilityInfoContext();
object Parameter(ParameterInfo p) => new { read = nullability.Create(p).ReadState.ToString(), write = nullability.Create(p).WriteState.ToString(), p.Name, type = TypeName(p.ParameterType), flags = p.Attributes.ToString(), p.IsOptional, p.HasDefaultValue, defaults = p.HasDefaultValue ? p.RawDefaultValue?.ToString() : null, required = p.GetRequiredCustomModifiers().Select(TypeName), optional = p.GetOptionalCustomModifiers().Select(TypeName), attributes = Attributes(p.GetCustomAttributesData()) };
object Method(MethodBase m) => new { m.Name, flags = m.Attributes.ToString(), implementation = m.GetMethodImplementationFlags().ToString(), parameters = m.GetParameters().Select(Parameter), returns = m is MethodInfo mi ? Parameter(mi.ReturnParameter) : null, attributes = Attributes(m.GetCustomAttributesData()) };
const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static;
object Contract(Type t) => new { name = t.FullName, flags = t.Attributes.ToString(), baseType = TypeName(t.BaseType!), interfaces = t.GetInterfaces().Select(TypeName).Order(StringComparer.Ordinal), attributes = Attributes(t.GetCustomAttributesData()), constructors = t.GetConstructors(flags).Where(m => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly).OrderBy(m => m.ToString(), StringComparer.Ordinal).Select(Method), methods = t.GetMethods(flags).Where(m => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly).OrderBy(m => m.ToString(), StringComparer.Ordinal).Select(Method), properties = t.GetProperties(flags).Where(p => p.GetAccessors(true).Any(m => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly)).OrderBy(p => p.Name).Select(p => new { p.Name, type = TypeName(p.PropertyType), read = nullability.Create(p).ReadState.ToString(), write = nullability.Create(p).WriteState.ToString(), attributes = Attributes(p.GetCustomAttributesData()), indices = p.GetIndexParameters().Select(Parameter) }), fields = t.GetFields(flags).Where(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly).Select(f => new { f.Name, type = TypeName(f.FieldType), flags = f.Attributes.ToString() }), events = t.GetEvents(flags).Where(e => e.AddMethod!.IsPublic).Select(e => new { e.Name, type = TypeName(e.EventHandlerType!) }), nested = t.GetNestedTypes(BindingFlags.Public).OrderBy(n => n.FullName).Select(Contract) };
var names = new[] { "System.Windows.Media.Media3D.Converters.Matrix3DValueSerializer", "System.Windows.Media.Media3D.Converters.Point3DValueSerializer", "System.Windows.Media.Media3D.Converters.Point4DValueSerializer", "System.Windows.Media.Media3D.Converters.QuaternionValueSerializer", "System.Windows.Media.Media3D.Converters.Rect3DValueSerializer", "System.Windows.Media.Media3D.Converters.Size3DValueSerializer", "System.Windows.Media.Media3D.Converters.Vector3DValueSerializer" };
var discovery = new[] { "System.Windows.Media.Media3D.Matrix3D", "System.Windows.Media.Media3D.Point3D", "System.Windows.Media.Media3D.Point4D", "System.Windows.Media.Media3D.Quaternion", "System.Windows.Media.Media3D.Rect3D", "System.Windows.Media.Media3D.Size3D", "System.Windows.Media.Media3D.Vector3D" };
Console.WriteLine(JsonSerializer.Serialize(new { source = assembly, sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(assembly))), contract = new { serializers = names.Select(n => Contract(loaded.GetType(n, true)!)), discovery = discovery.Select(n => new { name = n, attributes = Attributes(loaded.GetType(n, true)!.GetCustomAttributesData().Where(a => a.AttributeType.FullName == "System.Windows.Markup.ValueSerializerAttribute")) }) } }, new JsonSerializerOptions { WriteIndented = true }));
