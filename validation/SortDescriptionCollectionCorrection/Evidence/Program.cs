using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
if (args is not [var root, var beforeRoot, var officialRoot, var output]) throw new ArgumentException("CANDIDATE BEFORE_EPOCH FROZEN_OFFICIAL_SORT_EPOCH NEW_JSON");
root = Path.GetFullPath(root); beforeRoot = Path.GetFullPath(beforeRoot); officialRoot = Path.GetFullPath(officialRoot);
var checks = new List<(string name, bool passed)>();
void Check(string name, bool passed) { checks.Add((name, passed)); if (!passed) Console.Error.WriteLine(name); }
JsonElement Read(string path) { using var document = JsonDocument.Parse(File.ReadAllBytes(path)); return document.RootElement.Clone(); }
string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
string Exit(string name) => File.ReadAllText(Path.Combine(root, "records/" + name + ".exit")).Trim();
JsonElement Host(string label, string method) => Read(Path.Combine(root, "observations/" + label + "-" + method + "/observation.json"));
var products = Directory.GetFiles(Path.Combine(root, "products"), "*.dll").ToDictionary(path => Path.GetFileNameWithoutExtension(path) ?? throw new InvalidDataException("A product filename is required."), Hash);
void PrivateHost(string label, string method)
{
    var host = Host(label, method);
    var runtime = Path.GetDirectoryName(host.GetProperty("fixture").GetString())!;
    Check(label + "." + method + " actual31/exit0/noerror", host.GetProperty("passed").GetBoolean() && host.GetProperty("marker").GetInt32() == 31 && host.GetProperty("error").ValueKind == JsonValueKind.Null && Exit(label + "-" + method) == "0" && host.GetProperty("observerFailures").GetArrayLength() == 0);
    Check(label + "." + method + " unchangedfixture/privateWB", host.GetProperty("fixtureSha256Before").GetString() == host.GetProperty("fixtureSha256After").GetString() && host.GetProperty("fixtureSha256Before").GetString() == Hash(host.GetProperty("fixture").GetString()!) && host.GetProperty("actualPrivateRequiredOwner").GetBoolean() && host.GetProperty("expectedRequiredOwnerHash").GetString() == products["RPF.WindowsBase"]);
    var owners = host.GetProperty("observedActorsDuringRun").EnumerateArray().Where(actor => products.ContainsKey(actor.GetProperty("Name").GetString()!)).ToArray();
    Check(label + "." + method + " allactualproductowners", owners.Length > 0 && owners.Any(actor => actor.GetProperty("Name").GetString() == "RPF.WindowsBase") && owners.All(actor => !actor.GetProperty("IsDefaultContext").GetBoolean() && actor.GetProperty("Sha256").GetString() == products[actor.GetProperty("Name").GetString()!] && actor.GetProperty("Path").GetString() == Path.Combine(runtime, actor.GetProperty("Name").GetString()! + ".dll")));
}
foreach (var kind in new[] { "FrozenGenuine", "FrozenSourceSdk", "FreshSourceSdk" })
    foreach (var method in new[] { "Control", "PairedReplacement", "EqualReplacement", "CallbackBoundaries", "EmptyContract", "EmptyDesignControl" }) PrivateHost(kind, method);
