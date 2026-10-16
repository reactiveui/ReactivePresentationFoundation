using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

if (args[0] == "compare")
{
    using var left = JsonDocument.Parse(File.ReadAllText(args[1]));
    using var right = JsonDocument.Parse(File.ReadAllText(args[2]));
    var same = left.RootElement.GetProperty("contract").GetRawText() == right.RootElement.GetProperty("contract").GetRawText();
    Console.WriteLine(JsonSerializer.Serialize(new { passed = same, scope = "Complete public declared type/member signatures, flags, custom attributes, return and parameter metadata including effective nullability" }));
    Environment.ExitCode = same ? 0 : 1;
    return;
}
var assembly = Path.GetFullPath(args[0]);
var core = "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
var refDir = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
var paths = Directory.GetFiles(Path.GetDirectoryName(assembly)!, "*.dll").Concat(Directory.GetFiles(refDir, "*.dll")).Concat(Directory.GetFiles(core, "*.dll")).GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(g => g.First());
using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
if (args.Length > 1 && args[1] == "enum")
{
    var enumType = context.LoadFromAssemblyPath(assembly).GetType("System.Windows.Visibility", true)!;
    Console.WriteLine(JsonSerializer.Serialize(new { name = enumType.FullName, flags = enumType.Attributes.ToString(), baseType = enumType.BaseType?.FullName, underlying = enumType.GetEnumUnderlyingType().FullName, fields = enumType.GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => new { f.Name, type = f.FieldType.FullName, flags = f.Attributes.ToString(), constant = f.GetRawConstantValue() }) }, new JsonSerializerOptions { WriteIndented = true }));
    return;
}
var type = context.LoadFromAssemblyPath(assembly).GetType("System.Windows.Controls.BooleanToVisibilityConverter", true)!;
var nullability = new NullabilityInfoContext();
object[] Attrs(IEnumerable<CustomAttributeData> attrs) => attrs.OrderBy(a => a.AttributeType.FullName, StringComparer.Ordinal).Select(a => new { type = a.AttributeType.FullName, constructor = a.Constructor.ToString(), arguments = a.ConstructorArguments.Select(v => new { type = v.ArgumentType.FullName, value = v.Value?.ToString() }), named = a.NamedArguments.Select(v => new { name = v.MemberName, type = v.TypedValue.ArgumentType.FullName, value = v.TypedValue.Value?.ToString() }) }).Cast<object>().ToArray();
object Parameter(ParameterInfo p) => new { p.Name, type = p.ParameterType.FullName, attributes = p.Attributes.ToString(), p.HasDefaultValue, defaultValue = p.HasDefaultValue ? p.RawDefaultValue?.ToString() : null, optional = p.IsOptional, requiredModifiers = p.GetRequiredCustomModifiers().Select(t => t.FullName), optionalModifiers = p.GetOptionalCustomModifiers().Select(t => t.FullName), read = nullability.Create(p).ReadState.ToString(), write = nullability.Create(p).WriteState.ToString(), customAttributes = Attrs(p.GetCustomAttributesData()) };
object Method(MethodBase m) => new { m.Name, attributes = m.Attributes.ToString(), implementation = m.GetMethodImplementationFlags().ToString(), callingConvention = m.CallingConvention.ToString(), customAttributes = Attrs(m.GetCustomAttributesData()), parameters = m.GetParameters().Select(Parameter), returns = m is MethodInfo mi ? Parameter(mi.ReturnParameter) : null };
var contract = new { name = type.FullName, attributes = type.Attributes.ToString(), baseType = type.BaseType?.FullName, interfaces = type.GetInterfaces().Select(t => t.FullName), customAttributes = Attrs(type.GetCustomAttributesData()), constructors = type.GetConstructors().Select(Method), methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).OrderBy(m => m.Name, StringComparer.Ordinal).Select(Method), fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Select(f => f.Name), properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Select(f => f.Name), events = type.GetEvents(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Select(f => f.Name) };
Console.WriteLine(JsonSerializer.Serialize(new { source = assembly, sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(assembly))), contract }, new JsonSerializerOptions { WriteIndented = true }));
if (args.Length > 1)
{
    var members = XDocument.Load(Path.Combine(refDir, "PresentationFramework.xml")).Descendants("member").Where(m => ((string?)m.Attribute("name"))?.Contains("System.Windows.Controls.BooleanToVisibilityConverter", StringComparison.Ordinal) == true);
    File.WriteAllText(args[1], new XElement("members", members).ToString());
}
