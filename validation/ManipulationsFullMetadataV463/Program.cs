using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

return Gate.Run(args);

internal static partial class Gate
{
    [System.Text.RegularExpressions.GeneratedRegex(@"header=0x([0-9a-fA-F]+)")]
    private static partial System.Text.RegularExpressions.Regex HeaderPattern();
    [System.Text.RegularExpressions.GeneratedRegex(@"\[required=(\d+)\]")]
    private static partial System.Text.RegularExpressions.Regex RequiredPattern();
    internal const string WriterScopeHash = "a5aa057be150a815ababc76802b95c83b9978f546210191c503dcd976168de62";
    internal const string CanonicalPeHash = "fa0996b72be0c7f2359f4e44105cef4fc8254d65c1360bb9f53052440d5b9c55";
    // Root must extract the canonical JSON, inspect it, pin its SHA256, and rebuild.
    internal const string CanonicalJsonHash = "fe2e87970f45f16b0956601fff51a749374c85525af7e45404c68146d0c02af7";
    const string MappingEngineVersion = "v315-declaring-type-context";
    const string TrustedEngineFileHash = "901c4973caed9167f5e41cc77ad18ac3a86c8ce9cb3568f41e9866ecc161031e";
    const string MappingEngineHash = "a176dd4a5277dd9887d450e4f0ef2549d6feae2bb6959b295bb351dad6d0f019";
    const string FrozenInventoryHash = "b6de85738c19ab0587f12a9aa468937079fdf94c8008ba9a538c39fb01b1ee9d";
    const string FrozenOwnerHash = "8b02dc6318dc0d2711d5a449de2ac41fa7f0353a1300dffe31bdd64b60cfa555";
    const string Profile = "manipulations-full";
    const string ScopeHash = WriterScopeHash;
    const string Owner = "System.Windows.Input.Manipulations";
    static readonly (string Type, int Rows)[] Inventory = [("System.Windows.Input.Manipulations.InertiaExpansionBehavior2D", 19), ("System.Windows.Input.Manipulations.InertiaParameters2D", 0), ("System.Windows.Input.Manipulations.InertiaProcessor2D", 27), ("System.Windows.Input.Manipulations.InertiaRotationBehavior2D", 10), ("System.Windows.Input.Manipulations.InertiaTranslationBehavior2D", 13), ("System.Windows.Input.Manipulations.Manipulation2DCompletedEventArgs", 8), ("System.Windows.Input.Manipulations.Manipulation2DDeltaEventArgs", 10), ("System.Windows.Input.Manipulations.Manipulation2DStartedEventArgs", 4), ("System.Windows.Input.Manipulations.ManipulationDelta2D", 14), ("System.Windows.Input.Manipulations.ManipulationParameters2D", 0), ("System.Windows.Input.Manipulations.ManipulationPivot2D", 10), ("System.Windows.Input.Manipulations.ManipulationProcessor2D", 23), ("System.Windows.Input.Manipulations.ManipulationVelocities2D", 11), ("System.Windows.Input.Manipulations.Manipulations2D", 8), ("System.Windows.Input.Manipulations.Manipulator2D", 14)];
    const string AuthoritativeArchiveHash = "ea36b6b98697215cf8974ef5f9cb226619b736bfba65139acb397ab0bc2c1022";
    internal static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    internal const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
    static readonly NullabilityInfoContext Nullable = new();
    internal static MetadataLoadContext Context = null!;
    static string[] Names = [];
    internal static JsonNode Node(object value) => JsonSerializer.SerializeToNode(value)!;
    static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    internal static int Run(string[] args)
    {
        try
        {
            if (args.Length >= 2 && args[0] == "--profile" && args[1] == Profile) args = args[2..];
            var scope = "validation/ManipulationsFullMetadataV463/profiles/manipulations-full.scope.json";
            var copied = "validation/ManipulationsFullMetadataV463/records/profiles/manipulations-full.scope.json";
            if (Hash(scope) != ScopeHash || Hash(copied) != ScopeHash) throw new InvalidDataException("Authoritative/copied scope SHA256 mismatch.");
            var definition = JsonNode.Parse(File.ReadAllText(scope))!;
            Names = definition["types"]!.AsArray().Select(n => n!["type"]!.GetValue<string>()).ToArray();
            if (!Names.SequenceEqual(Inventory.Select(t => t.Type)) || Names.Distinct(StringComparer.Ordinal).Count() != Inventory.Length || !definition["types"]!.AsArray().Select(n => n!["rows"]!.GetValue<int>()).SequenceEqual(Inventory.Select(t => t.Rows)) || definition["owner"]!.GetValue<string>() != Owner || definition["profile"]!.GetValue<string>() != Profile || definition["typeCount"]!.GetValue<int>() != Inventory.Length || definition["rowCount"]!.GetValue<int>() != Inventory.Sum(t => t.Rows)) throw new InvalidDataException("Scope must match the exact immutable profile inventory.");
            if (args.Length == 2 && args[0] == "--verify-preparation") return VerifyPreparation(args[1]);
            if (args.Length > 0 && args[0] is "--compare" or "--compare-source") { if (args.Length != 3) throw new InvalidDataException("Compare requires exactly canonical and candidate JSON paths."); return Compare(args); }
            if (args.Length == 3 && args[0] == "--review-canonical") { var canonical = JsonNode.Parse(File.ReadAllText(args[1]))!; if (canonical["sha256"]!.GetValue<string>() != CanonicalPeHash) throw new InvalidDataException("Review input must identify canonical PE hash."); CanonicalReview(canonical, args[2]); return 0; }
            if (args.Length == 3 && args[0] == "--verify-controls") return VerifyControls(args[1], args[2]);
            if (args.Length > 0 && args[0] == "--negative-fixtures") { if (args.Length != 3) throw new InvalidDataException("Negative fixtures require exactly canonical JSON and destination paths."); return NegativeFixtures(args[1], args[2]); }
            if (args.Length > 1 || (args.Length == 1 && args[0].StartsWith("--", StringComparison.Ordinal))) throw new InvalidDataException("Extract accepts at most one candidate DLL path after the immutable profile.");
            var desktop = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
            var core = "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
            var file = args.Length == 0 ? Path.GetFullPath(Path.Combine(desktop, "System.Windows.Input.Manipulations.dll")) : Path.GetFullPath(args[0]);
            if (args.Length == 0 && Hash(file) != CanonicalPeHash) throw new InvalidDataException("Canonical System.Windows.Input.Manipulations PE SHA256 mismatch.");
            var paths = Directory.GetFiles(Path.GetDirectoryName(file)!, "*.dll").Concat(Directory.GetFiles(core, "*.dll")).Concat(Directory.GetFiles(desktop, "*.dll")).GroupBy(Path.GetFileName).Select(group => group.First());
            using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
            Context = context;
            var assembly = context.LoadFromAssemblyPath(file);
            using var pe = new PEReader(File.OpenRead(file), PEStreamOptions.PrefetchMetadata);
            var reader = pe.GetMetadataReader();
            var mappings = new MappingReader(reader, assembly);
            if (!assembly.GetExportedTypes().Select(t => t.FullName!).Order(StringComparer.Ordinal).SequenceEqual(Names.Order(StringComparer.Ordinal))) throw new InvalidDataException("Assembly exported types must exactly match all fifteen canonical public types.");
            var output = Node(new { format = "canonical-manipulations-full-metadata-v463", profile = Profile, file, sha256 = Hash(file), scopeSha256 = ScopeHash, declaredAssembly = AssemblyId(assembly.GetName()), declaredPublicKey = Convert.ToHexStringLower(assembly.GetName().GetPublicKey() ?? []), rows = Names.Select(n => Row(assembly.GetType(n, true)!, mappings)).ToArray(), scope = $"Exactly {Inventory.Length} scoped manipulation types, {Inventory.Sum(t => t.Rows)} declared public/protected member rows plus explicit interface contracts; PE metadata tables only, no IL/body inspection or Microsoft code execution." });
            EnrichRawFields(output, reader, assembly);
            EnrichRawEvents(output, reader, assembly);
            Validate(output);
            Console.WriteLine(output.ToJsonString(Json));
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 2; }
    }
    // Supplemental field-table evidence; the trusted serializer and signature reader remain unchanged.
    static void EnrichRawFields(JsonNode document, MetadataReader reader, Assembly assembly)
    {
        foreach (var row in document["rows"]!.AsArray())
        {
            var type = assembly.GetType(row!["type"]!.GetValue<string>(), true)!;
            var definition = reader.GetTypeDefinition((TypeDefinitionHandle)MetadataTokens.Handle(type.MetadataToken));
            var fields = definition.GetFields().Select(h => reader.GetFieldDefinition(h)).ToDictionary(f => reader.GetString(f.Name), StringComparer.Ordinal);
            foreach (var raw in row["metadataSignatures"]!["fields"]!.AsArray())
            {
                var field = fields[raw!["name"]!.GetValue<string>()];
                raw["Attributes"] = (int)field.Attributes;
                var handle = field.GetDefaultValue();
                if (handle.IsNil) raw["constant"] = null;
                else
                {
                    var constant = reader.GetConstant(handle);
                    raw["constant"] = Node(new { typeCode = constant.TypeCode.ToString(), blobHex = Convert.ToHexString(reader.GetBlobBytes(constant.Value)) });
                }
            }
        }
    }
    // Add evidence from Event/MethodSemantics/MethodDef metadata without changing the trusted engine.
    static void EnrichRawEvents(JsonNode document, MetadataReader reader, Assembly assembly)
    {
        var raw = new SignatureProvider(reader, assembly, true);
        foreach (var row in document["rows"]!.AsArray())
        {
            var type = assembly.GetType(row!["type"]!.GetValue<string>(), true)!;
            var owner = (TypeDefinitionHandle)MetadataTokens.Handle(type.MetadataToken);
            var definition = reader.GetTypeDefinition(owner);
            JsonNode Signature(MethodSignature<JsonNode> signature) => Node(new { header = signature.Header.RawValue, signature.GenericParameterCount, signature.RequiredParameterCount, returns = signature.ReturnType, parameters = signature.ParameterTypes.ToArray() });
            JsonNode Constructor(EntityHandle handle)
            {
                string name; EntityHandle parent; MethodSignature<JsonNode> signature;
                if (handle.Kind == HandleKind.MethodDefinition)
                {
                    var method = reader.GetMethodDefinition((MethodDefinitionHandle)handle);
                    name = reader.GetString(method.Name); parent = method.GetDeclaringType();
                    signature = method.DecodeSignature(raw, raw.MemberContext(parent, new GenericContext(type, name)));
                }
                else if (handle.Kind == HandleKind.MemberReference)
                {
                    var member = reader.GetMemberReference((MemberReferenceHandle)handle);
                    name = reader.GetString(member.Name); parent = member.Parent;
                    signature = member.DecodeMethodSignature(raw, raw.MemberContext(parent, new GenericContext(type, name)));
                }
                else throw new InvalidDataException("Unexpected attribute constructor metadata handle.");
                return Node(new { name, declaringType = raw.MemberContext(parent, new GenericContext(type, name)).DeclaringType, signature = Signature(signature) });
            }
            JsonNode[] RawAttributes(CustomAttributeHandleCollection handles) => handles.Select(h => { var attribute = reader.GetCustomAttribute(h); return Node(new { constructor = Constructor(attribute.Constructor), blobHex = Convert.ToHexString(reader.GetBlobBytes(attribute.Value)) }); }).ToArray();
            JsonNode? Accessor(MethodDefinitionHandle handle)
            {
                if (handle.IsNil) return null;
                var method = reader.GetMethodDefinition(handle);
                var name = reader.GetString(method.Name);
                var context = new GenericContext(type, name);
                return Node(new {
                    name, declaringType = raw.FromHandle(method.GetDeclaringType(), context),
                    Attributes = (int)method.Attributes, implementation = (int)method.ImplAttributes,
                    signature = Signature(method.DecodeSignature(raw, context)),
                    attributes = RawAttributes(method.GetCustomAttributes()),
                    parameters = method.GetParameters().Select(h => { var parameter = reader.GetParameter(h); return new { parameter.SequenceNumber, name = reader.GetString(parameter.Name), Attributes = (int)parameter.Attributes, attributes = RawAttributes(parameter.GetCustomAttributes()) }; }).ToArray()
                });
            }
            var events = definition.GetEvents().Select(h => reader.GetEventDefinition(h)).ToDictionary(e => reader.GetString(e.Name), StringComparer.Ordinal);
            foreach (var item in row["metadataSignatures"]!["events"]!.AsArray())
            {
                var definitionEvent = events[item!["name"]!.GetValue<string>()];
                var accessors = definitionEvent.GetAccessors();
                item["Attributes"] = (int)definitionEvent.Attributes;
                item["add"] = Accessor(accessors.Adder);
                item["remove"] = Accessor(accessors.Remover);
                item["raise"] = Accessor(accessors.Raiser);
                item["other"] = Node(accessors.Others.Select(Accessor).ToArray());
                item["attributes"] = Node(RawAttributes(definitionEvent.GetCustomAttributes()));
            }
        }
    }
    static object Row(Type type, MappingReader mappings) => new
    {
        type = type.FullName!, owner = AssemblyId(type.Assembly.GetName()), identity = TypeId(type), type.Attributes,
        baseType = type.BaseType is null ? null : TypeId(type.BaseType), interfaces = type.GetInterfaces().Select(TypeId).OrderBy(n => n.ToJsonString(), StringComparer.Ordinal).ToArray(),
        attributes = Attributes(type.GetCustomAttributesData()), genericParameters = GenericParameters(type.GetGenericArguments()),
        constructors = type.GetConstructors(All).Where(Accessible).Select(Method).ToArray(), methods = type.GetMethods(All).Where(Accessible).Select(Method).ToArray(),
        explicitMethods = type.GetMethods(All).Where(m => m.IsPrivate && m.IsVirtual && m.IsFinal).Select(Method).ToArray(),
        interfaceMappings = mappings.For(type), metadataSignatures = mappings.Signatures(type),
        events = type.GetEvents(All).Where(e => new[] { e.GetAddMethod(true), e.GetRemoveMethod(true), e.GetRaiseMethod(true) }.Any(m => m is not null && Accessible(m))).Select(e => new { e.Name, type = e.EventHandlerType is null ? null : TypeId(e.EventHandlerType), e.Attributes, add = Association(e.GetAddMethod(true)), remove = Association(e.GetRemoveMethod(true)), raise = Association(e.GetRaiseMethod(true)), other = e.GetOtherMethods(true).Select(Method).ToArray(), attributes = Attributes(e.GetCustomAttributesData()) }).ToArray(),
        properties = type.GetProperties(All).Where(p => p.GetAccessors(true).Any(Accessible)).Select(p => new { p.Name, type = TypeId(p.PropertyType), p.Attributes, requiredModifiers = p.GetRequiredCustomModifiers().Select(TypeId).ToArray(), optionalModifiers = p.GetOptionalCustomModifiers().Select(TypeId).ToArray(), indexParameters = p.GetIndexParameters().Select(Parameter).ToArray(), getter = Association(p.GetGetMethod(true)), setter = Association(p.GetSetMethod(true)), attributes = Attributes(p.GetCustomAttributesData()), nullable = Describe(Nullable.Create(p)) }).ToArray(),
        fields = type.GetFields(All).Where(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly || f.IsFamilyAndAssembly).Select(f => new { f.Name, type = TypeId(f.FieldType), f.Attributes, constant = f.IsLiteral ? Constant(f.GetRawConstantValue()) : null, requiredModifiers = f.GetRequiredCustomModifiers().Select(TypeId).ToArray(), optionalModifiers = f.GetOptionalCustomModifiers().Select(TypeId).ToArray(), nullable = Describe(Nullable.Create(f)), attributes = Attributes(f.GetCustomAttributesData()) }).ToArray(),
    };
    internal static bool Accessible(MethodBase m) => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly || m.IsFamilyAndAssembly;
    internal static object AssemblyId(AssemblyName name) => new { name = name.Name, version = name.Version?.ToString(), culture = name.CultureName ?? "", publicKeyToken = Convert.ToHexStringLower(name.GetPublicKeyToken() ?? []), flags = (int)name.Flags, contentType = (int)name.ContentType };
    internal static JsonNode TypeId(Type type)
    {
        if (type.IsGenericParameter) return Node(new { kind = "genericParameter", position = type.GenericParameterPosition, owner = type.DeclaringMethod is MethodBase method ? MethodOwner(method) : (object)new { kind = "type", type = Named(type.DeclaringType!) } });
        if (type.IsArray) return Node(new { kind = "array", rank = type.GetArrayRank(), szArray = type.IsSZArray, element = TypeId(type.GetElementType()!) });
        if (type.IsByRef || type.IsPointer) return Node(new { kind = type.IsByRef ? "byref" : "pointer", element = TypeId(type.GetElementType()!) });
        if (type.IsGenericType && !type.IsGenericTypeDefinition) return Node(new { kind = "generic", definition = Named(type.GetGenericTypeDefinition()), arguments = type.GetGenericArguments().Select(TypeId).ToArray() });
        return Named(type);
    }
    internal static JsonNode Named(Type type) => Node(new { kind = "named", name = type.FullName ?? throw new InvalidDataException("Unnameable type: " + type), assembly = AssemblyId(type.Assembly.GetName()) });
    // Parameter shapes deliberately omit generic owners to terminate the owner's overload identity.
    internal static object Shape(Type t) => t.IsGenericParameter ? new { kind = t.DeclaringMethod is null ? "typeParameter" : "methodParameter", position = t.GenericParameterPosition } : t.HasElementType ? new { kind = t.IsArray ? "array" : t.IsByRef ? "byref" : "pointer", rank = t.IsArray ? t.GetArrayRank() : 0, szArray = t.IsSZArray, element = Shape(t.GetElementType()!) } : t.IsGenericType && !t.IsGenericTypeDefinition ? new { kind = "generic", definition = Named(t.GetGenericTypeDefinition()), arguments = t.GetGenericArguments().Select(Shape).ToArray() } : Named(t);
    static object MethodOwner(MethodBase m) => new { kind = "method", declaringType = Named(m.DeclaringType!), m.Name, arity = m.IsGenericMethod ? m.GetGenericArguments().Length : 0, callingConvention = (int)m.CallingConvention, parameters = m.GetParameters().Select(p => Shape(p.ParameterType)).ToArray(), returns = m is MethodInfo info ? Shape(info.ReturnType) : null };
    internal static object Method(MethodBase m) => new { m.Name, m.Attributes, implementation = m.MethodImplementationFlags, callingConvention = m.CallingConvention, returns = m is MethodInfo info ? Parameter(info.ReturnParameter) : null, parameters = m.GetParameters().Select(Parameter).ToArray(), genericParameters = m.IsGenericMethod ? GenericParameters(m.GetGenericArguments()) : [], attributes = Attributes(m.GetCustomAttributesData()) };
    static object? Association(MethodInfo? m) => m is null ? null : new { declaringType = TypeId(m.DeclaringType!), method = Method(m) };
    static object Parameter(ParameterInfo p) => new { p.Position, p.Name, type = TypeId(p.ParameterType), p.Attributes, p.HasDefaultValue, defaultValue = p.HasDefaultValue ? Constant(p.RawDefaultValue) : null, requiredModifiers = p.GetRequiredCustomModifiers().Select(TypeId).ToArray(), optionalModifiers = p.GetOptionalCustomModifiers().Select(TypeId).ToArray(), nullable = Describe(Nullable.Create(p)), attributes = Attributes(p.GetCustomAttributesData()) };
    static object? Constant(object? value) => value is DBNull ? new { sentinel = "DBNull" } : value is Missing ? new { sentinel = "Missing" } : value;
    static object[] GenericParameters(Type[] values) => values.Where(v => v.IsGenericParameter).Select(v => (object)new { identity = TypeId(v), v.Name, v.GenericParameterPosition, v.GenericParameterAttributes, constraints = v.GetGenericParameterConstraints().Select(TypeId).OrderBy(n => n.ToJsonString(), StringComparer.Ordinal).ToArray(), attributes = Attributes(v.GetCustomAttributesData()) }).ToArray();
    static object Describe(NullabilityInfo n) => new { read = n.ReadState.ToString(), write = n.WriteState.ToString(), element = n.ElementType is null ? null : Describe(n.ElementType), generic = n.GenericTypeArguments.Select(Describe).ToArray() };
    static object[] Attributes(IList<CustomAttributeData> values) => values.Select(v => (object)new { type = TypeId(v.AttributeType), signature = v.Constructor.ToString(), constructor = v.ConstructorArguments.Select(Argument).ToArray(), named = v.NamedArguments.Select(a => new { a.MemberName, a.IsField, value = Argument(a.TypedValue) }).ToArray() }).ToArray();
    static object Argument(CustomAttributeTypedArgument v) => new { type = TypeId(v.ArgumentType), value = v.Value switch { Type t => TypeId(t), IList<CustomAttributeTypedArgument> a => (object)a.Select(Argument).ToArray(), _ => Constant(v.Value) } };
    static void Validate(JsonNode document)
    {
        if (document["format"]?.GetValue<string>() != "canonical-manipulations-full-metadata-v463" || document["scopeSha256"]?.GetValue<string>() != ScopeHash || document["profile"]?.GetValue<string>() != Profile) throw new InvalidDataException("Wrong format or scope provenance.");
        var rows = document["rows"]!.AsArray();
        var actualNames = rows.Select(r => r!["type"]!.GetValue<string>()).ToArray();
        if (rows.Count != Inventory.Length || actualNames.Distinct(StringComparer.Ordinal).Count() != Inventory.Length || !actualNames.Order(StringComparer.Ordinal).SequenceEqual(Names.Order(StringComparer.Ordinal))) throw new InvalidDataException("Output requires all fifteen unique canonical type identities.");
        var profile = JsonNode.Parse(File.ReadAllText("validation/ManipulationsFullMetadataV463/profiles/manipulations-full.scope.json"))!;
        foreach (var row in rows)
        {
            var inventory = Inventory.Single(t => t.Type == row!["type"]!.GetValue<string>());
            var declared = profile["types"]!.AsArray().Single(t => t!["type"]!.GetValue<string>() == inventory.Type)!;
            foreach (var (kind, collection) in new[] { ("constructor", "constructors"), ("method", "methods"), ("property", "properties"), ("event", "events"), ("field", "fields") })
                if (row![collection]!.AsArray().Count != declared["counts"]![kind]!.GetValue<int>()) throw new InvalidDataException("Exact declared member category count differs: " + inventory.Type + "/" + collection);
            if (!JsonNode.DeepEquals(row!["owner"], document["declaredAssembly"]) || !JsonNode.DeepEquals(row["identity"]?["assembly"], document["declaredAssembly"]) || row["identity"]?["name"]?.GetValue<string>() != row["type"]?.GetValue<string>()) throw new InvalidDataException("Row owner/identity must equal the declared assembly and scoped type name.");
        }
    }
    static int Compare(string[] args)
    {
        if (Hash(args[1]) != CanonicalJsonHash) throw new InvalidDataException("Expected metadata must be the pinned canonical 10.0.13 JSON.");
        var expected = JsonNode.Parse(File.ReadAllText(args[1]))!;
        var actual = JsonNode.Parse(File.ReadAllText(args[2]))!;
        Validate(expected); Validate(actual);
        Normalize(expected["rows"]!); Normalize(actual["rows"]!);
        var differences = new List<object>();
        Diff(expected["rows"], actual["rows"], "$.rows", differences);
        Diff(expected["declaredAssembly"], actual["declaredAssembly"], "$.declaredAssembly", differences);
        Diff(expected["declaredPublicKey"], actual["declaredPublicKey"], "$.declaredPublicKey", differences);
        Console.WriteLine(Node(new { mode = args[0], result = differences.Count == 0 ? "PASS" : "FAIL", sourceDeclaredOwnerExempt = false, differences }).ToJsonString(Json));
        return differences.Count == 0 ? 0 : 1;
    }
    static void Normalize(JsonNode node)
    {
        if (node is JsonObject obj) foreach (var pair in obj.ToArray()) { if (pair.Value is null) continue; Normalize(pair.Value); if (pair.Key is "rows" or "methods" or "constructors" or "properties" or "fields" or "explicitMethods" or "events" or "interfaceMappings" or "interfaces" or "constraints" or "other") obj[pair.Key] = new JsonArray(pair.Value.AsArray().Select(v => v?.DeepClone()).OrderBy(v => v?.ToJsonString() ?? "null", StringComparer.Ordinal).ToArray()); }
        else if (node is JsonArray array) foreach (var child in array) if (child is not null) Normalize(child);
    }
    static void Diff(JsonNode? expected, JsonNode? actual, string path, List<object> differences)
    {
        if (JsonNode.DeepEquals(expected, actual)) return;
        if (expected is JsonObject e && actual is JsonObject a) { foreach (var key in e.Select(p => p.Key).Union(a.Select(p => p.Key)).Order(StringComparer.Ordinal)) { if (!e.ContainsKey(key) || !a.ContainsKey(key)) differences.Add(new { path = path + "." + key, expectedPresent = e.ContainsKey(key), actualPresent = a.ContainsKey(key), expected = e[key]?.DeepClone(), actual = a[key]?.DeepClone() }); else Diff(e[key], a[key], path + "." + key, differences); } }
        else if (expected is JsonArray ea && actual is JsonArray aa) { if (ea.Count != aa.Count) differences.Add(new { path, expectedCount = ea.Count, actualCount = aa.Count }); for (int i = 0; i < Math.Min(ea.Count, aa.Count); i++) Diff(ea[i], aa[i], path + "[" + i + "]", differences); }
        else differences.Add(new { path, expected = expected?.DeepClone(), actual = actual?.DeepClone() });
    }
    static string PathOf(JsonNode root, JsonNode target) => Display(PartsOf(root, target));
    static string Display(IEnumerable<string> parts) => "$" + string.Concat(parts.Select(p => int.TryParse(p, out _) ? "[" + p + "]" : "." + p));
    static string[] PartsOf(JsonNode root, JsonNode target)
    {
        string[]? Find(JsonNode? node, string[] path)
        {
            if (ReferenceEquals(node, target)) return path;
            if (node is JsonObject obj) foreach (var pair in obj) { var found = Find(pair.Value, [..path, pair.Key]); if (found is not null) return found; }
            if (node is JsonArray array) for (int i = 0; i < array.Count; i++) { var found = Find(array[i], [..path, i.ToString(System.Globalization.CultureInfo.InvariantCulture)]); if (found is not null) return found; }
            return null;
        }
        return Find(root, []) ?? throw new InvalidDataException("Control target not found.");
    }
    sealed record Mutation(string[] Parts, JsonNode? Value);
    sealed record Control(string Name, Mutation[] Mutations, int ExpectedExit = 1);
    static JsonNode? At(JsonNode root, IEnumerable<string> parts)
    {
        JsonNode? current = root;
        foreach (var part in parts) current = current is JsonArray array ? array[int.Parse(part, System.Globalization.CultureInfo.InvariantCulture)] : current![part];
        return current;
    }
    static void Apply(JsonNode document, Mutation mutation)
    {
        var parent = At(document, mutation.Parts[..^1])!;
        if (parent is JsonArray array) array[int.Parse(mutation.Parts[^1], System.Globalization.CultureInfo.InvariantCulture)] = mutation.Value?.DeepClone();
        else parent[mutation.Parts[^1]] = mutation.Value?.DeepClone();
    }
    static JsonNode Different(JsonNode? value)
    {
        if (value is JsonValue scalar)
        {
            if (scalar.TryGetValue<int>(out var integer)) return Node(integer ^ 1);
            if (scalar.TryGetValue<bool>(out var boolean)) return Node(!boolean);
            if (scalar.TryGetValue<string>(out var text)) return Node(text + "__V463");
        }
        if (value is JsonArray array) { var changed = array.DeepClone().AsArray(); changed.Add(Node(new { v463 = true })); return changed; }
        return Node(new { v463 = true });
    }
    static List<Control> Controls(JsonNode document)
    {
        var controls = new List<Control>();
        void Add(string name, JsonNode parent, string key, JsonNode? replacement = null, int exit = 1) => controls.Add(new(name, [new([..PartsOf(document, parent), key], (replacement ?? Different(parent[key])).DeepClone())], exit));
        void Value(string name, JsonNode parent, string key) => Add(name, parent, key);
        void Surface(string name, JsonNode parent, params string[] keys) { foreach (var key in keys) Value(name + "-" + key, parent, key); }
        var owner = document["declaredAssembly"]!;
        IEnumerable<JsonNode> Nodes(JsonNode? node)
        {
            if (node is null) yield break;
            yield return node;
            if (node is JsonObject obj) foreach (var pair in obj) foreach (var descendant in Nodes(pair.Value)) yield return descendant;
            if (node is JsonArray array) foreach (var child in array) foreach (var descendant in Nodes(child)) yield return descendant;
        }
        foreach (var key in new[] { "name", "version", "culture", "publicKeyToken", "flags", "contentType" })
            controls.Add(new("owner-" + key, Nodes(document).Where(n => n is JsonObject && JsonNode.DeepEquals(n, owner)).Select(n => new Mutation([..PartsOf(document, n), key], Different(owner[key]))).ToArray()));
        Value("owner-full-ECMA-key", document, "declaredPublicKey");
        var reference = Nodes(document).OfType<JsonObject>().FirstOrDefault(n => n.ContainsKey("referenceAssembly")) ?? throw new InvalidDataException("Canonical metadata must contain genuine raw references.");
        Surface("raw-reference", reference["referenceAssembly"]!, "name", "version", "culture", "publicKeyToken", "flags", "contentType");
        Value("raw-reference-type-name", reference, "referenceName");
        var rows = document["rows"]!.AsArray();
        for (int r = 0; r < rows.Count; r++)
        {
            var row = rows[r]!;
            var label = row["type"]!.GetValue<string>().Split('.').Last();
            Value(label + "-type-flags", row, "Attributes");
            var missing = rows.DeepClone().AsArray(); missing.RemoveAt(r);
            Add(label + "-missing-type", document, "rows", missing, 2);
            var duplicate = rows.DeepClone().AsArray(); duplicate.Add(row.DeepClone());
            Add(label + "-duplicate-type", document, "rows", duplicate, 2);
            bool fresh = label.StartsWith("Manipulation2D", StringComparison.Ordinal) || label is "ManipulationDelta2D" or "ManipulationVelocities2D" or "InertiaProcessor2D" or "ManipulationProcessor2D";
            if (!fresh) continue;
            Surface(label + "-type", row, "baseType", "interfaces", "explicitMethods", "interfaceMappings", "genericParameters", "attributes");
            Surface(label + "-raw-type", row["metadataSignatures"]!, "baseType", "interfaces", "genericParameters", "attributeConstructors");
            foreach (var collection in new[] { "constructors", "methods", "properties", "events", "fields" })
            {
                var array = row[collection]!.AsArray();
                var extra = array.DeepClone().AsArray(); extra.Add(array.Count == 0 ? Node(new { Name = "__extra" }) : array[0]!.DeepClone());
                Add(label + "-extra-" + collection, row, collection, extra, 2);
                if (array.Count > 0) { var less = array.DeepClone().AsArray(); less.RemoveAt(0); Add(label + "-missing-" + collection, row, collection, less, 2); }
            }
            if (row["properties"]!.AsArray().FirstOrDefault() is JsonNode property)
            {
                Surface(label + "-property", property, "Name", "type", "Attributes", "requiredModifiers", "optionalModifiers", "indexParameters", "attributes", "nullable", "getter", "setter");
            }
            foreach (var eventNode in row["events"]!.AsArray())
            {
                var ev = eventNode!;
                var eventName = ev["Name"]!.GetValue<string>();
                var prefix = label + "-event-" + eventName;
                Surface(prefix, ev, "Name", "type", "Attributes", "attributes", "raise", "other");
                Surface(prefix + "-handler-definition", ev["type"]!["definition"]!, "name", "assembly");
                Value(prefix + "-handler-generic-arity", ev["type"]!, "arguments");
                Surface(prefix + "-handler-argument", ev["type"]!["arguments"]![0]!, "name", "assembly");
                var rawEvent = row["metadataSignatures"]!["events"]!.AsArray().Single(n => n!["name"]!.GetValue<string>() == eventName)!;
                Surface(prefix + "-raw", rawEvent, "name", "signature", "Attributes", "attributeConstructors", "attributes", "raise", "other");
                Surface(prefix + "-raw-handler-definition", rawEvent["signature"]!["definition"]!, "name", "assembly", "referenceName", "referenceAssembly");
                Value(prefix + "-raw-handler-generic-arity", rawEvent["signature"]!, "arguments");
                Surface(prefix + "-raw-handler-argument", rawEvent["signature"]!["arguments"]![0]!, "name", "assembly");
                foreach (var operation in new[] { "add", "remove" })
                {
                    var association = ev[operation]!;
                    Value(prefix + "-" + operation + "-association-owner", association, "declaringType");
                    controls.Add(new(prefix + "-" + operation + "-association-missing", [new([..PartsOf(document, ev), operation], null)]));
                    controls.Add(new(prefix + "-raw-" + operation + "-association-missing", [new([..PartsOf(document, rawEvent), operation], null)]));
                    var method = association["method"]!;
                    Surface(prefix + "-" + operation, method, "Name", "implementation", "callingConvention", "returns", "genericParameters", "attributes");
                    foreach (var flag in new[] { MethodAttributes.Static, MethodAttributes.SpecialName, MethodAttributes.HideBySig, MethodAttributes.Public })
                        Add(prefix + "-" + operation + "-flag-" + flag, method, "Attributes", Node(method["Attributes"]!.GetValue<int>() ^ (int)flag));
                    var value = method["parameters"]![0]!;
                    Surface(prefix + "-" + operation + "-value", value, "Name", "type", "Attributes", "HasDefaultValue", "defaultValue", "requiredModifiers", "optionalModifiers", "nullable", "attributes");
                    var rawMethod = rawEvent[operation]!;
                    Surface(prefix + "-raw-" + operation, rawMethod, "name", "declaringType", "Attributes", "implementation", "attributes", "parameters");
                    foreach (var flag in new[] { MethodAttributes.Static, MethodAttributes.SpecialName })
                        Add(prefix + "-raw-" + operation + "-flag-" + flag, rawMethod, "Attributes", Node(rawMethod["Attributes"]!.GetValue<int>() ^ (int)flag));
                    Surface(prefix + "-raw-" + operation + "-signature", rawMethod["signature"]!, "header", "GenericParameterCount", "RequiredParameterCount", "returns", "parameters");
                    var declaredMethod = row["methods"]!.AsArray().Single(m => m!["Name"]!.GetValue<string>() == operation + "_" + eventName)!;
                    Surface(prefix + "-declared-" + operation, declaredMethod, "Attributes", "attributes", "parameters");
                    foreach (var flag in new[] { MethodAttributes.Static, MethodAttributes.SpecialName })
                        Add(prefix + "-declared-" + operation + "-flag-" + flag, declaredMethod, "Attributes", Node(declaredMethod["Attributes"]!.GetValue<int>() ^ (int)flag));
                    var declaredRaw = row["metadataSignatures"]!["methods"]!.AsArray().Single(m => m!["name"]!.GetValue<string>() == operation + "_" + eventName)!;
                    Surface(prefix + "-declared-raw-" + operation, declaredRaw, "signature", "attributeConstructors", "parameterAttributes");
                }
            }
            if (label == "ManipulationVelocities2D")
            {
                var field = row["fields"]!.AsArray().Single()!;
                var rawField = row["metadataSignatures"]!["fields"]!.AsArray().Single()!;
                Surface("Zero-field", field, "Name", "type", "constant", "requiredModifiers", "optionalModifiers", "nullable", "attributes");
                Surface("Zero-raw-field", rawField, "name", "signature", "constant", "attributeConstructors");
                foreach (var flag in Enum.GetValues<FieldAttributes>().Distinct().Where(f => f != 0))
                {
                    Add("Zero-field-flag-" + flag, field, "Attributes", Node(field["Attributes"]!.GetValue<int>() ^ (int)flag));
                    Add("Zero-raw-field-flag-" + flag, rawField, "Attributes", Node(rawField["Attributes"]!.GetValue<int>() ^ (int)flag));
                }
            }
            if (label is "InertiaProcessor2D" or "ManipulationProcessor2D")
            {
                var method = row["methods"]!.AsArray().Single(m => m!["Name"]!.GetValue<string>() == (label == "InertiaProcessor2D" ? "Process" : "ProcessManipulators"))!;
                Surface(label + "-ordinary-method", method, "Name", "Attributes", "implementation", "callingConvention", "returns", "genericParameters", "attributes");
                foreach (var parameter in method["parameters"]!.AsArray()) Surface(label + "-ordinary-parameter-" + parameter!["Name"]!.GetValue<string>(), parameter!, "type", "Name", "Attributes", "HasDefaultValue", "defaultValue", "requiredModifiers", "optionalModifiers", "nullable", "attributes");
                var rawMethod = row["metadataSignatures"]!["methods"]!.AsArray().Single(m => m!["name"]!.GetValue<string>() == method["Name"]!.GetValue<string>())!;
                Surface(label + "-ordinary-raw", rawMethod, "signature", "genericParameters", "attributeConstructors", "parameterAttributes");
            }
        }
        if (controls.Select(c => c.Name).Distinct(StringComparer.Ordinal).Count() != controls.Count) throw new InvalidDataException("Duplicate compiled control name.");
        return controls;
    }
    static int QuietCompare(string mode, string baseline, string candidate)
    {
        var output = Console.Out;
        try { Console.SetOut(TextWriter.Null); return Compare([mode, baseline, candidate]); }
        catch (InvalidDataException e) when (e.Message == "Output requires all fifteen unique canonical type identities." || e.Message.StartsWith("Exact declared member category count differs:", StringComparison.Ordinal)) { return 2; }
        finally { Console.SetOut(output); }
    }
    static int NegativeFixtures(string file, string destination)
    {
        if (Hash(file) != CanonicalJsonHash) throw new InvalidDataException("Controls require the pinned canonical JSON.");
        if (Directory.Exists(destination) || File.Exists(destination)) throw new InvalidDataException("Control destination must not exist.");
        Directory.CreateDirectory(destination);
        var baseline = JsonNode.Parse(File.ReadAllText(file))!; Validate(baseline);
        var controls = Controls(baseline);
        var receipt = new List<object>();
        foreach (var control in controls)
        {
            var changed = baseline.DeepClone();
            foreach (var mutation in control.Mutations) Apply(changed, mutation);
            var differences = new List<object>(); Diff(baseline, changed, "$", differences);
            var paths = Node(differences).AsArray().Select(d => d!["path"]!.GetValue<string>()).ToArray();
            var allowed = control.Mutations.Select(m => Display(m.Parts)).ToArray();
            if (paths.Length == 0 || paths.Any(p => !allowed.Any(a => p == a || p.StartsWith(a + ".", StringComparison.Ordinal) || p.StartsWith(a + "[", StringComparison.Ordinal)))) throw new InvalidDataException("Control did not change only its exact intended paths: " + control.Name);
            var output = Path.Combine(destination, control.Name + ".json"); File.WriteAllText(output, changed.ToJsonString(Json));
            foreach (var mode in new[] { "--compare", "--compare-source" }) if (QuietCompare(mode, file, output) != control.ExpectedExit) throw new InvalidDataException("Control escaped/wrong exit: " + control.Name + mode);
            receipt.Add(new { control.Name, control.ExpectedExit, intendedPaths = allowed, mutationPaths = paths, bothModesRejected = true });
        }
        File.WriteAllText(Path.Combine(destination, "control-receipt.json"), Node(new { result = "PASS", controlCount = controls.Count, ownerExemptions = false, controls = receipt }).ToJsonString(Json));
        Console.WriteLine("Negative controls PASS: " + controls.Count + " distinct mutations rejected in both strict modes."); return 0;
    }
    static int VerifyControls(string file, string destination)
    {
        if (Hash(file) != CanonicalJsonHash) throw new InvalidDataException("Saved control verification requires pinned canonical JSON.");
        var baseline = JsonNode.Parse(File.ReadAllText(file))!;
        var controls = Controls(baseline);
        var receipt = JsonNode.Parse(File.ReadAllText(Path.Combine(destination, "control-receipt.json")))!;
        if (receipt["controlCount"]!.GetValue<int>() != controls.Count || !receipt["controls"]!.AsArray().Select(c => c!["Name"]!.GetValue<string>()).SequenceEqual(controls.Select(c => c.Name))) throw new InvalidDataException("Saved control inventory changed.");
        foreach (var control in controls)
        {
            var expected = baseline.DeepClone(); foreach (var mutation in control.Mutations) Apply(expected, mutation);
            var path = Path.Combine(destination, control.Name + ".json");
            if (!JsonNode.DeepEquals(expected, JsonNode.Parse(File.ReadAllText(path)))) throw new InvalidDataException("Saved control differs from exact intended mutation: " + control.Name);
            foreach (var mode in new[] { "--compare", "--compare-source" }) if (QuietCompare(mode, file, path) != control.ExpectedExit) throw new InvalidDataException("Saved control escaped/wrong exit: " + control.Name + mode);
        }
        Console.WriteLine("Independent saved control verification PASS in both modes: " + controls.Count); return 0;
    }
    static string DeclarationType(JsonNode type) => type["kind"]!.GetValue<string>() switch
    {
        "named" => type["name"]!.GetValue<string>(),
        "generic" => DeclarationType(type["definition"]!) + "<" + string.Join(", ", type["arguments"]!.AsArray().Select(a => DeclarationType(a!))) + ">",
        "array" => DeclarationType(type["element"]!) + "[" + new string(',', type["rank"]!.GetValue<int>() - 1) + "]",
        "byref" => DeclarationType(type["element"]!) + "&",
        "pointer" => DeclarationType(type["element"]!) + "*",
        _ => throw new InvalidDataException("Unexpected canonical declaration type shape.")
    };
    static string StripDeclarationKind(string value) => value.Replace("class ", "", StringComparison.Ordinal).Replace("valuetype ", "", StringComparison.Ordinal);
    static void CheckCanonicalDeclarations(JsonNode document)
    {
        Validate(document);
        var owner = document["declaredAssembly"]!;
        if (owner["name"]!.GetValue<string>() != Owner || owner["version"]!.GetValue<string>() != "10.0.0.0" || owner["culture"]!.GetValue<string>() != "" || owner["publicKeyToken"]!.GetValue<string>() != "b77a5c561934e089" || owner["flags"]!.GetValue<int>() != 1 || owner["contentType"]!.GetValue<int>() != 0 || document["declaredPublicKey"]!.GetValue<string>() != "00000000000000000400000000000000") throw new InvalidDataException("Canonical owner must retain the full ECMA identity/key.");
        foreach (var line in File.ReadLines("validation/ManipulationsFullMetadataV463/records/frozen-declaration-inventory.jsonl"))
        {
            var declaration = JsonNode.Parse(line)!;
            var row = document["rows"]!.AsArray().Single(r => r!["type"]!.GetValue<string>() == declaration["fullName"]!.GetValue<string>())!;
            if (row["Attributes"]!.GetValue<int>() != (int)Enum.Parse<TypeAttributes>(declaration["metadataFlags"]!.GetValue<string>()) || DeclarationType(row["baseType"]!) != StripDeclarationKind(declaration["baseType"]!.GetValue<string>())) throw new InvalidDataException("Canonical type raw baseline mismatch: " + row["type"]);
            foreach (var member in declaration["members"]!.AsArray())
            {
                var kind = member!["kind"]!.GetValue<string>();
                var collection = kind switch { "constructor" => "constructors", "method" => "methods", "property" => "properties", "event" => "events", "field" => "fields", _ => throw new InvalidDataException("Unknown canonical member kind.") };
                var name = member["name"]!.GetValue<string>();
                var parameters = member["parameters"]!.AsArray();
                bool ParametersMatch(JsonNode candidate)
                {
                    if (kind is not ("constructor" or "method")) return true;
                    var actual = candidate["parameters"]!.AsArray();
                    return actual.Count == parameters.Count && actual.Select((p, i) => p!["Name"]!.GetValue<string>() == parameters[i]!["name"]!.GetValue<string>() && DeclarationType(p["type"]!) == StripDeclarationKind(parameters[i]!["type"]!.GetValue<string>())).All(b => b);
                }
                var reflected = row[collection]!.AsArray().Single(m => m!["Name"]!.GetValue<string>() == name && ParametersMatch(m!))!;
                var flags = member["metadataFlags"]!.GetValue<string>();
                int expectedFlags = kind switch {
                    "constructor" or "method" => (int)Enum.Parse<MethodAttributes>(flags),
                    "property" => (int)Enum.Parse<PropertyAttributes>(flags),
                    "event" => (int)Enum.Parse<EventAttributes>(flags),
                    "field" => (int)Enum.Parse<FieldAttributes>(flags),
                    _ => throw new InvalidDataException("Unknown flag category.")
                };
                if (reflected["Attributes"]!.GetValue<int>() != expectedFlags) throw new InvalidDataException("Canonical member flag baseline mismatch: " + row["type"] + "/" + name);
                if (kind is "method" or "constructor")
                {
                    var actual = reflected["parameters"]!.AsArray();
                    for (var i = 0; i < actual.Count; i++) if (actual[i]!["Attributes"]!.GetValue<int>() != (int)Enum.Parse<ParameterAttributes>(parameters[i]!["metadataFlags"]!.GetValue<string>())) throw new InvalidDataException("Canonical parameter flag baseline mismatch.");
                    if (kind == "method" && DeclarationType(reflected["returns"]!["type"]!) != StripDeclarationKind(member["type"]!.GetValue<string>())) throw new InvalidDataException("Canonical return baseline mismatch.");
                    var rawMethod = row["metadataSignatures"]!["methods"]!.AsArray().Single(m => m!["name"]!.GetValue<string>() == name && m["signature"]!["parameters"]!.AsArray().Count == parameters.Count && m["signature"]!["parameters"]!.AsArray().Select((p, i) => DeclarationType(p!) == StripDeclarationKind(parameters[i]!["type"]!.GetValue<string>())).All(b => b))!;
                    var signature = rawMethod["signature"]!;
                    var header = HeaderPattern().Match(member["signature"]!.GetValue<string>());
                    var required = RequiredPattern().Match(member["signature"]!.GetValue<string>());
                    if (!header.Success || !required.Success || signature["header"]!.GetValue<int>() != Convert.ToInt32(header.Groups[1].Value, 16) || signature["RequiredParameterCount"]!.GetValue<int>() != int.Parse(required.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) || signature["GenericParameterCount"]!.GetValue<int>() != member["genericParameters"]!.AsArray().Count || DeclarationType(signature["returns"]!) != StripDeclarationKind(member["type"]!.GetValue<string>())) throw new InvalidDataException("Canonical raw method signature differs from complete frozen declaration baseline.");
                }
                else
                {
                    if (DeclarationType(reflected["type"]!) != StripDeclarationKind(member["type"]!.GetValue<string>())) throw new InvalidDataException("Canonical member type baseline mismatch: " + name);
                    if (kind is "field" or "event")
                    {
                        var raw = row["metadataSignatures"]![collection]!.AsArray().Single(m => m!["name"]!.GetValue<string>() == name)!;
                        if (raw["Attributes"]!.GetValue<int>() != expectedFlags) throw new InvalidDataException("Canonical raw member flags differ from frozen baseline.");
                        if (kind == "field" && !JsonNode.DeepEquals(raw["constant"], member["constant"])) throw new InvalidDataException("Canonical raw Constant row differs from unchanged declaration baseline.");
                    }
                }
            }
        }
        var zeroRow = document["rows"]!.AsArray().Single(r => r!["type"]!.GetValue<string>() == Owner + ".ManipulationVelocities2D")!;
        if (zeroRow["fields"]![0]!["constant"] is not null || zeroRow["metadataSignatures"]!["fields"]![0]!["constant"] is not null) throw new InvalidDataException("Zero must have no Constant row; readonly is not literal.");
    }
    static void CanonicalReview(JsonNode document, string destination)
    {
        CheckCanonicalDeclarations(document);
        var events = new List<object>();
        foreach (var row in document["rows"]!.AsArray()) foreach (var eventNode in row!["events"]!.AsArray())
        {
            var ev = eventNode!;
            bool CompilerGenerated(JsonNode method) => method["attributes"]!.AsArray().Any(a => a!["type"]!["name"]?.GetValue<string>() == "System.Runtime.CompilerServices.CompilerGeneratedAttribute");
            events.Add(new { type = row["type"]!.DeepClone(), name = ev["Name"]!.DeepClone(), eventAttributes = ev["attributes"]!.DeepClone(), handler = ev["type"]!.DeepClone(), addCompilerGenerated = CompilerGenerated(ev["add"]!["method"]!), removeCompilerGenerated = CompilerGenerated(ev["remove"]!["method"]!), add = ev["add"]!.DeepClone(), remove = ev["remove"]!.DeepClone(), raw = row["metadataSignatures"]!["events"]!.AsArray().Single(e => e!["name"]!.GetValue<string>() == ev["Name"]!.GetValue<string>())!.DeepClone() });
        }
        File.WriteAllText(destination, Node(new { status = "GENUINE CANONICAL PUBLIC METADATA; root review required", typeCount = Inventory.Length, memberRows = Inventory.Sum(t => t.Rows), declaredAssembly = document["declaredAssembly"]!.DeepClone(), declaredPublicKey = document["declaredPublicKey"]!.DeepClone(), events, annotationDecision = "If canonical add/remove CompilerGeneratedAttribute is absent, field-like draft events will generally add it. Preserve canonical annotations by changing drafts to private backing delegates and explicit add/remove accessors, then re-extract and compare. This report does not assume canonical absence or inspect bodies.", interfaceDecision = "Inspect complete canonical interfaces, explicitMethods and interfaceMappings; V453 currently declares internal ManipulationSequence.ISettings, which strict extraction retains. No interface filtering/waiver is permitted." }).ToJsonString(Json));
    }
    static int VerifyPreparation(string destination)
    {
        if (string.Equals(CanonicalJsonHash, "PENDING", StringComparison.Ordinal)) throw new InvalidDataException("HOLD: root must extract, inspect and pin canonical JSON SHA256, then rebuild.");
        if (Directory.Exists(destination) || File.Exists(destination)) throw new InvalidDataException("Preparation destination must not exist.");
        Directory.CreateDirectory(destination);
        var root = "validation/ManipulationsFullMetadataV463/";
        if (Hash(root + "records/Program.trusted-v427.cs.txt") != TrustedEngineFileHash || Hash("validation/ManipulationPivotMetadataV427/Program.cs") != TrustedEngineFileHash || Hash(root + "records/frozen-declaration-inventory.jsonl") != FrozenInventoryHash || Hash(root + "records/frozen-owner-reference.json") != FrozenOwnerHash || Hash("validation/ManipulationPivotMetadataV427/records/frozen-owner-reference.json") != FrozenOwnerHash) throw new InvalidDataException("Trusted source/frozen declaration/owner provenance changed.");
        var archive = "validation/ApiBaselineV134/capture/audit/reference-declarations.jsonl.gz";
        if (Hash(archive) != AuthoritativeArchiveHash) throw new InvalidDataException("Authoritative V134 declaration archive changed.");
        using (var input = new System.IO.Compression.GZipStream(File.OpenRead(archive), System.IO.Compression.CompressionMode.Decompress))
        using (var reader = new StreamReader(input))
        {
            var selected = new System.Text.StringBuilder(); string? line;
            while ((line = reader.ReadLine()) is not null) if (Names.Any(name => line.StartsWith("{\"fullName\":\"" + name + "\",", StringComparison.Ordinal))) selected.Append(line).Append('\n');
            if (selected.ToString() != File.ReadAllText(root + "records/frozen-declaration-inventory.jsonl")) throw new InvalidDataException("Selected declarations must remain byte-identical to the fifteen authoritative records.");
        }
        string Section(string source, string start, string? end)
        {
            var begin = source.IndexOf(start, StringComparison.Ordinal);
            var finish = end is null ? source.Length : source.IndexOf(end, begin + start.Length, StringComparison.Ordinal);
            if (begin < 0 || finish < begin) throw new InvalidDataException("Trusted section boundary absent.");
            return source[begin..finish];
        }
        var original = File.ReadAllText(root + "records/Program.trusted-v427.cs.txt");
        var own = File.ReadAllText(root + "Program.cs");
        foreach (var (start, end) in new (string, string?)[] { ("    static object Row(", "    static void Validate("), ("    static void Normalize(", "    static string PathOf("), ("\n// Reads ECMA-335", null) })
            if (Section(original, start, end) != Section(own, start, end)) throw new InvalidDataException("Trusted V427 engine section changed.");
        if (Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Section(own, "\n// Reads ECMA-335", null)))) != MappingEngineHash) throw new InvalidDataException("Trusted PE engine hash changed.");
        File.WriteAllText(Path.Combine(destination, "engine-preservation.json"), Node(new { version = MappingEngineVersion, trustedSourceSha256 = TrustedEngineFileHash, peEngineSha256 = MappingEngineHash, allThreeSectionsByteIdentical = true }).ToJsonString(Json));
        if (Section(original, "    // Supplemental field-table evidence", "    static object Row(") != Section(own, "    // Supplemental field-table evidence", "    // Add evidence from Event/")) throw new InvalidDataException("Trusted supplemental raw field flags/constants extraction changed.");
        var invocations = new List<object>();
        int Invoke(string label, params string[] arguments)
        {
            var start = new System.Diagnostics.ProcessStartInfo("/workspace/toolchains/dotnet/dotnet") { RedirectStandardOutput = true, RedirectStandardError = true };
            start.ArgumentList.Add(typeof(Gate).Assembly.Location); foreach (var argument in arguments) start.ArgumentList.Add(argument);
            start.Environment["DOTNET_PROCESSOR_COUNT"] = "2";
            using var process = System.Diagnostics.Process.Start(start)!;
            var stdout = process.StandardOutput.ReadToEndAsync(); var stderr = process.StandardError.ReadToEndAsync(); process.WaitForExit();
            File.WriteAllText(Path.Combine(destination, label + ".stdout"), stdout.GetAwaiter().GetResult()); File.WriteAllText(Path.Combine(destination, label + ".stderr"), stderr.GetAwaiter().GetResult());
            invocations.Add(new { label, arguments, exitCode = process.ExitCode }); return process.ExitCode;
        }
        if (Invoke("canonical-1") != 0 || Invoke("canonical-2") != 0) throw new InvalidDataException("Canonical extraction failed.");
        var first = Path.Combine(destination, "canonical-1.stdout"); var second = Path.Combine(destination, "canonical-2.stdout");
        if (Hash(first) != CanonicalJsonHash || Hash(second) != CanonicalJsonHash || !File.ReadAllBytes(first).SequenceEqual(File.ReadAllBytes(second))) throw new InvalidDataException("Canonical extractions must be byte-identical and pinned.");
        CanonicalReview(JsonNode.Parse(File.ReadAllText(first))!, Path.Combine(destination, "canonical-full-review.json"));
        foreach (var mode in new[] { "--compare", "--compare-source" }) if (Invoke("self" + mode, mode, first, second) != 0) throw new InvalidDataException("Self comparison failed.");
        var controls = Path.Combine(destination, "controls");
        if (Invoke("negative-controls", "--negative-fixtures", first, controls) != 0 || Invoke("independent-saved-controls", "--verify-controls", first, controls) != 0) throw new InvalidDataException("New profile controls failed.");
        string[][] unsupported = [["--types", Names[0]], ["--scope", "all"], ["--owner", "PresentationFramework"], ["--profile", "manipulation-pivot"], ["--profile", "all"], ["--profile", Profile, "--types", Names[0]], ["--profile", Profile, "--owner", "PresentationFramework"], ["--profile", Profile, "--scope", "all"], ["--profile"], ["--compare", first], ["--negative-fixtures", first], ["--verify-controls", first]];
        for (int i = 0; i < unsupported.Length; i++) if (Invoke("unsupported-" + i, unsupported[i]) != 2) throw new InvalidDataException("Unsupported selector/arguments escaped.");
        var changedExpected = Path.Combine(destination, "unpinned-expected.json"); File.WriteAllText(changedExpected, File.ReadAllText(first) + "\n");
        foreach (var mode in new[] { "--compare", "--compare-source" }) if (Invoke("expected-pin" + mode, mode, changedExpected, second) != 2) throw new InvalidDataException("Expected canonical hash guard escaped.");
        File.WriteAllText(Path.Combine(destination, "reproduction-receipt.json"), Node(new { result = "PASS", typeCount = Inventory.Length, memberRows = Inventory.Sum(t => t.Rows), canonicalPeSha256 = CanonicalPeHash, canonicalJsonSha256 = CanonicalJsonHash, canonicalTwiceByteIdentical = true, scopeSha256 = ScopeHash, ownerExemptions = false, savedControlsIndependentlyRechecked = true, invocations, oldControlReuse = "V399 893 and V427 379 already root-verified independently; all three trusted engines and raw field supplemental extraction preserved byte-identically. V463 controls concentrate on every type inventory and the seven new profiles, five event contracts and readonly reference field.", limitation = "Metadata preparation only; no actor/behavioral/package/integration acceptance." }).ToJsonString(Json));
        Console.WriteLine("Preparation PASS: 15/171, canonical twice, saved controls in both modes, strict full owner/key, no waivers."); return 0;
    }
}

