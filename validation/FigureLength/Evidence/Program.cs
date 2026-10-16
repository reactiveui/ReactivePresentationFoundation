using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

var actorDirectory = Path.GetFullPath(args[0]);
var executionDirectory = Path.GetFullPath(args[1]);
var test = Path.GetFullPath(args[2]);
var prefix = Path.GetFullPath(args[3]);
var product = Path.Combine(executionDirectory,"PresentationFramework.dll");
var actorProduct = Path.Combine(actorDirectory,"PresentationFramework.dll");
var caller = Path.GetFullPath(Environment.GetEnvironmentVariable("FIGURE_LENGTH_CALLER") ?? throw new InvalidOperationException("Select the frozen canonical consumer."));
var expectedMvid = Mvid(actorProduct);
foreach (var actorFile in Directory.GetFiles(actorDirectory).Where(p => Path.GetExtension(p) is ".dll" or ".pdb"))
{
    var copy = Path.Combine(executionDirectory,Path.GetFileName(actorFile));
    if (!File.Exists(copy) || Hash(copy) != Hash(actorFile)) throw new InvalidOperationException("Prelaunch copied actor mismatch: " + copy);
}
if (Mvid(product) != expectedMvid) throw new InvalidOperationException("Prelaunch copied actor MVID mismatch.");
var paths = Directory.GetFiles(actorDirectory).Concat(Directory.GetFiles(executionDirectory)).Concat(Directory.GetFiles(Path.GetDirectoryName(test)!)).Concat(Directory.GetFiles(Path.GetDirectoryName(caller)!)).Where(p => Path.GetExtension(p) is ".dll" or ".pdb" or ".json").Distinct().Order(StringComparer.Ordinal).ToArray();
var before = paths.ToDictionary(p => p,Hash);
var coverage = args.Skip(4).Contains("--coverage",StringComparer.Ordinal);
var receipt = prefix + "-before.json";
File.WriteAllText(receipt,JsonSerializer.Serialize(new { actorProduct, product, expectedMvid, coverage, files = before },new JsonSerializerOptions { WriteIndented = true }));
var start = new ProcessStartInfo("/workspace/toolchains/dotnet/dotnet");
start.ArgumentList.Add(test);
foreach (var option in args.Skip(4)) start.ArgumentList.Add(option);
start.Environment["FIGURE_LENGTH_ACTOR"] = product;
start.Environment["FIGURE_LENGTH_EXPECTED_ACTOR_PATH"] = product;
start.Environment["FIGURE_LENGTH_EXPECTED_MVID"] = expectedMvid.ToString();
start.Environment["FIGURE_LENGTH_CALLER_EXPECTED_MVID"] = Mvid(caller).ToString();
start.Environment["FIGURE_LENGTH_CALLER_ORIGINAL_SHA256"] = before[caller];
start.Environment["FIGURE_LENGTH_ORIGINAL_SHA256"] = before[product];
start.Environment["FIGURE_LENGTH_COVERAGE"] = coverage ? "1" : "0";
start.Environment["FIGURE_LENGTH_EXECUTION_RECEIPT"] = receipt;
start.Environment["FIGURE_LENGTH_OBSERVATION"] = prefix + "-runtime.json";
using var process = Process.Start(start)!;
process.WaitForExit();
var after = paths.ToDictionary(p => p,Hash);
var restored = before.All(pair => after[pair.Key] == pair.Value);
File.WriteAllText(prefix + "-after.json",JsonSerializer.Serialize(new { process.ExitCode, restored, files = after },new JsonSerializerOptions { WriteIndented = true }));
if (!restored) throw new InvalidOperationException("Collector failed to restore pinned DLL/PDB inputs.");
Environment.ExitCode = process.ExitCode;
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static Guid Mvid(string path) { using var pe = new PEReader(File.OpenRead(path)); var reader = pe.GetMetadataReader(); return reader.GetGuid(reader.GetModuleDefinition().Mvid); }
