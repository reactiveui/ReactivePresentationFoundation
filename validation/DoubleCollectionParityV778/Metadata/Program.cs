using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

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
var names = new[] { "System.Windows.Media.DoubleCollection", "System.Windows.Media.DoubleCollectionConverter", "System.Windows.Media.Converters.DoubleCollectionValueSerializer" };
Console.WriteLine(JsonSerializer.Serialize(new { source = assembly, sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(assembly))), contract = names.Select(n => Contract(loaded.GetType(n, true)!)) }, new JsonSerializerOptions { WriteIndented = true }));