// Reads ECMA-335 MethodImpl tables and signatures only. No method RVA/body access.
internal sealed class MappingReader(MetadataReader reader, Assembly assembly)
{
    readonly SignatureProvider provider = new(reader, assembly);
    internal object Signatures(Type type)
    {
        var raw = new SignatureProvider(reader, assembly, true);
        var definition = reader.GetTypeDefinition((TypeDefinitionHandle)MetadataTokens.Handle(type.MetadataToken));
        var methods = type.GetMethods(Gate.All).Where(m => Gate.Accessible(m) || (m.IsPrivate && m.IsVirtual && m.IsFinal)).Cast<MethodBase>().Concat(type.GetConstructors(Gate.All).Where(Gate.Accessible)).ToArray();
        var methodTokens = methods.Select(m => m.MetadataToken).ToHashSet();
        var fieldTokens = type.GetFields(Gate.All).Where(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly || f.IsFamilyAndAssembly).Select(f => f.MetadataToken).ToHashSet();
        var propertyTokens = type.GetProperties(Gate.All).Where(p => p.GetAccessors(true).Any(Gate.Accessible)).Select(p => p.MetadataToken).ToHashSet();
        var eventTokens = type.GetEvents(Gate.All).Where(e => new[] { e.GetAddMethod(true), e.GetRemoveMethod(true), e.GetRaiseMethod(true) }.Any(m => m is not null && Gate.Accessible(m))).Select(e => e.MetadataToken).ToHashSet();
        var context = new GenericContext(type, "");
        object RawAttributes(CustomAttributeHandleCollection handles) => handles.Select(h => Method(reader.GetCustomAttribute(h).Constructor, type, raw)).ToArray();
        object Constraints(GenericParameterHandleCollection handles, GenericContext genericContext) => handles.Select(h => { var p = reader.GetGenericParameter(h); return new { name = reader.GetString(p.Name), p.Index, p.Attributes, constraints = p.GetConstraints().Select(c => raw.FromHandle(reader.GetGenericParameterConstraint(c).Type, genericContext)).ToArray(), attributeConstructors = RawAttributes(p.GetCustomAttributes()) }; }).ToArray();
        return new
        {
            attributeConstructors = RawAttributes(definition.GetCustomAttributes()),
            baseType = definition.BaseType.IsNil ? null : raw.FromHandle(definition.BaseType, context),
            interfaces = definition.GetInterfaceImplementations().Select(h => raw.FromHandle(reader.GetInterfaceImplementation(h).Interface, context)).ToArray(),
            genericParameters = Constraints(definition.GetGenericParameters(), context),
            methods = definition.GetMethods().Where(h => methodTokens.Contains(MetadataTokens.GetToken(h))).Select(h => { var m = reader.GetMethodDefinition(h); var name = reader.GetString(m.Name); var genericContext = new GenericContext(type, name); return new { name, signature = Signature(m.DecodeSignature(raw, genericContext)), genericParameters = Constraints(m.GetGenericParameters(), genericContext), attributeConstructors = RawAttributes(m.GetCustomAttributes()), parameterAttributes = m.GetParameters().Select(ph => { var p = reader.GetParameter(ph); return new { p.SequenceNumber, attributeConstructors = RawAttributes(p.GetCustomAttributes()) }; }).ToArray() }; }).ToArray(),
            fields = definition.GetFields().Where(h => fieldTokens.Contains(MetadataTokens.GetToken(h))).Select(h => { var f = reader.GetFieldDefinition(h); return new { name = reader.GetString(f.Name), signature = f.DecodeSignature(raw, context), attributeConstructors = RawAttributes(f.GetCustomAttributes()) }; }).ToArray(),
            properties = definition.GetProperties().Where(h => propertyTokens.Contains(MetadataTokens.GetToken(h))).Select(h => { var p = reader.GetPropertyDefinition(h); return new { name = reader.GetString(p.Name), signature = Signature(p.DecodeSignature(raw, context)), attributeConstructors = RawAttributes(p.GetCustomAttributes()) }; }).ToArray(),
            events = definition.GetEvents().Where(h => eventTokens.Contains(MetadataTokens.GetToken(h))).Select(h => { var e = reader.GetEventDefinition(h); return new { name = reader.GetString(e.Name), signature = raw.FromHandle(e.Type, context), attributeConstructors = RawAttributes(e.GetCustomAttributes()) }; }).ToArray(),
        };
    }
    static object Signature(MethodSignature<JsonNode> s) => new { header = s.Header.RawValue, s.GenericParameterCount, s.RequiredParameterCount, returns = s.ReturnType, parameters = s.ParameterTypes.ToArray() };
    internal object[] For(Type type)
    {
        var definition = reader.GetTypeDefinition((TypeDefinitionHandle)MetadataTokens.Handle(type.MetadataToken));
        var explicitMappings = definition.GetMethodImplementations().Select(handle =>
        {
            var implementation = reader.GetMethodImplementation(handle);
            var raw = new SignatureProvider(reader, assembly, true);
            return Gate.Node(new { kind = "MethodImpl", declaration = Method(implementation.MethodDeclaration, type), body = Method(implementation.MethodBody, type), metadataDeclaration = Method(implementation.MethodDeclaration, type, raw), metadataBody = Method(implementation.MethodBody, type, raw) });
        }).ToArray();
        var mappings = explicitMappings.Cast<object>().ToList();
        foreach (var contract in type.GetInterfaces())
        foreach (var member in contract.GetMethods(Gate.All))
        {
            if (explicitMappings.Any(m => m["declaration"]!["name"]!.GetValue<string>() == member.Name && JsonNode.DeepEquals(m["declaration"]!["declaringType"], Gate.TypeId(contract)))) continue;
            var candidates = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                .Where(m => m.Name == member.Name && m.IsStatic == member.IsStatic && m.GetGenericArguments().Length == member.GetGenericArguments().Length)
                .Where(m => JsonNode.DeepEquals(Gate.Node(m.GetParameters().Select(p => Gate.Shape(p.ParameterType)).ToArray()), Gate.Node(member.GetParameters().Select(p => Gate.Shape(p.ParameterType)).ToArray())))
                .Where(m => JsonNode.DeepEquals(Gate.Node(Gate.Shape(m.ReturnType)), Gate.Node(Gate.Shape(member.ReturnType)))).ToArray();
            if (candidates.Length == 0 && type.BaseType is Type parent && parent.GetInterfaces().Any(i => JsonNode.DeepEquals(Gate.TypeId(i), Gate.TypeId(contract))))
            {
                using var parentPe = new PEReader(File.OpenRead(parent.Assembly.Location), PEStreamOptions.PrefetchMetadata);
                var inherited = new MappingReader(parentPe.GetMetadataReader(), parent.Assembly).For(parent).Select(Gate.Node)
                    .Single(m => m["declaration"]!["name"]!.GetValue<string>() == member.Name && JsonNode.DeepEquals(m["declaration"]!["declaringType"], Gate.TypeId(contract)));
                mappings.Add(new { kind = "Inherited", inheritedFrom = Gate.TypeId(parent), declaration = inherited["declaration"]!.DeepClone(), body = inherited["body"]!.DeepClone() });
                continue;
            }
            if (candidates.Length != 1) throw new InvalidDataException("Cannot establish unique metadata-only implicit interface mapping: " + type + " / " + contract + "." + member.Name);
            var body = candidates[0];
            mappings.Add(new { kind = "ImplicitSignature", declaration = new { name = member.Name, declaringType = Gate.TypeId(contract), method = Gate.Method(member) }, body = new { name = body.Name, declaringType = Gate.TypeId(body.DeclaringType!), method = Gate.Method(body) } });
        }
        return mappings.ToArray();
    }
    object Method(EntityHandle handle, Type owner, SignatureProvider? decoder = null)
    {
        decoder ??= provider;
        string name; EntityHandle parent; MethodSignature<JsonNode> signature; GenericContext context;
        if (handle.Kind == HandleKind.MethodDefinition)
        {
            var method = reader.GetMethodDefinition((MethodDefinitionHandle)handle);
            name = reader.GetString(method.Name); parent = method.GetDeclaringType();
            context = decoder.MemberContext(parent, new GenericContext(owner, name));
            signature = method.DecodeSignature(decoder, context);
        }
        else if (handle.Kind == HandleKind.MemberReference)
        {
            var member = reader.GetMemberReference((MemberReferenceHandle)handle);
            name = reader.GetString(member.Name); parent = member.Parent;
            // The parent TypeSpec is evaluated in the caller's context; !n in the
            // member signature belongs to that instantiated declaring type.
            context = decoder.MemberContext(parent, new GenericContext(owner, name));
            signature = member.DecodeMethodSignature(decoder, context);
        }
        else throw new InvalidDataException("Unexpected MethodImpl method kind " + handle.Kind);
        return new { name, declaringType = context.DeclaringType!, signature = new { header = signature.Header.RawValue, signature.GenericParameterCount, signature.RequiredParameterCount, returns = signature.ReturnType, parameters = signature.ParameterTypes.ToArray() } };
    }
}
// Engine revision V315: retain decoded declaring identities and actual type arguments.
internal sealed record GenericContext(Type Type, string MethodName, JsonNode? DeclaringType = null, ImmutableArray<JsonNode> TypeArguments = default);
internal sealed class SignatureProvider(MetadataReader reader, Assembly assembly, bool preserveReference = false) : ISignatureTypeProvider<JsonNode, GenericContext>
{
    internal GenericContext MemberContext(EntityHandle parent, GenericContext caller)
    {
        var declaringType = FromHandle(parent, caller);
        ImmutableArray<JsonNode> arguments;
        if (declaringType["kind"]!.GetValue<string>() == "generic")
            arguments = declaringType["arguments"]!.AsArray().Select(a => a!.DeepClone()).ToImmutableArray();
        else
        {
            // Open named parents carry their own parameters, never the caller's.
            Type? definition = parent.Kind switch
            {
                HandleKind.TypeDefinition => assembly.GetType(DefinitionName((TypeDefinitionHandle)parent), true),
                HandleKind.TypeReference => ReferencedType((TypeReferenceHandle)parent),
                _ => null,
            };
            arguments = definition is null ? ImmutableArray<JsonNode>.Empty : definition.GetGenericArguments().Select(t =>
                Gate.Node(new { kind = "genericParameter", position = t.GenericParameterPosition, owner = new { kind = "type", type = declaringType } })).ToImmutableArray();
        }
        return new GenericContext(caller.Type, caller.MethodName, declaringType, arguments);
    }
    Type ReferencedType(TypeReferenceHandle handle)
    {
        var (owner, name) = Reference(handle);
        return owner.GetType(name, true)!;
    }
    internal JsonNode FromHandle(EntityHandle handle, GenericContext context) => handle.Kind switch
    {
        HandleKind.TypeDefinition => GetTypeFromDefinition(reader, (TypeDefinitionHandle)handle, 0),
        HandleKind.TypeReference => GetTypeFromReference(reader, (TypeReferenceHandle)handle, 0),
        HandleKind.TypeSpecification => GetTypeFromSpecification(reader, context, (TypeSpecificationHandle)handle, 0),
        _ => throw new InvalidDataException("Unsupported type handle " + handle.Kind),
    };
    public JsonNode GetArrayType(JsonNode elementType, ArrayShape shape) => Gate.Node(new { kind = "array", element = elementType, rank = shape.Rank, sizes = shape.Sizes.ToArray(), lowerBounds = shape.LowerBounds.ToArray(), szArray = false });
    public JsonNode GetByReferenceType(JsonNode elementType) => Gate.Node(new { kind = "byref", element = elementType });
    public JsonNode GetFunctionPointerType(MethodSignature<JsonNode> signature) => Gate.Node(new { kind = "functionPointer", header = signature.Header.RawValue, signature.GenericParameterCount, signature.RequiredParameterCount, returns = signature.ReturnType, parameters = signature.ParameterTypes.ToArray() });
    public JsonNode GetGenericInstantiation(JsonNode genericType, ImmutableArray<JsonNode> typeArguments) => Gate.Node(new { kind = "generic", definition = genericType, arguments = typeArguments.ToArray() });
    public JsonNode GetGenericMethodParameter(GenericContext context, int index) => Gate.Node(new { kind = "genericParameter", position = index, owner = new { kind = "method", type = context.DeclaringType ?? Gate.Named(context.Type), name = context.MethodName } });
    public JsonNode GetGenericTypeParameter(GenericContext context, int index)
    {
        var arguments = context.TypeArguments.IsDefault ? context.Type.GetGenericArguments().Select(Gate.TypeId).ToImmutableArray() : context.TypeArguments;
        if ((uint)index >= (uint)arguments.Length) throw new InvalidDataException("Generic type parameter outside declaring context: !" + index);
        return arguments[index].DeepClone();
    }
    public JsonNode GetModifiedType(JsonNode modifier, JsonNode unmodifiedType, bool isRequired) => Gate.Node(new { kind = "modified", modifier, required = isRequired, type = unmodifiedType });
    public JsonNode GetPinnedType(JsonNode elementType) => Gate.Node(new { kind = "pinned", element = elementType });
    public JsonNode GetPointerType(JsonNode elementType) => Gate.Node(new { kind = "pointer", element = elementType });
    public JsonNode GetPrimitiveType(PrimitiveTypeCode typeCode) => Gate.TypeId(Gate.Context.CoreAssembly!.GetType("System." + typeCode, true)!);
    public JsonNode GetSZArrayType(JsonNode elementType) => Gate.Node(new { kind = "array", rank = 1, szArray = true, element = elementType });
    public JsonNode GetTypeFromDefinition(MetadataReader _, TypeDefinitionHandle handle, byte rawTypeKind) => Gate.TypeId(assembly.GetType(DefinitionName(handle), true)!);
    string DefinitionName(TypeDefinitionHandle handle)
    {
        var definition = reader.GetTypeDefinition(handle); var outer = definition.GetDeclaringType();
        return outer.IsNil ? Join(reader.GetString(definition.Namespace), reader.GetString(definition.Name)) : DefinitionName(outer) + "+" + reader.GetString(definition.Name);
    }
    static string Join(string ns, string name) => ns.Length == 0 ? name : ns + "." + name;
    public JsonNode GetTypeFromReference(MetadataReader _, TypeReferenceHandle handle, byte rawTypeKind)
    {
        var (owner, name) = Reference(handle);
        var identity = Gate.TypeId(owner.GetType(name, true)!);
        if (preserveReference)
        {
            var reference = reader.GetTypeReference(handle);
            while (reference.ResolutionScope.Kind == HandleKind.TypeReference) reference = reader.GetTypeReference((TypeReferenceHandle)reference.ResolutionScope);
            if (reference.ResolutionScope.Kind == HandleKind.AssemblyReference)
            {
                var ar = reader.GetAssemblyReference((AssemblyReferenceHandle)reference.ResolutionScope);
                var referenceName = new AssemblyName { Name = reader.GetString(ar.Name), Version = ar.Version, CultureName = reader.GetString(ar.Culture), Flags = (AssemblyNameFlags)ar.Flags };
                if ((ar.Flags & AssemblyFlags.PublicKey) != 0) referenceName.SetPublicKey(reader.GetBlobBytes(ar.PublicKeyOrToken)); else referenceName.SetPublicKeyToken(reader.GetBlobBytes(ar.PublicKeyOrToken));
                identity["referenceAssembly"] = Gate.Node(Gate.AssemblyId(referenceName));
                identity["referenceName"] = name;
            }
        }
        return identity;
    }
    (Assembly Owner, string Name) Reference(TypeReferenceHandle handle)
    {
        var reference = reader.GetTypeReference(handle);
        if (reference.ResolutionScope.Kind == HandleKind.TypeReference) { var outer = Reference((TypeReferenceHandle)reference.ResolutionScope); return (outer.Owner, outer.Name + "+" + reader.GetString(reference.Name)); }
        Assembly owner = assembly;
        if (reference.ResolutionScope.Kind == HandleKind.AssemblyReference)
        {
            var ar = reader.GetAssemblyReference((AssemblyReferenceHandle)reference.ResolutionScope);
            var name = new AssemblyName { Name = reader.GetString(ar.Name), Version = ar.Version, CultureName = reader.GetString(ar.Culture), Flags = (AssemblyNameFlags)ar.Flags };
            if ((ar.Flags & AssemblyFlags.PublicKey) != 0) name.SetPublicKey(reader.GetBlobBytes(ar.PublicKeyOrToken)); else name.SetPublicKeyToken(reader.GetBlobBytes(ar.PublicKeyOrToken));
            owner = Gate.Context.LoadFromAssemblyName(name);
        }
        return (owner, Join(reader.GetString(reference.Namespace), reader.GetString(reference.Name)));
    }
    public JsonNode GetTypeFromSpecification(MetadataReader _, GenericContext context, TypeSpecificationHandle handle, byte rawTypeKind) => reader.GetTypeSpecification(handle).DecodeSignature(this, context);
}
