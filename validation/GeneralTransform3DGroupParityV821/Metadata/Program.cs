using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

if (args[0] == "compare")
{
    using var left = JsonDocument.Parse(File.ReadAllText(args[1]));
    using var right = JsonDocument.Parse(File.ReadAllText(args[2]));
    var equal = JsonElement.DeepEquals(left.RootElement.GetProperty("contract"), right.RootElement.GetProperty("contract"));
    Console.WriteLine(JsonSerializer.Serialize(new { passed = equal, scope = "All declared public/protected metadata, including RPF infrastructure overrides; no API delta filtering" }));
    Environment.ExitCode = equal ? 0 : 1;
    return;
}
var assemblyPath = Path.GetFullPath(args[0]);
var core = "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
var desktop = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
var paths = Directory.GetFiles(Path.GetDirectoryName(assemblyPath)!, "*.dll").Concat(Directory.GetFiles(desktop, "*.dll")).Concat(Directory.GetFiles(core, "*.dll")).GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(g => g.First());
using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
var type = context.LoadFromAssemblyPath(assemblyPath).GetType("System.Windows.Media.Media3D.GeneralTransform3DGroup", true)!;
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
Console.WriteLine(JsonSerializer.Serialize(new { source = assemblyPath, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assemblyPath))), contract }, new JsonSerializerOptions { WriteIndented = true }));
