using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

// Separate entry points: controls IDS FRESH_EXTERNAL_RECEIPT; recompare EXPECTED ACTUAL IDS FRESH_EXTERNAL_RECEIPT.
if (args.Length < 1 || (args[0] == "controls" ? args.Length != 3 : args[0] != "recompare" || args.Length != 5))
    throw new ArgumentException("controls IDS FRESH_EXTERNAL_RECEIPT | recompare EXPECTED ACTUAL IDS FRESH_EXTERNAL_RECEIPT");
string output = Path.GetFullPath(args[^1]);
static string SourceFile([System.Runtime.CompilerServices.CallerFilePath] string file = "") => file;
string sourceRoot = Path.GetDirectoryName(SourceFile())!;
void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
string Hash(string file) { using var stream = File.OpenRead(file); return Convert.ToHexStringLower(SHA256.HashData(stream)); }
Require(!File.Exists(output), "Receipt must be fresh.");
Require(!output.StartsWith(sourceRoot + Path.DirectorySeparatorChar, StringComparison.Ordinal), "Receipt must be external to the source draft.");
string idsPath = Path.GetFullPath(args[^2]);
string idsHash = Hash(idsPath);
Require(idsHash == "081542b6827a551851faa28fdddba7c08dc5623c789e5242b5248f3d1ba920d5", "Frozen V574 ordered IDs pin mismatch.");
string[] ids = JsonSerializer.Deserialize<string[]>(File.ReadAllText(idsPath))!;
Require(ids.Length == Frozen.RowCount && ids.Distinct(StringComparer.Ordinal).Count() == Frozen.RowCount, "Frozen ordered IDs count/uniqueness mismatch.");
object receipt;
bool pass;
if (args[0] == "recompare")
{
    string expectedHash = Hash(args[1]), actualHash = Hash(args[2]);
    Require(expectedHash == "0e3b43dce83b6ed5abb237bfe822f17276e93d76ca71415e2b94efe27c431792", "Original decoded genuine pin mismatch.");
    Require(actualHash == "a605a541ff68553677dc36aa87af142b7fb96cc1841131c8c7788963ddcb159e", "Actual V579 decoded pin mismatch.");
    var result = Projection.Evaluate(args[1], args[2], idsPath);
    Require(Hash(args[1]) == expectedHash && Hash(args[2]) == actualHash && Hash(idsPath) == idsHash, "Input changed during comparison.");
    pass = result.pass;
    receipt = new { mode = "proposed-projection-offline-recompare", pass, expectedHash, actualHash, idsHash, result, liveHarnessExecuted = false };
}
else
{
    string temp = Path.Combine(Path.GetTempPath(), "rpf-v592-controls-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(temp);
    var cases = new List<object>();
    int failed = 0;
    try
    {
        JsonObject Diagnostic(JsonNode? value) => new() { ["type"] = "System.ArgumentOutOfRangeException", ["message"] = "invalid", ["hresult"] = -2146233086, ["parameter"] = "value", ["actualValue"] = value?.DeepClone(), ["stack"] = "expected", ["inner"] = null, ["loaderExceptions"] = null, ["aggregateExceptions"] = null };
        void Rows(string file, JsonNode diagnostic)
        {
            using var stream = File.Create(file);
            using var writer = new Utf8JsonWriter(stream);
            writer.WriteStartArray();
            for (int i = 0; i < Frozen.RowCount; i++)
            {
                var row = new JsonObject { ["id"] = ids[i], ["observation"] = new JsonObject { ["error"] = null, ["value"] = i == 0 ? diagnostic.DeepClone() : JsonValue.Create("boring") } };
                row.WriteTo(writer);
            }
            writer.WriteEndArray();
        }
        void Check(string name, JsonNode left, JsonNode right, bool wantPass, int stacks, params string[] paths)
        {
            string e = Path.Combine(temp, "expected.json"), a = Path.Combine(temp, "actual.json");
            Rows(e, left); Rows(a, right);
            var result = Projection.Evaluate(e, a, idsPath);
            var actualPaths = result.differences.Select(d => d.path).Order(StringComparer.Ordinal).ToArray();
            var expectedPaths = paths.Select(p => "/0/observation/value" + p).Order(StringComparer.Ordinal).ToArray();
            bool ok = result.pass == wantPass && result.countProof && result.rows == Frozen.RowCount && result.returns == Frozen.ReturnCount && result.throws == Frozen.ThrowCount && result.diagnosticStacksIgnored == stacks && result.differenceCount == paths.Length && actualPaths.SequenceEqual(expectedPaths);
            if (!ok) failed++;
            cases.Add(new { name, pass = ok, wantPass, expectedPaths, result });
        }
        string[] variants = ["null", "{\"type\":\"System.String\",\"value\":\"x\"}", "{\"type\":\"System.Single\",\"value\":\"1\",\"bits\":\"3f800000\"}", "{\"type\":\"Custom\",\"text\":null}", "{\"type\":\"System.Single\",\"text\":\"1\",\"bits\":\"3f800000\",\"classification\":\"Finite\"}", "{\"type\":\"System.Double\",\"text\":\"1\",\"bits\":\"3ff0000000000000\"}", "{\"type\":\"System.Int64\",\"value\":\"1\",\"bits\":\"0000000000000001\",\"milliseconds\":{\"type\":\"System.Double\",\"text\":\"0.0001\",\"bits\":\"3f1a36e2eb1c432d\"}}"];
        for (int i = 0; i < variants.Length; i++)
        {
            var left = Diagnostic(JsonNode.Parse(variants[i])); var right = (JsonObject)left.DeepClone(); right["stack"] = "actual";
            Check("variant-stack-" + i, left, right, true, 1);
            foreach (string field in left.Select(p => p.Key).Where(k => k != "stack"))
            {
                var mutation = (JsonObject)right.DeepClone();
                mutation[field] = field switch { "hresult" => JsonValue.Create(-1), "actualValue" => left[field] is null ? JsonNode.Parse("{\"type\":\"Custom\",\"value\":\"changed\"}") : null, "inner" => Diagnostic(null), "loaderExceptions" or "aggregateExceptions" => new JsonArray(Diagnostic(null)), _ => JsonValue.Create("changed") };
                // Shape-valid added children produce one scalar-vs-container difference.
                Check("variant-" + i + "-retain-" + field, left, mutation, false, 1, "/" + field);
            }
            if (left["actualValue"] is JsonObject av)
            {
                foreach (string field in av.Select(p => p.Key))
                {
                    var mutation = (JsonObject)right.DeepClone(); var target = (JsonObject)mutation["actualValue"]!;
                    if (field == "milliseconds") { ((JsonObject)target[field]!)["text"] = "changed"; Check("timestamp-ms", left, mutation, false, 1, "/actualValue/milliseconds/text"); }
                    else { target[field] = field == "bits" ? new string('a', target[field]!.GetValue<string>().Length) : field == "classification" ? "NaN" : "changed"; bool invalid = field == "type" && av.ContainsKey("bits"); Check("variant-" + i + "-actual-" + field, left, mutation, false, invalid ? 0 : 1, invalid ? ["/actualValue/" + field, "/stack"] : ["/actualValue/" + field]); }
                }
            }
        }
        foreach (string field in new[] { "inner", "loaderExceptions", "aggregateExceptions" })
        {
            var left = Diagnostic(null); var child = Diagnostic(JsonNode.Parse(variants[4]));
            left[field] = field == "inner" ? child : new JsonArray(child);
            var right = (JsonObject)left.DeepClone(); right["stack"] = "actual";
            var rc = field == "inner" ? (JsonObject)right[field]! : (JsonObject)right[field]![0]!;
            rc["stack"] = "child-actual";
            Check("nested-stack-" + field, left, right, true, 2);
            rc["message"] = "changed";
            Check("nested-retain-" + field, left, right, false, 2, "/" + field + (field == "inner" ? "" : "/0") + "/message");
        }
        foreach (string malformed in new[] { "extra-key", "missing-key", "bad-hresult", "bad-actual", "bad-inner", "bad-loader", "bad-aggregate" })
        {
            var left = Diagnostic(null);
            switch (malformed)
            {
                case "extra-key": left["extra"] = true; break;
                case "missing-key": left.Remove("parameter"); break;
                case "bad-hresult": left["hresult"] = "bad"; break;
                case "bad-actual": left["actualValue"] = JsonNode.Parse("{\"type\":\"System.Single\",\"text\":\"1\",\"bits\":\"BAD\",\"classification\":\"Finite\"}"); break;
                case "bad-inner": left["inner"] = new JsonObject(); break;
                case "bad-loader": left["loaderExceptions"] = new JsonArray(1); break;
                case "bad-aggregate": left["aggregateExceptions"] = new JsonArray((JsonNode?)null); break;
            }
            var right = (JsonObject)left.DeepClone(); right["stack"] = "actual";
            Check("malformed-stack-" + malformed, left, right, false, 0, "/stack");
        }
        Check("arbitrary-stack", JsonNode.Parse("{\"stack\":\"expected\"}")!, JsonNode.Parse("{\"stack\":\"actual\"}")!, false, 0, "/stack");
        Require(Hash(idsPath) == idsHash, "Ordered IDs changed during controls.");
        pass = failed == 0;
        receipt = new { mode = "proposed-projection-offline-controls", pass, idsHash, rowCount = Frozen.RowCount, returns = Frozen.ReturnCount, throws = Frozen.ThrowCount, controlCount = cases.Count, failed, cases, liveHarnessExecuted = false };
    }
    finally { Directory.Delete(temp, true); }
}
File.WriteAllText(output, JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine(JsonSerializer.Serialize(new { pass, output, receiptHash = Hash(output) }));
return pass ? 0 : 1;
