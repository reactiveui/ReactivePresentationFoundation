using System.Text.Json;
if (args is not [var directory, var output]) throw new ArgumentException("Use TIMING-DIRECTORY NEW-REPORT.json.");
var cases = new List<object>();
foreach (var name in new[] { "style-set", "style-unmasked", "style-clear-pair", "template-set", "inherited-set" })
{
    cases.Add(new { name, before = Summarize("before", name), after = Summarize("after", name) });
}
using var stream = new FileStream(output, FileMode.CreateNew, FileAccess.Write);
JsonSerializer.Serialize(stream, new { scope = "Diagnostic shared-host timing of the priority correction over the prepriority P2 actor, not a native WPF comparison or speedup claim. Five interleaved before/after batches; 128 warmup and 4096 counted operations per process.", cases }, new JsonSerializerOptions { WriteIndented = true });
return 0;
object Summarize(string stage, string name)
{
    var nanoseconds = new List<double>();
    var bytes = new List<double>();
    foreach (var file in Directory.EnumerateFiles(Path.Combine(directory, stage), name + "-*.json"))
    {
        using var document = JsonDocument.Parse(File.ReadAllText(file));
        var result = document.RootElement.GetProperty("result");
        nanoseconds.Add(result.GetProperty("elapsedTicks").GetDouble() * 1_000_000_000 / result.GetProperty("frequency").GetDouble() / result.GetProperty("iterations").GetDouble());
        bytes.Add(result.GetProperty("bytesPerOperation").GetDouble());
    }
    nanoseconds.Sort();
    return new { samples = nanoseconds.Count, medianNanoseconds = nanoseconds[nanoseconds.Count / 2], minimumNanoseconds = nanoseconds[0], maximumNanoseconds = nanoseconds[^1], allocationBytes = bytes.Distinct().Order().ToArray() };
}
