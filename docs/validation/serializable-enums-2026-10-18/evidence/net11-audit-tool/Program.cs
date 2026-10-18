using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static class Program
{
    private static readonly JsonSerializerOptions Pretty = new() { WriteIndented = true };
    private static int Main(string[] args)
    {
        if (args.Length != 10) throw new ArgumentException("targets.tsv TARGETS_SHA candidate.tsv SHA reference.tsv SHA runtime.tsv SHA NEW_OUTPUT_DIR RESERVED_VERSION(v3497)");
        if (args[9] != "v3497" || Directory.Exists(args[8])) throw new ArgumentException("Use fresh output directory and v3497");
        var targetBytes = File.ReadAllBytes(args[0]);
        const string expectedTargetHash = "4fced4d51e324e134c7e86385ad2c7dcb322a16aeeac98c0f65454f137e1751d";
        if (args[1] != expectedTargetHash || Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(targetBytes)) != expectedTargetHash)
            throw new InvalidDataException("Exact retained v3446 owner-qualified 310-target authority required");
        var targets = System.Text.Encoding.UTF8.GetString(targetBytes).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.TrimEnd('\r').Split('\t')).ToArray();
        if (targets.Length != 310 || targets.Any(t => t.Length != 2) || targets.Select(t => string.Join('\t', t)).Distinct().Count() != 310)
            throw new InvalidDataException("Expected 310 distinct owner-qualified targets");
        var actors = new[] { "candidate", "reference", "runtime" };
        var manifests = actors.Select((name, i) => new { name, path = args[2+i*2], hash = args[3+i*2], rows = PinnedMetadataProfile.Read(args[2+i*2], args[3+i*2]) }).ToArray();
        PinnedMetadataProfile.ValidateActors(manifests[0].rows, manifests[1].rows, manifests[2].rows);
        var scoped = manifests[0].rows.Where(r => r.Role is "primary" or "absent").ToArray();
        if (scoped.Length != 19 || scoped.Count(r => r.Role == "primary") != 17 || scoped.Count(r => r.Role == "absent") != 2 ||
            targets.Any(t => !scoped.Any(r => r.Owner == t[0] && r.Role == "primary"))) throw new InvalidDataException("Scope must remain 19 owners / 17 inputs / two zero-enum absent owners");
        Directory.CreateDirectory(args[8]);
        var results = new List<object>();
        int extractionErrors = 0, unequal = 0;
        foreach (var target in targets)
        {
            string owner = target[0], name = target[1];
            var directory = Path.Combine(args[8], owner, name);
            Directory.CreateDirectory(directory);
            var contracts = new Dictionary<string, JsonNode>();
            foreach (var actor in manifests)
            {
                try
                {
                    var row = actor.rows.Single(r => r.Role == "primary" && r.Owner == owner);
                    var raw = Capture(() => FullMetadata.Run(["extract-profile", "enum-batch-v3497", actor.path, actor.hash, row.Path, name]));
                    var node = JsonNode.Parse(raw)!;
                    if (node["contract"]!["baseType"]!.GetValue<string>() != "System.Enum") throw new InvalidDataException("Target no longer enum");
                    File.WriteAllText(Path.Combine(directory, actor.name + ".json"), raw);
                    var constants = Constants(row.Path, name);
                    File.WriteAllText(Path.Combine(directory, actor.name + "-constants.json"), constants.ToJsonString(Pretty));
                    contracts.Add(actor.name, new JsonObject { ["contract"] = node["contract"]!.DeepClone(), ["literalStorage"] = constants });
                }
                catch (Exception error)
                {
                    extractionErrors++;
                    File.WriteAllText(Path.Combine(directory, actor.name + "-ERROR.txt"), error.ToString());
                }
            }
            foreach (var authority in new[] { "reference", "runtime" })
            {
                if (!contracts.TryGetValue("candidate", out var candidate) || !contracts.TryGetValue(authority, out var official))
                { results.Add(new { owner, name, authority, status = "extraction-error" }); continue; }
                var differences = Differences(official, candidate, "").ToArray();
                var compare = Capture(() => FullMetadata.Run(["compare", Path.Combine(directory, authority + ".json"), Path.Combine(directory, "candidate.json")]));
                File.WriteAllText(Path.Combine(directory, "compare-" + authority + ".json"), compare);
                bool equal = differences.Length == 0;
                if (!equal) unequal++;
                results.Add(new { owner, name, authority, status = equal ? "equal" : "different", differences });
            }
        }
        foreach (var actor in manifests) PinnedMetadataProfile.Read(actor.path, actor.hash); // Complete postflight detects input changes.
        if (PinnedMetadataProfile.Hash(args[0]) != expectedTargetHash) throw new InvalidDataException("Target authority changed during batch");
        File.WriteAllText(Path.Combine(args[8], "summary.json"), JsonSerializer.Serialize(new {
            scope = "310 owner-qualified top-level enums; raw exact declarations plus constant type-code/blob; no COM/BeforeFieldInit normalization",
            inputs = args.Take(8).ToArray(), scopedOwners = scoped, extractionErrors, unequal, comparisons = results
        }, Pretty));
        return extractionErrors != 0 ? 2 : unequal != 0 ? 1 : 0;
    }
    private static string Capture(Action action)
    {
        var previous = Console.Out;
        using var writer = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
        try { Console.SetOut(writer); action(); return writer.ToString(); }
        finally { Console.SetOut(previous); Environment.ExitCode = 0; }
    }
    private static JsonNode Constants(string path, string name)
    {
        using var stream = new MemoryStream(PinnedMetadataProfile.ReadPinnedImage(path), writable: false);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var selected = reader.TypeDefinitions.Where(h => {
            var t = reader.GetTypeDefinition(h);
            return t.GetDeclaringType().IsNil && reader.GetString(t.Namespace) + "." + reader.GetString(t.Name) == name;
        }).Single();
        return JsonSerializer.SerializeToNode(reader.GetTypeDefinition(selected).GetFields().Select(h => {
            var f = reader.GetFieldDefinition(h);
            var c = f.GetDefaultValue();
            return new { name = reader.GetString(f.Name), typeCode = c.IsNil ? null : reader.GetConstant(c).TypeCode.ToString(),
                value = c.IsNil ? null : Convert.ToHexStringLower(reader.GetBlobBytes(reader.GetConstant(c).Value)) };
        }).OrderBy(f => f.name, StringComparer.Ordinal).ToArray())!;
    }
    private static IEnumerable<object> Differences(JsonNode? expected, JsonNode? actual, string path)
    {
        if (JsonNode.DeepEquals(expected, actual)) yield break;
        if (expected is JsonObject left && actual is JsonObject right)
        {
            foreach (var key in left.Select(p => p.Key).Union(right.Select(p => p.Key)).Order(StringComparer.Ordinal))
                foreach (var difference in Differences(left[key], right[key], path + "/" + key)) yield return difference;
        }
        else if (expected is JsonArray a && actual is JsonArray b && a.Count == b.Count)
        {
            for (int i = 0; i < a.Count; i++) foreach (var difference in Differences(a[i], b[i], path + "/" + i)) yield return difference;
        }
        else yield return new { path, expected = expected?.DeepClone(), actual = actual?.DeepClone() };
    }
}
