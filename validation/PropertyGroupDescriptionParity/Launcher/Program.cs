using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

string actor = Path.GetFullPath(args[0]);
string runner = Path.GetFullPath(args[1]);
string callerDirectory = Path.GetFullPath(args[2]);
string prefix = Path.GetFullPath(args[3]);
if (actor == runner || callerDirectory == runner) throw new InvalidOperationException("Frozen actor and canonical caller must be independent of the collector runner.");
var bindings = new List<Binding>();
foreach (string source in Directory.GetFiles(actor, "*", SearchOption.AllDirectories).Where(p => Path.GetExtension(p) is ".dll" or ".pdb").Concat(Directory.GetFiles(callerDirectory, "*", SearchOption.AllDirectories).Where(p => Path.GetExtension(p) is ".dll" or ".pdb")))
{
    string runtime = Path.Combine(runner, source.StartsWith(actor + Path.DirectorySeparatorChar, StringComparison.Ordinal) ? Path.GetRelativePath(actor, source) : Path.GetRelativePath(callerDirectory, source));
    if (!File.Exists(runtime) || !File.ReadAllBytes(source).AsSpan().SequenceEqual(File.ReadAllBytes(runtime)) || Hash(source) != Hash(runtime)) throw new InvalidOperationException("Prelaunch source/copy byte comparison or SHA mismatch: " + runtime);
    if (Path.GetExtension(source) == ".dll" && Mvid(source) != Mvid(runtime)) throw new InvalidOperationException("Prelaunch source/copy MVID mismatch: " + runtime);
    bindings.Add(new(source, runtime, Hash(source), Path.GetExtension(source) == ".dll" ? Mvid(source).ToString() : null));
}
if (!bindings.Any(b => Path.GetFileName(b.source) == "PresentationFramework.pdb") || !bindings.Any(b => Path.GetFileName(b.source) == "PropertyGroupDescriptionParity.Genuine.pdb")) throw new InvalidOperationException("Actor and caller PDB pins required.");
string[] paths = Directory.GetFiles(actor, "*", SearchOption.AllDirectories).Concat(Directory.GetFiles(runner, "*", SearchOption.AllDirectories)).Concat(Directory.GetFiles(callerDirectory, "*", SearchOption.AllDirectories)).Where(p => Path.GetExtension(p) is ".dll" or ".pdb").Distinct().Order(StringComparer.Ordinal).ToArray();
var pins = paths.ToDictionary(p => p, Hash);
var runtimeModules = Directory.GetFiles(runner, "*.dll", SearchOption.AllDirectories).Select(path => new { path, mvid = ManagedMvid(path)?.ToString() }).ToArray();
string manifestPath = prefix + "-manifest.json";
string manifestText = JsonSerializer.Serialize(new { scope = "Independent prelaunch actor/canonical caller byte comparison, SHA and MVID pins; collector may rewrite runner bytes until restoration", bindings, runtimeModules, files = pins }, new JsonSerializerOptions { WriteIndented = true });
File.WriteAllText(manifestPath, manifestText);
var start = new ProcessStartInfo("/workspace/toolchains/dotnet/dotnet");
start.ArgumentList.Add(Path.Combine(runner, "FocusedTests.dll"));
foreach (string option in args.Skip(4)) start.ArgumentList.Add(option);
start.Environment["PROPERTY_GROUP_MANIFEST"] = manifestPath;
using var child = Process.Start(start)!;
child.WaitForExit();
bool restored = pins.All(p => Hash(p.Key) == p.Value);
bool manifestUnchanged = File.ReadAllText(manifestPath) == manifestText;
string[] finalPaths = Directory.GetFiles(actor, "*", SearchOption.AllDirectories).Concat(Directory.GetFiles(runner, "*", SearchOption.AllDirectories)).Concat(Directory.GetFiles(callerDirectory, "*", SearchOption.AllDirectories)).Where(p => Path.GetExtension(p) is ".dll" or ".pdb").Distinct().Order(StringComparer.Ordinal).ToArray();
bool sameFileSet = paths.SequenceEqual(finalPaths);
File.WriteAllText(prefix + "-restoration.json", JsonSerializer.Serialize(new { child.ExitCode, restored, manifestUnchanged, sameFileSet, files = finalPaths.ToDictionary(p => p, Hash) }, new JsonSerializerOptions { WriteIndented = true }));
if (!restored || !manifestUnchanged || !sameFileSet) throw new InvalidOperationException("Frozen source, restored recursive runner files or immutable manifest differs after launch.");
Environment.ExitCode = child.ExitCode;
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static Guid Mvid(string path) { using var pe = new PEReader(File.OpenRead(path)); var reader = pe.GetMetadataReader(); return reader.GetGuid(reader.GetModuleDefinition().Mvid); }
static Guid? ManagedMvid(string path) { using var pe = new PEReader(File.OpenRead(path)); return pe.HasMetadata ? pe.GetMetadataReader().GetGuid(pe.GetMetadataReader().GetModuleDefinition().Mvid) : null; }
sealed record Binding(string source, string runtime, string sha256, string? mvid);
