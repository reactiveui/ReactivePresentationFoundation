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
var canonicalCaller = Path.GetFullPath(Environment.GetEnvironmentVariable("MOUSE_ACTION_CANONICAL_CALLER") ?? throw new InvalidOperationException("The independently frozen canonical caller path is required."));
var canonicalCallerHash = Environment.GetEnvironmentVariable("MOUSE_ACTION_CANONICAL_CALLER_SHA256") ?? throw new InvalidOperationException("The independently frozen canonical caller SHA256 is required.");
if (Hash(canonicalCaller) != canonicalCallerHash) throw new InvalidOperationException("Canonical caller differs from its frozen SHA256.");
var callerCopy = Path.Combine(executionDirectory, Path.GetFileName(canonicalCaller));
if (!File.Exists(callerCopy) || !File.ReadAllBytes(canonicalCaller).AsSpan().SequenceEqual(File.ReadAllBytes(callerCopy)) || Hash(callerCopy) != canonicalCallerHash || Mvid(callerCopy) != Mvid(canonicalCaller)) throw new InvalidOperationException("Copied canonical caller differs in bytes, SHA256 or MVID from its independently pinned original.");
foreach (var actorFile in Directory.GetFiles(actorDirectory).Where(p => Path.GetExtension(p) is ".dll" or ".pdb"))
{
    var copy = Path.Combine(executionDirectory,Path.GetFileName(actorFile));
    if (!File.Exists(copy) || Hash(copy) != Hash(actorFile)) throw new InvalidOperationException("Prelaunch copied actor mismatch: " + copy);
}
if (Mvid(product) != expectedMvid) throw new InvalidOperationException("Prelaunch copied actor MVID mismatch.");
var modules = new[] { "PresentationCore.dll", "RPF.WindowsBase.dll", "System.Xaml.dll", "RPF.Core.dll" }.Select(name => Bind(Path.Combine(actorDirectory, name), Path.Combine(executionDirectory, name))).Append(Bind(canonicalCaller, callerCopy)).ToArray();
var paths = Directory.GetFiles(actorDirectory).Concat(Directory.GetFiles(executionDirectory)).Concat(Directory.GetFiles(Path.GetDirectoryName(test)!)).Append(canonicalCaller).Where(p => Path.GetExtension(p) is ".dll" or ".pdb" or ".json").Distinct().Order(StringComparer.Ordinal).ToArray();
var before = paths.ToDictionary(p => p,Hash);
var coverage = args.Skip(4).Contains("--coverage",StringComparer.Ordinal);
var receipt = prefix + "-before.json";
File.WriteAllText(receipt,JsonSerializer.Serialize(new { actorProduct, product, expectedMvid, coverage, modules, files = before },new JsonSerializerOptions { WriteIndented = true }));
var start = new ProcessStartInfo("/workspace/toolchains/dotnet/dotnet");
start.ArgumentList.Add(test);
foreach (var option in args.Skip(4)) start.ArgumentList.Add(option);
start.Environment["MOUSE_ACTION_ACTOR"] = product;
start.Environment["MOUSE_ACTION_EXPECTED_ACTOR_PATH"] = product;
start.Environment["MOUSE_ACTION_EXPECTED_MVID"] = expectedMvid.ToString();
start.Environment["MOUSE_ACTION_ORIGINAL_SHA256"] = before[product];
start.Environment["MOUSE_ACTION_COVERAGE"] = coverage ? "1" : "0";
start.Environment["MOUSE_ACTION_EXECUTION_RECEIPT"] = receipt;
start.Environment["MOUSE_ACTION_OBSERVATION"] = prefix + "-runtime.json";
using var process = Process.Start(start)!;
process.WaitForExit();
var after = paths.ToDictionary(p => p,Hash);
var restored = before.All(pair => after[pair.Key] == pair.Value);
File.WriteAllText(prefix + "-after.json",JsonSerializer.Serialize(new { process.ExitCode, restored, files = after },new JsonSerializerOptions { WriteIndented = true }));
if (!restored) throw new InvalidOperationException("Collector failed to restore pinned DLL/PDB inputs.");
Environment.ExitCode = process.ExitCode;
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static Guid Mvid(string path) { using var pe = new PEReader(File.OpenRead(path)); var reader = pe.GetMetadataReader(); return reader.GetGuid(reader.GetModuleDefinition().Mvid); }
static object Bind(string originalPath, string executionPath)
{
    if (!File.ReadAllBytes(originalPath).AsSpan().SequenceEqual(File.ReadAllBytes(executionPath)) || Hash(originalPath) != Hash(executionPath) || Mvid(originalPath) != Mvid(executionPath)) throw new InvalidOperationException("Independent prelaunch binding failed: " + executionPath);
    using var pe = new PEReader(File.OpenRead(originalPath));
    var reader = pe.GetMetadataReader();
    return new { name = reader.GetString(reader.GetAssemblyDefinition().Name), originalPath, executionPath, originalSha256 = Hash(originalPath), originalMvid = Mvid(originalPath), byteComparison = true };
}
