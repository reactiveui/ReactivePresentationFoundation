using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
if (args is not [var reference, var core, var candidate, var output]) throw new ArgumentException("PUBLIC_DESKTOP_REF CORE_REF OWN_CANDIDATE_DIRECTORY NEW_JSON");
using var canonical = Make(reference, core);
using var implementation = Make(candidate, core, reference);
string[] names =
[
    "System.Windows.Automation.AutomationHeadingLevel",
    "System.Windows.Automation.AutomationLiveSetting",
    "System.Windows.Automation.Peers.AutomationControlType",
    "System.Windows.Automation.Peers.AutomationEvents",
    "System.Windows.Automation.Peers.AutomationOrientation",
    "System.Windows.Automation.Peers.PatternInterface",
];
var expected = canonical.LoadFromAssemblyPath(Path.Combine(reference, "PresentationCore.dll"));
var actual = implementation.LoadFromAssemblyPath(Path.Combine(candidate, "PresentationCore.dll"));
var records = names.Select(name => new { name, reference = Snapshot(expected.GetType(name, true)!), candidate = actual.GetType(name) is { } type ? Snapshot(type) : null }).ToArray();
var failures = records.Where(record => JsonSerializer.Serialize(record.reference) != JsonSerializer.Serialize(record.candidate)).Select(record => record.name).ToArray();
if (File.Exists(output)) throw new IOException("Output must be new.");
File.WriteAllText(output, JsonSerializer.Serialize(new { passed = failures.Length == 0, failures, scope = "Exact six enum public metadata including typed attributes, all literal names/values, underlying field/type flags and effective value-type NRT. No normalization, WPF execution or Microsoft body inspection.", inputs = new[] { Guard(expected.Location), Guard(actual.Location) }, records }, new JsonSerializerOptions { WriteIndented = true }) + "\n");
return failures.Length == 0 ? 0 : 1;
static BindingFlags Flags() => BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
static bool Accessible(MethodBase m) => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly;
static object Snapshot(Type t) => new {
    t.FullName, owner = t.Assembly.GetName().Name, flags = t.Attributes.ToString(), baseType = t.BaseType?.ToString(), interfaces = t.GetInterfaces().Select(i => i.ToString()).Order(StringComparer.Ordinal).ToArray(), attributes = Attrs(t.GetCustomAttributesData()),
    constructors = t.GetConstructors(Flags()).Where(Accessible).Select(c => new { flags = c.Attributes.ToString(), implementationFlags = c.GetMethodImplementationFlags().ToString(), callingConvention = c.CallingConvention.ToString(), attributes = Attrs(c.GetCustomAttributesData()), parameters = c.GetParameters().Select(Position).ToArray() }).ToArray(),
    methods = t.GetMethods(Flags()).Where(Accessible).OrderBy(m => m.ToString(), StringComparer.Ordinal).Select(m => new { m.Name, flags = m.Attributes.ToString(), implementationFlags = m.GetMethodImplementationFlags().ToString(), callingConvention = m.CallingConvention.ToString(), attributes = Attrs(m.GetCustomAttributesData()), returns = Position(m.ReturnParameter), parameters = m.GetParameters().Select(Position).ToArray() }).ToArray(),
    properties = t.GetProperties(Flags()).Where(p => (p.GetMethod ?? p.SetMethod) is { } m && Accessible(m)).OrderBy(p => p.Name, StringComparer.Ordinal).Select(p => new { p.Name, type = p.PropertyType.ToString(), flags = p.Attributes.ToString(), nullable = Tree(new NullabilityInfoContext().Create(p)), attributes = Attrs(p.GetCustomAttributesData()), getter = p.GetMethod?.Attributes.ToString(), setter = p.SetMethod?.Attributes.ToString(), indexParameters = p.GetIndexParameters().Select(Position).ToArray() }).ToArray(),
    events = t.GetEvents(Flags()).Where(e => e.AddMethod is { } m && Accessible(m)).OrderBy(e => e.Name, StringComparer.Ordinal).Select(e => new { e.Name, type = e.EventHandlerType?.ToString(), flags = e.Attributes.ToString(), nullable = Tree(new NullabilityInfoContext().Create(e)), attributes = Attrs(e.GetCustomAttributesData()), add = e.AddMethod?.Attributes.ToString(), remove = e.RemoveMethod?.Attributes.ToString() }).ToArray(),
    fields = t.GetFields(Flags()).Where(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly).OrderBy(f => f.Name, StringComparer.Ordinal).Select(f => new { f.Name, type = f.FieldType.ToString(), flags = f.Attributes.ToString(), nullable = Tree(new NullabilityInfoContext().Create(f)), attributes = Attrs(f.GetCustomAttributesData()), constant = f.IsLiteral ? f.GetRawConstantValue() : null }).ToArray()
};
static object Position(ParameterInfo p) => new { p.Position, p.Name, type = p.ParameterType.ToString(), flags = p.Attributes.ToString(), p.IsOptional, p.HasDefaultValue, defaultValue = p.HasDefaultValue ? p.RawDefaultValue?.ToString() : null, nullable = Tree(new NullabilityInfoContext().Create(p)), attributes = Attrs(p.GetCustomAttributesData()), requiredModifiers = p.GetRequiredCustomModifiers().Select(t => t.ToString()).ToArray(), optionalModifiers = p.GetOptionalCustomModifiers().Select(t => t.ToString()).ToArray() };
static string Tree(NullabilityInfo n) => n.ReadState + "/" + n.WriteState + "[" + string.Join(',', n.GenericTypeArguments.Select(Tree)) + "]" + (n.ElementType is null ? "" : "element=" + Tree(n.ElementType));
static string[] Attrs(IEnumerable<CustomAttributeData> xs) => xs.Select(a => JsonSerializer.Serialize(new { type = a.AttributeType.FullName, arguments = a.ConstructorArguments.Select(Arg).ToArray(), namedArguments = a.NamedArguments.Select(n => new { n.MemberName, n.IsField, value = Arg(n.TypedValue) }).ToArray() })).Order(StringComparer.Ordinal).ToArray();
static object Arg(CustomAttributeTypedArgument a) => new { type = a.ArgumentType.ToString(), value = a.Value is IEnumerable<CustomAttributeTypedArgument> many ? many.Select(Arg).ToArray() : a.Value is Type t ? (object?)t.FullName : a.Value };
static MetadataLoadContext Make(string primary, string core, string? fallback = null) { var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); foreach (var dir in new[] { primary, core, fallback }.Where(d => d is not null)) foreach (var path in Directory.GetFiles(dir!, "*.dll")) paths.TryAdd(AssemblyName.GetAssemblyName(path).Name!, path); return new(new PathAssemblyResolver(paths.Values), "System.Runtime"); }
static object Guard(string p) => new { path = Path.GetFullPath(p), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p))) };
