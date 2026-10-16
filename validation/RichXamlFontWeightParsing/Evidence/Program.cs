using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

var actorDirectory = Path.GetFullPath(args[0]);
var executionDirectory = Path.GetFullPath(args[1]);
var caller = Path.Combine(executionDirectory, "FocusedTests.dll");
var prefix = Path.GetFullPath(args[2]);
var actorFiles = Directory.GetFiles(actorDirectory).Where(path => Path.GetExtension(path) is ".dll" or ".pdb").ToArray();
foreach (var file in actorFiles)
{
    var copy = Path.Combine(executionDirectory, Path.GetFileName(file));
    if (Hash(copy) != Hash(file)) throw new InvalidOperationException("Actor copy mismatch: " + copy);
}

var paths = actorFiles.Concat(Directory.GetFiles(executionDirectory).Where(path => Path.GetExtension(path) is ".dll" or ".pdb" or ".json")).Order(StringComparer.Ordinal).ToArray();
var before = paths.ToDictionary(path => path, Hash);
var expected = actorFiles.Where(path => Path.GetExtension(path) == ".dll")
    .ToDictionary(path => Path.GetFileName(path), path => new { path = Path.Combine(executionDirectory, Path.GetFileName(path)), mvid = Mvid(path), sha256 = Hash(path) });
expected.Add("FocusedTests.dll", new { path = caller, mvid = Mvid(caller), sha256 = Hash(caller) });
var receipt = prefix + "-before.json";
File.WriteAllText(receipt, JsonSerializer.Serialize(new { actorDirectory, executionDirectory, expected, files = before }, new JsonSerializerOptions { WriteIndented = true }));
var start = new ProcessStartInfo("/workspace/toolchains/dotnet/dotnet");
start.ArgumentList.Add(caller);
foreach (var option in args.Skip(3)) start.ArgumentList.Add(option);
start.Environment["RICH_XAML_PRELAUNCH_RECEIPT"] = receipt;
start.Environment["RICH_XAML_RUNTIME_OBSERVATION"] = prefix + "-runtime.json";
using var process = Process.Start(start)!;
process.WaitForExit();
var after = paths.ToDictionary(path => path, Hash);
var restored = before.All(pair => after[pair.Key] == pair.Value);
File.WriteAllText(prefix + "-after.json", JsonSerializer.Serialize(new { process.ExitCode, restored, files = after }, new JsonSerializerOptions { WriteIndented = true }));
if (!restored) throw new InvalidOperationException("Collector failed to restore pinned DLL/PDB/caller inputs.");
Environment.ExitCode = process.ExitCode;

static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static Guid Mvid(string path)
{
    using var pe = new PEReader(File.OpenRead(path));
    var reader = pe.GetMetadataReader();
    return reader.GetGuid(reader.GetModuleDefinition().Mvid);
}
