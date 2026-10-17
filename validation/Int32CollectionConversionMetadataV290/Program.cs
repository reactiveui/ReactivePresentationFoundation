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
    internal const string WriterScopeHash = "4f8e99a457ce34a36243f3f6b1561169a3cf36b4fa757feafb6f375c4d670ab1";
    internal const string CanonicalPeHash = "bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5";
    internal const string CanonicalJsonHash = "e9367d59d6baac10c80a5c815474fcf0da1f0ac0def4c23f91a442b9eb734f1a";
    const string Profile = "int32-collection-conversion";
    const string ScopeHash = WriterScopeHash;
    static readonly (string Type, int Rows)[] Inventory = [("System.Windows.Media.Int32CollectionConverter", 5), ("System.Windows.Media.Converters.Int32CollectionValueSerializer", 5)];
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
            if (args.Length >= 2 && args[0] == "--profile" && args[1] == "int32-collection-conversion") args = args[2..];
            var scope = "validation/Int32CollectionConversionMetadataV290/profiles/int32-collection-conversion.scope.json";
            var copied = "validation/Int32CollectionConversionMetadataV290/records/profiles/int32-collection-conversion.scope.json";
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
            var file = args.Length == 0 ? Path.GetFullPath("validation/ApiBaselineV134/capture/references/PresentationCore.dll") : Path.GetFullPath(args[0]);
            if (args.Length == 0 && Hash(file) != CanonicalPeHash) throw new InvalidDataException("Canonical PresentationCore PE SHA256 mismatch.");
            var paths = Directory.GetFiles(Path.GetDirectoryName(file)!, "*.dll").Concat(Directory.GetFiles(core, "*.dll")).Concat(Directory.GetFiles(desktop, "*.dll")).GroupBy(Path.GetFileName).Select(group => group.First());
            using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
            Context = context;
            var assembly = context.LoadFromAssemblyPath(file);
            using var pe = new PEReader(File.OpenRead(file), PEStreamOptions.PrefetchMetadata);
            var reader = pe.GetMetadataReader();
            var mappings = new MappingReader(reader, assembly);
            var output = Node(new { format = "canonical-int32-collection-conversion-metadata-v290", profile = Profile, file, sha256 = Hash(file), scopeSha256 = ScopeHash, declaredAssembly = AssemblyId(assembly.GetName()), rows = Names.Select(n => Row(assembly.GetType(n, true)!, mappings)).ToArray(), scope = $"Exactly {Inventory.Length} scoped Int32CollectionConverter/Int32CollectionValueSerializer types, {Inventory.Sum(t => t.Rows)} declared public/protected member rows plus explicit interface contracts; PE metadata tables only, no IL/body inspection or Microsoft code execution." });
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
        if (document["format"]?.GetValue<string>() != "canonical-int32-collection-conversion-metadata-v290" || document["scopeSha256"]?.GetValue<string>() != ScopeHash || document["profile"]?.GetValue<string>() != Profile) throw new InvalidDataException("Wrong format or scope provenance.");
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
        if (Directory.Exists(destination) || File.Exists(destination)) throw new InvalidDataException("Control destination must not exist.");
        var baseline = JsonNode.Parse(File.ReadAllText(file))!;
        Validate(baseline);
        if (FindReference(baseline["rows"]!) is null) throw new InvalidDataException("Canonical scoped metadata must contain real raw AssemblyRef identities; no synthetic baseline is permitted.");
        Directory.CreateDirectory(destination);
        var receipts = new List<object>();
        var failures = new List<string>();
        string[] fixtures = [
            "converter-sealed", "serializer-sealed", "converter-base-type", "serializer-base-type",
            "converter-type-attribute", "serializer-type-attribute", "converter-constructor-flags", "serializer-constructor-flags",
            "converter-canconvertfrom-override", "converter-canconvertto-override", "converter-convertfrom-override", "converter-convertto-override",
            "serializer-canconvertfromstring-override", "serializer-canconverttostring-override", "serializer-convertfromstring-override", "serializer-converttostring-override",
            "converter-context-name", "converter-context-type", "converter-context-flags", "converter-culture-name", "converter-culture-type", "converter-culture-flags",
            "converter-destination-name", "converter-destination-type", "converter-destination-flags", "converter-source-name", "converter-value-name",
            "serializer-context-name", "serializer-context-type", "serializer-context-flags", "serializer-value-name",
            "converter-return-type", "serializer-return-type", "converter-return-flags", "serializer-return-flags",
            "converter-return-raw-signature-owner", "serializer-return-raw-signature-owner", "converter-context-rawref-owner", "converter-culture-rawref-owner", "converter-destination-rawref-owner", "serializer-context-rawref-owner",
            "converter-base-rawref-version", "serializer-base-rawref-version", "reference-version", "assembly-version", "source-owner",
            "missing-row", "extra-row", "duplicate-row", "missing-member-row", "extra-member-row"
        ];
        foreach (var name in fixtures)
        {
            try
            {
                var changed = baseline.DeepClone();
                JsonNode TypeRow(bool serializer = false) => changed["rows"]![serializer ? 1 : 0]!;
                JsonNode Method(bool serializer, string method) => TypeRow(serializer)["methods"]!.AsArray().Single(m => m!["Name"]!.GetValue<string>() == method)!;
                JsonNode RawMethod(bool serializer, string method) => TypeRow(serializer)["metadataSignatures"]!["methods"]!.AsArray().Single(m => m!["name"]!.GetValue<string>() == method)!;
                string? expectedPath = null;
                void Set(JsonNode target, string key, JsonNode? value) { expectedPath = PathOf(changed, target) + "." + key; target[key] = value; }
                void Flip(JsonNode target, string key, int bit) => Set(target, key, JsonValue.Create(target[key]!.GetValue<int>() ^ bit));
                bool isSerializer = name.StartsWith("serializer-", StringComparison.Ordinal);
                switch (name)
                {
                    case "converter-sealed": case "serializer-sealed": Flip(TypeRow(isSerializer), "Attributes", 256); break;
                    case "converter-base-type": case "serializer-base-type": Set(TypeRow(isSerializer)["baseType"]!, "name", JsonValue.Create("System.Object")); break;
                    case "converter-type-attribute": case "serializer-type-attribute":
                        var attributes = TypeRow(isSerializer)["attributes"]!.AsArray();
                        expectedPath = PathOf(changed, attributes);
                        attributes.Add(Node(new { type = new { kind = "named", name = "ComparatorControl.MutatedAttribute" }, signature = "Void .ctor()", constructor = Array.Empty<object>(), named = Array.Empty<object>() }));
                        break;
                    case "converter-constructor-flags": case "serializer-constructor-flags": Flip(TypeRow(isSerializer)["constructors"]![0]!, "Attributes", 16); break;
                    case "converter-canconvertfrom-override": Flip(Method(false, "CanConvertFrom"), "Attributes", 64); break;
                    case "converter-canconvertto-override": Flip(Method(false, "CanConvertTo"), "Attributes", 64); break;
                    case "converter-convertfrom-override": Flip(Method(false, "ConvertFrom"), "Attributes", 64); break;
                    case "converter-convertto-override": Flip(Method(false, "ConvertTo"), "Attributes", 64); break;
                    case "serializer-canconvertfromstring-override": Flip(Method(true, "CanConvertFromString"), "Attributes", 64); break;
                    case "serializer-canconverttostring-override": Flip(Method(true, "CanConvertToString"), "Attributes", 64); break;
                    case "serializer-convertfromstring-override": Flip(Method(true, "ConvertFromString"), "Attributes", 64); break;
                    case "serializer-converttostring-override": Flip(Method(true, "ConvertToString"), "Attributes", 64); break;
                    case "converter-context-name": case "converter-context-type": case "converter-context-flags":
                    case "converter-culture-name": case "converter-culture-type": case "converter-culture-flags":
                    case "converter-destination-name": case "converter-destination-type": case "converter-destination-flags":
                    case "converter-source-name": case "converter-value-name":
                    case "serializer-context-name": case "serializer-context-type": case "serializer-context-flags": case "serializer-value-name":
                        bool sourceParameter = name == "converter-source-name";
                        string methodName = isSerializer ? "ConvertToString" : sourceParameter ? "CanConvertFrom" : "ConvertTo";
                        int index = isSerializer ? (name.StartsWith("serializer-context-", StringComparison.Ordinal) ? 1 : 0) : name.StartsWith("converter-context-", StringComparison.Ordinal) ? 0 : name.StartsWith("converter-culture-", StringComparison.Ordinal) || sourceParameter ? 1 : name.StartsWith("converter-destination-", StringComparison.Ordinal) ? 3 : 2;
                        var parameter = Method(isSerializer, methodName)["parameters"]![index]!;
                        if (name.EndsWith("-name", StringComparison.Ordinal)) Set(parameter, "Name", JsonValue.Create("MUTATED"));
                        else if (name.EndsWith("-flags", StringComparison.Ordinal)) Flip(parameter, "Attributes", 16);
                        else Set(parameter["type"]!, "name", JsonValue.Create("System.Object"));
                        break;
                    case "converter-return-type": case "serializer-return-type":
                        Set(Method(isSerializer, isSerializer ? "ConvertToString" : "ConvertTo")["returns"]!["type"]!, "name", JsonValue.Create("System.Int32")); break;
                    case "converter-return-flags": case "serializer-return-flags":
                        Flip(Method(isSerializer, isSerializer ? "ConvertToString" : "ConvertTo")["returns"]!, "Attributes", 16); break;
                    case "converter-return-raw-signature-owner": case "serializer-return-raw-signature-owner":
                        Set(RawMethod(isSerializer, isSerializer ? "ConvertToString" : "ConvertTo")["signature"]!["returns"]!["assembly"]!, "name", JsonValue.Create("ForeignReturnOwner")); break;
                    case "converter-context-rawref-owner": case "converter-culture-rawref-owner": case "converter-destination-rawref-owner": case "serializer-context-rawref-owner":
                        int rawIndex = isSerializer ? 1 : name.StartsWith("converter-context-", StringComparison.Ordinal) ? 0 : name.StartsWith("converter-culture-", StringComparison.Ordinal) ? 1 : 3;
                        var referenceOwner = RawMethod(isSerializer, isSerializer ? "ConvertToString" : "ConvertTo")["signature"]!["parameters"]![rawIndex]!["referenceAssembly"] ?? throw new InvalidDataException("Expected genuine named raw parameter AssemblyRef.");
                        Set(referenceOwner, "name", JsonValue.Create("ForeignParameterOwner")); break;
                    case "converter-base-rawref-version": case "serializer-base-rawref-version":
                        Set(TypeRow(isSerializer)["metadataSignatures"]!["baseType"]!["referenceAssembly"]!, "version", JsonValue.Create("9.9.9.9")); break;
                    case "reference-version":
                        Set(FindReference(changed["rows"]!) ?? throw new InvalidDataException("Expected genuine raw AssemblyRef."), "version", JsonValue.Create("9.9.9.9")); break;
                    case "assembly-version": case "source-owner":
                        var declared = changed["declaredAssembly"]!.DeepClone();
                        var replacement = declared.DeepClone();
                        replacement[name == "assembly-version" ? "version" : "name"] = name == "assembly-version" ? "9.9.9.9" : "SourceContractProbe";
                        RewriteOwner(changed["rows"]!, declared, replacement); changed["declaredAssembly"] = replacement;
                        break;
                    case "missing-row": changed["rows"]!.AsArray().RemoveAt(0); break;
                    case "extra-row":
                        var extra = changed["rows"]![0]!.DeepClone(); extra["type"] = "ComparatorControl.Extra"; extra["identity"]!["name"] = "ComparatorControl.Extra"; changed["rows"]!.AsArray().Add(extra); break;
                    case "duplicate-row": changed["rows"]!.AsArray().Add(changed["rows"]![0]!.DeepClone()); break;
                    case "missing-member-row": TypeRow()["methods"]!.AsArray().RemoveAt(0); break;
                    case "extra-member-row": TypeRow()["methods"]!.AsArray().Add(TypeRow()["methods"]![0]!.DeepClone()); break;
                    default: throw new InvalidDataException("Unknown control: " + name);
                }
                var probeDifferences = new List<object>(); Diff(baseline, changed, "$", probeDifferences);
                var probes = Node(probeDifferences).AsArray();
                if (probes.Count == 0) throw new InvalidDataException("Control made no change: " + name);
                if (expectedPath is not null && (probes.Count != 1 || probes[0]!["path"]!.GetValue<string>() != expectedPath)) throw new InvalidDataException("Control must change exactly the intended mutation path: " + name);
                if (name is "assembly-version" or "source-owner")
                {
                    string leaf = name == "assembly-version" ? "version" : "name";
                    string replacement = name == "assembly-version" ? "9.9.9.9" : "SourceContractProbe";
                    foreach (var probe in probes)
                        if (!probe!["path"]!.GetValue<string>().EndsWith("." + leaf, StringComparison.Ordinal) || probe["expected"]!.GetValue<string>() != baseline["declaredAssembly"]![leaf]!.GetValue<string>() || probe["actual"]!.GetValue<string>() != replacement) throw new InvalidDataException("Owner mutation changed an unrelated identity.");
                    if (!probes.Any(p => p!["path"]!.GetValue<string>() == "$.declaredAssembly." + leaf)) throw new InvalidDataException("Owner mutation omitted declared assembly.");
                }
                var output = Path.Combine(destination, name + ".json"); File.WriteAllText(output, changed.ToJsonString(Json));
                var results = new List<object>();
                foreach (var mode in new[] { "--compare", "--compare-source" })
                {
                    int result;
                    try { result = Compare([mode, file, output]); }
                    catch (InvalidDataException e)
                    {
                        bool typeRows = name is "missing-row" or "extra-row" or "duplicate-row";
                        bool memberRows = name is "missing-member-row" or "extra-member-row";
                        if (!(typeRows && e.Message == "Output requires the exact authoritative profile unique scoped type identities.") && !(memberRows && e.Message == "Declared member row count differs from immutable profile inventory: System.Windows.Media.Int32CollectionConverter")) throw;
                        result = 2;
                    }
                    if (result == 0) failures.Add(name + mode + ": mutation escaped");
                    results.Add(new { mode, exitCode = result, expectedExitCode = name is "missing-row" or "extra-row" or "duplicate-row" or "missing-member-row" or "extra-member-row" ? 2 : 1 });
                }
                receipts.Add(new { fixture = name, baseline = "pinned canonical", result = "EXPECTED_REJECTION_PASS", soleExpectedMutationPath = expectedPath, mutationPaths = probes.Select(p => p!["path"]!.GetValue<string>()).ToArray(), modes = results });
            }
            catch (Exception e) { failures.Add(name + ": " + e.Message); }
        }
        File.WriteAllText(Path.Combine(destination, "control-receipt.json"), Node(new { profile = Profile, result = failures.Count == 0 ? "PASS" : "FAIL", expectedControlCount = fixtures.Length, negativeControlCount = receipts.Count, controls = receipts, failures, sourceOwnerBoundary = "Both modes reject all foreign owner identities. No owner exemptions. Genuine raw AssemblyRefs only; primitive return signatures carry resolved assembly identity rather than a fabricated AssemblyRef." }).ToJsonString(Json));
        if (failures.Count != 0) throw new InvalidDataException("Control failures: " + string.Join("; ", failures));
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
        var originalEngine = File.ReadAllText("validation/VirtualizationCacheLengthMetadataV264/Program.cs");
        var ownEngine = File.ReadAllText("validation/Int32CollectionConversionMetadataV290/Program.cs");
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
        File.WriteAllText(Path.Combine(destination, "engine-preservation.json"), Node(new { original = "validation/VirtualizationCacheLengthMetadataV264/Program.cs", clone = "validation/Int32CollectionConversionMetadataV290/Program.cs", sections = preservation, intentionalChanges = "Immutable two-type Int32Collection conversion scope, pinned canonical PE/JSON, no owner exemptions, scope-specific controls, preparation runner." }).ToJsonString(Json));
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
        var canonicalOne = Invoke("canonical-1");
        var canonicalTwo = Invoke("canonical-2");
        if (canonicalOne != 0 || canonicalTwo != 0) throw new InvalidDataException("Canonical extraction failed.");
        var first = Path.Combine(destination, "canonical-1.stdout");
        var second = Path.Combine(destination, "canonical-2.stdout");
        if (Hash(first) != CanonicalJsonHash || Hash(second) != CanonicalJsonHash) throw new InvalidDataException("Canonical twice must match the pinned hash exactly.");
        var selfCompare = Invoke("self-compare", "--compare", first, second);
        var selfSourceCompare = Invoke("self-source-compare", "--compare-source", first, second);
        if (selfCompare != 0 || selfSourceCompare != 0) throw new InvalidDataException("Self comparison failed.");
        var controls = Path.Combine(destination, "controls");
        var failures = new List<string>();
        if (Invoke("negative-controls", "--negative-fixtures", first, controls) != 0) failures.Add("Control generation failed.");
        var receipt = JsonNode.Parse(File.ReadAllText(Path.Combine(controls, "control-receipt.json")))!;
        if (receipt["result"]!.GetValue<string>() != "PASS" || receipt["negativeControlCount"]!.GetValue<int>() != receipt["expectedControlCount"]!.GetValue<int>()) failures.Add("Incomplete or failing controls.");
        foreach (var control in receipt["controls"]!.AsArray())
        {
            var name = control!["fixture"]!.GetValue<string>();
            int expectedExit = name is "missing-row" or "extra-row" or "duplicate-row" or "missing-member-row" or "extra-member-row" ? 2 : 1;
            foreach (var mode in new[] { "--compare", "--compare-source" })
                if (Invoke(name + mode, mode, first, Path.Combine(controls, name + ".json")) != expectedExit) failures.Add("Independent control did not reject exactly as expected: " + name + mode);
        }
        string[][] unsupported = [["--types", "System.Windows.Media.Int32CollectionConverter"], ["--scope", "all"], ["--profile", "xml-writer"], ["--profile", "all"], ["--profile", "int32-collection-conversion", "--types", "System.Windows.Media.Int32CollectionConverter"]];
        for (var i = 0; i < unsupported.Length; i++) if (Invoke("unsupported-" + i, unsupported[i]) != 2) failures.Add("Unsupported argument escaped: " + i);
        foreach (var mode in new[] { "--compare", "--compare-source" })
            if (Invoke("unpinned-expected" + mode, mode, Path.Combine(controls, "converter-context-name.json"), second) != 2) failures.Add("Unpinned expected metadata escaped: " + mode);
        File.WriteAllText(Path.Combine(destination, "reproduction-receipt.json"), Node(new { result = failures.Count == 0 ? "PASS" : "FAIL", failures, canonicalJsonSha256 = Hash(first), canonicalTwiceByteIdentical = true, scopeSha256 = ScopeHash, typeCount = Inventory.Length, memberRows = Inventory.Sum(t => t.Rows), negativeControlCount = receipt["negativeControlCount"]!.GetValue<int>(), controlsIndependentlyReinvokedInBothModes = failures.Count == 0, ownerExemptions = false, unsupportedArgumentCount = unsupported.Length, expectedHashPinControl = failures.Any(f => f.StartsWith("Unpinned expected", StringComparison.Ordinal)) ? "FAIL" : "PASS", invocations, limitation = "Metadata helper preparation only. No product builds/tests, actual extraction or behavioral parity claim." }).ToJsonString(Json));
        if (failures.Count != 0) throw new InvalidDataException("Preparation failures: " + string.Join("; ", failures));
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
