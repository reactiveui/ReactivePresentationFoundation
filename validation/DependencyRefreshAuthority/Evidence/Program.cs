using System.Text.Json;
using System.Xml.Linq;

if (args is not [var evidence, var output]) throw new ArgumentException("Use EVIDENCE-DIRECTORY NEW-REPORT.json.");
var checks = new List<object>();
var failed = 0;
foreach (var (suite, total) in new[] { ("windowsbase", 285), ("presentation", 1528), ("skia", 159) })
{
    var document = XDocument.Load(Path.Combine(evidence, $"{suite}-results/{suite}.trx"));
    var counter = document.Descendants().Single(element => element.Name.LocalName == "Counters");
    Check(suite + " assertions", (int?)counter.Attribute("total") == total && (int?)counter.Attribute("passed") == total && (int?)counter.Attribute("failed") == 0 && (int?)counter.Attribute("notExecuted") == 0);
}
var api = Read("api-layout.json");
Check("public and protected API and recursive nullability unchanged", api.GetProperty("publicSurfaceUnchanged").GetBoolean() && api.GetProperty("previousDeclarationCount").GetInt32() == api.GetProperty("currentDeclarationCount").GetInt32());
Check("all twelve ordinary DO fields unchanged", api.GetProperty("dependencyObjectFieldsUnchanged").GetBoolean() && api.GetProperty("currentFields").GetArrayLength() == 12);
foreach (var method in new[] { "CoerceNestedLocalSet", "CoerceNestedLocalClear", "RawSetNestedLocalSetDuringCoercion", "FirstSetNestedLocalSetDuringInitialization", "AcceptedRawWriteAfterNestedValidationControl", "RejectedNestedRequestControl", "AcceptedThenRejectedNestedRequests", "UnrelatedTargetControl", "UnrelatedPropertyControl", "NestedFirstExceptionControl", "EqualityNestedLocalSet" })
{
    var genuine = Result("Genuine-" + method);
    var sdk = Result("SourceSdk-" + method);
    Check("unchanged genuine and SDK caller agree: " + method, genuine.GetRawText() == sdk.GetRawText());
}
var coerce = Result("Genuine-CoerceNestedLocalSet");
Check("canonical ordinary refresh keeps nested raw/effective 2", Number(coerce, "raw", 2) && Number(coerce, "effective", 2));
var initial = Result("Genuine-FirstSetNestedLocalSetDuringInitialization");
Check("later actual raw acceptance reports actual nested previous value", initial.GetProperty("transitions").GetRawText() == "[[0,2],[2,1]]");
var equality = Result("Genuine-EqualityNestedLocalSet");
Check("payload Equals cannot overwrite nested winner", equality.GetProperty("raw").GetString() == "nested-winner" && equality.GetProperty("effective").GetString() == "nested-winner");
foreach (var name in new[] { "StyleGenuine", "StyleSourceSdk" })
{
    var result = Result(name + "-HiddenLowerStyle");
    Check(name + " hidden style permits immediate owned transfer without retry", Number(result, "Callbacks", 1) && Number(result.GetProperty("beforeExplicitRefresh"), "effective", 3) && Number(result.GetProperty("beforeExplicitRefresh"), "local", 3));
}
foreach (var (mode, expected) in new[] { ("hidden", "incoming"), ("distinct", "equal-distinct"), ("higher", "higher"), ("local", "replacement"), ("current", "current") })
{
    var result = Result("Postwrite-" + mode);
    Check("Core postwrite equality " + mode + " preserves source authority", Number(result, "coercerCallbacks", 1) && Number(result, "postwriteCallbacks", 1) && result.GetProperty("after").GetProperty("effective").GetString() == expected);
}
foreach (var mode in new[] { "normal", "unset" })
{
    var result = Result("InternalTemplate-" + mode);
    Check("internal hidden template raw acceptance " + mode, Number(result, "callbacks", 1) && Number(result.GetProperty("after"), "local", 3) && Number(result.GetProperty("after"), "effective", 3));
}
foreach (var (name, bytes) in new[] { ("construction", 120), ("get-value", 0), ("coerce", 48), ("current", 104), ("depth-64", 3072) })
{
    var result = Result("Measure-" + name);
    Check("allocation " + name, result.GetProperty("bytesPerOperation").GetDouble() == bytes && result.GetProperty("sameThread").GetBoolean());
    Check("frame/publication/current/source layout " + name, Number(result, "frameShallowBytes", 48) && Number(result, "publicationStackBytes", 88) && Number(result, "currentRequestShallowBytes", 56) && Number(result, "sourceStampStackBytes", 24));
}
var report = new { scope = "Own Linux source/runtime regression and measured allocations. WPF-shaped callers are unchanged; no native Windows/macOS ordering assertion.", checks, failed, success = failed == 0 };
using var stream = new FileStream(output, FileMode.CreateNew, FileAccess.Write);
JsonSerializer.Serialize(stream, report, new JsonSerializerOptions { WriteIndented = true });
Console.WriteLine($"Observed contract checks: {checks.Count}; failed: {failed}.");
return failed == 0 ? 0 : 1;

JsonElement Read(string file) { using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(evidence, file))); return document.RootElement.Clone(); }
JsonElement Result(string name) => Read("observations/" + name + ".json").GetProperty("result");
static bool Number(JsonElement item, string name, int value) => item.GetProperty(name).GetInt32() == value;
void Check(string name, bool passed) { checks.Add(new { name, passed }); if (!passed) failed++; }
