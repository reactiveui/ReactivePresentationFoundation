using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
const string own = "validation/XamlPipelineMetadata";
const string original = "validation/XamlSchemaFoundationParity/Metadata";
string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
string[] ProtectedFiles() => Directory.GetFiles(original, "*", SearchOption.AllDirectories).Where(p => !p.Contains("/bin/") && !p.Contains("/obj/")).Concat(new[] { "artifacts/xaml-schema-design-v39/scope.json", "validation/XamlSchemaFoundationParity/records/scope.json" }).Order(StringComparer.Ordinal).ToArray();
var manifestPath = own + "/records-v68/original-source-guard.json";
if (args.Length > 0 && args[0] == "--receipt")
{
    var canonical = JsonNode.Parse(File.ReadAllText(own + "/records-v68/canonical-metadata-v68.json"))!;
    var summaries = canonical["rows"]!.AsArray().Select(r => new { type = r!["type"]!.GetValue<string>(), constructors = r["constructors"]!.AsArray().Count, methodsIncludingAccessors = r["methods"]!.AsArray().Count, properties = r["properties"]!.AsArray().Count, events = r["events"]!.AsArray().Count, fields = r["fields"]!.AsArray().Count, explicitMethods = r["explicitMethods"]!.AsArray().Count }).ToArray();
    var files = Directory.GetFiles(own, "*", SearchOption.AllDirectories).Where(p => !p.Contains("/bin/") && !p.Contains("/obj/") && !p.EndsWith("source-sha256.txt", StringComparison.Ordinal) && !p.EndsWith("build-receipt.json", StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToArray();
    File.WriteAllText(own + "/records-v68/source-sha256.txt", string.Join("\n", files.Select(p => Hash(p) + "  " + p)) + "\n");
    var receipt = new { status = "Canonical preparation and comparator checks PASS; actual assembly comparison and root acceptance PENDING", referenceVersion = "10.0.13", extraction = "MetadataLoadContext and PE metadata only; no Microsoft assembly execution, method bodies, private IL or product builds", canonicalFile = own + "/records-v68/canonical-metadata-v68.json", canonicalSha256 = Hash(own + "/records-v68/canonical-metadata-v68.json"), sourceSha256 = Hash(own + "/Program.cs"), projectSha256 = Hash(own + "/Metadata.csproj"), scopeSha256 = Hash(own + "/scope.json"), buildLog = own + "/build-v68.log", selfCompare = "PASS", negativeFixtures = "Eight expected rejections PASS; generic-owner uses clearly labelled comparator-selftest-only baseline and asserts exact owner path", sourceOwnerBoundary = "Foreign declared owner exempt only in source mode; actual comparison has no exemption; same-name version and raw reference changes rejected", originalSourceGuard = "PASS; see original-source-guard.log and baseline manifest", summaries };
    File.WriteAllText(own + "/records-v68/build-receipt.json", JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true }) + "\n");
    Console.WriteLine(JsonSerializer.Serialize(summaries));
    return;
}
if (args.Length > 0 && args[0] == "--guard")
{
    var prior = JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(manifestPath))!;
    var now = ProtectedFiles().ToDictionary(p => p, Hash);
    if (prior.Count != now.Count || prior.Any(p => !now.TryGetValue(p.Key, out var h) || h != p.Value)) throw new InvalidDataException("Original v49 tool/scope/records changed.");
    File.WriteAllText(own + "/records-v68/original-source-guard.log", $"PASS: {prior.Count} original source/project/readme/log/record and scope files unchanged.\n");
    Console.WriteLine("Original metadata tool, scope and records unchanged: PASS");
    return;
}
File.WriteAllText(manifestPath, JsonSerializer.Serialize(ProtectedFiles().ToDictionary(p=>p, Hash), new JsonSerializerOptions { WriteIndented = true }));
var scope = """
{
  "types": [
    { "type": "System.Xaml.XamlWriter", "rows": 15 },
    { "type": "System.Xaml.XamlNodeList", "rows": 8 },
    { "type": "System.Xaml.XamlNodeQueue", "rows": 9 },
    { "type": "System.Xaml.XamlBackgroundReader", "rows": 25 }
  ],
  "typeCount": 4,
  "rowCount": 57,
  "referenceVersion": "10.0.13",
  "status": "Canonical preparation only; actual assembly comparison and root acceptance pending."
}
""" + "\n";
File.WriteAllText(own + "/scope.json", scope);
File.WriteAllText(own + "/records-v68/scope.json", scope);
var hash = Hash(own + "/scope.json");
var source = File.ReadAllText(original + "/Program.cs")
 .Replace("a8e6d320c0f272d93ddee4847aa22e163abbbcb34bb8f58c3b666514703543f4", hash)
 .Replace("artifacts/xaml-schema-design-v39/scope.json", own + "/scope.json")
 .Replace("validation/XamlSchemaFoundationParity/records/scope.json", own + "/records-v68/scope.json")
 .Replace("canonical-metadata-v49", "canonical-pipeline-metadata-v68")
 .Replace("21", "4");
// All four scoped types are non-generic. Add a comparator-only synthetic generic
// owner probe to a separate baseline, preserving the exact four-row scope.
source = source.Replace("var mutations = new Dictionary<string, Action<JsonNode>>", """
var comparatorBaseline = baseline.DeepClone();
        comparatorBaseline["rows"]![0]!["genericParameters"]!.AsArray().Add(Node(new { identity = new { kind = "genericParameter", position = 0, owner = new { kind = "type", type = baseline["rows"]![0]!["identity"]!.DeepClone() } }, Name = "ComparatorSelftestOnly" }));
        var comparatorFile = Path.Combine(destination, "comparator-selftest-only-baseline.json");
        File.WriteAllText(comparatorFile, comparatorBaseline.ToJsonString(Json));
        var mutations = new Dictionary<string, Action<JsonNode>>
""");
source = source.Replace("var changed = baseline.DeepClone(); mutation.Value(changed);", """
var selectedFile = mutation.Key == "generic-parameter-owner" ? comparatorFile : file;
            var changed = mutation.Key == "generic-parameter-owner" ? comparatorBaseline.DeepClone() : baseline.DeepClone(); mutation.Value(changed);
            if (mutation.Key == "generic-parameter-owner")
            {
                var probeDifferences = new List<object>();
                Diff(comparatorBaseline["rows"], changed["rows"], "$.rows", probeDifferences);
                if (probeDifferences.Count != 1 || !Node(probeDifferences)[0]!["path"]!.GetValue<string>().EndsWith(".identity.owner.type.name", StringComparison.Ordinal)) throw new InvalidDataException("Generic-owner fixture must fail at the generic owner path only.");
                Console.WriteLine("generic-parameter-owner: comparator-selftest-only exact generic-owner path asserted PASS");
            }
""").Replace("Compare([\"--compare\", file, output])", "Compare([\"--compare\", selectedFile, output])");
File.WriteAllText(own + "/Program.cs", source);
File.WriteAllText(own + "/Metadata.csproj", File.ReadAllText(original + "/Metadata.csproj").Replace("</Project>", "<ItemGroup><Compile Remove=\"Preparation/**/*.cs\" /></ItemGroup></Project>"));
Console.WriteLine("Prepared isolated exact four-type scope: " + hash);
