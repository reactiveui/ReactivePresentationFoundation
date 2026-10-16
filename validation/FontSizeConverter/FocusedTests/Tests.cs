using System.Text.Json.Nodes;

public sealed class FontSizeConverterTests
{
    [Test]
    public void PublicMatrixMatchesGenuineFramework()
    {
        var actor = Environment.GetEnvironmentVariable("FONT_SIZE_ACTOR") ?? throw new InvalidOperationException("FONT_SIZE_ACTOR must select the actual PresentationFramework.dll.");
        var oracle = Environment.GetEnvironmentVariable("FONT_SIZE_ORACLE") ?? throw new InvalidOperationException("FONT_SIZE_ORACLE must select the genuine public matrix.");
        var observation = FontSizePublicMatrix.Run(actor);
        var expected = JsonNode.Parse(File.ReadAllText(oracle))!["rows"]!.AsArray();
        var actual = JsonNode.Parse(observation)!["rows"]!.AsArray();
        if (actual.Count != expected.Count) throw new InvalidOperationException($"Matrix row count {actual.Count} != {expected.Count}.");
        var failures = new List<string>();
        for (var i = 0; i < expected.Count; i++) if (!JsonNode.DeepEquals(expected[i], actual[i])) failures.Add($"{expected[i]!["id"]}: expected {expected[i]}, actual {actual[i]}");
        if (failures.Count != 0) throw new InvalidOperationException(string.Join(Environment.NewLine, failures));
        var output = Environment.GetEnvironmentVariable("FONT_SIZE_OBSERVATION");
        if (output is not null) File.WriteAllText(output, observation);
    }
}