var comparisons = new List<object>();
var cases = new[] { "ReplaceDifferent", "ReplaceEqual", "InvalidIndexedWrites", "ThrowOnRemove", "ReentryOnRemove", "SubscriptionsOnRemove", "AddRemoveClear", "EmptyCapabilities" };
foreach (var method in cases)
{
    PrivateHost("Neutral", method);
    var native = Read(Path.Combine(officialRoot, "observations/" + method + ".json"));
    var expected = JsonNode.Parse(native.GetProperty("stdout").GetString()!);
    var actual = JsonNode.Parse(File.ReadLines(Path.Combine(root, "records/Neutral-" + method + ".txt")).First());
    var before = JsonNode.Parse(File.ReadLines(Path.Combine(beforeRoot, "records/Neutral-" + method + ".txt")).First());
    var beforeEqual = JsonNode.DeepEquals(before, expected);
    var afterEqual = JsonNode.DeepEquals(actual, expected);
    Check(method + " exactofficialpublictrace", afterEqual);
    Check(method + " frozenbeforedefect/control", beforeEqual == (method is "InvalidIndexedWrites" or "AddRemoveClear"));
    Check(method + " officialownership/protocol", native.GetProperty("passed").GetBoolean() && native.GetProperty("marker").GetInt32() == 31 && native.GetProperty("officialOwner").GetBoolean() && native.GetProperty("unchanged").GetBoolean() && native.GetProperty("error").ValueKind == JsonValueKind.Null);
    comparisons.Add(new { method, beforeEqual, afterEqual, official = expected, before, after = actual });
}
foreach (var method in new[] { "Retained", "Current" })
{
    PrivateHost("OriginalMeasure", method);
    var actual = JsonNode.Parse(File.ReadLines(Path.Combine(root, "records/OriginalMeasure-" + method + ".txt")).First())!;
    var before = JsonNode.Parse(File.ReadLines(Path.Combine(beforeRoot, "records/OriginalMeasure-" + method + ".txt")).First())!;
    Check(method + " originalactor3b2a", Host("OriginalMeasure", method).GetProperty("fixtureSha256Before").GetString() == "3b2a25e7667d3e4e443eeadf7f34fabf0e37a7f5a3390d901d18b1582444bb11");
    Check(method + " everybeforeafterretainedcostrowexact", JsonNode.DeepEquals(actual["rows"], before["rows"]));
}
PrivateHost("ReplacementMeasure", "Observe");
var measurement = JsonDocument.Parse(File.ReadLines(Path.Combine(root, "records/ReplacementMeasure-Observe.txt")).First()).RootElement;
var priorMeasurement = JsonDocument.Parse(File.ReadLines(Path.Combine(beforeRoot, "records/ReplacementMeasure-Observe.txt")).First()).RootElement;
var expectedCosts = new Dictionary<string, double> { ["replacement-unsubscribed"] = 0, ["replacement-subscribed"] = 208, ["positive-object"] = 24, ["positive-byte4096"] = 4120 };
foreach (var (name, bytes) in expectedCosts) Check(name + " actualafterallocation", measurement.GetProperty("rows").EnumerateArray().Single(row => row.GetProperty("name").GetString() == name).GetProperty("bytesPerOperation").GetDouble() == bytes);
Check("frozencostactor9d7b valid paired counts", Host("ReplacementMeasure", "Observe").GetProperty("fixtureSha256Before").GetString() == "9d7b6a1bda95fcf4665d16e2db66cd59fe41991a2ffef9280151581df013712c" && measurement.GetProperty("valid").GetBoolean() && measurement.GetProperty("callbacks").GetInt32() == 42000 && measurement.GetProperty("replacements").GetInt32() == 0 && measurement.GetProperty("removals").GetInt32() == 21000 && measurement.GetProperty("additions").GetInt32() == 21000);
Check("real48byteincrease", priorMeasurement.GetProperty("rows").EnumerateArray().Single(row => row.GetProperty("name").GetString() == "replacement-subscribed").GetProperty("bytesPerOperation").GetDouble() == 160);
var failures = checks.Count(check => !check.passed);
if (File.Exists(output)) throw new IOException("Output must be new.");
File.WriteAllText(output, JsonSerializer.Serialize(new { passed = failures == 0, failures, checkCount = checks.Count, products, checks = checks.Select(check => new { check.name, check.passed }), comparisons, replacementCosts = new { before = priorMeasurement, after = measurement, subscribedIncreaseBytes = 48 }, scope = "Actual private RPF behavior versus exact frozen official managed public-API traces. Eight full traces equal without field exclusions; six historical defects and two unchanged controls retained. Same frozen before actors and fresh SDK shared-source actor, original allocation rows unchanged; subscribed replacement increases160to208bytes for two observed notifications. Native Windows/UI and CPU performance are not certified." }, new JsonSerializerOptions { WriteIndented = true }) + "\n");
return failures == 0 ? 0 : 1;
