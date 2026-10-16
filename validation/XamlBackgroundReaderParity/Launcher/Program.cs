using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

string actor = Path.GetFullPath(args[0]);
string runner = Path.GetFullPath(args[1]);
string callers = Path.GetFullPath(args[2]);
string prefix = Path.GetFullPath(args[3]);
if (actor == runner || callers == runner || actor == callers) throw new InvalidOperationException("Actor, frozen callers and collector runner must be independent directories.");
var canonicalCallers = new[]
{
    new CallerPin("Oracle", "a5cbecac-caa3-474a-aa99-3eaec273db85", "341e8b3611ab585083476ee0e38eae57017f747fe914052109f5662bd6024725", "33bbd0a52d895856955eaf37ec115e0c453993869067bbf7f27e3065cbfbe8d6"),
    new CallerPin("SupplementV2", "5315d802-0655-4848-8fc9-7e5b4060892b", "da83e410375bc41ef7539101626b973a15d3a6e4a959e48ac454c16530340de0", "4a5ef1705e8bc895b3165f2f350181189e4bfbf35d721b2105d3a397800eadfe"),
    new CallerPin("SupplementV3", "a7a603af-19c1-45a1-a7fd-28a77206e428", "205e0cd470dfa5c39538222961ed378d7ab6e3a058036ef6ee1a93e6d39b313a", "d911f322f7a6c6d6a8f993f45db34a4fabd0fa74e74a81dec667078a41b000b3"),
};
foreach (var pin in canonicalCallers)
{
    var dll = Path.Combine(callers, pin.name + ".dll");
    var pdb = Path.Combine(callers, pin.name + ".pdb");
    if (Hash(dll) != pin.dllSha256 || Mvid(dll).ToString() != pin.mvid || Hash(pdb) != pin.pdbSha256) throw new InvalidOperationException("Caller does not match the independent frozen genuine capsule: " + pin.name);
}

string[] SourceFiles() => Directory.GetFiles(actor, "*", SearchOption.AllDirectories).Concat(Directory.GetFiles(callers, "*", SearchOption.AllDirectories)).Where(p => Path.GetExtension(p) is ".dll" or ".pdb").Order(StringComparer.Ordinal).ToArray();
string[] AllFiles() => SourceFiles().Concat(Directory.GetFiles(runner, "*", SearchOption.AllDirectories).Where(p => Path.GetExtension(p) is ".dll" or ".pdb")).Distinct().Order(StringComparer.Ordinal).ToArray();
var bindings = new List<Binding>();
foreach (var source in SourceFiles())
{
    var sourceRoot = source.StartsWith(actor + Path.DirectorySeparatorChar, StringComparison.Ordinal) ? actor : callers;
    var runtime = Path.Combine(runner, Path.GetRelativePath(sourceRoot, source));
    if (!File.Exists(runtime) || !File.ReadAllBytes(source).AsSpan().SequenceEqual(File.ReadAllBytes(runtime)) || Hash(source) != Hash(runtime)) throw new InvalidOperationException("Prelaunch source/copy byte and SHA comparison: " + runtime);
    if (Path.GetExtension(source) == ".dll" && Mvid(source) != Mvid(runtime)) throw new InvalidOperationException("Prelaunch source/copy MVID comparison: " + runtime);
    bindings.Add(new(source, runtime, Hash(source), Path.GetExtension(source) == ".dll" ? Mvid(source).ToString() : null));
}

if (!bindings.Any(b => Path.GetFileName(b.source) == "System.Xaml.pdb") || !bindings.Any(b => Path.GetFileName(b.source) == "Oracle.pdb")) throw new InvalidOperationException("Actual actor and frozen original caller PDB pins required.");
var paths = AllFiles();
var pins = paths.ToDictionary(p => p, Hash);
var manifestPath = prefix + "-manifest.json";
var manifestText = JsonSerializer.Serialize(new { scope = "Independent recursive prelaunch actor/canonical caller bytes, SHA, MVID and runtime paths; caller SHA/MVID/PDB anchored to original genuine capsules; runner may be instrumented until restoration", canonicalCallers, bindings, files = pins }, new JsonSerializerOptions { WriteIndented = true });
File.WriteAllText(manifestPath, manifestText);
var start = new ProcessStartInfo(Environment.ProcessPath!);
start.ArgumentList.Add(Path.Combine(runner, "FocusedTests.dll"));
foreach (var option in args.Skip(4)) start.ArgumentList.Add(option);
start.Environment["XAML_BACKGROUND_MANIFEST"] = manifestPath;
using var child = Process.Start(start)!;
var timedOut = !child.WaitForExit(180000);
if (timedOut) { child.Kill(true); child.WaitForExit(); }
var pathsUnchanged = paths.SequenceEqual(AllFiles(), StringComparer.Ordinal);
var restored = pathsUnchanged && pins.All(p => File.Exists(p.Key) && Hash(p.Key) == p.Value);
var manifestUnchanged = File.ReadAllText(manifestPath) == manifestText;
File.WriteAllText(prefix + "-restoration.json", JsonSerializer.Serialize(new { child.ExitCode, timedOut, pathsUnchanged, restored, manifestUnchanged, files = AllFiles().ToDictionary(p => p, Hash) }, new JsonSerializerOptions { WriteIndented = true }));
if (!restored || !manifestUnchanged) throw new InvalidOperationException("Recursive file set, frozen source, restored runner or immutable manifest differs after launch.");
if (timedOut) throw new TimeoutException("Focused runner exceeded its process watchdog.");
Environment.ExitCode = child.ExitCode;
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static Guid Mvid(string path) { using var pe = new PEReader(File.OpenRead(path)); var reader = pe.GetMetadataReader(); return reader.GetGuid(reader.GetModuleDefinition().Mvid); }
sealed record Binding(string source, string runtime, string sha256, string? mvid);
sealed record CallerPin(string name, string mvid, string dllSha256, string pdbSha256);
