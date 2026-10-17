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
    internal const string WriterScopeHash = "c10b368d7ef53f3535974eeb155d7625cb6769853ab9ea2e2f644ecd659664a6";
    internal const string CanonicalPeHash = "fa0996b72be0c7f2359f4e44105cef4fc8254d65c1360bb9f53052440d5b9c55";
    // Root must extract the canonical JSON, inspect it, pin its SHA256, and rebuild.
    internal const string CanonicalJsonHash = "aa3e26eedf5578a35e1ae86e634febb6f6ac3af02e21386d72210f9e95438937";
    const string MappingEngineVersion = "v315-declaring-type-context";
    const string TrustedEngineFileHash = "5d66432594aa52490c8d3a69b031cfb7393a39475863e764352a447dff4af5bb";
    const string MappingEngineHash = "a176dd4a5277dd9887d450e4f0ef2549d6feae2bb6959b295bb351dad6d0f019";
    const string FrozenInventoryHash = "00c0789a6b0b0588b22e66703485e0b9be2036d5f4789e78778031624d5eebd1";
    const string FrozenOwnerHash = "8b02dc6318dc0d2711d5a449de2ac41fa7f0353a1300dffe31bdd64b60cfa555";
    const string Profile = "manipulator2d";
    const string ScopeHash = WriterScopeHash;
    const string Owner = "System.Windows.Input.Manipulations";
    static readonly (string Type, int Rows)[] Inventory = [("System.Windows.Input.Manipulations.Manipulator2D", 14)];
    static readonly string[] ControlNames = [
        "type-flags-0",
        "type-base-0",
        "type-arity-0",
        "missing-member-0",
        "duplicate-member-0",
        "missing-row",
        "duplicate-row",
        "assembly-name",
        "assembly-version",
        "assembly-token",
        "assembly-culture",
        "assembly-flags",
        "assembly-public-key",
        "reference-name",
        "reference-version",
        "reference-culture",
        "reference-public-key-token",
        "reference-flags",
        "reference-content-type",
        "reference-type-name",
        "constructor-flags",
        "constructor-implementation",
        "constructor-parameter-id-name",
        "constructor-parameter-x-name",
        "constructor-parameter-y-name",
        "constructor-parameter-type",
        "constructor-parameter-flags",
        "constructor-parameter-has-default",
        "constructor-parameter-default",
        "constructor-parameter-nullability",
        "constructor-calling-convention",
        "constructor-array-parameter",
        "constructor-params-attribute",
        "method-flags",
        "method-return-type",
        "method-return-modifier",
        "method-return-nullability",
        "method-parameter-name",
        "method-parameter-type",
        "method-parameter-flags",
        "operator-flags",
        "operator-second-parameter-name",
        "equals-parameter-name",
        "equals-parameter-type",
        "property-type",
        "property-flags",
        "property-getter",
        "property-setter",
        "property-nullability",
        "struct-readonly-attribute",
        "extra-iequatable-interface",
        "extra-raw-iequatable-interface",
        "extra-explicit-method",
        "extra-interface-mapping",
        "type-attribute",
        "method-attribute",
        "property-attribute",
        "raw-method-header",
        "raw-method-parameter-count",
        "raw-method-return",
        "raw-method-parameter",
        "raw-property-type",
        "raw-property-header",
        "raw-attribute-constructor",
        "Id-getter-flags",
        "Id-setter-flags",
        "Id-getter-association",
        "Id-setter-association",
        "Id-setter-value-name",
        "Id-getter-readonly-attribute",
        "Id-getter-associated-readonly-attribute",
        "Id-setter-readonly-attribute",
        "Id-raw-getter-attribute-constructor",
        "X-getter-flags",
        "X-setter-flags",
        "X-getter-association",
        "X-setter-association",
        "X-setter-value-name",
        "X-getter-readonly-attribute",
        "X-getter-associated-readonly-attribute",
        "X-setter-readonly-attribute",
        "X-raw-getter-attribute-constructor",
        "Y-getter-flags",
        "Y-setter-flags",
        "Y-getter-association",
        "Y-setter-association",
        "Y-setter-value-name",
        "Y-getter-readonly-attribute",
        "Y-getter-associated-readonly-attribute",
        "Y-setter-readonly-attribute",
        "Y-raw-getter-attribute-constructor"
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
            var scope = "validation/ManipulatorMetadataV375/profiles/manipulator2d.scope.json";
            var copied = "validation/ManipulatorMetadataV375/records/profiles/manipulator2d.scope.json";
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
            var file = args.Length == 0 ? Path.GetFullPath("validation/ApiBaselineV134/capture/references/System.Windows.Input.Manipulations.dll") : Path.GetFullPath(args[0]);
            if (args.Length == 0 && Hash(file) != CanonicalPeHash) throw new InvalidDataException("Canonical System.Windows.Input.Manipulations PE SHA256 mismatch.");
            var paths = Directory.GetFiles(Path.GetDirectoryName(file)!, "*.dll").Concat(Directory.GetFiles(core, "*.dll")).Concat(Directory.GetFiles(desktop, "*.dll")).GroupBy(Path.GetFileName).Select(group => group.First());
            using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
            Context = context;
            var assembly = context.LoadFromAssemblyPath(file);
            using var pe = new PEReader(File.OpenRead(file), PEStreamOptions.PrefetchMetadata);
            var reader = pe.GetMetadataReader();
            var mappings = new MappingReader(reader, assembly);
            var output = Node(new { format = "canonical-manipulator2d-metadata-v375", profile = Profile, file, sha256 = Hash(file), scopeSha256 = ScopeHash, declaredAssembly = AssemblyId(assembly.GetName()), declaredPublicKey = Convert.ToHexStringLower(assembly.GetName().GetPublicKey() ?? []), rows = Names.Select(n => Row(assembly.GetType(n, true)!, mappings)).ToArray(), scope = $"Exactly {Inventory.Length} scoped Manipulator2D type, {Inventory.Sum(t => t.Rows)} declared public/protected member rows plus explicit interface contracts; PE metadata tables only, no IL/body inspection or Microsoft code execution." });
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
        if (document["format"]?.GetValue<string>() != "canonical-manipulator2d-metadata-v375" || document["scopeSha256"]?.GetValue<string>() != ScopeHash || document["profile"]?.GetValue<string>() != Profile) throw new InvalidDataException("Wrong format or scope provenance.");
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
        Diff(expected["declaredPublicKey"], actual["declaredPublicKey"], "$.declaredPublicKey", differences);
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
    static JsonNode Row(JsonNode document, int row) => document["rows"]![row]!;
    static JsonNode Property(JsonNode document, int row, string name) => Row(document, row)["properties"]!.AsArray().Single(p => p!["Name"]!.GetValue<string>() == name)!;
    static JsonNode Method(JsonNode document, int row, string name) => Row(document, row)["methods"]!.AsArray().Single(m => m!["Name"]!.GetValue<string>() == name)!;
    static JsonNode Ctor(JsonNode document) => Row(document, 0)["constructors"]!.AsArray().Single()!;
    static JsonNode RawMethod(JsonNode document, string name) => Row(document, 0)["metadataSignatures"]!["methods"]!.AsArray().Single(m => m!["name"]!.GetValue<string>() == name)!["signature"]!;
    static JsonNode Attribute(JsonNode document, string name) => Node(new { type = new { kind = "named", name, assembly = Row(document, 0)["baseType"]!["assembly"]!.DeepClone() }, signature = "Void .ctor()", constructor = Array.Empty<object>(), named = Array.Empty<object>() });
    static bool IsReadonly(JsonNode? attribute) => attribute?["type"]?["name"]?.GetValue<string>() == "System.Runtime.CompilerServices.IsReadOnlyAttribute";
    static string Mutate(JsonNode changed, string name)
    {
        string Change(JsonNode target, string key, object? value)
        {
            var path = PathOf(changed, target) + "." + key;
            target[key] = value is null ? null : Node(value);
            return path;
        }
        string Flags(JsonNode target, int bit = 16) => Change(target, "Attributes", target["Attributes"]!.GetValue<int>() ^ bit);
        string Append(JsonNode array, JsonNode value) { var path = PathOf(changed, array); array.AsArray().Add(value); return path; }
        string ToggleReadonly(JsonNode target)
        {
            var attributes = target["attributes"]!.AsArray();
            var path = PathOf(changed, attributes);
            var existing = attributes.SingleOrDefault(IsReadonly);
            if (existing is null) attributes.Add(Attribute(changed, "System.Runtime.CompilerServices.IsReadOnlyAttribute"));
            else attributes.Remove(existing);
            return path; // Array removal/insertion can shift following attributes within this exact list.
        }
        var row = Row(changed, 0);
        var ctor = Ctor(changed);
        var parameter = ctor["parameters"]![0]!;
        var property = Property(changed, 0, "Id");
        if (name.StartsWith("reference-", StringComparison.Ordinal))
        {
            var reference = FindReference(changed) ?? throw new InvalidDataException("Canonical metadata requires genuine raw AssemblyRef signatures.");
            return name switch {
                "reference-name" => Change(reference, "name", "MUTATED.Dependency"),
                "reference-version" => Change(reference, "version", "9.9.9.9"),
                "reference-culture" => Change(reference, "culture", "fr-FR"),
                "reference-public-key-token" => Change(reference, "publicKeyToken", "0011223344556677"),
                "reference-flags" => Change(reference, "flags", reference["flags"]!.GetValue<int>() ^ 256),
                "reference-content-type" => Change(reference, "contentType", reference["contentType"]!.GetValue<int>() ^ 1),
                "reference-type-name" => Change(reference.Parent!, "referenceName", "MUTATED.ExternalType"),
                _ => throw new InvalidDataException("Unknown reference control.") };
        }
        if (name == "assembly-public-key") return Change(changed, "declaredPublicKey", "0011223344556677");
        if (name.StartsWith("assembly-", StringComparison.Ordinal))
        {
            var declared = changed["declaredAssembly"]!.DeepClone(); var replacement = declared.DeepClone();
            switch (name) {
                case "assembly-name": replacement["name"] = "MUTATED.Owner"; break;
                case "assembly-version": replacement["version"] = "9.9.9.9"; break;
                case "assembly-token": replacement["publicKeyToken"] = "0011223344556677"; break;
                case "assembly-culture": replacement["culture"] = "fr-FR"; break;
                case "assembly-flags": replacement["flags"] = declared["flags"]!.GetValue<int>() ^ 256; break;
                default: throw new InvalidDataException("Unknown owner control."); }
            RewriteOwner(changed["rows"]!, declared, replacement); changed["declaredAssembly"] = replacement; return "";
        }
        foreach (var prop in new[] { "Id", "X", "Y" })
        {
            if (!name.StartsWith(prop + "-", StringComparison.Ordinal)) continue;
            var p = Property(changed, 0, prop);
            return name[(prop.Length + 1)..] switch {
                "getter-flags" => Flags(Method(changed, 0, "get_" + prop), 32),
                "setter-flags" => Flags(Method(changed, 0, "set_" + prop), 32),
                "getter-association" => Change(p["getter"]!["method"]!, "Name", "MUTATED.getter"),
                "setter-association" => Change(p["setter"]!["method"]!, "Name", "MUTATED.setter"),
                "setter-value-name" => Change(Method(changed, 0, "set_" + prop)["parameters"]![0]!, "Name", "MUTATED"),
                "getter-readonly-attribute" => ToggleReadonly(Method(changed, 0, "get_" + prop)),
                "getter-associated-readonly-attribute" => ToggleReadonly(p["getter"]!["method"]!),
                "setter-readonly-attribute" => ToggleReadonly(Method(changed, 0, "set_" + prop)),
                "raw-getter-attribute-constructor" => Append(row["metadataSignatures"]!["methods"]!.AsArray().Single(m => m!["name"]!.GetValue<string>() == "get_" + prop)!["attributeConstructors"]!, Node(new { name = ".ctor", declaringType = Attribute(changed, "MUTATED.Attribute")["type"]!.DeepClone() })),
                _ => throw new InvalidDataException("Unknown accessor fixture.") };
        }
        return name switch
        {
            "type-flags-0" => Flags(row, 256),
            "type-base-0" => Change(row["baseType"]!, "name", "MUTATED.Base"),
            "type-arity-0" => Append(row["genericParameters"]!, Node(new { Name = "MUTATED", GenericParameterPosition = 0 })),
            "missing-member-0" => Remove(row["methods"]!),
            "duplicate-member-0" => Append(row["methods"]!, row["methods"]![0]!.DeepClone()),
            "missing-row" => Remove(changed["rows"]!),
            "duplicate-row" => Append(changed["rows"]!, row.DeepClone()),
            "constructor-flags" => Flags(ctor),
            "constructor-implementation" => Change(ctor, "implementation", ctor["implementation"]!.GetValue<int>() ^ 8),
            "constructor-parameter-id-name" => Change(parameter, "Name", "MUTATED"),
            "constructor-parameter-x-name" => Change(ctor["parameters"]![1]!, "Name", "MUTATED"),
            "constructor-parameter-y-name" => Change(ctor["parameters"]![2]!, "Name", "MUTATED"),
            "constructor-parameter-type" => Change(parameter["type"]!, "name", "System.Int64"),
            "constructor-parameter-flags" => Flags(parameter),
            "constructor-parameter-has-default" => Change(parameter, "HasDefaultValue", true),
            "constructor-parameter-default" => Change(parameter, "defaultValue", 7),
            "constructor-parameter-nullability" => Change(parameter["nullable"]!, "read", "Nullable"),
            "constructor-calling-convention" => Change(ctor, "callingConvention", ctor["callingConvention"]!.GetValue<int>() ^ 2),
            "constructor-array-parameter" => Change(parameter, "type", new { kind = "array", rank = 1, szArray = true, element = parameter["type"]!.DeepClone() }),
            "constructor-params-attribute" => Append(parameter["attributes"]!, Attribute(changed, "System.ParamArrayAttribute")),
            "method-flags" => Flags(Method(changed, 0, "GetHashCode"), 64),
            "method-return-type" => Change(Method(changed, 0, "GetHashCode")["returns"]!["type"]!, "name", "System.Int64"),
            "method-return-modifier" => Append(Method(changed, 0, "GetHashCode")["returns"]!["requiredModifiers"]!, row["identity"]!.DeepClone()),
            "method-return-nullability" => Change(Method(changed, 0, "GetHashCode")["returns"]!["nullable"]!, "read", "Nullable"),
            "method-parameter-name" => Change(Method(changed, 0, "op_Equality")["parameters"]![0]!, "Name", "MUTATED"),
            "method-parameter-type" => Change(Method(changed, 0, "op_Equality")["parameters"]![0]!["type"]!, "name", "System.Object"),
            "method-parameter-flags" => Flags(Method(changed, 0, "op_Equality")["parameters"]![0]!),
            "operator-flags" => Flags(Method(changed, 0, "op_Equality")),
            "operator-second-parameter-name" => Change(Method(changed, 0, "op_Inequality")["parameters"]![1]!, "Name", "MUTATED"),
            "equals-parameter-name" => Change(Method(changed, 0, "Equals")["parameters"]![0]!, "Name", "MUTATED"),
            "equals-parameter-type" => Change(Method(changed, 0, "Equals")["parameters"]![0]!["type"]!, "name", "System.Int32"),
            "property-type" => Change(property["type"]!, "name", "System.Int64"),
            "property-flags" => Flags(property, 512),
            "property-getter" => Change(property, "getter", null),
            "property-setter" => Change(property, "setter", null),
            "property-nullability" => Change(property["nullable"]!, "read", "Nullable"),
            "struct-readonly-attribute" => Append(row["attributes"]!, Attribute(changed, "System.Runtime.CompilerServices.IsReadOnlyAttribute")),
            "extra-iequatable-interface" => Append(row["interfaces"]!, SelfInterface()),
            "extra-raw-iequatable-interface" => Append(row["metadataSignatures"]!["interfaces"]!, SelfInterface()),
            "extra-explicit-method" => Append(row["explicitMethods"]!, Method(changed, 0, "Equals").DeepClone()),
            "extra-interface-mapping" => Append(row["interfaceMappings"]!, Node(new { kind = "MUTATED", declaration = SelfInterface() })),
            "type-attribute" => Append(row["attributes"]!, Attribute(changed, "MUTATED.TypeAttribute")),
            "method-attribute" => Append(Method(changed, 0, "Equals")["attributes"]!, Attribute(changed, "MUTATED.MethodAttribute")),
            "property-attribute" => Append(property["attributes"]!, Attribute(changed, "MUTATED.PropertyAttribute")),
            "raw-method-header" => Change(RawMethod(changed, ".ctor"), "header", RawMethod(changed, ".ctor")["header"]!.GetValue<int>() ^ 32),
            "raw-method-parameter-count" => Change(RawMethod(changed, ".ctor"), "RequiredParameterCount", 2),
            "raw-method-return" => Change(RawMethod(changed, "GetHashCode")["returns"]!, "name", "System.Int64"),
            "raw-method-parameter" => Change(RawMethod(changed, ".ctor")["parameters"]![1]!, "name", "System.Double"),
            "raw-property-type" => Change(RawProperty()["returns"]!, "name", "System.Int64"),
            "raw-property-header" => Change(RawProperty(), "header", RawProperty()["header"]!.GetValue<int>() ^ 32),
            "raw-attribute-constructor" => Append(row["metadataSignatures"]!["attributeConstructors"]!, Node(new { name = "MUTATED..ctor" })),
            _ => throw new InvalidDataException("Unimplemented control: " + name)
        };
        string Remove(JsonNode array) { array.AsArray().RemoveAt(0); return ""; }
        JsonNode RawProperty() => row["metadataSignatures"]!["properties"]!.AsArray().Single(p => p!["name"]!.GetValue<string>() == "Id")!["signature"]!;
        JsonNode SelfInterface() => Node(new { kind = "generic", definition = new { kind = "named", name = "System.IEquatable`1", assembly = row["baseType"]!["assembly"]!.DeepClone() }, arguments = new[] { row["identity"]!.DeepClone() } });
    }
    static void ValidateMappingContexts(JsonNode document)
    {
        var row = Row(document, 0);
        if (document["declaredAssembly"]!["name"]!.GetValue<string>() != Owner || document["declaredAssembly"]!["version"]!.GetValue<string>() != "10.0.0.0" || document["declaredAssembly"]!["culture"]!.GetValue<string>() != "" || document["declaredAssembly"]!["publicKeyToken"]!.GetValue<string>() != "b77a5c561934e089" || document["declaredAssembly"]!["flags"]!.GetValue<int>() != 1 || document["declaredAssembly"]!["contentType"]!.GetValue<int>() != 0 || document["declaredPublicKey"]!.GetValue<string>() != "00000000000000000400000000000000") throw new InvalidDataException("Canonical manipulations owner identity differs.");
        if (row["Attributes"]!.GetValue<int>() != (int)(TypeAttributes.Public | TypeAttributes.SequentialLayout | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit) || row["baseType"]!["name"]!.GetValue<string>() != "System.ValueType" || row["attributes"]!.AsArray().Any(IsReadonly)) throw new InvalidDataException("Canonical Manipulator2D must be the mutable non-readonly sequential struct.");
        foreach (var key in new[] { "genericParameters", "interfaces", "explicitMethods", "interfaceMappings", "fields", "events" }) if (row[key]!.AsArray().Count != 0) throw new InvalidDataException("Canonical Manipulator2D requires no " + key);
        if (row["metadataSignatures"]!["interfaces"]!.AsArray().Count != 0 || row["metadataSignatures"]!["genericParameters"]!.AsArray().Count != 0) throw new InvalidDataException("Canonical raw interface/generic contexts differ.");
        if (row["constructors"]!.AsArray().Count != 1 || row["methods"]!.AsArray().Count != 10 || row["properties"]!.AsArray().Count != 3) throw new InvalidDataException("Canonical shape must be one constructor, ten methods/accessors, three properties.");
        var parameters = Ctor(document)["parameters"]!.AsArray();
        if (!parameters.Select(p => p!["Name"]!.GetValue<string>()).SequenceEqual(new[] { "id", "x", "y" }) || !parameters.Select(p => p!["type"]!["name"]!.GetValue<string>()).SequenceEqual(new[] { "System.Int32", "System.Single", "System.Single" })) throw new InvalidDataException("Canonical constructor names and scalar types differ.");
        foreach (var parameter in parameters)
            if (parameter!["Attributes"]!.GetValue<int>() != 0 || parameter["HasDefaultValue"]!.GetValue<bool>() || parameter["defaultValue"] is not null || parameter["attributes"]!.AsArray().Any(a => a!["type"]!["name"]!.GetValue<string>() == "System.ParamArrayAttribute")) throw new InvalidDataException("Canonical constructor scalar parameters have no defaults, params or flags.");
        foreach (var prop in new[] { "Id", "X", "Y" })
        {
            var property = Property(document, 0, prop);
            var setter = Method(document, 0, "set_" + prop);
            if (property["getter"] is null || property["setter"] is null || setter["parameters"]!.AsArray().Count != 1 || setter["parameters"]![0]!["Name"]!.GetValue<string>() != "value" || setter["parameters"]![0]!["Attributes"]!.GetValue<int>() != 0 || setter["parameters"]![0]!["HasDefaultValue"]!.GetValue<bool>()) throw new InvalidDataException("Canonical accessors and setter value names differ.");
            foreach (var operation in new[] { "getter", "setter" })
            {
                var method = Method(document, 0, (operation == "getter" ? "get_" : "set_") + prop);
                if (!JsonNode.DeepEquals(property[operation]!["method"], method)) throw new InvalidDataException("Canonical accessor association must retain complete method metadata and readonly attributes.");
            }
        }
        if (FindReference(document) is null) throw new InvalidDataException("Canonical raw AssemblyRef identities are required; no guessed fallback.");
    }
    static int NegativeFixtures(string file, string destination)
    {
        if (Hash(file) != CanonicalJsonHash) throw new InvalidDataException("Controls require the pinned canonical 10.0.13 JSON.");
        if (Directory.Exists(destination) || File.Exists(destination)) throw new InvalidDataException("Control destination must not exist.");
        Directory.CreateDirectory(destination);
        var baseline = JsonNode.Parse(File.ReadAllText(file))!;
        Validate(baseline);
        ValidateMappingContexts(baseline);
        if (baseline["declaredAssembly"]!["name"]!.GetValue<string>() != Owner || FindReference(baseline) is null) throw new InvalidDataException("Pinned canonical metadata requires the System.Windows.Input.Manipulations owner and genuine raw AssemblyRef identities.");
        var receipts = new List<object>();
        foreach (var name in ControlNames)
        {
            var changed = baseline.DeepClone();
            var expectedPath = Mutate(changed, name);
            var probeDifferences = new List<object>(); Diff(baseline, changed, "$", probeDifferences);
            var probes = Node(probeDifferences).AsArray();
            if (probes.Count == 0) throw new InvalidDataException(name + ": control must mutate canonical metadata.");
            if (expectedPath.Length > 0 && probes.Any(probe => {
                var path = probe!["path"]!.GetValue<string>();
                return path != expectedPath && !path.StartsWith(expectedPath + ".", StringComparison.Ordinal) && !path.StartsWith(expectedPath + "[", StringComparison.Ordinal);
            })) throw new InvalidDataException(name + ": changed metadata outside the exact intended mutation subtree.");
            if (name.StartsWith("assembly-", StringComparison.Ordinal) && name != "assembly-public-key")
            {
                var key = name switch { "assembly-name" => "name", "assembly-version" => "version", "assembly-token" => "publicKeyToken", "assembly-culture" => "culture", "assembly-flags" => "flags", _ => throw new InvalidDataException("Unknown owner control.") };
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
                name.StartsWith("missing-member-", StringComparison.Ordinal) || name.StartsWith("duplicate-member-", StringComparison.Ordinal) ? "Declared member row count differs from immutable profile inventory: " + Inventory[int.Parse(name[^1..], System.Globalization.CultureInfo.InvariantCulture)].Type : null;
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
        var records = "validation/ManipulatorMetadataV375/records/";
        var trustedSnapshot = records + "Program.trusted-v309.cs.txt";
        if (Hash(trustedSnapshot) != TrustedEngineFileHash || Hash("validation/Int32CollectionMetadataV309/Program.cs") != TrustedEngineFileHash || Hash("validation/ManipulationsCohortV371/Contract/manipulator2d-reference.jsonl") != FrozenInventoryHash || Hash(records + "frozen-declaration-inventory.jsonl") != FrozenInventoryHash || Hash("validation/ManipulationsCohortV371/Contract/owner-reference.json") != FrozenOwnerHash || Hash(records + "frozen-owner-reference.json") != FrozenOwnerHash)
            throw new InvalidDataException("Pinned trusted engine or frozen inventory changed.");
        var originalEngine = File.ReadAllText(trustedSnapshot);
        var ownEngine = File.ReadAllText("validation/ManipulatorMetadataV375/Program.cs");
        string Section(string source, string start, string? end)
        {
            int begin = source.IndexOf(start, StringComparison.Ordinal);
            int finish = end is null ? source.Length : source.IndexOf(end, begin + start.Length, StringComparison.Ordinal);
            if (begin < 0 || finish < begin) throw new InvalidDataException("Engine boundary missing.");
            return source[begin..finish];
        }
        string SectionHash(string section) => Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(section)));
        var preservation = new List<object>();
        foreach (var (label, start, end) in new (string, string, string?)[] {
            ("serialization", "    static object Row(", "    static void Validate("),
            ("normalization-and-diff", "    static void Normalize(", "    static string PathOf("),
            ("pe-signatures-and-interface-mapping", "\n// Reads ECMA-335", null) })
        {
            var original = Section(originalEngine, start, end);
            var own = Section(ownEngine, start, end);
            if (original != own || (label == "pe-signatures-and-interface-mapping" && SectionHash(own) != MappingEngineHash)) throw new InvalidDataException("Trusted engine section changed: " + label);
            preservation.Add(new { label, sourceSha256 = SectionHash(original), cloneSha256 = SectionHash(own), byteIdentical = true });
        }
        File.WriteAllText(Path.Combine(destination, "engine-preservation.json"), Node(new { original = "validation/Int32CollectionMetadataV309/Program.cs", clone = "validation/ManipulatorMetadataV375/Program.cs", engineVersion = MappingEngineVersion, trustedSourceSha256 = TrustedEngineFileHash, frozenInventorySha256 = FrozenInventoryHash, sections = preservation, intentionalChanges = "Immutable one-type fourteen-row scope, cohort controls and preparation runner; all three trusted engine sections unchanged; no owner exemptions." }).ToJsonString(Json));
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
                var expectedExit = name is "missing-row" or "duplicate-row" || name.StartsWith("missing-member-", StringComparison.Ordinal) || name.StartsWith("duplicate-member-", StringComparison.Ordinal) ? 2 : 1;
                if (Invoke(name + mode, mode, first, Path.Combine(controls, name + ".json")) != expectedExit) throw new InvalidDataException("Independent control had the wrong rejection: " + name + mode);
            }
        }
        foreach (var mode in new[] { "--compare", "--compare-source" })
            if (Invoke("foreign-owner" + mode, mode, first, Path.Combine(controls, "source-owner.json")) != 1) throw new InvalidDataException("Foreign owner did not receive a metadata-difference rejection.");
        string[][] unsupported = [["--types", "System.Windows.Input.Manipulations.Manipulator2D"], ["--scope", "all"], ["--owner", "PresentationFramework"], ["--profile", "virtualization-cache-length"], ["--profile", "all"], ["--profile", Profile, "--types", "System.Windows.Input.Manipulations.Manipulator2D"], ["--profile", Profile, "--owner", "PresentationFramework"], ["--profile", Profile, "--scope", "all"], ["--profile"], ["--compare", first], ["--negative-fixtures", first]];
        for (var i = 0; i < unsupported.Length; i++) if (Invoke("unsupported-" + i, unsupported[i]) != 2) throw new InvalidDataException("Unsupported argument escaped.");
        foreach (var mode in new[] { "--compare", "--compare-source" })
            if (Invoke("unpinned-expected" + mode, mode, Path.Combine(controls, "constructor-array-parameter.json"), second) != 2) throw new InvalidDataException("Unpinned expected metadata escaped.");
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
