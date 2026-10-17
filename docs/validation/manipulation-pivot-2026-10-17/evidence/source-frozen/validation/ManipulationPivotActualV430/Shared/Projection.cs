using System.Globalization;
using System.Text.Json.Nodes;

internal static class Projection
{
    internal sealed record Difference(string path, JsonNode? expected, JsonNode? actual);
    internal sealed record Result(bool pass, bool countProof, int rows, int returns, int throws, int diagnosticStacksIgnored, Difference[] differences);

    internal static Result Evaluate(string expected, string actual, string ids)
    {
        var e = JsonNode.Parse(File.ReadAllText(expected))!.AsArray();
        var a = JsonNode.Parse(File.ReadAllText(actual))!.AsArray();
        var ordered = JsonNode.Parse(File.ReadAllText(ids))!.AsArray().Select(x => x!.GetValue<string>()).ToArray();
        string[] Ids(JsonArray rows) => rows.Select(row => row!["id"]!.GetValue<string>()).ToArray();
        int Returns(JsonArray rows) => rows.Count(row => row!["observation"]!["error"] is null);
        int returns = Returns(a), throws = a.Count - returns;
        bool counts = Frozen.RowCount > 0 && a.Count == Frozen.RowCount && e.Count == Frozen.RowCount
            && returns == Frozen.ReturnCount && throws == Frozen.ThrowCount && Returns(e) == Frozen.ReturnCount
            && ordered.Length == Frozen.RowCount && ordered.Distinct(StringComparer.Ordinal).Count() == ordered.Length
            && ordered.SequenceEqual(Ids(e)) && ordered.SequenceEqual(Ids(a));
        var differences = new List<Difference>(); int stacks = 0;
        // Original exception stacks remain intact in both retained raw files. Only an exact
        // typed diagnostic's stack is non-behavioral; every other nested field is compared.
        string[] diagnosticFields = ["type", "message", "hresult", "parameter", "actualValue", "stack", "inner", "loaderExceptions", "aggregateExceptions"];
        bool Text(JsonNode? value) => value is JsonValue text && text.TryGetValue<string>(out _);
        bool NullableText(JsonNode? value) => value is null || Text(value);
        bool ActualValue(JsonNode? value)
        {
            if (value is null) return true;
            if (value is not JsonObject actual || !actual.ContainsKey("type") || !actual.ContainsKey("value") || !Text(actual["type"]) || !NullableText(actual["value"])) return false;
            if (actual["type"]!.GetValue<string>() != "System.Single") return actual.Count == 2;
            return actual.Count == 3 && Text(actual["value"]) && actual["bits"] is JsonValue bits && bits.TryGetValue<string>(out var hex)
                && hex is not null && hex.Length == 8 && hex.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');
        }
        bool DiagnosticArray(JsonNode? value, bool nullableElements) => value is null
            || value is JsonArray items && items.All(item => item is null ? nullableElements : item is JsonObject diagnostic && Diagnostic(diagnostic));
        bool Diagnostic(JsonObject value) => value.Count == diagnosticFields.Length && diagnosticFields.All(value.ContainsKey)
            && Text(value["type"]) && Text(value["message"])
            && value["hresult"] is JsonValue code && code.TryGetValue<int>(out _)
            && NullableText(value["parameter"]) && ActualValue(value["actualValue"]) && NullableText(value["stack"])
            && (value["inner"] is null || value["inner"] is JsonObject inner && Diagnostic(inner))
            && DiagnosticArray(value["loaderExceptions"], true) && DiagnosticArray(value["aggregateExceptions"], false);
        void Compare(JsonNode? left, JsonNode? right, string path)
        {
            if (left is JsonObject lo && right is JsonObject ro)
            {
                bool diagnostic = Diagnostic(lo) && Diagnostic(ro);
                foreach (string name in lo.Select(p => p.Key).Union(ro.Select(p => p.Key), StringComparer.Ordinal).Order(StringComparer.Ordinal))
                {
                    string next = path + "/" + name.Replace("~", "~0", StringComparison.Ordinal).Replace("/", "~1", StringComparison.Ordinal);
                    bool le = lo.TryGetPropertyValue(name, out var lv), re = ro.TryGetPropertyValue(name, out var rv);
                    if (!le || !re) differences.Add(new(next + (le ? " [missing actual]" : " [missing expected]"), lv?.DeepClone(), rv?.DeepClone()));
                    else if (diagnostic && name == "stack") stacks++;
                    else Compare(lv, rv, next);
                }
            }
            else if (left is JsonArray la && right is JsonArray ra)
            {
                for (int i = 0; i < Math.Max(la.Count, ra.Count); i++)
                {
                    string next = path + "/" + i.ToString(CultureInfo.InvariantCulture);
                    if (i >= la.Count || i >= ra.Count) differences.Add(new(next, i < la.Count ? la[i]?.DeepClone() : null, i < ra.Count ? ra[i]?.DeepClone() : null));
                    else Compare(la[i], ra[i], next);
                }
            }
            else if (!JsonNode.DeepEquals(left, right)) differences.Add(new(path, left?.DeepClone(), right?.DeepClone()));
        }
        Compare(e, a, "");
        return new(counts && differences.Count == 0, counts, a.Count, returns, throws, stacks, differences.ToArray());
    }
}
