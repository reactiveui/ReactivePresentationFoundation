using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length < 4) throw new ArgumentException("Usage: Launcher ACTOR RUNNER FROZEN_CALLERS NEW_RECEIPT_PREFIX [runner arguments]");
string actor = Path.GetFullPath(args[0]);
string runner = Path.GetFullPath(args[1]);
string callers = Path.GetFullPath(args[2]);
string prefix = Path.GetFullPath(args[3]);
var roots = new[] { actor, runner, callers };
if (roots.Any(left => roots.Any(right => left != right && (left.StartsWith(right + Path.DirectorySeparatorChar, StringComparison.Ordinal) || right.StartsWith(left + Path.DirectorySeparatorChar, StringComparison.Ordinal)))) || roots.Distinct().Count() != 3) throw new InvalidOperationException("Actor, caller and runner trees must be independent, non-nested directories.");
var canonicalCallers = new[]
{
    new CallerPin("OracleV2", "346cde34-4bd9-4f58-be67-a44deb6478fd", "aa60d3e9900ce8f56207c34a8086444ce773976736138728fe4a37738f69a61f", "6dd97a60604f363643bfac756269f5b2df986e4bcbf1ac3eacc13f53ebc29b59"),
    new CallerPin("Oracle", "a5cbecac-caa3-474a-aa99-3eaec273db85", "341e8b3611ab585083476ee0e38eae57017f747fe914052109f5662bd6024725", "33bbd0a52d895856955eaf37ec115e0c453993869067bbf7f27e3065cbfbe8d6"),
    new CallerPin("SupplementV2", "5315d802-0655-4848-8fc9-7e5b4060892b", "da83e410375bc41ef7539101626b973a15d3a6e4a959e48ac454c16530340de0", "4a5ef1705e8bc895b3165f2f350181189e4bfbf35d721b2105d3a397800eadfe"),
    new CallerPin("SupplementV3", "a7a603af-19c1-45a1-a7fd-28a77206e428", "205e0cd470dfa5c39538222961ed378d7ab6e3a058036ef6ee1a93e6d39b313a", "d911f322f7a6c6d6a8f993f45db34a4fabd0fa74e74a81dec667078a41b000b3"),
};
var oracleRoot = Path.Combine(Path.GetDirectoryName(callers)!, "oracles");
var oracleFiles = new Dictionary<string, string>
{
    ["OracleV2.json"] = "node-v2.json",
    ["Oracle.json"] = "oracle.json",
    ["SupplementV2.json"] = "supplement-v2.json",
    ["SupplementV3.json"] = "supplement-v3.json",
};
foreach (var pin in canonicalCallers)
{
    var dll = Path.Combine(callers, pin.name + ".dll");
    var pdb = Path.Combine(callers, pin.name + ".pdb");
    if (Hash(dll) != pin.dllSha256 || Mvid(dll).ToString() != pin.mvid || Hash(pdb) != pin.pdbSha256) throw new InvalidOperationException("Independent original frozen DLL/PDB/MVID pin mismatch: " + pin.name);
    using var pe = new PEReader(File.OpenRead(dll));
    using var symbols = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
    var id = symbols.GetMetadataReader().DebugMetadataHeader!.Id;
    if (pe.ReadDebugDirectory().Where(entry => entry.Type == DebugDirectoryEntryType.CodeView).Select(pe.ReadCodeViewDebugDirectoryData).Single().Guid != new Guid(id.AsSpan(0, 16))) throw new InvalidOperationException("Caller debug identity/PDB mismatch: " + pin.name);
}
string[] Inventory() => roots.Append(oracleRoot).SelectMany(root => Directory.GetFiles(root, "*", SearchOption.AllDirectories)).Order(StringComparer.Ordinal).ToArray();
var initialFiles = Inventory();
var bindings = new List<Binding>();
foreach (var sourceRoot in new[] { actor, callers })
foreach (var source in Directory.GetFiles(sourceRoot, "*", SearchOption.AllDirectories).Where(path => Path.GetExtension(path) is ".dll" or ".pdb").Order(StringComparer.Ordinal))
{
    var runtime = Path.Combine(runner, Path.GetRelativePath(sourceRoot, source));
    if (!File.Exists(runtime) || !File.ReadAllBytes(source).AsSpan().SequenceEqual(File.ReadAllBytes(runtime)) || Hash(source) != Hash(runtime)) throw new InvalidOperationException("Recursive source/copy byte and SHA mismatch: " + runtime);
    var mvid = Path.GetExtension(source) == ".dll" ? Mvid(source).ToString() : null;
    if (mvid is not null && mvid != Mvid(runtime).ToString()) throw new InvalidOperationException("Source/copy MVID mismatch: " + runtime);
    if (bindings.Any(binding => binding.runtime == runtime)) throw new InvalidOperationException("Ambiguous actor/caller runtime binding: " + runtime);
    bindings.Add(new(source, runtime, Hash(source), mvid));
}
foreach (var oracle in oracleFiles)
{
    var source = Path.Combine(oracleRoot, oracle.Key);
    var runtime = Path.Combine(runner, oracle.Value);
    if (!File.Exists(runtime) || !File.ReadAllBytes(source).AsSpan().SequenceEqual(File.ReadAllBytes(runtime)) || Hash(source) != Hash(runtime)) throw new InvalidOperationException("Frozen oracle JSON source/copy mismatch: " + runtime);
    bindings.Add(new(source, runtime, Hash(source), null));
}
foreach (var name in new[] { "System.Xaml", "WindowsBase", "RPF.WindowsBase", "RPF.Core", "OracleV2", "Oracle", "SupplementV2", "SupplementV3" })
    if (!bindings.Any(binding => Path.GetFileName(binding.source) == name + ".dll")) throw new InvalidOperationException("Required actor/caller missing: " + name);
