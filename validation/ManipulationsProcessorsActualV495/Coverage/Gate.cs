#:property PublishAot=false
#:property IsAotCompatible=false
#:property EnableTrimAnalyzer=false
#:property EnableNETAnalyzers=false
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

if (args.Length != 6) throw new ArgumentException("Gate COBERTURA ACTUAL_MANIPULATIONS_DLL PAIRED_PDB PRODUCT_REPO HARNESS FRESH_EXTERNAL_RECEIPT");
string coverage = Path.GetFullPath(args[0]), dll = Path.GetFullPath(args[1]), pdbPath = Path.GetFullPath(args[2]), product = Path.GetFullPath(args[3]), harness = Path.GetFullPath(args[4]), output = Path.GetFullPath(args[5]);
void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
bool Under(string path, string root) => path == root || path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal);
Require(!File.Exists(output) && !new[] { product, harness, Path.GetDirectoryName(dll)! }.Any(root => Under(output, root)), "Fresh external coverage receipt required.");
var areas = new List<object>();
var classification = new List<object>();
var pairedDocuments = new List<object>();
var sourceHashes = new Dictionary<string, string>();
string? error = null, mvid = null, rawHash = null, dllHash = null, pdbHash = null;
object? aggregate = null, entireCollectionContext = null, callerInstrumentation = null;
string configuration = Path.Combine(harness, "localCoverage.runsettings");
const string configurationSha256 = "f692b7a412d4b937cdb9ebff01f9c87754d454f4cd60ce68c4b855fc900b2485";
bool pass = false;
try
{
    rawHash = Hash(coverage); dllHash = Hash(dll); pdbHash = Hash(pdbPath);
    Require(Hash(configuration) == configurationSha256, "Exact pinned harness-caller-only coverage configuration required.");
    string[] owners = File.ReadAllLines(Path.Combine(harness, "records/product-source-owners.txt"));
    string[] expectedOwners = [
        "src/RPF.Input.Manipulations/InertiaExpansionBehavior2D.cs",
        "src/RPF.Input.Manipulations/InertiaParameters2D.cs",
        "src/RPF.Input.Manipulations/InertiaProcessor2D.cs",
        "src/RPF.Input.Manipulations/InertiaRotationBehavior2D.cs",
        "src/RPF.Input.Manipulations/InertiaTranslationBehavior2D.cs",
        "src/RPF.Input.Manipulations/InertiaValidation.cs",
        "src/RPF.Input.Manipulations/Lazy.cs",
        "src/RPF.Input.Manipulations/Manipulation2DCompletedEventArgs.cs",
        "src/RPF.Input.Manipulations/Manipulation2DDeltaEventArgs.cs",
        "src/RPF.Input.Manipulations/Manipulation2DStartedEventArgs.cs",
        "src/RPF.Input.Manipulations/ManipulationDelta2D.cs",
        "src/RPF.Input.Manipulations/ManipulationParameters2D.cs",
        "src/RPF.Input.Manipulations/ManipulationPivot2D.cs",
        "src/RPF.Input.Manipulations/ManipulationProcessor2D.cs",
        "src/RPF.Input.Manipulations/ManipulationProcessorValidation.cs",
        "src/RPF.Input.Manipulations/ManipulationSequence.cs",
        "src/RPF.Input.Manipulations/ManipulationVelocities2D.cs",
        "src/RPF.Input.Manipulations/Manipulations2DExtensions.cs",
        "src/RPF.Input.Manipulations/PointF.cs",
        "src/RPF.Input.Manipulations/VectorF.cs"];
    string[] expectedContext = [
        "src/RPF.Input.Manipulations/Manipulator2D.cs"];
    string[] contextOwners = File.ReadAllLines(Path.Combine(harness, "records/product-context-owners.txt"));
    string[] nonExecutableOwners = File.ReadAllLines(Path.Combine(harness, "records/product-nonexecutable-owners.txt"));
    Require(owners.SequenceEqual(expectedOwners), "All twenty complete changed executable V482 owners, including internal helpers, required.");
    Require(contextOwners.SequenceEqual(expectedContext), "Only the unchanged Manipulator2D whole owner is unenforced context.");
    Require(nonExecutableOwners.SequenceEqual([
        "src/RPF.Input.Manipulations/Manipulations2D.cs"]), "Exact complete zero-executable enum owner required.");
    foreach (string owner in nonExecutableOwners) sourceHashes[owner] = Hash(Path.Combine(product, owner));
    string[] generatedDocuments = [
        "/tmp/manipulations-actual-v623/obj/Release/net10.0/RPF.Input.Manipulations.GlobalUsings.g.cs",
        "/tmp/manipulations-actual-v623/obj/Release/net10.0/.NETCoreApp,Version=v10.0.AssemblyAttributes.cs",
        "/tmp/manipulations-actual-v623/obj/Release/net10.0/RPF.Input.Manipulations.AssemblyInfo.cs"];
    string[] executableOwners = owners.Concat(contextOwners).ToArray();
    string[] knownDocuments = executableOwners.Concat(nonExecutableOwners).Concat(generatedDocuments).ToArray();
    using var pe = new PEReader(File.OpenRead(dll));
    using var symbols = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdbPath));
    var metadata = pe.GetMetadataReader(); var pdb = symbols.GetMetadataReader();
    var assembly = metadata.GetAssemblyDefinition();
    Require(metadata.GetString(assembly.Name) == "System.Windows.Input.Manipulations" && assembly.Version == new Version(10, 0, 0, 0)
        && Convert.ToHexStringLower(metadata.GetBlobBytes(assembly.PublicKey)) == "00000000000000000400000000000000", "Actual canonical Manipulations name/version/ECMA public key required.");
    mvid = metadata.GetGuid(metadata.GetModuleDefinition().Mvid).ToString();
    var cvEntry = pe.ReadDebugDirectory().Single(e => e.Type == DebugDirectoryEntryType.CodeView);
    var cv = pe.ReadCodeViewDebugDirectoryData(cvEntry);
    var id = pdb.DebugMetadataHeader!.Id;
    Require(cv.Age == 1 && cv.Guid == new Guid(id.AsSpan(0, 16)) && cvEntry.Stamp == System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(id.AsSpan(16, 4)), "Actual DLL/PDB pairing required.");
    var documents = pdb.Documents.ToDictionary(h => h, h => { var d = pdb.GetDocument(h); return (path: pdb.GetString(d.Name), checksum: Convert.ToHexStringLower(pdb.GetBlobBytes(d.Hash)), algorithm: pdb.GetGuid(d.HashAlgorithm)); });
    bool Matches(string path, string owner) => path.Replace('\\', '/') == owner || (!Path.IsPathRooted(owner) && path.Replace('\\', '/').EndsWith("/" + owner, StringComparison.Ordinal));
    string? Owner(string path) => executableOwners.SingleOrDefault(owner => Matches(path, owner));
    foreach (var doc in documents.Values)
    {
        var matched = knownDocuments.Where(owner => Matches(doc.path, owner)).ToArray();
        Require(matched.Length == 1, "Every actual paired-PDB document must match exactly one explicit new/context/generated source: " + doc.path);
        string owner = matched[0];
        sourceHashes[owner] = Hash(Path.Combine(product, owner));
        Require(doc.algorithm == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") && sourceHashes[owner] == doc.checksum, "Every paired source document requires actual SHA256 agreement: " + owner);
        pairedDocuments.Add(new { document = doc.path, owner, sha256 = doc.checksum, role = owners.Contains(owner) ? "new-whole-owner" : contextOwners.Contains(owner) ? "existing-context-owner" : nonExecutableOwners.Contains(owner) ? "new-zero-executable-enum-owner" : "generated-nonexecutable-document" });
    }
    Require(documents.Values.Select(d => knownDocuments.Single(owner => Matches(d.path, owner))).Distinct(StringComparer.Ordinal).Count() == documents.Count, "Duplicate actual PDB document mapping forbidden.");
    foreach (string owner in executableOwners)
    {
        var matches = documents.Values.Where(d => Matches(d.path, owner)).ToArray();
        Require(matches.Length == 1, "Exactly one paired PDB source document required: " + owner);
        sourceHashes[owner] = Hash(Path.Combine(product, owner));
        Require(matches[0].algorithm == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") && sourceHashes[owner] == matches[0].checksum, "Source/PDB SHA256 mismatch: " + owner);
    }
    var executable = executableOwners.ToDictionary(owner => owner, _ => new HashSet<int>());
    var methods = executableOwners.ToDictionary(owner => owner, _ => new List<object>());
    foreach (var handle in metadata.MethodDefinitions)
    {
        var definition = metadata.GetMethodDefinition(handle);
        var info = pdb.GetMethodDebugInformation(MetadataTokens.MethodDebugInformationHandle(MetadataTokens.GetRowNumber(handle)));
        var points = info.GetSequencePoints().Where(p => !p.IsHidden).ToArray();
        var methodOwners = new HashSet<string>();
        foreach (var point in points)
        {
            var document = point.Document.IsNil ? info.Document : point.Document;
            Require(!document.IsNil && documents.ContainsKey(document), "Every visible actual sequence point needs a paired source document.");
            var doc = documents[document];
            string? owner = Owner(doc.path);
            if (owner is null) throw new InvalidDataException("Every visible actual product sequence point must belong to a complete NEW executable owner or the unchanged Manipulator2D context owner; enum/generated/unknown executable source forbidden: " + doc.path);
            executable[owner].Add(point.StartLine); methodOwners.Add(owner);
        }
        foreach (string owner in methodOwners)
            methods[owner].Add(new { token = MetadataTokens.GetToken(handle), name = metadata.GetString(definition.Name), rva = definition.RelativeVirtualAddress, visibleSequencePoints = points.Length });
    }
    classification.AddRange(ScopeMetadata.Verify(metadata));
    foreach (string owner in nonExecutableOwners)
        areas.Add(new { owner, enforced = false, role = "new-zero-executable-enum-owner", scope = "whole-file", pass = (bool?)null, lines = (int?)null, coveredLines = (int?)null, branches = (int?)null, coveredBranches = (int?)null,
            executableMethods = 0, lineStatus = "N/A: PE-proven zero executable methods; no denominator fabricated", branchStatus = "N/A: PE-proven zero executable methods; no denominator fabricated", sha256 = sourceHashes[owner] });
    var xml = XDocument.Load(coverage); var root = xml.Root!;
    Require(root.Name == "coverage", "Original raw Cobertura required.");
    var callerPackages = root.Descendants("package").Where(p => p.Attribute("name")?.Value is "InertiaProcessorReferenceCaller" or "InertiaProcessorReferenceCaller.dll" or "ManipulationProcessorReferenceCaller" or "ManipulationProcessorReferenceCaller.dll" or "ManipulationsSequenceSupplementCallerV557" or "ManipulationsSequenceSupplementCallerV557.dll").ToArray();
    var callerClasses = root.Descendants("class").Where(c => (c.Attribute("name")?.Value ?? "").StartsWith("InertiaProcessorReferenceCalls", StringComparison.Ordinal)
        || (c.Attribute("name")?.Value ?? "").StartsWith("ManipulationProcessorReferenceCalls", StringComparison.Ordinal)
        || (c.Attribute("filename")?.Value.Replace('\\', '/') ?? "").EndsWith("/InertiaProcessorParityV454/GenuineCaller/Calls.cs", StringComparison.Ordinal)).ToArray();
    callerClasses = callerClasses.Concat(root.Descendants("class").Where(c => (c.Attribute("filename")?.Value.Replace('\\', '/') ?? "").EndsWith("/ManipulationProcessorParityV459/GenuineCaller/Calls.cs", StringComparison.Ordinal) || (c.Attribute("filename")?.Value.Replace('\\', '/') ?? "").EndsWith("/ManipulationsSequenceSupplementV557/GenuineCaller/Calls.cs", StringComparison.Ordinal))).Distinct().ToArray();
    int callerLines = callerPackages.Cast<XContainer>().Concat(callerClasses).SelectMany(p => p.Descendants("line")).Distinct().Count();
    callerInstrumentation = new { pass = callerPackages.Length == 0 && callerClasses.Length == 0 && callerLines == 0,
        callerPackages = callerPackages.Length, callerClasses = callerClasses.Length, instrumentedCallerLines = callerLines };
    Require(callerPackages.Length == 0 && callerClasses.Length == 0 && callerLines == 0, "Frozen genuine harness caller must have ZERO instrumented raw coverage entries/lines; no product source/member exclusion is authorized.");
    int Number(XElement element, string name)
    {
        int value = int.Parse(element.Attribute(name)?.Value ?? throw new InvalidDataException("Missing Cobertura " + name), System.Globalization.CultureInfo.InvariantCulture);
        Require(value >= 0, "Negative Cobertura count: " + name); return value;
    }
    bool Gate(int covered, int total) => total == 0 || (long)covered * 100 >= (long)total * 98;
    bool IsBranch(XElement line)
    {
        string? value = line.Attribute("branch")?.Value;
        if (value is null) return false;
        Require(value is "true" or "false" or "True" or "False", "Invalid Cobertura branch flag: " + value);
        return bool.Parse(value);
    }
    entireCollectionContext = new { enforced = false, lines = Number(root, "lines-valid"), coveredLines = Number(root, "lines-covered"), branches = Number(root, "branches-valid"), coveredBranches = Number(root, "branches-covered") };
    var classes = root.Descendants("class").ToArray();
    int scopedLines = 0, scopedCovered = 0, scopedBranches = 0, scopedBranchesCovered = 0;
    bool filePass = true;
    foreach (string owner in executableOwners)
    {
        bool enforced = owners.Contains(owner);
        string filename = Path.GetFileName(owner);
        var fileClasses = classes.Where(c => Path.GetFileName(c.Attribute("filename")?.Value.Replace('\\', '/')) == filename).ToArray();
        Require((!enforced || fileClasses.Length > 0) && fileClasses.All(c => Matches(c.Attribute("filename")!.Value, owner) || c.Attribute("filename")!.Value.Replace('\\', '/') == filename), "Unambiguous complete whole-file Cobertura mapping required: " + owner);
        var lines = fileClasses.SelectMany(c => c.Element("lines")?.Elements("line") ?? []).GroupBy(line => Number(line, "number")).ToArray();
        int[] missing = executable[owner].Except(lines.Select(group => group.Key)).Order().ToArray();
        int covered = lines.Count(group => group.Any(line => Number(line, "hits") > 0)), branches = 0, branchesCovered = 0;
        foreach (var group in lines)
        {
            foreach (var line in group.Where(IsBranch))
            {
                var match = CoveragePatterns.BranchCounts().Match(line.Attribute("condition-coverage")?.Value ?? "");
                Require(match.Success, "Strict branch fraction required: " + owner + ":" + group.Key);
                int hit = int.Parse(match.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
                int total = int.Parse(match.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture);
                Require(total > 0 && hit <= total, "Invalid branch fraction: " + owner + ":" + group.Key);
                // Count every class/line site, even when several classes map to one source line.
                branches += total; branchesCovered += hit;
            }
        }
        bool accepted = executable[owner].Count > 0 && lines.Length > 0 && missing.Length == 0 && Gate(covered, lines.Length) && Gate(branchesCovered, branches);
        if (enforced)
        {
            filePass &= accepted;
            scopedLines += lines.Length; scopedCovered += covered; scopedBranches += branches; scopedBranchesCovered += branchesCovered;
        }
        areas.Add(new { owner, enforced, role = enforced ? "new-whole-owner" : "existing-context-owner", scope = "whole-file", pass = enforced ? (bool?)accepted : null, lines = lines.Length, coveredLines = covered, branches, coveredBranches = branchesCovered, branchStatus = branches == 0 ? "N/A: no branches reported in whole executable file" : "measured", pdbExecutableStartLines = executable[owner].Order().ToArray(), missingPdbLines = missing, uncoveredLines = lines.Where(group => !group.Any(line => Number(line, "hits") > 0)).Select(group => group.Key).ToArray(), methods = methods[owner] });
    }
    bool aggregatePass = scopedLines > 0 && scopedBranches > 0 && Gate(scopedCovered, scopedLines) && Gate(scopedBranchesCovered, scopedBranches);
    aggregate = new { scope = "all-whole-new-Manipulations-files", pass = aggregatePass, lines = scopedLines, coveredLines = scopedCovered, branches = scopedBranches, coveredBranches = scopedBranchesCovered };
    Require(Hash(configuration) == configurationSha256 && Hash(coverage) == rawHash && Hash(dll) == dllHash && Hash(pdbPath) == pdbHash && sourceHashes.All(p => Hash(Path.Combine(product, p.Key)) == p.Value), "Configuration/coverage/PE/PDB/source inputs changed during gate.");
    pass = filePass && aggregatePass;
    if (!pass) error = "98% line AND branch gate failed over aggregate or one whole owner; raw report is retained unchanged.";
}
catch (Exception failure) { error = failure.ToString(); pass = false; }
Directory.CreateDirectory(Path.GetDirectoryName(output)!);
using (var file = new FileStream(output, FileMode.CreateNew))
    JsonSerializer.Serialize(file, new { pass, error, evidence = "Coverage measurement is independent of behavior acceptance; genuine exact replay requires its separate complete successful launcher receipts.", policy = ">=98% lines AND branches jointly and per whole new file, all twenty changed executable V482 owners including all internal helpers; complete paired PDB executable start lines; only unchanged Manipulator2D is unenforced context; Manipulations2D is strictly metadata-proven zero executable; every paired PDB document has actual source SHA256; only three pinned assembly exclusions are the unchanged frozen harness callers with zero raw instrumentation entries; no product filters, partial regions, exclusions or private hooks.", configuration, configurationSha256, callerInstrumentation, coverage, coverageSha256 = rawHash, dll, dllSha256 = dllHash, pdbPath, pdbSha256 = pdbHash, mvid, aggregate, entireCollectionContext, areas, classification, pairedDocuments, sources = sourceHashes }, new JsonSerializerOptions { WriteIndented = true });
Require(pass, "Coverage gate failed; complete available failure receipt and unchanged raw report retained: " + error);
Console.WriteLine("PASS: >=98% lines AND branches jointly and per whole new owner; actual paired PE/PDB/source evidence retained.");

internal static partial class CoveragePatterns
{
    [System.Text.RegularExpressions.GeneratedRegex(@"^([0-9]+(?:\.[0-9]+)?)% \(([0-9]+)/([0-9]+)\)$", System.Text.RegularExpressions.RegexOptions.CultureInvariant)]
    internal static partial System.Text.RegularExpressions.Regex BranchCounts();
}

// Identical standalone copy lives in Coverage/Gate.cs so the gate needs no product reference.
internal static class ScopeMetadata
{
    internal sealed record Classification(string type, int token, string baseType, bool isInterface, bool isEnum, bool isAbstract, bool isSealed, int declaredMethods, string executableCoverage);
    private static void Require(bool value, string message) { if (!value) throw new InvalidDataException(message); }

    internal static Classification[] Verify(MetadataReader metadata)
    {
        string TypeName(EntityHandle handle)
        {
            if (handle.IsNil) return "";
            if (handle.Kind == HandleKind.TypeReference) { var t = metadata.GetTypeReference((TypeReferenceHandle)handle); return metadata.GetString(t.Namespace) + "." + metadata.GetString(t.Name); }
            if (handle.Kind == HandleKind.TypeDefinition) { var t = metadata.GetTypeDefinition((TypeDefinitionHandle)handle); return metadata.GetString(t.Namespace) + "." + metadata.GetString(t.Name); }
            throw new InvalidDataException("Unexpected cohort metadata type handle.");
        }
        var results = new List<Classification>();
        foreach (string name in new[] { "Manipulations2D" })
        {
            string full = "System.Windows.Input.Manipulations." + name;
            var handles = metadata.TypeDefinitions.Where(h => TypeName(h) == full).ToArray();
            Require(handles.Length == 1, "Exactly one actual cohort type required: " + full);
            var handle = handles[0]; var type = metadata.GetTypeDefinition(handle);
            const bool isBase = false, isEnum = true;
            TypeAttributes flags = TypeAttributes.Public | TypeAttributes.Sealed;
            Require(type.Attributes == flags && type.GetInterfaceImplementations().Count == 0 && type.GetGenericParameters().Count == 0,
                "Exact public sealed enum metadata flags and no interfaces/generics required: " + full);
            string baseName = TypeName(type.BaseType);
            Require(baseName == "System.Enum", "Exact cohort inheritance required: " + full);
            var methods = type.GetMethods().Select(metadata.GetMethodDefinition).ToArray();
            {
                Require(methods.Length == 0 && type.GetProperties().Count == 0 && type.GetEvents().Count == 0, "Enum zero executable classification requires no declared methods, constructors, properties or events.");
                var expected = new Dictionary<string, int>(StringComparer.Ordinal) { ["None"] = 0, ["TranslateX"] = 1, ["TranslateY"] = 2, ["Translate"] = 3, ["Scale"] = 4, ["Rotate"] = 8, ["All"] = 15 };
                var fields = type.GetFields().Select(metadata.GetFieldDefinition).ToArray();
                Require(fields.Length == 8 && fields.Select(f => metadata.GetString(f.Name)).Distinct(StringComparer.Ordinal).Count() == 8, "Exact eight enum fields required.");
                foreach (var field in fields)
                {
                    string fieldName = metadata.GetString(field.Name);
                    if (fieldName == "value__")
                    {
                        Require(field.Attributes == (FieldAttributes.Public | FieldAttributes.SpecialName | FieldAttributes.RTSpecialName)
                            && metadata.GetBlobBytes(field.Signature).AsSpan().SequenceEqual(new byte[] { 0x06, 0x08 }) && field.GetDefaultValue().IsNil, "Exact public Int32 enum storage required.");
                    }
                    else
                    {
                        Require(expected.TryGetValue(fieldName, out int value) && field.Attributes == (FieldAttributes.Public | FieldAttributes.Static | FieldAttributes.Literal | FieldAttributes.HasDefault), "Exact public enum literal required: " + fieldName);
                        var signature = metadata.GetBlobReader(field.Signature);
                        Require(signature.ReadByte() == 0x06 && signature.ReadByte() == 0x11 && signature.ReadTypeHandle() == (EntityHandle)handle && signature.RemainingBytes == 0, "Enum literal must have this exact enum type.");
                        Require(!field.GetDefaultValue().IsNil, "Enum Int32 constant required.");
                        var constant = metadata.GetConstant(field.GetDefaultValue()); byte[] blob = metadata.GetBlobBytes(constant.Value);
                        Require(constant.TypeCode == ConstantTypeCode.Int32 && blob.Length == 4 && System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(blob) == value, "Exact Int32 enum constant required: " + fieldName);
                    }
                }
                int flagsAttributes = 0;
                foreach (var attributeHandle in type.GetCustomAttributes())
                {
                    var attribute = metadata.GetCustomAttribute(attributeHandle);
                    if (attribute.Constructor.Kind != HandleKind.MemberReference) continue;
                    var ctor = metadata.GetMemberReference((MemberReferenceHandle)attribute.Constructor);
                    if (TypeName(ctor.Parent) != "System.FlagsAttribute") continue;
                    Require(metadata.GetString(ctor.Name) == ".ctor" && metadata.GetBlobBytes(ctor.Signature).AsSpan().SequenceEqual(new byte[] { 0x20, 0x00, 0x01 })
                        && metadata.GetBlobBytes(attribute.Value).AsSpan().SequenceEqual(new byte[] { 0x01, 0x00, 0x00, 0x00 }), "Exact FlagsAttribute constructor/blob required.");
                    flagsAttributes++;
                }
                Require(flagsAttributes == 1, "Exactly one genuine FlagsAttribute required.");
            }
            results.Add(new(full, MetadataTokens.GetToken(handle), baseName, false, isEnum, isBase, !isBase, methods.Length,
                "N/A: metadata-proven zero executable methods; source retained; no fabricated line/branch measurement or exclusion of compiled code."));
        }
        return results.ToArray();
    }
}
