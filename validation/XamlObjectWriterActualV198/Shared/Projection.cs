using System.IO.Compression;
using System.Text.Json.Nodes;

internal static class Projection
{
    internal static JsonNode Read(string path)
    {
        using var file = File.OpenRead(path);
        if (!path.EndsWith(".gz", StringComparison.Ordinal)) return JsonNode.Parse(file)!;
        using var zipped = new GZipStream(file, CompressionMode.Decompress);
        return JsonNode.Parse(zipped)!;
    }
    // Exact projection and schema rules from the pinned frozen Verifier.cs.
    static void Keys(JsonNode? n, string[] keys, string path, List<string> differences)
    {
        if (n is not JsonObject o || !o.Select(p => p.Key).Order().SequenceEqual(keys.Order())) differences.Add(path + ".SchemaKeys");
    }
    static void ErrorSchema(JsonNode? n, string path, List<string> d)
    {
        if (n is null) return;
        Keys(n, ["Type", "Message", "HResult", "ParamName", "ObjectName", "LineNumber", "LinePosition", "Raw", "Inner"], path, d);
        if (n is not JsonObject o) return;
        foreach (var k in new[] { "Type", "Message", "Raw" }) if (o[k] is not JsonValue v || !v.TryGetValue<string>(out _)) d.Add(path + "." + k + ".SchemaType");
        if (o["HResult"] is not JsonValue h || !h.TryGetValue<int>(out _)) d.Add(path + ".HResult.SchemaType");
        foreach (var k in new[] { "ParamName", "ObjectName" }) if (o[k] is not null && (o[k] is not JsonValue v || !v.TryGetValue<string>(out _))) d.Add(path + "." + k + ".SchemaType");
        foreach (var k in new[] { "LineNumber", "LinePosition" }) if (o[k] is not null && (o[k] is not JsonValue v || !v.TryGetValue<int>(out _))) d.Add(path + "." + k + ".SchemaType");
        ErrorSchema(o["Inner"], path + ".Inner", d);
    }
    static void Schema(JsonNode n, string path, List<string> d)
    {
        Keys(n, ["Format", "Culture", "UICulture", "RowCount", "Rows"], path, d);
        if (n["Format"]?.GetValue<string>() != "XamlObjectWriterParityV186.public-api.v1") d.Add(path + ".Format.Schema");
        if (n["Rows"] is not JsonArray rows) { d.Add(path + ".Rows.Schema"); return; }
        if (n["RowCount"]?.GetValue<int>() != rows.Count) d.Add(path + ".RowCount.Schema");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i]; var p = path + ".Rows[" + i + "]";
            Keys(r, ["Id", "Result", "Error", "Trace", "State"], p, d);
            if (r is not JsonObject o) continue;
            if (o["Id"] is not JsonValue id || !id.TryGetValue<string>(out var s) || !ids.Add(s)) d.Add(p + ".Id.Schema");
            if (o["Trace"] is not JsonArray trace || trace.Any(t => t is not JsonValue tv || !tv.TryGetValue<string>(out _))) d.Add(p + ".Trace.Schema");
            ErrorSchema(o["Error"], p + ".Error", d);
        }
    }
    static void Compare(JsonNode? e, JsonNode? a, string path, List<string> d, bool error = false)
    {
        if (e is JsonObject eo && a is JsonObject ao)
        {
            if (!eo.Select(p => p.Key).Order().SequenceEqual(ao.Select(p => p.Key).Order())) d.Add(path + ".Keys");
            foreach (var p in eo)
            {
                if (error && p.Key == "Raw") continue;
                Compare(p.Value, ao[p.Key], path + "." + p.Key, d, p.Key == "Error" || p.Key == "Inner");
            }
        }
        else if (e is JsonArray ea && a is JsonArray aa)
        {
            if (ea.Count != aa.Count) d.Add(path + ".Count");
            for (int i = 0; i < Math.Min(ea.Count, aa.Count); i++) Compare(ea[i], aa[i], path + "[" + i + "]", d);
        }
        else if (!JsonNode.DeepEquals(e, a)) d.Add(path);
    }
    internal static Result Evaluate(string expected, string actual, string idsFile)
    {
        var e = Read(expected); var a = Read(actual); var d = new List<string>();
        Schema(e, "Expected", d); Schema(a, "Actual", d); Compare(e, a, "$", d);
        string[] ids = Read(idsFile).AsArray().Select(n => n!.GetValue<string>()).ToArray();
        var expectedRows = e["Rows"]!.AsArray(); var actualRows = a["Rows"]!.AsArray();
        string[] actualIds = actualRows.Select(n => n?["Id"]?.GetValue<string>() ?? "").ToArray();
        bool countProof = ids.Length == 200 && ids.Distinct(StringComparer.Ordinal).Count() == 200 && expectedRows.Count == 200 && actualRows.Count == 200 && actualIds.Distinct(StringComparer.Ordinal).Count() == 200 && actualIds.SequenceEqual(ids, StringComparer.Ordinal);
        if (!countProof) d.Add("Exact200UniqueOrderedIds");
        int expectedFailures = expectedRows.Count(n => n?["Error"] is not null);
        int actualFailures = actualRows.Count(n => n?["Error"] is not null);
        if (expectedFailures != 90 || actualFailures != 90) d.Add("Exact110Success90ExpectedFailureProof");
        var failures = new List<object>();
        for (int i = 0; i < Math.Max(expectedRows.Count, actualRows.Count); i++)
        {
            JsonNode? er = i < expectedRows.Count ? expectedRows[i] : null, ar = i < actualRows.Count ? actualRows[i] : null;
            var differences = new List<string>(); Compare(er, ar, "$.Rows[" + i + "]", differences);
            if (differences.Count != 0) failures.Add(new { index = i, id = er?["Id"]?.GetValue<string>(), differences, expected = er, actual = ar });
        }
        return new(d.Count == 0, countProof, actualRows.Count, actualIds.Distinct(StringComparer.Ordinal).Count(), actualRows.Count - actualFailures, actualFailures, d.ToArray(), failures.ToArray());
    }
    internal sealed record Result(bool pass, bool countProof, int rowCount, int uniqueIds, int successfulOperations, int expectedApiFailures, string[] differences, object[] fullCaseFailures);
}
