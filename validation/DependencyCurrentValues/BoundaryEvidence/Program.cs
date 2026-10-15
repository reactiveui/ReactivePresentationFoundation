using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

if (args is not [var rootArgument, var outputArgument]) throw new ArgumentException("Use WORKTREE NEW-OUTPUT-JSON.");
var root = Path.GetFullPath(rootArgument);
var output = Path.GetFullPath(outputArgument);
var artifacts = Path.Combine(root, "artifacts/dependency-current-value-boundaries");
if (File.Exists(output)) throw new IOException("Evidence output must be new.");
var calls = new[] { "before", "after" }.SelectMany(phase => Directory.GetFiles(Path.Combine(artifacts, phase, "observations"), "*.json").Order().Select(path => Record(phase, path))).ToArray();
var failures = calls.Where(call => call.Name.StartsWith("Failure", StringComparison.Ordinal)).Select(call => new { call.Phase, call.Name, passed = Gates.FailurePass(call) }).ToArray();
var retirements = calls.Where(call => call.Name.StartsWith("Retirement", StringComparison.Ordinal)).Select(call => new { call.Phase, call.Name, passed = Gates.RetirementPass(call) }).ToArray();
var pending = calls.Where(call => call.Name.StartsWith("Pending", StringComparison.Ordinal) && !call.Name.Contains("GetterAdmission", StringComparison.Ordinal)).Select(call => new { call.Phase, call.Name, passed = Gates.PendingPass(call) }).ToArray();
var markerNames = new[] { "ExistingLocalControl", "LocalSourcePreserved", "StyleSourcePreserved", "DefaultSourcePreserved", "NullAndDefaultEqual", "CloneOrigins", "BindingIdentity" };
var markers = calls.Where(call => markerNames.Any(name => call.Name.EndsWith("-" + name, StringComparison.Ordinal))).ToArray();
var tests = new[] { "before/windowsbase", "after/windowsbase", "before/presentation", "after/presentation", "after/retained-presentation", "after/skia" }.Select(TestRun).ToArray();
using var metadata = JsonDocument.Parse(File.ReadAllText(Path.Combine(artifacts, "after/api-layout.json")));
var measurements = calls.Where(call => call.Name.StartsWith("measure-", StringComparison.Ordinal) || call.Name.StartsWith("cold-", StringComparison.Ordinal)).ToArray();
var allocationChecks = measurements.Select(call => new { call.Phase, call.Name, passed = Gates.AllocationPass(call) }).ToArray();
var success = failures.Length == 42 && failures.All(check => check.passed) && retirements.Length == 16 && retirements.All(check => check.passed) &&
    pending.Length >= 20 && pending.All(check => check.passed) && markers.Length >= 28 && markers.All(call => call.ExitCode == 0 && call.Result.GetProperty("result").GetInt32() == 31) &&
    tests[0].Total == 240 && tests[0].Failed == 7 && tests[2].Failed == 6 &&
    tests.Where(test => test.Name.StartsWith("after/", StringComparison.Ordinal)).All(test => test.ExitCode == 0 && test.Failed == 0 && test.Executed == test.Total) &&
    metadata.RootElement.GetProperty("success").GetBoolean() && allocationChecks.Length == 24 && allocationChecks.All(check => check.passed);
File.WriteAllText(output, JsonSerializer.Serialize(new
{
    scope = "Source-preserving SetCurrentValue P1, including installed pending expressions and callback-free raw acceptance boundaries. No InvalidateProperty or P2 ordinary-refresh authority fence. Linux execution only.",
    baseline = "9c85b1cfa048c4b6d47df075863f57aaa4862e2a after locked ff-only pull: supplied root003522 producer hashes and18 products matched, then the approved revised-P1 dependency overlay was applied and normal WB/facade/PF builds produced the actual BEFORE closure.",
    tests, failures, retirements, pending, allocationChecks, calls, metadata = metadata.RootElement.Clone(),
    guards = Directory.GetFiles(artifacts, "*.sha256", SearchOption.AllDirectories).Where(path => !path.Contains("-runtime/") && !path.Contains("/runtime/") && !path.Contains("/products/")).Order().Select(Guard).ToArray(),
    limitations = new[] { "Genuine WPF reference callers are compiled metadata/source compatibility checks executed against RPF on Linux, not native Windows WPF results.", "Binding admission before expression installation, binding ReadLocalValue projection and ordinary refresh/raw publication authority remain separate follow-ups.", "FrameworkElementFactory and ControlTemplate.VisualTree are absent; actual RPF template binding helper cases are explicitly separate from canonical paired local-binding callers.", "Existing UnsetValue raw-only expression acceptance is preserved and recorded, without asserting unobserved native edge policies.", "56B transient current-request allocation and first-promotion copy remain; timings are diagnostics, with no speedup claim. Prior P1 proofs remain historical." },
    success,
}, new JsonSerializerOptions { WriteIndented = true }) + "\n");
Console.WriteLine("Current-value acceptance evidence gates passed: " + success);
return success ? 0 : 1;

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
    return new(name, Count("total"), Count("executed"), Count("passed"), Count("failed"), int.Parse(File.ReadAllText(Path.Combine(artifacts, name + "-run.exit")), System.Globalization.CultureInfo.InvariantCulture), failures, Guard(report));
}

FileGuard Guard(string path) => new(Path.GetRelativePath(root, path), new FileInfo(path).Length, Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))));
internal sealed record FileGuard(string Path, long Bytes, string Sha256);
internal sealed record CallRecord(string Phase, string Name, int ExitCode, JsonElement Result, FileGuard Guard);
internal sealed record TestRecord(string Name, int Total, int Executed, int Passed, int Failed, int ExitCode, string[] Failures, FileGuard Report);
