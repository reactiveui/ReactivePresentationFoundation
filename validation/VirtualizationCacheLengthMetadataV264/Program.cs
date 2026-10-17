using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

return Gate.Run(args);

internal static class Gate
{
    internal const string WriterScopeHash = "9d17ad345f3935c59e48928166841b6f956310ace15ff64407f38779f3d7df45";
    internal const string CanonicalPeHash = "bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8";
    internal const string CanonicalJsonHash = "80dd7b7b1c59a0fe093b0913aa2a3b9709a975fd5a7bdf09958bfd81f322b32e";
    static string Profile = "virtualization-cache-length";
    static string ScopeHash = WriterScopeHash;
    static (string Type, int Rows)[] Inventory = [("System.Windows.Controls.VirtualizationCacheLength", 12), ("System.Windows.Controls.VirtualizationCacheLengthConverter", 5)];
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
            if (args.Length >= 2 && args[0] == "--profile" && args[1] == "virtualization-cache-length") args = args[2..];
            var scope = "validation/VirtualizationCacheLengthMetadataV264/profiles/virtualization-cache-length.scope.json";
            var copied = "validation/VirtualizationCacheLengthMetadataV264/records/profiles/virtualization-cache-length.scope.json";
            if (Hash(scope) != ScopeHash || Hash(copied) != ScopeHash) throw new InvalidDataException("Authoritative/copied scope SHA256 mismatch.");
            var definition = JsonNode.Parse(File.ReadAllText(scope))!;
            Names = definition["types"]!.AsArray().Select(n => n!["type"]!.GetValue<string>()).ToArray();
            if (!Names.SequenceEqual(Inventory.Select(t => t.Type)) || Names.Distinct(StringComparer.Ordinal).Count() != Inventory.Length || definition["typeCount"]!.GetValue<int>() != Inventory.Length || definition["rowCount"]!.GetValue<int>() != Inventory.Sum(t => t.Rows)) throw new InvalidDataException("Scope must match the exact immutable profile inventory.");
            if (args.Length == 2 && args[0] == "--verify-preparation") return VerifyPreparation(args[1]);
            if (args.Length > 0 && args[0] is "--compare" or "--compare-source") { if (args.Length != 3) throw new InvalidDataException("Compare requires exactly canonical and candidate JSON paths."); return Compare(args); }
            if (args.Length > 0 && args[0] == "--negative-fixtures") { if (args.Length != 3) throw new InvalidDataException("Negative fixtures require exactly canonical JSON and destination paths."); return NegativeFixtures(args[1], args[2]); }
            if (args.Length > 1 || (args.Length == 1 && args[0].StartsWith("--", StringComparison.Ordinal))) throw new InvalidDataException("Extract accepts at most one candidate DLL path after the immutable profile.");
            var desktop = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
            var core = "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
            var file = args.Length == 0 ? Path.GetFullPath("validation/ApiBaselineV134/capture/references/PresentationFramework.dll") : Path.GetFullPath(args[0]);
            if (args.Length == 0 && Hash(file) != CanonicalPeHash) throw new InvalidDataException("Canonical PresentationFramework PE SHA256 mismatch.");
            var paths = Directory.GetFiles(Path.GetDirectoryName(file)!, "*.dll").Concat(Directory.GetFiles(core, "*.dll")).Concat(Directory.GetFiles(desktop, "*.dll")).GroupBy(Path.GetFileName).Select(group => group.First());
            using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
            Context = context;
            var assembly = context.LoadFromAssemblyPath(file);
            using var pe = new PEReader(File.OpenRead(file), PEStreamOptions.PrefetchMetadata);
            var reader = pe.GetMetadataReader();
            var mappings = new MappingReader(reader, assembly);
            var output = Node(new { format = "canonical-virtualization-cache-length-metadata-v264", profile = Profile, file, sha256 = Hash(file), scopeSha256 = ScopeHash, declaredAssembly = AssemblyId(assembly.GetName()), rows = Names.Select(n => Row(assembly.GetType(n, true)!, mappings)).ToArray(), scope = $"Exactly {Inventory.Length} scoped VirtualizationCacheLength/converter types, {Inventory.Sum(t => t.Rows)} declared public/protected member rows plus explicit interface contracts; PE metadata tables only, no IL/body inspection or Microsoft code execution." });
            Validate(output);
            Console.WriteLine(output.ToJsonString(Json));
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 2; }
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
        if (document["format"]?.GetValue<string>() != "canonical-virtualization-cache-length-metadata-v264" || document["scopeSha256"]?.GetValue<string>() != ScopeHash || document["profile"]?.GetValue<string>() != Profile) throw new InvalidDataException("Wrong format or scope provenance.");
        var rows = document["rows"]!.AsArray();
        var actualNames = rows.Select(r => r!["type"]!.GetValue<string>()).ToArray();
        if (rows.Count != Inventory.Length || actualNames.Distinct(StringComparer.Ordinal).Count() != Inventory.Length || !actualNames.Order(StringComparer.Ordinal).SequenceEqual(Names.Order(StringComparer.Ordinal))) throw new InvalidDataException("Output requires the exact authoritative profile unique scoped type identities.");
        foreach (var row in rows)
        {
            var inventory = Inventory.Single(t => t.Type == row!["type"]!.GetValue<string>());
            var memberRows = new[] { "constructors", "methods", "properties", "events", "fields" }.Sum(key => row![key]!.AsArray().Count);
            if (memberRows != inventory.Rows) throw new InvalidDataException("Declared member row count differs from immutable profile inventory: " + inventory.Type);
            if (!JsonNode.DeepEquals(row!["owner"], document["declaredAssembly"]) || !JsonNode.DeepEquals(row["identity"]?["assembly"], document["declaredAssembly"]) || row["identity"]?["name"]?.GetValue<string>() != row["type"]?.GetValue<string>()) throw new InvalidDataException("Row owner/identity must equal the declared assembly and scoped type name.");
        }
    }
    static int Compare(string[] args)
    {
        if (Hash(args[1]) != CanonicalJsonHash) throw new InvalidDataException("Expected metadata must be the pinned canonical 10.0.13 JSON.");
        var expected = JsonNode.Parse(File.ReadAllText(args[1]))!;
        var actual = JsonNode.Parse(File.ReadAllText(args[2]))!;
        Validate(expected); Validate(actual);
        bool exempt = false;
        Normalize(expected["rows"]!); Normalize(actual["rows"]!);
        var differences = new List<object>();
        Diff(expected["rows"], actual["rows"], "$.rows", differences);
        Console.WriteLine(Node(new { mode = args[0], result = differences.Count == 0 ? "PASS" : "FAIL", sourceDeclaredOwnerExempt = exempt, differences }).ToJsonString(Json));
        return differences.Count == 0 ? 0 : 1;
    }
    static void RewriteOwner(JsonNode node, JsonNode source, JsonNode expected)
    {
        if (node is JsonObject obj) foreach (var pair in obj.ToArray()) { if (pair.Value is null) continue; if (pair.Key is "owner" or "assembly" && JsonNode.DeepEquals(pair.Value, source)) obj[pair.Key] = expected.DeepClone(); else RewriteOwner(pair.Value, source, expected); }
        else if (node is JsonArray array) foreach (var value in array) if (value is not null) RewriteOwner(value, source, expected);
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
    static string PathOf(JsonNode root, JsonNode target)
    {
        string? Find(JsonNode? node, string path)
        {
            if (ReferenceEquals(node, target)) return path;
            if (node is JsonObject obj) foreach (var pair in obj) { var found = Find(pair.Value, path + "." + pair.Key); if (found is not null) return found; }
            if (node is JsonArray array) for (int i = 0; i < array.Count; i++) { var found = Find(array[i], path + "[" + i + "]"); if (found is not null) return found; }
            return null;
        }
        return Find(root, "$") ?? throw new InvalidDataException("Mutation target not found.");
    }
    static int NegativeFixtures(string file, string destination)
    {
        if (Hash(file) != CanonicalJsonHash) throw new InvalidDataException("Controls require the pinned canonical 10.0.13 JSON.");
        if (Directory.Exists(destination)) throw new InvalidDataException("Control destination must not exist.");
        Directory.CreateDirectory(destination);
        var baseline = JsonNode.Parse(File.ReadAllText(file))!;
        Validate(baseline);
        var referenceBaseline = baseline.DeepClone();
        var referenceFile = file;
        bool syntheticReference = FindReference(referenceBaseline) is null;
        if (syntheticReference)
        {
            referenceBaseline["fixturePurpose"] = "Comparator self-test only; synthetic raw AssemblyRef signature; NOT canonical metadata. Profile has no external raw named signatures.";
            referenceBaseline["rows"]![0]!["metadataSignatures"]!["comparatorSelftestOnlyReference"] = Node(new { kind = "named", name = "ComparatorSelftestOnly.External", referenceAssembly = new { name = "ComparatorSelftestOnly.Dependency", version = "10.0.0.0", culture = "", publicKeyToken = "", flags = 0, contentType = 0 } });
            referenceFile = Path.Combine(destination, "comparator-reference-selftest-only-baseline.json");
            File.WriteAllText(referenceFile, referenceBaseline.ToJsonString(Json));
        }
        var receipts = new List<object>();
        foreach (var name in new[] { "changed-default", "accessor-attributes", "after-accessor-attributes", "type-arity", "equals-flags", "hash-flags", "inequality-flags", "converter-base-type", "converter-canconvertto-flags", "converter-destination-type-identity", "interface-mapping", "missing-row", "duplicate-row", "assembly-version", "null-interface", "reference-version", "struct-readonly-attribute", "struct-layout-flags", "operator-flags", "constructor-parameter-name", "constructor-parameter-flags", "typeconverter-attribute", "converter-override-flags", "converter-parameter-name", "converter-parameter-flags", "return-readonly-modifier" })
        {
            var selected = name == "reference-version" ? referenceBaseline : baseline;
            var selectedFile = name == "reference-version" ? referenceFile : file;
            var changed = selected.DeepClone();
            string? expectedPath = null;
            switch (name)
            {
                case "changed-default":
                    var parameter = changed["rows"]!.AsArray().SelectMany(r => r!["constructors"]!.AsArray().Concat(r["methods"]!.AsArray())).SelectMany(m => m!["parameters"]!.AsArray()).First()!;
                    expectedPath = PathOf(changed, parameter) + ".defaultValue";
                    parameter["defaultValue"] = "MUTATED";
                    break;
                case "accessor-attributes":
                case "after-accessor-attributes":
                    var accessor = changed["rows"]![0]!["properties"]!.AsArray().Single(p => p!["Name"]!.GetValue<string>() == (name == "accessor-attributes" ? "CacheBeforeViewport" : "CacheAfterViewport"))!["getter"]!["method"]!;
                    expectedPath = PathOf(changed, accessor) + ".Attributes";
                    accessor["Attributes"] = accessor["Attributes"]!.GetValue<int>() ^ 32;
                    break;
                case "type-arity":
                    var arity = changed["rows"]![0]!["genericParameters"]!.AsArray();
                    expectedPath = PathOf(changed, arity); arity.Add(Node(new { Name = "T", GenericParameterPosition = 0 }));
                    break;
                case "equals-flags":
                case "hash-flags":
                case "inequality-flags":
                    var equalityMethod = changed["rows"]![0]!["methods"]!.AsArray().First(m => m!["Name"]!.GetValue<string>() == (name == "equals-flags" ? "Equals" : name == "hash-flags" ? "GetHashCode" : "op_Inequality"))!;
                    expectedPath = PathOf(changed, equalityMethod) + ".Attributes"; equalityMethod["Attributes"] = equalityMethod["Attributes"]!.GetValue<int>() ^ 64;
                    break;
                case "converter-base-type":
                    var converterBase = changed["rows"]![1]!["baseType"]!;
                    expectedPath = PathOf(changed, converterBase) + ".name"; converterBase["name"] = "System.Object";
                    break;
                case "converter-canconvertto-flags":
                    var canConvert = changed["rows"]![1]!["methods"]!.AsArray().Single(m => m!["Name"]!.GetValue<string>() == "CanConvertTo")!;
                    expectedPath = PathOf(changed, canConvert) + ".Attributes"; canConvert["Attributes"] = canConvert["Attributes"]!.GetValue<int>() ^ 64;
                    break;
                case "converter-destination-type-identity":
                    var descriptorParameter = changed["rows"]![1]!["methods"]!.AsArray().Single(m => m!["Name"]!.GetValue<string>() == "CanConvertTo")!["parameters"]![1]!["type"]!;
                    expectedPath = PathOf(changed, descriptorParameter) + ".name"; descriptorParameter["name"] = "System.ComponentModel.Design.Serialization.InstanceDescriptor";
                    break;
                case "interface-mapping":
                    var body = changed["rows"]!.AsArray().First(r => r!["interfaceMappings"]!.AsArray().Count > 0)!["interfaceMappings"]![0]!["body"]!;
                    expectedPath = PathOf(changed, body) + ".name"; body["name"] = "MUTATED";
                    break;
                case "missing-row": changed["rows"]!.AsArray().RemoveAt(0); break;
                case "duplicate-row": changed["rows"]!.AsArray().Add(changed["rows"]![0]!.DeepClone()); break;
                case "assembly-version":
                    var declared = changed["declaredAssembly"]!.DeepClone(); var replacement = declared.DeepClone(); replacement["version"] = "9.9.9.9";
                    RewriteOwner(changed["rows"]!, declared, replacement); changed["declaredAssembly"] = replacement;
                    break;
                case "null-interface":
                    var interfaces = changed["rows"]!.AsArray().First(r => r!["interfaces"]!.AsArray().Count > 0)!["interfaces"]!;
                    expectedPath = PathOf(changed, interfaces) + "[0]"; interfaces[0] = null;
                    break;
                case "reference-version":
                    var reference = FindReference(changed) ?? throw new InvalidDataException("No raw AssemblyRef signature identity found.");
                    expectedPath = PathOf(changed, reference) + ".version"; reference["version"] = "9.9.9.9";
                    break;
                case "struct-readonly-attribute":
                    var typeAttributes = changed["rows"]![0]!["attributes"]!.AsArray();
                    expectedPath = PathOf(changed, typeAttributes);
                    typeAttributes.Add(Node(new { type = new { kind = "named", name = "System.Runtime.CompilerServices.IsReadOnlyAttribute" }, signature = "Void .ctor()", constructor = Array.Empty<object>(), named = Array.Empty<object>() }));
                    break;
                case "struct-layout-flags":
                    var structure = changed["rows"]![0]!;
                    expectedPath = PathOf(changed, structure) + ".Attributes"; structure["Attributes"] = structure["Attributes"]!.GetValue<int>() ^ 8;
                    break;
                case "operator-flags":
                    var op = changed["rows"]![0]!["methods"]!.AsArray().Single(m => m!["Name"]!.GetValue<string>() == "op_Equality")!;
                    expectedPath = PathOf(changed, op) + ".Attributes"; op["Attributes"] = op["Attributes"]!.GetValue<int>() ^ 16;
                    break;
                case "constructor-parameter-name":
                case "constructor-parameter-flags":
                    var ctorParameter = changed["rows"]![0]!["constructors"]!.AsArray().Single(m => m!["parameters"]!.AsArray().Count == 2)!["parameters"]![1]!;
                    if (name == "constructor-parameter-name") { expectedPath = PathOf(changed, ctorParameter) + ".Name"; ctorParameter["Name"] = "MUTATED"; }
                    else { expectedPath = PathOf(changed, ctorParameter) + ".Attributes"; ctorParameter["Attributes"] = ctorParameter["Attributes"]!.GetValue<int>() ^ 16; }
                    break;
                case "typeconverter-attribute":
                    var converterAttribute = changed["rows"]![0]!["attributes"]!.AsArray().Single(a => a!["type"]!["name"]!.GetValue<string>() == "System.ComponentModel.TypeConverterAttribute")!["constructor"]![0]!;
                    expectedPath = PathOf(changed, converterAttribute) + ".value"; converterAttribute["value"] = "MUTATED";
                    break;
                case "converter-override-flags":
                case "converter-parameter-name":
                case "converter-parameter-flags":
                    var conversion = changed["rows"]![1]!["methods"]!.AsArray().Single(m => m!["Name"]!.GetValue<string>() == "ConvertTo")!;
                    if (name == "converter-override-flags") { expectedPath = PathOf(changed, conversion) + ".Attributes"; conversion["Attributes"] = conversion["Attributes"]!.GetValue<int>() ^ 64; }
                    else
                    {
                        var conversionParameter = conversion["parameters"]![3]!;
                        if (name == "converter-parameter-name") { expectedPath = PathOf(changed, conversionParameter) + ".Name"; conversionParameter["Name"] = "MUTATED"; }
                        else { expectedPath = PathOf(changed, conversionParameter) + ".Attributes"; conversionParameter["Attributes"] = conversionParameter["Attributes"]!.GetValue<int>() ^ 16; }
                    }
                    break;
                case "return-readonly-modifier":
                    var modifiers = changed["rows"]![0]!["methods"]!.AsArray().Single(m => m!["Name"]!.GetValue<string>() == "get_CacheBeforeViewport")!["returns"]!["requiredModifiers"]!.AsArray();
                    expectedPath = PathOf(changed, modifiers);
                    modifiers.Add(Node(new { kind = "named", name = "System.Runtime.CompilerServices.IsReadOnlyAttribute" }));
                    break;
            }
            var probeDifferences = new List<object>(); Diff(selected, changed, "$", probeDifferences);
            var probes = Node(probeDifferences).AsArray();
            if (expectedPath is not null && (probes.Count != 1 || probes[0]!["path"]!.GetValue<string>() != expectedPath)) throw new InvalidDataException(name + ": must fail at the sole exact intended mutation path.");
            if (name == "assembly-version")
            {
                // All repeated owner identities must change coherently, and only their version leaves may differ.
                foreach (var probe in probes)
                {
                    var path = probe!["path"]!.GetValue<string>();
                    if (!path.EndsWith(".version", StringComparison.Ordinal) || probe["expected"]!.GetValue<string>() != baseline["declaredAssembly"]!["version"]!.GetValue<string>() || probe["actual"]!.GetValue<string>() != "9.9.9.9") throw new InvalidDataException("Owner-version mutation changed an unrelated path.");
                }
                if (probes.Count == 0 || !probes.Any(p => p!["path"]!.GetValue<string>() == "$.declaredAssembly.version")) throw new InvalidDataException("Owner-version mutation omitted declared version.");
            }
            var output = Path.Combine(destination, name + ".json"); File.WriteAllText(output, changed.ToJsonString(Json));
            int result;
            try { result = Compare(["--compare", selectedFile, output]); }
            catch (InvalidDataException e)
            {
                if (name is not ("missing-row" or "duplicate-row") || e.Message != "Output requires the exact authoritative profile unique scoped type identities.") throw;
                result = 2;
            }
            if (result == 0) throw new InvalidDataException("Mutation escaped: " + name);
            receipts.Add(new { fixture = name, baseline = name == "reference-version" && syntheticReference ? "labelled comparator-selftest-only synthetic raw AssemblyRef; NOT canonical" : "canonical", result = "EXPECTED_REJECTION_PASS", soleExpectedMutationPath = expectedPath, mutationPaths = probes.Select(p => p!["path"]!.GetValue<string>()).ToArray(), rejection = result == 2 ? "exact profile row uniqueness/count guard" : "metadata differences" });
            Console.WriteLine(name + ": exact intended mutation/rejection PASS");
        }
        var source = baseline.DeepClone();
        var declaredOwner = source["declaredAssembly"]!.DeepClone();
        var sourceOwner = declaredOwner.DeepClone(); sourceOwner["name"] = "SourceContractProbe";
        RewriteOwner(source["rows"]!, declaredOwner, sourceOwner); source["declaredAssembly"] = sourceOwner;
        var sourceFile = Path.Combine(destination, "source-owner.json"); File.WriteAllText(sourceFile, source.ToJsonString(Json));
        if (Compare(["--compare-source", file, sourceFile]) == 0 || Compare(["--compare", file, sourceFile]) == 0) throw new InvalidDataException("Foreign source owner rejection failed.");
        Console.WriteLine("source-owner: both modes have NO exemption and reject PASS");
        foreach (var fixture in new[] { "assembly-version", "reference-version" })
        {
            if (Compare(["--compare-source", fixture == "reference-version" ? referenceFile : file, Path.Combine(destination, fixture + ".json")]) == 0) throw new InvalidDataException("Source exemption hid " + fixture);
            Console.WriteLine(fixture + ": same-name source expected rejection PASS");
        }
        File.WriteAllText(Path.Combine(destination, "control-receipt.json"), Node(new { profile = Profile, result = "PASS", negativeControlCount = receipts.Count, controls = receipts, sourceOwnerBoundary = "Both modes reject foreign owner identities; no owner exemptions. Same-name owner version and raw AssemblyRef version mutations reject in both modes." }).ToJsonString(Json));
        return 0;
    }
    static JsonNode? FindReference(JsonNode node)
    {
        if (node is JsonObject obj)
        {
            if (obj["referenceAssembly"] is JsonNode reference) return reference;
            foreach (var pair in obj) if (pair.Value is not null && FindReference(pair.Value) is JsonNode found) return found;
        }
        else if (node is JsonArray array) foreach (var value in array) if (value is not null && FindReference(value) is JsonNode found) return found;
        return null;
    }
    static int VerifyPreparation(string destination)
    {
        destination = Path.GetFullPath(destination);
        if (Directory.Exists(destination) || File.Exists(destination)) throw new InvalidDataException("Preparation destination must not exist.");
        Directory.CreateDirectory(destination);
        var originalEngine = File.ReadAllText("validation/XamlXmlWriterMetadata/Program.cs");
        var ownEngine = File.ReadAllText("validation/VirtualizationCacheLengthMetadataV264/Program.cs");
        string Section(string source, string start, string? end)
        {
            int begin = source.IndexOf(start, StringComparison.Ordinal);
            int finish = end is null ? source.Length : source.IndexOf(end, begin + start.Length, StringComparison.Ordinal);
            if (begin < 0 || finish < begin) throw new InvalidDataException("Engine boundary missing.");
            return source[begin..finish];
        }
        string SectionHash(string section) => Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(section)));
        var preservation = new List<object>();
        foreach (var (label, start, end) in new (string, string, string?)[] { ("serialization", "    static object Row(", "    static void Validate("), ("normalization-and-diff", "    static void Normalize(", "    static string PathOf("), ("pe-signatures-and-interface-mapping", "\n// Reads ECMA-335", null) })
        {
            var original = Section(originalEngine, start, end);
            var own = Section(ownEngine, start, end);
            if (original != own) throw new InvalidDataException("Strong engine section changed: " + label);
            preservation.Add(new { label, sourceSha256 = SectionHash(original), cloneSha256 = SectionHash(own), byteIdentical = true });
        }
        File.WriteAllText(Path.Combine(destination, "engine-preservation.json"), Node(new { original = "validation/XamlXmlWriterMetadata/Program.cs", clone = "validation/VirtualizationCacheLengthMetadataV264/Program.cs", sections = preservation, intentionalChanges = "Immutable two-type VirtualizationCacheLength scope, pinned canonical PE/JSON, no owner exemptions, scope-specific controls, preparation runner." }).ToJsonString(Json));
        var invocations = new List<object>();
        int Invoke(string label, params string[] arguments)
        {
            var start = new System.Diagnostics.ProcessStartInfo("/workspace/toolchains/dotnet/dotnet") { RedirectStandardOutput = true, RedirectStandardError = true };
            start.ArgumentList.Add(typeof(Gate).Assembly.Location);
            foreach (var argument in arguments) start.ArgumentList.Add(argument);
            start.Environment["DOTNET_PROCESSOR_COUNT"] = "2";
            using var process = System.Diagnostics.Process.Start(start)!;
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            process.WaitForExit();
            File.WriteAllText(Path.Combine(destination, label + ".stdout"), stdout.GetAwaiter().GetResult());
            File.WriteAllText(Path.Combine(destination, label + ".stderr"), stderr.GetAwaiter().GetResult());
            invocations.Add(new { label, arguments, exitCode = process.ExitCode });
            return process.ExitCode;
        }
        if (Invoke("canonical-1") != 0 || Invoke("canonical-2") != 0) throw new InvalidDataException("Canonical extraction failed.");
        var first = Path.Combine(destination, "canonical-1.stdout");
        var second = Path.Combine(destination, "canonical-2.stdout");
        if (Hash(first) != CanonicalJsonHash || Hash(second) != CanonicalJsonHash) throw new InvalidDataException("Canonical twice must match the pinned hash exactly.");
        if (Invoke("self-compare", "--compare", first, second) != 0 || Invoke("self-source-compare", "--compare-source", first, second) != 0) throw new InvalidDataException("Self comparison failed.");
        var controls = Path.Combine(destination, "controls");
        if (Invoke("negative-controls", "--negative-fixtures", first, controls) != 0) throw new InvalidDataException("Control generation failed.");
        var receipt = JsonNode.Parse(File.ReadAllText(Path.Combine(controls, "control-receipt.json")))!;
        foreach (var control in receipt["controls"]!.AsArray())
        {
            var name = control!["fixture"]!.GetValue<string>();
            foreach (var mode in new[] { "--compare", "--compare-source" })
                if (Invoke(name + mode, mode, first, Path.Combine(controls, name + ".json")) == 0) throw new InvalidDataException("Independent control escaped: " + name + mode);
        }
        foreach (var mode in new[] { "--compare", "--compare-source" })
            if (Invoke("foreign-owner" + mode, mode, first, Path.Combine(controls, "source-owner.json")) == 0) throw new InvalidDataException("Foreign owner escaped.");
        string[][] unsupported = [["--types", "System.Windows.Controls.VirtualizationCacheLength"], ["--scope", "all"], ["--profile", "xml-writer"], ["--profile", "all"], ["--profile", "virtualization-cache-length", "--types", "System.Windows.Controls.VirtualizationCacheLength"]];
        for (var i = 0; i < unsupported.Length; i++) if (Invoke("unsupported-" + i, unsupported[i]) != 2) throw new InvalidDataException("Unsupported argument escaped.");
        if (Invoke("unpinned-expected", "--compare", Path.Combine(controls, "constructor-parameter-name.json"), second) != 2) throw new InvalidDataException("Unpinned expected metadata escaped.");
        File.WriteAllText(Path.Combine(destination, "reproduction-receipt.json"), Node(new { result = "PASS", canonicalJsonSha256 = Hash(first), canonicalTwiceByteIdentical = true, scopeSha256 = ScopeHash, typeCount = Inventory.Length, memberRows = Inventory.Sum(t => t.Rows), negativeControlCount = receipt["negativeControlCount"]!.GetValue<int>(), controlsIndependentlyReinvokedInBothModes = true, ownerExemptions = false, unsupportedArgumentCount = unsupported.Length, expectedHashPinControl = "PASS", invocations, limitation = "Metadata helper preparation only. No product builds/tests, actual extraction or behavioral parity claim." }).ToJsonString(Json));
        Console.WriteLine("Preparation PASS: canonical twice, all controls in both modes, owner rejection, immutable scope and expected pin.");
        return 0;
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
        string name; EntityHandle parent; MethodSignature<JsonNode> signature;
        if (handle.Kind == HandleKind.MethodDefinition)
        {
            var method = reader.GetMethodDefinition((MethodDefinitionHandle)handle);
            name = reader.GetString(method.Name); parent = method.GetDeclaringType();
            signature = method.DecodeSignature(decoder, new GenericContext(owner, name));
        }
        else if (handle.Kind == HandleKind.MemberReference)
        {
            var member = reader.GetMemberReference((MemberReferenceHandle)handle);
            name = reader.GetString(member.Name); parent = member.Parent;
            signature = member.DecodeMethodSignature(decoder, new GenericContext(owner, name));
        }
        else throw new InvalidDataException("Unexpected MethodImpl method kind " + handle.Kind);
        return new { name, declaringType = decoder.FromHandle(parent, new GenericContext(owner, name)), signature = new { header = signature.Header.RawValue, signature.GenericParameterCount, signature.RequiredParameterCount, returns = signature.ReturnType, parameters = signature.ParameterTypes.ToArray() } };
    }
}
internal sealed record GenericContext(Type Type, string MethodName);
internal sealed class SignatureProvider(MetadataReader reader, Assembly assembly, bool preserveReference = false) : ISignatureTypeProvider<JsonNode, GenericContext>
{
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
    public JsonNode GetGenericMethodParameter(GenericContext context, int index) => Gate.Node(new { kind = "genericParameter", position = index, owner = new { kind = "method", type = Gate.Named(context.Type), name = context.MethodName } });
    public JsonNode GetGenericTypeParameter(GenericContext context, int index) => Gate.TypeId(context.Type.GetGenericArguments()[index]);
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
