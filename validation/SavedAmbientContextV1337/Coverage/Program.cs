using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using ChangedCodeCoverage;

if (args.Length != 5) throw new ArgumentException("Coverage COBERTURA PRODUCT_REPO SYSTEM_XAML_DLL SYSTEM_XAML_PDB FRESH_RECEIPT");
string report = Path.GetFullPath(args[0]), root = Path.GetFullPath(args[1]), dll = Path.GetFullPath(args[2]), pdb = Path.GetFullPath(args[3]), receipt = Path.GetFullPath(args[4]);
if (File.Exists(receipt)) throw new InvalidDataException("Fresh receipt required.");
using var pe = new PEReader(File.OpenRead(dll));
var metadata = pe.GetMetadataReader();
using var symbols = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
var debug = symbols.GetMetadataReader();
var codeView = pe.ReadDebugDirectory().Where(e => e.Type == DebugDirectoryEntryType.CodeView).Select(pe.ReadCodeViewDebugDirectoryData).Single();
if (new Guid(debug.DebugMetadataHeader!.Id.AsSpan(0, 16)) != codeView.Guid) throw new InvalidDataException("DLL/PDB identity mismatch.");
var changed = new Dictionary<string, string[]>(StringComparer.Ordinal)
{
    ["XamlObjectWriter.Ambient.cs"] = [],
    ["XamlObjectWriter.SavedContext.cs"] = [],
    ["XamlObjectWriter.Services.cs"] = [".ctor", "Create", "get_BaseUri", "set_BaseUri", "GetService", "GetXamlObjectWriter"],
    // Select the entire partial, including GetNamespacePrefixes' generated iterator methods.
    ["XamlObjectWriter.ServiceNames.cs"] = [],
    ["XamlObjectWriter.Directives.cs"] = ["AssignDirective"],
    ["XamlObjectWriter.cs"] = ["ResetNamespaces"],
    ["XamlObjectWriter.Completion.cs"] = ["ProvideValue"],
    ["XamlObjectWriter.Values.cs"] = ["ConvertValue"],
    ["XamlObjectWriter.TypeConverters.cs"] = ["ConvertMemberValue"],
    ["XamlObjectWriter.Deferring.cs"] = ["CompleteDeferredMember"],
};
var selected = new List<SelectedFile>();
var expected = new Dictionary<string, HashSet<int>>();
var methodNames = new List<string>();
foreach (var entry in changed)
{
    var source = Path.Combine(root, "src/RPF.System.Xaml", entry.Key);
    var documentHandle = debug.Documents.Single(h => debug.GetString(debug.GetDocument(h).Name) == source);
    var document = debug.GetDocument(documentHandle);
    if (debug.GetGuid(document.HashAlgorithm) != new Guid("8829d00f-11b8-4213-878b-770e8597ac16") || !debug.GetBlobBytes(document.Hash).SequenceEqual(SHA256.HashData(File.ReadAllBytes(source)))) throw new InvalidDataException("PDB/source checksum mismatch: " + source);
    var lines = new HashSet<int>();
    var ranges = new List<LineRange>();
    var foundNames = new HashSet<string>();
    foreach (var handle in metadata.MethodDefinitions)
    {
        var method = metadata.GetMethodDefinition(handle);
        var name = metadata.GetString(method.Name);
        var points = debug.GetMethodDebugInformation(handle.ToDebugInformationHandle()).GetSequencePoints().Where(p => !p.IsHidden && p.Document == documentHandle).ToArray();
        if (points.Length == 0 || (entry.Value.Length != 0 && !entry.Value.Contains(name))) continue;
        foundNames.Add(name);
        methodNames.Add(entry.Key + ":" + name);
        lines.UnionWith(points.Select(p => p.StartLine));
        ranges.Add(new(points.Min(p => p.StartLine), points.Max(p => p.EndLine)));
    }
    if (lines.Count == 0 || entry.Value.Any(name => !foundNames.Contains(name))) throw new InvalidDataException("Changed method missing executable PDB points: " + source);
    expected.Add(source, lines);
    selected.Add(new(source, entry.Value.Length == 0 ? null : ranges.ToArray()));
}
var result = CoverageGate.Evaluate(report, root, new(selected.ToArray()));
foreach (var file in result.Files)
{
    var reported = file.ExecutableLines.Select(l => l.Number).ToHashSet();
    if (!expected[file.Path].IsSubsetOf(reported)) throw new InvalidDataException("Report omits executable points in a whole changed method: " + file.Path);
}
File.WriteAllText(receipt, JsonSerializer.Serialize(new { result, methodNames, dllSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(dll))), pdbSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(pdb))), scope = "Whole new ambient/context files and whole changed methods; >=98% executable lines AND branches. Launch provenance and genuine equality are separate required gates." }, CoverageGate.JsonOptions));
if (!result.Passed) throw new InvalidDataException("Whole changed method line/branch gate failed.");
