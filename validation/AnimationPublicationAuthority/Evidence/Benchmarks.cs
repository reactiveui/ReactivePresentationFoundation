using System.Text.Json;
internal static class BenchmarkEvidence
{
    internal static int Run(string directory, string output)
    {
        var modes = new[] { "construction", "clock-construction", "default-read", "cached-read", "tick", "tick-public32", "tick-1", "tick-16", "active-public32", "active-16", "apply", "begin", "hold", "clone", "clone-current", "freeze", "allocation-control" };
        var rows = new List<object>(); var success = true;
        foreach (var mode in modes)
        {
            var epochs = new List<object>();
            var allocation = new List<double>();
            foreach (var epoch in new[] { "before", "after" })
            {
                var bytes = new List<double>(); var nanos = new List<double>();
                for (var batch = 1; batch <= 5; batch++)
                {
                    var stem = Path.Combine(directory, epoch+"-"+mode+"-"+batch);
                    using var document = JsonDocument.Parse(File.ReadAllText(stem+".json"));
                    var result = document.RootElement.GetProperty("result");
                    success &= File.ReadAllText(stem+".exit").Trim() == "0" && result.GetProperty("sameThread").GetBoolean() && result.GetProperty("mode").GetString() == mode && result.GetProperty("iterations").GetInt32() == 2048;
                    success &= result.GetProperty("rawOwnerBytes").GetInt64() == 192 && result.GetProperty("rawClockBytes").GetInt64() == 232 && result.GetProperty("ownerFields").GetInt32() == 1 && result.GetProperty("clockFields").GetInt32() == 25;
                    bytes.Add(result.GetProperty("bytesPerOperation").GetDouble());
                    nanos.Add(result.GetProperty("elapsedTicks").GetDouble() / result.GetProperty("frequency").GetDouble() * 1e9 / result.GetProperty("iterations").GetInt32());
                }
                success &= bytes.Distinct().Count() == 1;
                allocation.Add(bytes[0]);
                var sorted = nanos.Order().ToArray();
                epochs.Add(new { epoch, bytesPerOperation = bytes[0], nanosecondsPerOperation = nanos, min = sorted[0], median = sorted[2], max = sorted[^1] });
            }
            var noAllocationGrowth = allocation[1] <= allocation[0];
            success &= noAllocationGrowth;
            rows.Add(new { mode, noAllocationGrowth, epochs });
        }
        using (var file = new FileStream(output, FileMode.CreateNew)) JsonSerializer.Serialize(file, new { success, timingScope = "Five interleaved batches, frozen same actor, tiering disabled; shared machine with other build/test work. CPU observations are diagnostic ranges, not a speedup claim. Raw probe Owner includes its extra callback auto-property; Animatable and Clock field counts are declared instance fields.", rows }, new JsonSerializerOptions { WriteIndented = true });
        Console.WriteLine("Animation cost/allocation/layout observations: success="+success);
        return success ? 0 : 1;
    }
}
