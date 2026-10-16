using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;
var checks = new List<object>(); var failures = 0;
if (args is ["costs", var costs, var costOutput])
{
    var expected = new Dictionary<string, double> { ["construction"] = 120, ["get-value"] = 0, ["coerce"] = 48, ["current"] = 104, ["allocation-control"] = 4120, ["depth-64"] = 3072 };
    foreach (var batch in new[] { 1, 2, 3 })
    {
        foreach (var pair in expected)
        {
            var beforeBytes = ReadCost("before", pair.Key, batch); var afterBytes = ReadCost("after", pair.Key, batch);
            Check($"{batch} {pair.Key} unchanged allocation", beforeBytes == afterBytes && beforeBytes == pair.Value);
        }
        foreach (var pair in new Dictionary<string, double> { ["invalidate"] = 48, ["depth-16"] = 768, ["depth-64"] = 3072 }) Check($"{batch} post-only {pair.Key}", ReadCost("post-only", pair.Key, batch) == pair.Value);
    }
    Write(costOutput, "Identical frozen control actor before/after; new invalidation post-only; CPU timing diagnostic, no faster claim.");
    double ReadCost(string epoch, string mode, int batch)
    {
        var path = Path.Combine(costs, epoch, batch.ToString(CultureInfo.InvariantCulture) + "-" + mode);
        using var document = JsonDocument.Parse(File.ReadAllText(path + ".json")); var value = document.RootElement.GetProperty("result");
        Check($"{epoch}/{batch}/{mode} actual execution/layout", File.ReadAllText(path + ".exit").Trim() == "0" && value.GetProperty("name").GetString() == mode && value.GetProperty("sameThread").GetBoolean() && value.GetProperty("iterations").GetInt32() == 4096 && value.GetProperty("publicationStackBytes").GetInt32() == 88 && value.GetProperty("sourceStampStackBytes").GetInt32() == 24 && value.GetProperty("currentRequestShallowBytes").GetInt32() == 56 && value.GetProperty("frameShallowBytes").GetInt32() == 48);
        return value.GetProperty("bytesPerOperation").GetDouble();
    }
}
else if (args is ["runs", var before, var after, var api, var wb, var pf, var skia, var runOutput])
{
    foreach (var epoch in new[] { before, after })
    foreach (var method in new[] { "Control", "InvalidateEffectiveValue" }) ReadObservation(epoch, method, epoch == before && method == "InvalidateEffectiveValue", true);
    foreach (var method in new[] { "sdk-Control", "sdk-InvalidateEffectiveValue" }) ReadObservation(after, method, false, false);
    using (var document = JsonDocument.Parse(File.ReadAllText(api)))
    {
        var value = document.RootElement;
        Check("whole API and exact qualified carrier", value.GetProperty("success").GetBoolean() && !value.GetProperty("rawEqual").GetBoolean() && value.GetProperty("carrierExact").GetBoolean() && value.GetProperty("qualifiedEqual").GetBoolean() && value.GetProperty("families").GetArrayLength() == 6 && value.GetProperty("layouts").EnumerateArray().All(item => item.GetProperty("unchanged").GetBoolean()));
    }
    ReadTests(wb, 381, true); ReadTests(pf, 1604, false); ReadTests(skia, 161, false);
    Write(runOutput, "Current upstream 9f3e4c3d composition; expected missing API before, genuine/SDK pass after; no native WPF execution.");
    void ReadObservation(string epoch, string method, bool expectedMissing, bool genuine)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(epoch, method, "observation.json"))); var value = document.RootElement;
        Check(method + " actual outcome", expectedMissing ? !value.GetProperty("passed").GetBoolean() && value.GetProperty("error").GetProperty("type").GetString() == "System.MissingMethodException" && value.GetProperty("error").GetProperty("Message").GetString()!.Contains("InvalidateProperty(System.Windows.DependencyProperty)", StringComparison.Ordinal) : value.GetProperty("passed").GetBoolean() && value.GetProperty("marker").GetInt32() == 31);
        Check(method + " caller unchanged", value.GetProperty("fixtureSha256Before").GetString() == value.GetProperty("fixtureSha256After").GetString() && (!genuine || value.GetProperty("fixtureSha256Before").GetString() == "d3af61837e742a6f64ec68f42f78aea6575b181f7b3531cefb5f24eeca9765bd"));
        Check(method + " private owner context", value.GetProperty("actualPrivateFramework").GetBoolean() && value.GetProperty("observerFailures").GetArrayLength() == 0);
        foreach (var family in new[] { "RPF.Core", "RPF.WindowsBase", "WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml" }.Where(family => genuine || family != "WindowsBase"))
        {
            var actor = value.GetProperty("observedActorsDuringRun").EnumerateArray().Single(item => item.GetProperty("Name").GetString() == family); var runtimePath = Path.GetFullPath(Path.Combine(epoch, "runtime", family + ".dll"));
            var expectedHash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(runtimePath)));
            Check(method + " " + family, !actor.GetProperty("IsDefaultContext").GetBoolean() && actor.GetProperty("Path").GetString() == runtimePath && actor.GetProperty("Sha256").GetString() == expectedHash);
        }
    }
    void ReadTests(string path, int expected, bool lifetime)
    {
        var document = XDocument.Load(path); var count = document.Descendants().Single(item => item.Name.LocalName == "Counters");
        Check(Path.GetFileName(path) + " exact complete regression", int.Parse(count.Attribute("total")!.Value, CultureInfo.InvariantCulture) == expected && int.Parse(count.Attribute("passed")!.Value, CultureInfo.InvariantCulture) == expected && count.Attribute("failed")!.Value == "0" && count.Attribute("notExecuted")!.Value == "0");
        if (lifetime) Check("new live-idle lifetime actually passed", document.Descendants().Any(item => item.Name.LocalName == "UnitTestResult" && item.Attribute("testName")?.Value == "CompletedInvalidationsReleaseOwnersOnLiveThread" && item.Attribute("outcome")?.Value == "Passed"));
    }
}
else throw new ArgumentException("Use costs COST-DIR NEW-JSON or runs BEFORE AFTER API-JSON WB-TRX PF-TRX SKIA-TRX NEW-JSON.");
return failures == 0 ? 0 : 1;
void Check(string name, bool passed) { checks.Add(new { name, passed }); if (!passed) failures++; }
void Write(string path, string scope) { using var stream = new FileStream(path, FileMode.CreateNew); JsonSerializer.Serialize(stream, new { scope, checks, failures, passed = failures == 0 }, new JsonSerializerOptions { WriteIndented = true }); }