foreach (var name in new[] { "System.Xaml", "OracleV2", "Oracle", "SupplementV2", "SupplementV3" })
    if (!bindings.Any(binding => Path.GetFileName(binding.source) == name + ".pdb")) throw new InvalidOperationException("Required actor/caller PDB missing: " + name);
var pins = initialFiles.ToDictionary(path => path, Hash);
var manifestPath = prefix + "-manifest.json";
var restorationPath = prefix + "-restoration.json";
var auditPath = prefix + "-runtime-bindings.json";
if (new[] { manifestPath, restorationPath, auditPath, prefix + "-node-observations.json", prefix + "-background-observations.json", prefix + "-background-v2-observations.json", prefix + "-background-v3-observations.json" }.Any(File.Exists)) throw new IOException("Launch receipt prefix already exists.");
Directory.CreateDirectory(Path.GetDirectoryName(prefix)!);
var manifestText = JsonSerializer.Serialize(new { scope = "Independent recursive actor/caller source bytes and SHA, MVID and loaded runtime paths; four original frozen DLL/PDB pins; full source/runner inventory and restoration", canonicalCallers, bindings, files = pins }, new JsonSerializerOptions { WriteIndented = true });
using (var file = new FileStream(manifestPath, FileMode.CreateNew)) file.Write(System.Text.Encoding.UTF8.GetBytes(manifestText));
var start = new ProcessStartInfo(Environment.ProcessPath!);
start.ArgumentList.Add(Path.Combine(runner, "FocusedTests.dll"));
foreach (var option in args.Skip(4)) start.ArgumentList.Add(option);
start.Environment["XAML_BACKGROUND_MANIFEST"] = manifestPath;
start.Environment["XAML_PIPELINE_BINDING_AUDIT"] = auditPath;
start.Environment["XAML_PIPELINE_NODE_OBSERVATIONS"] = prefix + "-node-observations.json";
start.Environment["XAML_BACKGROUND_OBSERVATIONS"] = prefix + "-background-observations.json";
start.Environment["XAML_BACKGROUND_SUPPLEMENT_OBSERVATIONS"] = prefix + "-background-v2-observations.json";
start.Environment["XAML_BACKGROUND_V3_OBSERVATIONS"] = prefix + "-background-v3-observations.json";
using var child = Process.Start(start)!;
var timedOut = !child.WaitForExit(180000);
if (timedOut) { child.Kill(true); child.WaitForExit(); }
var finalFiles = Inventory();
var pathsUnchanged = initialFiles.SequenceEqual(finalFiles, StringComparer.Ordinal);
var restored = pathsUnchanged && pins.All(pair => File.Exists(pair.Key) && Hash(pair.Key) == pair.Value);
var manifestUnchanged = File.ReadAllText(manifestPath) == manifestText;
File.WriteAllText(restorationPath, JsonSerializer.Serialize(new { child.ExitCode, timedOut, pathsUnchanged, restored, manifestUnchanged, auditPresent = File.Exists(auditPath), files = finalFiles.ToDictionary(path => path, Hash) }, new JsonSerializerOptions { WriteIndented = true }));
if (!restored || !manifestUnchanged) throw new InvalidOperationException("Recursive source/runner inventory, SHA restoration or immutable manifest changed.");
if (timedOut) throw new TimeoutException("Focused collector watchdog expired.");
if (!File.Exists(auditPath)) throw new InvalidOperationException("In-process runtime binding audit was not produced.");
Environment.ExitCode = child.ExitCode;
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static Guid Mvid(string path) { using var pe = new PEReader(File.OpenRead(path)); var metadata = pe.GetMetadataReader(); return metadata.GetGuid(metadata.GetModuleDefinition().Mvid); }
sealed record Binding(string source, string runtime, string sha256, string? mvid);
sealed record CallerPin(string name, string mvid, string dllSha256, string pdbSha256);
