using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json;

internal static class ThirdProjection
{
    internal sealed record Difference(string path, JsonNode? expected, JsonNode? actual);
    internal sealed record Result(bool pass, bool countProof, int rows, int returns, int throws, int diagnosticStacksIgnored, long differenceCount, Difference[] differences);

    internal static Result Evaluate(string expected, string actual, string ids)
    {
        var ordered = JsonSerializer.Deserialize<string[]>(File.ReadAllText(ids))!;
        var expectedIds = new List<string>(); var actualIds = new List<string>();
        int returns = 0, expectedReturns = 0, rowCount = 0;
        using var expectedRows = Rows(expected).GetEnumerator();
        using var actualRows = Rows(actual).GetEnumerator();
        var differences = new List<Difference>(); int stacks = 0; long differenceCount = 0;
        void AddDifference(Difference difference) { differenceCount++; if (differences.Count < 256) differences.Add(difference); }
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
        static string? Scalar(JsonNode? node) => node is JsonValue value && value.TryGetValue<JsonElement>(out var element) ? element.GetRawText() : node?.ToJsonString();
        void Compare(JsonNode? left, JsonNode? right, string path)
        {
            if (left is JsonObject lo && right is JsonObject ro)
            {
                bool diagnostic = Diagnostic(lo) && Diagnostic(ro);
                foreach (string name in lo.Select(p => p.Key).Union(ro.Select(p => p.Key), StringComparer.Ordinal).Order(StringComparer.Ordinal))
                {
                    string next = path + "/" + name.Replace("~", "~0", StringComparison.Ordinal).Replace("/", "~1", StringComparison.Ordinal);
                    bool le = lo.TryGetPropertyValue(name, out var lv), re = ro.TryGetPropertyValue(name, out var rv);
                    if (!le || !re) AddDifference(new(next + (le ? " [missing actual]" : " [missing expected]"), lv?.DeepClone(), rv?.DeepClone()));
                    else if (diagnostic && name == "stack") stacks++;
                    else Compare(lv, rv, next);
                }
            }
            else if (left is JsonArray la && right is JsonArray ra)
            {
                for (int i = 0; i < Math.Max(la.Count, ra.Count); i++)
                {
                    string next = path + "/" + i.ToString(CultureInfo.InvariantCulture);
                    if (i >= la.Count || i >= ra.Count) AddDifference(new(next, i < la.Count ? la[i]?.DeepClone() : null, i < ra.Count ? ra[i]?.DeepClone() : null));
                    else Compare(la[i], ra[i], next);
                }
            }
            else if (!string.Equals(Scalar(left), Scalar(right), StringComparison.Ordinal)) AddDifference(new(path, left?.DeepClone(), right?.DeepClone()));
        }
        while (true)
        {
            bool hasExpected = expectedRows.MoveNext(), hasActual = actualRows.MoveNext();
            if (!hasExpected && !hasActual) break;
            JsonNode? e = hasExpected ? expectedRows.Current : null, a = hasActual ? actualRows.Current : null;
            if (hasExpected) { expectedIds.Add(e!["id"]!.GetValue<string>()); if (e["error"] is null) expectedReturns++; }
            if (hasActual) { actualIds.Add(a!["id"]!.GetValue<string>()); if (a["error"] is null) returns++; }
            Compare(e, a, "/" + rowCount.ToString(CultureInfo.InvariantCulture)); rowCount++;
        }
        int throws = actualIds.Count - returns;
        bool counts = expectedIds.Count == ThirdFrozen.RowCount && actualIds.Count == ThirdFrozen.RowCount
            && returns == ThirdFrozen.ReturnCount && throws == ThirdFrozen.ThrowCount && expectedReturns == ThirdFrozen.ReturnCount
            && ordered.Length == ThirdFrozen.RowCount && ordered.Distinct(StringComparer.Ordinal).Count() == ordered.Length
            && ordered.SequenceEqual(expectedIds) && ordered.SequenceEqual(actualIds);
        return new(counts && differenceCount == 0, counts, actualIds.Count, returns, throws, stacks, differenceCount, differences.ToArray());
    }

    private static IEnumerable<JsonNode?> Rows(string file)
    {
        using var stream = File.OpenRead(file);
        var iterator = JsonSerializer.DeserializeAsyncEnumerable<JsonNode>(stream).GetAsyncEnumerator();
        try { while (iterator.MoveNextAsync().AsTask().GetAwaiter().GetResult()) yield return iterator.Current; }
        finally { iterator.DisposeAsync().AsTask().GetAwaiter().GetResult(); }
    }
}
