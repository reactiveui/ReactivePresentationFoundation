using System.Text.Json;
internal static class OriginalEvidence
{
    internal static int Run(string before, string after, string output)
    {
        var checks = new List<object>(); var success = true;
        void Check(string name, bool valid) { success &= valid; checks.Add(new { name, valid }); }
        var scenarios = new[] { "accepted-replacement", "accepted-replacement-refresh-throws", "accepted-removal-refresh-throws", "rejected-incompatible-clock", "accepted-inner-during-clock-value", "rejected-inner-during-clock-value", "clock-accepted-before-time-notification", "thread-and-shared-clock-lifetime" };
        foreach (var scenario in scenarios)
        {
            var observations = new List<string>();
            foreach (var actor in new[] { "GenuineAnimationProducer002", "SourceSdkAnimationProducer002" })
            {
                using var a = JsonDocument.Parse(File.ReadAllText(Path.Combine(before, actor+"-"+scenario+".json")));
                using var b = JsonDocument.Parse(File.ReadAllText(Path.Combine(after, actor+"-"+scenario+".json")));
                var first = a.RootElement; var second = b.RootElement;
                var old = first.GetProperty("observation"); var current = second.GetProperty("observation");
                var defect = scenario is "accepted-replacement-refresh-throws" or "accepted-removal-refresh-throws" or "accepted-inner-during-clock-value" or "clock-accepted-before-time-notification";
                Check(actor+"/"+scenario+"/before", old.GetProperty("controlValid").GetBoolean() && old.GetProperty("proposedBoundaryViolation").GetBoolean() == defect && File.ReadAllText(Path.Combine(before, actor+"-"+scenario+".exit")).Trim() == (defect ? "10" : "0"));
                Check(actor+"/"+scenario+"/after", current.GetProperty("controlValid").GetBoolean() && !current.GetProperty("proposedBoundaryViolation").GetBoolean() && File.ReadAllText(Path.Combine(after, actor+"-"+scenario+".exit")).Trim() == "0");
                Check(actor+"/"+scenario+"/identity", first.GetProperty("callerBefore").GetString() == first.GetProperty("callerAfter").GetString() && first.GetProperty("callerBefore").GetString() == second.GetProperty("callerBefore").GetString() && second.GetProperty("callerBefore").GetString() == second.GetProperty("callerAfter").GetString() && second.GetProperty("error").ValueKind == JsonValueKind.Null && second.GetProperty("privateContext").GetBoolean() && !second.GetProperty("nativeWpfExecuted").GetBoolean());
                observations.Add(current.GetRawText());
            }
            Check(scenario+"/identical-observation", observations[0] == observations[1]);
        }
        using (var file = new FileStream(output, FileMode.CreateNew)) JsonSerializer.Serialize(file, new { success, checks }, new JsonSerializerOptions { WriteIndented = true });
        Console.WriteLine($"Original unchanged sentinel002 before/after: {checks.Count} checks, success={success}");
        return success ? 0 : 1;
    }
}
