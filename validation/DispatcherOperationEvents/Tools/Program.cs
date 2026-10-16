using System.Text.Json;
using System.Text.Json.Nodes;

if (args[0] == "metadata")
{
    var rows = File.ReadAllLines(args[1]).Select(line => JsonNode.Parse(line)!.AsObject()).ToArray();
    var projections = rows.Select(row => new
    {
        events = row["events"]!.AsArray().OrderBy(value => (string?)value!["Name"], StringComparer.Ordinal).Select(value => value!.DeepClone()).ToArray(),
        accessors = row["methods"]!.AsArray().Where(value => ((string?)value!["name"]) is "add_Completed" or "remove_Completed" or "add_Aborted" or "remove_Aborted").OrderBy(value => (string?)value!["name"], StringComparer.Ordinal).Select(value => value!.DeepClone()).ToArray(),
    }).Select(value => JsonSerializer.SerializeToNode(value)).ToArray();
    var passed = rows.Length == 2 && projections[0]!["events"]!.AsArray().Count == 2 && projections[0]!["accessors"]!.AsArray().Count == 4 && JsonNode.DeepEquals(projections[0], projections[1]);
    Console.WriteLine(JsonSerializer.Serialize(new { passed, reference = projections[0], candidate = projections[1], scope = "Exact selected EventDefs and all four public accessors, raw attributes/flags/names/defaults/ref/custom modifiers and recursive nullable states. Public reference metadata only; no native policy certification." }, new JsonSerializerOptions { WriteIndented = true }));
    return passed ? 0 : 1;
}

if (args[0] == "costs")
{
    var rows = new List<object>();
    var passed = true;
    foreach (var scenario in new[] { "action", "typed" })
    {
        var expected = scenario == "action" ? 168D : 200D;
        var before = ReadTrials(args[1], scenario);
        var after = ReadTrials(args[2], scenario);
        passed &= before.All(value => value.Bytes == expected) && after.All(value => value.Bytes == expected);
        var ratios = before.Zip(after, (left, right) => right.Nanoseconds / left.Nanoseconds).ToArray();
        rows.Add(new { scenario, expectedBytes = expected, before, after, medianBeforeNs = Median(before.Select(value => value.Nanoseconds)), medianAfterNs = Median(after.Select(value => value.Nanoseconds)), medianPairedRatio = Median(ratios), minimumRatio = ratios.Min(), maximumRatio = ratios.Max() });
    }

    var beforeShape = JsonNode.Parse(File.ReadAllText(Path.Combine(args[1], "shape.json")))!["records"]!.AsArray();
    var afterShape = JsonNode.Parse(File.ReadAllText(Path.Combine(args[2], "shape.json")))!["records"]!.AsArray();
    passed &= beforeShape.All(value => (double)value!["bytesPerInstance"]! == 80) && afterShape.All(value => (double)value!["bytesPerInstance"]! == 80);
    passed &= beforeShape[0]!["declaredFields"]!.AsArray().Count == 8 && afterShape[0]!["declaredFields"]!.AsArray().Count == 8;
    passed &= afterShape.Skip(1).All(value => value!["declaredFields"]!.AsArray().Count == 0);
    Console.WriteLine(JsonSerializer.Serialize(new { passed, rows, beforeShape, afterShape, scope = "Frozen actual actor allocation/shape controls. Paired timing is diagnostic on a shared host; inspect environment receipts, ranges and concurrent work before claiming an improvement/regression. Private completion InitOnly and declaration order intentionally change; identical private metadata is not claimed." }, new JsonSerializerOptions { WriteIndented = true }));
    return passed ? 0 : 1;
}

throw new ArgumentException("Use metadata <jsonl> or costs <before-directory> <after-directory>.");

static Trial[] ReadTrials(string directory, string scenario) => Enumerable.Range(1, 7).Select(index =>
{
    var row = JsonNode.Parse(File.ReadAllText(Path.Combine(directory, scenario + "-" + index + ".json")))!;
    return new Trial((double)row["bytesPerOperation"]!, (double)row["elapsedTicks"]! / (double)row["frequency"]! * 1_000_000_000D / (double)row["iterations"]!);
}).ToArray();

static double Median(IEnumerable<double> values)
{
    var ordered = values.Order().ToArray();
    return ordered[ordered.Length / 2];
}

internal readonly record struct Trial(double Bytes, double Nanoseconds);
