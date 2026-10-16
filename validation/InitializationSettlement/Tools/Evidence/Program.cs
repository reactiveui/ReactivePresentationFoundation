using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

if (args.Length != 3) throw new ArgumentException("ARTIFACT_ROOT FINAL_TRX NEW_REPORT");
var root = Path.GetFullPath(args[0]);
if (File.Exists(args[2])) throw new IOException("Report already exists.");
var checks = new List<object>();
var failures = new List<string>();
var phaseBefore = Read("operational-paired001/Before/observation.json");
var phaseAfter = Read("operational-paired001/After/observation.json");
foreach (var pair in new[] { (Name: "Before", Value: phaseBefore, Stuck: true), (Name: "After", Value: phaseAfter, Stuck: false) })
{
    Require(pair.Value.GetProperty("phaseOpenInCallback").GetBoolean(), pair.Name + " callback phase");
    Require(pair.Value.GetProperty("stuckAfterBody").GetBoolean() == pair.Stuck, pair.Name + " settled phase");
    Require(pair.Value.GetProperty("firstErrorSame").GetBoolean(), pair.Name + " original exception identity");
    Require(pair.Value.GetProperty("firstErrorMessage").GetString() == "body-sentinel", pair.Name + " original exception message");
    Require(pair.Value.GetProperty("constructedCallbacks").GetInt32() == 1 && pair.Value.GetProperty("entryCallbacks").GetInt32() == 1,
        pair.Name + " one construction and entry");
    Require(pair.Value.GetProperty("ownerThread").GetInt32() == 1, pair.Name + " owner thread");
    VerifyHost($"operational-paired001/{pair.Name}/host003.txt");
}
var costs = new List<object>();
foreach (var mode in new[] { "tree", "factory", "positive" })
{
    var before = Read($"cost-paired001/Before/{mode}.json");
    var after = Read($"cost-paired001/After/{mode}.json");
    foreach (var variant in new[] { (Name: "Before", Value: before), (Name: "After", Value: after) })
    {
        Require(variant.Value.GetProperty("warmup").GetInt32() == 128 && variant.Value.GetProperty("samples").GetInt32() == 512,
            $"{mode}/{variant.Name} warmup/samples");
        Require(variant.Value.GetProperty("retained").GetInt32() == 512 && variant.Value.GetProperty("callbacksValid").GetBoolean(),
            $"{mode}/{variant.Name} escape and callbacks");
        Require(variant.Value.GetProperty("thread").GetInt32() == 1, $"{mode}/{variant.Name} owner");
        VerifyHost($"cost-paired001/{variant.Name}/{mode}-host.txt");
    }
    Require(before.GetProperty("bytes").GetInt64() == after.GetProperty("bytes").GetInt64(), mode + " bounded allocation equality");
    if (mode == "positive") Require(before.GetProperty("bytesPerObject").GetDouble() >= 4096, "positive allocation counter");
    costs.Add(new { mode, before, after });
}
var generated = Read("cost-paired001/generated-audit.json");
Require(generated.GetProperty("passed").GetBoolean(), "own compiler metadata diagnostic");
var beforeFields = generated.GetProperty("generatedBefore").GetProperty("fields").EnumerateArray().Select(x => x.GetString()).ToArray();
var afterFields = generated.GetProperty("generatedAfter").GetProperty("fields").EnumerateArray().Select(x => x.GetString()).ToArray();
Require(beforeFields.Length > 0 && beforeFields.SequenceEqual(afterFields), "representative generated field rows equal");
var document = XDocument.Load(args[1]);
XNamespace ns = "http://microsoft.com/schemas/VisualStudio/TeamTest/2010";
var counters = document.Descendants(ns + "Counters").Single();
var total = Number("total");
Require(total > 400 && Number("executed") == total && Number("passed") == total && Number("failed") == 0 && Number("notExecuted") == 0,
    "complete SDK suite all passed, no skips");
string[] methods = ["InitializationFailureKeepsFirstErrorAndCompletesOnce", "InitializationAcquisitionFailureOnlySettlesAcquiredAncestors",
    "InitializationFailureSettlesNestedScopesInReverseAcquisitionOrder", "InitializationFailureBeforeOuterAcquisitionHasNoCleanup",
    "InitializationFailureDoesNotConsumeReentrantCompletionPhase", "InitializationFailureInsideTemplateKeepsFactoryLocalsIndependent",
    "InitializationFailurePreservesDeferredResourceTiming", "InitializationFailureKeepsNestedFactoriesLexicallyIndependent",
    "InitializationFailureSettlesActualStandaloneRegistryFactory"];
var newRows = document.Descendants(ns + "UnitTestResult").Where(row => methods.Any(method =>
    ((string?)row.Attribute("testName"))?.StartsWith(method, StringComparison.Ordinal) == true)).Select(row => new
    { name = (string?)row.Attribute("testName"), outcome = (string?)row.Attribute("outcome") }).ToArray();
Require(newRows.Length == 14 && newRows.All(row => row.outcome == "Passed"), "all14 meaningful added rows");
var report = new { passed = failures.Count == 0, checks, failures, phaseBefore, phaseAfter, costs,
    generatedFieldRows = beforeFields.Length, generatedFieldsEqual = beforeFields.SequenceEqual(afterFields),
    sdk = new { total, passed = Number("passed"), failed = Number("failed"), skipped = Number("notExecuted"), newRows,
        trx = Path.GetFullPath(args[1]), sha256 = Hash(args[1]) },
    scope = "Portable generated source and actual private actors. No native WPF exceptional-ordering or CPU speed claim." };
File.WriteAllText(args[2], JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
return failures.Count == 0 ? 0 : 1;

int Number(string name) => int.Parse(counters.Attribute(name)?.Value ?? throw new InvalidDataException(name), CultureInfo.InvariantCulture);
JsonElement Read(string relative) { using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, relative))); return document.RootElement.Clone(); }
void Require(bool passed, string name) { checks.Add(new { name, passed }); if (!passed) failures.Add(name); }
void VerifyHost(string relative)
{
    var host = Read(relative);
    Require(host.GetProperty("passed").GetBoolean() && host.GetProperty("marker").GetInt32() == 31 &&
        host.GetProperty("actualPrivateFramework").GetBoolean() && host.GetProperty("actualPrivateRequiredOwner").GetBoolean(), relative + " real host");
    foreach (var actor in host.GetProperty("observedActorsDuringRun").EnumerateArray())
    {
        var path = actor.GetProperty("Path").GetString() ?? throw new InvalidDataException("Actor path missing.");
        Require(File.Exists(path) && Hash(path) == actor.GetProperty("Sha256").GetString(), relative + " loaded " + actor.GetProperty("Name").GetString());
        if (actor.GetProperty("Name").GetString() != "RPF.Wpf.Compatibility")
            Require(!actor.GetProperty("IsDefaultContext").GetBoolean(), relative + " private actor context");
    }
}
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
