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

if (args.Length != 6) throw new ArgumentException("Gate COBERTURA ACTUAL_PC_DLL PAIRED_PDB PRODUCT_REPO HARNESS FRESH_RECEIPT");
string coverage = Path.GetFullPath(args[0]), dll = Path.GetFullPath(args[1]), pdbPath = Path.GetFullPath(args[2]), product = Path.GetFullPath(args[3]), harness = Path.GetFullPath(args[4]), output = Path.GetFullPath(args[5]);
string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
void Require(bool value, string text) { if (!value) throw new InvalidOperationException(text); }
string[] owners = File.ReadAllLines(Path.Combine(harness, "records/product-source-owners.txt"));
Require(owners.SequenceEqual(new[] { "src/RPF.PresentationCore/Media/Int32CollectionConverter.cs", "src/RPF.PresentationCore/Media/Converters/Int32CollectionValueSerializer.cs" }), "Exactly both whole new PC owners required.");
const string collectionOwner = "src/RPF.PresentationCore/Media3D/Int32Collection.cs";
using var pe = new PEReader(File.OpenRead(dll));
using var symbols = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdbPath));
var metadata = pe.GetMetadataReader(); var pdb = symbols.GetMetadataReader();
Require(metadata.GetString(metadata.GetAssemblyDefinition().Name) == "PresentationCore", "Actual PresentationCore PE required.");
var cvEntry = pe.ReadDebugDirectory().Single(e => e.Type == DebugDirectoryEntryType.CodeView);
var cv = pe.ReadCodeViewDebugDirectoryData(cvEntry);
Require(cv.Age == 1 && cv.Guid == new Guid(pdb.DebugMetadataHeader!.Id.AsSpan(0, 16)) && cvEntry.Stamp == System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(pdb.DebugMetadataHeader.Id.AsSpan(16, 4)), "Actual DLL/PDB pair mismatch.");
var documents = pdb.Documents.ToDictionary(h => h, h => { var d = pdb.GetDocument(h); return (path: pdb.GetString(d.Name), checksum: Convert.ToHexStringLower(pdb.GetBlobBytes(d.Hash)), algorithm: pdb.GetGuid(d.HashAlgorithm)); });
var executable = owners.ToDictionary(p => p, _ => new HashSet<int>(), StringComparer.Ordinal);
var methods = owners.ToDictionary(p => p, _ => new List<object>(), StringComparer.Ordinal);
var collectionExecutable = new HashSet<int>();
string? Owner(string document) => owners.SingleOrDefault(p => document.Replace('\\', '/').EndsWith("/" + p, StringComparison.Ordinal) || document.Replace('\\', '/') == p);
bool Matches(string document, string owner) => document.Replace('\\', '/') == owner || document.Replace('\\', '/').EndsWith("/" + owner, StringComparison.Ordinal);
foreach (string owner in owners.Append(collectionOwner))
    Require(documents.Values.Count(d => Matches(d.path, owner)) == 1, "Exactly one paired source/PDB document required: " + owner);
