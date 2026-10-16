using System.Diagnostics;
using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

if (args.Length == 3 && args[0] == "--metadata")
{
    CompareMetadata(args[1], args[2]);
    Console.WriteLine("PASS exact public/protected metadata including ctor-aware attributes, NRT, flags, parameters, interfaces.");
    return;
}

var root = Path.GetFullPath(args[0]);
var snapshot = Path.GetFullPath(args[1]);
var home = Path.Combine(root, "validation/BamlLocalizableResourceKeyParity");
var records = args.Length > 2 ? Path.GetFullPath(args[2]) : Path.Combine(home, "records/actual-product-worker");
Directory.CreateDirectory(records);
var dotnet = "/workspace/toolchains/dotnet/dotnet";
var actorPath = Path.Combine(snapshot, "PresentationFramework.dll");
var actorPdb = Path.ChangeExtension(actorPath, ".pdb");
var actor = Pin(actorPath);
var pdbHash = Hash(actorPdb);
var source = Path.Combine(root, "src/RPF.PresentationFramework/Markup/Localizer/BamlLocalizableResourceKey.cs");
var sourceHash = Hash(source);
Require(sourceHash == "8e1ebdc2d57caf44af711ec158a91a17c8d4fe4b7123d1443910c0e5871b7227", "Frozen product source changed.");
var caller = Pin(Path.Combine(home, "Genuine/bin/Release/net10.0/BamlLocalizableResourceKey.Genuine.dll"));
Require(caller.sha256 == "1c4c89c9badd392f9e4aa8d3211fdcf819cc9939195d6af7aac697dace2dba79", "Frozen canonical caller changed.");
var callerSource = Path.Combine(home, "Genuine/Caller.cs");
var callerSourceHash = Hash(callerSource);
Require(callerSourceHash == "302e09b0d5f2b5b487dc0df311d0631675cc9601e7dd67b0640f482e35041f22", "Frozen canonical caller source changed.");
var callerPdb = Path.ChangeExtension(caller.path, ".pdb");
var callerPdbHash = Hash(callerPdb);
var oracle = Pin(Path.Combine(root, "artifacts/resource-reference-exception/oracle/PresentationFramework.dll"));
Require(oracle.sha256 == "2446f9a76b605f910a3c90fe4134f7b9c96b13f4b742b646363e7c5a43d69609", "Genuine implementation bytes differ.");
var invocations = new List<object>();
Run("product-metadata", [Path.Combine(home, "Metadata/bin/Release/net10.0/MetadataReader.dll"), actorPath], "product-metadata.json");
CompareMetadata(Path.Combine(home, "records/reference-metadata.json"), Path.Combine(records, "product-metadata.json"));
Run("same-process-probe", [Path.Combine(home, "Probe/bin/Release/net10.0/Probe.dll"), caller.path, Path.Combine(records, "same-process-observations.json"), oracle.path, actor.path]);
Run("focused-build", ["build", Path.Combine(home, "FocusedTests"), "-c", "Release", "-t:Rebuild", "-m:1", "-p:BuildInParallel=false", "-p:UseSharedCompilation=false", "--disable-build-servers", "-p:ProductAssemblyPath=" + actor.path]);
var output = Path.Combine(home, "FocusedTests/bin/Release/net10.0");
var runnerActor = Pin(Path.Combine(output, "PresentationFramework.dll"));
var runnerPdb = Path.ChangeExtension(runnerActor.path, ".pdb");
var runnerCaller = Pin(Path.Combine(output, "BamlLocalizableResourceKey.Genuine.dll"));
var runnerCallerPdb = Path.ChangeExtension(runnerCaller.path, ".pdb");
Require(runnerActor.sha256 == actor.sha256 && runnerActor.mvid == actor.mvid && Hash(runnerPdb) == pdbHash && runnerCaller.sha256 == caller.sha256 && runnerCaller.mvid == caller.mvid && Hash(runnerCallerPdb) == callerPdbHash, "Runner DLL/PDB/caller must equal independently frozen originals before launch.");
var manifestPath = Path.Combine(records, "prelaunch-manifest.json");
var manifest = new { actor, actorPdb, pdbHash, source, sourceHash, caller, callerPdb, callerPdbHash, callerSource, callerSourceHash, oracle, runnerActor, runnerPdb, runnerCaller, runnerCallerPdb };
File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
var manifestHash = Hash(manifestPath);
Run("focused-coverage", [Path.Combine(output, "FocusedTests.dll"), "--coverage", "--coverage-output-format", "cobertura", "--coverage-output", "coverage.cobertura.xml", "--results-directory", Path.Combine(records, "coverage")], manifest: manifestPath);
File.Copy(Path.Combine(output, "runtime-evidence.json"), Path.Combine(records, "collector-runtime-evidence.json"), true);
VerifyStable();
Run("focused-plain", [Path.Combine(output, "FocusedTests.dll"), "--results-directory", Path.Combine(records, "plain")], manifest: manifestPath);
File.Copy(Path.Combine(output, "runtime-evidence.json"), Path.Combine(records, "plain-runtime-evidence.json"), true);
VerifyStable();
var report = Path.Combine(records, "coverage/coverage.cobertura.xml");
Run("coverage-gate", [Path.Combine(root, "validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll"), "--source-root", root, "--report", report, "--receipt", Path.Combine(records, "coverage-receipt.json"), "--file", "src/RPF.PresentationFramework/Markup/Localizer/BamlLocalizableResourceKey.cs"]);
File.WriteAllText(Path.Combine(records, "verification.json"), JsonSerializer.Serialize(new { manifest, manifestHash, invocations, allOriginalsAndRunnerCopiesRestored = true, wholeNewFileSingleUnfilteredActualDllReport = report, canonical = "Microsoft.WindowsDesktop.App.Ref 10.0.13", genuine = "Official WindowsDesktop runtime 10.0.12; public API only; no native Windows code required for this key", hashMethod = "Raw hashes compared in same process isolated ALCs; nothing dropped or normalized" }, new JsonSerializerOptions { WriteIndented = true }));
foreach (var path in Directory.EnumerateFiles(records, "*", SearchOption.AllDirectories).Where(path => path.EndsWith(".log", StringComparison.Ordinal) || path.EndsWith(".xml", StringComparison.Ordinal) || Path.GetFileName(path) is "same-process-observations.json" or "collector-runtime-evidence.json" or "plain-runtime-evidence.json"))
{
    using var input = File.OpenRead(path);
    using var outputZip = File.Create(path + ".gz");
    using var compressed = new GZipStream(outputZip, CompressionLevel.SmallestSize);
    input.CopyTo(compressed);
}
Console.WriteLine("PASS: actual product metadata, 1235 full raw-hash oracle rows, focused coverage/plain, pinned originals/runtime paths+MVIDs, all collector restores, whole-file coverage gate.");

