using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

const string dir = "validation/XamlXmlWriterMetadata";
const string records = dir + "/records-v116";
var output = args.Length == 1 ? args[0] : records + "/independent-csharp";
if (Directory.Exists(output)) throw new IOException("Use a new evidence directory; existing evidence is immutable.");
Directory.CreateDirectory(output);
var json = new JsonSerializerOptions { WriteIndented = true };
string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
string FileHash(string file) => Hash(File.ReadAllBytes(file));
JsonNode Read(string file) => JsonNode.Parse(File.ReadAllText(file))!;
void Check(bool pass, string message) { if (!pass) throw new InvalidDataException(message); }
void Write(string file, object value) => File.WriteAllText(file, JsonSerializer.Serialize(value, json) + "\n");
string Run(string[] arguments, int code = 0)
{
    var start = new ProcessStartInfo("/workspace/toolchains/dotnet/dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
    start.ArgumentList.Add(dir + "/bin/Release/net10.0/Metadata.dll");
    foreach (var argument in arguments) start.ArgumentList.Add(argument);
    using var process = Process.Start(start)!;
    var stdout = process.StandardOutput.ReadToEndAsync();
    var stderr = process.StandardError.ReadToEndAsync();
    process.WaitForExit();
    Check(process.ExitCode == code, "Unexpected exit " + process.ExitCode + ": " + stderr.Result + stdout.Result);
    return stdout.Result;
}
const string canonical = records + "/canonical.json";
File.WriteAllText(output + "/canonical.json", Run([]));
Check(FileHash(output + "/canonical.json") == FileHash(canonical), "Canonical bytes changed.");
File.WriteAllText(output + "/self.json", Run(["--compare", canonical, output + "/canonical.json"]));
File.WriteAllText(output + "/negative.log", Run(["--negative-fixtures", canonical, output + "/negative"]));
var receipt = Read(output + "/negative/control-receipt.json");
Check(receipt["negativeControlCount"]!.GetValue<int>() == 8, "Expected eight controls.");
Check(JsonNode.DeepEquals(receipt, Read(records + "/negative/control-receipt.json")), "Control receipt changed.");
var independent = new List<object>();
foreach (var control in receipt["controls"]!.AsArray())
{
    var fixture = control!["fixture"]!.GetValue<string>();
    var exit = fixture is "missing-row" or "duplicate-row" ? 2 : 1;
    Run(["--compare", output + "/canonical.json", output + "/negative/" + fixture + ".json"], exit);
    independent.Add(new { fixture, exit, result = "PASS" });
}
foreach (var arguments in new string[][] { ["--types", "System.Xaml.XamlWriter"], ["--scope", dir + "/profiles/xml-writer.scope.json"], ["--profile", "xml"], ["--profile", "both"], ["--profile", "xml-writer", "--types", "System.Xaml.XamlWriter"] }) Run(arguments, 2);
const string scope = dir + "/profiles/xml-writer.scope.json";
var scopeHash = FileHash(scope);
Check(scopeHash == FileHash(records + "/profiles/xml-writer.scope.json"), "Scope copies differ.");
var source = File.ReadAllText(dir + "/Program.cs");
Check(source.Contains("WriterScopeHash = \"" + scopeHash + "\"", StringComparison.Ordinal), "Scope SHA constant changed.");
var scopeDocument = Read(scope);
Check(JsonNode.DeepEquals(scopeDocument["types"], JsonNode.Parse("[{\"type\":\"System.Xaml.XamlXmlWriter\",\"rows\":19}]")), "Scope inventory changed.");
Check(scopeDocument["typeCount"]!.GetValue<int>() == 1 && scopeDocument["rowCount"]!.GetValue<int>() == 19, "Scope count changed.");
const string upstream = "validation/XamlConcreteReaderMetadata/Program.cs";
var previous = File.ReadAllText(upstream);
string Section(string text, string start, string? end)
{
    var a = text.IndexOf(start, StringComparison.Ordinal);
    var b = end is null ? text.Length : text.IndexOf(end, a, StringComparison.Ordinal);
    Check(a >= 0 && b > a, "Engine section marker absent.");
    return text[a..b];
}
var sections = new List<object>();
foreach (var (name, start, end) in new (string, string, string?)[] {
    ("serialization/identity/nullability/attributes/accessors", "    static object Row(", "    static void Validate("),
    ("comparison/owner-boundary/normalization", "    static int Compare(", "    static string PathOf("),
    ("PE-signatures/AssemblyRefs/MethodImpl", "// Reads ECMA-335 MethodImpl tables and signatures only.", null) })
{
    var current = Section(source, start, end);
    Check(current == Section(previous, start, end), "Engine section changed: " + name);
    sections.Add(new { name, sha256 = Hash(Encoding.UTF8.GetBytes(current)), byteIdentical = true, bytes = Encoding.UTF8.GetByteCount(current) });
}
Write(output + "/engine-preservation.json", new { result = "PASS", upstream, upstreamSha256 = FileHash(upstream), sections });
var before = Read(records + "/original-guard-before.json").AsObject();
var after = new JsonObject();
foreach (var entry in before) after[entry.Key] = FileHash(entry.Key);
Check(JsonNode.DeepEquals(after, before), "Existing guarded file changed.");
Write(output + "/original-guard-after.json", after);
Write(output + "/original-guard-result.json", new { result = "PASS", guardedFileCount = before.Count, changed = Array.Empty<string>(), scope = "Existing original21, pipeline4 and concrete-reader3 metadata tools, scopes and retained records; bin/obj excluded." });
var document = Read(canonical);
var row = document["rows"]![0]!;
Check(document["rows"]!.AsArray().Count == 1 && row["type"]!.GetValue<string>() == "System.Xaml.XamlXmlWriter" && document["declaredAssembly"]!["name"]!.GetValue<string>() == "System.Xaml", "Canonical identity changed.");
Check(new[] { "constructors", "methods", "properties", "fields", "events" }.Sum(key => row[key]!.AsArray().Count) == 19, "Declared member count changed.");
Write(output + "/reproduction-receipt.json", new {
    result = "PASS", acceptanceStatus = "HOLD", verifierLanguage = "C#", canonicalSha256 = FileHash(canonical), scopeSha256 = scopeHash, referenceSha256 = document["sha256"]!.GetValue<string>(), referenceVersion = "10.0.13", typeCount = 1, declaredRows = 19,
    counts = new[] { "constructors", "methods", "properties", "events", "fields", "interfaces", "interfaceMappings" }.ToDictionary(key => key, key => row[key]!.AsArray().Count),
    selfComparison = "PASS", negativeControls = 8, independentControls = independent, immutableArgumentRejections = 5, guardedFiles = before.Count, sourceOwnerBoundary = receipt["sourceOwnerBoundary"]!.GetValue<string>(),
    historicEvidence = "Existing preparation records preserved; this C# reproduction writes only independent-csharp.",
    limitations = "HOLD: canonical metadata and comparator validation only. No real product source or actual producer built, no product tests run, no product behavior/parity certified. Microsoft metadata only; no method bodies/IL/private state or execution."
});
Console.WriteLine(JsonSerializer.Serialize(new { result = "PASS", acceptanceStatus = "HOLD", verifierLanguage = "C#", canonicalSha256 = FileHash(canonical), scopeSha256 = scopeHash, typeCount = 1, declaredRows = 19, negativeControls = 8, independentControls = 8, guardedFiles = before.Count }, json));
