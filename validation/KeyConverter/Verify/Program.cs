using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

var root = Path.GetFullPath(args[0]);
var snapshot = Path.GetFullPath(args[1]);
var home = Path.Combine(root, "validation/KeyConverter");
var records = args.Length > 2 ? Path.GetFullPath(args[2]) : Path.Combine(home, "records/worker");
Directory.CreateDirectory(records);
foreach (var name in new[] { "reference-metadata.json", "oracle.json" }) File.Copy(Path.Combine(home, "records", name), Path.Combine(records, name), true);
var source = Path.Combine(root, "src/RPF.WindowsBase/KeyConverter.cs");
var product = Path.Combine(snapshot, "RPF.WindowsBase.dll");
var caller = Path.Combine(home, "Genuine/bin/Release/net10.0/KeyConverter.Genuine.dll");
var oracleDirectory = Path.Combine(root, "artifacts/reference-extension-oracle");
var pins = new { source = Hash(source), product = Hash(product), pdb = Hash(Path.ChangeExtension(product, ".pdb")), caller = Hash(caller), mvid = Mvid(product), oracle = Hash(Path.Combine(oracleDirectory, "WindowsBase.dll")), facade = Hash(Path.Combine(snapshot, "WindowsBase.dll")) };
Require(pins.source == "3782e0ef510116813dca7d97ebdfcb5fb97c5559769c8fb528b636d3cbd51a34", "Producer source is not frozen input.");
Require(pins.oracle == "1bbb63072d40ee2c40792b20866742fed08283ef5484b1e344c4f24c3caac713", "Official oracle has changed.");
var sourcePins = new Dictionary<string, string>
{
    ["src/RPF.WindowsBase/Key.cs"] = "150f23a6bae0d297d0f3bea4b868485d39d132ae44ecedf60166866b2679c4a6",
    ["src/RPF.WindowsBase/KeyConverter.cs"] = pins.source,
    ["src/RPF.WindowsBase/KeyValueSerializer.cs"] = "caea89eae0a917b9fc30a1a33e4df9f077d8aa4c17f1db7083db851c92172ba4",
    ["schema/wpf-events.json"] = "6ac4aef1a61e12a72bbb88639af013b052832659c7f9c8c6ccda4871ef74f80c",
};
foreach (var pair in sourcePins) Require(Hash(Path.Combine(root, pair.Key)) == pair.Value, "Frozen source mismatch: " + pair.Key);
Write("prelaunch-pins.json", new { pins, sourcePins });
var invocations = new List<object>();
Run("metadata", [Path.Combine(home, "Metadata/bin/Release/net10.0/MetadataReader.dll"), product], "product-metadata.json");
Run("caller-metadata", [Path.Combine(home, "Metadata/bin/Release/net10.0/MetadataReader.dll"), caller], "caller-metadata.json");
foreach (var typeName in new[] { "System.Windows.Input.KeyConverter", "System.Windows.Input.Key", "System.Windows.Input.KeyValueSerializer" })
{
    var reference = Read("reference-metadata.json")["records"]!.AsArray().Single(r => r!["type"]!.GetValue<string>() == typeName)!;
    var actual = Read("product-metadata.json")["records"]!.AsArray().Single(r => r!["type"]!.GetValue<string>() == typeName)!;
    foreach (var key in new[] { "type", "baseType", "metadataFlags", "attributes", "properties", "interfaces" }) Require(JsonNode.DeepEquals(reference[key], actual[key]), "Public metadata differs: " + typeName + ":" + key);
    foreach (var key in new[] { "methods", "fields", "constants" })
    {
        var expected = reference[key]!.AsArray().OrderBy(m => m!["name"]!.GetValue<string>()).Select(m => m!.ToJsonString()).ToArray();
        var observed = actual[key]!.AsArray().OrderBy(m => m!["name"]!.GetValue<string>()).Select(m => m!.ToJsonString()).ToArray();
        Require(expected.SequenceEqual(observed), "Public declaration differs: " + typeName + ":" + key);
    }
}
using (var peStream = File.OpenRead(product))
using (var pe = new PEReader(peStream))
using (var pdbStream = File.OpenRead(Path.ChangeExtension(product, ".pdb")))
using (var pdbProvider = MetadataReaderProvider.FromPortablePdbStream(pdbStream))
{
    var reader = pe.GetMetadataReader();
    var key = reader.TypeDefinitions.Select(h => reader.GetTypeDefinition(h)).Single(t => reader.GetString(t.Namespace) == "System.Windows.Input" && reader.GetString(t.Name) == "Key");
    var pdb = pdbProvider.GetMetadataReader();
    var keyDocuments = pdb.Documents.Where(h => pdb.GetString(pdb.GetDocument(h).Name).Replace((char)92, (char)47).EndsWith("/Key.cs", StringComparison.Ordinal)).ToHashSet();
    var keyPoints = pdb.MethodDebugInformation.Select(h => pdb.GetMethodDebugInformation(h)).SelectMany(m => m.GetSequencePoints().Select(p => new { point = p, document = p.Document.IsNil ? m.Document : p.Document })).Count(p => keyDocuments.Contains(p.document));
    Require(key.GetMethods().Count == 0 && keyPoints == 0, "Key declaration has executable methods or sequence points.");
    Write("enum-declaration-proof.json", new { type = "System.Windows.Input.Key", peMethodCount = key.GetMethods().Count, pdbKeyDocumentCount = keyDocuments.Count, pdbSequencePointCount = keyPoints, coverageDenominator = "N/A: declaration only" });
}
Run("oracle", [Path.Combine(home, "Probe/bin/Release/net10.0/Probe.dll"), oracleDirectory, caller, Path.Combine(records, "oracle.json")]);
Run("actual", [Path.Combine(home, "Probe/bin/Release/net10.0/Probe.dll"), snapshot, caller, Path.Combine(records, "product-observations.json")]);
var official = Read("oracle.json");
var observations = Read("product-observations.json");
Require(official["callerSha256"]!.GetValue<string>() == pins.caller && observations["callerSha256"]!.GetValue<string>() == pins.caller, "Caller bytes changed.");
Require(JsonNode.DeepEquals(official["rows"], observations["rows"]), "Official public observation rows differ.");
Require(observations["mvid"]!.GetValue<Guid>() == pins.mvid && observations["sha256"]!.GetValue<string>() == pins.product, "Actual runtime differs from prelaunch product.");
var output = Path.Combine(records, "runner");
Run("focused-build", ["build", Path.Combine(home, "FocusedTests/FocusedTests.csproj"), "-c", "Release", "-p:CandidateDir=" + snapshot, "-p:OutputPath=" + output + "/", "-p:UseSharedCompilation=false", "-v:q"]);
var runtime = Path.Combine(output, "RPF.WindowsBase.dll");
var runtimePdb = Path.ChangeExtension(runtime, ".pdb");
Require(Hash(runtime) == pins.product && Hash(runtimePdb) == pins.pdb && Hash(Path.Combine(output, "KeyConverter.Genuine.dll")) == pins.caller, "Test output does not contain pristine product/PDB/caller bytes.");
var copies = Directory.GetFiles(snapshot).Where(p => Path.GetExtension(p) is ".dll" or ".pdb").Where(p => File.Exists(Path.Combine(output, Path.GetFileName(p)))).Select(p => new { original = p, runtime = Path.Combine(output, Path.GetFileName(p)), sha256 = Hash(p) }).ToArray();
foreach (var copy in copies) Require(Hash(copy.runtime) == copy.sha256, "Runner differs from independently frozen actor: " + copy.runtime);
Write("runner-copy-pins.json", copies);
Write("test-prelaunch-pins.json", new { runtimePath = runtime, mvid = pins.mvid.ToString(), callerMvid = Mvid(caller).ToString(), callerSha256 = pins.caller, productSha256 = pins.product, pdbSha256 = pins.pdb });
Run("focused-coverage", [Path.Combine(output, "FocusedTests.dll"), "--coverage", "--coverage-output-format", "cobertura", "--coverage-output", "coverage.cobertura.xml", "--results-directory", Path.Combine(records, "coverage")]);
File.Copy(Path.Combine(output, "runtime-evidence.json"), Path.Combine(records, "collector-runtime-evidence.json"), true);
Require(Hash(runtime) == pins.product && Hash(runtimePdb) == pins.pdb && Hash(Path.Combine(output, "KeyConverter.Genuine.dll")) == pins.caller && Hash(Path.Combine(output, "WindowsBase.dll")) == pins.facade, "Collector failed to restore pristine runtime DLL/PDB/caller/facade bytes.");
foreach (var copy in copies) Require(Hash(copy.original) == copy.sha256 && Hash(copy.runtime) == copy.sha256, "Collector restoration failed: " + copy.runtime);
Run("focused-plain", [Path.Combine(output, "FocusedTests.dll"), "--results-directory", Path.Combine(records, "plain")]);
File.Copy(Path.Combine(output, "runtime-evidence.json"), Path.Combine(records, "plain-runtime-evidence.json"), true);
Require(Read("plain-runtime-evidence.json")["loadedSha256"]!.GetValue<string>() == pins.product, "Plain runtime bytes differ.");
Require(Read("plain-runtime-evidence.json")["callerSha256"]!.GetValue<string>() == pins.caller, "Plain canonical caller bytes differ.");
Run("coverage-gate", [Path.Combine(root, "validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll"), "--source-root", root, "--report", Path.Combine(records, "coverage/coverage.cobertura.xml"), "--receipt", Path.Combine(records, "product-coverage-receipt.json"), "--file", "src/RPF.WindowsBase/KeyConverter.cs", "--file", "src/RPF.WindowsBase/KeyValueSerializer.cs"]);
foreach (var pair in sourcePins) Require(Hash(Path.Combine(root, pair.Key)) == pair.Value, "Original source changed: " + pair.Key);
Require(Hash(source) == pins.source && Hash(product) == pins.product && Hash(Path.ChangeExtension(product, ".pdb")) == pins.pdb && Hash(caller) == pins.caller, "Original source/product/PDB/caller changed.");
Write("product-verification.json", new { snapshot, pins, invocations, observedRows = official["rows"]!.AsArray().Count, unchangedCanonicalCaller = true, publicMetadataMatches = true, keyEnumDeclarationOnly = true, aliasOrder = "Genuine runtime order retained; reference stub alphabetizes same-value aliases, constant name/value set unchanged", collectorRestoredPristineRuntime = true, scope = "Entire actual KeyConverter.cs; unfiltered actual-DLL report, no source embedding, exclusions or report merging. KeyValueSerializer.cs is also gated in full. Key enum has no executable methods; declaration parity established by PE metadata." });
Console.WriteLine("PASS: actual product metadata, unchanged canonical caller, public oracle, focused tests, runtime path/MVID, DLL/PDB restoration and whole-file coverage.");

