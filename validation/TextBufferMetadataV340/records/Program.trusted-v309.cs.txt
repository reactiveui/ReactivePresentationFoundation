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
    internal const string WriterScopeHash = "117ea2b9cd4c5d82fc6912cf8855773435f02d8484059c38f17f358717641c8c";
    internal const string CanonicalPeHash = "bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5";
    // Root must extract the canonical JSON, inspect it, pin its SHA256, and rebuild.
    internal const string CanonicalJsonHash = "e4c9422c1d2022f9e11b6dc60cfc85452b6eb222167f4584475e061e3c229271";
    const string MappingEngineVersion = "v315-declaring-type-context";
    const string TrustedEngineFileHash = "84b677319a925279571eef27c32618efa7fad462e8bd2fe176d47419648d63e2";
    const string BeforeRepairFileHash = "d6ac24080ac0864a9560e19659f4c596b241fb52364b5c035ceb52f577ff5e01";
    const string MappingEngineHash = "a176dd4a5277dd9887d450e4f0ef2549d6feae2bb6959b295bb351dad6d0f019";
    const string MappingPatchHash = "f71e066a52e823ad661016a038fb2454651f9f8d4ae64f04099ea61e58f6eecf";
    const string Profile = "int32-collection";
    const string ScopeHash = WriterScopeHash;
    const string Owner = "PresentationCore";
    static readonly (string Type, int Rows)[] Inventory = [("System.Windows.Media.Int32Collection", 27), ("System.Windows.Media.Int32Collection+Enumerator", 4)];
    static readonly string[] ControlNames = [
        "parameter-Add-value", "parameter-Contains-value", "parameter-IndexOf-value", "parameter-Remove-value", "parameter-Insert-value", "parameter-CopyTo-index",
        "parameter-CloneCore-source", "parameter-CloneCurrentValueCore-source", "parameter-GetAsFrozenCore-source", "parameter-GetCurrentValueAsFrozenCore-source",
        "type-arity", "parent-type-flags", "parent-base-type", "typeconverter-attribute", "valueserializer-attribute", "constructor-parameter-name", "constructor-parameter-flags", "constructor-flags",
        "method-Add-flags", "method-CloneCore-flags", "method-GetEnumerator-flags", "method-Parse-flags", "method-return-type", "method-parameter-type", "method-parameter-flags", "method-return-modifier",
        "getter-Count-flags", "getter-Item-flags", "setter-Item-flags", "property-index-name", "property-index-type", "property-setter",
        "nested-type-flags", "nested-base-type", "nested-arity", "nested-interface-identity", "nested-null-interface", "nested-interface-mapping", "nested-explicit-method-flags",
        "nested-MoveNext-flags", "nested-Reset-flags", "nested-current-getter-flags", "nested-current-property-type",
        "parent-interface-identity", "parent-null-interface", "parent-interface-mapping", "parent-explicit-method-flags", "raw-method-header", "raw-return-type", "raw-parameter-type", "raw-attribute-constructor", "raw-nested-return-type",
        "reference-name", "reference-version", "reference-culture", "reference-public-key-token", "reference-flags", "reference-content-type", "reference-type-name",
        "missing-row", "duplicate-row", "missing-member", "duplicate-member", "missing-nested-member", "duplicate-nested-member", "assembly-version", "assembly-token", "assembly-culture", "assembly-flags",
        "generic-ICollection-argument", "generic-IEnumerable-argument", "generic-IEnumerator-argument",
        "raw-generic-ICollection-argument", "raw-generic-IEnumerable-argument", "raw-generic-IEnumerator-argument",
        "mapping-ICollection-argument", "mapping-IEnumerable-argument", "mapping-IEnumerator-argument",
        "mapping-declaring-definition", "mapping-declaring-owner-version", "raw-mapping-declaring-argument", "raw-mapping-return-argument",
        "raw-mapping-reference-name", "raw-mapping-reference-version", "raw-mapping-reference-culture", "raw-mapping-reference-public-key-token", "raw-mapping-reference-flags", "raw-mapping-reference-content-type", "raw-mapping-reference-type-name"
    ];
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
            var scope = "validation/Int32CollectionMetadataV309/profiles/int32-collection.scope.json";
            var copied = "validation/Int32CollectionMetadataV309/records/profiles/int32-collection.scope.json";
            if (Hash(scope) != ScopeHash || Hash(copied) != ScopeHash) throw new InvalidDataException("Authoritative/copied scope SHA256 mismatch.");
            var definition = JsonNode.Parse(File.ReadAllText(scope))!;
            Names = definition["types"]!.AsArray().Select(n => n!["type"]!.GetValue<string>()).ToArray();
            if (!Names.SequenceEqual(Inventory.Select(t => t.Type)) || Names.Distinct(StringComparer.Ordinal).Count() != Inventory.Length || !definition["types"]!.AsArray().Select(n => n!["rows"]!.GetValue<int>()).SequenceEqual(Inventory.Select(t => t.Rows)) || definition["owner"]!.GetValue<string>() != Owner || definition["profile"]!.GetValue<string>() != Profile || definition["typeCount"]!.GetValue<int>() != Inventory.Length || definition["rowCount"]!.GetValue<int>() != Inventory.Sum(t => t.Rows)) throw new InvalidDataException("Scope must match the exact immutable profile inventory.");
            if (args.Length == 2 && args[0] == "--verify-preparation") return VerifyPreparation(args[1]);
            if (args.Length > 0 && args[0] is "--compare" or "--compare-source") { if (args.Length != 3) throw new InvalidDataException("Compare requires exactly canonical and candidate JSON paths."); return Compare(args); }
            if (args.Length > 0 && args[0] == "--negative-fixtures") { if (args.Length != 3) throw new InvalidDataException("Negative fixtures require exactly canonical JSON and destination paths."); return NegativeFixtures(args[1], args[2]); }
            if (args.Length > 1 || (args.Length == 1 && args[0].StartsWith("--", StringComparison.Ordinal))) throw new InvalidDataException("Extract accepts at most one candidate DLL path after the immutable profile.");
            var desktop = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
            var core = "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
            var file = args.Length == 0 ? Path.GetFullPath("validation/ApiBaselineV134/capture/references/PresentationCore.dll") : Path.GetFullPath(args[0]);
            if (args.Length == 0 && Hash(file) != CanonicalPeHash) throw new InvalidDataException("Canonical PresentationCore PE SHA256 mismatch.");
            var paths = Directory.GetFiles(Path.GetDirectoryName(file)!, "*.dll").Concat(Directory.GetFiles(core, "*.dll")).Concat(Directory.GetFiles(desktop, "*.dll")).GroupBy(Path.GetFileName).Select(group => group.First());
            using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
            Context = context;
            var assembly = context.LoadFromAssemblyPath(file);
            using var pe = new PEReader(File.OpenRead(file), PEStreamOptions.PrefetchMetadata);
            var reader = pe.GetMetadataReader();
            var mappings = new MappingReader(reader, assembly);
            var output = Node(new { format = "canonical-int32-collection-metadata-v309", profile = Profile, file, sha256 = Hash(file), scopeSha256 = ScopeHash, declaredAssembly = AssemblyId(assembly.GetName()), rows = Names.Select(n => Row(assembly.GetType(n, true)!, mappings)).ToArray(), scope = $"Exactly {Inventory.Length} scoped Int32Collection/nested Enumerator types, {Inventory.Sum(t => t.Rows)} declared public/protected member rows plus explicit interface contracts; PE metadata tables only, no IL/body inspection or Microsoft code execution." });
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
        if (document["format"]?.GetValue<string>() != "canonical-int32-collection-metadata-v309" || document["scopeSha256"]?.GetValue<string>() != ScopeHash || document["profile"]?.GetValue<string>() != Profile) throw new InvalidDataException("Wrong format or scope provenance.");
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
    static string Mutate(JsonNode changed, string name)
    {
        JsonNode Row(int index) => changed["rows"]![index]!;
        JsonNode Method(int row, string method) => Row(row)["methods"]!.AsArray().Single(m => m!["Name"]!.GetValue<string>() == method)!;
        JsonNode Property(int row, string property) => Row(row)["properties"]!.AsArray().Single(p => p!["Name"]!.GetValue<string>() == property)!;
        JsonNode Ctor() => Row(0)["constructors"]!.AsArray().Single(c => c!["parameters"]!.AsArray().Count == 1 && c["parameters"]![0]!["Name"]!.GetValue<string>() == "capacity")!;
        JsonNode RawMethod(string method) => Row(0)["metadataSignatures"]!["methods"]!.AsArray().Single(m => m!["name"]!.GetValue<string>() == method)!["signature"]!;
        string Change(JsonNode target, string key, object value)
        {
            var path = PathOf(changed, target) + "." + key;
            target[key] = Node(value);
            return path;
        }
        string Flags(JsonNode target, int bit) => Change(target, "Attributes", target["Attributes"]!.GetValue<int>() ^ bit);
        string Arity(int row)
        {
            var parameters = Row(row)["genericParameters"]!.AsArray(); var path = PathOf(changed, parameters);
            parameters.Add(Node(new { Name = "T", GenericParameterPosition = 0 })); return path;
        }
        string NullInterface(int row)
        {
            var interfaces = Row(row)["interfaces"]!.AsArray(); var path = PathOf(changed, interfaces) + "[0]";
            interfaces[0] = null; return path;
        }
        if (name.StartsWith("generic-", StringComparison.Ordinal) || name.StartsWith("raw-generic-", StringComparison.Ordinal) || (name.StartsWith("mapping-I", StringComparison.Ordinal) && name.EndsWith("-argument", StringComparison.Ordinal)))
        {
            var contract = name.Split('-')[^2];
            var row = contract == "IEnumerator" ? 1 : 0;
            var target = name.StartsWith("mapping-", StringComparison.Ordinal)
                ? GenericMapping(changed, contract)["declaration"]!["declaringType"]!
                : GenericInterface(changed, row, contract, name.StartsWith("raw-", StringComparison.Ordinal));
            return Change(target["arguments"]![0]!, "name", "System.Int64");
        }
        if (name.StartsWith("raw-mapping-reference-", StringComparison.Ordinal))
        {
            var definition = GenericMapping(changed, "IEnumerable")["metadataDeclaration"]!["declaringType"]!["definition"]!;
            var reference = definition["referenceAssembly"] ?? throw new InvalidDataException("Raw generic declaration must retain genuine AssemblyRef identity.");
            return name switch
            {
                "raw-mapping-reference-name" => Change(reference, "name", "MUTATED.Dependency"),
                "raw-mapping-reference-version" => Change(reference, "version", "9.9.9.9"),
                "raw-mapping-reference-culture" => Change(reference, "culture", "fr-FR"),
                "raw-mapping-reference-public-key-token" => Change(reference, "publicKeyToken", "0011223344556677"),
                "raw-mapping-reference-flags" => Change(reference, "flags", reference["flags"]!.GetValue<int>() ^ 256),
                "raw-mapping-reference-content-type" => Change(reference, "contentType", reference["contentType"]!.GetValue<int>() ^ 1),
                "raw-mapping-reference-type-name" => Change(definition, "referenceName", "MUTATED.GenericInterface`1"),
                _ => throw new InvalidDataException("Unknown raw mapping identity control.")
            };
        }
        if (name.StartsWith("parameter-", StringComparison.Ordinal))
        {
            var pieces = name.Split('-');
            int position = pieces[1] is "Insert" or "CopyTo" ? 1 : 0;
            var parameter = Method(0, pieces[1])["parameters"]![position]!;
            if (parameter["Name"]!.GetValue<string>() != pieces[2]) throw new InvalidDataException("Canonical parameter name differs from the explicit reversion contract: " + name);
            return Change(parameter, "Name", pieces[2] == "source" ? "sourceFreezable" : pieces[2] == "index" ? "arrayIndex" : "item");
        }
        if (name.StartsWith("method-", StringComparison.Ordinal) && name.EndsWith("-flags", StringComparison.Ordinal) && name != "method-parameter-flags")
            return Flags(Method(0, name[7..^6]), 64);
        if (name.StartsWith("reference-", StringComparison.Ordinal))
        {
            var reference = FindReference(changed) ?? throw new InvalidDataException("Canonical Int32Collection metadata must contain genuine raw AssemblyRef signatures.");
            return name switch {
                "reference-name" => Change(reference, "name", "MUTATED.Dependency"),
                "reference-version" => Change(reference, "version", "9.9.9.9"),
                "reference-culture" => Change(reference, "culture", "fr-FR"),
                "reference-public-key-token" => Change(reference, "publicKeyToken", "0011223344556677"),
                "reference-flags" => Change(reference, "flags", reference["flags"]!.GetValue<int>() ^ 256),
                "reference-content-type" => Change(reference, "contentType", reference["contentType"]!.GetValue<int>() ^ 1),
                "reference-type-name" => Change(reference.Parent!, "referenceName", "MUTATED.ExternalType"),
                _ => throw new InvalidDataException("Unknown raw reference control.")
            };
        }
        if (name.StartsWith("assembly-", StringComparison.Ordinal))
        {
            var declared = changed["declaredAssembly"]!.DeepClone(); var replacement = declared.DeepClone();
            switch (name)
            {
                case "assembly-version": replacement["version"] = "9.9.9.9"; break;
                case "assembly-token": replacement["publicKeyToken"] = "0011223344556677"; break;
                case "assembly-culture": replacement["culture"] = "fr-FR"; break;
                case "assembly-flags": replacement["flags"] = declared["flags"]!.GetValue<int>() ^ 256; break;
                default: throw new InvalidDataException("Unknown coherent owner control.");
            }
            RewriteOwner(changed["rows"]!, declared, replacement); changed["declaredAssembly"] = replacement; return "";
        }
        switch (name)
        {
            case "mapping-declaring-definition": return Change(GenericMapping(changed, "IEnumerable")["declaration"]!["declaringType"]!["definition"]!, "name", "System.Collections.Generic.IEnumerator`1");
            case "mapping-declaring-owner-version": return Change(GenericMapping(changed, "IEnumerable")["declaration"]!["declaringType"]!["definition"]!["assembly"]!, "version", "9.9.9.9");
            case "raw-mapping-declaring-argument": return Change(GenericMapping(changed, "IEnumerable")["metadataDeclaration"]!["declaringType"]!["arguments"]![0]!, "name", "System.Int64");
            case "raw-mapping-return-argument": return Change(GenericMapping(changed, "IEnumerable")["metadataDeclaration"]!["signature"]!["returns"]!["arguments"]![0]!, "name", "System.Int64");
            case "type-arity": return Arity(0);
            case "parent-type-flags": return Flags(Row(0), 256);
            case "parent-base-type": return Change(Row(0)["baseType"]!, "name", "System.Object");
            case "typeconverter-attribute": return Change(Row(0)["attributes"]!.AsArray().Single(a => a!["type"]!["name"]!.GetValue<string>() == "System.ComponentModel.TypeConverterAttribute")!["constructor"]![0]!, "value", "MUTATED");
            case "valueserializer-attribute": return Change(Row(0)["attributes"]!.AsArray().Single(a => a!["type"]!["name"]!.GetValue<string>() == "System.Windows.Markup.ValueSerializerAttribute")!["constructor"]![0]!, "value", "MUTATED");
            case "constructor-parameter-name": return Change(Ctor()["parameters"]![0]!, "Name", "MUTATED");
            case "constructor-parameter-flags": return Flags(Ctor()["parameters"]![0]!, 16);
            case "constructor-flags": return Flags(Ctor(), 16);
            case "method-return-type": return Change(Method(0, "Clone")["returns"]!["type"]!, "name", "System.Object");
            case "method-parameter-type": return Change(Method(0, "Add")["parameters"]![0]!["type"]!, "name", "System.Int64");
            case "method-parameter-flags": return Flags(Method(0, "Add")["parameters"]![0]!, 16);
            case "method-return-modifier":
                var modifiers = Method(0, "Clone")["returns"]!["requiredModifiers"]!.AsArray(); var modifiersPath = PathOf(changed, modifiers); modifiers.Add(Node(new { kind = "named", name = "System.Runtime.CompilerServices.IsReadOnlyAttribute" })); return modifiersPath;
            case "getter-Count-flags": return Flags(Property(0, "Count")["getter"]!["method"]!, 32);
            case "getter-Item-flags": return Flags(Property(0, "Item")["getter"]!["method"]!, 32);
            case "setter-Item-flags": return Flags(Property(0, "Item")["setter"]!["method"]!, 32);
            case "property-index-name": return Change(Property(0, "Item")["indexParameters"]![0]!, "Name", "MUTATED");
            case "property-index-type": return Change(Property(0, "Item")["indexParameters"]![0]!["type"]!, "name", "System.Int64");
            case "property-setter":
                var property = Property(0, "Item"); var setterPath = PathOf(changed, property) + ".setter"; property["setter"] = null; return setterPath;
            case "nested-type-flags": return Flags(Row(1), 1);
            case "nested-base-type": return Change(Row(1)["baseType"]!, "name", "System.Object");
            case "nested-arity": return Arity(1);
            case "nested-interface-identity": return Change(Row(1)["interfaces"]!.AsArray().Single(i => i!["name"]?.GetValue<string>() == "System.IDisposable")!, "name", "System.ICloneable");
            case "nested-null-interface": return NullInterface(1);
            case "nested-interface-mapping": return Change(Row(1)["interfaceMappings"]![0]!["body"]!, "name", "MUTATED");
            case "nested-explicit-method-flags": return Flags(Row(1)["explicitMethods"]![0]!, 64);
            case "nested-MoveNext-flags": return Flags(Method(1, "MoveNext"), 64);
            case "nested-Reset-flags": return Flags(Method(1, "Reset"), 64);
            case "nested-current-getter-flags": return Flags(Property(1, "Current")["getter"]!["method"]!, 32);
            case "nested-current-property-type": return Change(Property(1, "Current")["type"]!, "name", "System.Int64");
            case "parent-interface-identity": return Change(Row(0)["interfaces"]!.AsArray().Single(i => i!["name"]?.GetValue<string>() == "System.IFormattable")!, "name", "System.ICloneable");
            case "parent-null-interface": return NullInterface(0);
            case "parent-interface-mapping": return Change(Row(0)["interfaceMappings"]![0]!["body"]!, "name", "MUTATED");
            case "parent-explicit-method-flags": return Flags(Row(0)["explicitMethods"]![0]!, 64);
            case "raw-method-header": return Change(RawMethod("Add"), "header", RawMethod("Add")["header"]!.GetValue<int>() ^ 32);
            case "raw-return-type": return Change(RawMethod("Clone")["returns"]!, "name", "System.Object");
            case "raw-parameter-type": return Change(RawMethod("Add")["parameters"]![0]!, "name", "System.Int64");
            case "raw-attribute-constructor": return Change(Row(0)["metadataSignatures"]!["attributeConstructors"]![0]!, "name", "MUTATED");
            case "raw-nested-return-type": return Change(RawMethod("GetEnumerator")["returns"]!, "name", "System.Int32");
            case "missing-row": changed["rows"]!.AsArray().RemoveAt(0); return "";
            case "duplicate-row": changed["rows"]!.AsArray().Add(Row(0).DeepClone()); return "";
            case "missing-member": Row(0)["methods"]!.AsArray().RemoveAt(0); return "";
            case "duplicate-member": Row(0)["methods"]!.AsArray().Add(Method(0, "Add").DeepClone()); return "";
            case "missing-nested-member": Row(1)["methods"]!.AsArray().RemoveAt(0); return "";
            case "duplicate-nested-member": Row(1)["methods"]!.AsArray().Add(Method(1, "MoveNext").DeepClone()); return "";
            default: throw new InvalidDataException("Unimplemented control: " + name);
        }
    }
    static JsonNode GenericInterface(JsonNode document, int row, string contract, bool raw)
    {
        var target = document["rows"]![row]!;
        return (raw ? target["metadataSignatures"]!["interfaces"]! : target["interfaces"]!).AsArray()
            .Single(i => i?["definition"]?["name"]?.GetValue<string>() == "System.Collections.Generic." + contract + "`1")!;
    }
    static JsonNode GenericMapping(JsonNode document, string contract)
    {
        var row = contract == "IEnumerator" ? 1 : 0;
        var method = contract switch { "ICollection" => "get_IsReadOnly", "IEnumerable" => "GetEnumerator", "IEnumerator" => "get_Current", _ => throw new InvalidDataException("Unknown contract.") };
        return document["rows"]![row]!["interfaceMappings"]!.AsArray().Single(m =>
            m?["declaration"]?["declaringType"]?["definition"]?["name"]?.GetValue<string>() == "System.Collections.Generic." + contract + "`1" &&
            m?["declaration"]?["name"]?.GetValue<string>() == method)!;
    }
    static void ValidateMappingContexts(JsonNode document)
    {
        void Int32(JsonNode value)
        {
            if (value["kind"]?.GetValue<string>() != "named" || value["name"]?.GetValue<string>() != "System.Int32" || value["assembly"] is not JsonObject)
                throw new InvalidDataException("Closed generic context must retain the complete Int32 identity; no placeholder substitution.");
        }
        foreach (var contract in new[] { "ICollection", "IEnumerable", "IEnumerator" })
        {
            foreach (var raw in new[] { false, true })
            {
                var identity = GenericInterface(document, contract == "IEnumerator" ? 1 : 0, contract, raw);
                if (identity["arguments"]!.AsArray().Count != 1) throw new InvalidDataException("Wrong closed interface arity.");
                Int32(identity["arguments"]![0]!);
                if (raw && identity["definition"]?["referenceAssembly"] is not JsonObject) throw new InvalidDataException("Closed interface requires a genuine raw AssemblyRef.");
            }
            Int32(GenericMapping(document, contract)["declaration"]!["declaringType"]!["arguments"]![0]!);
        }
        var mapping = GenericMapping(document, "IEnumerable");
        if (mapping["kind"]?.GetValue<string>() != "MethodImpl") throw new InvalidDataException("Canonical generic IEnumerable mapping must exercise MemberRef decoding.");
        foreach (var key in new[] { "declaration", "metadataDeclaration" })
        {
            var declaration = mapping[key]!;
            var returns = declaration["signature"]!["returns"]!;
            if (returns["definition"]?["name"]?.GetValue<string>() != "System.Collections.Generic.IEnumerator`1") throw new InvalidDataException("Generic mapping return definition lost.");
            Int32(returns["arguments"]![0]!);
            if (!JsonNode.DeepEquals(declaration["declaringType"]!["arguments"]![0], returns["arguments"]![0])) throw new InvalidDataException("MemberRef !0 did not bind to its declaring interface argument.");
            if (key == "metadataDeclaration" && (declaration["declaringType"]!["definition"]?["referenceAssembly"] is not JsonObject || returns["definition"]?["referenceAssembly"] is not JsonObject))
                throw new InvalidDataException("Raw MemberRef declaring/return generic definitions lost AssemblyRef identity.");
        }
    }
    static int NegativeFixtures(string file, string destination)
    {
        if (Hash(file) != CanonicalJsonHash) throw new InvalidDataException("Controls require the pinned canonical 10.0.13 JSON.");
        if (Directory.Exists(destination) || File.Exists(destination)) throw new InvalidDataException("Control destination must not exist.");
        Directory.CreateDirectory(destination);
        var baseline = JsonNode.Parse(File.ReadAllText(file))!;
        Validate(baseline);
        ValidateMappingContexts(baseline);
        if (baseline["declaredAssembly"]!["name"]!.GetValue<string>() != Owner || FindReference(baseline) is null) throw new InvalidDataException("Pinned canonical metadata requires the PresentationCore owner and genuine raw AssemblyRef identities.");
        var receipts = new List<object>();
        foreach (var name in ControlNames)
        {
            var changed = baseline.DeepClone();
            var expectedPath = Mutate(changed, name);
            var probeDifferences = new List<object>(); Diff(baseline, changed, "$", probeDifferences);
            var probes = Node(probeDifferences).AsArray();
            if (expectedPath.Length > 0 && (probes.Count != 1 || probes[0]!["path"]!.GetValue<string>() != expectedPath)) throw new InvalidDataException(name + ": must fail at the sole exact intended mutation path.");
            if (name.StartsWith("assembly-", StringComparison.Ordinal))
            {
                var key = name switch { "assembly-version" => "version", "assembly-token" => "publicKeyToken", "assembly-culture" => "culture", "assembly-flags" => "flags", _ => throw new InvalidDataException("Unknown owner control.") };
                foreach (var probe in probes)
                {
                    var path = probe!["path"]!.GetValue<string>();
                    if (!path.EndsWith("." + key, StringComparison.Ordinal) || !JsonNode.DeepEquals(probe["expected"], baseline["declaredAssembly"]![key]) || !JsonNode.DeepEquals(probe["actual"], changed["declaredAssembly"]![key])) throw new InvalidDataException("Coherent owner mutation changed an unrelated path.");
                }
                if (probes.Count == 0 || !probes.Any(p => p!["path"]!.GetValue<string>() == "$.declaredAssembly." + key)) throw new InvalidDataException("Coherent owner mutation omitted declared identity.");
            }
            var output = Path.Combine(destination, name + ".json"); File.WriteAllText(output, changed.ToJsonString(Json));
            foreach (var mode in new[] { "--compare", "--compare-source" })
            {
                var result = RejectControl(mode, file, output, name);
                receipts.Add(new { fixture = name, mode, baseline = "pinned canonical; genuine raw references only", result = "EXPECTED_REJECTION_PASS", soleExpectedMutationPath = expectedPath.Length == 0 ? null : expectedPath, mutationPaths = probes.Select(p => p!["path"]!.GetValue<string>()).ToArray(), exitCode = result });
            }
            Console.WriteLine(name + ": exact intended mutation and both-mode rejection PASS");
        }
        var source = baseline.DeepClone();
        var declaredOwner = source["declaredAssembly"]!.DeepClone();
        var sourceOwner = declaredOwner.DeepClone(); sourceOwner["name"] = "SourceContractProbe";
        RewriteOwner(source["rows"]!, declaredOwner, sourceOwner); source["declaredAssembly"] = sourceOwner;
        var sourceFile = Path.Combine(destination, "source-owner.json"); File.WriteAllText(sourceFile, source.ToJsonString(Json));
        if (Compare(["--compare-source", file, sourceFile]) != 1 || Compare(["--compare", file, sourceFile]) != 1) throw new InvalidDataException("Foreign source owner rejection failed.");
        File.WriteAllText(Path.Combine(destination, "control-receipt.json"), Node(new { profile = Profile, result = "PASS", negativeControlCount = ControlNames.Length, controlNames = ControlNames, controls = receipts, foreignOwnerFixture = "source-owner.json", sourceOwnerBoundary = "Both modes reject foreign owner identities; no owner exemptions. Same-name owner version and genuine raw AssemblyRef mutations reject in both modes." }).ToJsonString(Json));
        return 0;
    }
    static int RejectControl(string mode, string baseline, string candidate, string name)
    {
        try
        {
            var result = Compare([mode, baseline, candidate]);
            if (result != 1) throw new InvalidDataException("Mutation escaped: " + name + mode);
            return result;
        }
        catch (InvalidDataException e)
        {
            var expected = name is "missing-row" or "duplicate-row" ? "Output requires the exact authoritative profile unique scoped type identities." :
                name is "missing-member" or "duplicate-member" ? "Declared member row count differs from immutable profile inventory: System.Windows.Media.Int32Collection" :
                name is "missing-nested-member" or "duplicate-nested-member" ? "Declared member row count differs from immutable profile inventory: System.Windows.Media.Int32Collection+Enumerator" : null;
            if (expected is null || e.Message != expected) throw;
            return 2;
        }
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
        if (string.Equals(CanonicalJsonHash, "PENDING", StringComparison.Ordinal)) throw new InvalidDataException("HOLD: root must extract, inspect, pin canonical JSON SHA256 and rebuild before preparation verification.");
        destination = Path.GetFullPath(destination);
        if (Directory.Exists(destination) || File.Exists(destination)) throw new InvalidDataException("Preparation destination must not exist.");
        Directory.CreateDirectory(destination);
        var records = "validation/Int32CollectionMetadataV309/records/";
        var trustedSnapshot = records + "Program.trusted-v264.cs.txt";
        var beforeSnapshot = records + "Program.before-mapping-context-v315.cs.txt";
        var patchFile = records + "mapping-context-v315.patch.json";
        if (Hash(trustedSnapshot) != TrustedEngineFileHash || Hash("validation/VirtualizationCacheLengthMetadataV264/Program.cs") != TrustedEngineFileHash || Hash(beforeSnapshot) != BeforeRepairFileHash || Hash(patchFile) != MappingPatchHash)
            throw new InvalidDataException("Pinned engine source/snapshot or reviewed patch changed.");
        var originalEngine = File.ReadAllText("validation/VirtualizationCacheLengthMetadataV264/Program.cs");
        var beforeEngine = File.ReadAllText(beforeSnapshot);
        var ownEngine = File.ReadAllText("validation/Int32CollectionMetadataV309/Program.cs");
        string Section(string source, string start, string? end)
        {
            int begin = source.IndexOf(start, StringComparison.Ordinal);
            int finish = end is null ? source.Length : source.IndexOf(end, begin + start.Length, StringComparison.Ordinal);
            if (begin < 0 || finish < begin) throw new InvalidDataException("Engine boundary missing.");
            return source[begin..finish];
        }
        string SectionHash(string section) => Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(section)));
        var preservation = new List<object>();
        foreach (var (label, start, end) in new (string, string, string?)[] { ("serialization", "    static object Row(", "    static void Validate("), ("normalization-and-diff", "    static void Normalize(", "    static string PathOf(") })
        {
            var original = Section(originalEngine, start, end);
            var own = Section(ownEngine, start, end);
            if (original != own || original != Section(beforeEngine, start, end)) throw new InvalidDataException("Unchanged trusted engine section changed: " + label);
            preservation.Add(new { label, sourceSha256 = SectionHash(original), cloneSha256 = SectionHash(own), byteIdentical = true });
        }
        var oldMapping = Section(originalEngine, "\n// Reads ECMA-335", null);
        var newMapping = Section(ownEngine, "\n// Reads ECMA-335", null);
        var patch = JsonNode.Parse(File.ReadAllText(patchFile))!;
        if (oldMapping != Section(beforeEngine, "\n// Reads ECMA-335", null) || patch["engineVersion"]?.GetValue<string>() != MappingEngineVersion ||
            patch["oldSection"]?.GetValue<string>() != oldMapping || patch["newSection"]?.GetValue<string>() != newMapping || SectionHash(newMapping) != MappingEngineHash)
            throw new InvalidDataException("Mapping engine must equal the exact reviewed V315 context repair of the pinned V264 engine.");
        preservation.Add(new { label = "pe-signatures-and-interface-mapping", sourceSha256 = SectionHash(oldMapping), cloneSha256 = SectionHash(newMapping), byteIdentical = false });
        File.WriteAllText(Path.Combine(destination, "engine-preservation.json"), Node(new { original = "validation/VirtualizationCacheLengthMetadataV264/Program.cs", clone = "validation/Int32CollectionMetadataV309/Program.cs", engineVersion = MappingEngineVersion, trustedSourceSha256 = TrustedEngineFileHash, beforeRepairSourceSha256 = BeforeRepairFileHash, reviewedPatchSha256 = MappingPatchHash, sections = preservation, intentionalChanges = "Two trusted engine sections unchanged; exact pinned V315 declaring-type generic-context repair of the mapping engine. Immutable scope, no owner exemptions, expanded controls and preparation runner." }).ToJsonString(Json));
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
        if (Hash(first) != CanonicalJsonHash || Hash(second) != CanonicalJsonHash || !File.ReadAllBytes(first).SequenceEqual(File.ReadAllBytes(second))) throw new InvalidDataException("Canonical twice must match the pinned hash and exact bytes.");
        ValidateMappingContexts(JsonNode.Parse(File.ReadAllText(first))!);
        if (Invoke("self-compare", "--compare", first, second) != 0 || Invoke("self-source-compare", "--compare-source", first, second) != 0) throw new InvalidDataException("Self comparison failed.");
        var controls = Path.Combine(destination, "controls");
        if (Invoke("negative-controls", "--negative-fixtures", first, controls) != 0) throw new InvalidDataException("Control generation failed.");
        var receipt = JsonNode.Parse(File.ReadAllText(Path.Combine(controls, "control-receipt.json")))!;
        if (receipt["negativeControlCount"]!.GetValue<int>() != ControlNames.Length || !receipt["controlNames"]!.AsArray().Select(n => n!.GetValue<string>()).SequenceEqual(ControlNames) || receipt["controls"]!.AsArray().Count != ControlNames.Length * 2) throw new InvalidDataException("Control receipt must match the complete compiled inventory in both modes.");
        foreach (var name in ControlNames)
        {
            foreach (var mode in new[] { "--compare", "--compare-source" })
            {
                var expectedExit = name is "missing-row" or "duplicate-row" or "missing-member" or "duplicate-member" or "missing-nested-member" or "duplicate-nested-member" ? 2 : 1;
                if (Invoke(name + mode, mode, first, Path.Combine(controls, name + ".json")) != expectedExit) throw new InvalidDataException("Independent control had the wrong rejection: " + name + mode);
            }
        }
        foreach (var mode in new[] { "--compare", "--compare-source" })
            if (Invoke("foreign-owner" + mode, mode, first, Path.Combine(controls, "source-owner.json")) != 1) throw new InvalidDataException("Foreign owner did not receive a metadata-difference rejection.");
        string[][] unsupported = [["--types", "System.Windows.Media.Int32Collection"], ["--scope", "all"], ["--owner", "PresentationFramework"], ["--profile", "virtualization-cache-length"], ["--profile", "all"], ["--profile", Profile, "--types", "System.Windows.Media.Int32Collection+Enumerator"], ["--profile", Profile, "--owner", "PresentationFramework"], ["--profile", Profile, "--scope", "all"], ["--profile"], ["--compare", first], ["--negative-fixtures", first]];
        for (var i = 0; i < unsupported.Length; i++) if (Invoke("unsupported-" + i, unsupported[i]) != 2) throw new InvalidDataException("Unsupported argument escaped.");
        foreach (var mode in new[] { "--compare", "--compare-source" })
            if (Invoke("unpinned-expected" + mode, mode, Path.Combine(controls, "parameter-Add-value.json"), second) != 2) throw new InvalidDataException("Unpinned expected metadata escaped.");
        File.WriteAllText(Path.Combine(destination, "reproduction-receipt.json"), Node(new { result = "PASS", canonicalPeSha256 = CanonicalPeHash, canonicalJsonSha256 = Hash(first), canonicalTwiceByteIdentical = File.ReadAllBytes(first).SequenceEqual(File.ReadAllBytes(second)), scopeSha256 = ScopeHash, typeCount = Inventory.Length, memberRows = Inventory.Sum(t => t.Rows), negativeControlCount = ControlNames.Length, controlNames = ControlNames, controlsIndependentlyReinvokedInBothModes = true, ownerExemptions = false, unsupportedArgumentCount = unsupported.Length, expectedHashPinControl = "PASS in both modes", invocations, limitation = "Metadata helper preparation only. No product builds/tests, actual extraction or behavioral parity claim." }).ToJsonString(Json));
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
