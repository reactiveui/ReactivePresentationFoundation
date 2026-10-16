using System.Text.Json.Nodes;

public sealed class PointConversionTests
{
    [Test]
    public void CanonicalTypedPublicCallsMatchGenuineManagedWindowsBase()
    {
        var actor = Environment.GetEnvironmentVariable("POINT_ACTOR")!;
        var caller = Environment.GetEnvironmentVariable("POINT_CALLER")!;
        var observed = ActorCalls.Run(actor, caller);
        var output = Environment.GetEnvironmentVariable("POINT_OBSERVATION")!;
        File.WriteAllText(output, observed);
        var expected = JsonNode.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("POINT_ORACLE")!))!["rows"]!.AsArray();
        var actual = JsonNode.Parse(observed)!["rows"]!.AsArray();
        if (!JsonNode.DeepEquals(expected, actual))
        {
            var expectedRows = expected.ToDictionary(row => row!["id"]!.GetValue<string>());
            var actualRows = actual.ToDictionary(row => row!["id"]!.GetValue<string>());
            var failures = expectedRows.Keys.Union(actualRows.Keys).Where(id => !JsonNode.DeepEquals(expectedRows.GetValueOrDefault(id), actualRows.GetValueOrDefault(id))).Select(id => id + "\nexpected: " + expectedRows.GetValueOrDefault(id)?.ToJsonString() + "\nactual: " + actualRows.GetValueOrDefault(id)?.ToJsonString());
            throw new InvalidOperationException(string.Join(Environment.NewLine, failures));
        }
    }
}
