// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json;
using System.Text.Json.Nodes;

var checks = new List<object>();
void Check(bool passed, string contract)
{
    checks.Add(new { contract, passed });
    if (!passed) throw new InvalidOperationException(contract);
}
try
{
    if (args is ["metadata", var path])
    {
        var document = JsonNode.Parse(File.ReadAllText(path)) ?? throw new InvalidOperationException("Missing metadata.");
        var snapshots = document["snapshots"]?.AsArray() ?? throw new InvalidOperationException();
        foreach (var name in new[] { "System.Windows.Markup.ValueSerializer", "System.Windows.Markup.IValueSerializerContext" })
        {
            var types = snapshots.Select(snapshot => snapshot?["types"]?.AsArray().Single(type => type?["name"]?.GetValue<string>() == name)?.DeepClone() ?? throw new InvalidOperationException()).ToArray();
            Check(types.Length == 2, "Both public reference and candidate expose " + name);
            foreach (var type in types)
            {
                foreach (var method in type["methods"]?.AsArray() ?? throw new InvalidOperationException())
                {
                    // A return parameter's constant-table flag in a reference image is not an optional argument.
                    method?["returns"]?.AsObject().Remove("HasDefaultValue");
                }
            }

            Check(JsonNode.DeepEquals(types[0], types[1]), "Exact assembly/shape/slots/parameters/effective nullability/custom attributes: " + name);
            Check(types[1]["methods"]?.AsArray().Count == (name.EndsWith(".ValueSerializer", StringComparison.Ordinal) ? 12 : 2), "Canonical member count: " + name);
        }
    }
    else if (args is ["bcl-lifetime", var before, var after])
    {
        foreach (var mode in new[] { "plain", "reflection", "attributes", "converter", "refresh", "assembly", "module" })
        {
            using var old = JsonDocument.Parse(File.ReadAllText(Path.Combine(before, mode + ".json")));
            using var current = JsonDocument.Parse(File.ReadAllText(Path.Combine(after, mode + ".json")));
            var expectedAlive = mode is not ("plain" or "reflection");
            foreach (var observation in new[] { old.RootElement, current.RootElement })
            {
                Check(observation.GetProperty("error").ValueKind == JsonValueKind.Null, "No BCL control error: " + mode);
                Check(observation.GetProperty("threadAlive").GetBoolean(), "Thread is still alive after release: " + mode);
                Check(observation.GetProperty("alive").EnumerateArray().All(item => item.GetBoolean() == expectedAlive), "Observed BCL lifetime policy: " + mode);
            }

            Check(JsonElement.DeepEquals(old.RootElement, current.RootElement), "BCL-only before/after observations match: " + mode);
        }
    }
    else
    {
        throw new ArgumentException("Use metadata <report> or bcl-lifetime <before> <after>.");
    }

    Console.WriteLine(JsonSerializer.Serialize(new { passed = true, count = checks.Count, checks }));
    return 0;
}
catch (Exception exception)
{
    Console.WriteLine(JsonSerializer.Serialize(new { passed = false, count = checks.Count, checks, error = exception.GetType().FullName, exception.Message }));
    return 1;
}
