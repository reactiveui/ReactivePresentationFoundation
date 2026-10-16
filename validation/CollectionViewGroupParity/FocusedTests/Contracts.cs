using System.Reflection;
using System.Text.Json;
using System.Windows.Data;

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
        string? output = Environment.GetEnvironmentVariable("COLLECTION_GROUP_OBSERVATIONS");
        if (output is not null) File.WriteAllText(output, JsonSerializer.Serialize(actual, new JsonSerializerOptions { WriteIndented = true }));
        Require(failures.Count == 0, string.Join("\n", failures));
    }

    [Test]
    public void LoadedActorAndCallerMatchIndependentPrelaunchPins()
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("COLLECTION_GROUP_MANIFEST") ?? throw new InvalidOperationException("Independent manifest required")));
        foreach (var assembly in new[] { typeof(CollectionViewGroup).Assembly, typeof(Calls).Assembly })
        {
            var binding = manifest.RootElement.GetProperty("bindings").EnumerateArray().Single(b => Path.GetFileName(b.GetProperty("runtime").GetString()) == Path.GetFileName(assembly.Location));
            Require(assembly.Location == binding.GetProperty("runtime").GetString(), "Loaded path");
            Require(assembly.ManifestModule.ModuleVersionId.ToString() == binding.GetProperty("mvid").GetString(), "Loaded MVID");
        }
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies().Where(value => !value.IsDynamic && value.Location.StartsWith(AppContext.BaseDirectory, StringComparison.Ordinal)))
        {
            var module = manifest.RootElement.GetProperty("runtimeModules").EnumerateArray().Single(value => value.GetProperty("path").GetString() == assembly.Location);
            Require(module.GetProperty("mvid").GetString() == assembly.ManifestModule.ModuleVersionId.ToString(), "Every loaded runner assembly MVID: " + assembly.Location);
        }
        var map = typeof(CollectionViewGroup).GetInterfaceMap(typeof(System.ComponentModel.INotifyPropertyChanged));
        Require(map.TargetMethods.All(method => method.IsPrivate && method.IsVirtual && method.IsFinal && method.Name.StartsWith("System.ComponentModel.INotifyPropertyChanged.", StringComparison.Ordinal)), "Explicit event routing");
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
