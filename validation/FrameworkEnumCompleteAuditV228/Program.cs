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
    internal const string NextScopeHash = "41c60607ba40978d94d86132f3ebeca9e870f52b07237c11931554a976952a94";
    internal const string CanonicalPeHash = "bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8";
    internal const string CanonicalJsonHash = "4f297829033497c71bc59192439956a23d0025db1e3fa72f9f885f212778b51b";
    static string Profile = "";
    static string ScopeHash = "";
    static (string Type, int Rows)[] Inventory = [];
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
            if (args.Length < 2 || args[0] != "--profile") throw new InvalidDataException("Usage: --profile framework-enums-v228 [candidate.dll | --compare canonical.json actual.json | --compare-source canonical.json source.json | --negative-fixtures canonical.json destination]");
            Profile = args[1]; args = args[2..];
            if (Profile != "framework-enums-v228") throw new InvalidDataException("Only immutable framework-enums-v228 profile is accepted.");
            ScopeHash = NextScopeHash;
            Inventory = [("System.Windows.Annotations.AnnotationAction", 4), ("System.Windows.Annotations.Storage.StoreContentAction", 3), ("System.Windows.BaseValueSource", 13), ("System.Windows.ColumnSpaceDistribution", 4), ("System.Windows.Controls.CalendarMode", 4), ("System.Windows.Controls.CalendarSelectionMode", 5), ("System.Windows.Controls.CharacterCasing", 4), ("System.Windows.Controls.ClickMode", 4), ("System.Windows.Controls.DataGridClipboardCopyMode", 4), ("System.Windows.Controls.DataGridEditAction", 3), ("System.Windows.Controls.DataGridEditingUnit", 3), ("System.Windows.Controls.DataGridGridLinesVisibility", 5), ("System.Windows.Controls.DataGridHeadersVisibility", 5), ("System.Windows.Controls.DataGridLengthUnitType", 6), ("System.Windows.Controls.DataGridRowDetailsVisibilityMode", 4), ("System.Windows.Controls.DataGridSelectionMode", 3), ("System.Windows.Controls.DataGridSelectionUnit", 4), ("System.Windows.Controls.DatePickerFormat", 3), ("System.Windows.Controls.Dock", 5), ("System.Windows.Controls.ExpandDirection", 5), ("System.Windows.Controls.FlowDocumentReaderViewingMode", 4), ("System.Windows.Controls.GridResizeBehavior", 5), ("System.Windows.Controls.GridResizeDirection", 4), ("System.Windows.Controls.GridViewColumnHeaderRole", 4), ("System.Windows.Controls.InkCanvasClipboardFormat", 4), ("System.Windows.Controls.InkCanvasEditingMode", 8), ("System.Windows.Controls.InkCanvasSelectionHitResult", 11), ("System.Windows.Controls.MediaState", 6), ("System.Windows.Controls.MenuItemRole", 5), ("System.Windows.Controls.Orientation", 3), ("System.Windows.Controls.OverflowMode", 4), ("System.Windows.Controls.PageRangeSelection", 5), ("System.Windows.Controls.PanningMode", 7), ("System.Windows.Controls.Primitives.AutoToolTipPlacement", 4), ("System.Windows.Controls.Primitives.GeneratorDirection", 3), ("System.Windows.Controls.Primitives.GeneratorStatus", 5), ("System.Windows.Controls.Primitives.PlacementMode", 13), ("System.Windows.Controls.Primitives.PopupAnimation", 5), ("System.Windows.Controls.Primitives.PopupPrimaryAxis", 4), ("System.Windows.Controls.Primitives.ScrollEventType", 10), ("System.Windows.Controls.Primitives.TickBarPlacement", 5), ("System.Windows.Controls.Primitives.TickPlacement", 5), ("System.Windows.Controls.ScrollBarVisibility", 5), ("System.Windows.Controls.ScrollUnit", 3), ("System.Windows.Controls.SelectionMode", 4), ("System.Windows.Controls.SelectiveScrollingOrientation", 5), ("System.Windows.Controls.SpellingReform", 4), ("System.Windows.Controls.StickyNoteType", 3), ("System.Windows.Controls.StretchDirection", 4), ("System.Windows.Controls.UndoAction", 7), ("System.Windows.Controls.ValidationErrorEventAction", 3), ("System.Windows.Controls.ValidationStep", 5), ("System.Windows.Controls.VirtualizationCacheLengthUnit", 4), ("System.Windows.Controls.VirtualizationMode", 3), ("System.Windows.Data.BindingMode", 6), ("System.Windows.Data.BindingStatus", 9), ("System.Windows.Data.RelativeSourceMode", 5), ("System.Windows.Data.UpdateSourceTrigger", 5), ("System.Windows.Documents.LogicalDirection", 3), ("System.Windows.Documents.Serialization.WritingProgressChangeLevel", 5), ("System.Windows.Documents.TextPointerContext", 6), ("System.Windows.FigureHorizontalAnchor", 10), ("System.Windows.FigureUnitType", 6), ("System.Windows.FigureVerticalAnchor", 8), ("System.Windows.FrameworkPropertyMetadataOptions", 13), ("System.Windows.GridUnitType", 4), ("System.Windows.HorizontalAlignment", 5), ("System.Windows.InheritanceBehavior", 8), ("System.Windows.Input.KeyboardNavigationMode", 7), ("System.Windows.LineStackingStrategy", 3), ("System.Windows.Markup.Localizer.BamlLocalizerError", 12), ("System.Windows.Markup.XamlWriterMode", 3), ("System.Windows.Markup.XamlWriterState", 3), ("System.Windows.MessageBoxButton", 8), ("System.Windows.MessageBoxImage", 10), ("System.Windows.MessageBoxOptions", 6), ("System.Windows.MessageBoxResult", 11), ("System.Windows.Navigation.JournalEntryPosition", 4), ("System.Windows.Navigation.JournalOwnership", 4), ("System.Windows.Navigation.NavigationMode", 5), ("System.Windows.Navigation.NavigationUIVisibility", 4), ("System.Windows.PowerLineStatus", 4), ("System.Windows.ReasonSessionEnding", 3), ("System.Windows.ResizeMode", 5), ("System.Windows.ResourceDictionaryLocation", 4), ("System.Windows.Shell.JumpItemRejectionReason", 5), ("System.Windows.Shell.NonClientFrameEdges", 6), ("System.Windows.Shell.ResizeGripDirection", 10), ("System.Windows.Shell.TaskbarItemProgressState", 6), ("System.Windows.ShutdownMode", 4), ("System.Windows.VerticalAlignment", 5), ("System.Windows.WindowStartupLocation", 4), ("System.Windows.WindowState", 4), ("System.Windows.WindowStyle", 5), ("System.Windows.WrapDirection", 5)];
            var scope = "validation/FrameworkEnumCompleteAuditV228/profiles/" + Profile + ".scope.json";
            var copied = "validation/FrameworkEnumCompleteAuditV228/records/profiles/" + Profile + ".scope.json";
            if (Hash(scope) != ScopeHash || Hash(copied) != ScopeHash) throw new InvalidDataException("Authoritative/copied scope SHA256 mismatch.");
            var definition = JsonNode.Parse(File.ReadAllText(scope))!;
            Names = definition["types"]!.AsArray().Select(n => n!["type"]!.GetValue<string>()).ToArray();
            if (!Names.SequenceEqual(Inventory.Select(t => t.Type)) || Names.Distinct(StringComparer.Ordinal).Count() != Inventory.Length || definition["typeCount"]!.GetValue<int>() != Inventory.Length || definition["rowCount"]!.GetValue<int>() != Inventory.Sum(t => t.Rows)) throw new InvalidDataException("Scope must match the exact immutable profile inventory.");
            if (args.Length > 0 && args[0] is "--compare" or "--compare-source") { if (args.Length != 3) throw new InvalidDataException("Compare requires exactly canonical and candidate JSON paths."); return Compare(args); }
            if (args.Length == 3 && args[0] == "--audit-compare") return AuditCompare(args[1], args[2]);
            if (args.Length > 0 && args[0] == "--negative-fixtures") { if (args.Length != 3) throw new InvalidDataException("Negative fixtures require exactly canonical JSON and destination paths."); return NegativeFixtures(args[1], args[2]); }
            bool audit = args.Length == 2 && args[0] == "--audit-extract";
            if (audit) args = args[1..];
            if (args.Length > 1 || (args.Length == 1 && args[0].StartsWith("--", StringComparison.Ordinal))) throw new InvalidDataException("Extract accepts at most one candidate DLL path after the immutable profile.");
            var desktop = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
            var core = "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
            var file = args.Length == 0 ? Path.Combine(desktop, "PresentationFramework.dll") : Path.GetFullPath(args[0]);
            if (args.Length == 0 && Hash(file) != CanonicalPeHash) throw new InvalidDataException("Canonical PresentationFramework PE SHA256 mismatch.");
            var paths = Directory.GetFiles(Path.GetDirectoryName(file)!, "*.dll").Concat(Directory.GetFiles(core, "*.dll")).Concat(Directory.GetFiles(desktop, "*.dll")).GroupBy(Path.GetFileName).Select(group => group.First());
            using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
            Context = context;
            var assembly = context.LoadFromAssemblyPath(file);
            using var pe = new PEReader(File.OpenRead(file), PEStreamOptions.PrefetchMetadata);
            var reader = pe.GetMetadataReader();
            string PhysicalName(TypeDefinitionHandle handle) { var t = reader.GetTypeDefinition(handle); return t.GetDeclaringType().IsNil ? reader.GetString(t.Namespace) + "." + reader.GetString(t.Name) : PhysicalName(t.GetDeclaringType()) + "+" + reader.GetString(t.Name); }
            var physicalTypes = reader.TypeDefinitions.Select(PhysicalName).ToHashSet(StringComparer.Ordinal);
            var mappings = new MappingReader(reader, assembly);
            var output = Node(new { format = "canonical-framework-enum-v228-metadata-v115", profile = Profile, file, sha256 = Hash(file), scopeSha256 = ScopeHash, declaredAssembly = AssemblyId(assembly.GetName()), rows = Names.Where(n => !audit || physicalTypes.Contains(n)).Select(n => Row(assembly.GetType(n, true)!, mappings)).ToArray(), scope = $"Exactly {Inventory.Length} scoped framework enum types, {Inventory.Sum(t => t.Rows)} declared public/protected member rows plus explicit interface contracts; PE metadata tables only, no IL/body inspection or Microsoft code execution." });
            if (audit) { output["format"] = "audit-only-framework-enum-v228"; output["auditOnly"] = true; output["missingTypes"] = Node(Names.Where(n => !physicalTypes.Contains(n)).ToArray()); } else Validate(output);
            Console.WriteLine(output.ToJsonString(Json));
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 2; }
    }
    static int AuditCompare(string expectedFile, string actualFile)
    {
        if (Hash(expectedFile) != CanonicalJsonHash) throw new InvalidDataException("Audit requires hash-pinned canonical JSON.");
        var expected = JsonNode.Parse(File.ReadAllText(expectedFile))!;
        var actual = JsonNode.Parse(File.ReadAllText(actualFile))!;
        Validate(expected);
        if (actual["format"]?.GetValue<string>() != "audit-only-framework-enum-v228" || actual["scopeSha256"]?.GetValue<string>() != ScopeHash) throw new InvalidDataException("Explicit audit extraction required.");
        var found = actual["rows"]!.AsArray();
        if (found.Select(r => r!["type"]!.GetValue<string>()).Distinct().Count() != found.Count) throw new InvalidDataException("Duplicate audit rows.");
        var present = found.Select(r => r!["type"]!.GetValue<string>()).ToArray();
        var missingNames = actual["missingTypes"]!.AsArray().Select(n => n!.GetValue<string>()).ToArray();
        if (actual["auditOnly"]?.GetValue<bool>() != true || present.Any(n => !Names.Contains(n, StringComparer.Ordinal)) || !missingNames.SequenceEqual(Names.Where(n => !present.Contains(n, StringComparer.Ordinal)))) throw new InvalidDataException("Audit rows/missing partition must match immutable inventory.");
        if (actual["profile"]?.GetValue<string>() != Profile || actual["declaredAssembly"] is null || string.IsNullOrEmpty(actual["sha256"]?.GetValue<string>())) throw new InvalidDataException("Audit provenance required.");
        if (found.Any(row => !JsonNode.DeepEquals(row!["owner"], actual["declaredAssembly"]) || !JsonNode.DeepEquals(row["identity"]?["assembly"], actual["declaredAssembly"]) || row["identity"]?["name"]?.GetValue<string>() != row["type"]?.GetValue<string>())) throw new InvalidDataException("Audit row owner/identity must equal declared physical owner.");
        var results = new List<object>();
        int errors = 0, missing = 0;
        foreach (var row in expected["rows"]!.AsArray())
        {
            string name = row!["type"]!.GetValue<string>();
            var candidate = found.SingleOrDefault(r => r!["type"]!.GetValue<string>() == name);
            var differences = new List<object>();
            if (candidate is null) { missing++; results.Add(new { type = name, result = "MISSING", expectedFieldRows = row["fields"]!.AsArray().Count, differences }); continue; }
            var e = row.DeepClone(); var a = candidate.DeepClone(); Normalize(e); Normalize(a);
            Diff(e, a, "$[" + name + "]", differences);
            if (differences.Count > 0) errors++;
            results.Add(new { type = name, result = differences.Count == 0 ? "EXACT_PRESENT" : "SHAPE_ERROR", expectedFieldRows = row["fields"]!.AsArray().Count, actualFieldRows = candidate["fields"]!.AsArray().Count, differences });
        }
        Console.WriteLine(Node(new { mode = "AUDIT_ONLY_NOT_ACCEPTANCE", result = missing == 0 && errors == 0 ? "AUDIT_COMPLETE_REQUIRES_STRICT_COMPARE" : "FAIL", sourceDeclaredOwnerExempt = false, expectedTypes = Inventory.Length, expectedFieldRows = Inventory.Sum(t => t.Rows), presentTypes = found.Count, missingTypes = missing, shapeErrorTypes = errors, rows = results }).ToJsonString(Json));
        return missing == 0 && errors == 0 ? 0 : 1;
    }

    static object Row(Type type, MappingReader mappings) => new
    {
        enumUnderlyingType = type.IsEnum ? TypeId(type.GetEnumUnderlyingType()) : null,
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
        if (document["format"]?.GetValue<string>() != "canonical-framework-enum-v228-metadata-v115" || document["scopeSha256"]?.GetValue<string>() != ScopeHash || document["profile"]?.GetValue<string>() != Profile) throw new InvalidDataException("Wrong format or scope provenance.");
        var rows = document["rows"]!.AsArray();
        if (document["declaredAssembly"] is null || string.IsNullOrEmpty(document["sha256"]?.GetValue<string>())) throw new InvalidDataException("Missing assembly/input provenance.");
        var actualNames = rows.Select(r => r!["type"]!.GetValue<string>()).ToArray();
        if (rows.Count != Inventory.Length || actualNames.Distinct(StringComparer.Ordinal).Count() != Inventory.Length || !actualNames.Order(StringComparer.Ordinal).SequenceEqual(Names.Order(StringComparer.Ordinal))) throw new InvalidDataException("Output requires the exact authoritative profile unique scoped type identities.");
        foreach (var row in rows)
        {
            var inventory = Inventory.Single(t => t.Type == row!["type"]!.GetValue<string>());
            if (row!["enumUnderlyingType"] is null || row["constructors"]!.AsArray().Count != 0 || row["methods"]!.AsArray().Count != 0 || row["properties"]!.AsArray().Count != 0 || row["events"]!.AsArray().Count != 0) throw new InvalidDataException("Scoped enum must have an underlying type and no declared executable/public property/event members.");
            var memberRows = new[] { "constructors", "methods", "properties", "events", "fields" }.Sum(key => row![key]!.AsArray().Count);
            if (memberRows != inventory.Rows) throw new InvalidDataException("Declared member row count differs from immutable profile inventory: " + inventory.Type);
            if (!JsonNode.DeepEquals(row!["owner"], document["declaredAssembly"]) || !JsonNode.DeepEquals(row["identity"]?["assembly"], document["declaredAssembly"]) || row["identity"]?["name"]?.GetValue<string>() != row["type"]?.GetValue<string>()) throw new InvalidDataException("Row owner/identity must equal the declared assembly and scoped type name.");
        }
    }
    static int Compare(string[] args)
    {
        var expected = JsonNode.Parse(File.ReadAllText(args[1]))!;
        var actual = JsonNode.Parse(File.ReadAllText(args[2]))!;
        if (Hash(args[1]) != CanonicalJsonHash) throw new InvalidDataException("Expected metadata must be the hash-pinned canonical framework-enum-v228 JSON.");
        Validate(expected); Validate(actual);
        bool exempt = args[0] == "--compare-source" && actual["declaredAssembly"]!["name"]!.GetValue<string>() != expected["declaredAssembly"]!["name"]!.GetValue<string>();
        if (exempt) RewriteOwner(actual["rows"]!, actual["declaredAssembly"]!, expected["declaredAssembly"]!);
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
        Directory.CreateDirectory(destination);
        if (Hash(file) != CanonicalJsonHash) throw new InvalidDataException("Controls require the hash-pinned canonical framework-enum-v228 JSON.");
        var baseline = JsonNode.Parse(File.ReadAllText(file))!;
        Validate(baseline);
        var receipts = new List<object>();
        void Control(string name, Action<JsonNode> mutation, string? guard = null, bool coherentVersion = false)
        {
            var changed = baseline.DeepClone();
            mutation(changed);
            var probes = new List<object>();
            Diff(baseline, changed, "$", probes);
            var paths = Node(probes).AsArray().Select(p => p!["path"]!.GetValue<string>()).ToArray();
            if (coherentVersion ? paths.Length == 0 || paths.Any(p => !p.EndsWith(".version", StringComparison.Ordinal)) : paths.Length != 1)
                throw new InvalidDataException(name + ": mutation must alter exactly the intended single path (or coherent owner-version leaves).");
            var output = Path.Combine(destination, name + ".json");
            File.WriteAllText(output, changed.ToJsonString(Json));
            int result;
            try { result = Compare(["--compare", file, output]); }
            catch (InvalidDataException e)
            {
                if (guard is null || e.Message != guard) throw;
                result = 2;
            }
            if (result == 0) throw new InvalidDataException("Mutation escaped: " + name);
            if (name is "assembly-version" or "reference-version" && Compare(["--compare-source", file, output]) == 0)
                throw new InvalidDataException("Source exemption hid same-name identity mutation: " + name);
            // Retain exact fixtures compressed to avoid duplicating the full inherited Enum contract per control.
            using (var zipped = new System.IO.Compression.GZipStream(File.Create(output + ".gz"), System.IO.Compression.CompressionLevel.SmallestSize))
            using (var input = File.OpenRead(output)) input.CopyTo(zipped);
            var fixtureHash = Hash(output);
            File.Delete(output);
            receipts.Add(new { fixture = name + ".json.gz", fixtureJsonSha256 = fixtureHash, result = "EXPECTED_REJECTION_PASS", intendedMutationPaths = paths, rejection = result == 2 ? guard : "metadata differences", baseline = "hash-pinned canonical metadata; no synthetic baseline" });
            Console.WriteLine(name + ": exact intended mutation/rejection PASS");
        }
        Control("literal-value", d => d["rows"]![0]!["fields"]![1]!["constant"] = 999);
        Control("literal-name", d => d["rows"]![0]!["fields"]![1]!["Name"] = "MutatedLiteral");
        Control("field-flags", d => d["rows"]![0]!["fields"]![1]!["Attributes"] = 0);
        Control("type-flags", d => d["rows"]![0]!["Attributes"] = 0);
        Control("underlying-type", d => d["rows"]![0]!["enumUnderlyingType"]!["name"] = "System.Byte");
        Control("underlying-field-type", d => d["rows"]![0]!["fields"]![0]!["type"]!["name"] = "System.Byte");
        Control("raw-field-signature", d => d["rows"]![0]!["metadataSignatures"]!["fields"]![0]!["signature"]!["name"] = "System.Byte");
        Control("flags-attribute", d => d["rows"]![12]!["attributes"]!.AsArray().Clear());
        Control("raw-attribute-constructor", d => d["rows"]![12]!["metadataSignatures"]!["attributeConstructors"]![0]!["name"] = "MutatedConstructor");
        Control("base-type", d => d["rows"]![0]!["baseType"]!["name"] = "System.ValueType");
        Control("null-interface", d => d["rows"]![0]!["interfaces"]![0] = null);
        Control("interface-mapping", d => d["rows"]![0]!["interfaceMappings"]![0]!["body"]!["name"] = "MutatedBody");
        Control("reference-version", d => (FindReference(d) ?? throw new InvalidDataException("No raw AssemblyRef in canonical scope."))["version"] = "9.9.9.9");
        Control("assembly-version", d =>
        {
            var owner = d["declaredAssembly"]!.DeepClone(); var replacement = owner.DeepClone(); replacement["version"] = "9.9.9.9";
            RewriteOwner(d["rows"]!, owner, replacement); d["declaredAssembly"] = replacement;
        }, coherentVersion: true);
        const string inventoryGuard = "Output requires the exact authoritative profile unique scoped type identities.";
        Control("missing-row", d => d["rows"]!.AsArray().RemoveAt(d["rows"]!.AsArray().Count - 1), inventoryGuard);
        Control("duplicate-row", d => d["rows"]!.AsArray().Add(d["rows"]![0]!.DeepClone()), inventoryGuard);
        Control("missing-field", d => d["rows"]![0]!["fields"]!.AsArray().RemoveAt(d["rows"]![0]!["fields"]!.AsArray().Count - 1), "Declared member row count differs from immutable profile inventory: System.Windows.Annotations.AnnotationAction");
        Control("scope-provenance", d => d["scopeSha256"] = new string('0', 64), "Wrong format or scope provenance.");
        var source = baseline.DeepClone();
        var declaredOwner = source["declaredAssembly"]!.DeepClone();
        var sourceOwner = declaredOwner.DeepClone(); sourceOwner["name"] = "FrameworkEnumV228SourceProbe";
        RewriteOwner(source["rows"]!, declaredOwner, sourceOwner); source["declaredAssembly"] = sourceOwner;
        var sourceFile = Path.Combine(destination, "source-owner.json"); File.WriteAllText(sourceFile, source.ToJsonString(Json));
        if (Compare(["--compare-source", file, sourceFile]) != 0 || Compare(["--compare", file, sourceFile]) == 0) throw new InvalidDataException("Source owner exemption boundary failed.");
        using (var zipped = new System.IO.Compression.GZipStream(File.Create(sourceFile + ".gz"), System.IO.Compression.CompressionLevel.SmallestSize))
        using (var input = File.OpenRead(sourceFile)) input.CopyTo(zipped);
        File.Delete(sourceFile);
        Console.WriteLine("source-owner: foreign source exemption PASS; actual has NO exemption and rejects PASS");
        var changedCanonical = baseline.DeepClone(); changedCanonical["rows"]![0]!["fields"]![1]!["constant"] = 999;
        var tampered = Path.Combine(destination, "tampered-canonical.json"); File.WriteAllText(tampered, changedCanonical.ToJsonString(Json));
        try { Compare(["--compare", tampered, tampered]); throw new InvalidDataException("Canonical hash-pin control escaped."); }
        catch (InvalidDataException e) when (e.Message == "Expected metadata must be the hash-pinned canonical framework-enum-v228 JSON.") { }
        File.Delete(tampered);
        File.WriteAllText(Path.Combine(destination, "control-receipt.json"), Node(new { profile = Profile, result = "PASS", negativeControlCount = receipts.Count + 1, controls = receipts, canonicalHashBoundary = "Modified expected metadata rejected before comparison, even if both sides match.", sourceOwnerBoundary = "Foreign-name source probe exempt only in --compare-source; --compare has NO owner exemption. Same-name owner version and raw AssemblyRef version mutations reject in both modes." }).ToJsonString(Json));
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