void Run(string name, string[] arguments, string? stdoutFile = null)
{
    var start = new ProcessStartInfo("/workspace/toolchains/dotnet/dotnet") { WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true };
    start.Environment["COMPlus_ReadyToRun"] = "0";
    start.Environment["DOTNET_PROCESSOR_COUNT"] = "2";
    start.Environment["KEY_CONVERTER_PINS"] = Path.Combine(records, "test-prelaunch-pins.json");
    foreach (var arg in arguments) start.ArgumentList.Add(arg);
    using var process = Process.Start(start)!;
    var stdout = process.StandardOutput.ReadToEndAsync();
    var stderr = process.StandardError.ReadToEndAsync();
    process.WaitForExit();
    var output = stdout.GetAwaiter().GetResult();
    var errors = stderr.GetAwaiter().GetResult();
    File.WriteAllText(Path.Combine(records, name + ".log"), output + errors);
    if (stdoutFile is not null) File.WriteAllText(Path.Combine(records, stdoutFile), output);
    invocations.Add(new { name, arguments, exitCode = process.ExitCode });
    Require(process.ExitCode == 0, name + ": " + output + errors);
}
void Write(string name, object value) => File.WriteAllText(Path.Combine(records, name), JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
JsonNode Read(string name) => JsonNode.Parse(File.ReadAllText(Path.Combine(records, name)))!;
static string Hash(string file) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)));
static Guid Mvid(string file) { using var stream = File.OpenRead(file); using var pe = new PEReader(stream); var reader = pe.GetMetadataReader(); return reader.GetGuid(reader.GetModuleDefinition().Mvid); }
static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
