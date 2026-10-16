using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

if (args is not [var reference, var core, var candidate, var output]) throw new ArgumentException("Use PUBLIC_REF CORE_REF CANDIDATE NEW_OUTPUT");
using var expected = Make(reference, core);
using var actual = Make(candidate, core, reference);
var e = expected.LoadFromAssemblyPath(Path.Combine(reference, "PresentationFramework.dll")).GetType("System.Windows.ResourceDictionary", true)!;
var a = actual.LoadFromAssemblyPath(Path.Combine(candidate, "PresentationFramework.dll")).GetType(e.FullName!, true)!;
var names = new HashSet<string> { "get_Keys", "get_Values", "get_Item", "set_Item", "Add", "Contains", "Remove", "GetEnumerator", "CopyTo", "get_Count", "get_IsReadOnly", "get_IsFixedSize" };
var actualMethods = a.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
var rows = e.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(m => names.Contains(m.Name)).OrderBy(Key).Select(m =>
{
    var found = actualMethods.SingleOrDefault(c => Key(c) == Key(m));
    return new { key = Key(m), referenceRaw = Contract(m, false), candidateRaw = found is null ? null : Contract(found, false), referenceEffective = Contract(m, true), candidateEffective = found is null ? null : Contract(found, true), rawExact = found is not null && Same(Contract(m, false), Contract(found, false)), effectiveAndSemanticExact = found is not null && Same(Contract(m, true), Contract(found, true)) };
}).ToArray();
var propertyNames = new HashSet<string> { "Keys", "Values", "Item", "Count", "IsReadOnly", "IsFixedSize" };
var actualProperties = a.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
var properties = e.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(p => propertyNames.Contains(p.Name)).OrderBy(p => p.Name).Select(p =>
{
    var found = actualProperties.SingleOrDefault(c => c.Name == p.Name);
    return new { p.Name, reference = Property(p), candidate = found is null ? null : Property(found), exact = found is not null && Same(Property(p), Property(found)) };
}).ToArray();
var context = new NullabilityInfoContext();
var fields = a.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).OrderBy(f => f.Name).Select(f => new { f.Name, type = f.FieldType.ToString(), flags = f.Attributes.ToString(), nullable = Tree(context.Create(f)), rawAttributes = Attrs(f.GetCustomAttributesData(), false) }).ToArray();
Write(output, new { scope = "Twelve selected public canonical callables, six properties; no full ResourceDictionary completion claim. Raw compiler carriers retained; effective comparison excludes only named nullable compiler attributes, not semantic attributes.", reference = Guard(e.Assembly.Location), candidate = Guard(a.Assembly.Location), methodRows = rows.Length, methodRawExact = rows.Count(r => r.rawExact), methodEffectiveSemanticExact = rows.Count(r => r.effectiveAndSemanticExact), propertyRows = properties.Length, propertyExact = properties.Count(p => p.exact), rows, properties, declaredFields = fields, canonicalCollectionInterfacesPresent = new[] { "System.Collections.IDictionary", "System.Collections.ICollection", "System.Collections.IEnumerable" }.ToDictionary(n => n, n => a.GetInterfaces().Any(t => t.FullName == n)), allCandidateInterfaces = a.GetInterfaces().Select(t => t.ToString()).Order().ToArray() });
return 0;

static bool Same(object first, object second) => JsonSerializer.Serialize(first) == JsonSerializer.Serialize(second);
static string Key(MethodInfo method) => method.ReturnType + " " + method.Name + "(" + string.Join(',', method.GetParameters().Select(p => p.ParameterType.ToString())) + ")";
static object Contract(MethodInfo method, bool effective)
{
    var context = new NullabilityInfoContext();
    return new { flags = method.Attributes.ToString(), implementationFlags = method.GetMethodImplementationFlags().ToString(), attributes = Attrs(method.GetCustomAttributesData(), effective), positions = method.GetParameters().Prepend(method.ReturnParameter).Select(p => new { p.Position, p.Name, flags = p.Attributes.ToString(), p.HasDefaultValue, nullable = Tree(context.Create(p)), attributes = Attrs(p.GetCustomAttributesData(), effective) }).ToArray() };
}
static object Property(PropertyInfo property) => new { type = property.PropertyType.ToString(), flags = property.Attributes.ToString(), attributes = Attrs(property.GetCustomAttributesData(), true), nullable = Tree(new NullabilityInfoContext().Create(property)), indexParameters = property.GetIndexParameters().Select(p => new { p.Name, type = p.ParameterType.ToString(), flags = p.Attributes.ToString(), nullable = Tree(new NullabilityInfoContext().Create(p)) }).ToArray() };
static string Tree(NullabilityInfo info) => info.ReadState + "/" + info.WriteState + "[" + string.Join(',', info.GenericTypeArguments.Select(Tree)) + "]" + (info.ElementType is null ? "" : "element=" + Tree(info.ElementType));
static bool NullableAttribute(string? name) => name is "System.Runtime.CompilerServices.NullableAttribute" or "System.Runtime.CompilerServices.NullableContextAttribute" or "System.Runtime.CompilerServices.NullablePublicOnlyAttribute";
static string[] Attrs(IEnumerable<CustomAttributeData> attrs, bool effective) => attrs.Where(a => !effective || !NullableAttribute(a.AttributeType.FullName)).Select(a => JsonSerializer.Serialize(new { type = a.AttributeType.FullName, arguments = a.ConstructorArguments.Select(Arg).ToArray(), namedArguments = a.NamedArguments.Select(n => new { n.MemberName, n.IsField, value = Arg(n.TypedValue) }).ToArray() })).Order(StringComparer.Ordinal).ToArray();
static object Arg(CustomAttributeTypedArgument value) => new { type = value.ArgumentType.ToString(), value = value.Value is IEnumerable<CustomAttributeTypedArgument> many ? many.Select(Arg).ToArray() : value.Value is Type type ? (object?)type.FullName : value.Value };
static MetadataLoadContext Make(string primary, string core, string? fallback = null)
{
    var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    foreach (var dir in new[] { primary, core, fallback }.Where(d => d is not null)) foreach (var path in Directory.GetFiles(dir!, "*.dll")) paths.TryAdd(AssemblyName.GetAssemblyName(path).Name!, path);
    return new(new PathAssemblyResolver(paths.Values), "System.Runtime");
}
static object Guard(string path) => new { path = Path.GetFullPath(path), bytes = new FileInfo(path).Length, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) };
static void Write(string path, object value)
{
    if (File.Exists(path)) throw new IOException("Output must be new.");
    File.WriteAllText(path, JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }) + "\n");
}
