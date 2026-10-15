using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

if (args is not [var rootArgument, var outputArgument]) throw new ArgumentException("Use WORKTREE NEW-OUTPUT-JSON.");
var root = Path.GetFullPath(rootArgument);
var output = Path.GetFullPath(outputArgument);
var artifacts = Path.Combine(root, "artifacts/dependency-current-values-revision");
if (File.Exists(output)) throw new IOException("Evidence output must be new.");
var phases = new[] { "baseline", "final" };
var calls = phases.SelectMany(phase => Directory.GetFiles(Path.Combine(artifacts, phase), "*.json").Where(path => Path.GetFileName(path).StartsWith("Genuine-") || Path.GetFileName(path).StartsWith("SourceSdk") || Path.GetFileName(path).StartsWith("Pending")).Order().Select(path => Record(phase, path))).ToArray();
var measurements = phases.SelectMany(phase => Directory.GetFiles(Path.Combine(artifacts, phase), "measure-*.json").Concat(Directory.GetFiles(Path.Combine(artifacts, phase), "cold-first-*.json")).Order().Select(path => Record(phase, path))).ToArray();
var historicalPending = Directory.GetFiles(Path.Combine(artifacts, "historical-p1-v1-pending"), "*.json").Order().Select(path => Record("historical-p1-v1", path)).ToArray();
var tests = new[] { "baseline/windowsbase", "final/windowsbase", "baseline/presentation", "final/presentation", "final/retained-presentation", "final/skia" }.Select(TestRun).ToArray();
using var metadata = JsonDocument.Parse(File.ReadAllText(Path.Combine(artifacts, "final/api-layout.json")));
var pending = calls.Where(call => call.Phase == "final" && call.Name.StartsWith("Pending") && !call.Name.Contains("GetterAdmission", StringComparison.Ordinal)).ToArray();
var pendingChecks = pending.Select(call => new { call.Name, passed = PendingPass(call) }).ToArray();
var markerNames = new[] { "ExistingLocalControl", "LocalSourcePreserved", "StyleSourcePreserved", "DefaultSourcePreserved", "NullAndDefaultEqual", "CloneOrigins", "BindingIdentity" };
var markers = calls.Where(call => call.Phase == "final" && markerNames.Any(name => call.Name.EndsWith("-" + name, StringComparison.Ordinal))).ToArray();
var markersPass = markers.Length == 21 && markers.All(call => call.ExitCode == 0 && call.Result.GetProperty("result").GetInt32() == 31);
var success = pending.Length == 15 && pendingChecks.All(check => check.passed) && markersPass && tests.Where(test => test.Name.StartsWith("final/", StringComparison.Ordinal)).All(test => test.ExitCode == 0 && test.Failed == 0 && test.Executed == test.Total) && metadata.RootElement.GetProperty("success").GetBoolean();
var proofs = new[] { "baseline/facade-build.txt", "final/RPF.WindowsBase-build.txt", "final/RPF.WindowsBase.Facade-build.txt", "final/RPF.PresentationFramework-build.txt", "final/RPF.WindowsBase.Tests-build.txt", "final/RPF.Presentation.Tests-build002.txt", "final/Contracts-build.txt", "final/SourceSdk-build.txt", "final/PendingGenuine-build.txt", "final/PendingSourceSdk-build.txt" }.Select(path => Guard(Path.Combine(artifacts, path))).ToArray();
var guards = Directory.GetFiles(artifacts, "*.sha256", SearchOption.AllDirectories).Where(path => !path.Contains("-runtime/") && !path.Contains("/products/")).Order().Select(Guard).ToArray();
File.WriteAllText(output, JsonSerializer.Serialize(new
{
    scope = "Revised P1 source-preserving current values, including installed initial local expressions. No InvalidateProperty or broader raw-write fence. Linux execution only.",
    baseline = "950fe152458fea57c496b59f96dc12f8065a2e03 after locked ff-only pull from ad29365;521 supplied producer hashes match and the one newer facade input was rebuilt once. Corrected522 producer ledger and coherent18 are guarded before P1.",
    tests, calls, pendingChecks, historicalPending, measurements, metadata = metadata.RootElement.Clone(), proofs, guards,
    limitations = new[] { "Admission-before-install remains an unchanged pre-existing observation and separate prerequisite; compiled genuine WPF reference callers are not native Windows execution.", "Existing binding ReadLocalValue expression projection and canonical declaration differences remain separate API work.", "56B transient request allocation and first-promotion copy are correctness costs, without pooling or speedup claims.", "Original P1 proofs are historical; this revised source-matched closure is authoritative." },
    success,
}, new JsonSerializerOptions { WriteIndented = true }) + "\n");
Console.WriteLine("Revised current-value evidence gates passed: " + success);
return success ? 0 : 1;

bool PendingPass(CallRecord call)
{
    if (call.ExitCode != 0) return false;
    var value = call.Result.GetProperty("result");
    if (!value.GetProperty("reentered").GetBoolean()) return false;
    foreach (var key in new[] { "initial", "afterStyle", "afterStyleClear", "afterCoerce" })
        if (!State(value.GetProperty(key), "current", "source-initial", true)) return false;
    var oneTime = call.Name.EndsWith("OneTime", StringComparison.Ordinal);
    return State(value.GetProperty("afterSourceChange"), oneTime ? "current" : "source-next", oneTime ? "source-initial" : "source-next", true) && State(value.GetProperty("afterBindingClear"), "default", "<UnsetValue>", false);
}

static bool State(JsonElement state, string effective, string raw, bool expression) => state.GetProperty("effective").GetString() == effective && state.GetProperty("raw").GetString() == raw && state.GetProperty("expressionPreserved").GetBoolean() == expression;

CallRecord Record(string phase, string path)
{
    using var document = JsonDocument.Parse(File.ReadAllText(path));
    return new(phase, Path.GetFileNameWithoutExtension(path), int.Parse(File.ReadAllText(Path.ChangeExtension(path, ".exit")), System.Globalization.CultureInfo.InvariantCulture), document.RootElement.Clone(), Guard(path));
}

TestRecord TestRun(string name)
{
    var report = Directory.GetFiles(Path.Combine(artifacts, name + "-results"), "*.trx").Single();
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
