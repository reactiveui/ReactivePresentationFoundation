using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

// This helper has no product reference. Never rewrites observations or the frozen caller.
if (args.Length == 3 && args[0] == "identity")
{
    using var peStream = File.OpenRead(args[1]);
    using var pe = new PEReader(peStream);
    var md = pe.GetMetadataReader();
    using var pdbStream = File.OpenRead(args[2]);
    using var provider = MetadataReaderProvider.FromPortablePdbStream(pdbStream);
    var pdb = provider.GetMetadataReader();
    var codeViews = pe.ReadDebugDirectory().Where(x => x.Type == DebugDirectoryEntryType.CodeView).Select(x =>
    { var cv = pe.ReadCodeViewDebugDirectoryData(x); return new { guid = cv.Guid, age = cv.Age, path = cv.Path, stamp = x.Stamp }; }).ToArray();
    Console.WriteLine(JsonSerializer.Serialize(new {
        dllSha256 = Hash(args[1]), pdbSha256 = Hash(args[2]),
        mvid = md.GetGuid(md.GetModuleDefinition().Mvid), codeViews,
        portablePdbId = Convert.ToHexStringLower(pdb.DebugMetadataHeader!.Id.ToArray()),
        documents = pdb.Documents.Select(h => { var d = pdb.GetDocument(h); return new {
            name = pdb.GetString(d.Name), hashAlgorithm = pdb.GetGuid(d.HashAlgorithm),
            hash = Convert.ToHexStringLower(pdb.GetBlobBytes(d.Hash)) }; }).ToArray()
    }, new JsonSerializerOptions { WriteIndented = true }));
    return 0;
}
if (args.Length != 3 || args[0] != "compare")
{ Console.Error.WriteLine("identity DLL PDB | compare EXPECTED_ROWS_OR_WRAPPER ACTUAL_ROWS_OR_WRAPPER"); return 2; }
var expected = Read(args[1]);
var actual = Read(args[2]);
Validate(expected); Validate(actual);
var differences = new List<object>();
if (expected.Count != actual.Count) differences.Add(new { path = "$", expectedCount = expected.Count, actualCount = actual.Count });
for (int i = 0; i < Math.Min(expected.Count, actual.Count); i++)
{
    // Order is contractual. Ignore only stack on each recursive exception node.
    var e = expected[i]!.DeepClone(); var a = actual[i]!.DeepClone();
    StripExceptionStacks(e["error"]); StripExceptionStacks(a["error"]);
    if (!JsonNode.DeepEquals(e, a)) differences.Add(new { index = i, id = expected[i]!["id"]!.GetValue<string>(), expected = e, actual = a });
}
Console.WriteLine(JsonSerializer.Serialize(new { expectedCount = expected.Count, actualCount = actual.Count, mismatches = differences.Count, differences }, new JsonSerializerOptions { WriteIndented = true }));
return differences.Count == 0 ? 0 : 1;
static string Hash(string p) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)));
static JsonArray Read(string p) {
    var n = JsonNode.Parse(File.ReadAllText(p))!;
    if (n is JsonObject) n = JsonNode.Parse(n["result"]!.GetValue<string>())!;
    return n.AsArray();
}
static void Validate(JsonArray rows) {
    var ids = new HashSet<string>(StringComparer.Ordinal);
    foreach (var row in rows) {
        var id = row!["id"]!.GetValue<string>();
        if (!ids.Add(id)) throw new InvalidDataException("Duplicate case ID: " + id);
        if (row.AsObject().Count != 3 || !row.AsObject().ContainsKey("result") || !row.AsObject().ContainsKey("error"))
            throw new InvalidDataException("Invalid observation envelope: " + id);
    }
}
static void StripExceptionStacks(JsonNode? error) {
    if (error is not JsonObject e) return;
    e.Remove("stack"); StripExceptionStacks(e["inner"]);
}
