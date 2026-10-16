using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args is ["self-test"]) return SelfTest();
        if (args.Length != 5) throw new ArgumentException("Supply original61, original8, private replay, products and new report.");
        var rows = new List<CaseRow>();
        foreach (var family in new[] { "matrix61", "supplement8" })
        {
            var root = Path.Combine(args[2], family);
            foreach (var directory in Directory.GetDirectories(root).Order(StringComparer.Ordinal))
            {
                if (Path.GetFileName(directory) != "runtime") rows.Add(CheckCase(args, family, directory));
            }
        }
        var passed = rows.Count == 69 && rows.All(row => row.Valid);
        File.WriteAllText(args[4], JsonSerializer.Serialize(new { passed, count = rows.Count, rows,
            qualifications = "Unchanged physical genuine-reference actors. Projection excludes only root assembly path/hash, root contextual ALC name, trace converter owner path and Message on a structurally identified captured exception at error/inner paths. Type/parameter/HResult/original/nested causes/state/trace/thread/capabilities/constructor identities remain compared. Private product owners independently path/SHA pinned. No native WPF claim." },
            new JsonSerializerOptions { WriteIndented = true }));
        return passed ? 0 : 1;
    }

    private static CaseRow CheckCase(string[] args, string family, string directory)
    {
        var caseId = Path.GetFileName(directory);
        var hostPath = Path.Combine(directory, "host", "observation.json");
        var outputPath = Path.Combine(directory, "stdout.txt");
        using var host = JsonDocument.Parse(File.ReadAllText(hostPath));
        var valid = File.ReadAllText(Path.Combine(directory, "exit.txt")).Trim() == "0" && host.RootElement.GetProperty("passed").GetBoolean()
            && host.RootElement.GetProperty("actualPrivateRequiredOwner").GetBoolean() && host.RootElement.GetProperty("marker").GetInt32() == 31;
        var input = JsonNode.Parse(File.ReadLines(outputPath).First(line => line.StartsWith("{\"kind\":", StringComparison.Ordinal)))!;
        var expectedFile = Path.Combine(family == "matrix61" ? args[0] : args[1], caseId + ".json");
        var expected = JsonNode.Parse(File.ReadAllText(expectedFile))!["payload"]!;
        var expectedProjection = Project(expected, "");
        var actualProjection = Project(input, "");
        var same = JsonNode.DeepEquals(expectedProjection, actualProjection);
        var owners = CheckOwners(host.RootElement.GetProperty("postRunActors"), Path.Combine(args[2], family, "runtime"), args[3]);
        return new CaseRow(family, caseId, valid && same && owners.Count > 0 && owners.All(owner => owner.Pinned), same, owners,
            expectedFile, Hash(expectedFile), hostPath, Hash(hostPath), Hash(outputPath), expectedProjection, actualProjection);
    }

    private static List<OwnerRow> CheckOwners(JsonElement actors, string runtime, string products)
    {
        var rows = new List<OwnerRow>();
        foreach (var owner in actors.EnumerateArray())
        {
            if (owner.GetProperty("isDefaultContext").GetBoolean()) continue;
            var path = owner.GetProperty("path").GetString()!;
            var name = Path.GetFileName(path);
            var selected = Path.Combine(products, name);
            if (!File.Exists(selected)) continue;
            var expectedSha = Hash(selected);
            var pinned = owner.GetProperty("sha256").GetString() == expectedSha && Hash(path) == expectedSha && Path.GetDirectoryName(path) == runtime;
            rows.Add(new OwnerRow(name, path, expectedSha, pinned));
        }
        return rows;
    }

    private static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    private static JsonNode? Project(JsonNode? node, string path)
    {
        if (node is JsonObject original)
        {
            var value = new JsonObject();
            foreach (var property in original)
            {
                if (property.Key == "Message" && IsDiagnosticError(original, path)) continue;
                if (path == "" && property.Key == "context") continue;
                if (path == "assembly" && property.Key is "path" or "sha256") continue;
                if (path == "trace" && property.Key == "owner" && original["point"]?.GetValue<string>() == "converter") continue;
                value[property.Key] = Project(property.Value, path.Length == 0 ? property.Key : path + "." + property.Key);
            }
            return value;
        }
        if (node is JsonArray array)
        {
            var value = new JsonArray();
            foreach (var item in array) value.Add(Project(item, path));
            return value;
        }
        return node?.DeepClone();
    }

    private static bool IsDiagnosticError(JsonObject node, string path) =>
        (path.EndsWith(".error", StringComparison.Ordinal) || path.EndsWith(".inner", StringComparison.Ordinal))
        && node["type"] is JsonValue && node["HResult"] is JsonValue && node["guardFailure"] is JsonValue
        && node.ContainsKey("parameter") && node.ContainsKey("original") && node.ContainsKey("inner");

    private static int SelfTest()
    {
        var baseline = JsonNode.Parse("""
            {"memberAfter":"Member","observation":{"result":{"value":31},"error":{"type":"System.ArgumentException","HResult":-1,"guardFailure":false,"parameter":"value","original":null,"inner":null,"Message":"first"}},"trace":[{"point":"resolve","Message":"application-value"}]}
            """)!;
        var rows = new List<object>();
        bool Check(string name, Action<JsonNode> mutate, bool shouldMatch)
        {
            var changed = baseline.DeepClone();
            mutate(changed);
            var same = JsonNode.DeepEquals(Project(baseline, ""), Project(changed, ""));
            rows.Add(new { name, shouldMatch, actualMatch = same, passed = same == shouldMatch });
            return same == shouldMatch;
        }
        var passed = Check("captured-error-diagnostic-only", node => node["observation"]!["error"]!["Message"] = "second", true);
        passed &= Check("real-result-changed", node => node["observation"]!["result"]!["value"] = 32, false);
        passed &= Check("parameter-changed", node => node["observation"]!["error"]!["parameter"] = "other", false);
        passed &= Check("reentry-trace-changed", node => node["trace"]!.AsArray().Add(new JsonObject { ["point"] = "nested-enter" }), false);
        passed &= Check("member-state-changed", node => node["memberAfter"] = "Other", false);
        passed &= Check("application-Message-changed", node => node["trace"]![0]!["Message"] = "different-application-value", false);
        passed &= Check("exception-cause-changed", node => node["observation"]!["error"]!["inner"] = new JsonObject { ["type"] = "OwnMarker" }, false);
        Console.WriteLine(JsonSerializer.Serialize(new { passed, rows }, new JsonSerializerOptions { WriteIndented = true }));
        return passed ? 0 : 1;
    }

    private sealed record OwnerRow(string Name, string Path, string ExpectedSha, bool Pinned);
    private sealed record CaseRow(string Family, string CaseId, bool Valid, bool PublicOutcomeAndStateEqual, List<OwnerRow> Owners,
        string ExpectedFile, string ExpectedSha, string HostPath, string HostSha, string StdoutSha,
        JsonNode? ExpectedProjection, JsonNode? ActualProjection);
}
