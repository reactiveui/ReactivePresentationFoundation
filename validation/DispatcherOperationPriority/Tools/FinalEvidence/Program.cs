using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;
if (args is not [var owned, var output]) throw new ArgumentException("OWNED NEW.json");
var current = Path.Combine(owned, "current-rd");
var tests = new List<object>();
foreach (var (target, record, count) in new[] { (8, "net8-full-wb002", 401), (9, "net9-full-wb002", 399),
    (10, "net10-full-wb001", 399), (11, "net11-full-wb001", 399) })
    tests.Add(Suite(Path.Combine(owned, "records", record, "results", "windowsbase.trx"),
        Path.Combine(owned, "records", record, "run.exit"), count, "matching target " + target));
var composition = new List<object>();
foreach (var (name, count) in new[] { ("RPF.WindowsBase.Tests", 399), ("RPF.Presentation.Tests", 1706), ("RPF.Wpf.Skia.Tests", 167) })
    composition.Add(Suite(Path.Combine(current, "results", name, "results.trx"),
        Path.Combine(current, "records", name + "-run.exit"), count, "published RD65d10ee + candidate WB net10"));
var costs = new List<object>();
var metadata = new List<object>();
foreach (var target in new[] { 8, 9, 10, 11 })
{
    var path = Path.Combine(owned, "records", "cost-probes001", $"net{target}-004.json");
    using var document = JsonDocument.Parse(File.ReadAllText(path));
    var root = document.RootElement;
    Check(root.GetProperty("passed").GetBoolean() && root.GetProperty("expectedFramework").GetString() == $".NETCoreApp,Version=v{target}.0", "Cost runtime target mismatch.");
    var rows = root.GetProperty("observations").EnumerateArray().ToArray();
    Check(rows.Length == 23 && rows.Select(r => r.GetProperty("Thread").GetInt32()).Distinct().Count() == 23, "23 fresh owner samples required.");
    var control = new List<object>();
    foreach (var mode in new[] { "action", "action-none", "generic", "legacy", "getter", "positive" })
    {
        var pair = rows.Where(r => r.GetProperty("kind").GetString() == "existing-api" && r.GetProperty("mode").GetString() == mode).ToArray();
        Check(pair.Length == 2 && pair[0].GetProperty("epoch").GetString() == "before" && pair[1].GetProperty("epoch").GetString() == "after", "Before/after control pair missing.");
        var before = pair[0].GetProperty("result"); var after = pair[1].GetProperty("result");
        var bytes = before.GetProperty("allocated").GetInt64();
        Check(bytes == after.GetProperty("allocated").GetInt64(), "Existing API bytes changed.");
        var iterations = before.GetProperty("iterations").GetInt32();
        Check(iterations == after.GetProperty("iterations").GetInt32() && iterations == (mode == "positive" ? 1 : 4096), "Control counts differ.");
        if (mode == "getter") Check(bytes == 0 && before.GetProperty("stable").GetBoolean() && after.GetProperty("stable").GetBoolean(), "Warm getter stability/bytes failed.");
        else if (mode == "positive") Check(bytes >= 4096, "Allocation positive control failed.");
        else foreach (var sample in new[] { before, after })
            Check(sample.GetProperty("callbacks").GetInt32() == 4096 && sample.GetProperty("defaultTokenGateNull").GetBoolean() && sample.GetProperty("genericIdentity").GetBoolean(), "Admission controls failed.");
        control.Add(new { mode, iterations, bytes, bytesPerIteration = (double)bytes / iterations,
            coldBefore = mode == "getter" ? before.GetProperty("coldAllocated").GetInt64() : (long?)null,
            coldAfter = mode == "getter" ? after.GetProperty("coldAllocated").GetInt64() : (long?)null });
    }
    var setter = rows.Where(r => r.GetProperty("kind").GetString() == "post-only-setter").ToArray();
    Check(setter.Length == 11, "Post-only samples missing.");
    foreach (var row in setter)
    {
        var mode = row.GetProperty("mode").GetString(); var value = row.GetProperty("result");
        if (mode is "ready" or "delayed") Check(value.GetProperty("allocated").GetInt64() == 0 && value.GetProperty("callbacks").GetInt32() == row.GetProperty("size").GetInt32() &&
            value.GetProperty("sequencePreserved").GetBoolean() && value.GetProperty("duePreserved").GetBoolean(), "Warm queue control failed.");
        if (mode == "noop") Check(value.GetProperty("allocated").GetInt64() == 0 && value.GetProperty("unchanged").GetBoolean(), "Warm noop failed.");
        if (mode == "invalid") Check(value.GetProperty("errors").GetInt32() == 32 && value.GetProperty("parameter").GetString() == "value" && value.GetProperty("unchanged").GetBoolean(), "Invalid setter admission failed.");
    }
    costs.Add(new { target, path, sha256 = Hash(path), observations = rows.Length, control, postOnly = setter.Select(r => r.Clone()).ToArray() });
    var contract = Path.Combine(owned, "records", "wb-contract001", $"net{target}-whole002.json");
    var selected = Path.Combine(owned, "records", "wb-contract001", $"net{target}-selected002.json");
    using var whole = JsonDocument.Parse(File.ReadAllText(contract));
    using var typed = JsonDocument.Parse(File.ReadAllText(selected));
    Check(whole.RootElement.GetProperty("passed").GetBoolean() && whole.RootElement.GetProperty("changes").GetArrayLength() == 9 &&
        whole.RootElement.GetProperty("failures").GetArrayLength() == 0 && whole.RootElement.GetProperty("canonical").EnumerateArray().All(r => r.GetProperty("rawEqual").GetBoolean()), "Own-body/raw canonical audit failed.");
    Check(typed.RootElement.GetProperty("passed").GetBoolean() && typed.RootElement.GetProperty("rawTypedAttributesAndEffectiveNrtExact").GetBoolean() &&
        typed.RootElement.GetProperty("baseSlotInherited").GetBoolean(), "Typed/NRT/slot audit failed.");
    metadata.Add(new { target, contract, contractSha256 = Hash(contract), selected, selectedSha256 = Hash(selected), counts = whole.RootElement.GetProperty("counts").Clone() });
}
var calls = new List<object>();
foreach (var actor in new[] { "Genuine", "SourceSdk" }) foreach (var method in new[] { "Control", "ChangePriority" })
{
    var path = Path.Combine(current, "records", $"api-{actor}-{method}.txt");
    using var document = JsonDocument.Parse(File.ReadAllText(path)); var row = document.RootElement;
    Check(row.GetProperty("passed").GetBoolean() && row.GetProperty("marker").GetInt32() == 31 && row.GetProperty("error").ValueKind == JsonValueKind.Null &&
        row.GetProperty("actualPrivateRequiredOwner").GetBoolean() && row.GetProperty("expectedRequiredOwnerHash").GetString() == Hash(Path.Combine(current, "products-after", "RPF.WindowsBase.dll")) &&
        row.GetProperty("observerFailures").GetArrayLength() == 0 && File.ReadAllText(Path.ChangeExtension(path, ".exit")).Trim() == "0", "Real after caller/owner failed.");
    Check(row.GetProperty("observedActorsDuringRun").EnumerateArray().All(r => !r.GetProperty("IsDefaultContext").GetBoolean() || r.GetProperty("Name").GetString() == "RPF.Wpf.Compatibility"), "Unexpected default-context family.");
    calls.Add(new { actor, method, path, sha256 = Hash(path), marker = 31 });
}
var beforeDirectory = Path.Combine(owned, "records", "priority-api-before001");
using var controlBefore = JsonDocument.Parse(File.ReadAllText(Path.Combine(beforeDirectory, "Control.txt")));
using var missingBefore = JsonDocument.Parse(File.ReadAllText(Path.Combine(beforeDirectory, "ChangePriority.txt")));
Check(controlBefore.RootElement.GetProperty("passed").GetBoolean() && controlBefore.RootElement.GetProperty("marker").GetInt32() == 31 &&
    !missingBefore.RootElement.GetProperty("passed").GetBoolean() && missingBefore.RootElement.GetProperty("error").GetRawText().Contains("MissingMethodException", StringComparison.Ordinal), "Genuine missing-setter before proof failed.");
