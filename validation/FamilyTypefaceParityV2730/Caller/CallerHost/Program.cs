using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

// Independent literal, never derived from the source index or caller's return value.
const int ExpectedChecks = 158;
const string CallerName = "FamilyTypefaceOfficialCallerV2681";
const string OwnerName = "System.Windows.Media.FamilyTypeface";
var guardOnly = args is ["--guard-only", _, _];
if (args.Length != 3)
    throw new ArgumentException("FROZEN_GENUINE_CALLER CANDIDATE_RUNTIME_DIRECTORY NEW_JSON | --guard-only CANDIDATE_RUNTIME_DIRECTORY NEW_JSON");
var candidate = Path.GetFullPath(args[1]);
var output = args[2];
if (File.Exists(output)) throw new IOException("Output must be new.");

// Seal every physical actor before constructing any candidate context.
if (!File.ReadAllBytes(Path.Combine(candidate, "CANDIDATE-SHA256SUMS")).SequenceEqual(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "EXPECTED-ACTOR-SHA256SUMS"))))
    throw new InvalidDataException("Actor manifest differs from root-sealed new-cohort pins.");
var closure = ClosureGuard.Seal(candidate);
var context = new Isolated(closure);
foreach (var entry in closure.Entries) context.LoadCandidate(entry);
closure.VerifyAll(context);
if (guardOnly)
{
    Write(output, new {
        passed = true, guardOnly = true, dispatchExecuted = false,
        candidate, manifestSha256 = closure.ManifestSha256,
        baseline = closure.VerifyAll(context),
        productionCoverage = "none",
        scope = "Eight physical candidate inputs only. No caller dispatch, owner construction or FamilyTypeface behavior claim."
    });
    return 0;
}

var caller = Path.GetFullPath(args[0]);
if (Path.GetFileName(caller) != CallerName + ".dll") throw new InvalidDataException("Unexpected frozen caller filename.");
var callerManifest = Path.Combine(AppContext.BaseDirectory, "EXPECTED-CALLER-SHA256SUMS");
var callerManifestHash = Hash(callerManifest);
var lines = File.ReadAllLines(callerManifest);
if (lines.Length != 1) throw new InvalidDataException("Expected exactly one caller pin.");
var parts = lines[0].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
if (parts.Length != 2 || parts[0].Length != 64 || !parts[0].All(Uri.IsHexDigit) || parts[1] != CallerName + ".dll")
    throw new InvalidDataException("Expected SHA256 and bare canonical caller filename.");
var expectedCallerHash = parts[0].ToLowerInvariant();
var before = Hash(caller);
if (before != expectedCallerHash) throw new InvalidDataException("Frozen caller SHA256 differs from root's independent pin.");
var assembly = context.LoadFromAssemblyPath(caller);
if (assembly.GetName().Name != CallerName || AssemblyLoadContext.GetLoadContext(assembly) != context || Path.GetFullPath(assembly.Location) != caller || Hash(assembly.Location) != expectedCallerHash)
    throw new InvalidDataException("Loaded caller differs from frozen input.");
using var reflectionScope = context.EnterContextualReflection();

// The host checks real owner identity only. All owner construction occurs through
// public new FamilyTypeface() in the frozen genuine SDK caller itself.
var pcEntry = closure.Get("PresentationCore");
var pc = context.Assemblies.Single(a => a.GetName().Name == "PresentationCore");
closure.VerifyLoaded(pcEntry, pc, context);
var ownerType = pc.GetType(OwnerName, throwOnError: true)!;
var ctor = ownerType.GetConstructor(Type.EmptyTypes);
if (ownerType.Assembly != pc || !ownerType.IsPublic || ctor is null || !ctor.IsPublic)
    throw new InvalidDataException("Expected actual PresentationCore public FamilyTypeface parameterless constructor.");
var method = assembly.GetType(CallerName, true)!.GetMethod("Observe", BindingFlags.Public | BindingFlags.Static, binder: null, Type.EmptyTypes, modifiers: null);
if (method is null || method.ReturnType != typeof(int)) throw new InvalidDataException("Expected public static Observe() returning int.");
var result = (int)method.Invoke(null, null)!;
var baseline = closure.VerifyAll(context);
if (Hash(callerManifest) != callerManifestHash) throw new InvalidDataException("Caller pin changed during dispatch.");
var passed = result == ExpectedChecks && before == Hash(caller) && before == expectedCallerHash;
Write(output, new {
    passed, result, expectedChecks = ExpectedChecks, guardOnly = false, dispatchExecuted = true,
    caller, callerSha256 = before, callerMvid = assembly.ManifestModule.ModuleVersionId,
    candidate, manifestSha256 = closure.ManifestSha256, callerManifestSha256 = callerManifestHash, baseline,
    ownerType = ownerType.AssemblyQualifiedName,
    construction = "Public new FamilyTypeface() inside the frozen genuine SDK caller; actual owner lazily creates its real CharacterMetricsDictionary.",
    actors = context.Assemblies.Select(a => new { identity = a.FullName, path = a.Location, sha256 = Hash(a.Location), mvid = a.ManifestModule.ModuleVersionId }).OrderBy(a => a.path).ToArray(),
    productionCoverage = "none",
    scope = "Frozen genuine SDK caller Observe() against actual eight-actor candidate closure. Exactly 158 explicit bounded public checks through public FamilyTypeface construction and its actual dictionary owner. Source-derived expectations only; no Microsoft runtime execution, native font discovery, shaping, rendering, ICC or full parity claim. No production coverage measurement."
});
return passed ? 0 : 1;

static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static void Write(string path, object value)
{
    using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    JsonSerializer.Serialize(stream, value, new JsonSerializerOptions { WriteIndented = true });
    stream.WriteByte((byte)'\n');
}

sealed class Isolated(ClosureGuard closure) : AssemblyLoadContext(true)
{
    internal Assembly LoadCandidate(ClosureGuard.Entry entry)
    {
        closure.VerifyDisk(entry);
        var assembly = LoadFromAssemblyPath(entry.Path);
        closure.VerifyLoaded(entry, assembly, this);
        return assembly;
    }

    protected override Assembly? Load(AssemblyName name)
        => closure.TryGet(name.Name, out var entry) ? LoadCandidate(entry!) : null;
}
