using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
if (args is not [var reference, var core, var candidate, var output]) throw new ArgumentException("PUBLIC_DESKTOP_REF CORE_REF CANDIDATE_DIRECTORY NEW_JSON");
using var expected = Make(reference, core);
using var actual = Make(candidate, core, reference);
var names = new[] { "System.ComponentModel.ICollectionViewFactory" };
var canonical = expected.LoadFromAssemblyPath(Path.Combine(reference, "WindowsBase.dll"));
var implementation = actual.LoadFromAssemblyPath(Path.Combine(candidate, "RPF.WindowsBase.dll"));
var facade = actual.LoadFromAssemblyPath(Path.Combine(candidate, "WindowsBase.dll"));
var candidateFactory = facade.GetType("System.ComponentModel.ICollectionViewFactory", true)!;
var candidateView = implementation.GetType("System.ComponentModel.ICollectionView", true)!;
if (candidateFactory.GetMethod("CreateView")!.ReturnType != candidateView) throw new InvalidDataException("CreateView must return the existing physical RPF.WindowsBase ICollectionView.");
using (var stream = File.OpenRead(facade.Location))
using (var pe = new PEReader(stream))
{
    var md = pe.GetMetadataReader();
    var td = md.GetTypeDefinition(md.TypeDefinitions.Single(h => { var t = md.GetTypeDefinition(h); return md.GetString(t.Namespace) == "System.ComponentModel" && md.GetString(t.Name) == "ICollectionViewFactory"; }));
    var methods = td.GetMethods().Select(md.GetMethodDefinition).ToArray();
    if (methods.Length != 1 || methods.Any(m => m.RelativeVirtualAddress != 0 || (m.Attributes & MethodAttributes.Abstract) == 0)) throw new InvalidDataException("Exactly one abstract method and zero method bodies required.");
}
var contracts = names.Select(name => {
    var type = canonical.GetType(name, true)!;
    var converters = type.GetCustomAttributesData().Where(a => a.AttributeType.FullName == "System.ComponentModel.TypeConverterAttribute").Select(a => new { arguments = a.ConstructorArguments.Select(Arg).ToArray(), candidateResolution = a.ConstructorArguments.Select(v => v.Value is Type t ? implementation.GetType(t.FullName!)?.FullName : null).ToArray() }).ToArray();
    Type? forwarded = null; string? forwardingError = null;
    try { forwarded = facade.GetType(name, false); } catch (Exception ex) { forwardingError = ex.GetType().FullName; }
    return new { name, reference = Snapshot(type), referencePe = Pe(canonical.Location, name), referenceReturnTypeOwner = type.GetMethod("CreateView")!.ReturnType.Assembly.FullName, candidateReturnTypeOwner = candidateView.Assembly.FullName, converters, candidate = facade.GetType(name) is { } t ? Snapshot(t) : null, forwardedOwner = forwarded?.Assembly.GetName().Name, forwardingError };
}).ToArray();
var failures = new List<string>();
foreach (var contract in JsonSerializer.SerializeToElement(contracts).EnumerateArray())
{
    var name = contract.GetProperty("name").GetString();
    var referenceShape = JsonNode.Parse(contract.GetProperty("reference").GetRawText())!.AsObject();
    var candidateValue = contract.GetProperty("candidate");
    if (candidateValue.ValueKind == JsonValueKind.Null)
    {
        failures.Add(name + ":missing");
        continue;
    }

    var candidateShape = JsonNode.Parse(candidateValue.GetRawText())!.AsObject();
    if (referenceShape["owner"]?.GetValue<string>() != "WindowsBase" || candidateShape["owner"]?.GetValue<string>() != "WindowsBase") failures.Add(name + ":owner");
    if (!JsonNode.DeepEquals(referenceShape, candidateShape)) failures.Add(name + ":exact-selected-metadata");
    if (contract.GetProperty("forwardedOwner").GetString() != "WindowsBase" || contract.GetProperty("forwardingError").ValueKind != JsonValueKind.Null) failures.Add(name + ":canonical-owner");
}
if (File.Exists(output)) throw new IOException("Output must be new.");
File.WriteAllText(output, JsonSerializer.Serialize(new { passed = failures.Count == 0, failures, scope = "Exact selected public metadata including raw typed attributes/effective NRT; only new factory defining owner is required to match canonical WindowsBase exactly. Declaration arrays are sorted by signature/name. No nullable/attribute filtering. No Microsoft method-body or private-field inspection, attribute execution or WPF execution.", inputs = new[] { Guard(canonical.Location), Guard(implementation.Location), Guard(facade.Location) }, contracts }, new JsonSerializerOptions { WriteIndented = true }) + "\n");
return failures.Count == 0 ? 0 : 1;
static BindingFlags Flags() => BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
static bool Accessible(MethodBase m) => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly;
static object Snapshot(Type t) => new {
    t.FullName, owner = t.Assembly.GetName().Name, definingAssemblyIdentity = t.Assembly.FullName, flags = t.Attributes.ToString(), baseType = t.BaseType?.ToString(), interfaces = t.GetInterfaces().Select(i => i.ToString()).Order().ToArray(), attributes = Attrs(t.GetCustomAttributesData()),
    constructors = t.GetConstructors(Flags()).Where(Accessible).Select(c => new { flags = c.Attributes.ToString(), implementationFlags = c.GetMethodImplementationFlags().ToString(), callingConvention = c.CallingConvention.ToString(), attributes = Attrs(c.GetCustomAttributesData()), parameters = c.GetParameters().Select(Position).ToArray() }).ToArray(),
    methods = t.GetMethods(Flags()).Where(Accessible).OrderBy(m => m.ToString(), StringComparer.Ordinal).Select(m => new { m.Name, flags = m.Attributes.ToString(), implementationFlags = m.GetMethodImplementationFlags().ToString(), callingConvention = m.CallingConvention.ToString(), attributes = Attrs(m.GetCustomAttributesData()), returns = Position(m.ReturnParameter), parameters = m.GetParameters().Select(Position).ToArray() }).ToArray(),
    properties = t.GetProperties(Flags()).Where(p => (p.GetMethod ?? p.SetMethod) is { } m && Accessible(m)).OrderBy(p => p.Name, StringComparer.Ordinal).Select(p => new { p.Name, type = p.PropertyType.ToString(), flags = p.Attributes.ToString(), nullable = Tree(new NullabilityInfoContext().Create(p)), attributes = Attrs(p.GetCustomAttributesData()), getter = p.GetMethod?.Attributes.ToString(), setter = p.SetMethod?.Attributes.ToString(), indexParameters = p.GetIndexParameters().Select(Position).ToArray() }).ToArray(),
    events = t.GetEvents(Flags()).Where(e => e.AddMethod is { } m && Accessible(m)).OrderBy(e => e.Name, StringComparer.Ordinal).Select(e => new { e.Name, type = e.EventHandlerType?.ToString(), flags = e.Attributes.ToString(), nullable = Tree(new NullabilityInfoContext().Create(e)), attributes = Attrs(e.GetCustomAttributesData()), add = e.AddMethod?.Attributes.ToString(), remove = e.RemoveMethod?.Attributes.ToString() }).ToArray(),
    fields = t.GetFields(Flags()).Where(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly).Select(f => new { f.Name, type = f.FieldType.ToString(), flags = f.Attributes.ToString(), nullable = Tree(new NullabilityInfoContext().Create(f)), attributes = Attrs(f.GetCustomAttributesData()) }).ToArray(),
    explicitInterfaceMethods = t.GetMethods(Flags()).Where(m => m.IsPrivate && m.IsVirtual && m.Name.Contains("INotifyPropertyChanged.", StringComparison.Ordinal)).Select(m => new { m.Name, flags = m.Attributes.ToString(), implementationFlags = m.GetMethodImplementationFlags().ToString(), attributes = Attrs(m.GetCustomAttributesData()), returns = Position(m.ReturnParameter), parameters = m.GetParameters().Select(Position).ToArray() }).ToArray(),
    explicitInterfaceEvents = t.GetEvents(Flags()).Where(e => e.Name.Contains("INotifyPropertyChanged.", StringComparison.Ordinal)).Select(e => new { e.Name, type = e.EventHandlerType?.ToString(), flags = e.Attributes.ToString(), nullable = Tree(new NullabilityInfoContext().Create(e)), attributes = Attrs(e.GetCustomAttributesData()) }).ToArray()
};
static object Position(ParameterInfo p) => new { p.Position, p.Name, type = p.ParameterType.ToString(), flags = p.Attributes.ToString(), p.IsOptional, p.HasDefaultValue, defaultValue = p.HasDefaultValue ? p.RawDefaultValue?.ToString() : null, nullable = Tree(new NullabilityInfoContext().Create(p)), attributes = Attrs(p.GetCustomAttributesData()), requiredModifiers = p.GetRequiredCustomModifiers().Select(t => t.ToString()).ToArray(), optionalModifiers = p.GetOptionalCustomModifiers().Select(t => t.ToString()).ToArray() };
static string Tree(NullabilityInfo n) => n.ReadState + "/" + n.WriteState + "[" + string.Join(',', n.GenericTypeArguments.Select(Tree)) + "]" + (n.ElementType is null ? "" : "element=" + Tree(n.ElementType));
static string[] Attrs(IEnumerable<CustomAttributeData> xs) => xs.Select(a => JsonSerializer.Serialize(new { type = a.AttributeType.FullName, arguments = a.ConstructorArguments.Select(Arg).ToArray(), namedArguments = a.NamedArguments.Select(n => new { n.MemberName, n.IsField, value = Arg(n.TypedValue) }).ToArray() })).Order(StringComparer.Ordinal).ToArray();
static object Arg(CustomAttributeTypedArgument a) => new { type = a.ArgumentType.ToString(), value = a.Value is IEnumerable<CustomAttributeTypedArgument> many ? many.Select(Arg).ToArray() : a.Value is Type t ? (object?)t.FullName : a.Value };
static object Pe(string path, string name) {
    using var stream = File.OpenRead(path); using var pe = new PEReader(stream); var md = pe.GetMetadataReader();
    var handle = md.TypeDefinitions.Single(h => { var t = md.GetTypeDefinition(h); return md.GetString(t.Namespace) + "." + md.GetString(t.Name) == name; });
    var type = md.GetTypeDefinition(handle); var layout = type.GetLayout();
    return new { flags = type.Attributes.ToString(), layout.PackingSize, layout.Size, methodImplementations = type.GetMethodImplementations().Select(h => { var i = md.GetMethodImplementation(h); return new { body = Method(md, i.MethodBody), declaration = Method(md, i.MethodDeclaration) }; }).ToArray() };
}
static object Method(MetadataReader md, EntityHandle h) => h.Kind switch {
    HandleKind.MethodDefinition => new { kind = h.Kind.ToString(), name = md.GetString(md.GetMethodDefinition((MethodDefinitionHandle)h).Name), parent = "declared type", signature = Convert.ToHexStringLower(md.GetBlobBytes(md.GetMethodDefinition((MethodDefinitionHandle)h).Signature)) },
    HandleKind.MemberReference => new { kind = h.Kind.ToString(), name = md.GetString(md.GetMemberReference((MemberReferenceHandle)h).Name), parent = Parent(md, md.GetMemberReference((MemberReferenceHandle)h).Parent), signature = Convert.ToHexStringLower(md.GetBlobBytes(md.GetMemberReference((MemberReferenceHandle)h).Signature)) },
    _ => throw new InvalidOperationException(h.Kind.ToString())
};
static string Parent(MetadataReader md, EntityHandle h) => h.Kind switch { HandleKind.TypeReference => md.GetString(md.GetTypeReference((TypeReferenceHandle)h).Namespace) + "." + md.GetString(md.GetTypeReference((TypeReferenceHandle)h).Name), HandleKind.TypeDefinition => md.GetString(md.GetTypeDefinition((TypeDefinitionHandle)h).Namespace) + "." + md.GetString(md.GetTypeDefinition((TypeDefinitionHandle)h).Name), _ => h.Kind.ToString() };
static MetadataLoadContext Make(string primary, string core, string? fallback = null) { var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); foreach (var dir in new[] { primary, core, fallback }.Where(d => d is not null)) foreach (var path in Directory.GetFiles(dir!, "*.dll")) paths.TryAdd(AssemblyName.GetAssemblyName(path).Name!, path); return new(new PathAssemblyResolver(paths.Values), "System.Runtime"); }
static object Guard(string p) => new { path = Path.GetFullPath(p), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p))) };