Check(File.ReadAllText(Path.Combine(beforeDirectory, "SourceSdk-build.exit")).Trim() == "1" &&
    File.ReadAllText(Path.Combine(beforeDirectory, "SourceSdk-build.txt")).Contains("error CS0200:", StringComparison.Ordinal) &&
    File.ReadAllText(Path.Combine(current, "records", "SourceSdk-after-build.exit")).Trim() == "0", "Actual SDK before/after compile gate failed.");
Check(Hash(Path.Combine(current, "api-runtime", "DispatcherOperationPriority.Genuine.dll")) == "4704776e37e6c3f65a685c867137b64ab4ea24c19b3890ec6117aa753a6a35b3", "Original genuine binary changed.");
using var outputFile = new FileStream(output, FileMode.CreateNew, FileAccess.Write);
JsonSerializer.Serialize(outputFile, new { passed = true, currentParent = "65d10ee59c69bc8d28042aa3e29d08dd77d3d0fb", currentTotal = 2272,
    fourTargetWindowsBase = tests, composition, metadata, costs, calls,
    qualification = "Actual matching runtimes and private closures; no native-WPF execution. New cost probe authored after proposal; setter post-only. Frozen source005 Abort actor/CPU acceptance separate; no new Abort loops here. Legacy costs use parsed per-target table:264B net8/9/10,256B net11. No universal CPU-neutral claim." }, new JsonSerializerOptions { WriteIndented = true });
return 0;
static object Suite(string path, string exit, int expected, string scope)
{
    Check(File.ReadAllText(exit).Trim() == "0", "Test process failed.");
    var document = XDocument.Load(path);
    var counters = document.Descendants().Single(e => e.Name.LocalName == "Counters");
    var rows = document.Descendants().Where(e => e.Name.LocalName == "UnitTestResult").ToArray();
    Check((int)counters.Attribute("total")! == expected && (int)counters.Attribute("executed")! == expected &&
        (int)counters.Attribute("passed")! == expected && (int)counters.Attribute("failed")! == 0 && rows.Length == expected &&
        rows.All(e => (string?)e.Attribute("outcome") == "Passed"), "Full test counters/outcomes mismatch.");
    return new { path, sha256 = Hash(path), scope, total = expected, passed = expected, failed = 0, skipped = 0 };
}
static string Hash(string path) { using var file = File.OpenRead(path); return Convert.ToHexStringLower(SHA256.HashData(file)); }
static void Check(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
