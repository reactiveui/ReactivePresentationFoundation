using System.Text.Json;
using System.Windows.Markup;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void CanonicalTypedCallerMatchesEveryGenuineObservation()
    {
        var expected = JsonSerializer.Deserialize<string[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "oracle.json")))!;
        var actual = Calls.Run();
        var failures = new List<string>();
        Require(expected.Length == actual.Length, "Complete row count");
        for (int i = 0; i < actual.Length; i++) if (expected[i] != actual[i]) failures.Add("Expected " + expected[i] + "\nActual " + actual[i]);
        string? output = Environment.GetEnvironmentVariable("XAML_ATTRIBUTES_OBSERVATIONS");
        if (output is not null) File.WriteAllText(output, JsonSerializer.Serialize(actual, new JsonSerializerOptions { WriteIndented = true }));
        Require(failures.Count == 0, string.Join("\n", failures));
    }

    [Test]
    public void LoadedActorAndCallerMatchIndependentPrelaunchPins()
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("XAML_ATTRIBUTES_MANIFEST") ?? throw new InvalidOperationException("Independent manifest required")));
        foreach (var assembly in new[] { typeof(NameScopePropertyAttribute).Assembly, typeof(Calls).Assembly })
        {
            var binding = manifest.RootElement.GetProperty("bindings").EnumerateArray().Single(b => Path.GetFileName(b.GetProperty("runtime").GetString()) == Path.GetFileName(assembly.Location));
            Require(assembly.Location == binding.GetProperty("runtime").GetString(), "Loaded path");
            Require(assembly.ManifestModule.ModuleVersionId.ToString() == binding.GetProperty("mvid").GetString(), "Loaded MVID");
        }
    }

    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
