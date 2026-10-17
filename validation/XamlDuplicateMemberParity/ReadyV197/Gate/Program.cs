using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

const string Target = "System.Xaml.XamlDuplicateMemberException";
const string DesktopRefs = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
const string CoreRefs = "/workspace/toolchains/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.12/ref/net10.0";
var json = new JsonSerializerOptions { WriteIndented = true };
string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
JsonNode Load(string path) => JsonNode.Parse(File.ReadAllText(path))!;
void Save(string path, object value) { using var f = new FileStream(path, FileMode.CreateNew); JsonSerializer.Serialize(f, value, json); }
Guid Mvid(string path) { using var pe = new PEReader(File.OpenRead(path)); var r = pe.GetMetadataReader(); return r.GetGuid(r.GetModuleDefinition().Mvid); }
object TypeId(Type t) => new { t.FullName, Assembly = t.Assembly.FullName, t.IsArray, Rank = t.IsArray ? t.GetArrayRank() : 0, t.IsByRef, t.IsPointer, t.IsGenericParameter, GenericPosition = t.IsGenericParameter ? t.GenericParameterPosition : -1, Arguments = t.IsGenericType ? t.GetGenericArguments().Select(TypeId).ToArray() : Array.Empty<object>() };
object Arg(CustomAttributeTypedArgument a) => new { Type = TypeId(a.ArgumentType), Value = a.Value is IList<CustomAttributeTypedArgument> list ? (object)list.Select(Arg).ToArray() : a.Value is Type t ? TypeId(t) : a.Value?.ToString() };
object Attr(CustomAttributeData a) => new { Type = TypeId(a.AttributeType), Constructor = a.Constructor.ToString(), Arguments = a.ConstructorArguments.Select(Arg).ToArray(), Named = a.NamedArguments.OrderBy(x => x.MemberName, StringComparer.Ordinal).Select(x => new { x.MemberName, x.IsField, Value = Arg(x.TypedValue) }).ToArray() };
object[] Attrs(IEnumerable<CustomAttributeData> a) => a.OrderBy(x => x.AttributeType.AssemblyQualifiedName, StringComparer.Ordinal).Select(Attr).ToArray();
object Parameter(ParameterInfo p) => new { p.Name, p.Position, Type = TypeId(p.ParameterType), Flags = (int)p.Attributes, p.IsOptional, p.HasDefaultValue, Default = p.HasDefaultValue ? new { Type = p.RawDefaultValue?.GetType().FullName, Value = p.RawDefaultValue?.ToString() } : null, RequiredModifiers = p.GetRequiredCustomModifiers().Select(TypeId).ToArray(), OptionalModifiers = p.GetOptionalCustomModifiers().Select(TypeId).ToArray(), Attributes = Attrs(p.GetCustomAttributesData()) };
bool Visible(MethodBase m) => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly;
object Generic(Type t) => new { Type = TypeId(t), Flags = (int)t.GenericParameterAttributes, Constraints = t.GetGenericParameterConstraints().Select(TypeId).ToArray(), Attributes = Attrs(t.GetCustomAttributesData()) };
object Method(MethodBase m) => new { m.Name, Signature = m.ToString(), Flags = (int)m.Attributes, ImplFlags = (int)m.GetMethodImplementationFlags(), CallingConvention = (int)m.CallingConvention, GenericArguments = m.IsGenericMethod ? m.GetGenericArguments().Select(Generic).ToArray() : Array.Empty<object>(), Parameters = m.GetParameters().Select(Parameter).ToArray(), Return = m is MethodInfo mi ? Parameter(mi.ReturnParameter) : null, Attributes = Attrs(m.GetCustomAttributesData()) };
object Contract(string path)
{
    var paths = new[] { path }.Concat(Directory.GetFiles(Path.GetDirectoryName(path)!, "*.dll")).Concat(Directory.GetFiles(DesktopRefs, "*.dll")).Concat(Directory.GetFiles(CoreRefs, "*.dll"));
    using var context = new MetadataLoadContext(new PathAssemblyResolver(paths.GroupBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase).Select(g => g.First())), "System.Runtime");
    var t = context.LoadFromAssemblyPath(path).GetType(Target, true)!;
    const BindingFlags f = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
    return new { Type = TypeId(t), Base = TypeId(t.BaseType!), Flags = (int)t.Attributes, Attributes = Attrs(t.GetCustomAttributesData()), Interfaces = t.GetInterfaces().OrderBy(x => x.AssemblyQualifiedName, StringComparer.Ordinal).Select(TypeId).ToArray(), GenericArguments = t.IsGenericTypeDefinition ? t.GetGenericArguments().Select(Generic).ToArray() : Array.Empty<object>(), Constructors = t.GetConstructors(f).Where(Visible).OrderBy(x => x.ToString(), StringComparer.Ordinal).Select(Method).ToArray(), Methods = t.GetMethods(f).Where(Visible).OrderBy(x => x.ToString(), StringComparer.Ordinal).Select(Method).ToArray(), Properties = t.GetProperties(f).Where(p => p.GetAccessors(true).Any(Visible)).OrderBy(x => x.Name, StringComparer.Ordinal).Select(p => new { p.Name, Type = TypeId(p.PropertyType), Flags = (int)p.Attributes, Parameters = p.GetIndexParameters().Select(Parameter).ToArray(), RequiredModifiers = p.GetRequiredCustomModifiers().Select(TypeId).ToArray(), OptionalModifiers = p.GetOptionalCustomModifiers().Select(TypeId).ToArray(), Attributes = Attrs(p.GetCustomAttributesData()), Accessors = p.GetAccessors(true).Where(Visible).OrderBy(x => x.ToString(), StringComparer.Ordinal).Select(Method).ToArray() }).ToArray(), Fields = t.GetFields(f).Where(x => x.IsPublic || x.IsFamily || x.IsFamilyOrAssembly).OrderBy(x => x.Name, StringComparer.Ordinal).Select(x => new { x.Name, Type = TypeId(x.FieldType), Flags = (int)x.Attributes, Constant = x.IsLiteral ? x.GetRawConstantValue()?.ToString() : null, RequiredModifiers = x.GetRequiredCustomModifiers().Select(TypeId).ToArray(), OptionalModifiers = x.GetOptionalCustomModifiers().Select(TypeId).ToArray(), Attributes = Attrs(x.GetCustomAttributesData()) }).ToArray(), Events = t.GetEvents(f).Where(x => new[] { x.GetAddMethod(true), x.GetRemoveMethod(true), x.GetRaiseMethod(true) }.Any(m => m is not null && Visible(m))).OrderBy(x => x.Name, StringComparer.Ordinal).Select(x => new { x.Name, Type = TypeId(x.EventHandlerType!), Flags = (int)x.Attributes, Attributes = Attrs(x.GetCustomAttributesData()), Accessors = new[] { x.GetAddMethod(true), x.GetRemoveMethod(true), x.GetRaiseMethod(true) }.Where(m => m is not null && Visible(m)).Select(m => Method(m!)).ToArray() }).ToArray() };
}
string[] Compare(JsonNode expected, JsonNode actual, bool metadata)
{
    if (metadata) return JsonNode.DeepEquals(expected["Contract"], actual["Contract"]) ? [] : ["complete public/protected metadata differs"];
    var failures = new List<string>();
    if (expected["Rows"]!.AsArray().Count != 45) failures.Add("expected corpus must contain exactly 45 cases");
    foreach (var property in new[] { "Schema", "Culture", "NativeBlocks" }) if (!JsonNode.DeepEquals(expected[property], actual[property])) failures.Add(property);
    var er = expected["Rows"]!.AsArray(); var ar = actual["Rows"]!.AsArray();
    var ids = new HashSet<string>(StringComparer.Ordinal); var expectedIds = er.Select(x => x!["Id"]!.GetValue<string>()).ToHashSet(StringComparer.Ordinal);
    foreach (var row in ar) { var id = row!["Id"]!.GetValue<string>(); if (!ids.Add(id)) failures.Add("duplicate:" + id); if (!expectedIds.Contains(id)) failures.Add("extra:" + id); }
    foreach (var row in er) { var id = row!["Id"]!.GetValue<string>(); var match = ar.Where(x => x!["Id"]!.GetValue<string>() == id).ToArray(); if (match.Length == 0) failures.Add("missing:" + id); else if (match.Length == 1 && !JsonNode.DeepEquals(row, match[0])) failures.Add("row:" + id); }
    return failures.ToArray();
}
if (args[0] == "source-proof") { SourceProof.Run(args[1], args[2], args[3], args[4]); return; }
if (args[0] == "metadata") { Save(args[2], new { Path = Path.GetFullPath(args[1]), Sha256 = Hash(args[1]), Mvid = Mvid(args[1]), Contract = Contract(Path.GetFullPath(args[1])) }); return; }
if (args[0] == "compare") { var failures = Compare(Load(args[1]), Load(args[2]), args[3] == "metadata"); Save(args[4], new { Pass = failures.Length == 0, Failures = failures }); Environment.ExitCode = failures.Length == 0 ? 0 : 1; return; }
if (args[0] == "controls")
{
    var meta = Load(args[1]); var baseline = Load(args[2]); var results = new List<object>(); bool all = true;
    void Control(string id, JsonNode source, bool metadata, Action<JsonNode> mutate, bool expectedPass = false) { var n = source.DeepClone(); mutate(n); var errors = Compare(source, n, metadata); var pass = errors.Length == 0; all &= pass == expectedPass; results.Add(new { Id = id, ExpectedPass = expectedPass, ActualPass = pass, ControlPass = pass == expectedPass, Failures = errors }); }
    Control("metadata.unchanged", meta, true, _ => { }, true);
    Control("metadata.missing-ctor", meta, true, n => n["Contract"]!["Constructors"]!.AsArray().RemoveAt(0));
    Control("metadata.extra-method", meta, true, n => n["Contract"]!["Methods"]!.AsArray().Add(n["Contract"]!["Methods"]![0]!.DeepClone()));
    Control("metadata.type-scope", meta, true, n => n["Contract"]!["Type"]!["Assembly"] = "WrongOwner");
    Control("metadata.base-scope", meta, true, n => n["Contract"]!["Base"]!["Assembly"] = "WrongOwner");
    Control("metadata.serializable", meta, true, n => n["Contract"]!["Flags"] = 1064961);
    Control("metadata.obsolete", meta, true, n => n["Contract"]!["Attributes"]!.AsArray().Add("Obsolete"));
    Control("metadata.nullability", meta, true, n => n["Contract"]!["Constructors"]![1]!["Parameters"]![0]!["Attributes"]!.AsArray().Add("NullableAttribute"));
    Control("metadata.parameter-name", meta, true, n => n["Contract"]!["Constructors"]![1]!["Parameters"]![0]!["Name"] = "changed");
    Control("metadata.parameter-scope", meta, true, n => n["Contract"]!["Constructors"]![1]!["Parameters"]![0]!["Type"]!["Assembly"] = "WrongOwner");
    Control("metadata.default", meta, true, n => n["Contract"]!["Constructors"]![1]!["Parameters"]![0]!["HasDefaultValue"] = true);
    Control("metadata.required-modifier", meta, true, n => n["Contract"]!["Constructors"]![1]!["Parameters"]![0]!["RequiredModifiers"]!.AsArray().Add("changed"));
    Control("metadata.optional-modifier", meta, true, n => n["Contract"]!["Constructors"]![1]!["Parameters"]![0]!["OptionalModifiers"]!.AsArray().Add("changed"));
    Control("metadata.protected-serialization", meta, true, n => n["Contract"]!["Constructors"]![1]!["Flags"] = 6278);
    Control("metadata.setter-visibility", meta, true, n => n["Contract"]!["Properties"]![0]!["Accessors"]!.AsArray().Single(a => a!["Name"]!.GetValue<string>().StartsWith("set_", StringComparison.Ordinal))!["Flags"] = 2180);
    Control("metadata.return", meta, true, n => n["Contract"]!["Methods"]![0]!["Return"]!["Flags"] = 16);
    Control("metadata.calling-convention", meta, true, n => n["Contract"]!["Methods"]![0]!["CallingConvention"] = 0);
    Control("metadata.impl-flags", meta, true, n => n["Contract"]!["Methods"]![0]!["ImplFlags"] = 1);
    Control("metadata.interface", meta, true, n => n["Contract"]!["Interfaces"]!.AsArray().Clear());
    Control("metadata.raw-diagnostic", meta, true, n => n["RawDiagnostic"] = "ignored", true);
    Control("observations.unchanged", baseline, false, _ => { }, true);
    Control("observations.message", baseline, false, n => n["Rows"]![0]!["Result"]!["Message"] = "changed");
    Control("observations.hresult", baseline, false, n => n["Rows"]![0]!["Result"]!["HResult"] = 0);
    Control("observations.member-identity", baseline, false, n => n["Rows"]![11]!["Result"]!["MemberSame"] = false);
    Control("observations.type-identity", baseline, false, n => n["Rows"]![11]!["Result"]!["TypeSame"] = false);
    Control("observations.inner", baseline, false, n => n["Rows"]![7]!["Result"]!["Inner"]!["Message"] = "changed");
    Control("observations.coordinates", baseline, false, n => n["Rows"]![21]!["Result"]!["LineNumber"] = 99);
    Control("observations.serialization-order", baseline, false, n => { var a = n["Rows"]![25]!["Result"]!["Entries"]!.AsArray(); var first = a[0]!.DeepClone(); a.RemoveAt(0); a.Add(first); });
    Control("observations.missing", baseline, false, n => n["Rows"]!.AsArray().RemoveAt(0));
    Control("observations.extra", baseline, false, n => { var row = n["Rows"]![0]!.DeepClone(); row["Id"] = "extra"; n["Rows"]!.AsArray().Add(row); });
    Control("observations.duplicate", baseline, false, n => n["Rows"]!.AsArray().Add(n["Rows"]![0]!.DeepClone()));
    Control("observations.native-block", baseline, false, n => n["NativeBlocks"] = 1);
    Control("observations.culture", baseline, false, n => n["Culture"] = "en-US");
    Control("observations.raw-diagnostic", baseline, false, n => n["RawDiagnostic"] = "ignored", true);
    Save(args[3], new { Pass = all, Controls = results }); Environment.ExitCode = all ? 0 : 1; return;
}
if (args[0] == "launch")
{
    Launch.Run(args); return;
}
throw new ArgumentException("metadata INPUT OUTPUT | compare EXPECTED ACTUAL metadata|observations OUTPUT | controls METADATA EXPECTED OUTPUT | launch ACTOR RUNNER CALLER HARNESS PRODUCT PREFIX [MTP_OPTIONS]");
