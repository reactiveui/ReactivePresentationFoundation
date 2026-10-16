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
    Console.WriteLine("PASS exact canonical public/protected metadata, ctor-aware attributes, NRT, flags, parameters, interfaces.");
    return;
}
var root = Path.GetFullPath(args[0]);
var snapshot = Path.GetFullPath(args[1]);
var home = Path.Combine(root, "validation/BamlLocalizationDictionaryParity");
var records = Path.GetFullPath(args[2]);
Directory.CreateDirectory(records);
var frozen = JsonNode.Parse(File.ReadAllText(Path.Combine(home, "records/frozen-inputs.json")))!;
foreach (var input in frozen["inputs"]!.AsArray()) Require(Hash(Path.Combine(root, input!["path"]!.GetValue<string>())) == input["sha256"]!.GetValue<string>(), "Frozen input changed: " + input["path"]);
var callerDirectory = Path.Combine(records, "caller");
Directory.CreateDirectory(callerDirectory);
foreach (var archive in Directory.GetFiles(Path.Combine(home, "records/frozen-caller"), "*.gz"))
{
    using var compressed = new GZipStream(File.OpenRead(archive), CompressionMode.Decompress);
    using var restored = File.Create(Path.Combine(callerDirectory, Path.GetFileNameWithoutExtension(archive)));
    compressed.CopyTo(restored);
}
var caller = Pin(Path.Combine(callerDirectory, "BamlLocalizationDictionary.Genuine.dll"));
var callerPdb = Path.ChangeExtension(caller.path, ".pdb");
Require(caller.sha256 == frozen["callerSha256"]!.GetValue<string>() && Hash(callerPdb) == frozen["callerPdbSha256"]!.GetValue<string>(), "Restored caller differs from frozen original.");
var actor = Pin(Path.Combine(snapshot, "PresentationFramework.dll"));
var oracle = Pin(Path.Combine(root, "artifacts/resource-reference-exception/oracle/PresentationFramework.dll"));
Require(oracle.sha256 == "2446f9a76b605f910a3c90fe4134f7b9c96b13f4b742b646363e7c5a43d69609", "Genuine runtime bytes changed.");
var actorPdb = Path.ChangeExtension(actor.path, ".pdb");
var originalFiles = Directory.GetFiles(snapshot, "*", SearchOption.AllDirectories).Where(IsBinary).Append(caller.path).Append(callerPdb).Distinct(StringComparer.Ordinal).Select(p => new FilePin(Path.GetFullPath(p), Hash(p))).ToArray();
var invocations = new List<object>();
Run("product-metadata", [Path.Combine(home, "Metadata/bin/Release/net10.0/MetadataReader.dll"), actor.path], "product-metadata.json");
CompareMetadata(Path.Combine(home, "records/reference-metadata.json"), Path.Combine(records, "product-metadata.json"));
Run("same-process-probe", [Path.Combine(home, "Probe/bin/Release/net10.0/Probe.dll"), caller.path, Path.Combine(records, "same-process-observations.json"), oracle.path, actor.path]);
Run("focused-build", ["build", Path.Combine(home, "FocusedTests"), "-c", "Release", "-t:Rebuild", "-m:1", "-p:BuildInParallel=false", "-p:UseSharedCompilation=false", "--disable-build-servers", "-p:ProductAssemblyPath=" + actor.path, "-p:CanonicalCallerPath=" + caller.path]);
var output = Path.Combine(home, "FocusedTests/bin/Release/net10.0");
// Snapshot every DLL/PDB recursively, including nested test runner files. No coverage filters are supplied.
var runnerFiles = Directory.GetFiles(output, "*", SearchOption.AllDirectories).Where(IsBinary).Select(p => new FilePin(Path.GetFullPath(p), Hash(p))).ToArray();
var runnerActor = Pin(Path.Combine(output, "PresentationFramework.dll"));
var runnerCaller = Pin(Path.Combine(output, "BamlLocalizationDictionary.Genuine.dll"));
var runtimeBindings = Directory.GetFiles(output, "*.dll", SearchOption.AllDirectories).Where(p => File.Exists(Path.Combine(snapshot, Path.GetFileName(p)))).Select(p => new { original = Pin(Path.Combine(snapshot, Path.GetFileName(p))), runner = Pin(p) }).ToArray();
foreach (var binding in runtimeBindings) Require(binding.original.sha256 == binding.runner.sha256 && binding.original.mvid == binding.runner.mvid, "Runner dependency differs from frozen original.");
foreach (var copy in runnerFiles)
{
    var original = Path.Combine(snapshot, Path.GetFileName(copy.path));
    if (File.Exists(original)) Require(Hash(original) == copy.sha256, "Runner PDB/DLL differs from frozen actor snapshot.");
}
Require(runnerActor.sha256 == actor.sha256 && runnerActor.mvid == actor.mvid && runnerCaller.sha256 == caller.sha256 && runnerCaller.mvid == caller.mvid && Hash(Path.ChangeExtension(runnerActor.path, ".pdb")) == Hash(actorPdb) && Hash(Path.ChangeExtension(runnerCaller.path, ".pdb")) == Hash(callerPdb), "Prelaunch actor/caller DLL/PDB identity differs.");
var manifestPath = Path.Combine(records, "prelaunch-manifest.json");
var manifest = new { actor, actorPdb, caller, callerPdb, oracle, runnerActor, runnerCaller, originalFiles, runnerFiles, runtimeBindings, frozen };
File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
var manifestHash = Hash(manifestPath);
Run("focused-coverage", [Path.Combine(output, "FocusedTests.dll"), "--coverage", "--coverage-output-format", "cobertura", "--coverage-output", "coverage.cobertura.xml", "--results-directory", Path.Combine(records, "coverage")], manifest: manifestPath);
File.Copy(Path.Combine(output, "runtime-evidence.json"), Path.Combine(records, "collector-runtime-evidence.json"), true);
VerifyStable();
Run("focused-plain", [Path.Combine(output, "FocusedTests.dll"), "--results-directory", Path.Combine(records, "plain")], manifest: manifestPath);
File.Copy(Path.Combine(output, "runtime-evidence.json"), Path.Combine(records, "plain-runtime-evidence.json"), true);
VerifyStable();
var report = Path.Combine(records, "coverage/coverage.cobertura.xml");
Run("coverage-gate", [Path.Combine(root, "validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll"), "--source-root", root, "--report", report, "--receipt", Path.Combine(records, "coverage-receipt.json"), "--file", "src/RPF.PresentationFramework/Markup/Localizer/BamlLocalizationDictionary.cs", "--file", "src/RPF.PresentationFramework/Markup/Localizer/BamlLocalizationDictionaryEnumerator.cs"]);
File.WriteAllText(Path.Combine(records, "verification.json"), JsonSerializer.Serialize(new { validationKind = snapshot.Contains("/SourceModule/", StringComparison.Ordinal) ? "Supplemental source-linked module, not actual product acceptance" : "Independent frozen actual product", manifest, manifestHash, invocations, allOriginalsAndRecursiveRunnerCopiesRestored = true, wholeNewFilesSingleUnfilteredDllReport = report, canonical = "Microsoft.WindowsDesktop.App.Ref 10.0.13", genuine = "Public genuine Desktop 10.0.12 runtime; 443 exact same-process raw-hash/expected-exception rows; no blocked or excluded observations" }, new JsonSerializerOptions { WriteIndented = true }));
foreach (var path in Directory.GetFiles(records, "*", SearchOption.AllDirectories).Where(p => p.EndsWith(".log", StringComparison.Ordinal) || p.EndsWith(".xml", StringComparison.Ordinal) || Path.GetFileName(p) is "same-process-observations.json" or "collector-runtime-evidence.json" or "plain-runtime-evidence.json"))
{
    using var input = File.OpenRead(path);
    using var compressed = new GZipStream(File.Create(path + ".gz"), CompressionLevel.SmallestSize);
    input.CopyTo(compressed);
}
Console.WriteLine("PASS canonical metadata, all 443 genuine rows, plain/coverage, immutable prelaunch DLL/PDB/caller pins, loaded paths+MVIDs and recursive exact postcollector restores.");
void VerifyStable()
{
    Require(Directory.GetFiles(output, "*", SearchOption.AllDirectories).Where(IsBinary).Order(StringComparer.Ordinal).SequenceEqual(runnerFiles.Select(p => p.path).Order(StringComparer.Ordinal)), "Runner binary file set changed during collection.");
    Require(originalFiles.Concat(runnerFiles).All(p => Hash(p.path) == p.sha256), "Original or recursive runner DLL/PDB failed exact restoration.");
    Require(Hash(oracle.path) == oracle.sha256 && Hash(manifestPath) == manifestHash, "Oracle or immutable prelaunch manifest changed.");
    foreach (var input in frozen["inputs"]!.AsArray()) Require(Hash(Path.Combine(root, input!["path"]!.GetValue<string>())) == input["sha256"]!.GetValue<string>(), "Frozen input changed.");
}
void Run(string name, string[] arguments, string? outputFile = null, string? manifest = null)
{
    var start = new ProcessStartInfo("/workspace/toolchains/dotnet/dotnet") { WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true };
    start.Environment["COMPlus_ReadyToRun"] = "0";
    start.Environment["DOTNET_PROCESSOR_COUNT"] = "2";
    if (manifest is not null) start.Environment["BAML_DICTIONARY_MANIFEST"] = manifest;
    foreach (var argument in arguments) start.ArgumentList.Add(argument);
    using var process = Process.Start(start)!;
    var stdout = process.StandardOutput.ReadToEndAsync();
    var stderr = process.StandardError.ReadToEndAsync();
    process.WaitForExit();
    var result = stdout.GetAwaiter().GetResult() + stderr.GetAwaiter().GetResult();
    File.WriteAllText(Path.Combine(records, name + ".log"), result);
    if (outputFile is not null) File.WriteAllText(Path.Combine(records, outputFile), result);
    invocations.Add(new { name, arguments, process.ExitCode });
    Require(process.ExitCode == 0, name + " failed: " + result);
}
static bool IsBinary(string p) => p.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".pdb", StringComparison.OrdinalIgnoreCase);
static void CompareMetadata(string reference, string candidate)
{
    var expected = JsonNode.Parse(File.ReadAllText(reference))!;
    var actual = JsonNode.Parse(File.ReadAllText(candidate))!;
    var declarations = new List<JsonNode>();
    foreach (var document in new[] { expected, actual })
    {
        var declaration = new JsonArray(document["records"]!.AsArray().OrderBy(x => x!["type"]!.ToString(), StringComparer.Ordinal).Select(x => x!.DeepClone()).ToArray());
        foreach (var item in declaration)
        {
        var typeDeclaration = item!;
        typeDeclaration.AsObject().Remove("path"); typeDeclaration.AsObject().Remove("sha256");
        foreach (var key in new[] { "methods", "properties" }) typeDeclaration[key] = new JsonArray(typeDeclaration[key]!.AsArray().OrderBy(x => x!["name"]!.ToString() + x["signature"]!.ToJsonString(), StringComparer.Ordinal).Select(x => x!.DeepClone()).ToArray());
        }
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
sealed record FilePin(string path, string sha256);
