using System.Text.Json.Nodes;

public sealed class GridLengthConverterTests
{
    [Test]
    public void PublicMatrixMatchesGenuineManagedFramework()
    {
        var actor = Environment.GetEnvironmentVariable("GRID_LENGTH_ACTOR") ?? throw new InvalidOperationException("GRID_LENGTH_ACTOR must select a verified actual PresentationFramework.dll.");
        var expectedPath = Environment.GetEnvironmentVariable("GRID_LENGTH_ORACLE") ?? throw new InvalidOperationException("GRID_LENGTH_ORACLE must select the public genuine matrix.");
        var observation = GridLengthPublicMatrix.Run(actor);
        var expected = JsonNode.Parse(File.ReadAllText(expectedPath))!["rows"]!.AsArray();
        var actual = JsonNode.Parse(observation)!["rows"]!.AsArray();
        if (actual.Count != expected.Count) throw new InvalidOperationException($"Matrix row count {actual.Count} != {expected.Count}.");
        var failures = new List<string>();
        for (var i = 0; i < expected.Count; i++)
        {
            if (!JsonNode.DeepEquals(expected[i], actual[i])) failures.Add($"{expected[i]!["id"]}: expected {expected[i]}, actual {actual[i]}");
        }

        if (failures.Count != 0) throw new InvalidOperationException(string.Join(Environment.NewLine, failures));
        var recordPath = Environment.GetEnvironmentVariable("GRID_LENGTH_OBSERVATION");
        if (recordPath is not null) File.WriteAllText(recordPath, observation);
    }
}
