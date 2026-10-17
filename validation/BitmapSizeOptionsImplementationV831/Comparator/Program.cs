using System.Text.Json;
using System.Text.Json.Nodes;
using System.Security.Cryptography;
using System.Text;

try
{
if (args.Length == 2 && args[0] == "controls")
{
    var baseline = File.ReadAllText(args[1]);
    Compare(baseline, baseline);
    var reordered = JsonNode.Parse(baseline)!.AsObject();
    var reversed = new JsonObject(reordered.Reverse().Select(p => KeyValuePair.Create(p.Key, p.Value?.DeepClone())));
    Compare(baseline, reversed.ToJsonString());
    var mutations = new Dictionary<string, Action<JsonObject>>
    {
        ["state"] = root => root["rows"]![0]!["first"]!["preservesAspectRatio"] = false,
        ["param"] = root => Error(root)["paramName"] = "wrong",
        ["message"] = root => Error(root)["message"] = "wrong",
        ["actualValue"] = root => Error(root)["actualValue"] = 0,
        ["culture"] = root => root["rows"]![0]!["culture"] = "xx",
        ["missing-field"] = root => Error(root).Remove("innerType"),
        ["extra-field"] = root => Error(root)["extra"] = null,
        ["row-order"] = root => { var rows = root["rows"]!.AsArray(); var first = rows[0]!.DeepClone(); rows.RemoveAt(0); rows.Add(first); },
        ["missing-row"] = root => { root["rows"]!.AsArray().RemoveAt(0); root["rowCount"] = 303; },
        ["extra-row"] = root => { root["rows"]!.AsArray().Add(root["rows"]![0]!.DeepClone()); root["rowCount"] = 305; },
        ["count"] = root => root["rowCount"] = 0,
    };
    foreach (var (name, mutate) in mutations)
    {
        var changed = JsonNode.Parse(baseline)!.AsObject(); mutate(changed);
        Reject(name, () => Compare(baseline, changed.ToJsonString()));
    }
    var compact = JsonNode.Parse(baseline)!.ToJsonString();
    var duplicate = compact.Insert(1, "\"rowCount\":304,");
    if (duplicate == compact) throw new InvalidOperationException("Duplicate control did not mutate input");
    Reject("duplicate-key", () => Compare(baseline, duplicate));
    var collision = JsonNode.Parse(baseline)!.AsObject(); collision["RowCount"] = 304;
    Reject("case-collision", () => Compare(baseline, collision.ToJsonString()));
    var platform = JsonNode.Parse(baseline)!.AsObject();
    var core = platform["rows"]!.AsArray().Select(n => n!["error"]).OfType<JsonObject>()
        .First(e => (string?)e["source"] == "System.Private.CoreLib" && (string?)e["type"] == "System.ArgumentOutOfRangeException");
    core["message"] = "control\r\nmessage";
    var platformLeft = platform.ToJsonString();
    core["message"] = "control\nmessage";
    var platformRight = platform.ToJsonString();
    Reject("strict-CoreLib-newline", () => Compare(platformLeft, platformRight));
    Compare(platformLeft, platformRight, true);
    foreach (var field in new[] { "message", "actualValue", "paramName", "source", "type" })
    {
        var changed = JsonNode.Parse(platformRight)!.AsObject();
        var error = changed["rows"]!.AsArray().Select(n => n!["error"]).OfType<JsonObject>()
            .First(e => (string?)e["message"] == "control\nmessage");
        error[field] = field == "actualValue" ? JsonValue.Create(987654321) : JsonValue.Create("wrong");
        Reject("platform-" + field, () => Compare(platformLeft, changed.ToJsonString(), true));
    }
    var rotation = JsonNode.Parse(baseline)!.AsObject();
    var rotationError = rotation["rows"]!.AsArray().Select(n => n!["error"]).OfType<JsonObject>()
        .First(e => (string?)e["source"] != "System.Private.CoreLib");
    rotationError["message"] = "rotation\r\nmessage";
    var rotationLeft = rotation.ToJsonString(); rotationError["message"] = "rotation\nmessage";
    Reject("platform-rotation-newline", () => Compare(rotationLeft, rotation.ToJsonString(), true));
    Console.WriteLine("Positive property-order control and all negative controls passed.");
    return;
}
if (args.Length is < 2 or > 4) throw new ArgumentException("Comparator expected.json actual.json [host] [--platform-corelib-crlf] | controls expected-run.json");
var options = args.Skip(2).ToArray();
if (options.Any(o => o != "host" && o != "--platform-corelib-crlf") || options.Distinct().Count() != options.Length) throw new ArgumentException("Unknown or repeated input mode");
var platformMode = options.Contains("--platform-corelib-crlf");
var actual = File.ReadAllText(args[1]);
if (options.Contains("host"))
{
    using var host = Parse(actual);
    var value = host.RootElement;
    if (!value.GetProperty("availabilityEstablished").GetBoolean() || value.GetProperty("unexpectedProductDependency").GetBoolean())
        throw new InvalidDataException("Host availability/dependency check failed.");
    // V552 host stores the caller's JSON result as a string; unwrap exactly once.
    actual = value.GetProperty("result").GetString() ?? throw new InvalidDataException("Missing result string");
}
Console.WriteLine("Raw expected path=" + Path.GetFullPath(args[0]) + " sha256=" + Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(args[0]))));
Console.WriteLine("Raw actual path=" + Path.GetFullPath(args[1]) + " sha256=" + Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(args[1]))));
Compare(File.ReadAllText(args[0]), actual, platformMode);
Console.WriteLine(platformMode ? "Platform projection comparison passed (CoreLib ArgumentOutOfRangeException message CRLF-to-LF only); this is not raw exact parity." : "Exact structured comparison passed.");
}
catch (Exception exception)
{
    Console.Error.WriteLine(JsonSerializer.Serialize(new
    {
        status = "rejected",
        type = exception.GetType().FullName,
        message = exception.Message,
    }));
    Environment.ExitCode = 1;
}

