using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

const int ExpectedChecks = 12;
var guardOnly = args is ["--guard-only", _, _];
if (args.Length != 3)
    throw new ArgumentException("FROZEN_GENUINE_CALLER CANDIDATE_RUNTIME_DIRECTORY NEW_JSON | --guard-only CANDIDATE_RUNTIME_DIRECTORY NEW_JSON");
var candidate = Path.GetFullPath(args[1]);
var output = args[2];
if (File.Exists(output)) throw new IOException("Output must be new.");

// Seal every required physical input before constructing any candidate ALC.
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
        scope = "Eight physical candidate inputs only. No caller dispatch or TextCollapsedRange populated-value behavior claim."
    });
    return 0;
}

var caller = Path.GetFullPath(args[0]);
var before = Hash(caller);
var assembly = context.LoadFromAssemblyPath(caller);
using var reflectionScope = context.EnterContextualReflection();
var result = (int)assembly.GetType("TextCollapsedRangeOfficialCallerV2370", true)!.GetMethod("Observe")!.Invoke(null, null)!;
var baseline = closure.VerifyAll(context);
var passed = result == ExpectedChecks && before == Hash(caller);
Write(output, new {
    passed, result, expectedChecks = ExpectedChecks, guardOnly = false, dispatchExecuted = true,
    caller, callerSha256 = before, callerMvid = assembly.ManifestModule.ModuleVersionId,
    candidate, manifestSha256 = closure.ManifestSha256, baseline,
    actors = context.Assemblies.Select(a => new { identity = a.FullName, path = a.Location, sha256 = Hash(a.Location), mvid = a.ManifestModule.ModuleVersionId }).OrderBy(a => a.path).ToArray(),
    scope = "Frozen genuine SDK public consumer against actual candidate closure. Exactly 12 fixed nullable-reference and bounded public shape checks for TextCollapsedRange. Typed helper getter calls compile against genuine SDK signatures but only its null path executes; no populated-value getter or internal-constructor behavior claim; no Microsoft runtime execution, ICC or full parity claim."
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
    internal System.Reflection.Assembly LoadCandidate(ClosureGuard.Entry entry)
    {
        closure.VerifyDisk(entry);
        var assembly = LoadFromAssemblyPath(entry.Path);
        closure.VerifyLoaded(entry, assembly, this);
        return assembly;
    }

    protected override System.Reflection.Assembly? Load(System.Reflection.AssemblyName name)
    {
        // Returning null is permitted only for non-baseline framework dependencies.
        // Missing, changed, or mismatched baseline members always throw.
        return closure.TryGet(name.Name, out var entry) ? LoadCandidate(entry!) : null;
    }
}
