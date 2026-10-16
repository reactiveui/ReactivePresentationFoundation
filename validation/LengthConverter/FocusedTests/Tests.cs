using System.Text.Json.Nodes;

public sealed class LengthConverterTests
{
    [Test]
    public void PublicMatrixMatchesGenuineFramework()
    {
        var actor = Environment.GetEnvironmentVariable("LENGTH_ACTOR") ?? throw new InvalidOperationException("LENGTH_ACTOR must select the actual PresentationFramework.dll.");
        var oracle = Environment.GetEnvironmentVariable("LENGTH_ORACLE") ?? throw new InvalidOperationException("LENGTH_ORACLE must select the genuine public matrix.");
        var observation = LengthPublicMatrix.Run(actor);
        var expected = JsonNode.Parse(File.ReadAllText(oracle))!["rows"]!.AsArray();
        var actual = JsonNode.Parse(observation)!["rows"]!.AsArray();
        if (expected.Count != 5645) throw new InvalidOperationException($"Frozen genuine matrix must contain 5,645 rows, found {expected.Count}.");
        if (expected.Select(x => x!["id"]!.GetValue<string>()).Distinct(StringComparer.Ordinal).Count() != expected.Count) throw new InvalidOperationException("Genuine matrix identifiers must be unique.");
        if (actual.Count != expected.Count) throw new InvalidOperationException($"Matrix row count {actual.Count} != {expected.Count}.");
        var failures = new List<string>();
        for (var i = 0; i < expected.Count; i++) if (!JsonNode.DeepEquals(expected[i], actual[i])) failures.Add($"{expected[i]!["id"]}: expected {expected[i]}, actual {actual[i]}");
        if (failures.Count != 0) throw new InvalidOperationException(string.Join(Environment.NewLine, failures));
        var output = Environment.GetEnvironmentVariable("LENGTH_OBSERVATION");
        if (output is not null) File.WriteAllText(output, observation);
    }
}
