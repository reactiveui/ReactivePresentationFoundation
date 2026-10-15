using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

if (args is not [var rootArgument, var outputArgument]) throw new ArgumentException("Use WORKTREE NEW-OUTPUT-JSON.");
var root = Path.GetFullPath(rootArgument);
var output = Path.GetFullPath(outputArgument);
var artifacts = Path.Combine(root, "artifacts/dependency-current-values");
if (File.Exists(output)) throw new IOException("Evidence output must be new.");
var phases = new[] { "baseline", "final" };
var callerNames = new[] { "ExistingLocalControl", "LocalSourcePreserved", "StyleSourcePreserved", "DefaultSourcePreserved", "NullAndDefaultEqual", "CloneOrigins", "BindingIdentity", "ObserveAnimationBase", "ObserveCoercionFailure" };
var calls = phases.SelectMany(phase => new[] { "Genuine", "SourceSdk" }.SelectMany(actor => callerNames.Select(caller => Record(phase, actor + "-" + caller)))).Concat(callerNames.Select(caller => Record("final", "SourceSdkFresh-" + caller))).ToArray();
var measurements = phases.SelectMany(phase => Directory.GetFiles(Path.Combine(artifacts, phase), "measure-*.json").Concat(Directory.GetFiles(Path.Combine(artifacts, phase), "cold-first-*.json")).Order().Select(path => Record(phase, Path.GetFileNameWithoutExtension(path)))).ToArray();
var tests = new[] { "operational/before", "operational/after", "final/windowsbase", "final/presentation", "final/skia" }.Select(TestRun).ToArray();
var guards = Directory.GetFiles(artifacts, "*.sha256", SearchOption.AllDirectories).Where(path => !path.Contains("-runtime/") && !path.Contains("/products/")).Order().Select(Guard).ToArray();
var proofs = new[]
{
    "baseline/Genuine-build.txt", "baseline/SourceSdk-build.txt", "baseline/Observer-build.txt",
    "prototype/windowsbase-build005.txt", "operational/windowsbase-tests-build005.txt",
    "final/contracts-build002.txt", "final/contracts-run002.txt", "final/source-sdk-build.txt", "final/cold-actor-build.txt",
}.Select(path => Guard(Path.Combine(artifacts, path))).ToArray();
var metadataPath = Path.Combine(artifacts, "final/api-layout.json");
using var metadata = JsonDocument.Parse(File.ReadAllText(metadataPath));
var finalCallsPass = calls.Where(call => call.Phase == "final").All(call => call.ExitCode == 0);
var operationalPass = tests.Where(test => test.Name != "operational/before").All(test => test.ExitCode == 0 && test.Failed == 0 && test.Executed == test.Total);
var success = finalCallsPass && operationalPass && metadata.RootElement.GetProperty("success").GetBoolean();
var summary = new
{
    scope = "Source-preserving SetCurrentValue P1. Linux execution only; native WPF and macOS observations remain pending. No InvalidateProperty or broader stale raw-write fence is claimed.",
    baseline = "45a514c plus preapplied sealing-only product hunks; source-matched coherent18 reused from root sealing validation after checking all517 producer hashes.",
    tests, calls, measurements, metadata = metadata.RootElement.Clone(), metadataGuard = Guard(metadataPath), proofs, guards,
    limitations = new[] { "Explicit request record allocates56B per warmed call; no pooling or speedup claim.", "The first-modifier cases warm code on a separate owner; cold-first cases make the first SetCurrentValue call in that observer process.", "Ticks are diagnostic, not statistically controlled benchmark results.", "Existing RPF virtual method and nullable declarations are retained unchanged; this slice does not claim all existing API declarations already match WPF.", "Binding ReadLocalValue expression projection, broad source invalidation and ordinary raw-write stale-publication protection remain separate work." },
    success,
};
File.WriteAllText(output, JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true }) + "\n");
Console.WriteLine("Current-value evidence gates passed: " + success);
return success ? 0 : 1;

CallRecord Record(string phase, string name)
{
    var path = Path.Combine(artifacts, phase, name + ".json");
    using var document = JsonDocument.Parse(File.ReadAllText(path));
    return new(phase, name, int.Parse(File.ReadAllText(Path.ChangeExtension(path, ".exit")), System.Globalization.CultureInfo.InvariantCulture), document.RootElement.Clone(), Guard(path));
}

TestRecord TestRun(string name)
{
    var resultDirectory = Path.Combine(artifacts, name + "-results");
    var report = Directory.GetFiles(resultDirectory, "*.trx").Single();
    var document = XDocument.Load(report);
    var counters = document.Descendants().Single(element => element.Name.LocalName == "Counters");
    int Count(string key) => int.Parse(counters.Attribute(key)!.Value, System.Globalization.CultureInfo.InvariantCulture);
    var failures = document.Descendants().Where(element => element.Name.LocalName == "UnitTestResult" && element.Attribute("outcome")?.Value == "Failed").Select(element => element.Attribute("testName")!.Value).Order().ToArray();
    var exit = int.Parse(File.ReadAllText(Path.Combine(artifacts, name + "-run.exit")), System.Globalization.CultureInfo.InvariantCulture);
    return new(name, Count("total"), Count("executed"), Count("passed"), Count("failed"), exit, failures, Guard(report));
}

FileGuard Guard(string path) => new(Path.GetRelativePath(root, path), new FileInfo(path).Length, Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))));

internal sealed record FileGuard(string Path, long Bytes, string Sha256);
internal sealed record CallRecord(string Phase, string Name, int ExitCode, JsonElement Result, FileGuard Guard);
internal sealed record TestRecord(string Name, int Total, int Executed, int Passed, int Failed, int ExitCode, string[] Failures, FileGuard Report);
