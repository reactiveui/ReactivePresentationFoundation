using System.Text.Json.Nodes;
public sealed class FigureLengthContracts
{
    [Test]
    public void CanonicalReferenceConsumerMatchesGenuinePublicOracle()
    {
        var actor = Environment.GetEnvironmentVariable("FIGURE_LENGTH_ACTOR") ?? throw new InvalidOperationException("Select the verified actual producer actor.");
        var caller = Environment.GetEnvironmentVariable("FIGURE_LENGTH_CALLER") ?? throw new InvalidOperationException("Select the unchanged reference-compiled consumer.");
        var oracle = Environment.GetEnvironmentVariable("FIGURE_LENGTH_ORACLE") ?? throw new InvalidOperationException("Select the genuine public oracle.");
        var observation = FigureLengthActor.Run(actor,caller);
        var expected = JsonNode.Parse(File.ReadAllText(oracle))!["rows"]!.AsArray();
        var actual = JsonNode.Parse(observation)!["rows"]!.AsArray();
        if (expected.Count != actual.Count) throw new InvalidOperationException("Public oracle row count differs.");
        var failures = new List<string>();
        for (var i = 0; i < expected.Count; i++)
            if (!JsonNode.DeepEquals(expected[i],actual[i])) failures.Add($"{expected[i]!["id"]}: expected {expected[i]}, actual {actual[i]}");
        if (failures.Count > 0) throw new InvalidOperationException(string.Join(Environment.NewLine,failures));
        var record = Environment.GetEnvironmentVariable("FIGURE_LENGTH_OBSERVATION");
        if (record is not null) File.WriteAllText(record,observation);
    }
}
