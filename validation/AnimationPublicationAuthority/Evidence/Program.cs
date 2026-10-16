using System.Text.Json;
if (args is ["ordinary", var ordinaryBefore, var ordinaryAfter, var ordinaryOutput]) return OrdinaryEvidence.Run(ordinaryBefore, ordinaryAfter, ordinaryOutput);
if (args is ["visual", var visualBefore, var visualAfter, var visualOutput]) return VisualEvidence.Run(visualBefore, visualAfter, visualOutput);
if (args is ["costs", var benchmarkDirectory, var benchmarkOutput]) return BenchmarkEvidence.Run(benchmarkDirectory, benchmarkOutput);
if (args is ["original8", var originalBefore, var originalAfter, var originalOutput]) return OriginalEvidence.Run(originalBefore, originalAfter, originalOutput);
if (args is not [var before, var after, var output]) throw new ArgumentException("Use QUERY-BEFORE QUERY-AFTER NEW-REPORT.");
var checks = new List<object>();
var passed = true;
void Check(string name, bool valid) { passed &= valid; checks.Add(new { name, valid }); }
var scenarios = new[] { "same-list-compose", "detach-replacement", "detach-removal", "rejected-compose", "unrelated-owner", "unrelated-property", "validation-compose", "validation-rejected" };
foreach (var scenario in scenarios)
{
    var observations = new List<string>();
    foreach (var actor in new[] { "Genuine", "SourceSdk" })
    {
        using var a = JsonDocument.Parse(File.ReadAllText(Path.Combine(before, actor + "-" + scenario + ".json")));
        using var b = JsonDocument.Parse(File.ReadAllText(Path.Combine(after, actor + "-" + scenario + ".json")));
        var first = a.RootElement; var second = b.RootElement;
        var old = first.GetProperty("observation"); var current = second.GetProperty("observation");
        var defect = scenario is "same-list-compose" or "detach-replacement" or "detach-removal" or "validation-compose";
        Check(actor + "/" + scenario + "/before", old.GetProperty("controlValid").GetBoolean() && old.GetProperty("proposedBoundaryViolation").GetBoolean() == defect && File.ReadAllText(Path.Combine(before, actor+"-"+scenario+".exit")).Trim() == (defect ? "10" : "0"));
        Check(actor + "/" + scenario + "/after", current.GetProperty("controlValid").GetBoolean() && !current.GetProperty("proposedBoundaryViolation").GetBoolean() && current.GetProperty("outerError").ValueKind == JsonValueKind.Null && current.GetProperty("obsoleteCallbacks").GetInt32() == 0 && File.ReadAllText(Path.Combine(after, actor+"-"+scenario+".exit")).Trim() == "0");
        Check(actor + "/" + scenario + "/identity", first.GetProperty("callerBefore").GetString() == first.GetProperty("callerAfter").GetString() && first.GetProperty("callerBefore").GetString() == second.GetProperty("callerBefore").GetString() && second.GetProperty("callerBefore").GetString() == second.GetProperty("callerAfter").GetString() && second.GetProperty("privateContext").GetBoolean() && !second.GetProperty("nativeWpfExecuted").GetBoolean() && second.GetProperty("error").ValueKind == JsonValueKind.Null);
        observations.Add(current.GetRawText());
    }
    Check(scenario + "/identical-observation", observations[0] == observations[1]);
}
using (var file = new FileStream(output, FileMode.CreateNew, FileAccess.Write)) JsonSerializer.Serialize(file, new { success = passed, checks }, new JsonSerializerOptions { WriteIndented = true });
Console.WriteLine($"Supplemental unchanged genuine/SDK before/after: {checks.Count} checks, success={passed}");
return passed ? 0 : 1;
