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

if (args.Length != 6) throw new ArgumentException("Gate COBERTURA ACTUAL_RIBBON_DLL PAIRED_PDB PRODUCT_REPO HARNESS FRESH_RECEIPT");
string coverage = Path.GetFullPath(args[0]), dll = Path.GetFullPath(args[1]), pdbPath = Path.GetFullPath(args[2]), product = Path.GetFullPath(args[3]), harness = Path.GetFullPath(args[4]), output = Path.GetFullPath(args[5]);
string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
void Require(bool value, string text) { if (!value) throw new InvalidOperationException(text); }
Require(Hash(Path.Combine(harness, "records/product-source-owners.txt")) == "a3f23f5b3e65646a763d77e606f9c44ce1786c5081b1561ac03257df4f40b62f", "Pinned two whole new Ribbon owners required.");
string[] owners = File.ReadAllLines(Path.Combine(harness, "records/product-source-owners.txt"));
const string enumOwner = "src/RPF.Ribbon/RibbonControlLengthUnitType.cs";
string[] allOwners = owners.Append(enumOwner).ToArray();
using var pe = new PEReader(File.OpenRead(dll));
using var symbols = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdbPath));
var metadata = pe.GetMetadataReader(); var pdb = symbols.GetMetadataReader();
Require(metadata.GetString(metadata.GetAssemblyDefinition().Name) == "System.Windows.Controls.Ribbon", "Actual System.Windows.Controls.Ribbon PE required.");
var cvEntry = pe.ReadDebugDirectory().Single(e => e.Type == DebugDirectoryEntryType.CodeView);
var cv = pe.ReadCodeViewDebugDirectoryData(cvEntry);
Require(cv.Age == 1 && cv.Guid == new Guid(pdb.DebugMetadataHeader!.Id.AsSpan(0, 16)) && cvEntry.Stamp == System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(pdb.DebugMetadataHeader.Id.AsSpan(16, 4)), "Actual DLL/PDB pair mismatch.");
var documents = pdb.Documents.ToDictionary(h => h, h => { var d = pdb.GetDocument(h); return (path: pdb.GetString(d.Name), checksum: Convert.ToHexStringLower(pdb.GetBlobBytes(d.Hash)), algorithm: pdb.GetGuid(d.HashAlgorithm)); });
var executable = allOwners.ToDictionary(p => p, _ => new HashSet<int>(), StringComparer.Ordinal);
var methods = allOwners.ToDictionary(p => p, _ => new List<object>(), StringComparer.Ordinal);
string? Owner(string document) => allOwners.SingleOrDefault(p => document.Replace('\\', '/').EndsWith("/" + p, StringComparison.Ordinal) || document.Replace('\\', '/') == p);
foreach (string owner in allOwners)
{
    int count = documents.Values.Count(d => Owner(d.path) == owner);
    Require(owner == enumOwner ? count <= 1 : count == 1, "Unique actual source/PDB document required: " + owner);
}
foreach (var item in documents.Values)
{
    string? owner = Owner(item.path);
    if (owner is null) continue;
    Require(item.algorithm == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") && Hash(Path.Combine(product, owner)) == item.checksum, "Actual source/PDB SHA256 disagreement: " + owner);
}
int enumPdbOwnedMethods = 0;
foreach (var handle in metadata.MethodDefinitions)
{
    var method = metadata.GetMethodDefinition(handle);
    var info = pdb.GetMethodDebugInformation(MetadataTokens.MethodDebugInformationHandle(MetadataTokens.GetRowNumber(handle)));
    var points = info.GetSequencePoints().Where(p => !p.IsHidden).ToArray();
    if ((!info.Document.IsNil && Owner(documents[info.Document].path) == enumOwner)
        || info.GetSequencePoints().Any(p => !p.Document.IsNil && Owner(documents[p.Document].path) == enumOwner)) enumPdbOwnedMethods++;
    foreach (var point in points)
    {
        var document = point.Document.IsNil ? info.Document : point.Document;
        if (document.IsNil || !documents.TryGetValue(document, out var doc)) continue;
        string? owner = Owner(doc.path);
        if (owner is not null) executable[owner].Add(point.StartLine);
    }
    foreach (string owner in points.Select(p => p.Document.IsNil ? info.Document : p.Document).Where(h => !h.IsNil).Select(h => Owner(documents[h].path)).OfType<string>().Distinct())
        methods[owner].Add(new { name = metadata.GetString(method.Name), rva = method.RelativeVirtualAddress, visibleSequencePoints = points.Length });
}
var enumTypes = metadata.TypeDefinitions.Where(h => { var t = metadata.GetTypeDefinition(h); return metadata.GetString(t.Namespace) == "System.Windows.Controls.Ribbon" && metadata.GetString(t.Name) == "RibbonControlLengthUnitType"; }).ToArray();
Require(enumTypes.Length == 1, "Exactly one actual RibbonControlLengthUnitType PE definition required.");
var enumType = metadata.GetTypeDefinition(enumTypes[0]);
Require(enumType.BaseType.Kind == HandleKind.TypeReference, "Actual enum must derive from System.Enum.");
var enumBase = metadata.GetTypeReference((TypeReferenceHandle)enumType.BaseType);
Require(metadata.GetString(enumBase.Namespace) == "System" && metadata.GetString(enumBase.Name) == "Enum", "Actual enum must derive from System.Enum.");
int enumPeOwnedMethods = enumType.GetMethods().Count;
bool enumNotApplicable = enumPeOwnedMethods == 0 && enumPdbOwnedMethods == 0 && executable[enumOwner].Count == 0 && methods[enumOwner].Count == 0;
Require(enumNotApplicable, "Enum N/A requires actual PE zero owned methods and paired PDB zero owned methods/visible points.");
var xml = XDocument.Load(coverage); var root = xml.Root!;
int Number(XElement element, string name) => int.Parse(element.Attribute(name)?.Value ?? throw new InvalidDataException("Missing Cobertura " + name), System.Globalization.CultureInfo.InvariantCulture);
int globalLines = Number(root, "lines-valid"), globalCovered = Number(root, "lines-covered"), globalBranches = Number(root, "branches-valid"), globalBranchesCovered = Number(root, "branches-covered");
bool Gate(int covered, int total) => total == 0 || (long)covered * 100 >= (long)total * 98;
var classes = root.Descendants("class").ToArray(); var areas = new List<object>();
int scopedLines = 0, scopedCovered = 0, scopedBranches = 0, scopedBranchesCovered = 0;
bool pass = enumNotApplicable;
bool IsBranch(XElement line)
{
    string? value = line.Attribute("branch")?.Value;
    if (value is null) return false; // Cobertura defaults an omitted branch attribute to false.
    Require(value == value.Trim() && bool.TryParse(value, out _), "Invalid Cobertura branch boolean: " + value);
    return bool.Parse(value);
}
foreach (string owner in owners) Measure(owner);
bool scopedGlobalPass = scopedLines > 0 && scopedBranches > 0 && Gate(scopedCovered, scopedLines) && Gate(scopedBranchesCovered, scopedBranches);
pass &= scopedGlobalPass;
void Measure(string owner)
{
    string filename = Path.GetFileName(owner);
    var fileClasses = classes.Where(c => Path.GetFileName(c.Attribute("filename")?.Value.Replace('\\', '/')) == filename).ToArray();
    var lines = fileClasses.SelectMany(c => c.Element("lines")?.Elements("line") ?? []).GroupBy(l => Number(l, "number")).ToArray();
    var pdbLines = executable[owner];
    var missing = pdbLines.Except(lines.Select(g => g.Key)).Order().ToArray();
    int total = lines.Length, covered = lines.Count(g => g.Any(l => Number(l, "hits") > 0)), branches = 0, branchesCovered = 0;
    foreach (var line in lines)
    {
        var counts = line.Where(IsBranch).Select(l =>
        {
            string text = l.Attribute("condition-coverage")?.Value ?? "";
            int opening = text.IndexOf('('), closing = text.IndexOf(')');
            Require(opening >= 0 && closing > opening, "Missing exact Cobertura branch counts: " + owner + ":" + line.Key);
            string[] fraction = text[(opening + 1)..closing].Split('/');
            Require(fraction.Length == 2, "Invalid exact Cobertura branch counts: " + owner + ":" + line.Key);
            int siteCovered = int.Parse(fraction[0], System.Globalization.CultureInfo.InvariantCulture);
            int siteTotal = int.Parse(fraction[1], System.Globalization.CultureInfo.InvariantCulture);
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
    areas.Add(new { owner, scope = "whole-file", pass = accepted, lines = total, coveredLines = covered, branches, coveredBranches = branchesCovered, pdbExecutableStartLines = pdbLines.Order().ToArray(), missingPdbLines = missing, uncoveredLines = lines.Where(g => !g.Any(l => Number(l, "hits") > 0)).Select(g => g.Key).ToArray(), methods = methods[owner] });
}
using (var file = new FileStream(output, FileMode.CreateNew)) JsonSerializer.Serialize(file, new { pass, policy = "Single full unfiltered Cobertura retained unchanged; >=98% lines AND branches over the aggregate of both whole new Ribbon files, and separately for each file. Entire collection root counts are context only. Paired source checksums and complete executable sequence-start lines required. Enum N/A requires zero owned methods proven from the actual PE and paired PDB.", coverage, coverageSha256 = Hash(coverage), dll, dllSha256 = Hash(dll), pdbPath, pdbSha256 = Hash(pdbPath), mvid = metadata.GetGuid(metadata.GetModuleDefinition().Mvid), global = new { scope = "both-whole-new-Ribbon-files", pass = scopedGlobalPass, globalLines = scopedLines, globalCovered = scopedCovered, globalBranches = scopedBranches, globalBranchesCovered = scopedBranchesCovered }, entireCollectionContext = new { enforced = false, globalLines, globalCovered, globalBranches, globalBranchesCovered }, areas, enumProof = new { owner = enumOwner, notApplicable = enumNotApplicable, peOwnedMethods = enumPeOwnedMethods, pdbOwnedMethods = enumPdbOwnedMethods, executableStartLines = executable[enumOwner].Order().ToArray(), sourceSha256 = Hash(Path.Combine(product, enumOwner)), pdbDocumentCount = documents.Values.Count(d => Owner(d.path) == enumOwner) }, sources = allOwners.ToDictionary(p => p, p => Hash(Path.Combine(product, p))) }, new JsonSerializerOptions { WriteIndented = true });
Require(pass, "98% full-file/global line AND branch coverage gate failed; complete receipt and raw Cobertura retained.");
Console.WriteLine("PASS: 98% line and branch gates over the full scoped aggregate and each whole new Ribbon file.");
