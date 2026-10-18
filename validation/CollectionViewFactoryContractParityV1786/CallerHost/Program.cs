using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

var guardOnly = args is ["--guard-only", _, _];
if (args.Length != 3)
    throw new ArgumentException("FROZEN_GENUINE_CALLER CANDIDATE_RUNTIME_DIRECTORY NEW_JSON | --guard-only CANDIDATE_RUNTIME_DIRECTORY NEW_JSON");
var candidate = Path.GetFullPath(args[1]);
var output = args[2];
if (File.Exists(output)) throw new IOException("Output must be new.");

// Seal every required physical input before constructing any candidate ALC.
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
        scope = "Eight physical candidate inputs only. No caller dispatch or collection view behavior claim."
    });
    return 0;
}

var caller = Path.GetFullPath(args[0]);
var before = Hash(caller);
var assembly = context.LoadFromAssemblyPath(caller);
var result = (int)assembly.GetType("CollectionViewFactoryContractCalls", true)!.GetMethod("Observe")!.Invoke(null, null)!;
var factory = context.LoadCandidate(closure.Get("WindowsBase")).GetType("System.ComponentModel.ICollectionViewFactory", true)!;
var view = context.LoadCandidate(closure.Get("RPF.WindowsBase")).GetType("System.ComponentModel.ICollectionView", true)!;
var factoryFacade = context.LoadCandidate(closure.Get("WindowsBase")).GetType(factory.FullName!, true)!;
var viewFacade = context.LoadCandidate(closure.Get("WindowsBase")).GetType(view.FullName!, true)!;
var baseline = closure.VerifyAll(context);
var passed = result == 31 && before == Hash(caller) && factory == factoryFacade && view == viewFacade && factory.GetMethod("CreateView")!.ReturnType == view;
Write(output, new {
    passed, result, guardOnly = false, dispatchExecuted = true,
    caller, callerSha256 = before, callerMvid = assembly.ManifestModule.ModuleVersionId,
    factoryOwner = factory.Assembly.FullName, viewOwner = view.Assembly.FullName,
    candidate, manifestSha256 = closure.ManifestSha256, baseline,
    actors = context.Assemblies.Select(a => new { identity = a.FullName, path = a.Location, sha256 = Hash(a.Location), mvid = a.ManifestModule.ModuleVersionId }).OrderBy(a => a.path).ToArray(),
    scope = "Frozen genuine SDK consumer dispatch against actual candidate interface and facade. Consumer returns null; no collection view engine, factory pipeline, or Microsoft runtime behavior claim."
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
