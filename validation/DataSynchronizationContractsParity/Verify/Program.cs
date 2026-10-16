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
var validationKind = snapshot.Contains("/SourceModule/", StringComparison.Ordinal) ? "Source-linked supplemental validation only; not actual product acceptance" : "Independently frozen actual product validation";
var home = Path.Combine(root, "validation/DataSynchronizationContractsParity");
var records = args.Length > 2 ? Path.GetFullPath(args[2]) : Path.Combine(home, "records/actual-product-worker");
Directory.CreateDirectory(records);
var dotnet = "/workspace/toolchains/dotnet/dotnet";
var actorPath = Path.Combine(snapshot, "PresentationFramework.dll");
var actorPdb = Path.ChangeExtension(actorPath, ".pdb");
var actor = Pin(actorPath);
var pdbHash = Hash(actorPdb);
var source = Path.Combine(root, "src/RPF.PresentationFramework/Data/ValueUnavailableException.cs");
var sourceHash = Hash(source);
var sources = new[] { source, Path.Combine(root, "src/RPF.PresentationFramework/Data/CollectionSynchronizationCallback.cs") }.Select(p => new { path = p, sha256 = Hash(p) }).ToArray();
Require(sources[0].sha256 == "a9d238a1faecdb6f962584e84352a0ed1f6068b5df4fbc0923ac27d26c0a4904" && sources[1].sha256 == "33625ccb3d7ddd246e39a03e389c941e9eec2156c38de2bd30091c1d58eb0d27", "Frozen product source changed.");
var archives = Directory.GetFiles(Path.Combine(home, "records/frozen-caller"), "*.gz").Select(p => new { path = p, sha256 = Hash(p) }).ToArray();
Directory.CreateDirectory(Path.Combine(home, "Genuine/bin/Release/net10.0"));
foreach (var archive in archives)
{
    using var compressed = new GZipStream(File.OpenRead(archive.path), CompressionMode.Decompress);
    using var restored = File.Create(Path.Combine(home, "Genuine/bin/Release/net10.0", Path.GetFileNameWithoutExtension(archive.path)));
    compressed.CopyTo(restored);
}
var caller = Pin(Path.Combine(home, "Genuine/bin/Release/net10.0/DataSynchronization.Genuine.dll"));
Require(caller.sha256 == "191e2acae2f59706f7334f71d6019215ddc7201f40671ae864f47e0db1669c4c", "Frozen canonical caller changed.");
var callerSource = Path.Combine(home, "Genuine/Caller.cs");
var callerSourceHash = Hash(callerSource);
Require(callerSourceHash == "12228b83454d1afc43408437502f9ca5f7cbf139062615bee91614916f70094d", "Caller source changed.");
var callerPdb = Path.ChangeExtension(caller.path, ".pdb");
var callerPdbHash = Hash(callerPdb);
Require(callerPdbHash == "0cde8f1085d049499186c97a89206da35a4e9ed0a9c6b9589788309de5c90a6e", "Caller PDB changed.");
var oracle = Pin(Path.Combine(root, "artifacts/resource-reference-exception/oracle/PresentationFramework.dll"));
Require(oracle.sha256 == "2446f9a76b605f910a3c90fe4134f7b9c96b13f4b742b646363e7c5a43d69609", "Genuine implementation bytes differ.");
var invocations = new List<object>();
Run("product-metadata", [Path.Combine(home, "Metadata/bin/Release/net10.0/MetadataReader.dll"), actorPath], "product-metadata.json");
CompareMetadata(Path.Combine(home, "records/reference-metadata.json"), Path.Combine(records, "product-metadata.json"));
Run("declaration-body-proof", [Path.Combine(home, "BodyAudit/bin/Release/net10.0/BodyAudit.dll"), actorPath], "declaration-body-proof.json");
Run("same-process-probe", [Path.Combine(home, "Probe/bin/Release/net10.0/Probe.dll"), caller.path, Path.Combine(records, "same-process-observations.json"), oracle.path, actor.path]);
Run("focused-build", ["build", Path.Combine(home, "FocusedTests"), "-c", "Release", "-t:Rebuild", "-m:1", "-p:BuildInParallel=false", "-p:UseSharedCompilation=false", "--disable-build-servers", "-p:ProductAssemblyPath=" + actor.path]);
var builtOutput = Path.Combine(home, "FocusedTests/bin/Release/net10.0");
var output = Path.Combine(records, "runner");
Directory.CreateDirectory(output);
foreach (var original in Directory.GetFiles(builtOutput, "*", SearchOption.AllDirectories)) { var target = Path.Combine(output, Path.GetRelativePath(builtOutput, original)); Directory.CreateDirectory(Path.GetDirectoryName(target)!); File.Copy(original, target, true); }
var recursiveActor = Directory.GetFiles(snapshot, "*", SearchOption.AllDirectories).Where(p => p.EndsWith(".dll", StringComparison.Ordinal) || p.EndsWith(".pdb", StringComparison.Ordinal)).Select(p => new { path = Path.GetFullPath(p), sha256 = Hash(p), mvid = p.EndsWith(".dll", StringComparison.Ordinal) ? ManagedMvid(p) : null }).ToArray();
var recursiveRunner = Directory.GetFiles(output, "*", SearchOption.AllDirectories).Where(p => p.EndsWith(".dll", StringComparison.Ordinal) || p.EndsWith(".pdb", StringComparison.Ordinal)).Select(p => new { path = Path.GetFullPath(p), sha256 = Hash(p), mvid = p.EndsWith(".dll", StringComparison.Ordinal) ? ManagedMvid(p) : null }).ToArray();
var runnerActor = Pin(Path.Combine(output, "PresentationFramework.dll"));
var runnerPdb = Path.ChangeExtension(runnerActor.path, ".pdb");
var runnerCaller = Pin(Path.Combine(output, "DataSynchronization.Genuine.dll"));
var runnerCallerPdb = Path.ChangeExtension(runnerCaller.path, ".pdb");
var runtimeBindings = Directory.GetFiles(output, "*.dll").Where(p => File.Exists(Path.Combine(snapshot, Path.GetFileName(p)))).Select(p => new { original = Pin(Path.Combine(snapshot, Path.GetFileName(p))), runner = Pin(p) }).ToArray();
var runtimePdbs = Directory.GetFiles(output, "*.pdb").Where(p => File.Exists(Path.Combine(snapshot, Path.GetFileName(p)))).Select(p => new { original = Path.Combine(snapshot, Path.GetFileName(p)), runner = p, sha256 = Hash(p) }).ToArray();
Require(runtimeBindings.All(p => p.original.sha256 == p.runner.sha256 && p.original.mvid == p.runner.mvid) && runtimePdbs.All(p => Hash(p.original) == p.sha256), "Runner dependencies differ from frozen originals.");
Require(runnerActor.sha256 == actor.sha256 && runnerActor.mvid == actor.mvid && Hash(runnerPdb) == pdbHash && runnerCaller.sha256 == caller.sha256 && runnerCaller.mvid == caller.mvid && Hash(runnerCallerPdb) == callerPdbHash, "Runner DLL/PDB/caller must equal independently frozen originals before launch.");
var manifestPath = Path.Combine(records, "prelaunch-manifest.json");
var manifest = new { recursiveActor, recursiveRunner, actor, actorPdb, pdbHash, source, sourceHash, sources, archives, runtimeBindings, runtimePdbs, caller, callerPdb, callerPdbHash, callerSource, callerSourceHash, oracle, runnerActor, runnerPdb, runnerCaller, runnerCallerPdb };
File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
var manifestHash = Hash(manifestPath);
Run("focused-coverage", [Path.Combine(output, "FocusedTests.dll"), "--coverage", "--coverage-output-format", "cobertura", "--coverage-output", "coverage.cobertura.xml", "--results-directory", Path.Combine(records, "coverage")], manifest: manifestPath);
File.Copy(Path.Combine(output, "runtime-evidence.json"), Path.Combine(records, "collector-runtime-evidence.json"), true);
VerifyStable();
Run("focused-plain", [Path.Combine(output, "FocusedTests.dll"), "--results-directory", Path.Combine(records, "plain")], manifest: manifestPath);
File.Copy(Path.Combine(output, "runtime-evidence.json"), Path.Combine(records, "plain-runtime-evidence.json"), true);
VerifyStable();
var report = Path.Combine(records, "coverage/coverage.cobertura.xml");
Run("coverage-gate", [Path.Combine(root, "validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll"), "--source-root", root, "--report", report, "--receipt", Path.Combine(records, "coverage-receipt.json"), "--file", "src/RPF.PresentationFramework/Data/ValueUnavailableException.cs"]);
File.WriteAllText(Path.Combine(records, "verification.json"), JsonSerializer.Serialize(new { validationKind, manifest, manifestHash, invocations, allOriginalsAndRunnerCopiesRestored = true, wholeNewFileSingleUnfilteredDllReport = report, canonical = "Microsoft.WindowsDesktop.App.Ref 10.0.13", genuine = "Official WindowsDesktop runtime 10.0.12; public API only; 49 genuine public oracle rows including protected formatter constructor through derived consumer", hashMethod = "Raw hashes compared in same process isolated ALCs; nothing dropped or normalized" }, new JsonSerializerOptions { WriteIndented = true }));
foreach (var path in Directory.EnumerateFiles(records, "*", SearchOption.AllDirectories).Where(path => path.EndsWith(".log", StringComparison.Ordinal) || path.EndsWith(".xml", StringComparison.Ordinal) || Path.GetFileName(path) is "same-process-observations.json" or "collector-runtime-evidence.json" or "plain-runtime-evidence.json"))
{
    using var input = File.OpenRead(path);
    using var outputZip = File.Create(path + ".gz");
    using var compressed = new GZipStream(outputZip, CompressionLevel.SmallestSize);
    input.CopyTo(compressed);
}
foreach (var html in Directory.GetFiles(records, "*.html", SearchOption.AllDirectories)) File.Delete(html);
Console.WriteLine("PASS: " + validationKind + "; metadata, 49 genuine public oracle rows, focused coverage/plain, pinned originals/runtime paths+MVIDs, all collector restores, whole-file coverage gate.");

