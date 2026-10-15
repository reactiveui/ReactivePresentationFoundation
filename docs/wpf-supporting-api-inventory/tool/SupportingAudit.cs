using System.Reflection;
using System.Reflection.Metadata;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

internal static class SupportingAudit
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
    private static readonly MethodInfo MemberDecoder = typeof(MetadataUniverse).GetMethod("Members", BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static readonly MethodInfo TypeDecoder = typeof(MetadataUniverse).GetMethod("DecodeEntityType", BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static readonly Dictionary<string, string> Aliases = new(StringComparer.Ordinal)
    {
        ["RPF.WindowsBase"] = "WindowsBase", ["RPF.PresentationCore"] = "PresentationCore", ["RPF.PresentationFramework"] = "PresentationFramework", ["RPF.System.Xaml"] = "System.Xaml",
    };

    internal static int Main(string[] args)
    {
        try
        {
            var manifest = Path.GetFullPath(args[0]);
            var output = Path.GetFullPath(args[1]);
            var inputs = JsonSerializer.Deserialize<Inputs>(File.ReadAllText(manifest), Json)!;
            foreach (var guard in inputs.Reference.Concat(inputs.Candidate).Select(x => x.File).Concat(inputs.Evidence)) Verify(guard);
            Directory.CreateDirectory(output);
            using var reference = new MetadataUniverse(inputs.Reference, inputs.FrameworkReferenceDirectory);
            using var candidate = new MetadataUniverse(inputs.Candidate, inputs.FrameworkReferenceDirectory);
            var referenceTypes = Capture(reference);
            var candidateTypes = Capture(candidate);
            var byName = candidateTypes.ToDictionary(x => x.FullName, StringComparer.Ordinal);
            var forwards = Forwarders(candidate);
            var existingControls = ReadControlScope(inputs.ControlInventoryPath);
            WriteLines(Path.Combine(output, "reference-declarations.jsonl"), referenceTypes);
            WriteLines(Path.Combine(output, "candidate-declarations.jsonl"), candidateTypes);
            var comparisons = new List<Comparison>();
            using var gapStream = new StreamWriter(Path.Combine(output, "member-gaps.jsonl"));
            foreach (var item in referenceTypes)
            {
                var baselineControl = existingControls.Contains(item.FullName);
                var excluded = item.FullName.Contains("WebBrowser", StringComparison.Ordinal) || item.FullName.Contains("BrowserInteropHelper", StringComparison.Ordinal) || item.FullName.Contains("Servo", StringComparison.Ordinal);
                if (!byName.TryGetValue(item.FullName, out var portable))
                {
                    comparisons.Add(new(item.FullName, item.Assembly, Group(item.FullName), baselineControl, excluded, true, item.Members.Length, 0, item.Members.Length, item.Members.Length, 0, false, false, false, false));
                    continue;
                }
                var portableKeys = portable.Members.Select(SdkKey).ToHashSet(StringComparer.Ordinal);
                var portableExact = portable.Members.Select(ExactKey).ToHashSet(StringComparer.Ordinal);
                var referenceExact = item.Members.Select(ExactKey).ToHashSet(StringComparer.Ordinal);
                var missingSdk = item.Members.Where(x => !portableKeys.Contains(SdkKey(x))).ToArray();
                var missingExact = item.Members.Where(x => !portableExact.Contains(ExactKey(x))).ToArray();
                var differentShape = missingExact.Where(x => portableKeys.Contains(SdkKey(x))).Select(x => new { reference = x, candidate = portable.Members.Where(y => SdkKey(x) == SdkKey(y)).ToArray() }).ToArray();
                var ownerMatch = item.Assembly == portable.Assembly || forwards.Any(x => x.Facade == item.Assembly && x.FullName == item.FullName && x.Destination == portable.Assembly);
                comparisons.Add(new(item.FullName, item.Assembly, Group(item.FullName), baselineControl, excluded, false, item.Members.Length, portable.Members.Length, missingSdk.Length, missingExact.Length, portable.Members.Count(x => !referenceExact.Contains(ExactKey(x))), item.BaseType == portable.BaseType, item.Interfaces.SequenceEqual(portable.Interfaces, StringComparer.Ordinal), item.Accessibility == portable.Accessibility && item.Abstract == portable.Abstract && item.Sealed == portable.Sealed && item.Interface == portable.Interface && JsonSerializer.Serialize(item.GenericParameters, Json) == JsonSerializer.Serialize(portable.GenericParameters, Json), ownerMatch));
                if (missingExact.Length > 0 || !ownerMatch || item.BaseType != portable.BaseType || !item.Interfaces.SequenceEqual(portable.Interfaces, StringComparer.Ordinal) || item.Sealed != portable.Sealed || item.Abstract != portable.Abstract)
                    gapStream.WriteLine(JsonSerializer.Serialize(new { type = item.FullName, assembly = item.Assembly, group = Group(item.FullName), baselineControl, excludedByTaskScope = excluded, referenceShape = Shape(item), candidateShape = Shape(portable), missingSdkSignatures = missingSdk, sameSdkSignatureDeclarationDifferences = differentShape }, Json));
            }
            WriteLines(Path.Combine(output, "type-comparisons.jsonl"), comparisons);
            Write(Path.Combine(output, "summary.json"), new
            {
                schemaVersion = 1, scope = "All externally accessible public/protected TypeDefs in four pinned WPF references and all corresponding accessible declarations; direct encoded generic bases/interfaces, generic constraints and literal/default Constant table blobs retained. Methods and property/event accessor rows coexist; counts are declaration rows, not unique callable concepts.",
                referenceVersion = "10.0.13", assemblyAliases = Aliases,
                totals = new { referenceTypes = referenceTypes.Count, candidateTypes = candidateTypes.Count, missingReferenceTypes = comparisons.Count(x => x.MissingType), presentReferenceTypes = comparisons.Count(x => !x.MissingType), baselineControlTypesWithinFourAssemblies = comparisons.Count(x => x.InExisting185TypeInventory), supportingTypesBeyondBaselineInventory = comparisons.Count(x => !x.InExisting185TypeInventory), supportingMissingTypes = comparisons.Count(x => !x.InExisting185TypeInventory && x.MissingType) },
                byAssembly = comparisons.GroupBy(x => x.Assembly).Select(g => Aggregate(g.Key, g)).ToArray(),
                supportingGroups = comparisons.Where(x => !x.InExisting185TypeInventory).GroupBy(x => x.Group).Select(g => Aggregate(g.Key, g)).OrderByDescending(x => x.MissingTypes).ToArray(),
                candidateOnlyExtensions = candidateTypes.Where(x => !referenceTypes.Any(y => y.FullName == x.FullName)).Select(x => new { x.FullName, x.Assembly }).ToArray(),
                limitations = new[] { "Declaration evidence only; no Microsoft method bodies or implementation assemblies loaded or invoked.", "No runtime feature completion, API migration completeness, property-initializer/DP default, rendering, performance, platform or behavioral parity claim.", "Only four WPF assemblies; other WPF reference assemblies, BCL, annotations/custom attributes and complete transitive generic interface substitution are not audited.", "Signatures retain encoded class/valuetype distinction; named signature types use the existing decoder's assembly-independent type names. Raw assembly identities, type-reference scopes and explicit facade forwards are separately retained.", "Missing SDK signature keys compare member kind/name/staticness/return and parameter types/generic arity; exact differences additionally retain virtualness, names, flags, default/literal constants. An inherited declaration may satisfy a source call despite a declared-placement gap; no missing-row count alone certifies a concrete failure.", "Browser/Servo rows may exist in reference evidence; no work is proposed for excluded rows. Candidate-only extensions are not defects." }
            });
            Write(Path.Combine(output, "assembly-metadata.json"), new { reference = reference.Images.Select(x => x.Identity), candidate = candidate.Images.Select(x => x.Identity), candidateForwarders = forwards, typeReferenceScopes = reference.Images.Concat(candidate.Images).Select(x => new { path = x.Path, assembly = x.Name, references = TypeReferences(x) }).ToArray() });
            foreach (var guard in inputs.Reference.Concat(inputs.Candidate).Select(x => x.File).Concat(inputs.Evidence)) Verify(guard);
            Write(Path.Combine(output, "execution.json"), new { inputManifest = manifest, inputManifestSHA256 = Hash(manifest), completedUtc = DateTimeOffset.UtcNow, publicMetadataOnly = true, microsoftBodiesRead = false, microsoftAssembliesExecutionLoaded = false, productBuildPerformed = false, behaviorParityClaimed = false });
            Console.WriteLine($"WPF accessible types: {referenceTypes.Count}; missing: {comparisons.Count(x => x.MissingType)}; beyond old inventory: {comparisons.Count(x => !x.InExisting185TypeInventory)}");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }

    private static object Shape(Declaration x) => new { x.Assembly, x.RawAssembly, x.Accessibility, x.Abstract, x.Sealed, x.Interface, x.MetadataFlags, x.BaseType, x.Interfaces, x.GenericParameters };
    private static Totals Aggregate(string name, IEnumerable<Comparison> source)
    {
        var rows = source.ToArray();
        return new(name, rows.Length, rows.Count(x => x.MissingType), rows.Count(x => !x.MissingType), rows.Where(x => !x.MissingType).Sum(x => x.MissingSdkSignatureRows), rows.Where(x => !x.MissingType).Sum(x => x.MissingExactDeclarationRows), rows.Count(x => !x.MissingType && (!x.BaseMatches || !x.InterfacesMatch || !x.TypeShapeMatches || !x.AssemblyOwnerMatchesOrForwarded)));
    }
    private static string Normalize(string name) => Aliases.GetValueOrDefault(name, name);
    private static string Decode(MetadataUniverse universe, MetadataReader reader, EntityHandle handle) => handle.IsNil ? "" : (string)TypeDecoder.Invoke(universe, [reader, handle])!;
    private static List<Declaration> Capture(MetadataUniverse universe)
    {
        var result = new List<Declaration>();
        foreach (var image in universe.Images)
        foreach (var handle in image.Reader.TypeDefinitions)
        {
            var reader = image.Reader;
            var type = reader.GetTypeDefinition(handle);
            if (!Accessible(reader, handle)) continue;
            var visibility = type.Attributes & TypeAttributes.VisibilityMask;
            var access = visibility is TypeAttributes.Public or TypeAttributes.NestedPublic ? "public" : visibility == TypeAttributes.NestedFamily ? "protected" : "protected internal";
            var parameters = type.GetGenericParameters().Select(h => { var p = reader.GetGenericParameter(h); return new GenericParameterInfo(p.Index, reader.GetString(p.Name), p.Attributes.ToString(), p.GetConstraints().Select(c => Decode(universe, reader, reader.GetGenericParameterConstraint(c).Type)).Order(StringComparer.Ordinal).ToArray()); }).ToArray();
            var members = ((IEnumerable<ApiMember>)MemberDecoder.Invoke(universe, [image, type])!).OrderBy(x => x.Kind, StringComparer.Ordinal).ThenBy(x => x.ComparisonKey, StringComparer.Ordinal).ToArray();
            result.Add(new(Names.DefinitionName(reader, handle), Normalize(image.Name), image.Name, access, (type.Attributes & TypeAttributes.Abstract) != 0, (type.Attributes & TypeAttributes.Sealed) != 0, (type.Attributes & TypeAttributes.Interface) != 0, type.Attributes.ToString(), Decode(universe, reader, type.BaseType), type.GetInterfaceImplementations().Select(h => Decode(universe, reader, reader.GetInterfaceImplementation(h).Interface)).Order(StringComparer.Ordinal).ToArray(), parameters, members));
        }
        return result.OrderBy(x => x.Assembly, StringComparer.Ordinal).ThenBy(x => x.FullName, StringComparer.Ordinal).ToList();
    }
    private static bool Accessible(MetadataReader reader, TypeDefinitionHandle handle)
    {
        var type = reader.GetTypeDefinition(handle);
        if ((type.Attributes & TypeAttributes.VisibilityMask) is not (TypeAttributes.Public or TypeAttributes.NestedPublic or TypeAttributes.NestedFamily or TypeAttributes.NestedFamORAssem)) return false;
        var parent = type.GetDeclaringType();
        return parent.IsNil || Accessible(reader, parent);
    }
    private static List<Forward> Forwarders(MetadataUniverse universe)
    {
        var result = new List<Forward>();
        foreach (var image in universe.Images)
        foreach (var handle in image.Reader.ExportedTypes)
        {
            var item = image.Reader.GetExportedType(handle);
            if (item.Implementation.Kind != HandleKind.AssemblyReference || !item.IsForwarder) continue;
            result.Add(new(Normalize(image.Name), Names.Qualified(image.Reader.GetString(item.Namespace), image.Reader.GetString(item.Name)), Normalize(image.Reader.GetString(image.Reader.GetAssemblyReference((AssemblyReferenceHandle)item.Implementation).Name))));
        }
        return result;
    }
    private static object[] TypeReferences(MetadataImage image) => image.Reader.TypeReferences.Select(h =>
    {
        var item = image.Reader.GetTypeReference(h); var scope = item.ResolutionScope;
        while (scope.Kind == HandleKind.TypeReference) scope = image.Reader.GetTypeReference((TypeReferenceHandle)scope).ResolutionScope;
        var assembly = scope.Kind == HandleKind.AssemblyReference ? image.Reader.GetString(image.Reader.GetAssemblyReference((AssemblyReferenceHandle)scope).Name) : image.Name;
        return (object)new { fullName = Names.ReferenceName(image.Reader, h), rawAssembly = assembly, normalizedAssembly = Normalize(assembly) };
    }).ToArray();
    private static HashSet<string> ReadControlScope(string path)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        return doc.RootElement.GetProperty("controls").EnumerateArray().Select(x => x.GetProperty("type").GetString()!).ToHashSet(StringComparer.Ordinal);
    }
    private static string SdkKey(ApiMember x) => $"{x.Kind}|{x.Name}|{x.Static}|{x.Type}|{string.Join(";", x.Parameters.Select(p => p.Type))}|genericArity={x.GenericParameters.Length}";
    private static string ExactKey(ApiMember x) => x.ComparisonKey + "|flags=" + x.MetadataFlags + "|constant=" + JsonSerializer.Serialize(x.Constant, Json);
    private static string Group(string name)
    {
        var last = name.LastIndexOf('.'); return last < 0 ? "(global)" : name[..last];
    }
    private static void Verify(FileGuard guard)
    {
        var info = new FileInfo(guard.Path);
        if (!info.Exists || info.Length != guard.Bytes || Hash(guard.Path) != guard.Sha256) throw new InvalidDataException("Guard mismatch: " + guard.Path);
    }
    private static string Hash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexStringLower(SHA256.HashData(stream)); }
    private static void Write(string path, object value) => File.WriteAllText(path, JsonSerializer.Serialize(value, Json) + Environment.NewLine);
    private static void WriteLines<T>(string path, IEnumerable<T> rows) { using var output = new StreamWriter(path); foreach (var row in rows) output.WriteLine(JsonSerializer.Serialize(row, Json)); }
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "System.Text.Json instantiates this manifest record through Deserialize<Inputs>.")]
    private sealed record Inputs(AssemblyGuard[] Reference, AssemblyGuard[] Candidate, FileGuard[] Evidence, string FrameworkReferenceDirectory, string ControlInventoryPath);
    private sealed record Declaration(string FullName, string Assembly, string RawAssembly, string Accessibility, bool Abstract, bool Sealed, bool Interface, string MetadataFlags, string BaseType, string[] Interfaces, GenericParameterInfo[] GenericParameters, ApiMember[] Members);
    private sealed record Forward(string Facade, string FullName, string Destination);
    private sealed record Comparison(string Type, string Assembly, string Group, bool InExisting185TypeInventory, bool ExcludedByTaskScope, bool MissingType, int ReferenceDeclarationRows, int CandidateDeclarationRows, int MissingSdkSignatureRows, int MissingExactDeclarationRows, int AdditionalExactCandidateRows, bool BaseMatches, bool InterfacesMatch, bool TypeShapeMatches, bool AssemblyOwnerMatchesOrForwarded);
    private sealed record Totals(string Name, int Types, int MissingTypes, int PresentTypes, int MissingSdkDeclarationRowsOnPresentTypes, int MissingExactDeclarationRowsOnPresentTypes, int ShapeMismatchedPresentTypes);
}
