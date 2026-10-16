using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

var root = Path.GetFullPath(args[0]);
var snapshot = Path.GetFullPath(args[1]);
var home = Path.Combine(root, "validation/ExpressionConverter");
var records = Path.Combine(home, "records");
var source = Path.Combine(root, "src/RPF.WindowsBase/ExpressionConverter.cs");
var product = Path.Combine(snapshot, "RPF.WindowsBase.dll");
var caller = Path.Combine(home, "Genuine/bin/Release/net10.0/ExpressionConverter.Genuine.dll");
var oracleDirectory = Path.Combine(root, "artifacts/resource-reference-exception/oracle");
var pins = new { source = Hash(source), product = Hash(product), pdb = Hash(Path.ChangeExtension(product, ".pdb")), caller = Hash(caller), mvid = Mvid(product), oracle = Hash(Path.Combine(oracleDirectory, "WindowsBase.dll")), facade = Hash(Path.Combine(snapshot, "WindowsBase.dll")) };
Require(pins.source == "182b6e73de58996b414c6ad31010388f2b4342f03dc399dd526cf868624ff6c6", "Producer source is not frozen input.");
Require(pins.oracle == "1bbb63072d40ee2c40792b20866742fed08283ef5484b1e344c4f24c3caac713", "Official oracle has changed.");
Write("prelaunch-pins.json", pins);
var invocations = new List<object>();
Run("metadata", [Path.Combine(home, "Metadata/bin/Release/net10.0/MetadataReader.dll"), product], "product-metadata.json");
Run("caller-metadata", [Path.Combine(home, "Metadata/bin/Release/net10.0/MetadataReader.dll"), caller], "caller-metadata.json");
var reference = Read("reference-metadata.json")["records"]!.AsArray().Single(r => r!["type"]!.GetValue<string>() == "System.Windows.ExpressionConverter")!;
var actual = Read("product-metadata.json")["records"]!.AsArray().Single(r => r!["type"]!.GetValue<string>() == "System.Windows.ExpressionConverter")!;
foreach (var key in new[] { "type", "baseType", "metadataFlags", "attributes", "constants", "properties" }) Require(JsonNode.DeepEquals(reference[key], actual[key]), "Public metadata differs: " + key);
var referenceMethods = reference["methods"]!.AsArray().OrderBy(m => m!["name"]!.GetValue<string>()).Select(m => m!.ToJsonString()).ToArray();
var actualMethods = actual["methods"]!.AsArray().OrderBy(m => m!["name"]!.GetValue<string>()).Select(m => m!.ToJsonString()).ToArray();
Require(referenceMethods.SequenceEqual(actualMethods), "Public method signatures or attributes differ.");
Run("oracle", [Path.Combine(home, "Probe/bin/Release/net10.0/Probe.dll"), oracleDirectory, caller, Path.Combine(records, "oracle.json")]);
Run("actual", [Path.Combine(home, "Probe/bin/Release/net10.0/Probe.dll"), snapshot, caller, Path.Combine(records, "product-observations.json")]);
var official = Read("oracle.json");
var observations = Read("product-observations.json");
Require(official["callerSha256"]!.GetValue<string>() == pins.caller && observations["callerSha256"]!.GetValue<string>() == pins.caller, "Caller bytes changed.");
Require(JsonNode.DeepEquals(official["rows"], observations["rows"]), "Official public observation rows differ.");
Require(observations["mvid"]!.GetValue<Guid>() == pins.mvid && observations["sha256"]!.GetValue<string>() == pins.product, "Actual runtime differs from prelaunch product.");
Run("focused-build", ["build", Path.Combine(home, "FocusedTests/FocusedTests.csproj"), "-c", "Release", "-p:CandidateDir=" + snapshot, "-p:UseSharedCompilation=false", "-v:q"]);
var output = Path.Combine(home, "FocusedTests/bin/Release/net10.0");
var runtime = Path.Combine(output, "RPF.WindowsBase.dll");
var runtimePdb = Path.ChangeExtension(runtime, ".pdb");
Require(Hash(runtime) == pins.product && Hash(runtimePdb) == pins.pdb && Hash(Path.Combine(output, "ExpressionConverter.Genuine.dll")) == pins.caller, "Test output does not contain pristine product/PDB/caller bytes.");
Write("test-prelaunch-pins.json", new { runtimePath = runtime, mvid = pins.mvid.ToString(), callerMvid = Mvid(caller).ToString(), callerSha256 = pins.caller, productSha256 = pins.product, pdbSha256 = pins.pdb });
Run("focused-coverage", [Path.Combine(output, "FocusedTests.dll"), "--coverage", "--coverage-output-format", "cobertura", "--coverage-output", "coverage.cobertura.xml", "--results-directory", Path.Combine(records, "coverage")]);
File.Copy(Path.Combine(output, "runtime-evidence.json"), Path.Combine(records, "collector-runtime-evidence.json"), true);
Require(Hash(runtime) == pins.product && Hash(runtimePdb) == pins.pdb && Hash(Path.Combine(output, "ExpressionConverter.Genuine.dll")) == pins.caller && Hash(Path.Combine(output, "WindowsBase.dll")) == pins.facade, "Collector failed to restore pristine runtime DLL/PDB/caller/facade bytes.");
Run("focused-plain", [Path.Combine(output, "FocusedTests.dll"), "--results-directory", Path.Combine(records, "plain")]);
File.Copy(Path.Combine(output, "runtime-evidence.json"), Path.Combine(records, "plain-runtime-evidence.json"), true);
Require(Read("plain-runtime-evidence.json")["loadedSha256"]!.GetValue<string>() == pins.product, "Plain runtime bytes differ.");
Require(Read("plain-runtime-evidence.json")["callerSha256"]!.GetValue<string>() == pins.caller, "Plain canonical caller bytes differ.");
Run("coverage-gate", [Path.Combine(root, "validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll"), "--source-root", root, "--report", Path.Combine(records, "coverage/coverage.cobertura.xml"), "--receipt", Path.Combine(records, "product-coverage-receipt.json"), "--file", "src/RPF.WindowsBase/ExpressionConverter.cs"]);
Require(Hash(source) == pins.source && Hash(product) == pins.product && Hash(Path.ChangeExtension(product, ".pdb")) == pins.pdb && Hash(caller) == pins.caller, "Original source/product/PDB/caller changed.");
Write("product-verification.json", new { snapshot, pins, invocations, observedRows = official["rows"]!.AsArray().Count, unchangedCanonicalCaller = true, publicMetadataMatches = true, collectorRestoredPristineRuntime = true, scope = "Entire actual ExpressionConverter.cs; no source embedding, exclusions, report merging or Microsoft body inspection. No branch sequence points exist in the converter: branch denominator is N/A." });
Console.WriteLine("PASS: actual product metadata, unchanged canonical caller, public oracle, focused tests, runtime path/MVID, DLL/PDB restoration and whole-file coverage.");

void Run(string name, string[] arguments, string? stdoutFile = null)
{
    var start = new ProcessStartInfo("/workspace/toolchains/dotnet/dotnet") { WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true };
    start.Environment["COMPlus_ReadyToRun"] = "0";
    start.Environment["DOTNET_PROCESSOR_COUNT"] = "2";
    start.Environment["EXPRESSION_CONVERTER_PINS"] = Path.Combine(records, "test-prelaunch-pins.json");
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
