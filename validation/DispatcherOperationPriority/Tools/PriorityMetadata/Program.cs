using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
if (args is not [var reference, var core, var candidate, var output]) throw new ArgumentException("PUBLICREF COREREF PRIVATEPRODUCTS NEW.json");
using var expected = Make(reference, core);
using var actual = Make(candidate, core, reference);
var e = expected.LoadFromAssemblyPath(Path.Combine(reference, "WindowsBase.dll")).GetType("System.Windows.Threading.DispatcherOperation", true)!;
var a = actual.LoadFromAssemblyPath(Path.Combine(candidate, "RPF.WindowsBase.dll")).GetType(e.FullName!, true)!;
var eProperty = e.GetProperty("Priority", Flags())!;
var aProperty = a.GetProperty("Priority", Flags())!;
var canonical = Snapshot(eProperty);
var implementation = Snapshot(aProperty);
var exact = JsonSerializer.Serialize(canonical) == JsonSerializer.Serialize(implementation);
var generic = actual.LoadFromAssemblyPath(Path.Combine(candidate, "RPF.WindowsBase.dll")).GetType("System.Windows.Threading.DispatcherOperation`1", true)!;
var inherited = generic.GetProperty("Priority")!;
var baseSlotInherited = inherited.DeclaringType == a && inherited.SetMethod!.MetadataToken == aProperty.SetMethod!.MetadataToken && inherited.SetMethod.Module == aProperty.SetMethod.Module && !aProperty.SetMethod!.IsVirtual;
using var file = new FileStream(output, FileMode.CreateNew, FileAccess.Write);
JsonSerializer.Serialize(file, new { passed = exact && baseSlotInherited, rawTypedAttributesAndEffectiveNrtExact = exact, baseSlotInherited,
    scope = "Selected property plus getter/setter slot/flags/modifiers/defaults/names/recursive effective NRT and typed custom attributes. Public reference metadata only; no target code or Microsoft body read.",
    reference = Guard(e.Assembly.Location), candidate = Guard(a.Assembly.Location), canonical, implementation }, new JsonSerializerOptions { WriteIndented = true });
return exact && baseSlotInherited ? 0 : 1;
static object Snapshot(PropertyInfo p) => new { p.Name, type = p.PropertyType.FullName, flags = p.Attributes.ToString(), nullable = Tree(new NullabilityInfoContext().Create(p)), attributes = Attrs(p.GetCustomAttributesData()),
    requiredModifiers = p.GetRequiredCustomModifiers().Select(t => t.FullName).ToArray(), optionalModifiers = p.GetOptionalCustomModifiers().Select(t => t.FullName).ToArray(),
    getter = Method(p.GetMethod!), setter = Method(p.SetMethod!), indexParameters = p.GetIndexParameters().Select(Position).ToArray() };
static object Method(MethodInfo m) => new { m.Name, flags = m.Attributes.ToString(), implementationFlags = m.GetMethodImplementationFlags().ToString(), callingConvention = m.CallingConvention.ToString(), attributes = Attrs(m.GetCustomAttributesData()), returns = Position(m.ReturnParameter), parameters = m.GetParameters().Select(Position).ToArray() };
static BindingFlags Flags() => BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
static object Position(ParameterInfo p) => new { p.Position, p.Name, type = p.ParameterType.FullName, flags = p.Attributes.ToString(), p.IsOptional, p.HasDefaultValue, defaultValue = p.HasDefaultValue ? p.RawDefaultValue?.ToString() : null, nullable = Tree(new NullabilityInfoContext().Create(p)), attributes = Attrs(p.GetCustomAttributesData()) };
static string Tree(NullabilityInfo n) => n.ReadState + "/" + n.WriteState + "[" + string.Join(',', n.GenericTypeArguments.Select(Tree)) + "]" + (n.ElementType is null ? "" : "element=" + Tree(n.ElementType));
static string[] Attrs(IEnumerable<CustomAttributeData> xs) => xs.Select(a => JsonSerializer.Serialize(new { type = a.AttributeType.FullName, arguments = a.ConstructorArguments.Select(Arg).ToArray(), namedArguments = a.NamedArguments.Select(n => new { n.MemberName, n.IsField, value = Arg(n.TypedValue) }).ToArray() })).Order(StringComparer.Ordinal).ToArray();
static object Arg(CustomAttributeTypedArgument a) => new { type = a.ArgumentType.ToString(), value = a.Value is IEnumerable<CustomAttributeTypedArgument> many ? many.Select(Arg).ToArray() : a.Value is Type t ? (object?)t.FullName : a.Value };
static MetadataLoadContext Make(string primary, string core, string? fallback = null) { var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); foreach (var dir in new[] { primary, core, fallback }.Where(d => d is not null)) foreach (var path in Directory.GetFiles(dir!, "*.dll")) paths.TryAdd(AssemblyName.GetAssemblyName(path).Name!, path); return new(new PathAssemblyResolver(paths.Values), "System.Runtime"); }
static object Guard(string p) => new { path = Path.GetFullPath(p), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p))) };