foreach (var item in documents.Values)
{
    string? owner = Owner(item.path) ?? (Matches(item.path, collectionOwner) ? collectionOwner : null);
    if (owner is null) continue;
    Require(item.algorithm == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") && Hash(Path.Combine(product, owner)) == item.checksum, "Actual source/PDB SHA256 disagreement: " + owner);
}
foreach (var handle in metadata.MethodDefinitions)
{
    var method = metadata.GetMethodDefinition(handle);
    var info = pdb.GetMethodDebugInformation(MetadataTokens.MethodDebugInformationHandle(MetadataTokens.GetRowNumber(handle)));
    var points = info.GetSequencePoints().Where(p => !p.IsHidden).ToArray();
    foreach (var point in points)
    {
        var document = point.Document.IsNil ? info.Document : point.Document;
        if (document.IsNil || !documents.TryGetValue(document, out var doc)) continue;
        string? owner = Owner(doc.path);
        if (owner is not null) executable[owner].Add(point.StartLine);
        if (Matches(doc.path, collectionOwner))
            foreach (int line in Enumerable.Range(point.StartLine, point.EndLine - point.StartLine + 1)) collectionExecutable.Add(line);
    }
    foreach (string owner in points.Select(p => p.Document.IsNil ? info.Document : p.Document).Where(h => !h.IsNil).Select(h => Owner(documents[h].path)).OfType<string>().Distinct())
        methods[owner].Add(new { name = metadata.GetString(method.Name), rva = method.RelativeVirtualAddress, visibleSequencePoints = points.Length });
}
var xml = XDocument.Load(coverage); var root = xml.Root!;
Require(root.Name.LocalName == "coverage", "Raw Cobertura coverage root required.");
int Number(XElement element, string name) => int.Parse(element.Attribute(name)?.Value ?? throw new InvalidDataException("Missing Cobertura " + name), System.Globalization.CultureInfo.InvariantCulture);
int globalLines = Number(root, "lines-valid"), globalCovered = Number(root, "lines-covered"), globalBranches = Number(root, "branches-valid"), globalBranchesCovered = Number(root, "branches-covered");
bool Gate(int covered, int total) => total == 0 || (long)covered * 100 >= (long)total * 98;
var classes = root.Descendants("class").ToArray(); var areas = new List<object>();
int scopedLines = 0, scopedCovered = 0, scopedBranches = 0, scopedBranchesCovered = 0;
bool pass = true;
bool IsBranch(XElement line)
{
    string? value = line.Attribute("branch")?.Value;
    if (value is null) return false; // Cobertura defaults an omitted branch attribute to false.
    Require(value is "true" or "false" or "True" or "False", "Invalid Cobertura branch boolean: " + value);
    return bool.Parse(value);
}
foreach (string owner in owners) Measure(owner, null, "whole-file");
bool scopedGlobalPass = scopedLines > 0 && scopedBranches > 0 && Gate(scopedCovered, scopedLines) && Gate(scopedBranchesCovered, scopedBranches);
pass &= scopedGlobalPass;
void Measure(string owner, HashSet<int>? selected, string scope)
{
    string filename = Path.GetFileName(owner);
    var fileClasses = classes.Where(c => Path.GetFileName(c.Attribute("filename")?.Value.Replace('\\', '/')) == filename).ToArray();
    Require(fileClasses.Length > 0 && fileClasses.All(c => Matches(c.Attribute("filename")!.Value, owner) || c.Attribute("filename")!.Value.Replace('\\', '/') == filename), "Complete whole-file Cobertura mapping required: " + owner);
    var lines = fileClasses.SelectMany(c => c.Element("lines")?.Elements("line") ?? []).Where(l => selected is null || selected.Contains(Number(l, "number"))).GroupBy(l => Number(l, "number")).ToArray();
    var pdbLines = selected ?? executable[owner];
    var missing = pdbLines.Except(lines.Select(g => g.Key)).Order().ToArray();
    int total = lines.Length, covered = lines.Count(g => g.Any(l => Number(l, "hits") > 0)), branches = 0, branchesCovered = 0;
    foreach (var line in lines)
    {
        var counts = line.Where(IsBranch).Select(l =>
        {
            string text = l.Attribute("condition-coverage")?.Value ?? "";
            var match = CoveragePatterns.BranchCounts().Match(text);
            Require(match.Success, "Missing strict exact Cobertura branch counts: " + owner + ":" + line.Key);
            int siteCovered = int.Parse(match.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
            int siteTotal = int.Parse(match.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture);
            Require(siteTotal > 0 && siteCovered >= 0 && siteCovered <= siteTotal, "Invalid exact Cobertura branch count range: " + owner + ":" + line.Key);
            return (covered: siteCovered, total: siteTotal);
        }).ToArray();
        // Different generated classes can own distinct branch sites on the same source line.
        // Preserve every reported site; merging to the best-hit class would hide uncovered branches.
        branches += counts.Sum(c => c.total);
        branchesCovered += counts.Sum(c => c.covered);
    }
    bool accepted = pdbLines.Count > 0 && total > 0 && missing.Length == 0 && Gate(covered, total) && Gate(branchesCovered, branches);
    pass &= accepted;
    scopedLines += total; scopedCovered += covered; scopedBranches += branches; scopedBranchesCovered += branchesCovered;
    areas.Add(new { owner, scope, pass = accepted, lines = total, coveredLines = covered, branches, coveredBranches = branchesCovered, pdbExecutableStartLines = pdbLines.Order().ToArray(), missingPdbLines = missing, uncoveredLines = lines.Where(g => !g.Any(l => Number(l, "hits") > 0)).Select(g => g.Key).ToArray(), methods = methods[owner] });
}
string[] collectionSource = File.ReadAllLines(Path.Combine(product, collectionOwner));
string[] expectedDeclarations = ["[System.ComponentModel.TypeConverterAttribute(typeof(Int32CollectionConverter))]", "[System.Windows.Markup.ValueSerializerAttribute(typeof(System.Windows.Media.Converters.Int32CollectionValueSerializer))]"];
int[] declarationLines = expectedDeclarations.Select(text =>
{
    var matches = collectionSource.Select((line, index) => (line, number: index + 1)).Where(p => p.line == text).ToArray();
    Require(matches.Length == 1, "Exactly the two expected existing-collection attribute declarations required: " + text);
    return matches[0].number;
}).ToArray();
Require(declarationLines[1] == declarationLines[0] + 1 && !declarationLines.Any(collectionExecutable.Contains), "Both collection attributes must be declaration-only with no overlapping visible executable sequence point.");
string TypeName(EntityHandle handle)
{
    if (handle.Kind == HandleKind.TypeReference) { var type = metadata.GetTypeReference((TypeReferenceHandle)handle); return metadata.GetString(type.Namespace) + "." + metadata.GetString(type.Name); }
    if (handle.Kind == HandleKind.TypeDefinition) { var type = metadata.GetTypeDefinition((TypeDefinitionHandle)handle); return metadata.GetString(type.Namespace) + "." + metadata.GetString(type.Name); }
    throw new InvalidDataException("Unexpected attribute constructor owner kind.");
}
var collectionTypes = metadata.TypeDefinitions.Where(h => TypeName(h) == "System.Windows.Media.Int32Collection").ToArray();
Require(collectionTypes.Length == 1, "Actual PE must own the existing collection type.");
string AttributeName(CustomAttributeHandle handle)
{
    var constructor = metadata.GetCustomAttribute(handle).Constructor;
    return TypeName(constructor.Kind == HandleKind.MemberReference ? metadata.GetMemberReference((MemberReferenceHandle)constructor).Parent : metadata.GetMethodDefinition((MethodDefinitionHandle)constructor).GetDeclaringType());
}
var collectionAttributes = metadata.GetTypeDefinition(collectionTypes[0]).GetCustomAttributes().ToArray();
var actualAttributes = collectionAttributes.Select(AttributeName).ToArray();
foreach (string name in new[] { "System.ComponentModel.TypeConverterAttribute", "System.Windows.Markup.ValueSerializerAttribute" })
    Require(actualAttributes.Count(a => a == name) == 1, "Exactly one actual PE collection discovery attribute required: " + name);
foreach (var expected in new[] { (attribute: "System.ComponentModel.TypeConverterAttribute", type: "System.Windows.Media.Int32CollectionConverter"), (attribute: "System.Windows.Markup.ValueSerializerAttribute", type: "System.Windows.Media.Converters.Int32CollectionValueSerializer") })
{
    var handle = collectionAttributes.Single(h => AttributeName(h) == expected.attribute);
    var blob = metadata.GetBlobReader(metadata.GetCustomAttribute(handle).Value);
    Require(blob.ReadUInt16() == 1 && blob.ReadSerializedString()?.Split(',')[0] == expected.type && blob.ReadUInt16() == 0 && blob.RemainingBytes == 0, "Actual PE discovery attribute must reference the expected public conversion type: " + expected.attribute);
}
var declarationOnlyAttributes = new { owner = collectionOwner, status = "N/A", reason = "Two existing-collection metadata declarations only; actual PE has both discovery attributes, paired PDB/source SHA256 matches, neither declaration overlaps a visible executable sequence point.", lines = declarationLines, actualAttributes, collectionExecutableLines = collectionExecutable.Order().ToArray(), sourceSha256 = Hash(Path.Combine(product, collectionOwner)) };
using (var file = new FileStream(output, FileMode.CreateNew)) JsonSerializer.Serialize(file, new { pass, policy = "Single full unfiltered Cobertura retained unchanged; >=98% lines AND branches over the aggregate of both whole new PC files, and separately for each file. Entire collection root counts are context only. Paired source checksums and complete executable sequence-start lines required.", coverage, coverageSha256 = Hash(coverage), dll, dllSha256 = Hash(dll), pdbPath, pdbSha256 = Hash(pdbPath), mvid = metadata.GetGuid(metadata.GetModuleDefinition().Mvid), global = new { scope = "both-whole-new-PC-files", pass = scopedGlobalPass, globalLines = scopedLines, globalCovered = scopedCovered, globalBranches = scopedBranches, globalBranchesCovered = scopedBranchesCovered }, entireCollectionContext = new { enforced = false, globalLines, globalCovered, globalBranches, globalBranchesCovered }, areas, declarationOnlyAttributes, sources = owners.Append(collectionOwner).ToDictionary(p => p, p => Hash(Path.Combine(product, p))) }, new JsonSerializerOptions { WriteIndented = true });
Require(pass, "98% full-file/global line AND branch coverage gate failed; complete receipt and raw Cobertura retained.");
Console.WriteLine("PASS: 98% line and branch gates over the full scoped aggregate and each whole new PC file.");

internal static partial class CoveragePatterns
{
    [System.Text.RegularExpressions.GeneratedRegex(@"^([0-9]+(?:\.[0-9]+)?)% \(([0-9]+)/([0-9]+)\)$", System.Text.RegularExpressions.RegexOptions.CultureInvariant)]
    internal static partial System.Text.RegularExpressions.Regex BranchCounts();
}
