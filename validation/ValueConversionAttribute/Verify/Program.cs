using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

var root = Path.GetFullPath(args[0]);
var snapshot = Path.GetFullPath(args[1]);
var dotnet = "/workspace/toolchains/dotnet/dotnet";
var home = Path.Combine(root, "validation/ValueConversionAttribute");
var records = Path.Combine(home, "records");
var product = Path.Combine(snapshot, "PresentationFramework.dll");
var pdb = Path.ChangeExtension(product, ".pdb");
var source = Path.Combine(root, "src/RPF.PresentationFramework/ValueConversionAttribute.cs");
var caller = Path.Combine(home, "Probe/bin/Release/net10.0/ValueConversionAttribute.Genuine.dll");
var pins = new { product = Hash(product), pdb = Hash(pdb), source = Hash(source), caller = Hash(caller), mvid = Mvid(product) };
Require(pins.source == "70801e1df27868fce0726842f889521e9583bfe724fc387e35c50805cda33da2", "Product source differs from the frozen producer input.");
File.WriteAllText(Path.Combine(records, "prelaunch-pins.json"), JsonSerializer.Serialize(pins, new JsonSerializerOptions { WriteIndented = true }));
var invocations = new List<object>();
var oraclePath = Read(Path.Combine(records, "oracle.json"))["path"]!.GetValue<string>();
var oraclePins = new { path = oraclePath, sha256 = Hash(oraclePath), mvid = Mvid(oraclePath), caller = Hash(caller) };
Require(oraclePins.sha256 == "2446f9a76b605f910a3c90fe4134f7b9c96b13f4b742b646363e7c5a43d69609", "Unexpected genuine oracle bytes.");
File.WriteAllText(Path.Combine(records, "oracle-prelaunch-pins.json"), JsonSerializer.Serialize(oraclePins, new JsonSerializerOptions { WriteIndented = true }));
Run("genuine-caller-metadata", [Path.Combine(home, "Metadata/bin/Release/net10.0/MetadataReader.dll"), caller], "genuine-caller-metadata.json");
Run("oracle", [Path.Combine(home, "Probe/bin/Release/net10.0/Probe.dll"), oraclePath, Path.Combine(records, "oracle.json")]);
var oracleEvidence = Read(Path.Combine(records, "oracle.json"));
Require(oracleEvidence["mvid"]!.GetValue<Guid>() == oraclePins.mvid && oracleEvidence["sha256"]!.GetValue<string>() == oraclePins.sha256 && oracleEvidence["callerSha256"]!.GetValue<string>() == pins.caller, "Oracle runtime differs from prelaunch bytes/caller.");
Run("metadata", [Path.Combine(home, "Metadata/bin/Release/net10.0/MetadataReader.dll"), product], "product-metadata.json");
Run("probe", [Path.Combine(home, "Probe/bin/Release/net10.0/Probe.dll"), product, Path.Combine(records, "product-observations.json")]);
Run("compare", [Path.Combine(home, "Compare/bin/Release/net10.0/Compare.dll"), Path.Combine(records, "reference-metadata.json"), Path.Combine(records, "product-metadata.json"), Path.Combine(records, "oracle.json"), Path.Combine(records, "product-observations.json")]);
Run("focused-build", ["build", Path.Combine(home, "FocusedTests"), "-c", "Release", "--no-restore", "-t:Rebuild", "-p:UseSharedCompilation=false", "-p:ProductAssemblyPath=" + product]);
var output = Path.Combine(home, "FocusedTests/bin/Release/net10.0");
var testDll = Path.Combine(output, "PresentationFramework.dll");
var testPdb = Path.ChangeExtension(testDll, ".pdb");
var testCaller = Path.Combine(output, "ValueConversionAttribute.Genuine.dll");
Require(Hash(testDll) == pins.product && Hash(testPdb) == pins.pdb && Hash(testCaller) == pins.caller, "Test output must equal pristine product, PDB and genuine caller before launch.");
var prelaunch = new { path = testDll, dll = Hash(testDll), pdb = Hash(testPdb), caller = Hash(testCaller), mvid = Mvid(testDll) };
File.WriteAllText(Path.Combine(records, "test-prelaunch-pins.json"), JsonSerializer.Serialize(prelaunch, new JsonSerializerOptions { WriteIndented = true }));
var coverage = Path.Combine(records, "coverage");
Run("focused-coverage", [Path.Combine(output, "FocusedTests.dll"), "--coverage", "--coverage-output-format", "cobertura", "--coverage-output", "coverage.cobertura.xml", "--results-directory", coverage]);
var runtime = Read(Path.Combine(output, "runtime-evidence.json"));
Require(runtime["mvid"]!.GetValue<Guid>() == pins.mvid && runtime["path"]!.GetValue<string>() == testDll, "Instrumented runtime path/MVID differs from prelaunch pins.");
File.Copy(Path.Combine(output, "runtime-evidence.json"), Path.Combine(records, "collector-runtime-evidence.json"), true);
Require(Hash(testDll) == prelaunch.dll && Hash(testPdb) == prelaunch.pdb && Hash(testCaller) == prelaunch.caller, "Collector did not restore original DLL/PDB/caller bytes.");
var restored = new { dll = Hash(testDll), pdb = Hash(testPdb), caller = Hash(testCaller), restoredOriginalCopies = true };
Run("focused-plain", [Path.Combine(output, "FocusedTests.dll"), "--results-directory", Path.Combine(records, "plain")]);
File.Copy(Path.Combine(output, "runtime-evidence.json"), Path.Combine(records, "plain-runtime-evidence.json"), true);
var plain = Read(Path.Combine(records, "plain-runtime-evidence.json"));
Require(plain["loadedSha256"]!.GetValue<string>() == pins.product && plain["callerSha256"]!.GetValue<string>() == pins.caller && plain["mvid"]!.GetValue<Guid>() == pins.mvid, "Plain runtime must load original pinned product and caller.");
var report = Path.Combine(coverage, "coverage.cobertura.xml");
Run("coverage-gate", [Path.Combine(root, "validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll"), "--source-root", root, "--report", report, "--receipt", Path.Combine(records, "product-coverage-receipt.json"), "--file", "src/RPF.PresentationFramework/ValueConversionAttribute.cs"]);
Require(Hash(product) == pins.product && Hash(pdb) == pins.pdb && Hash(source) == pins.source && Hash(caller) == pins.caller, "Original snapshot/source/caller changed during verification.");
Require(Hash(oraclePath) == oraclePins.sha256, "Oracle bytes changed during verification.");
var receipt = new { buildOwnership = "Root produced actual PresentationFramework DLL/PDB; this tool performs validation/source-only builds only.", snapshot, pins, oraclePins, prelaunch, restored, invocations, sourceStillFrozen = true, originalSnapshotStillUnchanged = true, collectorRestoredPristineOutputBytes = true, canonicalReference = "Microsoft.WindowsDesktop.App.Ref 10.0.13", genuineOracle = "Unmodified official managed PresentationFramework 10.0.12, COMPlus_ReadyToRun=0; provenance validation/ResourceReferenceException/records/provenance.json", scope = "Entire ValueConversionAttribute.cs. Single unmerged report, no exclusions. Declaration-only content has no executable coverage denominator; zero reported branches are N/A." };
File.WriteAllText(Path.Combine(records, "product-verification.json"), JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine("PASS: actual product metadata, unchanged genuine caller, oracle rows, focused tests, runtime path/MVID, collector restoration and coverage gate.");

void Run(string name, string[] arguments, string? outputFile = null)
{
    var start = new ProcessStartInfo(dotnet) { WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true };
    start.Environment["COMPlus_ReadyToRun"] = "0";
    start.Environment["DOTNET_PROCESSOR_COUNT"] = "2";
    foreach (var argument in arguments) start.ArgumentList.Add(argument);
    using var process = Process.Start(start)!;
    var stdout = process.StandardOutput.ReadToEndAsync();
    var stderr = process.StandardError.ReadToEndAsync();
    process.WaitForExit();
    var text = stdout.GetAwaiter().GetResult();
    var errors = stderr.GetAwaiter().GetResult();
    File.WriteAllText(Path.Combine(records, name + ".log"), text + errors);
    if (outputFile is not null) File.WriteAllText(Path.Combine(records, outputFile), text);
    invocations.Add(new { name, executable = dotnet, arguments, exitCode = process.ExitCode, environment = new { COMPlus_ReadyToRun = "0", DOTNET_PROCESSOR_COUNT = "2" } });
    if (process.ExitCode != 0) throw new InvalidOperationException(name + " failed: " + text + errors);
}
static Guid Mvid(string path) { using var pe = new PEReader(File.OpenRead(path)); var reader = pe.GetMetadataReader(); return reader.GetGuid(reader.GetModuleDefinition().Mvid); }
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static JsonNode Read(string path) => JsonNode.Parse(File.ReadAllText(path))!;
static void Require(bool result, string message) { if (!result) throw new InvalidOperationException(message); }
