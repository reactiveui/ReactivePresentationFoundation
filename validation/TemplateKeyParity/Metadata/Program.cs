using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

if (args[0] == "compare")
{
    using var left = JsonDocument.Parse(File.ReadAllText(args[1]));
    using var right = JsonDocument.Parse(File.ReadAllText(args[2]));
    bool passed = left.RootElement.GetProperty("contract").GetRawText() == right.RootElement.GetProperty("contract").GetRawText();
    Console.WriteLine(JsonSerializer.Serialize(new { passed, scope = "Complete public/protected declared signatures, constructor-aware custom attributes, flags, parameter names, effective NRT, interfaces, complete public/protected nested types and enum constants, explicit interface method flags" }));
    Environment.ExitCode = passed ? 0 : 1;
    return;
}
string assembly = Path.GetFullPath(args[0]);
string core = "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
string refs = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
var paths = Directory.GetFiles(Path.GetDirectoryName(assembly)!, "*.dll").Concat(Directory.GetFiles(refs, "*.dll")).Concat(Directory.GetFiles(core, "*.dll")).GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(g => g.First());
using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
var type = context.LoadFromAssemblyPath(assembly).GetType("System.Windows.TemplateKey", true)!;
var nullability = new NullabilityInfoContext();
object[] Attrs(IEnumerable<CustomAttributeData> attrs) => attrs.OrderBy(a => a.AttributeType.FullName, StringComparer.Ordinal).Select(a => new { type = a.AttributeType.FullName, constructor = a.Constructor.ToString(), arguments = a.ConstructorArguments.Select(v => new { type = v.ArgumentType.FullName, value = v.Value?.ToString() }), named = a.NamedArguments.Select(v => new { name = v.MemberName, type = v.TypedValue.ArgumentType.FullName, value = v.TypedValue.Value?.ToString() }) }).Cast<object>().ToArray();
object Parameter(ParameterInfo p) => new { p.Name, type = p.ParameterType.FullName, attributes = p.Attributes.ToString(), p.HasDefaultValue, defaultValue = p.HasDefaultValue ? p.RawDefaultValue?.ToString() : null, optional = p.IsOptional, requiredModifiers = p.GetRequiredCustomModifiers().Select(t => t.FullName), optionalModifiers = p.GetOptionalCustomModifiers().Select(t => t.FullName), read = nullability.Create(p).ReadState.ToString(), write = nullability.Create(p).WriteState.ToString(), customAttributes = Attrs(p.GetCustomAttributesData()) };
object Method(MethodBase m) => new { m.Name, attributes = m.Attributes.ToString(), implementation = m.GetMethodImplementationFlags().ToString(), callingConvention = m.CallingConvention.ToString(), customAttributes = Attrs(m.GetCustomAttributesData()), parameters = m.GetParameters().Select(Parameter), returns = m is MethodInfo mi ? Parameter(mi.ReturnParameter) : null };
const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
bool Visible(MethodBase m) => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly;
object Contract(Type type) => new { name = type.FullName, attributes = type.Attributes.ToString(), baseType = type.BaseType?.FullName, interfaces = type.GetInterfaces().Select(t => t.FullName), customAttributes = Attrs(type.GetCustomAttributesData()), constructors = type.GetConstructors(flags).Where(Visible).Select(Method), methods = type.GetMethods(flags).Where(Visible).OrderBy(m => m.Name, StringComparer.Ordinal).Select(Method), fields = type.GetFields(flags).Where(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly).Select(f => new { f.Name, type = f.FieldType.FullName, attributes = f.Attributes.ToString(), customAttributes = Attrs(f.GetCustomAttributesData()), constant = f.IsLiteral ? f.GetRawConstantValue()?.ToString() : null }), properties = type.GetProperties(flags).Where(p => p.GetAccessors(true).Any(Visible)).Select(p => new { p.Name, type = p.PropertyType.FullName, attributes = p.Attributes.ToString(), customAttributes = Attrs(p.GetCustomAttributesData()) }), events = type.GetEvents(flags).Where(e => e.GetAddMethod(true) is { } add && Visible(add)).Select(e => new { e.Name, type = e.EventHandlerType?.FullName, attributes = e.Attributes.ToString(), customAttributes = Attrs(e.GetCustomAttributesData()) })  , nestedTypes = type.GetNestedTypes(flags).Where(t => t.IsNestedPublic || t.IsNestedFamily || t.IsNestedFamORAssem).Select(Contract), explicitInterfaceMethods = type.GetMethods(flags).Where(m => m.IsPrivate && m.IsVirtual && m.IsFinal).OrderBy(m => m.Name, StringComparer.Ordinal).Select(Method) };
var contract = Contract(type);
Console.WriteLine(JsonSerializer.Serialize(new { source = assembly, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly))), contract }, new JsonSerializerOptions { WriteIndented = true }));