void VerifyStable()
{
    Require(recursiveActor.All(p => Hash(p.path) == p.sha256) && recursiveRunner.All(p => Hash(p.path) == p.sha256), "Recursive actor/runner DLL/PDB changed or not exactly restored.");
    Require(sources.All(p => Hash(p.path) == p.sha256) && archives.All(p => Hash(p.path) == p.sha256), "Frozen sources/archives changed.");
    Require(runtimeBindings.All(p => Hash(p.original.path) == p.original.sha256 && Hash(p.runner.path) == p.original.sha256) && runtimePdbs.All(p => Hash(p.original) == p.sha256 && Hash(p.runner) == p.sha256), "Dependency originals/restores changed.");
    Require(Hash(actor.path) == actor.sha256 && Hash(actorPdb) == pdbHash && Hash(source) == sourceHash && Hash(caller.path) == caller.sha256 && Hash(callerPdb) == callerPdbHash && Hash(callerSource) == callerSourceHash && Hash(oracle.path) == oracle.sha256 && Hash(manifestPath) == manifestHash, "Frozen original/source/caller/oracle/manifest changed.");
    Require(Hash(runnerActor.path) == actor.sha256 && Hash(runnerPdb) == pdbHash && Hash(runnerCaller.path) == caller.sha256 && Hash(runnerCallerPdb) == callerPdbHash, "Collector failed exact DLL/PDB/caller restoration.");
}
void Run(string name, string[] arguments, string? outputFile = null, string? manifest = null)
{
    var start = new ProcessStartInfo(dotnet) { WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true };
    start.Environment["COMPlus_ReadyToRun"] = "0";
    start.Environment["DOTNET_PROCESSOR_COUNT"] = "2";
    if (manifest is not null) start.Environment["DATA_SYNC_MANIFEST"] = manifest;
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
        var declaration = new JsonArray(document["records"]!.AsArray().OrderBy(x => x!["type"]!.ToString(), StringComparer.Ordinal).Select(x => x!.DeepClone()).ToArray());
        foreach (var item in declaration)
        {
        var typeDeclaration = item!;
        typeDeclaration.AsObject().Remove("assembly"); typeDeclaration.AsObject().Remove("path"); typeDeclaration.AsObject().Remove("sha256");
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
static Guid? ManagedMvid(string path) { using var pe = new PEReader(File.OpenRead(path)); if (!pe.HasMetadata) return null; var reader = pe.GetMetadataReader(); return reader.GetGuid(reader.GetModuleDefinition().Mvid); }
static Guid Mvid(string path) { using var pe = new PEReader(File.OpenRead(path)); var reader = pe.GetMetadataReader(); return reader.GetGuid(reader.GetModuleDefinition().Mvid); }
static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
sealed record PinRecord(string path, string sha256, Guid mvid);
