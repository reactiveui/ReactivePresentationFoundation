using System.Collections;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static class NodeContracts
{
    internal static void MatchAllFrozenRows()
    {
        var caller = Assembly.Load("OracleV2");
        Require(caller.ManifestModule.ModuleVersionId == new Guid("346cde34-4bd9-4f58-be67-a44deb6478fd"), "Original node V2 caller MVID");
        var actual = InvokeRows(caller, "Rpf.Xaml.NodePipelineParity.NodePipelineParityCases");
        foreach (var row in InvokeRows(caller, "Rpf.Xaml.NodePipelineParity.NodePipelineSupplementalCases")) actual.Add("supplemental.v2." + row.Key, row.Value);
        using var expected = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "node-v2.json")));
        var failures = new List<string>();
        foreach (var row in expected.RootElement.EnumerateObject())
        {
            if (!actual.TryGetValue(row.Name, out var observation)) failures.Add("Missing " + row.Name + "\nExpected " + row.Value.GetRawText());
            else if (!JsonNode.DeepEquals(JsonNode.Parse(row.Value.GetRawText()), observation)) failures.Add("Node genuine scenario " + row.Name + "\nExpected " + row.Value.GetRawText() + "\nActual " + (observation?.ToJsonString() ?? "null"));
        }
        foreach (var name in actual.Keys.Except(expected.RootElement.EnumerateObject().Select(row => row.Name))) failures.Add("Unexpected node scenario " + name + "\nActual " + actual[name]);
        if (actual.Count != 119 || expected.RootElement.EnumerateObject().Count() != 119) failures.Add("Expected all 119 frozen node rows; observed " + actual.Count);
        var output = Environment.GetEnvironmentVariable("XAML_PIPELINE_NODE_OBSERVATIONS") ?? throw new InvalidOperationException("Node observation destination required.");
        File.WriteAllText(output, JsonSerializer.Serialize(new { callerMvid = caller.ManifestModule.ModuleVersionId, count = actual.Count, observations = actual, failures }, new JsonSerializerOptions { WriteIndented = true }));
        Require(failures.Count == 0, string.Join("\n\n", failures));
    }

    internal static void AuditLoadedBindings(string stage)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("XAML_BACKGROUND_MANIFEST") ?? throw new InvalidOperationException("Independent prelaunch manifest required.")));
        var bindings = document.RootElement.GetProperty("bindings").EnumerateArray().Where(binding => binding.GetProperty("mvid").ValueKind == JsonValueKind.String).ToArray();
        var requiredNames = new[] { "System.Xaml", "WindowsBase", "RPF.WindowsBase", "RPF.Core", "OracleV2", "Oracle", "SupplementV2", "SupplementV3" };
        foreach (var name in requiredNames) Assembly.Load(name);
        var audit = new List<object>();
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies().Where(assembly => !assembly.IsDynamic))
        {
            var candidates = bindings.Where(binding => Path.GetFileName(binding.GetProperty("runtime").GetString()) == Path.GetFileName(assembly.Location)).ToArray();
            if (candidates.Length == 0) continue;
            Require(candidates.Length == 1, "Ambiguous loaded binding " + assembly.Location);
            var binding = candidates[0];
            Require(assembly.Location == binding.GetProperty("runtime").GetString(), "Loaded path " + assembly.Location);
            Require(assembly.ManifestModule.ModuleVersionId.ToString() == binding.GetProperty("mvid").GetString(), "Loaded MVID " + assembly.Location);
            var source = binding.GetProperty("source").GetString()!;
            var sourceSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(source)));
            Require(sourceSha256 == binding.GetProperty("sha256").GetString(), "Frozen source SHA changed " + source);
            audit.Add(new { assembly = assembly.FullName, runtime = assembly.Location, mvid = assembly.ManifestModule.ModuleVersionId, source, sourceSha256, expectedRuntimeSha256 = binding.GetProperty("sha256").GetString() });
        }
        foreach (var name in requiredNames)
        {
            var assembly = Assembly.Load(name);
            Require(bindings.Any(binding => binding.GetProperty("runtime").GetString() == assembly.Location), "Required loaded actor/caller " + name);
        }
        var output = Environment.GetEnvironmentVariable("XAML_PIPELINE_BINDING_AUDIT") ?? throw new InvalidOperationException("Runtime audit destination required.");
        var previous = File.Exists(output) ? JsonNode.Parse(File.ReadAllText(output))!.AsArray() : new JsonArray();
        previous.Add(JsonSerializer.SerializeToNode(new { stage, bindings = audit, requiredNames }));
        File.WriteAllText(output, previous.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }

    private static Dictionary<string, JsonNode?> InvokeRows(Assembly caller, string typeName)
    {
        var method = caller.GetType(typeName, true)!.GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!;
        IDictionary rows;
        try { rows = (IDictionary)method.Invoke(null, null)!; }
        catch (TargetInvocationException exception)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException!).Throw();
            throw;
        }
        var result = new Dictionary<string, JsonNode?>();
        foreach (DictionaryEntry row in rows) result.Add((string)row.Key, JsonSerializer.SerializeToNode(row.Value));
        return result;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
