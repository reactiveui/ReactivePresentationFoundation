using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

string dll = Path.GetFullPath(args[0]), pdb = Path.ChangeExtension(dll, ".pdb"), scope = Path.GetFullPath(args[1]);
if (Hash(scope) != "2331aa50df46919bc35fe02ea92e7b541662b51c3819e4c3eb933fd9cc2ce109") throw new InvalidDataException("Frozen enum scope mismatch.");
using var inventory = JsonDocument.Parse(File.ReadAllText(scope));
string[] names = inventory.RootElement.GetProperty("types").EnumerateArray().Select(t => t.GetProperty("type").GetString()!).ToArray();
if (names.Length != 21 || names.Distinct().Count() != 21) throw new InvalidDataException("Exact unique 21-type inventory required.");
using var pe = new PEReader(File.OpenRead(dll));
var metadata = pe.GetMetadataReader();
using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
var symbols = provider.GetMetadataReader();
var codeViewEntry = pe.ReadDebugDirectory().Single(e => e.Type == DebugDirectoryEntryType.CodeView);
var codeView = pe.ReadCodeViewDebugDirectoryData(codeViewEntry);
var id = new BlobContentId(symbols.DebugMetadataHeader!.Id);
bool matchingPdb = codeView.Guid == id.Guid && codeViewEntry.Stamp == id.Stamp && codeView.Age == 1;
var rows = names.Select(name =>
{
    var definition = metadata.TypeDefinitions.Select(metadata.GetTypeDefinition).Single(t => metadata.GetString(t.Namespace) + "." + metadata.GetString(t.Name) == name);
    string file = name[(name.LastIndexOf('.') + 1)..] + ".cs";
    var documents = symbols.Documents.Where(h => symbols.GetString(symbols.GetDocument(h).Name).EndsWith("/src/RPF.PresentationCore/" + file, StringComparison.Ordinal)).ToArray();
    int points = symbols.MethodDebugInformation.SelectMany(h =>
    {
        var information = symbols.GetMethodDebugInformation(h);
        return information.GetSequencePoints().Where(p => documents.Contains(p.Document.IsNil ? information.Document : p.Document));
    }).Count();
    return new { type = name, methodDefinitions = definition.GetMethods().Count, sequencePoints = points, documents = documents.Select(h => symbols.GetString(symbols.GetDocument(h).Name)).ToArray() };
}).ToArray();
bool passed = matchingPdb && rows.All(r => r.methodDefinitions == 0 && r.sequencePoints == 0);
Console.WriteLine(JsonSerializer.Serialize(new { passed, coverage = "N/A only for these 21 declaration-only enums: actual PE has zero method definitions and matching portable PDB has zero source sequence points.", dll, dllSha256 = Hash(dll), pdb, pdbSha256 = Hash(pdb), mvid = metadata.GetGuid(metadata.GetModuleDefinition().Mvid), matchingPdb, pdbId = id.Guid, scopeSha256 = Hash(scope), rows }, new JsonSerializerOptions { WriteIndented = true }));
Environment.ExitCode = passed ? 0 : 1;
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
