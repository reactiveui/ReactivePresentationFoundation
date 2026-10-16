using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xaml;

namespace Rpf.XamlSchemaFoundationParity;

public sealed class Contracts
{
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("TUnit", "TUnit0055", Justification = "One ordered integration test preserves the official context fixture's initial assembly-discovery state.")]
    public Task FrozenCanonicalFixturesMatch()
    {
        var product = typeof(XamlType).Assembly;
        using var manifest = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("XAML_SCHEMA_FOUNDATION_MANIFEST")!));
        var bindings = manifest.RootElement.GetProperty("bindings").EnumerateArray().ToArray();
        VerifyLoaded(product, bindings);
        var failures = new List<string>();
        var specs = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixture-specs.json")))!.AsArray();
        var outputRoot = Environment.GetEnvironmentVariable("XAML_SCHEMA_FOUNDATION_OBSERVATIONS")!;
        Directory.CreateDirectory(outputRoot);
        // Context must run first, before loading the other fixture assemblies.
        foreach (var spec in specs)
        {
            string name = spec!["name"]!.GetValue<string>();
            try
            {
                var caller = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory, spec["dll"]!.GetValue<string>()));
                VerifyLoaded(caller, bindings);
                var entry = caller.GetType(spec["entry"]!.GetValue<string>(), throwOnError: true)!;
                var actual = JsonSerializer.SerializeToNode(entry.GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null));
                File.WriteAllText(Path.Combine(outputRoot, name + ".json"), actual!.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
                var expected = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, spec["oracle"]!.GetValue<string>())));
                foreach (var row in expected!.AsObject())
                {
                    if (!JsonNode.DeepEquals(row.Value, actual[row.Key])) failures.Add(name + ":" + row.Key);
                }
                foreach (var row in actual.AsObject())
                {
                    if (!expected.AsObject().ContainsKey(row.Key)) failures.Add(name + ":unexpected:" + row.Key);
                }
                if (spec["actualCallbacks"]?.GetValue<bool>() == true)
                {
                    var extra = entry.GetMethod("RunActualCallbacks", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null);
                    File.WriteAllText(Path.Combine(outputRoot, name + "-actual-callbacks.json"), JsonSerializer.Serialize(extra));
                }
            }
            catch (Exception error)
            {
                failures.Add(name + ":fixture-error:" + error);
            }
        }
        foreach (var loaded in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (!loaded.IsDynamic && bindings.Any(binding => binding.GetProperty("runtime").GetString() == loaded.Location)) VerifyLoaded(loaded, bindings);
        }
        File.WriteAllText(Path.Combine(outputRoot, "failures.json"), JsonSerializer.Serialize(failures, new JsonSerializerOptions { WriteIndented = true }));
        if (failures.Count != 0) throw new InvalidOperationException(string.Join(Environment.NewLine, failures));
        return Task.CompletedTask;
    }

    private static void VerifyLoaded(Assembly loaded, JsonElement[] bindings)
    {
        var matches = bindings.Where(binding => binding.GetProperty("mvid").ValueKind != JsonValueKind.Null && binding.GetProperty("runtime").GetString() == loaded.Location).ToArray();
        if (matches.Length != 1 || loaded.ManifestModule.ModuleVersionId != matches[0].GetProperty("mvid").GetGuid())
        {
            throw new InvalidOperationException("Loaded assembly path/MVID differs from independent immutable manifest: " + loaded.FullName + " at " + loaded.Location);
        }
    }
}
