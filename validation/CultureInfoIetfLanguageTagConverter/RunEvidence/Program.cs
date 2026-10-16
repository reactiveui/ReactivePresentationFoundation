using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

var actorDirectory = Path.GetFullPath(args[0]);
var executionDirectory = Path.GetFullPath(args[1]);
var test = Path.GetFullPath(args[2]);
var prefix = Path.GetFullPath(args[3]);
var product = Path.Combine(executionDirectory,"PresentationCore.dll");
var actorProduct = Path.Combine(actorDirectory,"PresentationCore.dll");
var expectedMvid = Mvid(actorProduct);
foreach (var actorFile in Directory.GetFiles(actorDirectory).Where(p => Path.GetExtension(p) is ".dll" or ".pdb"))
{
    var copy = Path.Combine(executionDirectory,Path.GetFileName(actorFile));
    if (!File.Exists(copy) || Hash(copy) != Hash(actorFile)) throw new InvalidOperationException("Prelaunch copied actor mismatch: " + copy);
}
if (Mvid(product) != expectedMvid) throw new InvalidOperationException("Prelaunch copied actor MVID mismatch.");
var canonicalCaller = Path.GetFullPath("validation/CultureInfoIetfLanguageTagConverter/Genuine/bin/Release/net10.0/CultureInfoIetf.Genuine.dll");
var copiedCaller = Path.Combine(executionDirectory, "CultureInfoIetf.Genuine.dll");
if (Hash(canonicalCaller) != Hash(copiedCaller)) throw new InvalidOperationException("Prelaunch canonical caller copy mismatch.");
var canonicalCallerPdb = Path.ChangeExtension(canonicalCaller, ".pdb");
var copiedCallerPdb = Path.ChangeExtension(copiedCaller, ".pdb");
if (Hash(canonicalCallerPdb) != Hash(copiedCallerPdb)) throw new InvalidOperationException("Prelaunch canonical caller PDB copy mismatch.");
var paths = new[] { canonicalCaller, canonicalCallerPdb }.Concat(Directory.GetFiles(actorDirectory)).Concat(Directory.GetFiles(executionDirectory)).Concat(Directory.GetFiles(Path.GetDirectoryName(test)!)).Where(p => Path.GetExtension(p) is ".dll" or ".pdb" or ".json").Distinct().Order(StringComparer.Ordinal).ToArray();
var before = paths.ToDictionary(p => p,Hash);
var coverage = args.Skip(4).Contains("--coverage",StringComparer.Ordinal);
var receipt = prefix + "-before.json";
File.WriteAllText(receipt,JsonSerializer.Serialize(new { actorProduct, product, expectedMvid, coverage, files = before },new JsonSerializerOptions { WriteIndented = true }));
var start = new ProcessStartInfo("/workspace/toolchains/dotnet/dotnet");
var identity = JsonSerializer.Serialize(new { actorPath = product, actorMvid = expectedMvid, originalActorSha256 = before[actorProduct], callerPath = copiedCaller, callerMvid = Mvid(canonicalCaller), originalCallerSha256 = before[canonicalCaller], actorOriginalPath = actorProduct, callerOriginalPath = canonicalCaller });
start.Environment["CULTURE_IETF_PRELAUNCH_IDENTITY"] = identity;
start.ArgumentList.Add(test);
foreach (var option in args.Skip(4)) start.ArgumentList.Add(option);
start.Environment["CULTURE_IETF_ACTOR"] = product;
start.Environment["CULTURE_IETF_EXPECTED_ACTOR_PATH"] = product;
start.Environment["CULTURE_IETF_EXPECTED_MVID"] = expectedMvid.ToString();
start.Environment["CULTURE_IETF_EXPECTED_CALLER_PATH"] = copiedCaller;
start.Environment["CULTURE_IETF_EXPECTED_CALLER_MVID"] = Mvid(canonicalCaller).ToString();
start.Environment["CULTURE_IETF_ORIGINAL_CALLER_SHA256"] = before[canonicalCaller];
start.Environment["CULTURE_IETF_ORIGINAL_SHA256"] = before[product];
start.Environment["CULTURE_IETF_COVERAGE"] = coverage ? "1" : "0";
start.Environment["CULTURE_IETF_EXECUTION_RECEIPT"] = receipt;
start.Environment["CULTURE_IETF_OBSERVATION"] = prefix + "-runtime.json";
using var process = Process.Start(start)!;
process.WaitForExit();
var after = paths.ToDictionary(p => p,Hash);
var restored = before.All(pair => after[pair.Key] == pair.Value);
File.WriteAllText(prefix + "-after.json",JsonSerializer.Serialize(new { process.ExitCode, restored, files = after },new JsonSerializerOptions { WriteIndented = true }));
if (!restored) throw new InvalidOperationException("Collector failed to restore pinned DLL/PDB inputs.");
Environment.ExitCode = process.ExitCode;
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static Guid Mvid(string path) { using var pe = new PEReader(File.OpenRead(path)); var reader = pe.GetMetadataReader(); return reader.GetGuid(reader.GetModuleDefinition().Mvid); }
