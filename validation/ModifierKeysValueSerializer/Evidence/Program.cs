using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

var actorDirectory = Path.GetFullPath(args[0]);
var executionDirectory = Path.GetFullPath(args[1]);
if (actorDirectory == executionDirectory || executionDirectory.StartsWith(actorDirectory + Path.DirectorySeparatorChar,StringComparison.Ordinal)) throw new InvalidOperationException("Actor must be independent of runner.");
var test = Path.GetFullPath(args[2]);
var prefix = Path.GetFullPath(args[3]);
var actorName = File.Exists(Path.Combine(actorDirectory,"RPF.WindowsBase.dll")) ? "RPF.WindowsBase.dll" : "WindowsBase.dll";
var product = Path.Combine(executionDirectory,actorName);
var actorProduct = Path.Combine(actorDirectory,actorName);
var canonicalCaller = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../records/frozen-caller/ModifierKeysValueSerializer.Genuine.dll"));
var caller = Path.Combine(executionDirectory, Path.GetFileName(canonicalCaller));
if (Hash(caller) != Hash(canonicalCaller)) throw new InvalidOperationException("Prelaunch canonical caller mismatch.");
var canonicalCallerPdb = Path.ChangeExtension(canonicalCaller,".pdb");
if (Hash(Path.ChangeExtension(caller,".pdb")) != Hash(canonicalCallerPdb)) throw new InvalidOperationException("Prelaunch canonical caller PDB mismatch.");
var expectedMvid = Mvid(actorProduct);
foreach (var actorFile in Directory.GetFiles(actorDirectory).Where(p => Path.GetExtension(p) is ".dll" or ".pdb"))
{
    var copy = Path.Combine(executionDirectory,Path.GetFileName(actorFile));
    if (!File.Exists(copy) || Hash(copy) != Hash(actorFile)) throw new InvalidOperationException("Prelaunch copied actor mismatch: " + copy);
}
if (Mvid(product) != expectedMvid) throw new InvalidOperationException("Prelaunch copied actor MVID mismatch.");
var paths = Directory.GetFiles(actorDirectory).Concat(Directory.GetFiles(executionDirectory)).Concat(Directory.GetFiles(Path.GetDirectoryName(canonicalCaller)!)).Where(p => Path.GetExtension(p) is ".dll" or ".pdb" or ".json").Distinct().Order(StringComparer.Ordinal).ToArray();
var before = paths.ToDictionary(p => p,Hash);
var oracle = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../records/official-public-probe.json"));
var oracleHash = Hash(oracle);
var coverage = args.Skip(4).Contains("--coverage",StringComparer.Ordinal);
var receipt = prefix + "-before.json";
File.WriteAllText(receipt,JsonSerializer.Serialize(new { actorProduct, product, expectedMvid, canonicalCaller, caller, callerMvid = Mvid(caller), oracle, oracleHash, coverage, files = before },new JsonSerializerOptions { WriteIndented = true }));
var start = new ProcessStartInfo("/workspace/toolchains/dotnet/dotnet");
start.ArgumentList.Add(test);
foreach (var option in args.Skip(4)) start.ArgumentList.Add(option);
start.Environment["MODIFIER_SERIALIZER_ACTOR"] = product;
start.Environment["MODIFIER_SERIALIZER_EXPECTED_ACTOR_PATH"] = product;
start.Environment["MODIFIER_SERIALIZER_EXPECTED_MVID"] = expectedMvid.ToString();
start.Environment["MODIFIER_SERIALIZER_EXPECTED_CALLER_PATH"] = caller;
start.Environment["MODIFIER_SERIALIZER_EXPECTED_CALLER_MVID"] = Mvid(caller).ToString();
start.Environment["COMPlus_ReadyToRun"] = "0";
start.Environment["MODIFIER_SERIALIZER_ORIGINAL_SHA256"] = before[product];
start.Environment["MODIFIER_SERIALIZER_COVERAGE"] = coverage ? "1" : "0";
start.Environment["MODIFIER_SERIALIZER_EXECUTION_RECEIPT"] = receipt;
start.Environment["MODIFIER_SERIALIZER_ORACLE"] = oracle;
start.Environment["MODIFIER_SERIALIZER_OBSERVATION"] = prefix + "-runtime.json";
using var process = Process.Start(start)!;
process.WaitForExit();
var after = paths.ToDictionary(p => p,Hash);
var restored = before.All(pair => after[pair.Key] == pair.Value);
File.WriteAllText(prefix + "-after.json",JsonSerializer.Serialize(new { process.ExitCode, restored, files = after },new JsonSerializerOptions { WriteIndented = true }));
if (Hash(oracle) != oracleHash) throw new InvalidOperationException("Immutable oracle changed.");
if (!restored) throw new InvalidOperationException("Collector failed to restore pinned DLL/PDB inputs.");
Environment.ExitCode = process.ExitCode;
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static Guid Mvid(string path) { using var pe = new PEReader(File.OpenRead(path)); var reader = pe.GetMetadataReader(); return reader.GetGuid(reader.GetModuleDefinition().Mvid); }
