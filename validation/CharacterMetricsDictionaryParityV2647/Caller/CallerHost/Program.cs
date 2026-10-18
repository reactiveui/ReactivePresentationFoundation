using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

// This literal is independent of the source index and caller's returned count.
const int ExpectedChecks = 160;
const string CallerName = "CharacterMetricsDictionaryOfficialCallerV2609";
const string DictionaryName = "System.Windows.Media.CharacterMetricsDictionary";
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
        scope = "Eight physical candidate inputs only. No caller dispatch, constructor invocation or CharacterMetricsDictionary behavior claim."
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

// This host deliberately invokes the real internal parameterless constructor.
// It does not simulate font discovery and does not invent a public construction API.
var pcEntry = closure.Get("PresentationCore");
var pc = context.Assemblies.Single(a => a.GetName().Name == "PresentationCore");
closure.VerifyLoaded(pcEntry, pc, context);
var dictionaryType = pc.GetType(DictionaryName, throwOnError: true)!;
if (dictionaryType.Assembly != pc || dictionaryType.GetConstructors().Length != 0)
    throw new InvalidDataException("Dictionary must be the actual PresentationCore type with no public constructor.");
var ctor = dictionaryType.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, binder: null, Type.EmptyTypes, modifiers: null);
if (ctor is null || !ctor.IsAssembly)
    throw new InvalidDataException("Expected the canonical internal parameterless dictionary constructor.");
var dictionary = ctor.Invoke(null);
if (dictionary.GetType() != dictionaryType)
    throw new InvalidDataException("Constructor returned an unexpected dictionary type.");
var method = assembly.GetType(CallerName, true)!.GetMethod("Observe", BindingFlags.Public | BindingFlags.Static, binder: null, [dictionaryType], modifiers: null);
if (method is null || method.ReturnType != typeof(int)) throw new InvalidDataException("Expected Observe(actual dictionary) returning int.");
var result = (int)method.Invoke(null, [dictionary])!;
var baseline = closure.VerifyAll(context);
if (Hash(callerManifest) != callerManifestHash) throw new InvalidDataException("Caller pin changed during dispatch.");
var passed = result == ExpectedChecks && before == Hash(caller) && before == expectedCallerHash;
Write(output, new {
    passed, result, expectedChecks = ExpectedChecks, guardOnly = false, dispatchExecuted = true,
    caller, callerSha256 = before, callerMvid = assembly.ManifestModule.ModuleVersionId,
    candidate, manifestSha256 = closure.ManifestSha256, callerManifestSha256 = callerManifestHash, baseline,
    dictionaryType = dictionaryType.AssemblyQualifiedName,
    construction = "Actual sealed PresentationCore internal parameterless constructor invoked by host reflection; instance passed to public SDK caller.",
    actors = context.Assemblies.Select(a => new { identity = a.FullName, path = a.Location, sha256 = Hash(a.Location), mvid = a.ManifestModule.ModuleVersionId }).OrderBy(a => a.path).ToArray(),
    scope = "Frozen genuine SDK caller Observe(CharacterMetricsDictionary) against actual eight-actor candidate closure. Exactly 160 explicit bounded public/interface checks on a real dictionary created internally by the host. Source-derived expectations; no Microsoft runtime execution, public consumer construction, actual font discovery, shaping, rendering, ICC or full parity claim."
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
