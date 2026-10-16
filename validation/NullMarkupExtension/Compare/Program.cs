using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

if (args is ["self-test"])
{
    var baseline = JsonNode.Parse("""
      {"assembly":{"path":"old","sha256":"old","identity":"System.Xaml"},"context":"old","arrayAfter":null,"thread":1,
       "outcome":{"success":false,"error":{"type":"System.NotSupportedException","HResult":-1,"parameter":null,
        "Message":"diagnostic","originalProviderError":false,"inner":null}},"trace":[{"point":"derived-null"}]}
      """)!;
    var controls = new List<object>();
    Check("owner-transport-only", node => { node["assembly"]!["path"] = "new"; node["assembly"]!["sha256"] = "new"; node["context"] = "new"; }, true);
    Check("removed-unused-array-null", node => node.AsObject().Remove("arrayAfter"), true);
    Check("Message-changed", node => node["outcome"]!["error"]!["Message"] = "changed", false);
    Check("parameter-changed", node => node["outcome"]!["error"]!["parameter"] = "value", false);
    Check("error-type-changed", node => node["outcome"]!["error"]!["type"] = "System.ArgumentException", false);
    Check("original-error-changed", node => node["outcome"]!["error"]!["originalProviderError"] = true, false);
    Check("trace-changed", node => node["trace"]![0]!["point"] = "changed", false);
    Check("result-changed", node => node["outcome"] = new JsonObject { ["success"] = true, ["result"] = 47 }, false);
    Check("nonempty-array-state", node => node["arrayAfter"] = new JsonObject { ["Count"] = 1 }, false);
    Console.WriteLine(JsonSerializer.Serialize(new { passed = true, controls }));
    return 0;

    void Check(string name, Action<JsonNode> mutate, bool expected)
    {
        var changed = baseline.DeepClone();
        mutate(changed);
        var same = JsonNode.DeepEquals(Project(baseline, ""), Project(changed, ""));
        if (same != expected) throw new InvalidDataException("Sensitivity failed: " + name);
        controls.Add(new { name, same, expected });
    }
}

if (args is not [var originals, var actual, var runtime, var products, var output])
    throw new ArgumentException("ORIGINAL37_ROOT NEW11_CASES EXPECTED_RUNTIME CURRENT_PRODUCTS NEW_REPORT");
if (File.Exists(output)) throw new IOException("Output must be new.");
var cases = new[] { "identity", "provide-null", "provider-count", "provider-throws", "repeated", "virtual-slot",
    "descriptor-default", "descriptor-wrong", "descriptor-destination-null", "from-string", "to-string" };
var rows = new List<object>();
var all = true;
foreach (var name in cases)
{
    var originalFile = Path.Combine(originals, name == "identity" ? "identity003" : "queries003", "null-" + name + ".json");
    var directory = Path.Combine(actual, name);
    var stdout = Path.Combine(directory, "stdout.txt");
    var hostPath = Path.Combine(directory, "host", "observation.json");
    var expected = JsonNode.Parse(File.ReadAllText(originalFile))!["payload"]!;
    var observed = JsonNode.Parse(File.ReadLines(stdout).Single(line => line.StartsWith("{\"kind\":", StringComparison.Ordinal)))!;
    using var host = JsonDocument.Parse(File.ReadAllText(hostPath));
    var root = host.RootElement;
    var hostValid = File.ReadAllText(Path.Combine(directory, "exit.txt")).Trim() == "0"
        && root.GetProperty("passed").GetBoolean() && root.GetProperty("marker").GetInt32() == 31
        && root.GetProperty("requiredOwner").GetString() == "System.Xaml"
        && root.GetProperty("actualPrivateRequiredOwner").GetBoolean();
    var owners = new List<object>();
    var ownerValid = true;
    var foundSx = false;
    foreach (var owner in root.GetProperty("postRunActors").EnumerateArray())
    {
        if (owner.GetProperty("isDefaultContext").GetBoolean()) continue;
        var path = owner.GetProperty("path").GetString()!;
        var file = Path.GetFileName(path);
        if (file is not ("RPF.Core.dll" or "RPF.WindowsBase.dll" or "WindowsBase.dll"
            or "System.Xaml.dll" or "PresentationCore.dll" or "PresentationFramework.dll")) continue;
        var expectedHash = Hash(Path.Combine(products, file));
        var pinned = Path.GetFullPath(path) == Path.Combine(Path.GetFullPath(runtime), file)
            && owner.GetProperty("sha256").GetString() == expectedHash && Hash(path) == expectedHash;
        foundSx |= file == "System.Xaml.dll" && pinned;
        ownerValid &= pinned;
        owners.Add(new { file, path, expectedHash, pinned });
    }
    var expectedProjection = Project(expected, "");
    var actualProjection = Project(observed, "");
    var same = JsonNode.DeepEquals(expectedProjection, actualProjection);
    var valid = hostValid && ownerValid && foundSx && same;
    all &= valid;
    rows.Add(new { name, valid, same, hostValid, ownerValid, foundSx, owners,
        originalFile, originalSha = Hash(originalFile), hostPath, hostSha = Hash(hostPath), stdoutSha = Hash(stdout),
        expectedProjection, actualProjection });
}
File.WriteAllText(output, JsonSerializer.Serialize(new { passed = all, count = rows.Count, rows,
    scope = "NEW narrowed genuine actor vs original11 Null observations, not unchanged actor execution/raw identity. Only owner transport/context, identity converter owner path and root null arrayAfter scaffolding excluded. All Message/type/parameter/HResult/original/inner/trace/thread/state/attrs/capabilities remain compared." },
    new JsonSerializerOptions { WriteIndented = true }));
return all ? 0 : 1;

static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static JsonNode? Project(JsonNode? node, string path)
{
    if (node is JsonObject source)
    {
        var result = new JsonObject();
        foreach (var property in source)
        {
            if (path == "" && property.Key == "context") continue;
            if (path == "" && property.Key == "arrayAfter" && property.Value is null) continue;
            if (path == "assembly" && property.Key is "path" or "sha256") continue;
            if (path == "outcome.converter" && property.Key == "owner") continue;
            result[property.Key] = Project(property.Value, path.Length == 0 ? property.Key : path + "." + property.Key);
        }
        return result;
    }
    if (node is JsonArray array)
    {
        var result = new JsonArray();
        foreach (var value in array) result.Add(Project(value, path));
        return result;
    }
    return node?.DeepClone();
}
