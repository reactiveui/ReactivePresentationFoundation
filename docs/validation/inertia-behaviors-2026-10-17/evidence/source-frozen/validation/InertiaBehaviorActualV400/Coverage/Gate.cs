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
object? aggregate = null, entireCollectionContext = null;
bool pass = false;
try
{
    rawHash = Hash(coverage); dllHash = Hash(dll); pdbHash = Hash(pdbPath);
    string[] owners = File.ReadAllLines(Path.Combine(harness, "records/product-source-owners.txt"));
    string[] expectedOwners = [
        "src/RPF.Input.Manipulations/InertiaParameters2D.cs",
        "src/RPF.Input.Manipulations/InertiaExpansionBehavior2D.cs",
        "src/RPF.Input.Manipulations/InertiaRotationBehavior2D.cs",
        "src/RPF.Input.Manipulations/InertiaTranslationBehavior2D.cs",
        "src/RPF.Input.Manipulations/InertiaValidation.cs"];
    string[] contextOwners = File.ReadAllLines(Path.Combine(harness, "records/product-context-owners.txt"));
    Require(owners.SequenceEqual(expectedOwners), "Exactly all five complete new inertia owners, including the internal base constructor and validation helper, required.");
    Require(contextOwners.SequenceEqual(new[] { "src/RPF.Input.Manipulations/Manipulator2D.cs" }), "Only the accepted pre-existing whole Manipulator2D file may be executable context.");
    string[] generatedDocuments = [
        "src/RPF.Input.Manipulations/obj/Release/net10.0/RPF.Input.Manipulations.GlobalUsings.g.cs",
        "src/RPF.Input.Manipulations/obj/Release/net10.0/.NETCoreApp,Version=v10.0.AssemblyAttributes.cs",
        "src/RPF.Input.Manipulations/obj/Release/net10.0/RPF.Input.Manipulations.AssemblyInfo.cs"];
    string[] executableOwners = owners.Concat(contextOwners).ToArray();
    string[] knownDocuments = executableOwners.Concat(generatedDocuments).ToArray();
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
    bool Matches(string path, string owner) => path.Replace('\\', '/') == owner || path.Replace('\\', '/').EndsWith("/" + owner, StringComparison.Ordinal);
    string? Owner(string path) => executableOwners.SingleOrDefault(owner => Matches(path, owner));
    foreach (var doc in documents.Values)
    {
        var matched = knownDocuments.Where(owner => Matches(doc.path, owner)).ToArray();
        Require(matched.Length == 1, "Every actual paired-PDB document must match exactly one explicit new/context/generated source: " + doc.path);
        string owner = matched[0];
        sourceHashes[owner] = Hash(Path.Combine(product, owner));
        Require(doc.algorithm == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") && sourceHashes[owner] == doc.checksum, "Every paired source document requires actual SHA256 agreement: " + owner);
        pairedDocuments.Add(new { document = doc.path, owner, sha256 = doc.checksum, role = owners.Contains(owner) ? "new-whole-owner" : contextOwners.Contains(owner) ? "existing-context-owner" : "generated-nonexecutable-document" });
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
            if (owner is null) throw new InvalidDataException("Every visible actual product sequence point must belong to a complete NEW owner or the sole declared OLD context owner; generated/unknown executable source forbidden: " + doc.path);
            executable[owner].Add(point.StartLine); methodOwners.Add(owner);
        }
        foreach (string owner in methodOwners)
            methods[owner].Add(new { token = MetadataTokens.GetToken(handle), name = metadata.GetString(definition.Name), rva = definition.RelativeVirtualAddress, visibleSequencePoints = points.Length });
    }
    string TypeName(EntityHandle handle)
    {
        if (handle.IsNil) return "";
        if (handle.Kind == HandleKind.TypeReference) { var type = metadata.GetTypeReference((TypeReferenceHandle)handle); return metadata.GetString(type.Namespace) + "." + metadata.GetString(type.Name); }
        if (handle.Kind == HandleKind.TypeDefinition) { var type = metadata.GetTypeDefinition((TypeDefinitionHandle)handle); return metadata.GetString(type.Namespace) + "." + metadata.GetString(type.Name); }
        if (handle.Kind == HandleKind.TypeSpecification) return "TypeSpecification:" + Convert.ToHexStringLower(metadata.GetBlobBytes(metadata.GetTypeSpecification((TypeSpecificationHandle)handle).Signature));
        throw new InvalidDataException("Unexpected type handle.");
    }
    string[] publicTypes = ["InertiaParameters2D", "InertiaExpansionBehavior2D", "InertiaRotationBehavior2D", "InertiaTranslationBehavior2D"];
    foreach (string name in publicTypes)
    {
        string fullName = "System.Windows.Input.Manipulations." + name;
        var handles = metadata.TypeDefinitions.Where(h => TypeName(h) == fullName).ToArray();
        Require(handles.Length == 1, "Exactly one actual PE public cohort type required: " + fullName);
        var type = metadata.GetTypeDefinition(handles[0]);
        bool isInterface = (type.Attributes & TypeAttributes.Interface) != 0;
        bool isEnum = TypeName(type.BaseType) == "System.Enum";
        Require((type.Attributes & TypeAttributes.VisibilityMask) == TypeAttributes.Public && !isInterface && !isEnum, "Actual PE public class/struct classification required.");
        bool isBase = name == "InertiaParameters2D";
        bool isAbstract = (type.Attributes & TypeAttributes.Abstract) != 0, isSealed = (type.Attributes & TypeAttributes.Sealed) != 0;
        Require(TypeName(type.BaseType) == (isBase ? "System.Object" : "System.Windows.Input.Manipulations.InertiaParameters2D"), "Actual inertia class inheritance required.");
        Require(isBase ? isAbstract && !isSealed : isSealed && !isAbstract, "Actual inertia abstract base / sealed behaviors required.");
        if (isBase)
        {
            var constructors = type.GetMethods().Select(metadata.GetMethodDefinition).Where(m => metadata.GetString(m.Name) == ".ctor").ToArray();
            Require(constructors.Length == 1 && (constructors[0].Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Assembly, "The complete internal base constructor must exist; no declaration exclusion.");
        }
        classification.Add(new { type = fullName, token = MetadataTokens.GetToken(handles[0]), baseType = TypeName(type.BaseType), isInterface, isEnum, isAbstract, isSealed, implementedInterfaces = type.GetInterfaceImplementations().Select(h => TypeName(metadata.GetInterfaceImplementation(h).Interface)).ToArray(), executableCoverage = "Every visible method in the complete new owner remains enforced, including base internal constructor; no interface/enum/abstract declaration exclusion." });
    }
    var xml = XDocument.Load(coverage); var root = xml.Root!;
    Require(root.Name.LocalName == "coverage", "Raw unfiltered Cobertura required.");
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
    Require(Hash(coverage) == rawHash && Hash(dll) == dllHash && Hash(pdbPath) == pdbHash && sourceHashes.All(p => Hash(Path.Combine(product, p.Key)) == p.Value), "Coverage/PE/PDB/source inputs changed during gate.");
    pass = filePass && aggregatePass;
    if (!pass) error = "98% line AND branch gate failed over aggregate or one whole owner; raw report is retained unchanged.";
}
catch (Exception failure) { error = failure.ToString(); pass = false; }
Directory.CreateDirectory(Path.GetDirectoryName(output)!);
using (var file = new FileStream(output, FileMode.CreateNew))
    JsonSerializer.Serialize(file, new { pass, error, evidence = "Coverage measurement is independent of behavior acceptance; genuine exact replay requires its separate complete successful launcher receipts.", policy = ">=98% lines AND branches jointly and per whole new file, all five complete new owners including internal base constructor and all support; complete paired PDB executable start lines; sole pre-existing Manipulator2D owner is explicitly unenforced context; every paired PDB document has actual source SHA256; no unknown executable documents, filters, partial regions, exclusions or private hooks.", coverage, coverageSha256 = rawHash, dll, dllSha256 = dllHash, pdbPath, pdbSha256 = pdbHash, mvid, aggregate, entireCollectionContext, areas, classification, pairedDocuments, sources = sourceHashes }, new JsonSerializerOptions { WriteIndented = true });
Require(pass, "Coverage gate failed; complete available failure receipt and unchanged raw report retained: " + error);
Console.WriteLine("PASS: >=98% lines AND branches jointly and per whole new owner; actual paired PE/PDB/source evidence retained.");

internal static partial class CoveragePatterns
{
    [System.Text.RegularExpressions.GeneratedRegex(@"^([0-9]+(?:\.[0-9]+)?)% \(([0-9]+)/([0-9]+)\)$", System.Text.RegularExpressions.RegexOptions.CultureInvariant)]
    internal static partial System.Text.RegularExpressions.Regex BranchCounts();
}
