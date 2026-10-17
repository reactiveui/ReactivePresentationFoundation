using System.Text.Json.Nodes;
internal static class Projection
{
    internal sealed record Result(bool pass, bool countProof, int rows, int returns, int throws, object[] differences);
    internal static Result Evaluate(string expected, string actual, string ids)
    {
        var e = JsonNode.Parse(File.ReadAllText(expected))!.AsArray();
        var a = JsonNode.Parse(File.ReadAllText(actual))!.AsArray();
        var ordered = JsonNode.Parse(File.ReadAllText(ids))!.AsArray().Select(x => x!.GetValue<string>()).ToArray();
        string[] actualIds = a.Select(x => x!["id"]!.GetValue<string>()).ToArray();
        int returns = a.Count(x => x!["error"] is null), throws = a.Count - returns;
        bool counts = a.Count == 10784 && returns == 2743 && throws == 8041 && actualIds.Distinct(StringComparer.Ordinal).Count() == 10784 && ordered.SequenceEqual(actualIds) && ordered.SequenceEqual(e.Select(x => x!["id"]!.GetValue<string>()));
        var differences = new List<object>();
        for (int i = 0; i < Math.Min(e.Count, a.Count); i++)
        {
            var left=e[i]!.DeepClone(); var right=a[i]!.DeepClone();
            Strip(left["error"]); Strip(right["error"]);
            if (!JsonNode.DeepEquals(left,right)) differences.Add(new { index=i, expected=left, actual=right });
        }
        return new(counts && differences.Count == 0, counts, a.Count, returns, throws, differences.ToArray());
    }
    private static void Strip(JsonNode? node) { if(node is JsonObject value) { value.Remove("stack"); Strip(value["inner"]); } }
}
