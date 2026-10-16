// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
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
    if (args is ["metadata-exact", var metadataPath])
    {
        var document = JsonNode.Parse(File.ReadAllText(metadataPath)) ?? throw new InvalidOperationException("Missing metadata.");
        var snapshots = document["snapshots"]?.AsArray() ?? throw new InvalidOperationException();
        foreach (var name in new[] { "System.Windows.Markup.ValueSerializer", "System.Windows.Markup.IValueSerializerContext" })
        {
            var types = snapshots.Select(snapshot => snapshot?["types"]?.AsArray().Single(type => type?["name"]?.GetValue<string>() == name) ?? throw new InvalidOperationException()).ToArray();
            Check(types.Length == 2, "Both public reference and candidate expose " + name);
            Check(JsonNode.DeepEquals(types[0], types[1]), "EXACT ALL PROPERTIES without any exclusions: " + name);
            Check(types[1]["methods"]?.AsArray().Count == (name.EndsWith(".ValueSerializer", StringComparison.Ordinal) ? 12 : 2), "Canonical member count: " + name);
        }
    }
    else if (args is ["plugin-references", var pluginPath])
    {
        using var image = new PEReader(File.OpenRead(pluginPath));
        var reader = image.GetMetadataReader();
        var names = reader.AssemblyReferences.Select(handle => reader.GetString(reader.GetAssemblyReference(handle).Name)).ToArray();
        foreach (var name in names)
        {
            Check(!name.StartsWith("RPF", StringComparison.Ordinal) && name is not ("System.Xaml" or "WindowsBase" or "PresentationCore" or "PresentationFramework"), "Independent BCL plugin reference: " + name);
        }
        Check(names.Length > 0, "The actual plugin has a nonempty BCL assembly-reference table.");
    }
    else if (args is ["genuine", var before, var after])
    {
        foreach (var revision in new[] { "revision005", "revision006" })
        {
            var inputs = Directory.GetFiles(Path.Combine(before, revision), "observation.json", SearchOption.AllDirectories);
            Check(inputs.Length == (revision == "revision005" ? 11 : 2), "Frozen original caller inventory: " + revision);
            foreach (var input in inputs)
            {
                using var old = JsonDocument.Parse(File.ReadAllText(input));
                var previous = old.RootElement;
                var matchingPath = Directory.GetFiles(Path.Combine(after, revision), "observation.json", SearchOption.AllDirectories).Single(path =>
                {
                    using var candidate = JsonDocument.Parse(File.ReadAllText(path));
                    return candidate.RootElement.GetProperty("entryType").GetString() == previous.GetProperty("entryType").GetString() &&
                        candidate.RootElement.GetProperty("method").GetString() == previous.GetProperty("method").GetString();
                });
                using var current = JsonDocument.Parse(File.ReadAllText(matchingPath));
                var observation = current.RootElement;
                var identity = revision + "/" + previous.GetProperty("entryType").GetString() + "." + previous.GetProperty("method").GetString();
                Check(previous.GetProperty("actualPrivateFramework").GetBoolean() && observation.GetProperty("actualPrivateFramework").GetBoolean(), "Real private framework before/after: " + identity);
                Check(previous.GetProperty("fixtureSha256Before").GetString() == previous.GetProperty("fixtureSha256After").GetString() &&
                    previous.GetProperty("fixtureSha256Before").GetString() == observation.GetProperty("fixtureSha256Before").GetString() &&
                    observation.GetProperty("fixtureSha256Before").GetString() == observation.GetProperty("fixtureSha256After").GetString(), "Exact unchanged genuine binary before/after: " + identity);
                Check(observation.GetProperty("passed").GetBoolean() && observation.GetProperty("marker").GetInt32() == 31 && observation.GetProperty("error").ValueKind == JsonValueKind.Null, "Real canonical call succeeds: " + identity);
                if (previous.GetProperty("method").GetString() == "Control")
                {
                    Check(previous.GetProperty("passed").GetBoolean() && previous.GetProperty("marker").GetInt32() == 31, "Healthy before control: " + identity);
                }
                else
                {
                    Check(!previous.GetProperty("passed").GetBoolean() && previous.GetProperty("error").GetProperty("type").GetString() == "System.TypeLoadException", "Actual before missing-type failure: " + identity);
                }
                foreach (var name in new[] { "RPF.Core", "RPF.WindowsBase", "WindowsBase", "System.Xaml", "PresentationCore", "PresentationFramework" })
                {
                    var actors = observation.GetProperty("observedActorsDuringRun").EnumerateArray().Where(actor => actor.GetProperty("Name").GetString() == name).ToArray();
                    Check(actors.Length == 1 && !actors[0].GetProperty("IsDefaultContext").GetBoolean(), "Actual private owner module: " + identity + "/" + name);
                }
            }
        }
    }
    else
    {
        throw new ArgumentException("Use metadata-exact <report>, plugin-references <dll>, or genuine <before> <after>.");
    }
    Console.WriteLine(JsonSerializer.Serialize(new { passed = true, count = checks.Count, checks }));
    return 0;
}
catch (Exception exception)
{
    Console.WriteLine(JsonSerializer.Serialize(new { passed = false, count = checks.Count, checks, error = exception.GetType().FullName, exception.Message }));
    return 1;
}