static JsonObject Error(JsonObject root) => root["rows"]!.AsArray().Select(n => n!["error"]).First(n => n is JsonObject)!.AsObject();
static void Reject(string name, Action compare)
{
    try { compare(); }
    catch (InvalidDataException) { Console.WriteLine("Rejected " + name); return; }
    throw new InvalidOperationException("Negative control unexpectedly accepted: " + name);
}
static JsonDocument Parse(string json)
{
    var doc = JsonDocument.Parse(json);
    Unique(doc.RootElement);
    return doc;
}
static void Unique(JsonElement element)
{
    if (element.ValueKind == JsonValueKind.Object)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var p in element.EnumerateObject())
        {
            if (!names.Add(p.Name)) throw new InvalidDataException("Duplicate property: " + p.Name);
            Unique(p.Value);
        }
    }
    else if (element.ValueKind == JsonValueKind.Array) foreach (var item in element.EnumerateArray()) Unique(item);
}
static void Keys(JsonElement element, params string[] names)
{
    if (element.ValueKind != JsonValueKind.Object || !element.EnumerateObject().Select(p => p.Name).ToHashSet(StringComparer.Ordinal).SetEquals(names))
        throw new InvalidDataException("Invalid object schema: " + element.GetRawText());
}
static void State(JsonElement state)
{
    Keys(state, "preservesAspectRatio", "pixelWidth", "pixelHeight", "rotation");
    _ = state.GetProperty("preservesAspectRatio").GetBoolean();
    foreach (var name in new[] { "pixelWidth", "pixelHeight", "rotation" }) _ = state.GetProperty(name).GetInt32();
}
static void Schema(JsonElement root)
{
    var availability = root.ValueKind == JsonValueKind.Array;
    if (!availability) Keys(root, "rowCount", "rows");
    var rows = availability ? root : root.GetProperty("rows");
    if (rows.ValueKind != JsonValueKind.Array || rows.GetArrayLength() != (availability ? 5 : 304)) throw new InvalidDataException("Unexpected row count");
    if (!availability && root.GetProperty("rowCount").GetInt32() != rows.GetArrayLength()) throw new InvalidDataException("Declared count mismatch");
    var ids = new HashSet<string>(StringComparer.Ordinal);
    foreach (var row in rows.EnumerateArray())
    {
        var culture = row.GetProperty("culture").GetString() ?? throw new InvalidDataException("Null culture");
        var id = row.GetProperty("id").GetString() ?? throw new InvalidDataException("Null id");
        if (!ids.Add(culture + "\0" + id)) throw new InvalidDataException("Duplicate row identity");
        if (id == "empty-vs-rotate0")
        {
            Keys(row, "culture", "id", "sameReference", "empty", "zero"); State(row.GetProperty("empty")); State(row.GetProperty("zero"));
        }
        else if (row.GetProperty("error").ValueKind == JsonValueKind.Null)
        {
            Keys(row, "culture", "id", "first", "second", "sameReference", "error"); State(row.GetProperty("first")); State(row.GetProperty("second"));
        }
        else
        {
            Keys(row, "culture", "id", "error");
            var error = row.GetProperty("error");
            Keys(error, "type", "message", "hresult", "paramName", "actualValue", "actualValueType", "source", "helpLink", "innerType");
            _ = error.GetProperty("hresult").GetInt32();
            foreach (var name in new[] { "type", "message", "paramName", "actualValueType", "source", "helpLink", "innerType" })
                if (error.GetProperty(name).ValueKind is not (JsonValueKind.String or JsonValueKind.Null)) throw new InvalidDataException("Invalid error field type");
            if (error.GetProperty("actualValue").ValueKind != JsonValueKind.Null) _ = error.GetProperty("actualValue").GetInt32();
            continue;
        }
        _ = row.GetProperty("sameReference").GetBoolean();
    }
}
static void Compare(string left, string right, bool platform = false)
{
    using var expected = Parse(left); using var actual = Parse(right);
    Schema(expected.RootElement); Schema(actual.RootElement);
    Equal(expected.RootElement, actual.RootElement, "$", platform);
}
static void Equal(JsonElement expected, JsonElement actual, string path, bool platform)
{
    if (expected.ValueKind != actual.ValueKind) throw new InvalidDataException(path + ": type differs");
    if (expected.ValueKind == JsonValueKind.Object)
    {
        var a = actual.EnumerateObject().ToDictionary(p => p.Name, p => p.Value, StringComparer.Ordinal);
        if (a.Count != expected.EnumerateObject().Count()) throw new InvalidDataException(path + ": fields differ");
        // Compare the nine error fields before any state fields.
        var fields = expected.EnumerateObject().OrderBy(p => p.Name == "error" ? 0 : 1);
        foreach (var p in fields)
        {
            if (!a.TryGetValue(p.Name, out var v)) throw new InvalidDataException(path + ": missing " + p.Name);
            if (platform && path.EndsWith(".error", StringComparison.Ordinal) && p.Name == "message"
                && CoreLibRange(expected) && CoreLibRange(actual)
                && p.Value.ValueKind == JsonValueKind.String && v.ValueKind == JsonValueKind.String
                && p.Value.GetString()!.Replace("\r\n", "\n", StringComparison.Ordinal) == v.GetString()!.Replace("\r\n", "\n", StringComparison.Ordinal))
            {
                if (!JsonElement.DeepEquals(p.Value, v)) Console.WriteLine("Raw string difference " + path + ".message expected=" + p.Value.GetRawText() + " actual=" + v.GetRawText()
                    + " expectedUtf8Sha256=" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(p.Value.GetString()!)))
                    + " actualUtf8Sha256=" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(v.GetString()!))));
                continue;
            }
            Equal(p.Value, v, path + "." + p.Name, platform);
        }
    }
    else if (expected.ValueKind == JsonValueKind.Array)
    {
        if (expected.GetArrayLength() != actual.GetArrayLength()) throw new InvalidDataException(path + ": count differs");
        for (var i = 0; i < expected.GetArrayLength(); i++) Equal(expected[i], actual[i], path + "[" + i + "]", platform);
    }
    else if (!JsonElement.DeepEquals(expected, actual))
        throw new InvalidDataException(path + ": expected " + expected.GetRawText() + " actual " + actual.GetRawText());
}
static bool CoreLibRange(JsonElement error) => error.GetProperty("source").GetString() == "System.Private.CoreLib"
    && error.GetProperty("type").GetString() == "System.ArgumentOutOfRangeException";