void VerifyStable()
{
    Require(Hash(actor.path) == actor.sha256 && Hash(actorPdb) == pdbHash && Hash(source) == sourceHash && Hash(caller.path) == caller.sha256 && Hash(callerPdb) == callerPdbHash && Hash(callerSource) == callerSourceHash && Hash(oracle.path) == oracle.sha256 && Hash(manifestPath) == manifestHash, "Frozen original/source/caller/oracle/manifest changed.");
    Require(Hash(runnerActor.path) == actor.sha256 && Hash(runnerPdb) == pdbHash && Hash(runnerCaller.path) == caller.sha256 && Hash(runnerCallerPdb) == callerPdbHash, "Collector failed exact DLL/PDB/caller restoration.");
}
void Run(string name, string[] arguments, string? outputFile = null, string? manifest = null)
{
    var start = new ProcessStartInfo(dotnet) { WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true };
    start.Environment["COMPlus_ReadyToRun"] = "0";
    start.Environment["DOTNET_PROCESSOR_COUNT"] = "2";
    if (manifest is not null) start.Environment["BAML_KEY_MANIFEST"] = manifest;
    foreach (var argument in arguments) start.ArgumentList.Add(argument);
    using var process = Process.Start(start)!;
    var stdout = process.StandardOutput.ReadToEndAsync();
    var stderr = process.StandardError.ReadToEndAsync();
    process.WaitForExit();
    var text = stdout.GetAwaiter().GetResult() + stderr.GetAwaiter().GetResult();
    File.WriteAllText(Path.Combine(records, name + ".log"), text);
    if (outputFile is not null) File.WriteAllText(Path.Combine(records, outputFile), text);
    invocations.Add(new { name, arguments, process.ExitCode });
    Require(process.ExitCode == 0, name + " failed: " + text);
}
static void CompareMetadata(string reference, string candidate)
{
    var expected = JsonNode.Parse(File.ReadAllText(reference))!;
    var actual = JsonNode.Parse(File.ReadAllText(candidate))!;
    var declarations = new List<JsonNode>();
    foreach (var document in new[] { expected, actual })
    {
        var declaration = document["records"]!.AsArray().Single()!.DeepClone();
        declaration.AsObject().Remove("path"); declaration.AsObject().Remove("sha256");
        foreach (var key in new[] { "methods", "properties" }) declaration[key] = new JsonArray(declaration[key]!.AsArray().OrderBy(x => x!["name"]!.ToString() + x["signature"]!.ToJsonString(), StringComparer.Ordinal).Select(x => x!.DeepClone()).ToArray());
        declarations.Add(declaration);
        foreach (var scope in document["scopes"]!.AsArray())
        foreach (var key in new[] { "assemblyAttributes", "moduleAttributes" })
            Require(!scope![key]!.AsArray().Any(x => x!["name"]!.ToString() is "System.Runtime.CompilerServices.NullableContextAttribute" or "System.Runtime.CompilerServices.NullableAttribute"), "Unexpected ambient nullable metadata.");
    }
    Require(JsonNode.DeepEquals(declarations[0], declarations[1]), "Full public/protected canonical metadata differs.");
}
static PinRecord Pin(string path) => new(Path.GetFullPath(path), Hash(path), Mvid(path));
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static Guid Mvid(string path) { using var pe = new PEReader(File.OpenRead(path)); var reader = pe.GetMetadataReader(); return reader.GetGuid(reader.GetModuleDefinition().Mvid); }
static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
sealed record PinRecord(string path, string sha256, Guid mvid);
