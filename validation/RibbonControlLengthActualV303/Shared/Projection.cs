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
        int returns = a.Count(x => x!["observation"]!["error"] is null), throws = a.Count - returns;
        bool counts = a.Count == 8682 && e.Count == 8682 && returns == 7271 && throws == 1411
            && e.Count(x => x!["observation"]!["error"] is null) == 7271
            && ordered.Length == 8682 && ordered.Distinct(StringComparer.Ordinal).Count() == 8682
            && actualIds.Distinct(StringComparer.Ordinal).Count() == 8682 && ordered.SequenceEqual(actualIds)
            && ordered.SequenceEqual(e.Select(x => x!["id"]!.GetValue<string>()));
        var differences = new List<object>();
        for (int i = 0; i < Math.Max(e.Count, a.Count); i++)
        {
            var left = i < e.Count ? e[i]!.DeepClone() : null;
            var right = i < a.Count ? a[i]!.DeepClone() : null;
            Strip(left); Strip(right);
            if (!JsonNode.DeepEquals(left, right)) differences.Add(new { index = i, expected = left, actual = right });
        }
        return new(counts && differences.Count == 0, counts, a.Count, returns, throws, differences.ToArray());
    }
    private static readonly string[] DiagnosticFields = ["type", "message", "hresult", "parameter", "stack", "inner", "loaderExceptions", "aggregateExceptions"];
    private static void Strip(JsonNode? node)
    {
        if (node is JsonObject value)
        {
            // Only the exact typed Diagnostic shape emitted by the unchanged caller is normalized.
            // Walk the full result graph, including InstanceDescriptor invocation errors and inner arrays.
            bool diagnostic = value.Count == DiagnosticFields.Length && DiagnosticFields.All(value.ContainsKey)
                && value["type"] is JsonValue type && type.TryGetValue<string>(out _)
                && value["message"] is JsonValue message && message.TryGetValue<string>(out _)
                && value["hresult"] is JsonValue code && code.TryGetValue<int>(out _);
            if (diagnostic) value.Remove("stack");
            foreach (var property in value.ToArray()) Strip(property.Value);
        }
        else if (node is JsonArray array) foreach (var item in array) Strip(item);
    }
}
